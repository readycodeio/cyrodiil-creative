namespace CyrodiilCreative.Common.Players;

// Who has just taken off, for the effect a flight begins with: of the players seen each time, those who fly now and were
// seen on foot the times before, at least as many times running as it takes to be settled there. One seen for the
// first time in flight has taken off from nowhere, as far as this game knows (this game loaded). And one who comes
// onto the island is seen on foot for a moment before the server holds them where they arrive, which is no take-off
// either: hence the times running.
public sealed class TakeOffs<TPlayer>(int settledAfter)
    where TPlayer : notnull
{
    // How many times running each player in view was seen on foot: 0 for one in flight.
    private readonly Dictionary<TPlayer, int> _onFoot = [];
    private readonly List<TPlayer> _gone = [];

    // The players in view now and whether each flies: who took off since the last time, into took.
    public void See(IReadOnlyList<(TPlayer Player, bool Flying)> seen, List<TPlayer> took)
    {
        took.Clear();
        foreach (var (player, flying) in seen)
        {
            var times = _onFoot.GetValueOrDefault(player);
            if (flying && times >= settledAfter)
                took.Add(player);

            _onFoot[player] = flying ? 0 : times + 1;
        }

        // One no longer in view is forgotten, and is new when they are seen again.
        _gone.Clear();
        foreach (var player in _onFoot.Keys)
        {
            var still = false;
            foreach (var (each, _) in seen)
                still |= EqualityComparer<TPlayer>.Default.Equals(each, player);

            if (!still)
                _gone.Add(player);
        }

        foreach (var player in _gone)
            _onFoot.Remove(player);
    }

    // A load: everyone is seen anew.
    public void Forget() => _onFoot.Clear();
}
