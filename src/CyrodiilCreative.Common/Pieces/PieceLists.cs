namespace CyrodiilCreative.Common.Pieces;

// The pieces an account keeps at hand, by catalogue key: its favourites, the newest first, and the pieces it placed
// last, the last first. The server keeps them for every machine the account plays on; the game keeps the copy it was
// sent, and stars at once by the same rules.
public sealed class PieceLists
{
    public const int MostFavourites = 200;

    public const int MostRecent = 50;

    private readonly List<string> _favourites;

    private readonly List<string> _recent;

    public PieceLists()
        : this([], [])
    {
    }

    public PieceLists(IEnumerable<string> favourites, IEnumerable<string> recent)
    {
        _favourites = [.. favourites.Distinct(StringComparer.Ordinal).Take(MostFavourites)];
        _recent = [.. recent.Distinct(StringComparer.Ordinal).Take(MostRecent)];
    }

    public IReadOnlyList<string> Favourites => _favourites;

    public IReadOnlyList<string> Recent => _recent;

    // A piece starred, at the top, or not. False when the favourites are full: nothing changes then.
    public bool TrySetFavourite(string key, bool on)
    {
        var index = _favourites.IndexOf(key);
        if (!on || index >= 0)
        {
            if (!on && index >= 0)
                _favourites.RemoveAt(index);

            return true;
        }

        if (_favourites.Count >= MostFavourites)
            return false;

        _favourites.Insert(0, key);
        return true;
    }

    // Pieces placed, in the order placed: each goes to the top, once, and the oldest falls off the end. Whether the list
    // changed.
    public bool Use(IEnumerable<string> keys)
    {
        var changed = false;
        foreach (var key in keys)
        {
            if (_recent.Count > 0 && _recent[0] == key)
                continue;

            _recent.Remove(key);
            _recent.Insert(0, key);
            changed = true;
        }

        if (_recent.Count > MostRecent)
            _recent.RemoveRange(MostRecent, _recent.Count - MostRecent);

        return changed;
    }
}
