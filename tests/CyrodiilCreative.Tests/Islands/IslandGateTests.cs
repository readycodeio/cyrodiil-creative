using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Islands;

// What the server's host does to put a player on an island and to send one home (IslandGate), on the real sessions,
// store and worlds, with the platform's dimensions and kick stood in for.
public sealed class IslandGateTests : IDisposable
{
    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly PlayerId Bob = PlayerIds.Number(2);

    private readonly TempFolder _folder = new();

    private readonly ListLogger _log = new();

    private readonly FakeDimensions _dimensions = new();

    private readonly IslandStore _store;

    private readonly IslandSessions _sessions;

    private readonly IslandGate _gate;

    private readonly List<PlayerId> _kicked = [];

    private readonly Guid _owner = Guid.NewGuid();

    private readonly Visitor _ann;

    private readonly Visitor _bob = new(Bob, Guid.NewGuid());

    private readonly IslandSession _annsIsland;

    public IslandGateTests()
    {
        _store = new IslandStore(DatabasePath, _log);
        _sessions = new IslandSessions(_store);
        var worlds = new IslandWorlds(_dimensions, new FakeHiddenReferences(), _log);
        _gate = new IslandGate(_sessions, worlds, account => account == _owner ? "Valen" : "", _kicked.Add, _log);
        _ann = new Visitor(Ann, _owner);
        _annsIsland = _gate.Enter(_ann);
        worlds.Enter(Ann, _annsIsland);
        _annsIsland.Island.Access = AccessMode.Public;

        // Bob on Ann's island, in its world, as visiting would put him there.
        _bob.Island = _owner;
        Assert.Same(_annsIsland, _gate.Enter(_bob));
        worlds.Enter(Bob, _annsIsland);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    private string DatabasePath => Path.Combine(_folder.Path, "islands.sqlite");

    private bool IsOnAnnsIsland(PlayerId player) => _sessions.TryFind(player, out var session) && session == _annsIsland;

    [Fact]
    public void A_guest_sent_home_is_on_their_own_island_in_its_world_and_is_told_why_at_their_next_pawn()
    {
        _gate.SendHome(_bob, "Valen", HomeReason.SentHome);

        Assert.True(_sessions.TryFind(Bob, out var home));
        Assert.Equal(_bob.Account, home.Island.Owner);
        Assert.DoesNotContain(Bob, _annsIsland.Visitors);
        Assert.Equal(home.World, _dimensions.GetPlayerDimension(Bob));
        Assert.NotEqual(_annsIsland.World, home.World);
        Assert.Equal(_bob.Account, _bob.Island);
        Assert.True(_bob.ChangedIsland);
        Assert.Equal(new Dismissal("Valen", HomeReason.SentHome), _bob.SentHome);
        Assert.Empty(_kicked);
    }

    // Their own island is read before they leave Ann's: the read fails, and they are still on Ann's island and its list
    // of visitors, and kicked, since the island no longer lets them on.
    [Fact]
    public void A_guest_whose_own_island_cannot_be_read_is_kicked_and_stays_where_the_owner_sees_them()
    {
        using (new HeldFile(DatabasePath))
            _gate.SendHome(_bob, "Valen", HomeReason.MadePrivate);

        Assert.Equal([Bob], _kicked);
        Assert.True(IsOnAnnsIsland(Bob));
        Assert.Equal([Bob], _annsIsland.Guests);
        Assert.Null(_bob.SentHome);
        Assert.Contains(_log.Errors, line => line.Contains("could not be read, kicking"));
    }

    // The island moved to another location: everyone on it loads into its world made anew, as on a visit, and builds
    // nothing until their game has asked for the island there. Nobody leaves the island.
    [Fact]
    public void Everyone_on_an_island_that_moved_goes_along_into_its_world_made_anew()
    {
        var before = _annsIsland.World;
        _bob.SentHome = new Dismissal("Valen", HomeReason.SentHome);
        _bob.Arrival = new Arrival();

        _gate.Travel(_annsIsland, [_ann, _bob]);

        Assert.NotEqual(before, _annsIsland.World);
        Assert.Equal(_annsIsland.World, _dimensions.GetPlayerDimension(Ann));
        Assert.Equal(_annsIsland.World, _dimensions.GetPlayerDimension(Bob));
        Assert.True(IsOnAnnsIsland(Ann) && IsOnAnnsIsland(Bob));
        Assert.True(_ann.ChangedIsland && _bob.ChangedIsland);
        Assert.Null(_bob.SentHome);
        Assert.Null(_bob.Arrival);
        Assert.Empty(_kicked);
    }

    [Fact]
    public void One_the_platform_will_not_put_in_the_world_of_an_island_that_moved_is_kicked_and_the_rest_go()
    {
        _dimensions.Unknown.Add(Bob);

        _gate.Travel(_annsIsland, [_bob, _ann]);

        Assert.Equal([Bob], _kicked);
        Assert.Equal(_annsIsland.World, _dimensions.GetPlayerDimension(Ann));
    }

    [Fact]
    public void A_guest_the_platform_will_not_put_in_their_islands_world_is_kicked()
    {
        _dimensions.Unknown.Add(Bob);

        _gate.SendHome(_bob, "Valen", HomeReason.SentHome);

        Assert.Equal([Bob], _kicked);
    }

    // The island Bob is to be on made itself private while he was on it: as his game next asks for its island, he goes
    // home as one sent there, told why with the owner's nickname.
    [Fact]
    public void A_visitor_the_island_no_longer_lets_on_goes_home_and_is_told_why()
    {
        _annsIsland.Island.Access = AccessMode.Private;

        var home = _gate.Enter(_bob);

        Assert.Equal(_bob.Account, home.Island.Owner);
        Assert.False(IsOnAnnsIsland(Bob));
        Assert.Equal(_bob.Account, _bob.Island);
        Assert.True(_bob.ChangedIsland);
        Assert.Equal(new Dismissal("Valen", HomeReason.MadePrivate), _bob.SentHome);
        Assert.Empty(_kicked);
    }

    [Fact]
    public void A_barred_visitor_goes_home_as_one_sent_there()
    {
        _annsIsland.Island.Bars[_bob.Account] = new IslandBar(_bob.Account, "Martin", DateTimeOffset.UnixEpoch);

        _gate.Enter(_bob);

        Assert.Equal(new Dismissal("Valen", HomeReason.SentHome), _bob.SentHome);
    }

    // One refused before leaving home was never elsewhere: nothing to tell, and nothing to move at their next pawn.
    [Fact]
    public void A_visitor_refused_while_at_home_stays_there_with_nothing_to_tell()
    {
        _gate.SendHome(_bob, "Valen", HomeReason.SentHome);
        _bob.ChangedIsland = false;
        _bob.SentHome = null;
        _annsIsland.Island.Access = AccessMode.Private;
        _bob.Island = _owner;

        var home = _gate.Enter(_bob);

        Assert.Equal(_bob.Account, home.Island.Owner);
        Assert.Equal(_bob.Account, _bob.Island);
        Assert.False(_bob.ChangedIsland);
        Assert.Null(_bob.SentHome);
    }

    // Carl, at home on his own island, in its world.
    private Visitor CarlAtHome()
    {
        var carl = new Visitor(PlayerIds.Number(3), Guid.NewGuid());
        _dimensions.SetPlayerDimension(carl.Id, _dimensions.Create(new()));
        var home = _gate.Enter(carl);
        home.World = _dimensions.GetPlayerDimension(carl.Id);
        return carl;
    }

    // The plan's "Done when": a visit brings the player onto the island and its world, to arrive where its arrivals
    // stand at their next pawn.
    [Fact]
    public void A_visit_puts_the_player_on_the_island_and_in_its_world_to_arrive_there_at_their_next_pawn()
    {
        var carl = CarlAtHome();

        Assert.Equal(BuildRefusal.None, _gate.Visit(carl, _owner));

        Assert.True(IsOnAnnsIsland(carl.Id));
        Assert.Equal(_annsIsland.World, _dimensions.GetPlayerDimension(carl.Id));
        Assert.Equal(_owner, carl.Island);
        Assert.True(carl.ChangedIsland);
        Assert.Null(carl.SentHome);
        Assert.Same(_annsIsland, _gate.Enter(carl));
    }

    [Fact]
    public void A_visit_refused_leaves_the_player_where_they_are_and_says_why()
    {
        var carl = CarlAtHome();
        _annsIsland.Island.Access = AccessMode.Invited;
        Assert.Equal(BuildRefusal.IslandClosed, _gate.Visit(carl, _owner));
        _annsIsland.Island.Access = AccessMode.Public;
        _annsIsland.Island.Bars[carl.Account] = new IslandBar(carl.Account, "", DateTimeOffset.UnixEpoch);
        Assert.Equal(BuildRefusal.IslandClosed, _gate.Visit(carl, _owner));
        Assert.Equal(BuildRefusal.NoSuchIsland, _gate.Visit(carl, Guid.NewGuid()));

        Assert.True(_sessions.TryFind(carl.Id, out var still));
        Assert.Equal(carl.Account, still.Island.Owner);
        Assert.Equal(carl.Account, carl.Island);
        Assert.False(carl.ChangedIsland);
    }

    [Fact]
    public void A_visit_to_an_island_with_seven_others_on_it_is_refused()
    {
        for (var each = 0; each < VisitWire.MostGuests - 1; each++)
            Assert.True(_sessions.TryCome(PlayerIds.Number((ushort)(10 + each)), Guid.NewGuid(), _owner, out _, out _));

        Assert.Equal(BuildRefusal.IslandCrowded, _gate.Visit(CarlAtHome(), _owner));
    }

    // The store gave up waiting for the island's read, which waits behind a write the held file stops: the player stays
    // where they are, and may try again.
    [Fact]
    public void A_visit_to_an_island_that_cannot_be_read_leaves_the_player_where_they_are()
    {
        var carl = CarlAtHome();
        var dans = Guid.NewGuid();
        _store.LoadOrCreate(dans);

        BuildRefusal refused;
        using (new HeldFile(DatabasePath))
        {
            _store.SaveNickname(dans, "Dar-Ma", DateTimeOffset.UnixEpoch);
            refused = _gate.Visit(carl, dans);
        }

        Assert.Equal(BuildRefusal.IslandUnread, refused);
        Assert.True(_sessions.TryFind(carl.Id, out var still));
        Assert.Equal(carl.Account, still.Island.Owner);
        Assert.Empty(_kicked);
    }

    [Fact]
    public void Back_home_from_a_visit_the_player_is_on_their_own_island_and_in_its_world()
    {
        var carl = CarlAtHome();
        _gate.Visit(carl, _owner);
        carl.ChangedIsland = false;

        Assert.Equal(BuildRefusal.None, _gate.GoHome(carl));

        Assert.True(_sessions.TryFind(carl.Id, out var home));
        Assert.Equal(carl.Account, home.Island.Owner);
        Assert.Equal(home.World, _dimensions.GetPlayerDimension(carl.Id));
        Assert.Equal(carl.Account, carl.Island);
        Assert.True(carl.ChangedIsland);
        Assert.Null(carl.SentHome);
        Assert.DoesNotContain(carl.Id, _annsIsland.Visitors);
        Assert.Equal(BuildRefusal.None, _gate.Visit(carl, carl.Account));
    }

    [Fact]
    public void The_way_home_that_cannot_be_read_leaves_the_player_on_the_island_they_visit()
    {
        using (new HeldFile(DatabasePath))
            Assert.Equal(BuildRefusal.IslandUnread, _gate.GoHome(_bob));

        Assert.True(IsOnAnnsIsland(Bob));
        Assert.Equal(_owner, _bob.Island);
        Assert.Empty(_kicked);
    }
}
