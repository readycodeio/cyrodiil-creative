using System.Numerics;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Islands;

public sealed class IslandSessionsTests : IDisposable
{
    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly PlayerId Bob = PlayerIds.Number(2);

    private readonly TempFolder _folder = new();

    private readonly IslandStore _store;

    private readonly IslandSessions _sessions;

    public IslandSessionsTests()
    {
        _store = new IslandStore(DatabasePath, new ListLogger());
        _sessions = new IslandSessions(_store);
    }

    private string DatabasePath => Path.Combine(_folder.Path, "islands.sqlite");

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public void Each_account_has_an_island_of_its_own_in_use()
    {
        var first = _sessions.Enter(Ann, Guid.NewGuid());
        var second = _sessions.Enter(Bob, Guid.NewGuid());

        Assert.NotSame(first, second);
        Assert.NotEqual(first.Island.Id, second.Island.Id);
        Assert.Equal(2, _sessions.InUse);
    }

    [Fact]
    public void Two_visitors_of_one_island_share_its_session()
    {
        var owner = Guid.NewGuid();

        var mine = _sessions.Enter(Ann, owner);
        var guests = _sessions.Enter(Bob, Guid.NewGuid(), owner);

        Assert.Same(mine, guests);
        Assert.Equal(1, _sessions.InUse);
        Assert.Equal(2, mine.Visitors.Count);
    }

    [Fact]
    public void A_visitor_who_enters_again_is_on_the_island_they_were_on()
    {
        var owner = Guid.NewGuid();

        Assert.Same(_sessions.Enter(Ann, owner), _sessions.Enter(Ann, owner));
    }

    [Fact]
    public void A_visitor_who_enters_another_island_leaves_the_one_they_were_on()
    {
        var first = _sessions.Enter(Ann, Guid.NewGuid());

        var second = _sessions.Enter(Ann, Guid.NewGuid());

        Assert.True(first.IsEmpty);
        Assert.True(_sessions.TryFind(Ann, out var found));
        Assert.Same(second, found);
        Assert.Equal(1, _sessions.InUse);
    }

    [Fact]
    public void An_island_is_let_go_when_its_last_visitor_leaves()
    {
        _sessions.Enter(Ann, Guid.NewGuid());
        _sessions.Enter(Bob, Guid.NewGuid());

        _sessions.Leave(Ann);

        Assert.Equal(1, _sessions.InUse);
        Assert.False(_sessions.TryFind(Ann, out _));
        Assert.True(_sessions.TryFind(Bob, out _));
    }

    [Fact]
    public void An_island_let_go_comes_back_with_what_was_built_on_it()
    {
        var owner = Guid.NewGuid();
        var session = _sessions.Enter(Ann, owner);
        var piece = new StandingPiece(_store.TakeNextPieceId(), "StoneWall01", new PieceSpot(new Vector3(1f, 2f, 3f), Vector3.Zero, 1f));
        session.Island.Stand(piece);
        _store.Save(session.Island.Id, new BuildChange([new PieceEdit(null, piece)]));

        _sessions.Leave(Ann);
        var back = _sessions.Enter(Ann, owner);

        Assert.NotSame(session, back);
        Assert.Equal([piece], back.Island.Pieces);
    }

    [Fact]
    public void The_owner_builds_on_an_island_and_a_co_builder_while_the_owner_is_away_too_unless_the_island_says_otherwise()
    {
        var owner = Guid.NewGuid();
        var bobs = Guid.NewGuid();
        var session = _sessions.Enter(Ann, owner);
        session.Island.CoBuilders[bobs] = new IslandCoBuilder(bobs, "Martin", DateTimeOffset.UnixEpoch);
        _sessions.Enter(Bob, bobs, owner);

        Assert.True(session.Island.CoBuildersAlone);
        Assert.True(session.MayBuild(owner));
        Assert.True(session.MayBuild(bobs));
        Assert.False(session.MayBuild(Guid.NewGuid()));
        Assert.Equal(IslandRole.Owner, session.RoleOf(owner));
        Assert.Equal(IslandRole.CoBuilder, session.RoleOf(bobs));
        Assert.Equal(IslandRole.Guest, session.RoleOf(Guid.NewGuid()));

        _sessions.Leave(Ann);

        Assert.True(session.MayBuild(bobs));
        session.Island.CoBuildersAlone = false;
        Assert.False(session.MayBuild(bobs));
    }

