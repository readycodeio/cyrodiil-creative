using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server.Building;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Islands;

// An island in use: the island, where it stands, the world of its own it stands in, and who is on it, each by their
// player number. A builder's history lasts while they stay.
internal sealed class Room(Island island, IslandFrame frame)
{
    private readonly Dictionary<ushort, BuildHistory> _histories = [];

    private readonly HashSet<ushort> _visitors = [];

    public Island Island { get; } = island;

    public IslandFrame Frame { get; } = frame;

    // The platform's dimension the island stands in, once its first visitor was put in one (IslandWorlds).
    public DimensionId? World { get; set; }

    public IReadOnlyCollection<ushort> Visitors => _visitors;

    public bool IsEmpty => _visitors.Count == 0;

    // Only the island's owner builds on it, for now.
    public bool MayBuild(Guid account) => account == Island.Owner;

    public void Add(ushort visitor) => _visitors.Add(visitor);

    public void Remove(ushort visitor)
    {
        _visitors.Remove(visitor);
        _histories.Remove(visitor);
    }

    public BuildHistory HistoryOf(ushort visitor) =>
        _histories.TryGetValue(visitor, out var history) ? history : _histories[visitor] = new BuildHistory();
}
