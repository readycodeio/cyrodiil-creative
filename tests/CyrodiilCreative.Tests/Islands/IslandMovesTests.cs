using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Islands;

// An island moved to another location by its owner (IslandMoves), on the real sessions and store, and where an island
// stands by its location (IslandSettings.SiteOf).
public sealed class IslandMovesTests : IDisposable
{
    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly PlayerId Bob = PlayerIds.Number(2);

    private readonly TempFolder _folder = new();

    private readonly IslandStore _store;

    private readonly IslandSessions _sessions;

    private readonly IslandMoves _moves;

    private readonly List<IslandSession> _travelled = [];

    private readonly Guid _owner = Guid.NewGuid();

    private readonly Guid _guest = Guid.NewGuid();

    private readonly IslandSession _session;

    public IslandMovesTests()
    {
        _store = new IslandStore(Path.Combine(_folder.Path, "islands.sqlite"), new ListLogger());
        _sessions = new IslandSessions(_store);
        _moves = new IslandMoves(_sessions, _store.SaveLocation, _store.SaveArrival, _travelled.Add);
        _session = _sessions.Enter(Ann, _owner);
        _sessions.Enter(Bob, _guest, _owner);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public void The_owner_moves_the_island_to_a_location_which_is_kept_and_everyone_on_it_travels()
    {
        var piece = new StandingPiece(_store.TakeNextPieceId(), "StoneWall01", new(new Vector3(300f, 0f, 0f), Vector3.Zero, 1f));
        _session.Island.Stand(piece);

        Assert.Equal(BuildRefusal.None, _moves.Move(Ann, _owner, "kvatch"));

        Assert.Equal("kvatch", _session.Island.Location);
        Assert.Equal([_session], _travelled);
        Assert.Equal("kvatch", _store.LoadOrCreate(_owner).Location);
        // Its pieces are measured from its origin: nothing of them changes
        Assert.Equal(piece, Assert.Single(_session.Island.Pieces));
        Assert.Equal([Ann, Bob], _session.Visitors);
    }

    [Fact]
    public void A_move_back_to_from_scratch_is_a_move_as_any_other()
    {
        _moves.Move(Ann, _owner, "bruma");

        Assert.Equal(BuildRefusal.None, _moves.Move(Ann, _owner, IslandLocations.Scratch));

        Assert.Equal(IslandLocations.Scratch, _session.Island.Location);
        Assert.Equal(2, _travelled.Count);
        Assert.Equal(IslandLocations.Scratch, _store.LoadOrCreate(_owner).Location);
    }

    // The spot the owner set stood on the ground the island had: on other ground it may be in a hill or in the air.
    [Fact]
    public void Where_arrivals_stand_is_the_locations_own_again_after_a_move()
    {
        _session.Island.Arrival = new ArrivalSpot(new Vector3(500f, 500f, 15f), 90f);
        _store.SaveArrival(_session.Island.Id, _session.Island.Arrival);

        _moves.Move(Ann, _owner, "kvatch");

        Assert.Null(_session.Island.Arrival);
        Assert.Null(_store.LoadOrCreate(_owner).Arrival);
    }

    [Fact]
    public void The_location_the_island_stands_at_already_moves_nobody()
    {
        Assert.Equal(BuildRefusal.None, _moves.Move(Ann, _owner, IslandLocations.Scratch));
        _moves.Move(Ann, _owner, "kvatch");

        Assert.Equal(BuildRefusal.None, _moves.Move(Ann, _owner, "kvatch"));

        Assert.Single(_travelled);
    }

    [Fact]
    public void Nobody_but_the_owner_on_their_island_moves_it_and_never_to_a_location_the_server_does_not_know()
    {
        Assert.Equal(BuildRefusal.NotYours, _moves.Move(Bob, _guest, "kvatch"));
        Assert.Equal(BuildRefusal.NotYours, _moves.Move(PlayerIds.Number(9), _owner, "kvatch"));
        Assert.Equal(BuildRefusal.Malformed, _moves.Move(Ann, _owner, "Kvatch"));
        Assert.Equal(BuildRefusal.Malformed, _moves.Move(Ann, _owner, null));

        Assert.Equal(IslandLocations.Scratch, _session.Island.Location);
        Assert.Empty(_travelled);
    }

    [Fact]
    public void An_island_from_scratch_stands_on_its_slab_where_the_config_says_and_one_at_a_location_on_the_land_there()
    {
        var settings = new IslandSettings { OriginX = 100f, OriginY = 200f, OriginZ = 300f, ArrivalHeight = 15f };
        Assert.True(IslandLocations.TryFind("kvatch", out var kvatch));

        var scratch = settings.SiteOf(IslandLocations.Scratch);
        var unknown = settings.SiteOf("atlantis");
        var there = settings.SiteOf("kvatch");

        Assert.Equal(new IslandSite("L_Tamriel", new IslandFrame(new Vector3(100f, 200f, 300f), settings.Shape), new Vector3(0f, 0f, 15f), null, HasSlab: true), scratch);
        Assert.Equal(scratch, unknown);
        Assert.Equal(new IslandSite(kvatch.Area, new IslandFrame(kvatch.Spot, settings.Shape), new Vector3(0f, 0f, IslandLocations.ArrivalLift), kvatch.Yaw, HasSlab: false), there);
        // An arrival there counts as on the island, and may stand there
        Assert.True(settings.Shape.Contains(there.Arrival));
        Assert.True(settings.Shape.IsArrivalSpot(there.Arrival, there.HasSlab));
    }
}
