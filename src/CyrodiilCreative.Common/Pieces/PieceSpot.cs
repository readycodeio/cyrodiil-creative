using System.Numerics;

namespace CyrodiilCreative.Common.Pieces;

// How a piece stands on its island: its origin in centimetres from the island's origin, its rotation as pitch, yaw and
// roll in degrees (as the game's rotators), its scale, 1 for the mesh as modelled, and whether it blocks whoever walks
// into it (a field of wheat does not).
public readonly record struct PieceSpot(Vector3 Position, Vector3 Rotation, float Scale, bool Collides = true)
{
    public const float LeastScale = 0.1f;

    public const float MostScale = 10f;

    // Every number is one, and the scale is one a piece may have.
    public bool IsSound =>
        float.IsFinite(Position.X) && float.IsFinite(Position.Y) && float.IsFinite(Position.Z)
        && float.IsFinite(Rotation.X) && float.IsFinite(Rotation.Y) && float.IsFinite(Rotation.Z)
        && Scale >= LeastScale && Scale <= MostScale;
}
