using System.Diagnostics.CodeAnalysis;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Client.Islands;

// A piece as the draft holds it. Id: the server's, or below zero for one the builder stood that the server has not
// named yet.
internal readonly record struct DraftPiece(long Id, string Key, PieceSpot Spot);

internal enum DraftKind
{
    Place,
    Move,
    Remove,
}

// Something to ask of the server now. Keys for a placement, spots for a placement or a move.
internal readonly record struct DraftAsk(DraftKind Kind, int Tag, long[] Ids, string[] Keys, PieceSpot[] Spots);

// A piece the builder stood that took the server's id: the id it had in the draft, then the server's.
internal readonly record struct DraftRename(long Was, long Now);

// What a step of the draft did: pieces that took the server's id (the old id, then the new), every id whose piece may
// show differently from now, and what is to be asked of the server.
internal sealed class DraftOutcome
{
    public List<DraftRename> Renamed { get; } = [];

    public HashSet<long> Touched { get; } = [];

    public List<DraftAsk> ToSend { get; } = [];
}

// The island as the builder is to see it: what the server said, with the builder's own changes that the server has not
// answered laid over it in the order they were made. A change shows at once. The server's answer to it carries its
// tag: the change then goes, and the server's word stands in its place. Refused, it goes the same way, and what shows
// falls back to what the server holds. So an answer to an older change never undoes a newer one, and a change another
// builder made meanwhile is never lost under one of the builder's own.
//
// A change to a piece the server has not named yet (a copy moved or removed at once) waits here, and is asked of the
// server once the server has named the piece.
//
// It holds no meshes: whoever shows the island reads the outcome of each step.
internal sealed class IslandDraft
{
    private readonly Dictionary<long, DraftPiece> _held = [];

    private readonly Dictionary<long, DraftPiece> _shown = [];

    private readonly List<Change> _unanswered = [];

    private long _lastOwnId;

    private int _lastTag;

    public int Count => _shown.Count;

    public IReadOnlyCollection<DraftPiece> Pieces => _shown.Values;

    public bool TryFind(long id, out DraftPiece piece) => _shown.TryGetValue(id, out piece);

    // The server sent the island whole: it is the truth, and what the builder changed ahead of an answer is forgotten.
    public DraftOutcome Reset(IEnumerable<DraftPiece> pieces)
    {
        var outcome = new DraftOutcome();
        outcome.Touched.UnionWith(_shown.Keys);
        _held.Clear();
        _unanswered.Clear();
        foreach (var piece in pieces)
        {
            _held[piece.Id] = piece;
            outcome.Touched.Add(piece.Id);
        }

        return Show(outcome);
    }

    // New pieces of the builder's own, under ids of this game's until the server names them.
    public DraftOutcome Place(IReadOnlyList<string> keys, IReadOnlyList<PieceSpot> spots, out long[] ids)
    {
        ids = new long[keys.Count];
        for (var index = 0; index < ids.Length; index++)
            ids[index] = --_lastOwnId;

        return Make(new Change(DraftKind.Place, ++_lastTag, ids, [.. keys], [.. spots]));
    }

    // Pieces to where the builder moved them. Those that show there already are left out. Null when none moved.
    public DraftOutcome? Move(IReadOnlyList<long> ids, IReadOnlyList<PieceSpot> spots)
    {
        var moved = new List<long>();
        var to = new List<PieceSpot>();
        for (var index = 0; index < ids.Count; index++)
        {
            if (!_shown.TryGetValue(ids[index], out var piece) || piece.Spot == spots[index])
                continue;

            moved.Add(ids[index]);
            to.Add(spots[index]);
        }

        return moved.Count == 0 ? null : Make(new Change(DraftKind.Move, ++_lastTag, [.. moved], [], [.. to]));
    }

    // Pieces the builder took away. Null when none of them shows.
    public DraftOutcome? Remove(IReadOnlyList<long> ids)
    {
        long[] gone = [.. ids.Where(_shown.ContainsKey).Distinct()];
        return gone.Length == 0 ? null : Make(new Change(DraftKind.Remove, ++_lastTag, gone, [], []));
    }

    // Pieces stand on the island from now. With one of the builder's own tags they are the ones the builder stood,
    // which take the server's ids, in every change that waits as well.
    public DraftOutcome OnPlaced(int tag, long[] ids, string[] keys, PieceSpot[] spots)
    {
        var outcome = new DraftOutcome();
        if (TryAnswer(tag, DraftKind.Place, outcome, out var own))
        {
            for (var index = 0; index < own.Ids.Length && index < ids.Length; index++)
            {
                outcome.Renamed.Add(new DraftRename(own.Ids[index], ids[index]));
                foreach (var change in _unanswered)
                    change.Rename(own.Ids[index], ids[index]);
            }
        }

        for (var index = 0; index < ids.Length; index++)
        {
            _held[ids[index]] = new DraftPiece(ids[index], keys[index], spots[index]);
            outcome.Touched.Add(ids[index]);
        }

        return Show(AskWhatWaited(outcome));
    }

