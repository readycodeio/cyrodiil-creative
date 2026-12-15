using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Accounts;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Accounts;

public sealed class AccountGroupsTests : IDisposable, IGroupAnswers, IBuildAnswers, IAccountAnswers
{
    private const string Wall = "StoneWall01";

    private const string Brazier = "Brazier01";

    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly PlayerId Bob = PlayerIds.Number(2);

    private static readonly Guid Owner = Guid.NewGuid();

    private static readonly Guid Stranger = Guid.NewGuid();

    // The bottom centre and size a game would measure: the pieces are kept round the bottom.
    private static readonly Vector3 Bottom = new(100f, 0f, 0f);

    private static readonly float[] Shape = GroupWire.WriteShape(Bottom, new Vector3(620f, 400f, 550f));

    private readonly TempFolder _folder = new();

    private readonly ListLogger _log = new();

    private readonly IslandStore _store;

    private readonly IslandSessions _sessions;

    private readonly IslandBuilds _builds;

    private readonly AccountGroups _groups;

    private readonly PieceCatalogue _catalogue = new([
        new PieceEntry(Wall, "/Game/Forms/worldobjects/static/StoneWall01.StoneWall01"),
        new PieceEntry(Brazier, "/Game/Forms/worldobjects/static/Brazier01.Brazier01"),
    ]);

    private DateTimeOffset _now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    // What went to the games, in order: to whom, what (a list, pieces, a refusal by name), and what it held.
    private readonly List<Answer> _answers = [];

