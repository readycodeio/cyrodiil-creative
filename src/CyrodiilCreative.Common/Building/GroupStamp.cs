using System.Numerics;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Common.Building;

// The arithmetic of a saved group (GroupWire): where its bottom centre is and how big it is, from the boxes of its
// pieces' meshes, and where each piece stands once the group is stamped with its bottom centre at a point of the island
// and turned round the upright line through it. A piece of a group keeps its spot round the bottom centre.
public static class GroupStamp
{
    // The bottom centre and the size of the box round pieces, each a spot and its mesh's box at its size round its
    // origin, or none where the game cannot measure it: its origin alone counts then. The bottom centre is the middle of
    // the box seen from above, at its lowest point.
    public static (Vector3 Bottom, Vector3 Size) Measure(IEnumerable<(PieceSpot Spot, PieceBox? Box)> pieces)
    {
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        var any = false;
        foreach (var (spot, box) in pieces)
        {
            var turned = box?.Turned(spot.Rotation) ?? default;
            min = Vector3.Min(min, spot.Position + turned.Min);
            max = Vector3.Max(max, spot.Position + turned.Max);
            any = true;
        }

        if (!any)
            return (Vector3.Zero, Vector3.Zero);

        var middle = (min + max) / 2f;
        return (new Vector3(middle.X, middle.Y, min.Z), max - min);
    }

    // A piece of the island as it stands in a group with this bottom centre.
    public static PieceSpot FromBottom(PieceSpot spot, Vector3 bottom) => spot with { Position = spot.Position - bottom };

    // The box a group of this size fills round its bottom centre, before it is turned.
    public static PieceBox Box(Vector3 size) => new(new Vector3(-size.X / 2f, -size.Y / 2f, 0f), new Vector3(size.X / 2f, size.Y / 2f, size.Z));

    // The bottom centre moved the least way that puts the group's first piece on the grid, turned by the yaw: the box's
    // middle need not be on it (two walls a tile long, side by side on the grid, meet half a tile from their middle), and
    // a group saved from pieces on the grid stands on it again. As it is with the grid off.
    public static Vector3 OnGrid(Vector3 at, PieceSpot first, float yaw, float stepsPerTile)
    {
        var reference = PreciseMove.TurnRound(first.Position, Vector3.Zero, yaw);
        return new Vector3(BuildGrid.Snap(at.X + reference.X, stepsPerTile) - reference.X, BuildGrid.Snap(at.Y + reference.Y, stepsPerTile) - reference.Y, at.Z);
    }

    // Each piece of a group as it stands with the group's bottom centre at a point of the island and the group turned
    // round it by a yaw in degrees: each piece goes round the bottom centre and turns by as much.
    public static PieceSpot[] Stand(IReadOnlyList<PieceSpot> pieces, Vector3 at, float yaw)
    {
        var spots = new PieceSpot[pieces.Count];
        Stand(pieces, at, yaw, spots);
        return spots;
    }

    // The same into an array as long as the group, which a group in hand writes over each time it moves.
    public static void Stand(IReadOnlyList<PieceSpot> pieces, Vector3 at, float yaw, PieceSpot[] into)
    {
        if (into.Length != pieces.Count)
            throw new ArgumentException($"{into.Length} spots for a group of {pieces.Count} pieces.", nameof(into));

        for (var index = 0; index < into.Length; index++)
        {
            var turned = PreciseMove.TurnRound(pieces[index], Vector3.Zero, yaw);
            into[index] = BuildRules.Tidy(turned with { Position = turned.Position + at });
        }
    }
}
