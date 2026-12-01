using System.Numerics;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Common.Building;

// A row of one piece, laid edge to edge at any angle: the next one stands where the last stood, moved along the last
// one's own longer side by that side's length, toward where the builder looks. A wall turned 30 degrees carries on as a
// wall turned 30 degrees.
public static class BuildRow
{
    private const float DegreesPerRadian = 180f / MathF.PI;

    // Box: the piece's bounding box at its scale, around its origin. View: the way the builder looks. The same spot comes
    // back for a piece with no length to go by.
    public static PieceSpot Next(PieceSpot last, PieceBox box, Vector3 view)
    {
        var yaw = last.Rotation.Y / DegreesPerRadian;
        var forward = new Vector3(MathF.Cos(yaw), MathF.Sin(yaw), 0f);
        var right = new Vector3(-MathF.Sin(yaw), MathF.Cos(yaw), 0f);
        var size = box.Size;
        var (along, length) = size.X >= size.Y ? (forward, size.X) : (right, size.Y);
        if (!(length > 0f))
            return last;

        var toward = Vector3.Dot(along, new Vector3(view.X, view.Y, 0f)) < 0f ? -1f : 1f;
        return last with { Position = last.Position + along * (length * toward) };
    }
}
