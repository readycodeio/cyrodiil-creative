using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Islands;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Building;

// What the server tells the games of a change (CreativeContracts).
internal interface IBuildAnswers
{
    void Refused(PlayerId builder, int tag, BuildRefusal refusal);

    void Placed(PlayerId to, long island, int tag, long[] ids, string[] keys, float[] numbers);

    void Moved(PlayerId to, long island, int tag, long[] ids, float[] numbers);

    void Removed(PlayerId to, long island, int tag, long[] ids);

    // The island's weather changed: it goes on the island's world and to everyone on it.
    void WeatherSet(IslandSession session);

    // The ground of the island's slab changed: it goes to everyone on it.
    void GroundSet(IslandSession session);

    // The island's time of day changed: its shift goes to everyone on it.
    void HourSet(IslandSession session);

    // The island is smaller or larger: its size and frame go to everyone on it.
    void SizeSet(IslandSession session);

    // The builder placed pieces of these keys, in this order: the account's recent pieces take them.
    void Used(PlayerId builder, string[] keys);
}

// A change a builder asks for, from the ask to the answer: it is checked and made (BuildDesk), written, kept for the
// builder's undo, and told to everyone on the island as it happens. The tag goes back to the builder alone. Who builds
// is the island's owner, and a co-builder as the island lets them (IslandSession.MayBuild); each one's undo takes back
// their own changes alone. Nobody builds while on their way to another island (onTheWay: a visit, the way home, sent
// home, the island moved to another location, until their game asks for the island it loaded): a piece is placed in
// an island's own measures, so what their game, still on the island they leave, asks would land on the one they go
// to. What a builder's own hand stood and took away
// is counted for their account (built: the builder, pieces placed, pieces removed), an undo or a redo for neither.
// A builder also clears references of the game's own world (WorldRefs): a change as any other, written, kept for
// their undo with the rest, and said to whoever takes them out of the island's world (cleared: the island in use and
// what was cleared or brought back).
// Update thread only.
internal sealed class IslandBuilds(
    IslandSessions sessions,
    BuildDesk desk,
    Action<long, BuildChange> save,
    Action<long, string> saveWeather,
    IBuildAnswers answers,
    Func<PlayerId, bool>? onTheWay = null,
    Action<PlayerId, int, int>? built = null,
    Action<long, string>? saveGround = null,
    Action<IslandSession, IReadOnlyList<ClearEdit>>? cleared = null,
    Action<long, float>? saveHourShift = null,
    Func<float>? worldHour = null,
    Action<long, string>? saveSize = null,
    Func<float>? clock = null)
{
    // The tag of a change no game asked for by a tag of its own: an undo or a redo, and what everyone else hears.
    public const int NoTag = 0;

    public void Place(PlayerId builder, Guid account, int tag, string[]? keys, float[]? numbers)
    {
        if (!TryFindOwn(builder, account, tag, out var session))
            return;

        var refusal = desk.TryPlace(session.Island, keys, numbers, out var change);
        Finish(builder, tag, session, refusal, change, record: true);

        // Only a placing of the builder's own uses a piece: an undo or a redo does not
        if (refusal == BuildRefusal.None && change.Placed.Any())
            answers.Used(builder, [.. change.Placed.Select(piece => piece.Key)]);
    }

    public void Move(PlayerId builder, Guid account, int tag, long[]? ids, float[]? numbers)
    {
        if (TryFindOwn(builder, account, tag, out var session) && WithinCoBuildersShare(builder, account, tag, session, ids))
            Finish(builder, tag, session, desk.TryMove(session.Island, ids, numbers, out var change), change, record: true);
    }

    public void Remove(PlayerId builder, Guid account, int tag, long[]? ids)
    {
        if (TryFindOwn(builder, account, tag, out var session) && WithinCoBuildersShare(builder, account, tag, session, ids))
            Finish(builder, tag, session, desk.TryRemove(session.Island, ids, out var change), change, record: true);
    }

    // The owner takes every piece off the island: one change, which their undo takes back. A co-builder may not, as they
    // remove no more than their share at once.
    public void RemoveAll(PlayerId builder, Guid account)
    {
        if (!TryFindOwn(builder, account, NoTag, out var session))
            return;

        if (account != session.Island.Owner)
        {
            answers.Refused(builder, NoTag, BuildRefusal.NotYours);
            return;
        }

        if (TakesWholeChange(builder, session, session.Island.Count))
            Finish(builder, NoTag, session, BuildRefusal.None, desk.RemoveAll(session.Island), record: true);
    }

    // Whether the island takes a change of this many pieces now (IslandSession.WholeChanges, by the server's clock). One
    // a message carries is held to nothing but what a game may ask at all.
    private bool TakesWholeChange(PlayerId builder, IslandSession session, int pieces)
    {
        if (pieces <= PieceWire.MostPerMessage || session.WholeChanges.TrySpend(clock?.Invoke() ?? 0f))
            return true;

        answers.Refused(builder, NoTag, BuildRefusal.TooSoon);
        return false;
    }

    // The owner holds the island in a weather (IslandWeathers), or gives it back to the game's own. It is no change of
    // pieces, so no undo takes it back. A co-builder may not: the island's settings are its owner's.
    public void SetWeather(PlayerId builder, Guid account, string? weather)
    {
        if (!TryFindOwn(builder, account, NoTag, out var session))
            return;

        if (account != session.Island.Owner)
        {
            answers.Refused(builder, NoTag, BuildRefusal.NotYours);
            return;
        }

        if (weather is null || !IslandWeathers.IsKnown(weather))
        {
            answers.Refused(builder, NoTag, BuildRefusal.Malformed);
            return;
        }

        if (session.Island.Weather == weather)
            return;

        session.Island.Weather = weather;
        saveWeather(session.Island.Id, weather);
        answers.WeatherSet(session);
    }

    // The owner lays the island's slab with a ground (IslandGrounds), or makes it plain again. As the weather, no change
    // of pieces, no undo, and the owner's alone.
    public void SetGround(PlayerId builder, Guid account, string? ground)
    {
        if (!TryFindOwn(builder, account, NoTag, out var session))
            return;

        if (account != session.Island.Owner)
        {
            answers.Refused(builder, NoTag, BuildRefusal.NotYours);
            return;
        }

        if (!IslandGrounds.IsKnown(ground))
        {
            answers.Refused(builder, NoTag, BuildRefusal.Malformed);
            return;
        }

        if (session.Island.Ground == ground)
            return;

        session.Island.Ground = ground!;
        saveGround?.Invoke(session.Island.Id, ground!);
        answers.GroundSet(session);
    }

    // The owner sets the island's time of day (IslandHours): its sky is from now as far ahead of the world's clock as
    // makes it that time on the island, and its day goes on from there. The empty key gives it the world's time
    // again. As the weather, no change of pieces, no undo, and the owner's alone.
    public void SetHour(PlayerId builder, Guid account, string? hour)
    {
        if (!TryFindOwn(builder, account, NoTag, out var session))
            return;

        if (account != session.Island.Owner)
        {
            answers.Refused(builder, NoTag, BuildRefusal.NotYours);
            return;
        }

        if (!IslandHours.IsKnown(hour))
        {
            answers.Refused(builder, NoTag, BuildRefusal.Malformed);
            return;
        }

        var shift = IslandHours.TryFind(hour, out var time) ? IslandHours.ShiftTo(time.Hour, worldHour?.Invoke() ?? 0f) : IslandHours.NoShift;
        if (session.Island.HourShift == shift)
            return;

        session.Island.HourShift = shift;
        saveHourShift?.Invoke(session.Island.Id, shift);
        answers.HourSet(session);
    }

    // The owner makes the island smaller or larger (IslandSizes). Never at the cost of a piece: a size some piece would
    // stand outside of is refused. As the weather, no change of pieces, no undo, and the owner's alone.
    public void SetSize(PlayerId builder, Guid account, string? size)
    {
        if (!TryFindOwn(builder, account, NoTag, out var session))
            return;

        var island = session.Island;
        if (account != island.Owner)
        {
            answers.Refused(builder, NoTag, BuildRefusal.NotYours);
            return;
        }

        if (!IslandSizes.IsKnown(size))
        {
            answers.Refused(builder, NoTag, BuildRefusal.Malformed);
            return;
        }

        if (island.Size == size)
            return;

        if (!desk.Fits(island, size!))
        {
            answers.Refused(builder, NoTag, BuildRefusal.PiecesOutside);
            return;
        }

        island.Size = size!;
        saveSize?.Invoke(island.Id, size!);
        answers.SizeSet(session);
    }

    // A builder clears a reference of the game's own world at the location the island stands at. One it stands without
    // already changes nothing, and nothing is said.
    public void Clear(PlayerId builder, Guid account, long refId, float[]? at)
    {
        if (TryFindOwn(builder, account, NoTag, out var session))
            Finish(builder, NoTag, session, desk.TryClear(session.Island, refId, at, out var change), change, record: true);
    }

    // The owner brings back everything cleared at the location the island stands at: one change, which their undo takes
    // back. A co-builder may not: they bring back what they cleared themselves, by their undo.
    public void RestoreAll(PlayerId builder, Guid account)
    {
        if (!TryFindOwn(builder, account, NoTag, out var session))
            return;

        if (account != session.Island.Owner)
        {
            answers.Refused(builder, NoTag, BuildRefusal.NotYours);
            return;
        }

        Finish(builder, NoTag, session, desk.TryRestoreAll(session.Island, out var change), change, record: true);
    }

    public void Undo(PlayerId builder, Guid account) => Replay(builder, account, undo: true);

    public void Redo(PlayerId builder, Guid account) => Replay(builder, account, undo: false);

    // The builder's newest change taken back, or the one last taken back made again. A change of which the island
    // allows nothing any more is passed over for the one before it, but for one the island has no room for since it was
    // made smaller: that one waits until it is larger, and the builder hears so.
    private void Replay(PlayerId builder, Guid account, bool undo)
    {
        if (!TryFindOwn(builder, account, NoTag, out var session))
            return;

        var history = session.HistoryOf(builder);
        while (undo ? history.TryPeekUndo(out var recorded) : history.TryPeekRedo(out recorded))
        {
            if (!TakesWholeChange(builder, session, recorded.Edits.Count))
                return;

            var refusal = desk.TryReplay(session.Island, recorded, reversed: undo, out var change);
            if (refusal == BuildRefusal.NoRoomForUndo)
            {
                answers.Refused(builder, NoTag, refusal);
                return;
            }

            if (refusal == BuildRefusal.None)
            {
                if (undo)
                    history.MarkUndone(change);
                else
                    history.MarkRedone(change);

                Finish(builder, NoTag, session, refusal, change, record: false);
                return;
            }

            if (undo)
                history.DropUndo();
            else
                history.DropRedo();
        }

        answers.Refused(builder, NoTag, BuildRefusal.NothingToUndo);
    }

    // A co-builder moves or removes at most VisitWire.MostPickedByCoBuilder pieces at once: the owner's undo does not take
    // their change back. Placing is not held to it, so a saved group of theirs stands whole.
    private bool WithinCoBuildersShare(PlayerId builder, Guid account, int tag, IslandSession session, long[]? ids)
    {
        if (account == session.Island.Owner || ids is null || ids.Length <= VisitWire.MostPickedByCoBuilder)
            return true;

        answers.Refused(builder, tag, BuildRefusal.TooMany);
        return false;
    }

    // The builder on an island they may build on now (IslandSession.MayBuild), and not on their way to another.
    private bool TryFindOwn(PlayerId builder, Guid account, int tag, out IslandSession session)
    {
        if (onTheWay?.Invoke(builder) == true)
        {
            session = null!;
            answers.Refused(builder, tag, BuildRefusal.OnTheWay);
            return false;
        }

        if (sessions.TryFind(builder, out var found) && found.MayBuild(account))
        {
            session = found;
            return true;
        }

        session = null!;
        answers.Refused(builder, tag, BuildRefusal.NotYours);
        return false;
    }

    private void Finish(PlayerId builder, int tag, IslandSession session, BuildRefusal refusal, BuildChange change, bool record)
    {
        if (refusal != BuildRefusal.None)
        {
            answers.Refused(builder, tag, refusal);
            return;
        }

        var island = session.Island.Id;

        // A move to where the pieces stand already changes nothing: the builder's game still hears that its tag is
        // answered. What was asked with no tag (a reference cleared already) waits for no answer.
        if (change.IsEmpty)
        {
            if (tag != NoTag)
                answers.Moved(builder, island, tag, [], []);

            return;
        }

        save(island, change);
        if (record)
        {
            session.HistoryOf(builder).Record(change);
            var stood = change.Placed.Count();
            var taken = change.Removed.Count();
            if (stood > 0 || taken > 0)
                built?.Invoke(builder, stood, taken);
        }

        answers.Tell(session, change, builder, tag);
        if (change.Clears.Count > 0)
            cleared?.Invoke(session, change.Clears);
    }
}

// Pieces as the messages carry them: their ids, their keys and the numbers of their stances (PieceWire).
internal static class PieceBatch
{
    public static void Write(IReadOnlyList<StandingPiece> pieces, out long[] ids, out string[] keys, out float[] numbers)
    {
        ids = new long[pieces.Count];
        keys = new string[pieces.Count];
        var spots = new PieceSpot[pieces.Count];
        for (var index = 0; index < pieces.Count; index++)
        {
            ids[index] = pieces[index].Id;
            keys[index] = pieces[index].Key;
            spots[index] = pieces[index].Spot;
        }

        numbers = PieceWire.Write(spots);
    }
}
