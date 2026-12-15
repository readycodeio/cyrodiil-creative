using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Islands;

namespace CyrodiilCreative.Server.Building;

// The rules of building: what a builder asked for is checked whole, then made whole on the island, or refused and
// nothing changes. A game checks a stance by the same rule before it asks (BuildRules), but the server is the one that
// decides. What a game sends is taken for nothing: the platform hands over an array sent empty as none at all.
// Usual: the shape of an island of the usual size, of which each island has its own share (IslandSizes).
// Update thread only.
internal sealed class BuildDesk(PieceCatalogue catalogue, IslandShape usual, int mostPieces, Func<long> takeNextId)
{
    public int MostPieces => mostPieces;

    // How big this island is now.
    public IslandShape ShapeOf(Island island) => IslandSizes.Of(usual, island.Size);

    // Whether every piece of the island may stand on it at another size.
    public bool Fits(Island island, string size) => IslandSizes.CountOutside(IslandSizes.Of(usual, size), island.Pieces.Select(piece => piece.Spot.Position)) == 0;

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

        var shape = ShapeOf(island);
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

        var shape = ShapeOf(island);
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

    // Every piece of the island gone, as one change: none on it is no refusal, and the change comes back empty.
    public BuildChange RemoveAll(Island island)
    {
        PieceEdit[] edits = [.. island.Pieces.Select(piece => new PieceEdit(piece, null))];
        foreach (var edit in edits)
            island.Remove(edit.Before!.Value.Id);

        return new BuildChange(edits);
    }

    // A reference of the game's own world cleared at the location the island stands at (WorldRefs), by its ref id and
    // where the builder's game says the line through their screen hit it, in the island's own measures. The server has
    // nothing that says where a reference stands, so the game's word for the hit is all it can hold to the island's
    // room: a game that lies about it clears a reference somewhere else, in the world of the island it builds on and
    // nowhere else. One the island stands without already, by a builder or by its location (IslandLocations.Without),
    // changes nothing: the change comes back empty, so no undo could bring back what the location took.
    public BuildRefusal TryClear(Island island, long refId, float[]? at, out BuildChange change)
    {
        change = Nothing;
        if (!WorldRefs.IsOfTheGamesFiles(refId))
            return BuildRefusal.NotOfTheWorld;
        if (at is not { Length: 3 } || !at.All(float.IsFinite))
            return BuildRefusal.Malformed;
        if (!ShapeOf(island).Contains(new Vector3(at[0], at[1], at[2])))
            return BuildRefusal.OutsideIsland;

        var reference = (uint)refId;
        if (!MayClear(island, reference))
            return BuildRefusal.None;
        if (island.Cleared.Count >= WorldRefs.MostCleared)
            return BuildRefusal.ClearedFull;

        island.Clear(island.Location, reference);
        change = new BuildChange([]) { Clears = [new ClearEdit(island.Location, reference, Cleared: true)] };
        return BuildRefusal.None;
    }

    // Everything cleared at the location the island stands at stands again, as one change.
    public BuildRefusal TryRestoreAll(Island island, out BuildChange change)
    {
        change = Nothing;
        ClearEdit[] restored = [.. island.Cleared.Select(reference => new ClearEdit(island.Location, reference, Cleared: false))];
        if (restored.Length == 0)
            return BuildRefusal.NothingToUndo;

        foreach (var each in restored)
            island.Restore(each.Location, each.RefId);

        change = new BuildChange([]) { Clears = restored };
        return BuildRefusal.None;
    }

    private static bool MayClear(Island island, uint reference) => !island.IsCleared(reference) && !IslandLocations.Without(island.Location).Contains(reference);

    // Makes a recorded change again, or with reversed takes it back, as far as the island still allows: a piece someone
    // else removed or moved since is left out, and so is one that would stand over the island's limit. One that has no
    // room on the island, made smaller since, has the whole change refused and nothing done: left out, it would be gone
    // from the builder's undo for good. A piece is taken
    // away or moved only where it stands as the change left it: one another builder moved since is theirs to take back.
    // A reference of the game's world is cleared or brought back only at the location the change was made at: the
    // island moved since, it is not there to show it, and the change is left as it is for that place.
    // What was done comes back as the change made, with nothing in it when the island allowed none of it.
    public BuildRefusal TryReplay(Island island, BuildChange recorded, bool reversed, out BuildChange change)
    {
        var wanted = reversed ? recorded.Reverse() : recorded;
        var shape = ShapeOf(island);
        if (wanted.Edits.Any(edit => edit.After is { } stood && !shape.Contains(stood.Spot.Position) && MayStand(island, edit.Before, stood)))
        {
            change = Nothing;
            return BuildRefusal.NoRoomForUndo;
        }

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

        var clears = new List<ClearEdit>(wanted.Clears.Count);
        foreach (var clear in wanted.Clears)
        {
            if (clear.Location != island.Location)
                continue;

            var done = clear.Cleared
                ? MayClear(island, clear.RefId) && island.Cleared.Count < WorldRefs.MostCleared && island.Clear(clear.Location, clear.RefId)
                : island.Restore(clear.Location, clear.RefId);
            if (done)
                clears.Add(clear);
        }

        change = new BuildChange(edits) { Clears = clears };
        return change.IsEmpty ? BuildRefusal.NothingToUndo : BuildRefusal.None;
    }

    // Whether the island, its room aside, lets a recorded edit stand this piece: it is gone, or stands as the edit left it.
    private static bool MayStand(Island island, StandingPiece? before, StandingPiece stood) =>
        before is { } from ? island.TryFind(from.Id, out var now) && now == from : !island.TryFind(stood.Id, out _);

    private static readonly BuildChange Nothing = new([]);
}
