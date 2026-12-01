using System.Numerics;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;

namespace CyrodiilCreative.Tests.Islands;

public sealed class IslandBookTests : IDisposable
{
    private static readonly Vector3 Origin = new(-294_400f, 68_200f, 250f);

    private static readonly IslandShape Shape = new(12_800f, 12_800f, 1_600f);

    private readonly TempFolder _folder = new();

    private readonly IslandStore _store;

    private readonly IslandBook _book;

    public IslandBookTests()
    {
        _store = new IslandStore(Path.Combine(_folder.Path, "islands.sqlite"), new ListLogger());
        _book = new IslandBook(_store, Origin, Shape);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public void Every_island_in_use_stands_at_the_one_origin_in_a_room_of_its_own()
    {
        var first = _book.Enter(visitor: 1, Guid.NewGuid());
        var second = _book.Enter(visitor: 2, Guid.NewGuid());

        Assert.NotSame(first, second);
        Assert.Equal(Origin, first.Frame.Origin);
        Assert.Equal(Origin, second.Frame.Origin);
        Assert.Equal(Shape, first.Frame.Shape);
    }

    [Fact]
    public void Two_visitors_of_one_island_share_its_room()
    {
        var owner = Guid.NewGuid();

        var mine = _book.Enter(visitor: 1, owner);
        var guests = _book.Enter(visitor: 2, owner);

        Assert.Same(mine, guests);
        Assert.Equal(1, _book.RoomsInUse);
        Assert.Equal(new ushort[] { 1, 2 }, mine.Visitors.Order());
    }

    [Fact]
    public void An_island_is_let_go_when_its_last_visitor_leaves()
    {
        _book.Enter(visitor: 1, Guid.NewGuid());
        _book.Enter(visitor: 2, Guid.NewGuid());

        _book.Leave(visitor: 1);

        Assert.Equal(1, _book.RoomsInUse);
        Assert.False(_book.TryFindRoom(1, out _));
        Assert.True(_book.TryFindRoom(2, out _));
    }

    [Fact]
    public void An_island_let_go_comes_back_with_what_was_built_on_it()
    {
        var owner = Guid.NewGuid();
        var room = _book.Enter(visitor: 1, owner);
        var piece = new StandingPiece(_store.TakeNextPieceId(), "StoneWall01", new PieceSpot(new Vector3(1f, 2f, 3f), Vector3.Zero, 1f));
        room.Island.Stand(piece);
        _store.Save(room.Island.Id, new BuildChange([new PieceEdit(null, piece)]));

        _book.Leave(visitor: 1);
        var back = _book.Enter(visitor: 1, owner);

        Assert.NotSame(room, back);
        Assert.Equal([piece], back.Island.Pieces);
    }

    [Fact]
    public void Only_the_owner_may_build_on_an_island()
    {
        var owner = Guid.NewGuid();
        var room = _book.Enter(visitor: 1, owner);

        Assert.True(room.MayBuild(owner));
        Assert.False(room.MayBuild(Guid.NewGuid()));
    }

    [Fact]
    public void A_builders_history_ends_when_they_leave()
    {
        var owner = Guid.NewGuid();
        var room = _book.Enter(visitor: 1, owner);
        _book.Enter(visitor: 2, owner);
        room.HistoryOf(1).Record(new BuildChange([]));

        _book.Leave(visitor: 1);
        _book.Enter(visitor: 1, owner);

        Assert.Equal(0, room.HistoryOf(1).UndoCount);
    }
}
