using System.Numerics;
using CyrodiilCreative.Common.Islands;

namespace CyrodiilCreative.Server.Islands;

// Where arrivals on an island stand, in the island's own measures, and the way they look: a yaw in degrees.
internal readonly record struct ArrivalSpot(Vector3 Position, float Yaw);

// An account the owner barred from the island, with the nickname it was last seen with, and when it was barred.
internal readonly record struct IslandBar(Guid Account, string Nickname, DateTimeOffset BarredAt);

// An account the owner lets build on the island, with the nickname it was last seen with, and when it was let: while the
// owner is away too, unless the island says otherwise (Island.CoBuildersAlone).
internal readonly record struct IslandCoBuilder(Guid Account, string Nickname, DateTimeOffset AddedAt);

// One player's island as the server holds it while anyone is on it: whose it is, every piece standing on it, the
// weather it is held in, the ground its slab is laid with, the location it stands at, what of the game's own world it
// stands without there, who may come onto it and build on it, and where they arrive. Update thread only.
internal sealed class Island(long id, Guid owner, IEnumerable<StandingPiece> pieces, string weather = IslandWeathers.TheGames)
{
    private readonly Dictionary<long, StandingPiece> _pieces = pieces.ToDictionary(piece => piece.Id);

    // The references of the game's own world its builders cleared (WorldRefs), by ref id, for each location it stood at
    // when they did: a reference of one place means nothing at another, and moved back, the island stands without the
    // same ones again.
    private readonly Dictionary<string, HashSet<uint>> _cleared = [];

    public long Id { get; } = id;

    // The ReadyM account the island belongs to.
    public Guid Owner { get; } = owner;

    // The nickname its owner was last seen with, empty for none: what its guests call it.
    public string OwnerName { get; set; } = "";

    // An IslandWeathers key: the empty one for the game's own weather.
    public string Weather { get; set; } = weather;

    // An IslandGrounds key: the empty one for the plain slab.
    public string Ground { get; set; } = IslandGrounds.Plain;

    // How many hours the island's sky is ahead of the world's clock (IslandHours): none for the world's own time.
    public float HourShift { get; set; } = IslandHours.NoShift;

    // An IslandSizes key: the empty one for the usual size.
    public string Size { get; set; } = IslandSizes.Usual;

    // An IslandLocations key: the empty one for from scratch, on a slab over the sea.
    public string Location { get; set; } = IslandLocations.Scratch;

    // Who may come onto it besides its owner. A new island is private.
    public AccessMode Access { get; set; } = AccessMode.Private;

    // Where arrivals stand: null for over the middle of the slab, or at the location's own spot.
    public ArrivalSpot? Arrival { get; set; }

    // The accounts barred from it, by account.
    public Dictionary<Guid, IslandBar> Bars { get; } = [];

    // The accounts that build on it, by account.
    public Dictionary<Guid, IslandCoBuilder> CoBuilders { get; } = [];

    // Its co-builders come onto it and build while its owner is away too. On unless the owner turns it off: then they
    // build only while the owner is on it, and come onto an island by invitation only then.
    public bool CoBuildersAlone { get; set; } = true;

    public int Count => _pieces.Count;

    public IReadOnlyCollection<StandingPiece> Pieces => _pieces.Values;

    public bool TryFind(long pieceId, out StandingPiece piece) => _pieces.TryGetValue(pieceId, out piece);

    // Stands the piece, in place of the one with its id if there is one.
    public void Stand(StandingPiece piece) => _pieces[piece.Id] = piece;

    public bool Remove(long pieceId) => _pieces.Remove(pieceId);

    // What it stands without at the location it stands at now, by its builders' doing.
    public IReadOnlyCollection<uint> Cleared => _cleared.TryGetValue(Location, out var refs) ? refs : [];

    public bool IsCleared(uint refId) => _cleared.TryGetValue(Location, out var refs) && refs.Contains(refId);

    // False when it stood without the reference there already.
    public bool Clear(string location, uint refId)
    {
        if (!_cleared.TryGetValue(location, out var refs))
            _cleared[location] = refs = [];

        return refs.Add(refId);
    }

    // The reference stands at that location again. False when it was not cleared there.
    public bool Restore(string location, uint refId) => _cleared.TryGetValue(location, out var refs) && refs.Remove(refId);
}
