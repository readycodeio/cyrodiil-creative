using System.Numerics;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Common.Building;

// A row of one piece, laid edge to edge at any angle: the next one stands where the last stood, moved along one of the
// last one's own sides by that side's length. A wall turned 30 degrees carries on as a wall turned 30 degrees.
//
// Which side is the builder's to say. Unasked, a row goes along the longer of the piece's level sides, toward where the
// builder looks, which is the way a wall or a fence runs (StepAlong). Aimed, it goes to the side of the piece nearest
// the way the builder looks, any of its own six: on along the wall, out from its face, or onto its top (StepToward).
public static class BuildRow
{
    private const float DegreesPerRadian = 180f / MathF.PI;

    // The next piece of a row along the longer side: Box is the piece's bounding box at its scale, around its origin,
    // View the way the builder looks. The same spot comes back for a piece with no length to go by.
    public static PieceSpot Next(PieceSpot last, PieceBox box, Vector3 view) => last with { Position = last.Position + StepAlong(last, box, view) };

    // From a piece to the next of its row along the longer of its level sides, toward the view. Zero for a piece with
    // no length to go by.
    public static Vector3 StepAlong(PieceSpot last, PieceBox box, Vector3 view)
    {
        var yaw = last.Rotation.Y / DegreesPerRadian;
        var forward = new Vector3(MathF.Cos(yaw), MathF.Sin(yaw), 0f);
        var right = new Vector3(-MathF.Sin(yaw), MathF.Cos(yaw), 0f);
        var size = box.Size;
        var longer = size.X >= size.Y;
        var along = longer ? forward : right;
        var length = longer ? size.X : size.Y;
        if (!(length > 0f))
            return Vector3.Zero;

        var toward = Vector3.Dot(along, new Vector3(view.X, view.Y, 0f)) < 0f ? -1f : 1f;
        return along * (length * toward);
    }

    // How much the view's rise counts beside its level part when a side is chosen: a builder laying a floor looks down
    // at it, and means on along the floor until they look down or up steeply, past about 60 degrees.
    public const float RiseWeight = 0.6f;

    // From a piece to the next of its row on the side nearest the way the builder looks: one of the piece's own three
    // axes as it stands, tipped and leaned too, either way along it, by its size along that axis. Zero for a piece of no
    // size, or a view of no length.
    public static Vector3 StepToward(PieceSpot last, PieceBox box, Vector3 view)
    {
        view = view with { Z = view.Z * RiseWeight };
        if (!(view.LengthSquared() > 0f))
            return Vector3.Zero;

        var axes = PieceBox.AxesOf(last.Rotation);
        var size = box.Size;
        var step = Vector3.Zero;
        var nearest = 0f;
        for (var index = 0; index < 3; index++)
        {
            var axis = index switch { 0 => axes.X, 1 => axes.Y, _ => axes.Z };
            var length = size[index];
            var toward = Vector3.Dot(axis, view);
            if (!(length > 0f) || MathF.Abs(toward) <= nearest)
                continue;

            nearest = MathF.Abs(toward);
            step = axis * (toward < 0f ? -length : length);
        }

        return step;
    }
}
