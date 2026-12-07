using System.Numerics;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Common.Building;

// Where the piece in hand would stand for what the builder aims at, in the island's own measures. Pieces pass through
// each other freely: a piece stands where the builder points, with its lowest point on what the aim's line hits, and
// never jumps onto a neighbour. A line that hits nothing on its way down is on the island's ground carried on, past
// the slab's edge too (FindSurface): the piece slides out over the sea and does not jump back before the builder's
// face. Only a line that does not go down is in the open air, where the piece stands a fixed way ahead, so a floor or
// a roof can be laid over nothing.
public static class BuildAim
{
    // How far ahead a piece stands when the crosshair is on nothing, in centimetres.
    public const float FreeDistance = 600f;

    // What the aim's line is on, in the island's own measures: the point it hit, or the island's ground carried on
    // where it hit nothing, or hit the world under that ground (the seabed past the slab, which is no place to stand a
    // piece on). Null for a line that does not go down: the open air at the crosshair, the sky from above.
    public static Vector3? FindSurface(Vector3? hit, bool hitWorld, Vector3 origin, Vector3 direction) =>
        hit is { } at && !(hitWorld && at.Z < 0f) ? at : FindGround(origin, direction);

    // Where a line meets the island's ground (height 0) on its way down. Null for a line that does not go down, or
    // starts under the ground.
    public static Vector3? FindGround(Vector3 origin, Vector3 direction)
    {
        if (!(direction.Z < 0f) || !(origin.Z > 0f))
            return null;

        return origin + direction * (-origin.Z / direction.Z);
    }

    // Hit: the point the crosshair is on, or null in the open air (FindSurface). Origin and direction: the view's line. Box: the
    // piece's bounding box at its scale, around its origin. LockedZ: the height held with the lock key, or null.
    public static PieceSpot Find(Vector3? hit, Vector3 origin, Vector3 direction, PieceBox box, Vector3 rotation, float scale, float stepsPerTile,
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
