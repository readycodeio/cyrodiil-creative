using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Islands;

namespace CyrodiilCreative.Server.Building;

// The rules of building: what a builder asked for is checked whole, then made whole on the island, or refused and
// nothing changes. A game checks the same before it asks, but the server is the one that decides. Update thread only.
internal sealed class BuildDesk(PieceCatalogue catalogue, IslandShape shape, int mostPieces, Func<long> takeNextId)
{
    public int MostPieces => mostPieces;

    public BuildRefusal TryPlace(Island island, string[] keys, float[] numbers, out BuildChange change)
    {
        change = Nothing;
        if (keys.Length == 0 || !PieceWire.TryRead(numbers, keys.Length, out var spots))
            return BuildRefusal.Malformed;
        if (keys.Length > PieceWire.MostPerMessage)
            return BuildRefusal.TooMany;
        if (island.Count + keys.Length > mostPieces)
            return BuildRefusal.IslandFull;

        var normalized = new string[keys.Length];
        for (var index = 0; index < keys.Length; index++)
        {
            if (keys[index] is not { Length: > 0 and <= PieceWire.LongestKey } key || !catalogue.TryNormalize(key, out var known))
                return BuildRefusal.UnknownPiece;
            if (Judge(spots[index]) is var refusal and not BuildRefusal.None)
                return refusal;

            normalized[index] = known;
        }

        var edits = new List<PieceEdit>(keys.Length);
        for (var index = 0; index < keys.Length; index++)
        {
            var piece = new StandingPiece(takeNextId(), normalized[index], Tidy(spots[index]));
            island.Stand(piece);
            edits.Add(new PieceEdit(null, piece));
        }

        change = new BuildChange(edits);
        return BuildRefusal.None;
    }

    public BuildRefusal TryMove(Island island, long[] ids, float[] numbers, out BuildChange change)
    {
        change = Nothing;
        if (ids.Length == 0 || !PieceWire.TryRead(numbers, ids.Length, out var spots) || ids.Distinct().Count() != ids.Length)
            return BuildRefusal.Malformed;
        if (ids.Length > PieceWire.MostPerMessage)
            return BuildRefusal.TooMany;

        for (var index = 0; index < ids.Length; index++)
        {
            if (!island.TryFind(ids[index], out _))
                return BuildRefusal.NoSuchPiece;
            if (Judge(spots[index]) is var refusal and not BuildRefusal.None)
                return refusal;
        }

        var edits = new List<PieceEdit>(ids.Length);
        for (var index = 0; index < ids.Length; index++)
        {
            island.TryFind(ids[index], out var before);
            var after = before with { Spot = Tidy(spots[index]) };
            if (after == before)
                continue;

            island.Stand(after);
            edits.Add(new PieceEdit(before, after));
        }

        change = new BuildChange(edits);
        return BuildRefusal.None;
    }

    public BuildRefusal TryRemove(Island island, long[] ids, out BuildChange change)
    {
        change = Nothing;
        if (ids.Length == 0 || ids.Distinct().Count() != ids.Length)
            return BuildRefusal.Malformed;
        if (ids.Length > PieceWire.MostPerMessage)
            return BuildRefusal.TooMany;
        if (ids.Any(id => !island.TryFind(id, out _)))
            return BuildRefusal.NoSuchPiece;

        var edits = new List<PieceEdit>(ids.Length);
        foreach (var id in ids)
        {
            island.TryFind(id, out var before);
            island.Remove(id);
            edits.Add(new PieceEdit(before, null));
        }

        change = new BuildChange(edits);
        return BuildRefusal.None;
    }

    // Makes a recorded change again, or with reversed takes it back, as far as the island still allows: a piece someone
    // else removed since is left out, and so is one that would stand over the island's limit. What was done comes back
    // as the change made, with nothing in it when the island allowed none of it.
    public BuildRefusal TryReplay(Island island, BuildChange recorded, bool reversed, out BuildChange change)
    {
        var wanted = reversed ? recorded.Reverse() : recorded;
        var edits = new List<PieceEdit>(wanted.Edits.Count);
        foreach (var edit in wanted.Edits)
        {
            switch (edit)
            {
                case { Before: null, After: { } stood }:
                    if (island.TryFind(stood.Id, out _) || island.Count >= mostPieces || !catalogue.Holds(stood.Key))
                        continue;

                    island.Stand(stood);
                    edits.Add(new PieceEdit(null, stood));
                    break;

                case { Before: { } gone, After: null }:
                    if (!island.TryFind(gone.Id, out var standing))
                        continue;

                    island.Remove(gone.Id);
                    edits.Add(new PieceEdit(standing, null));
                    break;

                case { Before: { } from, After: { } to }:
                    if (!island.TryFind(from.Id, out var now) || now == to)
                        continue;

                    island.Stand(to);
                    edits.Add(new PieceEdit(now, to));
                    break;
            }
        }

        change = new BuildChange(edits);
        return edits.Count == 0 ? BuildRefusal.NothingToUndo : BuildRefusal.None;
    }

    private BuildRefusal Judge(PieceSpot spot)
    {
        if (!spot.IsSound)
            return BuildRefusal.Malformed;

        return shape.Contains(spot.Position) ? BuildRefusal.None : BuildRefusal.OutsideIsland;
    }

    // Every angle within one turn, so the same stance is stored the same way.
    private static PieceSpot Tidy(PieceSpot spot) =>
        spot with { Rotation = new(BuildGrid.WrapDegrees(spot.Rotation.X), BuildGrid.WrapDegrees(spot.Rotation.Y), BuildGrid.WrapDegrees(spot.Rotation.Z)) };

    private static readonly BuildChange Nothing = new([]);
}
