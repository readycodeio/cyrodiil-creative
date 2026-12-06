using System.Numerics;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Common.Building;

// How the piece in hand holds to the surface the aim is on, which the builder sets with a key.
public enum SurfaceHold : byte
{
    // Not at all: the piece stands upright wherever it is aimed, turned as the builder turned it.
    Off,

    // It stands on the surface: its own up is the way the surface faces, so a candle stands out from a wall and a
    // crate lies on a slope.
    StandOn,

    // Its back is to the surface: it stays upright and turns to face away from a wall, as a torch in its holder does.
    BackTo,
}

// Where and how the piece in hand stands when it holds to the surface the aim is on (SurfaceHold). The builder's own
// turn stays theirs: on the surface it turns the piece round the way the surface faces. A piece that holds to a surface
// stands where the aim is and not on the grid, which would pull it off the surface.
public static class BuildSurface
{
    private const float DegreesPerRadian = 180f / MathF.PI;

    // A surface that faces less upward or downward than this is a wall, for a piece with its back to it: the sine of 60
    // degrees.
    public const float WallMostRise = 0.866f;

    // The piece on the surface hit at this point, which faces along the normal: null when the hold does not apply there
    // (off, a normal that is none, or a back to a floor), and the piece stands as it does without one.
    public static PieceSpot? Find(Vector3 hit, Vector3 normal, PieceBox box, Vector3 rotation, float scale, float lift, SurfaceHold hold)
    {
        if (hold == SurfaceHold.Off || !float.IsFinite(normal.LengthSquared()) || normal.LengthSquared() < 0.25f)
            return null;

        normal = Vector3.Normalize(normal);
        if (hold == SurfaceHold.StandOn)
        {
            // Its lowest point as the builder turned it rests on the surface, as on a floor without the hold, and a
            // raise takes it out from the surface.
            return new PieceSpot(hit + normal * (lift - box.Turned(rotation).Min.Z), StandOn(rotation, normal), scale);
        }

        if (MathF.Abs(normal.Z) > WallMostRise)
            return null;

        // Its origin on the wall, where a holder's is, raised up and down the wall.
        var facing = MathF.Atan2(normal.Y, normal.X) * DegreesPerRadian;
        return new PieceSpot(hit + Vector3.UnitZ * lift, rotation with { Y = BuildGrid.WrapDegrees(rotation.Y + facing) }, scale);
    }

    // The rotation (pitch, yaw and roll in degrees) of a piece turned as the builder turned it and then tipped the
    // shortest way from upright to the normal, of length 1.
    public static Vector3 StandOn(Vector3 rotation, Vector3 normal)
    {
        var (x, y, z) = PieceBox.AxesOf(rotation);
        return RotationOf(Tip(x, normal), Tip(y, normal), Tip(z, normal));
    }

    // A direction tipped the way that takes straight up to the normal by the shortest turn.
    private static Vector3 Tip(Vector3 direction, Vector3 normal)
    {
        var axis = Vector3.Cross(Vector3.UnitZ, normal);
        var sine = axis.Length();
        var cosine = normal.Z;
        if (sine < 1e-5f)
        {
            // Straight up: nothing to tip. Straight down: over, round the line ahead.
            return cosine > 0f ? direction : direction with { Y = -direction.Y, Z = -direction.Z };
        }

        axis /= sine;
        return direction * cosine + Vector3.Cross(axis, direction) * sine + axis * (Vector3.Dot(axis, direction) * (1f - cosine));
    }

    // The rotation whose axes these are, as the game's rotators read one from a mesh's axes (PieceBox.AxesOf, the other
    // way round).
    private static Vector3 RotationOf(Vector3 x, Vector3 y, Vector3 z)
    {
        var pitch = MathF.Atan2(x.Z, MathF.Sqrt(x.X * x.X + x.Y * x.Y));
        var yaw = MathF.Atan2(x.Y, x.X);
        var level = new Vector3(-MathF.Sin(yaw), MathF.Cos(yaw), 0f);
        var roll = MathF.Atan2(Vector3.Dot(z, level), Vector3.Dot(y, level));
        return new Vector3(pitch, yaw, roll) * DegreesPerRadian;
    }
}
