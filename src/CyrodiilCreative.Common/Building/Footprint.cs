using System.Numerics;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Common.Building;

// The ground plan of a piece: the middle of its base at the height its lowest point stands at, in the island's own
// measures, half its width and depth along its own axes, and the yaw it is turned by, in degrees. A piece pitched or
// rolled has the plan of the upright box it fills, with no yaw.
public readonly record struct Footprint(Vector3 Center, Vector2 Half, float Yaw)
{
    private const float RadiansPerDegree = MathF.PI / 180f;

    // Half the plan's extent along the island's own axes, as it is turned.
    public Vector2 Reach
    {
        get
        {
            var cos = MathF.Abs(MathF.Cos(Yaw * RadiansPerDegree));
            var sin = MathF.Abs(MathF.Sin(Yaw * RadiansPerDegree));
            return new Vector2(cos * Half.X + sin * Half.Y, sin * Half.X + cos * Half.Y);
        }
    }

    // The plan of a piece at this spot, of a mesh of this box at the spot's size, or a point at the spot with no box.
    public static Footprint Of(PieceSpot spot, PieceBox? box)
    {
        if (box is not { } mesh)
            return new Footprint(spot.Position, Vector2.Zero, spot.Rotation.Y);

        if (spot.Rotation.X == 0f && spot.Rotation.Z == 0f)
        {
            var middle = PreciseMove.TurnRound(mesh.Center, Vector3.Zero, spot.Rotation.Y);
            return new Footprint(spot.Position + new Vector3(middle.X, middle.Y, mesh.Min.Z), Plan(mesh), spot.Rotation.Y);
        }

        var upright = mesh.Turned(spot.Rotation);
        return new Footprint(spot.Position + new Vector3(upright.Center.X, upright.Center.Y, upright.Min.Z), Plan(upright), 0f);
    }

    private static Vector2 Plan(PieceBox box) => new Vector2(box.Size.X, box.Size.Y) / 2f;
}