    // By invitation, a co-builder comes while the owner is away as long as the island lets them build alone; one invited
    // never does.
    [Fact]
    public void An_island_by_invitation_lets_its_co_builders_on_while_its_owner_is_away_unless_it_says_otherwise()
    {
        var owner = Guid.NewGuid();
        var bobs = Guid.NewGuid();
        var asked = Guid.NewGuid();
        var island = new Island(1, owner, []) { Access = AccessMode.Invited };
        island.CoBuilders[bobs] = new IslandCoBuilder(bobs, "Martin", DateTimeOffset.UnixEpoch);

        Assert.True(IslandSession.AdmitsOnto(island, bobs));
        Assert.False(IslandSession.AdmitsOnto(island, asked));

        island.CoBuildersAlone = false;
        Assert.False(IslandSession.AdmitsOnto(island, bobs));

        island.Access = AccessMode.Private;
        island.CoBuildersAlone = true;
        Assert.False(IslandSession.AdmitsOnto(island, bobs));
    }

    // With the island full of others (VisitWire.MostGuests), one more is refused, and the owner still gets back in.
    [Fact]
    public void An_island_takes_its_most_of_others_and_always_its_owner()
    {
        var owner = Guid.NewGuid();
        var session = _sessions.Enter(Ann, owner);
        session.Island.Access = AccessMode.Public;
        for (var each = 0; each < VisitWire.MostGuests; each++)
            Assert.True(_sessions.TryCome(PlayerIds.Number((ushort)(10 + each)), Guid.NewGuid(), owner, out _, out _));

        Assert.False(_sessions.TryCome(PlayerIds.Number((ushort)(10 + VisitWire.MostGuests)), Guid.NewGuid(), owner, out _, out var refused));
        Assert.Equal(EntryRefusal.Crowded, refused);

        _sessions.Leave(Ann);
        Assert.True(_sessions.TryCome(Ann, owner, owner, out var back, out _));
        Assert.Same(session, back);
        Assert.Equal(VisitWire.MostOnIsland, session.Visitors.Count);
    }

    // By invitation lets on only while the owner is there, but one on the island already stays as they leave: their next
    // load does not send them home.
    [Fact]
    public void One_invited_onto_an_island_stays_on_it_as_its_owner_leaves()
    {
        var owner = Guid.NewGuid();
        var bobs = Guid.NewGuid();
        var session = _sessions.Enter(Ann, owner);
        session.Island.Access = AccessMode.Invited;
        session.Asked.Add(bobs);
        Assert.True(_sessions.TryCome(Bob, bobs, owner, out _, out _));

        _sessions.Leave(Ann);

        Assert.True(_sessions.TryCome(Bob, bobs, owner, out var still, out _));
        Assert.Same(session, still);
        Assert.False(session.Admits(bobs));
        Assert.True(session.Keeps(Bob, bobs));
    }

    [Fact]
    public void A_builders_history_ends_when_they_leave()
    {
        var owner = Guid.NewGuid();
        var session = _sessions.Enter(Ann, owner);
        _sessions.Enter(Bob, Guid.NewGuid(), owner);
        session.HistoryOf(Ann).Record(new BuildChange([]));

        _sessions.Leave(Ann);
        _sessions.Enter(Ann, owner);

        Assert.Equal(0, session.HistoryOf(Ann).UndoCount);
    }

    [Fact]
    public void A_new_island_is_private_and_lets_on_its_owner_alone()
    {
        var owner = Guid.NewGuid();
        var stranger = Guid.NewGuid();

        Assert.False(_sessions.TryEnter(Bob, stranger, owner, out _, out _));
        Assert.Equal(0, _sessions.InUse);
        Assert.True(_sessions.TryEnter(Ann, owner, owner, out var session, out _));
        Assert.Equal(AccessMode.Private, session.Island.Access);
        Assert.False(_sessions.TryEnter(Bob, stranger, owner, out _, out var refused));
        Assert.Equal(HomeReason.MadePrivate, refused);
        Assert.False(_sessions.TryFind(Bob, out _));
    }

    // TryEnter asks before it makes anything: an account that never played has no island to go to, and gets none.
    [Fact]
    public void The_island_of_an_account_that_never_played_is_refused_and_not_made()
    {
        var never = Guid.NewGuid();

        Assert.False(_sessions.TryEnter(Bob, Guid.NewGuid(), never, out _, out var refused));
        Assert.False(_sessions.TryCome(Bob, Guid.NewGuid(), never, out _, out var why));

        Assert.Equal(HomeReason.MadePrivate, refused);
        Assert.Equal(EntryRefusal.NoIsland, why);
        Assert.Equal(0, _sessions.InUse);
        Assert.Null(_store.Load(never));
    }

