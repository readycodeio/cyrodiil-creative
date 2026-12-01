using System.Numerics;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;

namespace CyrodiilCreative.Tests.Storage;

public sealed class IslandStoreTests : IDisposable
{
    private readonly TempFolder _folder = new();

    private readonly ListLogger _log = new();

    private string DatabasePath => Path.Combine(_folder.Path, "nested", "islands.sqlite");

    public void Dispose() => _folder.Dispose();

    private IslandStore Open() => new(DatabasePath, _log);

    private static StandingPiece Piece(long id, string key = "StoneWall01", float x = 0f, float scale = 1f) =>
        new(id, key, new PieceSpot(new Vector3(x, 20.5f, -3.25f), new Vector3(10f, 90f, 350f), scale));

    private static BuildChange Placed(params StandingPiece[] pieces) => new(pieces.Select(piece => new PieceEdit(null, piece)).ToList());

    [Fact]
    public void A_piece_walked_through_stays_so_after_the_server_starts_again()
    {
        var owner = Guid.NewGuid();
        var wheat = Piece(1) with { Spot = Piece(1).Spot with { Collides = false } };
        long island;
        using (var store = Open())
        {
            island = store.LoadOrCreate(owner).Id;
            store.Save(island, Placed(wheat, Piece(2)));
            store.Flush();
        }

        using var again = Open();
        var read = again.LoadOrCreate(owner).Pieces.ToDictionary(piece => piece.Id);

        Assert.False(read[1].Spot.Collides);
        Assert.True(read[2].Spot.Collides);
    }

    [Fact]
    public void An_account_gets_one_island_and_the_same_one_every_time()
    {
        var owner = Guid.NewGuid();
        using var store = Open();

        var first = store.LoadOrCreate(owner);
        var again = store.LoadOrCreate(owner);
        var other = store.LoadOrCreate(Guid.NewGuid());

        Assert.Equal(first.Id, again.Id);
        Assert.NotEqual(first.Id, other.Id);
        Assert.Equal(owner, first.Owner);
        Assert.Equal(0, first.Count);
    }

    [Fact]
    public void Pieces_written_stand_as_they_stood_after_the_server_starts_again()
    {
        var owner = Guid.NewGuid();
        var wall = Piece(1, x: 100f, scale: 2.5f);
        var chair = Piece(2, key: "Chair01", x: -640f);
        using (var store = Open())
        {
            var island = store.LoadOrCreate(owner);
            store.Save(island.Id, Placed(wall, chair));
            store.Flush();
        }

        using var reopened = Open();
        var loaded = reopened.LoadOrCreate(owner);

        Assert.Equal([wall, chair], loaded.Pieces.OrderBy(piece => piece.Id));
        Assert.Empty(_log.Errors);
    }

    [Fact]
    public void A_read_sees_every_write_asked_before_it_without_a_flush()
    {
        var owner = Guid.NewGuid();
        using var store = Open();
        var island = store.LoadOrCreate(owner);

        store.Save(island.Id, Placed(Piece(1)));

        Assert.Equal(1, store.LoadOrCreate(owner).Count);
    }

    [Fact]
    public void A_move_replaces_how_the_piece_stands_and_a_removal_takes_it_away()
    {
        var owner = Guid.NewGuid();
        using var store = Open();
        var island = store.LoadOrCreate(owner);
        var wall = Piece(1);
        var chair = Piece(2, key: "Chair01");
        store.Save(island.Id, Placed(wall, chair));

        var moved = wall with { Spot = wall.Spot with { Position = new Vector3(900f, 0f, 150f), Scale = 0.5f } };
        store.Save(island.Id, new BuildChange([new PieceEdit(wall, moved), new PieceEdit(chair, null)]));

        Assert.Equal([moved], store.LoadOrCreate(owner).Pieces);
    }

    [Fact]
    public void A_new_piece_gets_an_id_above_every_id_the_store_holds()
    {
        var owner = Guid.NewGuid();
        using (var store = Open())
        {
            var island = store.LoadOrCreate(owner);
            var first = store.TakeNextPieceId();
            var second = store.TakeNextPieceId();
            Assert.Equal(first + 1, second);
            store.Save(island.Id, Placed(Piece(second)));
            store.Flush();
        }

        using var reopened = Open();

        Assert.Equal(3, reopened.TakeNextPieceId());
    }

    [Fact]
    public void One_islands_pieces_never_show_on_another()
    {
        using var store = Open();
        var mine = store.LoadOrCreate(Guid.NewGuid());
        var theirOwner = Guid.NewGuid();
        var theirs = store.LoadOrCreate(theirOwner);

        store.Save(mine.Id, Placed(Piece(1)));
        // A removal names its island: the id of another island's piece removes nothing
        store.Save(theirs.Id, new BuildChange([new PieceEdit(Piece(1), null)]));
        store.Flush();

        Assert.Equal(0, store.LoadOrCreate(theirOwner).Count);
        Assert.Equal(1, store.LoadOrCreate(mine.Owner).Count);
    }

    [Fact]
    public void A_change_of_one_island_does_not_rewrite_a_piece_of_another()
    {
        var owner = Guid.NewGuid();
        using var store = Open();
        var theirs = store.LoadOrCreate(Guid.NewGuid()).Id;
        var mine = store.LoadOrCreate(owner).Id;
        store.Save(mine, Placed(Piece(5, x: 1f)));

        store.Save(theirs, Placed(Piece(5, x: 99f)));
        store.Flush();

        Assert.Equal(1f, store.LoadOrCreate(owner).Pieces.Single().Spot.Position.X);
    }

    [Fact]
    public void A_file_of_another_schema_is_refused()
    {
        using (var store = Open())
            store.Flush();

        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={DatabasePath};Pooling=False"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA user_version = 99";
            command.ExecuteNonQuery();
        }

        var refused = Assert.Throws<InvalidOperationException>(() => Open());
        Assert.Contains("holds schema 99", refused.Message);
    }
}
