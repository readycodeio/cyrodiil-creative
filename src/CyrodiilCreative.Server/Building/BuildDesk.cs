using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Islands;

namespace CyrodiilCreative.Server.Building;

// The rules of building: what a builder asked for is checked whole, then made whole on the island, or refused and
// nothing changes. A game checks a stance by the same rule before it asks (BuildRules), but the server is the one that
// decides. What a game sends is taken for nothing: the platform hands over an array sent empty as none at all.
// Update thread only.
internal sealed class BuildDesk(PieceCatalogue catalogue, IslandShape shape, int mostPieces, Func<long> takeNextId)
{
    public int MostPieces => mostPieces;

    public BuildRefusal TryPlace(Island island, string[]? keys, float[]? numbers, out BuildChange change)
    {
        change = Nothing;
        if (keys is null || keys.Length == 0)
            return BuildRefusal.Malformed;
        if (keys.Length > PieceWire.MostPerMessage)
            return BuildRefusal.TooMany;
        if (!PieceWire.TryRead(numbers, keys.Length, out var spots))
            return BuildRefusal.Malformed;
        if (BuildRules.JudgeCount(island.Count, keys.Length, mostPieces) is var full and not BuildRefusal.None)
            return full;

        var normalized = new string[keys.Length];
        for (var index = 0; index < keys.Length; index++)
        {
            if (keys[index] is not { Length: > 0 and <= PieceWire.LongestKey } key || !catalogue.TryNormalize(key, out var known))
                return BuildRefusal.UnknownPiece;
            if (BuildRules.Judge(shape, spots[index]) is var refusal and not BuildRefusal.None)
                return refusal;

            normalized[index] = known;
        }

        var edits = new List<PieceEdit>(keys.Length);
        for (var index = 0; index < keys.Length; index++)
        {
            var piece = new StandingPiece(takeNextId(), normalized[index], BuildRules.Tidy(spots[index]));
            island.Stand(piece);
            edits.Add(new PieceEdit(null, piece));
        }

        change = new BuildChange(edits);
        return BuildRefusal.None;
    }

    public BuildRefusal TryMove(Island island, long[]? ids, float[]? numbers, out BuildChange change)
    {
        change = Nothing;
        if (ids is null || ids.Length == 0)
            return BuildRefusal.Malformed;
        if (ids.Length > PieceWire.MostPerMessage)
            return BuildRefusal.TooMany;
        if (!PieceWire.TryRead(numbers, ids.Length, out var spots) || ids.Distinct().Count() != ids.Length)
            return BuildRefusal.Malformed;

        for (var index = 0; index < ids.Length; index++)
        {
            if (!island.TryFind(ids[index], out _))
                return BuildRefusal.NoSuchPiece;
            if (BuildRules.Judge(shape, spots[index]) is var refusal and not BuildRefusal.None)
                return refusal;
        }

        var edits = new List<PieceEdit>(ids.Length);
        for (var index = 0; index < ids.Length; index++)
        {
            island.TryFind(ids[index], out var before);
            var after = before with { Spot = BuildRules.Tidy(spots[index]) };
            if (after == before)
                continue;

            island.Stand(after);
            edits.Add(new PieceEdit(before, after));
        }

        change = new BuildChange(edits);
        return BuildRefusal.None;
    }

    public BuildRefusal TryRemove(Island island, long[]? ids, out BuildChange change)
    {
        change = Nothing;
        if (ids is null || ids.Length == 0)
            return BuildRefusal.Malformed;
        if (ids.Length > PieceWire.MostPerMessage)
            return BuildRefusal.TooMany;
        if (ids.Distinct().Count() != ids.Length)
            return BuildRefusal.Malformed;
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
    // else removed or moved since is left out, and so is one that would stand over the island's limit. A piece is taken
    // away or moved only where it stands as the change left it: one another builder moved since is theirs to take back.
    // What was done comes back as the change made, with nothing in it when the island allowed none of it.
    public BuildRefusal TryReplay(Island island, BuildChange recorded, bool reversed, out BuildChange change)
    {
        var wanted = reversed ? recorded.Reverse() : recorded;
        var edits = new List<PieceEdit>(wanted.Edits.Count);
        foreach (var edit in wanted.Edits)
        {
            switch (edit)
            {
                case { Before: null, After: { } stood }:
                    if (island.TryFind(stood.Id, out _) || island.Count >= mostPieces)
                        continue;

                    island.Stand(stood);
                    edits.Add(new PieceEdit(null, stood));
                    break;

                case { Before: { } gone, After: null }:
                    if (!island.TryFind(gone.Id, out var standing) || standing != gone)
                        continue;

                    island.Remove(gone.Id);
                    edits.Add(new PieceEdit(standing, null));
                    break;

                case { Before: { } from, After: { } to }:
                    if (!island.TryFind(from.Id, out var now) || now != from)
                        continue;

                    island.Stand(to);
                    edits.Add(new PieceEdit(from, to));
                    break;
            }
        }

        change = new BuildChange(edits);
        return edits.Count == 0 ? BuildRefusal.NothingToUndo : BuildRefusal.None;
    }

    private static readonly BuildChange Nothing = new([]);
}
