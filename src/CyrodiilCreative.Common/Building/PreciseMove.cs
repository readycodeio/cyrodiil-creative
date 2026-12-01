using System.Numerics;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Common.Building;

// The arithmetic of the precise tool: what a drag of the mouse across the screen means for pieces in the world. Points
// of the screen are shares of it (0,0 its top left, 1,1 its bottom right), and the aspect is its width over its height,
// so a distance up and one across compare.
public static class PreciseMove
{
    private const float DegreesPerRadian = 180f / MathF.PI;

    // How far along an axis a drag from one point of the screen to another goes, in centimetres. The axis shows on the
    // screen from axisStart to axisEnd, and is that many centimetres long between them. Zero for an axis seen end on.
    public static float Along(Vector2 from, Vector2 to, Vector2 axisStart, Vector2 axisEnd, float centimetres, float aspect)
    {
        var axis = Stretch(axisEnd - axisStart, aspect);
        var squared = axis.LengthSquared();
        return squared < 1e-8f ? 0f : Vector2.Dot(Stretch(to - from, aspect), axis) / squared * centimetres;
    }

    // The angle a drag turns round a point of the screen, in degrees between -180 and 180, growing clockwise as the
    // screen is seen (its y grows downward).
    public static float AngleRound(Vector2 center, Vector2 from, Vector2 to, float aspect)
    {
        var first = Stretch(from - center, aspect);
        var second = Stretch(to - center, aspect);
        if (first.LengthSquared() < 1e-8f || second.LengthSquared() < 1e-8f)
            return 0f;

        var degrees = (MathF.Atan2(second.Y, second.X) - MathF.Atan2(first.Y, first.X)) * DegreesPerRadian;
        return degrees > 180f ? degrees - 360f : degrees < -180f ? degrees + 360f : degrees;
    }

    // A point turned round the upright line through a pivot by a yaw in degrees, as the game turns a mesh: its forward
    // (1, 0) goes to (cos, sin).
    public static Vector3 TurnRound(Vector3 point, Vector3 pivot, float degrees)
    {
        var radians = degrees / DegreesPerRadian;
        float sin = MathF.Sin(radians), cos = MathF.Cos(radians);
        var from = point - pivot;
        return pivot + new Vector3(from.X * cos - from.Y * sin, from.X * sin + from.Y * cos, from.Z);
    }

    // A piece turned with others round a pivot: it goes round it and turns by as much, so the pieces keep how they
    // stand to each other.
    public static PieceSpot TurnRound(PieceSpot spot, Vector3 pivot, float degrees) => spot with
    {
        Position = TurnRound(spot.Position, pivot, degrees),
        Rotation = spot.Rotation with { Y = BuildGrid.WrapDegrees(spot.Rotation.Y + degrees) },
    };

    // The level direction, of the four a frame turned by a yaw has (its forward, its back and its two sides), nearest to
    // where the view looks: what "away from me" means for a key. Its right is the direction a quarter turn clockwise
    // from it, seen from above.
    public static Vector3 Forward(Vector3 view, float yawDegrees)
    {
        var radians = yawDegrees / DegreesPerRadian;
        var forward = new Vector3(MathF.Cos(radians), MathF.Sin(radians), 0f);
        var side = new Vector3(-forward.Y, forward.X, 0f);
        var flat = new Vector3(view.X, view.Y, 0f);
        float along = Vector3.Dot(flat, forward), across = Vector3.Dot(flat, side);
        return MathF.Abs(along) >= MathF.Abs(across) ? (along < 0f ? -forward : forward) : (across < 0f ? -side : side);
    }

    public static Vector3 RightOf(Vector3 forward) => new(-forward.Y, forward.X, 0f);

    private static Vector2 Stretch(Vector2 shares, float aspect) => new(shares.X * aspect, shares.Y);
}