    public AccountGroupsTests()
    {
        _store = new IslandStore(DatabasePath, _log);
        _sessions = new IslandSessions(_store);
        var desk = new BuildDesk(_catalogue, new IslandShape(12_800f, 12_800f, 1_600f), mostPieces: 2_000, _store.TakeNextPieceId);
        _builds = new IslandBuilds(_sessions, desk, _store.Save, _store.SaveWeather, this);
        _groups = new AccountGroups(_store, _sessions, _catalogue, this, _log, () => _now);
        _sessions.Enter(Ann, Owner);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    private string DatabasePath => Path.Combine(_folder.Path, "islands.sqlite");

    void IGroupAnswers.ShowGroups(PlayerId to, IReadOnlyList<GroupHeader> groups) => _answers.Add(new Answer(to, "Groups", [.. groups], []));

    void IGroupAnswers.GroupPieces(PlayerId to, long group, IReadOnlyList<GroupPiece> pieces) => _answers.Add(new Answer(to, $"Pieces {group}", [], [.. pieces]));

    void IGroupAnswers.Refused(PlayerId to, BuildRefusal refusal) => _answers.Add(new Answer(to, refusal.ToString(), [], []));

    void IBuildAnswers.Refused(PlayerId builder, int tag, BuildRefusal refusal) => _answers.Add(new Answer(builder, refusal.ToString(), [], []));

    void IBuildAnswers.Placed(PlayerId to, long island, int tag, long[] ids, string[] keys, float[] numbers) => _placed.Add(ids);

    void IBuildAnswers.Moved(PlayerId to, long island, int tag, long[] ids, float[] numbers)
    {
    }

    void IBuildAnswers.Removed(PlayerId to, long island, int tag, long[] ids) => _answers.Add(new Answer(to, $"Removed {ids.Length}", [], []));

    void IBuildAnswers.WeatherSet(IslandSession session)
    {
    }

    void IBuildAnswers.GroundSet(IslandSession session)
    {
    }

    void IBuildAnswers.SizeSet(IslandSession session)
    {
    }

    void IBuildAnswers.HourSet(IslandSession session)
    {
    }

    void IBuildAnswers.Used(PlayerId builder, string[] keys)
    {
    }

    void IAccountAnswers.Favourites(PlayerId to, string[] keys) => _answers.Add(new Answer(to, "Favourites", [], []));

    void IAccountAnswers.Recent(PlayerId to, string[] keys) => _answers.Add(new Answer(to, "Recent", [], []));

    void IAccountAnswers.Refused(PlayerId to, BuildRefusal refusal) => _answers.Add(new Answer(to, refusal.ToString(), [], []));

    // The ids of each placing told, in order.
    private readonly List<long[]> _placed = [];

    private Island Island => _sessions.TryFind(Ann, out var session) ? session.Island : throw new InvalidOperationException("Ann is on no island.");

    // The player joins, the store answers in its own time, and the next tick takes the answer.
    private void JoinAndRead() => JoinAndRead(Ann, Owner);

    private void JoinAndRead(PlayerId player, Guid account)
    {
        _groups.Join(player, account);
        _store.Flush();
        _groups.Update();
    }

    private static PieceSpot At(float x, float yaw = 0f, float scale = 1f, bool collides = true) =>
        new(new Vector3(x, 0f, 0f), new Vector3(0f, yaw, 0f), scale, collides);

    // Pieces placed by the owner as a builder places them: their ids.
    private long[] Place(params PieceSpot[] spots)
    {
        _builds.Place(Ann, Owner, tag: 1, [.. spots.Select((_, index) => index % 2 == 0 ? Wall : Brazier)], PieceWire.Write(spots));
        return _placed[^1];
    }

    private long[] PlaceWalls(int count) => Place([.. Enumerable.Range(0, count).Select(index => At(index * 10f))]);

    private GroupHeader[] Shown(PlayerId player) => _answers.Last(answer => answer.To == player && answer.What == "Groups").Groups;

    private string[] Said() => [.. _answers.Select(answer => answer.What)];

    [Fact]
    public void The_list_goes_to_the_game_each_time_it_asks_for_its_island_once_read()
    {
        _groups.Join(Ann, Owner);
        _groups.Ask(Ann);
        Assert.Empty(_answers);

        _store.Flush();
        _groups.Update();
        _groups.Update();
        Assert.Equal(["Groups"], Said());

        // A load or a reconnect: the game counts what it heard before as unread until it hears it again
        _groups.Ask(Ann);
        Assert.Equal(["Groups", "Groups"], Said());
        Assert.Empty(Shown(Ann));
    }

    [Fact]
    public async Task A_save_reads_the_pieces_from_the_island_round_the_bottom_centre_and_writes_them()
    {
        JoinAndRead();
        var ids = Place(At(100f, yaw: 90f, scale: 2.5f), At(300f, collides: false));

        _groups.Save(Ann, "  Gatehouse bay ", ids, Shape, cover: "brazier01");

        var group = Assert.Single(Shown(Ann));
        Assert.Equal("Gatehouse bay", group.Name);
        Assert.Equal(Brazier, group.Cover);
        Assert.Equal(2, group.Pieces);
        Assert.Equal(new Vector3(620f, 400f, 550f), group.Size);
        _store.Flush();
        Assert.Equal([group], await _store.LoadGroups(Owner));
        Assert.Equal([new GroupPiece(Wall, At(0f, yaw: 90f, scale: 2.5f)), new GroupPiece(Brazier, At(200f, collides: false))], await _store.LoadGroupPieces(Owner, group.Id));
    }

    [Fact]
    public void A_groups_pieces_go_to_the_game_once_read_when_it_asks_for_them()
    {
        JoinAndRead();
        _groups.Save(Ann, "Lamp", Place(At(100f), At(110f)), Shape, cover: "");
        var group = Shown(Ann)[0];
        _answers.Clear();

        _groups.AskPieces(Ann, group.Id);
        _groups.AskPieces(Ann, group.Id);
        Assert.Empty(_answers);
        _store.Flush();
        _groups.Update();

        var answer = Assert.Single(_answers);
        Assert.Equal($"Pieces {group.Id}", answer.What);
        Assert.Equal([Wall, Brazier], answer.Pieces.Select(piece => piece.Key));
        Assert.Equal(Wall, group.Cover);
    }

    [Fact]
    public void Two_pieces_save_and_two_hundred_and_fifty_save_and_one_or_more_say_why_not()
    {
        JoinAndRead();
        var many = PlaceWalls(GroupWire.MostPieces);
        var one = PlaceWalls(1);

        _groups.Save(Ann, "Pair", many[..2], Shape, "");
        _now += AccountGroups.SaveWait;
        _groups.Save(Ann, "Whole row", many, Shape, "");
        _now += AccountGroups.SaveWait;
        _groups.Save(Ann, "One", one, Shape, "");
        _groups.Save(Ann, "Too many", [.. many, .. one], Shape, "");

        Assert.Equal(["Groups", "Groups", nameof(BuildRefusal.Malformed), nameof(BuildRefusal.TooMany)], Said());
        Assert.Equal([GroupWire.MostPieces, 2], Shown(Ann).Select(group => group.Pieces));
    }

    [Theory]
    [InlineData("")]
    [InlineData("A name of forty-one letters, one too many")]
    public void A_name_the_page_would_not_send_is_refused(string name)
    {
        JoinAndRead();

        _groups.Save(Ann, name, PlaceWalls(2), Shape, "");

        Assert.Equal([nameof(BuildRefusal.Malformed)], Said());
    }

    [Fact]
    public void Pieces_that_are_not_on_the_island_or_a_shape_that_does_not_read_save_nothing()
    {
        JoinAndRead();
        var ids = PlaceWalls(2);

        _groups.Save(Ann, "Gone", [ids[0], 999_999], Shape, "");
        _groups.Save(Ann, "Twice", [ids[0], ids[0]], Shape, "");
        _groups.Save(Ann, "No shape", ids, [1f, 2f], "");

        Assert.Equal([nameof(BuildRefusal.NoSuchPiece), nameof(BuildRefusal.Malformed), nameof(BuildRefusal.Malformed)], Said());
    }

    [Fact]
    public void A_visitor_who_may_not_build_saves_nothing_of_the_island()
    {
        _sessions.Enter(Bob, Stranger, Owner);
        JoinAndRead(Bob, Stranger);

        _groups.Save(Bob, "Theirs", PlaceWalls(2), Shape, "");

        Assert.Equal([nameof(BuildRefusal.NotYours)], Said());
    }

    [Fact]
    public void An_account_keeps_fifty_groups_and_the_fifty_first_is_refused()
    {
        JoinAndRead();
        var ids = PlaceWalls(2);
        for (var index = 0; index < GroupWire.MostGroups; index++)
        {
            _groups.Save(Ann, $"Group {index + 1}", ids, Shape, "");
            _now += AccountGroups.SaveWait;
        }

        _groups.Save(Ann, "One too many", ids, Shape, "");

        Assert.Equal(nameof(BuildRefusal.GroupsFull), Said()[^1]);
        Assert.Equal(GroupWire.MostGroups, Shown(Ann).Length);
        Assert.Equal("Group 50", Shown(Ann)[0].Name);
    }

    // Each save writes up to 250 rows on the store's thread, which a join's read of an island waits behind.
    [Fact]
    public void A_second_save_within_two_seconds_is_refused()
    {
        JoinAndRead();
        var ids = PlaceWalls(2);
        _groups.Save(Ann, "First", ids, Shape, "");

        _now += AccountGroups.SaveWait - TimeSpan.FromMilliseconds(1);
        _groups.Save(Ann, "Second", ids, Shape, "");
        Assert.Equal(nameof(BuildRefusal.TooSoon), Said()[^1]);

        _now += TimeSpan.FromMilliseconds(1);
        _groups.Save(Ann, "Second", ids, Shape, "");
        Assert.Equal(["Second", "First"], Shown(Ann).Select(group => group.Name));
    }

    [Fact]
    public async Task A_group_renamed_or_deleted_is_so_on_disk_and_the_pieces_stamped_from_it_stay()
    {
        JoinAndRead();
        var ids = PlaceWalls(2);
        _groups.Save(Ann, "First", ids, Shape, "");
        _now += AccountGroups.SaveWait;
        _groups.Save(Ann, "Second", ids, Shape, "");
        var second = Shown(Ann)[0];
        var first = Shown(Ann)[1];

        _groups.Rename(Ann, first.Id, " Gatehouse bay ");
        _groups.Delete(Ann, second.Id);

        Assert.Equal([first with { Name = "Gatehouse bay" }], Shown(Ann));
        Assert.Equal(2, Island.Count);
        _store.Flush();
        Assert.Equal([first with { Name = "Gatehouse bay" }], await _store.LoadGroups(Owner));
        Assert.Null(await _store.LoadGroupPieces(Owner, second.Id));
        Assert.Equal(0L, Count($"SELECT COUNT(*) FROM saved_group_pieces WHERE group_id = {second.Id}"));
        Assert.Equal(2L, Count($"SELECT COUNT(*) FROM saved_group_pieces WHERE group_id = {first.Id}"));
    }

    [Fact]
    public void A_group_the_account_does_not_have_is_neither_renamed_deleted_nor_read()
    {
        JoinAndRead();
        _groups.Save(Ann, "Mine", PlaceWalls(2), Shape, "");
        var mine = Shown(Ann)[0];
        _sessions.Enter(Bob, Stranger);
        JoinAndRead(Bob, Stranger);
        _answers.Clear();

        _groups.Rename(Bob, mine.Id, "Theirs now");
        _groups.Delete(Bob, mine.Id);
        _groups.AskPieces(Bob, mine.Id);

        Assert.Equal(Enumerable.Repeat(nameof(BuildRefusal.NoSuchGroup), 3), Said());
    }

    // A list written before the one on disk was read would not hold what the read brings.
    [Fact]
    public void Nothing_changes_the_groups_before_they_are_read()
    {
        _groups.Join(Ann, Owner);

        _groups.Save(Ann, "Early", PlaceWalls(2), Shape, "");
        _groups.Rename(Ann, 1, "Early");
        _groups.AskPieces(Ann, 1);

        Assert.Equal(Enumerable.Repeat(nameof(BuildRefusal.GroupsUnread), 3), Said());
    }

    [Fact]
    public void A_list_that_could_not_be_read_is_never_changed_and_the_log_says_so_once()
    {
        _store.Flush();
        Run("DROP TABLE saved_group_pieces; DROP TABLE saved_groups;");
        _groups.Join(Ann, Owner);
        _store.Flush();
        _groups.Update();
        _groups.Update();

        _groups.Save(Ann, "Never", PlaceWalls(2), Shape, "");

        Assert.Equal([nameof(BuildRefusal.GroupsUnread)], Said());
        Assert.Contains("could not be read", Assert.Single(_log.Errors));
    }

    // A builder takes one group in hand at a time: a game asking for many is held to a few reads at once.
    [Fact]
    public void A_game_has_a_few_reads_of_pieces_waiting_at_most()
    {
        JoinAndRead();
        var ids = PlaceWalls(2);
        for (var index = 0; index <= AccountGroups.MostReadsWaiting; index++)
        {
            _groups.Save(Ann, $"Group {index}", ids, Shape, "");
            _now += AccountGroups.SaveWait;
        }

        var groups = Shown(Ann);
        _answers.Clear();
        foreach (var group in groups)
            _groups.AskPieces(Ann, group.Id);

        Assert.Equal([nameof(BuildRefusal.TooFast)], Said());
        _store.Flush();
        _groups.Update();
        Assert.Equal(AccountGroups.MostReadsWaiting, _answers.Count(answer => answer.What.StartsWith("Pieces", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_piece_the_catalogue_no_longer_has_is_left_out_of_the_pieces_sent()
    {
        JoinAndRead();
        _groups.Save(Ann, "Old", PlaceWalls(3), Shape, "");
        var group = Shown(Ann)[0];
        _store.Flush();
        Run($"UPDATE saved_group_pieces SET key = 'Dropped01' WHERE group_id = {group.Id} AND position = 1");
        _answers.Clear();

        _groups.AskPieces(Ann, group.Id);
        _store.Flush();
        _groups.Update();

        Assert.Equal([Wall, Wall], _answers.Single().Pieces.Select(piece => piece.Key));
    }

    [Fact]
    public void A_player_who_left_is_sent_nothing()
    {
        JoinAndRead();
        _groups.Save(Ann, "Lamp", PlaceWalls(2), Shape, "");
        var group = Shown(Ann)[0];
        _answers.Clear();

        _groups.AskPieces(Ann, group.Id);
        _groups.Leave(Ann);
        _store.Flush();
        _groups.Update();
        _groups.Ask(Ann);

        Assert.Empty(_answers);
    }

    // Twelve pieces of a corner as a builder stood them: turned, sized, some walked through, one tipped.
    private static PieceSpot[] Corner() =>
    [
        .. Enumerable.Range(0, 12).Select(index => new PieceSpot(
            new Vector3(100f + index * 37f, -50f + index * 11f, index * 5f),
            new Vector3(index == 3 ? 30f : 0f, index * 15f, 0f),
            1f + index * 0.25f,
            Collides: index % 4 != 0)),
    ];

    // The corner saved as a group, and its pieces as the game holds them: asked of the server, and read off the wire.
    private GroupPieces SaveCorner(PieceSpot[] corner)
    {
        JoinAndRead();
        _groups.Save(Ann, "Corner", Place(corner), Shape, "");
        var group = Shown(Ann)[0].Id;
        _groups.AskPieces(Ann, group);
        _store.Flush();
        _groups.Update();

        var pieces = _answers.Last(answer => answer.What == $"Pieces {group}").Pieces;
        Assert.True(PieceWire.TryRead(PieceWire.Write([.. pieces.Select(piece => piece.Spot)]), pieces.Length, out var spots));
        _answers.Clear();
        return new GroupPieces([.. pieces.Select(piece => piece.Key)], spots);
    }

    // The group stamped as the game stamps it (BuildTool): every piece where GroupStamp stands it, with the bottom centre
    // at a point and the group turned, sent as one placing. The ids the server gave, none when it refused.
    private long[] Stamp(GroupPieces group, Vector3 at, float yaw)
    {
        var placings = _placed.Count;
        _builds.Place(Ann, Owner, tag: 7, group.Keys, PieceWire.Write(GroupStamp.Stand(group.Spots, at, yaw)));
        return _placed.Count > placings ? _placed[^1] : [];
    }

    // A stamp is one placing: one step of undo takes all of it.
    [Fact]
    public void A_group_stamps_back_as_it_stood_and_after_two_stamps_undo_takes_the_second_whole_and_redo_brings_it_back()
    {
        var corner = Corner();
        var group = SaveCorner(corner);

        // Where it was saved, unturned: every piece as it stood.
        var first = Stamp(group, Bottom, yaw: 0f);
        Assert.Equal(corner.Length, first.Length);
        for (var index = 0; index < corner.Length; index++)
        {
            Assert.True(Island.TryFind(first[index], out var piece));
            Assert.Equal(corner[index].Position.X, piece.Spot.Position.X, tolerance: 0.01f);
            Assert.Equal(corner[index].Position.Y, piece.Spot.Position.Y, tolerance: 0.01f);
            Assert.Equal(corner[index].Position.Z, piece.Spot.Position.Z, tolerance: 0.01f);
            Assert.Equal(corner[index] with { Position = piece.Spot.Position }, piece.Spot);
        }

        var second = Stamp(group, new Vector3(2_000f, 1_500f, 0f), yaw: 90f);
        Assert.Equal(36, Island.Count);

        _builds.Undo(Ann, Owner);
        Assert.Equal(24, Island.Count);
        Assert.Equal("Removed 12", Said().Single());
        Assert.All(second, id => Assert.False(Island.TryFind(id, out _)));

        _builds.Redo(Ann, Owner);
        Assert.Equal(36, Island.Count);
        Assert.Equal(second.Order(), _placed[^1].Order());
    }

    // The island's room decides a stamp whole: the game's hand judges it as the server does (BuildTool.ShowGroup).
    [Fact]
    public void A_stamp_the_island_has_no_room_for_places_nothing()
    {
        var group = SaveCorner(Corner());
        for (var placed = Island.Count; placed < 1_995; placed += GroupWire.MostPieces)
            PlaceWalls(Math.Min(GroupWire.MostPieces, 1_995 - placed));

        Assert.Equal(BuildRefusal.IslandFull, BuildRules.JudgeCount(Island.Count, group.Keys.Length, most: 2_000));
        Assert.Empty(Stamp(group, new Vector3(2_000f, 1_500f, 0f), yaw: 90f));

        Assert.Equal(nameof(BuildRefusal.IslandFull), Said().Single());
        Assert.Equal(1_995, Island.Count);
    }

    // The host reads a joining player's lists and groups after their island, however that read ended
    // (IslandHost.OnConnected): a store that gave up waiting for the island still takes theirs without the update
    // thread waiting, and answers them once it is free.
    [Fact]
    public void A_player_whose_island_could_not_be_read_as_they_joined_still_gets_their_lists_and_groups()
    {
        var lists = new AccountLists(_store, _catalogue, this, _log);
        using (var writer = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={DatabasePath};Pooling=False"))
        {
            // Another writer holds the file, and a new island cannot be written: the store gives up waiting for it.
            writer.Open();
            using var hold = writer.BeginTransaction(deferred: false);
            Assert.Throws<TimeoutException>(() => _sessions.Enter(Bob, Stranger));

            lists.Join(Bob, Stranger);
            _groups.Join(Bob, Stranger);
            lists.Ask(Bob);
            _groups.Ask(Bob);
            lists.Update();
            _groups.Update();
            Assert.Empty(_answers);
        }

        Assert.True(SpinWait.SpinUntil(() =>
        {
            lists.Update();
            _groups.Update();
            return _answers.Count == 3;
        }, TimeSpan.FromSeconds(30)));
        Assert.Equal(["Favourites", "Groups", "Recent"], Said().Order());
        Assert.True(_sessions.Enter(Bob, Stranger).Island.Id > 0);
    }

    private long Count(string sql)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={DatabasePath};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (long)command.ExecuteScalar()!;
    }

    private void Run(string sql)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={DatabasePath};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    // What went to a game: to whom, what (a list, pieces, a refusal by name), and what it held.
    private readonly record struct Answer(PlayerId To, string What, GroupHeader[] Groups, GroupPiece[] Pieces);

    // A saved group's pieces as the game holds them: keys, and spots round the bottom centre.
    private readonly record struct GroupPieces(string[] Keys, PieceSpot[] Spots);
}
