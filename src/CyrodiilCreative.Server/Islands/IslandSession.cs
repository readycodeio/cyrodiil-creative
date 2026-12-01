using CyrodiilCreative.Server.Building;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Islands;

// An island in use: the island, the world of its own it stands in, and who is on it. A builder's history lasts while
// they stay.
internal sealed class IslandSession(Island island)
{
    private readonly Dictionary<PlayerId, BuildHistory> _histories = [];

    private readonly HashSet<PlayerId> _visitors = [];

    public Island Island { get; } = island;

    // The platform's dimension the island stands in, once its first visitor was put in one (IslandWorlds).
    public DimensionId? World { get; set; }

    public IReadOnlyCollection<PlayerId> Visitors => _visitors;

    public bool IsEmpty => _visitors.Count == 0;

    // Only the island's owner builds on it.
    public bool MayBuild(Guid account) => account == Island.Owner;

    public void Add(PlayerId visitor) => _visitors.Add(visitor);

    public void Remove(PlayerId visitor)
    {
        _visitors.Remove(visitor);
        _histories.Remove(visitor);
    }

    public BuildHistory HistoryOf(PlayerId visitor) =>
        _histories.TryGetValue(visitor, out var history) ? history : _histories[visitor] = new BuildHistory();
}
