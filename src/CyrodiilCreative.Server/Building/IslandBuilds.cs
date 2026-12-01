using CyrodiilCreative.Common.Building;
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
}

// A change a builder asks for, from the ask to the answer: it is checked and made (BuildDesk), written, kept for the
// builder's undo, and told to everyone on the island as it happens. The tag goes back to the builder alone. Update
// thread only.
internal sealed class IslandBuilds(IslandSessions sessions, BuildDesk desk, Action<long, BuildChange> save, IBuildAnswers answers)
{
    // The tag of a change no game asked for by a tag of its own: an undo or a redo, and what everyone else hears.
    public const int NoTag = 0;

    public void Place(PlayerId builder, Guid account, int tag, string[]? keys, float[]? numbers)
    {
        if (TryFindOwn(builder, account, tag, out var session))
            Finish(builder, tag, session, desk.TryPlace(session.Island, keys, numbers, out var change), change, record: true);
    }

    public void Move(PlayerId builder, Guid account, int tag, long[]? ids, float[]? numbers)
    {
        if (TryFindOwn(builder, account, tag, out var session))
            Finish(builder, tag, session, desk.TryMove(session.Island, ids, numbers, out var change), change, record: true);
    }

    public void Remove(PlayerId builder, Guid account, int tag, long[]? ids)
    {
        if (TryFindOwn(builder, account, tag, out var session))
            Finish(builder, tag, session, desk.TryRemove(session.Island, ids, out var change), change, record: true);
    }

    public void Undo(PlayerId builder, Guid account) => Replay(builder, account, undo: true);

    public void Redo(PlayerId builder, Guid account) => Replay(builder, account, undo: false);

    // The builder's newest change taken back, or the one last taken back made again. A change of which the island
    // allows nothing any more is passed over for the one before it.
    private void Replay(PlayerId builder, Guid account, bool undo)
    {
        if (!TryFindOwn(builder, account, NoTag, out var session))
            return;

        var history = session.HistoryOf(builder);
        while (undo ? history.TryPeekUndo(out var recorded) : history.TryPeekRedo(out recorded))
        {
            var refusal = desk.TryReplay(session.Island, recorded, reversed: undo, out var change);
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

    private bool TryFindOwn(PlayerId builder, Guid account, int tag, out IslandSession session)
    {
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
        // answered.
        if (change.Edits.Count == 0)
        {
            answers.Moved(builder, island, tag, [], []);
            return;
        }

        save(island, change);
        if (record)
            session.HistoryOf(builder).Record(change);

        PieceBatch.Write([.. change.Placed], out var placedIds, out var placedKeys, out var placedNumbers);
        PieceBatch.Write([.. change.Moved], out var movedIds, out _, out var movedNumbers);
        long[] removed = [.. change.Removed];
        foreach (var visitor in session.Visitors)
        {
            var theirs = visitor == builder ? tag : NoTag;
            if (placedIds.Length > 0)
                answers.Placed(visitor, island, theirs, placedIds, placedKeys, placedNumbers);

            if (movedIds.Length > 0)
                answers.Moved(visitor, island, theirs, movedIds, movedNumbers);

            if (removed.Length > 0)
                answers.Removed(visitor, island, theirs, removed);
        }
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
