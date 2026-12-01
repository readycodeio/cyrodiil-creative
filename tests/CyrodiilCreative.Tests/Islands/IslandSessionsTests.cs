using System.Numerics;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Islands;

public sealed class IslandSessionsTests : IDisposable
{
    private static readonly PlayerId Ann = Players.Number(1);

    private static readonly PlayerId Bob = Players.Number(2);

    private readonly TempFolder _folder = new();

    private readonly IslandStore _store;

    private readonly IslandSessions _sessions;

    public IslandSessionsTests()
    {
        _store = new IslandStore(Path.Combine(_folder.Path, "islands.sqlite"), new ListLogger());
        _sessions = new IslandSessions(_store);
    }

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
        var guests = _sessions.Enter(Bob, owner);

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
    public void Only_the_owner_may_build_on_an_island()
    {
        var owner = Guid.NewGuid();
        var session = _sessions.Enter(Ann, owner);

        Assert.True(session.MayBuild(owner));
        Assert.False(session.MayBuild(Guid.NewGuid()));
    }

    [Fact]
    public void A_builders_history_ends_when_they_leave()
    {
        var owner = Guid.NewGuid();
        var session = _sessions.Enter(Ann, owner);
        _sessions.Enter(Bob, owner);
        session.HistoryOf(Ann).Record(new BuildChange([]));

        _sessions.Leave(Ann);
        _sessions.Enter(Ann, owner);

        Assert.Equal(0, session.HistoryOf(Ann).UndoCount);
    }
}
