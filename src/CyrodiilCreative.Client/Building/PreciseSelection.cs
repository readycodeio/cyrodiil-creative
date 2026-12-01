namespace CyrodiilCreative.Client.Building;

// The pieces picked in the precise tool, in the order they were picked: the last is the one the gizmo's own axes follow.
internal sealed class PreciseSelection
{
    private readonly List<long> _ids = [];

    private readonly HashSet<long> _held = [];

    // Another number after every change of what is picked, so what shows of it is worked out anew only then.
    public int Version { get; private set; }

    public IReadOnlyList<long> Ids => _ids;

    public int Count => _ids.Count;

    public long? Last => _ids.Count > 0 ? _ids[^1] : null;

    public bool Contains(long id) => _held.Contains(id);

    public void Add(long id)
    {
        if (!_held.Add(id))
            return;

        _ids.Add(id);
        Version++;
    }

    public bool Remove(long id)
    {
        if (!_held.Remove(id))
            return false;

        _ids.Remove(id);
        Version++;
        return true;
    }

    public void Clear()
    {
        if (_ids.Count == 0)
            return;

        _ids.Clear();
        _held.Clear();
        Version++;
    }

    // These pieces and no others.
    public void Replace(IEnumerable<long> ids)
    {
        _ids.Clear();
        _held.Clear();
        foreach (var id in ids)
        {
            if (_held.Add(id))
                _ids.Add(id);
        }

        Version++;
    }

    // A picked piece has another id from now, and keeps its place.
    public void Rename(long was, long now)
    {
        var at = _ids.IndexOf(was);
        if (at < 0)
            return;

        _ids[at] = now;
        _held.Remove(was);
        _held.Add(now);
        Version++;
    }

    // Lets go of every piece that is no longer there.
    public void Keep(Func<long, bool> isThere)
    {
        if (_ids.RemoveAll(id => !isThere(id)) == 0)
            return;

        _held.IntersectWith(_ids);
        Version++;
    }
}
