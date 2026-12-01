namespace CyrodiilCreative.Server.Building;

// One builder's changes on one island, newest last, for Undo and Redo. It lasts while the builder is on the island.
internal sealed class BuildHistory(int depth = BuildHistory.DefaultDepth)
{
    public const int DefaultDepth = 100;

    private readonly LinkedList<BuildChange> _done = [];

    private readonly Stack<BuildChange> _undone = [];

    public int UndoCount => _done.Count;

    public int RedoCount => _undone.Count;

    // A new change: what was taken back before it can no longer be made again.
    public void Record(BuildChange change)
    {
        _undone.Clear();
        Push(change);
    }

    public bool TryPeekUndo(out BuildChange change)
    {
        change = _done.Last?.Value!;
        return _done.Last is not null;
    }

    public bool TryPeekRedo(out BuildChange change) => _undone.TryPeek(out change!);

    // The newest change was taken back, as far as the island allowed: that much of it can be made again.
    public void MarkUndone(BuildChange takenBack)
    {
        if (_done.Last is null)
            return;

        _done.RemoveLast();
        _undone.Push(takenBack.Reverse());
    }

    // The change last taken back was made again, as far as the island allowed: that much of it can be taken back.
    public void MarkRedone(BuildChange madeAgain)
    {
        if (_undone.TryPop(out _))
            Push(madeAgain);
    }

    // The newest change can no longer be taken back (another builder undid its pieces): it goes, and the one before it
    // is next.
    public void DropUndo()
    {
        if (_done.Last is not null)
            _done.RemoveLast();
    }

    public void DropRedo() => _undone.TryPop(out _);

    private void Push(BuildChange change)
    {
        _done.AddLast(change);
        if (_done.Count > depth)
            _done.RemoveFirst();
    }
}