    public DraftOutcome OnMoved(int tag, long[] ids, PieceSpot[] spots)
    {
        var outcome = new DraftOutcome();
        TryAnswer(tag, DraftKind.Move, outcome, out _);
        for (var index = 0; index < ids.Length; index++)
        {
            if (_held.TryGetValue(ids[index], out var piece))
                _held[ids[index]] = piece with { Spot = spots[index] };

            outcome.Touched.Add(ids[index]);
        }

        return Show(outcome);
    }

    public DraftOutcome OnRemoved(int tag, long[] ids)
    {
        var outcome = new DraftOutcome();
        TryAnswer(tag, DraftKind.Remove, outcome, out _);
        foreach (var id in ids)
        {
            _held.Remove(id);
            outcome.Touched.Add(id);
        }

        return Show(outcome);
    }

    // The server did not make the change with this tag. Null for a tag that names no change of the builder's that still
    // waits (an undo, or a change answered already).
    public DraftOutcome? OnRefused(int tag)
    {
        var at = _unanswered.FindIndex(change => change.Tag == tag);
        if (at < 0)
            return null;

        var refused = _unanswered[at];
        _unanswered.RemoveAt(at);
        var outcome = new DraftOutcome();
        outcome.Touched.UnionWith(refused.Ids);
        if (refused.Kind == DraftKind.Place)
        {
            // Pieces that never came to be: whatever was to be done with them goes too.
            foreach (var change in _unanswered)
                change.Forget(refused.Ids);

            _unanswered.RemoveAll(change => change.Ids.Length == 0);
        }

        return Show(AskWhatWaited(outcome));
    }

    private DraftOutcome Make(Change change)
    {
        _unanswered.Add(change);
        var outcome = new DraftOutcome();
        outcome.Touched.UnionWith(change.Ids);
        return Show(AskWhatWaited(outcome));
    }

    // The builder's change with this tag, answered by the server and so no longer laid over what the server holds.
    private bool TryAnswer(int tag, DraftKind kind, DraftOutcome outcome, [NotNullWhen(true)] out Change? answered)
    {
        var at = _unanswered.FindIndex(change => change.Tag == tag && change.Kind == kind);
        if (at < 0)
        {
            answered = null;
            return false;
        }

        answered = _unanswered[at];
        _unanswered.RemoveAt(at);
        outcome.Touched.UnionWith(answered.Ids);
        return true;
    }

    // A change is asked of the server once the server knows every piece it names: a placement at once.
    private DraftOutcome AskWhatWaited(DraftOutcome outcome)
    {
        foreach (var change in _unanswered)
        {
            if (change.Asked || (change.Kind != DraftKind.Place && change.Ids.Any(id => id < 0)))
                continue;

            change.Asked = true;
            outcome.ToSend.Add(new DraftAsk(change.Kind, change.Tag, [.. change.Ids], change.Keys, [.. change.Spots]));
        }

        return outcome;
    }

    // What shows of every touched piece: what the server holds, then each change that waits, in order.
    private DraftOutcome Show(DraftOutcome outcome)
    {
        foreach (var id in outcome.Touched)
        {
            DraftPiece? piece = _held.TryGetValue(id, out var held) ? held : null;
            foreach (var change in _unanswered)
            {
                var at = Array.IndexOf(change.Ids, id);
                if (at < 0)
                    continue;

                piece = change.Kind switch
                {
                    DraftKind.Place => new DraftPiece(id, change.Keys[at], change.Spots[at]),
                    DraftKind.Move => piece is { } standing ? standing with { Spot = change.Spots[at] } : null,
                    DraftKind.Remove => null,
                };
            }

            if (piece is { } shown)
                _shown[id] = shown;
            else
                _shown.Remove(id);
        }

        return outcome;
    }

    // A change of the builder's the server has not answered. A placement holds a key and a spot for each id, a move a
    // spot for each, a removal the ids alone.
    private sealed class Change(DraftKind kind, int tag, long[] ids, string[] keys, PieceSpot[] spots)
    {
        public DraftKind Kind { get; } = kind;

        public int Tag { get; } = tag;

        public long[] Ids { get; private set; } = ids;

        public string[] Keys { get; } = keys;

        public PieceSpot[] Spots { get; private set; } = spots;

        public bool Asked { get; set; }

        public void Rename(long was, long now)
        {
            var at = Array.IndexOf(Ids, was);
            if (at >= 0)
                Ids[at] = now;
        }

        // Only a move or a removal is cut short: a placement goes whole.
        public void Forget(long[] gone)
        {
            if (!Ids.Any(gone.Contains))
                return;

            var kept = Enumerable.Range(0, Ids.Length).Where(index => !gone.Contains(Ids[index])).ToArray();
            if (Kind == DraftKind.Move)
                Spots = [.. kept.Select(index => Spots[index])];

            Ids = [.. kept.Select(index => Ids[index])];
        }
    }
}
