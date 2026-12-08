using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Islands;

// An island moved to another location by its owner (IslandLocations), or back to from scratch. Its pieces are measured
// from its origin, so each stands as it stood from the island's middle, on other ground: nothing of them is changed,
// and moved back the island is as it was. Its weather, its slab's ground, its backups and who may come stay too. Where
// its arrivals stand does not: a spot the owner set stood on the ground the island had, and is the location's own
// again. Everyone on the island goes along (travel: IslandGate.Travel). Update thread only.
internal sealed class IslandMoves(IslandSessions sessions, Action<long, string> saveLocation, Action<long, ArrivalSpot?> saveArrival, Action<IslandSession> travel)
{
    // Refused to anyone but the owner on their own island, and for a key the server does not know. The location the
    // island stands at already changes nothing, and nobody travels.
    public BuildRefusal Move(PlayerId owner, Guid account, string? location)
    {
        if (!sessions.TryFind(owner, out var session) || session.Island.Owner != account)
            return BuildRefusal.NotYours;

        if (location is null || !IslandLocations.IsKnown(location))
            return BuildRefusal.Malformed;

        var island = session.Island;
        if (island.Location == location)
            return BuildRefusal.None;

        island.Location = location;
        saveLocation(island.Id, location);
        if (island.Arrival is not null)
        {
            island.Arrival = null;
            saveArrival(island.Id, null);
        }

        travel(session);
        return BuildRefusal.None;
    }
}
