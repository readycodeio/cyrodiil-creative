using System.Numerics;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Common.Building;

// Where the piece in hand would stand for what the builder aims at, in the island's own measures. Pieces pass through
// each other freely: a piece stands where the builder points, with its lowest point on what the crosshair hits, and
// never jumps onto a neighbour. In the open air it stands a fixed way ahead, so a floor or a roof can be laid over
// nothing.
public static class BuildAim
{
    // How far ahead a piece stands when the crosshair is on nothing, in centimetres.
    public const float FreeDistance = 600f;

    // Hit: the point the crosshair is on, or null in the open air. Origin and direction: the view's line. Box: the
    // piece's bounding box at its scale, around its origin. LockedZ: the height held with the lock key, or null.
    public static PieceSpot Find(Vector3? hit, Vector3 origin, Vector3 direction, PieceBox box, Vector3 rotation, float scale, int stepsPerTile,
        float lift, float? lockedZ)
    {
        var onGrid = stepsPerTile > 0;
        var point = hit ?? origin + direction * FreeDistance;
        var x = BuildGrid.Snap(point.X, stepsPerTile);
        var y = BuildGrid.Snap(point.Y, stepsPerTile);

        float z;
        if (lockedZ is { } held)
        {
            z = held;
        }
        else
        {
            // On a surface the piece's lowest point rests on it. In the air its origin is where the builder points.
            var rest = hit is null ? point.Z : point.Z - box.Turned(rotation).Min.Z;
            z = (onGrid && hit is null ? BuildGrid.SnapTo(rest, BuildSteps.GridLiftCentimetres) : rest) + lift;
        }

        return new PieceSpot(new Vector3(x, y, z), rotation, scale);
    }
}
