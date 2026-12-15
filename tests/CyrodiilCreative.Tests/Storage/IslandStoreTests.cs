using System.Numerics;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Common.Players;
using CyrodiilCreative.Data;
using CyrodiilCreative.Server.Accounts;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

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

    // Bringing the backup back stands the removed piece again under its id: no new piece may have been given it.
    [Fact]
    public void A_new_piece_gets_an_id_above_every_id_a_backup_holds_too()
    {
        var owner = Guid.NewGuid();
        using (var store = Open())
        {
            var island = store.LoadOrCreate(owner).Id;
            store.Save(island, Placed(Piece(1), Piece(2)));
            store.SaveBackup(island, 1, "", "", DateTimeOffset.UnixEpoch);
            store.Save(island, new BuildChange([new PieceEdit(Piece(2), null)]));
            store.Flush();
        }

        using var reopened = Open();

        Assert.True(reopened.TakeNextPieceId() > 2);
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
    public void An_islands_weather_is_the_games_own_until_its_owner_holds_it_in_one_and_stays_so()
    {
        var owner = Guid.NewGuid();
        long island;
        using (var store = Open())
        {
            var made = store.LoadOrCreate(owner);
            Assert.Equal(IslandWeathers.TheGames, made.Weather);
            island = made.Id;
            store.SaveWeather(island, "fog");
            store.SaveWeather(store.LoadOrCreate(Guid.NewGuid()).Id, "snow");
            store.Flush();
        }

        using var again = Open();
        Assert.Equal("fog", again.LoadOrCreate(owner).Weather);
    }

    [Fact]
    public void An_island_goes_by_the_worlds_time_until_its_owner_sets_its_own()
    {
        var owner = Guid.NewGuid();
        using var store = Open();

        var made = store.LoadOrCreate(owner);
        Assert.Equal(IslandHours.NoShift, made.HourShift);

        store.SaveHourShift(made.Id, 7.25f);
        Assert.Equal(7.25f, store.LoadOrCreate(owner).HourShift);

        // What is no shift reads as the world's time
        store.SaveHourShift(made.Id, 31f);
        Assert.Equal(IslandHours.NoShift, store.LoadOrCreate(owner).HourShift);
    }

    [Fact]
    public void A_new_island_stands_on_grass_until_its_owner_lays_another_ground()
    {
        var owner = Guid.NewGuid();
        using var store = Open();

        var made = store.LoadOrCreate(owner);
        Assert.Equal(IslandGrounds.NewIsland, made.Ground);
        Assert.True(IslandGrounds.TryFind(made.Ground, out var ground));
        Assert.Equal("grass", ground.Key);

        store.SaveGround(made.Id, IslandGrounds.Plain);
        Assert.Equal(IslandGrounds.Plain, store.LoadOrCreate(owner).Ground);
    }

    [Fact]
    public void An_island_has_the_usual_size_until_its_owner_picks_another()
    {
        var owner = Guid.NewGuid();
        using var store = Open();

        var made = store.LoadOrCreate(owner);
        Assert.Equal(IslandSizes.Usual, made.Size);

        store.SaveSize(made.Id, "large");
        Assert.Equal("large", store.LoadOrCreate(owner).Size);

        // A size this build does not know reads as the usual one
        store.SaveSize(made.Id, "endless");
        Assert.Equal(IslandSizes.Usual, store.LoadOrCreate(owner).Size);
    }

    // The builds before EF Core counted their schema in user_version: their files are not carried over.
    [Fact]
    public void A_file_made_before_the_migrations_is_refused()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        Run("CREATE TABLE islands (id INTEGER PRIMARY KEY AUTOINCREMENT, owner TEXT NOT NULL UNIQUE, created_at TEXT NOT NULL); PRAGMA user_version = 2;");

        var refused = Assert.Throws<InvalidOperationException>(() => Open());
        Assert.Contains("before the store's migrations (schema 2)", refused.Message);
    }

    [Fact]
    public async Task An_accounts_lists_are_kept_in_their_order_and_apart_from_anothers()
    {
        var ann = Guid.NewGuid();
        var bob = Guid.NewGuid();
        using (var store = Open())
        {
            store.SaveFavourites(ann, ["Brazier01", "StoneWall01"]);
            store.SaveRecent(ann, ["StoneWall01"]);
            store.SaveFavourites(bob, ["Barrel01"]);
            store.SaveFavourites(ann, ["Candle01", "Brazier01", "StoneWall01"]);
            store.Flush();
        }

        using var again = Open();
        var lists = await again.LoadAccount(ann);
        Assert.Equal(["Candle01", "Brazier01", "StoneWall01"], lists.Favourites);
        Assert.Equal(["StoneWall01"], lists.Recent);
        Assert.Equal(["Barrel01"], (await again.LoadAccount(bob)).Favourites);
        Assert.Empty((await again.LoadAccount(Guid.NewGuid())).Recent);
    }

    [Fact]
    public async Task A_backup_holds_the_islands_pieces_as_they_stood_and_stays_after_the_server_starts_again()
    {
        var owner = Guid.NewGuid();
        var wall = Piece(1, x: 100f, scale: 2.5f);
        var wheat = Piece(2, key: "WheatPlant") with { Spot = Piece(2).Spot with { Collides = false } };
        var savedAt = new DateTimeOffset(2026, 12, 2, 13, 0, 0, TimeSpan.FromHours(1));
        long island;
        using (var store = Open())
        {
            island = store.LoadOrCreate(owner).Id;
            store.Save(island, Placed(wall, wheat));
            store.SaveBackup(island, 2, "Walls finished", "fog", savedAt);
            store.Save(island, new BuildChange([new PieceEdit(wall, null)]));
            store.Flush();
        }

        using var again = Open();
        var backup = Assert.Single(await again.LoadBackups(island));

        Assert.Equal(2, backup.Slot);
        Assert.Equal("Walls finished", backup.Note);
        Assert.Equal("fog", backup.Weather);
        Assert.Equal(savedAt, backup.SavedAt);
        Assert.Equal([wall, wheat], backup.Pieces.OrderBy(piece => piece.Id));
        Assert.Equal([wheat], again.LoadOrCreate(owner).Pieces);
        Assert.Empty(_log.Errors);
    }

    [Fact]
    public async Task A_slot_saved_over_holds_only_the_island_then_and_an_emptied_one_holds_nothing()
    {
        using var store = Open();
        var mine = store.LoadOrCreate(Guid.NewGuid()).Id;
        var theirs = store.LoadOrCreate(Guid.NewGuid()).Id;
        store.Save(mine, Placed(Piece(1), Piece(2)));
        store.Save(theirs, Placed(Piece(3)));
        store.SaveBackup(mine, 1, "First", "", DateTimeOffset.UnixEpoch);
        store.SaveBackup(mine, 3, "Kept for a while", "", DateTimeOffset.UnixEpoch);
        store.SaveBackup(theirs, 1, "Theirs", "", DateTimeOffset.UnixEpoch);
        store.Save(mine, new BuildChange([new PieceEdit(Piece(1), null)]));

        store.SaveBackup(mine, 1, "Second", "", DateTimeOffset.UnixEpoch);
        store.ClearBackup(mine, 3);

        var backup = Assert.Single(await store.LoadBackups(mine));
        Assert.Equal("Second", backup.Note);
        Assert.Equal([2L], backup.Pieces.Select(piece => piece.Id));
        Assert.Equal([3L], Assert.Single(await store.LoadBackups(theirs)).Pieces.Select(piece => piece.Id));
    }

    [Fact]
    public async Task A_saved_group_keeps_its_pieces_in_their_order_after_the_server_starts_again_and_is_its_accounts_alone()
    {
        var ann = Guid.NewGuid();
        var savedAt = new DateTimeOffset(2026, 12, 2, 13, 0, 0, TimeSpan.Zero);
        var wheat = Piece(0, key: "WheatPlant", x: -40f).Spot with { Collides = false };
        GroupPiece[] pieces = [new("StoneWall01", Piece(0, x: 60f, scale: 2.5f).Spot), new("WheatPlant", wheat)];
        GroupHeader group;
        using (var store = Open())
        {
            group = new GroupHeader(store.TakeNextGroupId(), "Gatehouse bay", "StoneWall01", pieces.Length, new Vector3(620f, 400f, 550f));
            store.SaveGroup(ann, group, pieces, savedAt);
            store.Flush();
        }

        using var again = Open();

        Assert.Equal([group], await again.LoadGroups(ann));
        Assert.Equal(pieces, await again.LoadGroupPieces(ann, group.Id));
        Assert.Empty(await again.LoadGroups(Guid.NewGuid()));
        Assert.Null(await again.LoadGroupPieces(Guid.NewGuid(), group.Id));
        Assert.Empty(_log.Errors);
    }

    // A game may still hold a deleted group's pieces under its id.
    [Fact]
    public async Task A_deleted_groups_id_is_never_given_again_after_the_server_starts_again()
    {
        var ann = Guid.NewGuid();
        GroupPiece[] pieces = [new("StoneWall01", Piece(0).Spot), new("StoneWall01", Piece(0, x: 128f).Spot)];
        long deleted;
        using (var store = Open())
        {
            store.SaveGroup(ann, new GroupHeader(store.TakeNextGroupId(), "Kept", "StoneWall01", 2, Vector3.One), pieces, DateTimeOffset.UnixEpoch);
            deleted = store.TakeNextGroupId();
            store.SaveGroup(ann, new GroupHeader(deleted, "Gone", "StoneWall01", 2, Vector3.One), pieces, DateTimeOffset.UnixEpoch);
            store.RenameGroup(ann, deleted, "Renamed first");
            store.DeleteGroup(ann, deleted);
            store.Flush();
            Assert.Equal(["Kept"], (await store.LoadGroups(ann)).Select(group => group.Name));
        }

        using var again = Open();

        Assert.True(again.TakeNextGroupId() > deleted);
    }

    [Fact]
    public async Task A_group_is_renamed_and_deleted_only_by_its_own_account()
    {
        var ann = Guid.NewGuid();
        using var store = Open();
        var group = new GroupHeader(store.TakeNextGroupId(), "Mine", "StoneWall01", 2, Vector3.One);
        store.SaveGroup(ann, group, [new("StoneWall01", Piece(0).Spot), new("StoneWall01", Piece(0).Spot)], DateTimeOffset.UnixEpoch);

        store.RenameGroup(Guid.NewGuid(), group.Id, "Theirs");
        store.DeleteGroup(Guid.NewGuid(), group.Id);

        Assert.Equal([group], await store.LoadGroups(ann));
    }

    // The file of the build before access, with an island and a piece on it: it is carried over, and the island is
    // private, as a new one is.
    [Fact]
    public void An_island_kept_before_access_was_is_private_after_the_file_is_migrated()
    {
        var owner = Guid.NewGuid();
        MigrateTo("20261202182829_SavedGroups");

        Run($"INSERT INTO islands (id, owner, created_at, weather) VALUES (7, '{owner:D}', '2026-12-01 12:00:00+00:00', 'fog');"
            + " INSERT INTO pieces (id, island_id, key, x, y, z, pitch, yaw, roll, scale, collides) VALUES (1, 7, 'StoneWall01', 0, 0, 0, 0, 0, 0, 1, 1);");

        using var store = Open();
        var island = store.LoadOrCreate(owner);

        Assert.Equal(7L, island.Id);
        Assert.Equal("fog", island.Weather);
        Assert.Equal(1, island.Count);
        Assert.Equal(AccessMode.Private, island.Access);
        Assert.Null(island.Arrival);
        Assert.Empty(island.Bars);
    }

    [Fact]
    public void An_island_is_read_without_being_made_and_an_owner_without_one_has_none()
    {
        var owner = Guid.NewGuid();
        var never = Guid.NewGuid();
        using var store = Open();
        var made = store.LoadOrCreate(owner);
        store.SaveAccess(made.Id, AccessMode.Public);

        var read = store.Load(owner);

        Assert.Equal(made.Id, read?.Id);
        Assert.Equal(AccessMode.Public, read?.Access);
        Assert.Null(store.Load(never));
        Assert.Null(store.Load(never));
    }

    // A bar written again, whose new row cannot be written (a nickname is never null: here it is, as any failure of the
    // write would be): the bar before it stays, as the delete and the insert are one transaction.
    [Fact]
    public void A_bar_written_again_that_fails_leaves_the_bar_before_it()
    {
        var owner = Guid.NewGuid();
        var bob = Guid.NewGuid();
        var barred = new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
        using var store = Open();
        var island = store.LoadOrCreate(owner).Id;
        store.SaveBar(island, new IslandBar(bob, "Martin", barred));

        store.SaveBar(island, new IslandBar(bob, null!, barred.AddHours(1)));

        Assert.Equal([new IslandBar(bob, "Martin", barred)], store.LoadOrCreate(owner).Bars.Values);
        Assert.Single(_log.Errors);
    }

    // The nickname each account was last seen with, cleaned as the server cleans one it learns: a row kept as a game
    // said it is not sent so.
    [Fact]
    public async Task A_bar_is_named_by_the_last_nickname_cleaned_and_an_account_never_named_has_none()
    {
        var owner = Guid.NewGuid();
        var bob = Guid.NewGuid();
        using var store = Open();
        var island = store.LoadOrCreate(owner).Id;
        store.SaveBar(island, new IslandBar(bob, "Martin", DateTimeOffset.UnixEpoch));
        store.SaveNickname(bob, "‮nitram‬ Septim", DateTimeOffset.UnixEpoch);

        Assert.Equal("nitram Septim", store.LoadOrCreate(owner).Bars[bob].Nickname);
        Assert.Equal("‮nitram‬ Septim", await store.LoadNickname(bob));
        Assert.Null(await store.LoadNickname(Guid.NewGuid()));
    }

    // A later build migrated the file further: this one does not know what it holds.
    [Fact]
    public void A_file_with_a_migration_this_build_does_not_know_is_refused()
    {
        using (var store = Open())
            store.Flush();

        Run("INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES ('29991231000000_Later', '10.0.8')");

        var refused = Assert.Throws<InvalidOperationException>(() => Open());
        Assert.Contains("29991231000000_Later", refused.Message);
    }

    // The store's file as an earlier build left it: its migrations up to that one, and no further.
    private void MigrateTo(string migration)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={DatabasePath};Pooling=False");
        connection.Open();
        using var db = new IslandsDb(new DbContextOptionsBuilder<IslandsDb>().UseSqlite(connection).Options);
        db.GetService<IMigrator>().Migrate(migration);
    }

    private void Run(string sql)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={DatabasePath};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    // Kept across a restart, each by the nickname its account was last seen with, else the one it had when let build.
    [Fact]
    public void An_islands_co_builders_are_kept_by_their_last_nickname_and_taken_off()
    {
        var owner = Guid.NewGuid();
        Guid named = Guid.NewGuid(), unnamed = Guid.NewGuid();
        var at = new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
        using (var store = Open())
        {
            var island = store.LoadOrCreate(owner).Id;
            store.SaveCoBuilder(island, new IslandCoBuilder(named, "Martin", at));
            store.SaveCoBuilder(island, new IslandCoBuilder(unnamed, "Jauffre", at.AddMinutes(1)));
            store.SaveNickname(named, "Martin Septim", at.AddDays(1));
            store.SaveCoBuilder(island, new IslandCoBuilder(Guid.NewGuid(), "", at));
            store.Flush();
        }

        using var again = Open();
        var builders = again.LoadOrCreate(owner).CoBuilders;
        Assert.Equal(3, builders.Count);
        Assert.Equal("Martin Septim", builders[named].Nickname);
        Assert.Equal("Jauffre", builders[unnamed].Nickname);

        again.DeleteCoBuilder(again.LoadOrCreate(owner).Id, named);
        Assert.False(again.LoadOrCreate(owner).CoBuilders.ContainsKey(named));
    }

    // What the list of islands to visit is made from: every island not private, the most pieces first, with its owner's
    // last nickname, its co-builders and its bars, read without the update thread waiting.
    [Fact]
    public async Task The_islands_listed_are_those_not_private_with_their_pieces_names_co_builders_and_bars()
    {
        Guid open = Guid.NewGuid(), invited = Guid.NewGuid(), closed = Guid.NewGuid(), builder = Guid.NewGuid(), barred = Guid.NewGuid();
        var at = DateTimeOffset.UnixEpoch;
        using var store = Open();
        var openId = store.LoadOrCreate(open).Id;
        var invitedId = store.LoadOrCreate(invited).Id;
        var closedId = store.LoadOrCreate(closed).Id;
        store.SaveAccess(openId, AccessMode.Public);
        store.SaveAccess(invitedId, AccessMode.Invited);
        store.Save(openId, Placed(Piece(store.TakeNextPieceId())));
        store.Save(invitedId, Placed(Piece(store.TakeNextPieceId()), Piece(store.TakeNextPieceId())));
        store.Save(closedId, Placed(Piece(store.TakeNextPieceId()), Piece(store.TakeNextPieceId()), Piece(store.TakeNextPieceId())));
        store.SaveWeather(openId, "fog");
        store.SaveNickname(open, "Valen", at);
        store.SaveCoBuilder(invitedId, new IslandCoBuilder(builder, "Martin", at));
        store.SaveBar(openId, new IslandBar(barred, "Griefer", at));
        store.SaveCoBuildersAlone(invitedId, alone: false);

        var listed = await store.LoadListed(500);

        Assert.Equal([invited, open], listed.Select(island => island.Owner));
        Assert.Equal([AccessMode.Invited, AccessMode.Public], listed.Select(island => island.Access));
        Assert.Equal([2, 1], listed.Select(island => island.Pieces));
        Assert.Equal(["", "Valen"], listed.Select(island => island.OwnerName));
        Assert.Equal(["", "fog"], listed.Select(island => island.Weather));
        Assert.Equal([builder], listed[0].CoBuilders);
        Assert.Equal([barred], listed[1].Bars);
        Assert.Equal([false, true], listed.Select(island => island.CoBuildersAlone));
        Assert.Single(await store.LoadListed(1));
    }

    // The list reads the count each island keeps, and counts no piece: it may wait in front of an island's read the
    // update thread waits for. The count follows every change, a removal of a piece already gone changing nothing.
    [Fact]
    public async Task The_islands_listed_carry_the_count_each_keeps_with_its_changes_and_no_piece_is_counted()
    {
        var owner = Guid.NewGuid();
        using var store = Open();
        var island = store.LoadOrCreate(owner).Id;
        store.SaveAccess(island, AccessMode.Public);
        StandingPiece[] three = [Piece(store.TakeNextPieceId()), Piece(store.TakeNextPieceId()), Piece(store.TakeNextPieceId())];
        store.Save(island, Placed(three));
        store.Save(island, new BuildChange([new PieceEdit(three[0], null)]));
        store.Save(island, new BuildChange([new PieceEdit(three[0], null)]));
        store.Save(island, new BuildChange([new PieceEdit(three[1], three[1] with { Spot = three[1].Spot with { Scale = 2f } })]));

        Assert.Equal(2, Assert.Single(await store.LoadListed(500)).Pieces);
        Assert.Equal(2, store.LoadOrCreate(owner).Count);

        store.Flush();
        Run($"UPDATE islands SET piece_count = 1234 WHERE id = {island}");
        Assert.Equal(1234, Assert.Single(await store.LoadListed(500)).Pieces);
    }

    // The file of the build before the count, with an island of two pieces: the migration counts them once.
    [Fact]
    public async Task An_island_kept_before_the_count_was_is_counted_as_the_file_is_migrated()
    {
        var owner = Guid.NewGuid();
        MigrateTo("20261202204808_CoBuilders");

        Run($"INSERT INTO islands (id, owner, created_at, weather, access) VALUES (7, '{owner:D}', '2026-12-01 12:00:00+00:00', '', 'public');"
            + " INSERT INTO pieces (id, island_id, key, x, y, z, pitch, yaw, roll, scale, collides) VALUES (1, 7, 'StoneWall01', 0, 0, 0, 0, 0, 0, 1, 1);"
            + " INSERT INTO pieces (id, island_id, key, x, y, z, pitch, yaw, roll, scale, collides) VALUES (2, 7, 'StoneWall01', 0, 0, 0, 0, 0, 0, 1, 1);");

        using var store = Open();
        var listed = Assert.Single(await store.LoadListed(500));

        Assert.Equal(owner, listed.Owner);
        Assert.Equal(2, listed.Pieces);
    }

    // The file of the build before co-builders could build alone: every island there was lets them, as a new one does.
    [Fact]
    public async Task An_island_kept_before_co_builders_could_build_alone_lets_them_as_the_file_is_migrated()
    {
        var owner = Guid.NewGuid();
        MigrateTo("20261204155017_AccountTimes");
        Run($"INSERT INTO islands (id, owner, created_at, weather, access, piece_count) VALUES (7, '{owner:D}', '2026-12-01 12:00:00+00:00', '', 'invited', 0);");

        using var store = Open();

        Assert.True(store.LoadOrCreate(owner).CoBuildersAlone);
        Assert.True(Assert.Single(await store.LoadListed(500)).CoBuildersAlone);
        Assert.True(store.LoadOrCreate(Guid.NewGuid()).CoBuildersAlone);
    }

    // The file of the build before grounds were: its islands and their backups stand on the plain slab, and a ground
    // written since is read back.
    [Fact]
    public async Task An_island_kept_before_grounds_were_stands_on_the_plain_slab_as_the_file_is_migrated()
    {
        var owner = Guid.NewGuid();
        MigrateTo("20261208120147_CoBuildersAlone");
        Run($"INSERT INTO islands (id, owner, created_at, weather, access, piece_count) VALUES (7, '{owner:D}', '2026-12-01 12:00:00+00:00', 'fog', 'private', 0);"
            + " INSERT INTO island_backups (island_id, slot, note, weather, saved_at) VALUES (7, 1, '', 'fog', '2026-12-01 12:00:00+00:00');");

        using var store = Open();

        Assert.Equal(IslandGrounds.Plain, store.LoadOrCreate(owner).Ground);
        Assert.Equal(IslandGrounds.Plain, Assert.Single(await store.LoadBackups(7)).Ground);
        store.SaveGround(7, "snow");
        store.SaveBackup(7, 2, "", "", DateTimeOffset.UnixEpoch, "mud");
        Assert.Equal("snow", store.LoadOrCreate(owner).Ground);
        Assert.Equal([IslandGrounds.Plain, "mud"], (await store.LoadBackups(7)).Select(backup => backup.Ground));
    }

    // The file of the build before locations were: its islands stand from scratch, and so does a new one. A location
    // written since is read back, with the island and in the list of islands to visit, and a key this build does not
    // know reads as from scratch.
    [Fact]
    public async Task An_island_kept_before_locations_were_stands_from_scratch_as_the_file_is_migrated()
    {
        var owner = Guid.NewGuid();
        MigrateTo("20261208132238_IslandGround");
        Run($"INSERT INTO islands (id, owner, created_at, weather, access, piece_count) VALUES (7, '{owner:D}', '2026-12-01 12:00:00+00:00', '', 'public', 0);");

        using var store = Open();

        Assert.Equal(IslandLocations.Scratch, store.LoadOrCreate(owner).Location);
        Assert.Equal(IslandLocations.Scratch, store.LoadOrCreate(Guid.NewGuid()).Location);
        Assert.Equal(IslandLocations.Scratch, Assert.Single(await store.LoadListed(500)).Location);

        store.SaveLocation(7, "kvatch");
        Assert.Equal("kvatch", store.LoadOrCreate(owner).Location);
        Assert.Equal("kvatch", Assert.Single(await store.LoadListed(500)).Location);

        store.Flush();
        Run("UPDATE islands SET location = 'atlantis' WHERE id = 7");
        Assert.Equal(IslandLocations.Scratch, store.LoadOrCreate(owner).Location);
        Assert.Equal(IslandLocations.Scratch, Assert.Single(await store.LoadListed(500)).Location);
    }

    // The file of the build before the guides, with an island of two pieces and one of none: the owner who built already
    // was taken to know the mode, and marked as having seen the welcome and the checklist. Since the welcome is a guide
    // to what the mode is, everyone is to see it once: its mark goes again, and the checklist's stays.
    [Fact]
    public async Task An_owner_who_built_before_the_guides_were_sees_the_welcome_once_and_never_the_checklist()
    {
        Guid built = Guid.NewGuid(), bare = Guid.NewGuid();
        MigrateTo("20261202214716_PieceCounts");
        Run($"INSERT INTO islands (id, owner, created_at, weather, access, piece_count) VALUES (7, '{built:D}', '2026-12-01 12:00:00+00:00', '', 'private', 2);"
            + $" INSERT INTO islands (id, owner, created_at, weather, access, piece_count) VALUES (8, '{bare:D}', '2026-12-01 12:00:00+00:00', '', 'private', 0);");

        using var store = Open();

        Assert.Equal([Guides.Checklist], await store.LoadGuides(built));
        Assert.Empty(await store.LoadGuides(bare));
        store.Flush();
        using var connectionAfter = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={DatabasePath};Pooling=False");
        connectionAfter.Open();
        using var after = new IslandsDb(new DbContextOptionsBuilder<IslandsDb>().UseSqlite(connectionAfter).Options);
        var seenAt = after.Guides.AsNoTracking().Where(row => row.Guide == Guides.Checklist).AsEnumerable().Single().SeenAt;
        Assert.InRange(DateTimeOffset.UtcNow - seenAt, TimeSpan.Zero, TimeSpan.FromMinutes(5));
    }

    // The file of the build before the accounts' numbers: an owner named already, and one whose game never said a name.
    [Fact]
    public async Task Every_owner_has_an_account_first_seen_as_their_island_was_made_as_the_file_is_migrated()
    {
        Guid named = Guid.NewGuid(), unnamed = Guid.NewGuid(), guest = Guid.NewGuid();
        MigrateTo("20261202220425_AccountGuides");
        Run($"INSERT INTO islands (id, owner, created_at, weather, access, piece_count) VALUES (7, '{named:D}', '2026-12-01 12:00:00+00:00', '', 'private', 2);"
            + $" INSERT INTO islands (id, owner, created_at, weather, access, piece_count) VALUES (8, '{unnamed:D}', '2026-12-02 09:30:00+00:00', '', 'private', 0);"
            + $" INSERT INTO accounts (account, nickname, last_seen) VALUES ('{named:D}', 'Valen', '2026-12-03 18:00:00+00:00');"
            + $" INSERT INTO accounts (account, nickname, last_seen) VALUES ('{guest:D}', 'Martin', '2026-12-03 19:00:00+00:00');");

        using var store = Open();

        var day = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal(new AccountRecord("Valen", day, day.AddDays(2).AddHours(6), 0, 0, 0, 0, 0, 0), await store.LoadStats(named));
        Assert.Equal(new AccountRecord("", day.AddHours(21.5), day.AddHours(21.5), 0, 0, 0, 0, 0, 0), await store.LoadStats(unnamed));

        // With no island, first seen when last seen
        Assert.Equal(day.AddDays(2).AddHours(7), (await store.LoadStats(guest))!.FirstSeen);
        Assert.Null(await store.LoadNickname(unnamed));
        Assert.Equal("Valen", await store.LoadNickname(named));
    }

    // The file of the build that counted the time connected as one: it stays, as time at home.
    [Fact]
    public async Task The_time_counted_before_it_was_told_apart_is_time_at_home_as_the_file_is_migrated()
    {
        var account = Guid.NewGuid();
        MigrateTo("20261204154129_WelcomeAnew");
        Run("INSERT INTO accounts (account, nickname, first_seen, last_seen, joins, seconds_played, pieces_placed, pieces_removed, visits)"
            + $" VALUES ('{account:D}', 'Valen', '2026-12-04 15:00:00+00:00', '2026-12-04 15:30:00+00:00', 2, 1800, 40, 5, 1)");

        using var store = Open();
        var kept = await store.LoadStats(account);

        Assert.Equal(1800L, kept!.SecondsAtHome);
        Assert.Equal(0L, kept.SecondsAway);
        Assert.Equal(40L, kept.PiecesPlaced);
        Assert.Equal(5L, kept.PiecesRemoved);
        Assert.Equal(1, kept.Visits);
        Assert.Equal(2, kept.Joins);
    }

    [Fact]
    public async Task An_account_is_counted_from_its_first_connection_and_what_it_did_adds_up_across_restarts()
    {
        var account = Guid.NewGuid();
        var first = new DateTimeOffset(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
        using (var store = Open())
        {
            Assert.Null(await store.LoadStats(account));
            store.SaveJoin(account, first);
            store.AddStats(account, new AccountTally(SecondsAtHome: 60, SecondsAway: 0, Placed: 12, Removed: 3, Visits: 0), first.AddMinutes(1));
            store.SaveNickname(account, "Valen", first.AddMinutes(1));
            store.AddStats(account, new AccountTally(SecondsAtHome: 15, SecondsAway: 30, Placed: 0, Removed: 1, Visits: 2), first.AddMinutes(2));
        }

        using var again = Open();
        again.SaveJoin(account, first.AddDays(1));

        Assert.Equal(new AccountRecord("Valen", first, first.AddDays(1), Joins: 2, SecondsAtHome: 75, SecondsAway: 30, PiecesPlaced: 12, PiecesRemoved: 4, Visits: 2),
            await again.LoadStats(account));
    }

    [Fact]
    public async Task The_guides_an_account_has_seen_stay_after_the_server_starts_again_and_are_its_alone()
    {
        Guid account = Guid.NewGuid(), other = Guid.NewGuid();
        using (var store = Open())
        {
            store.SaveGuide(account, Guides.Welcome, DateTimeOffset.UtcNow);
            store.SaveGuide(account, Guides.Welcome, DateTimeOffset.UtcNow);
            store.SaveGuide(other, Guides.Precise, DateTimeOffset.UtcNow);
            store.Flush();
        }

        using var again = Open();
        Assert.Equal([Guides.Welcome], await again.LoadGuides(account));
        Assert.Equal([Guides.Precise], await again.LoadGuides(other));
    }

    // What the gate asks is read before the pieces, and the pieces only for one it lets on: a visit to an island that
    // refuses the visitor reads none of them.
    [Fact]
    public void An_island_another_asks_for_is_read_with_its_pieces_only_where_it_lets_them_on()
    {
        var owner = Guid.NewGuid();
        var barred = Guid.NewGuid();
        using var store = Open();
        var made = store.LoadOrCreate(owner).Id;
        store.SaveAccess(made, AccessMode.Public);
        store.SaveBar(made, new IslandBar(barred, "Griefer", DateTimeOffset.UnixEpoch));
        store.Save(made, Placed(Piece(store.TakeNextPieceId()), Piece(store.TakeNextPieceId())));
        Asked? asked = null;

        var refused = store.Load(owner, island =>
        {
            asked = new Asked(island.Access, island.Bars.Count, island.Count);
            return false;
        }, out var admitted);

        Assert.Equal(new Asked(AccessMode.Public, 1, 0), asked);
        Assert.False(admitted);
        Assert.Equal(made, refused?.Id);
        Assert.Equal(0, refused?.Count);
        Assert.Equal(AccessMode.Public, refused?.Access);
        Assert.True(refused?.Bars.ContainsKey(barred));

        var let = store.Load(owner, _ => true, out admitted);
        Assert.True(admitted);
        Assert.Equal(2, let?.Count);
        Assert.Null(store.Load(Guid.NewGuid(), _ => true, out admitted));
        Assert.False(admitted);
    }

    // A guest calls an island by its owner's nickname, which the store keeps (accounts).
    [Fact]
    public void An_island_is_read_with_the_nickname_its_owner_was_last_seen_with()
    {
        var owner = Guid.NewGuid();
        using var store = Open();
        Assert.Equal("", store.LoadOrCreate(owner).OwnerName);

        store.SaveNickname(owner, "Valen", DateTimeOffset.UnixEpoch);

        Assert.Equal("Valen", store.Load(owner)?.OwnerName);
    }


    // What an island stands without of the game's own world is kept for each location it stood at, written with the
    // change that cleared it or brought it back.
    [Fact]
    public void What_an_island_stands_without_is_kept_by_location_after_the_server_starts_again()
    {
        var owner = Guid.NewGuid();
        const uint Rock = 0x000250A2;
        const uint Ruin = 0x00028F66;
        const uint Wall = 0x0002D102;
        using (var store = Open())
        {
            var island = store.LoadOrCreate(owner).Id;
            store.Save(island, new BuildChange([]) { Clears = [new ClearEdit("kvatch", Rock, true), new ClearEdit("kvatch", Ruin, true), new ClearEdit("", Wall, true)] });
            // A piece placed and a reference brought back in one change, as an undo may make it
            store.Save(island, new BuildChange([new PieceEdit(null, Piece(1))]) { Clears = [new ClearEdit("kvatch", Ruin, false)] });
            store.SaveLocation(island, "kvatch");
            store.Flush();
        }

        using var again = Open();
        var read = again.LoadOrCreate(owner);

        Assert.Empty(_log.Errors);
        Assert.Equal("kvatch", read.Location);
        Assert.Equal([Rock], read.Cleared);
        Assert.Equal(1, read.Count);
        read.Location = IslandLocations.Scratch;
        Assert.Equal([Wall], read.Cleared);
    }

    // The island in memory never asks for it, but a file can be behind: a reference brought back that the file does
    // not hold as cleared deletes nothing, and stops nothing.
    [Fact]
    public void A_reference_brought_back_that_the_file_does_not_hold_as_cleared_does_not_stop_the_store()
    {
        var owner = Guid.NewGuid();
        const uint Rock = 0x000250A2;
        using var store = Open();
        var island = store.LoadOrCreate(owner).Id;

        store.Save(island, new BuildChange([]) { Clears = [new ClearEdit("", Rock, false)] });
        store.Save(island, new BuildChange([]) { Clears = [new ClearEdit("", Rock, true)] });
        store.Flush();

        Assert.Empty(_log.Errors);
        Assert.Equal([Rock], store.LoadOrCreate(owner).Cleared);
    }

    // What an island read without its pieces held as it was asked whether it lets someone on: its access, its bars and
    // its pieces.
    private readonly record struct Asked(AccessMode Access, int Bars, int Pieces);
}