    // A refused island is not taken into use, whether it was read for the ask or was in use: why is the island's to say.
    [Fact]
    public void A_refusal_says_why_by_the_bar_or_the_islands_access()
    {
        var owner = Guid.NewGuid();
        var barred = Guid.NewGuid();
        var session = _sessions.Enter(Ann, owner);
        session.Island.Bars[barred] = new IslandBar(barred, "Griefer", DateTimeOffset.UnixEpoch);
        session.Island.Access = AccessMode.Invited;

        Assert.False(_sessions.TryEnter(Bob, barred, owner, out _, out var whyBarred));
        Assert.False(_sessions.TryEnter(Bob, Guid.NewGuid(), owner, out _, out var whyInvited));
        Assert.Equal(HomeReason.SentHome, whyBarred);
        Assert.Equal(HomeReason.MadeInvited, whyInvited);

        _store.SaveBar(session.Island.Id, session.Island.Bars[barred]);
        _store.SaveAccess(session.Island.Id, AccessMode.Invited);
        _sessions.Leave(Ann);

        Assert.False(_sessions.TryEnter(Bob, barred, owner, out _, out whyBarred));
        Assert.False(_sessions.TryEnter(Bob, Guid.NewGuid(), owner, out _, out whyInvited));
        Assert.Equal(HomeReason.SentHome, whyBarred);
        Assert.Equal(HomeReason.MadeInvited, whyInvited);
        Assert.Equal(0, _sessions.InUse);
    }

    // The island they go to is read before they leave the one they are on: a read that fails (the store gave up
    // waiting for it) leaves them on it, on its list of visitors, where Send home and Bar still reach them.
    [Fact]
    public void A_visitor_whose_island_cannot_be_read_stays_on_the_one_they_are_on()
    {
        var owner = Guid.NewGuid();
        var bobs = Guid.NewGuid();
        var there = _sessions.Enter(Ann, owner);
        _sessions.Enter(Bob, bobs, owner);

        using (new HeldFile(DatabasePath))
            Assert.ThrowsAny<Exception>(() => _sessions.Enter(Bob, bobs));

        Assert.True(_sessions.TryFind(Bob, out var found));
        Assert.Same(there, found);
        Assert.Contains(Bob, there.Guests);
        Assert.Equal(1, _sessions.InUse);
    }

    [Fact]
    public void A_public_island_lets_on_anyone_but_a_barred_account_and_its_owner_whatever_it_is()
    {
        var owner = Guid.NewGuid();
        var barred = Guid.NewGuid();
        var session = _sessions.Enter(Ann, owner);
        session.Island.Access = AccessMode.Public;
        session.Island.Bars[barred] = new IslandBar(barred, "Griefer", DateTimeOffset.UnixEpoch);
        session.Island.Bars[owner] = new IslandBar(owner, "Ann", DateTimeOffset.UnixEpoch);

        Assert.True(session.Admits(Guid.NewGuid()));
        Assert.False(session.Admits(barred));
        Assert.True(session.Admits(owner));
        Assert.False(_sessions.TryEnter(Bob, barred, owner, out _, out _));
        Assert.True(_sessions.TryEnter(Bob, Guid.NewGuid(), owner, out var found, out _));
        Assert.Same(session, found);
    }

    [Fact]
    public void An_island_by_invitation_lets_on_those_asked_and_only_while_its_owner_is_on_it()
    {
        var owner = Guid.NewGuid();
        var asked = Guid.NewGuid();
        var session = _sessions.Enter(Ann, owner);
        session.Island.Access = AccessMode.Invited;
        session.Asked.Add(asked);

        Assert.True(session.Admits(asked));
        Assert.False(session.Admits(Guid.NewGuid()));

        _sessions.Enter(Bob, Guid.NewGuid(), owner);
        _sessions.Leave(Ann);

        Assert.False(session.OwnerIsHere);
        Assert.False(session.Admits(asked));
    }

    // Refused, a visitor is where they were: on their own island still.
    [Fact]
    public void A_visitor_refused_by_another_island_stays_on_the_one_they_are_on()
    {
        var bobs = Guid.NewGuid();
        var home = _sessions.Enter(Bob, bobs);

        Assert.False(_sessions.TryEnter(Bob, bobs, Guid.NewGuid(), out _, out _));

        Assert.True(_sessions.TryFind(Bob, out var found));
        Assert.Same(home, found);
        Assert.Equal(1, _sessions.InUse);
    }

    [Fact]
    public void Everyone_on_an_island_is_known_by_their_account_and_its_guests_are_all_but_the_owner()
    {
        var owner = Guid.NewGuid();
        var bobs = Guid.NewGuid();
        var session = _sessions.Enter(Ann, owner);
        _sessions.Enter(Bob, bobs, owner);

        Assert.True(session.OwnerIsHere);
        Assert.Equal([Bob], session.Guests);
        Assert.True(session.TryFindAccount(Bob, out var account));
        Assert.Equal(bobs, account);
    }

    [Fact]
    public void The_island_in_use_is_found_by_the_world_it_stands_in()
    {
        var session = _sessions.Enter(Ann, Guid.NewGuid());
        session.World = new DimensionId(7);

        Assert.True(_sessions.TryFindIn(new DimensionId(7), out var found));
        Assert.Same(session, found);
        Assert.False(_sessions.TryFindIn(new DimensionId(8), out _));
        Assert.False(_sessions.TryFindIn(DimensionId.Main, out _));
    }
}
