using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Backups;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Backups;

public sealed class IslandBackupsTests : IDisposable, IBackupAnswers
{
    private const string Wall = "StoneWall01";

    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly PlayerId Bob = PlayerIds.Number(2);

    private static readonly Guid Owner = Guid.NewGuid();

    private readonly TempFolder _folder = new();

    private readonly ListLogger _log = new();

    private readonly IslandStore _store;

    private readonly IslandSessions _sessions;

    private readonly IslandBuilds _builds;

    private readonly IslandBackups _backups;

    private DateTimeOffset _now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    // What went to the games, in order: to whom, what, and the ids of the pieces it named.
    private readonly List<Answer> _answers = [];

    // The backups each player was shown last.
    private readonly Dictionary<PlayerId, ShownBackups> _shown = [];

    public IslandBackupsTests()
    {
        _store = new IslandStore(DatabasePath, _log);
        _sessions = new IslandSessions(_store);
        var catalogue = new PieceCatalogue([new PieceEntry(Wall, "/Game/Forms/worldobjects/static/StoneWall01.StoneWall01")]);
        var desk = new BuildDesk(catalogue, new IslandShape(12_800f, 12_800f, 1_600f), mostPieces: 2_000, _store.TakeNextPieceId);
        _builds = new IslandBuilds(_sessions, desk, _store.Save, _store.SaveWeather, this, saveGround: _store.SaveGround);
        _backups = new IslandBackups(_sessions, _store, this, _log, () => _now, shapeOf: desk.ShapeOf);
        Enter(Ann);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    private string DatabasePath => Path.Combine(_folder.Path, "islands.sqlite");

    void IBuildAnswers.Refused(PlayerId builder, int tag, BuildRefusal refusal) => _answers.Add(new Answer(builder, refusal.ToString(), []));

    void IBuildAnswers.Placed(PlayerId to, long island, int tag, long[] ids, string[] keys, float[] numbers) => _answers.Add(new Answer(to, "Placed", ids));

    void IBuildAnswers.Moved(PlayerId to, long island, int tag, long[] ids, float[] numbers) => _answers.Add(new Answer(to, "Moved", ids));

    void IBuildAnswers.Removed(PlayerId to, long island, int tag, long[] ids) => _answers.Add(new Answer(to, "Removed", ids));

    void IBuildAnswers.WeatherSet(IslandSession session) => _answers.Add(new Answer(default, $"Weather {session.Island.Weather}", []));

    void IBuildAnswers.GroundSet(IslandSession session) => _answers.Add(new Answer(default, $"Ground {session.Island.Ground}", []));

    void IBuildAnswers.SizeSet(IslandSession session) => _answers.Add(new Answer(default, $"Size {session.Island.Size}", []));

    void IBuildAnswers.HourSet(IslandSession session) => _answers.Add(new Answer(default, $"Hour {session.Island.HourShift}", []));

    void IBuildAnswers.Used(PlayerId builder, string[] keys)
    {
    }

    void IBackupAnswers.ShowBackups(PlayerId to, long island, int saved, int pieces, string[] notes, string[] weathers, long[] numbers)
    {
        Assert.True(BackupWire.TryRead(notes, weathers, numbers, out var slots));
        _shown[to] = new ShownBackups(saved, pieces, slots);
        _answers.Add(new Answer(to, "Backups", []));
    }

    void IBackupAnswers.PutInFlight(PlayerId visitor) => _answers.Add(new Answer(visitor, "Flight", []));

    void IBackupAnswers.BroughtBack(PlayerId to, long island) => _answers.Add(new Answer(to, "BroughtBack", []));

    // On the owner's island, as the owner's account unless another is named, with its backups read.
    private void Enter(PlayerId player, Guid? account = null)
    {
        _sessions.Enter(player, account ?? Owner, Owner);
        _store.Flush();
    }

    private Island Island => _sessions.TryFind(Ann, out var session) ? session.Island : throw new InvalidOperationException("Ann is on no island.");

    private BackupSlot Shown(int slot) => _shown[Ann].Slots[slot - 1];

    private static float[] At(params float[] xs) => PieceWire.Write([.. xs.Select(x => new PieceSpot(new Vector3(x, 0f, 0f), Vector3.Zero, 1f))]);

    // Walls placed by the owner, as a builder places them: their ids.
    private long[] Place(params float[] xs)
    {
        _builds.Place(Ann, Owner, tag: 1, [.. xs.Select(_ => Wall)], At(xs));
        var ids = _answers.Last(answer => answer.To == Ann && answer.What == "Placed").Ids;
        _answers.Clear();
        return ids;
    }

    private List<StandingPiece> PiecesNow() => [.. Island.Pieces.OrderBy(piece => piece.Id)];

    // Saved while the island was larger: its pieces would stand in the water.
    [Fact]
    public void A_backup_with_a_piece_where_the_island_has_no_room_now_is_not_brought_back_until_it_has()
    {
        _builds.SetSize(Ann, Owner, "large");
        Place(8_500f);
        _backups.Save(Ann, Owner, 1, "");
        _builds.RemoveAll(Ann, Owner);
        _builds.SetSize(Ann, Owner, IslandSizes.Usual);
        _answers.Clear();

        _backups.BringBack(Ann, Owner, 1);
        Assert.Equal(nameof(BuildRefusal.BackupOutside), Assert.Single(_answers).What);
        Assert.Equal(0, Island.Count);

        _builds.SetSize(Ann, Owner, "large");
        _backups.BringBack(Ann, Owner, 1);
        Assert.Equal(1, Island.Count);
    }

    [Fact]
    public async Task A_save_holds_the_islands_pieces_and_weather_under_its_note_and_is_written()
    {
        Place(0f, 100f);
        _builds.SetWeather(Ann, Owner, "thunderstorm");
        _answers.Clear();

        _backups.Save(Ann, Owner, 1, "  Walls finished ");

        Assert.Equal(1, _shown[Ann].Saved);
        Assert.Equal(2, _shown[Ann].Pieces);
        Assert.Equal(new BackupSlot(1, true, "Walls finished", "thunderstorm", 0, 2, 0), Shown(1));
        Assert.Equal([false, false], new[] { Shown(2).Saved, Shown(3).Saved });
        _store.Flush();
        var onDisk = Assert.Single(await _store.LoadBackups(Island.Id));
        Assert.Equal(1, onDisk.Slot);
        Assert.Equal("Walls finished", onDisk.Note);
        Assert.Equal("thunderstorm", onDisk.Weather);
        Assert.Equal(_now, onDisk.SavedAt);
        Assert.Equal(PiecesNow(), onDisk.Pieces.OrderBy(piece => piece.Id));
    }

    // Piece ids are never given twice: a piece of the backup is on the island still, moved or not, or gone.
    [Fact]
    public void Bringing_back_changes_only_what_differs_and_leaves_alone_what_is_the_same()
    {
        var ids = Place(0f, 100f, 200f);
        _backups.Save(Ann, Owner, 1, "");
        var saved = PiecesNow();
        _builds.Remove(Ann, Owner, 2, [ids[0]]);
        _builds.Move(Ann, Owner, 3, [ids[1]], At(150f));
        var added = Place(300f).Single();

        _backups.BringBack(Ann, Owner, 1);

        var pieces = _answers.Where(answer => answer.Ids.Length > 0).ToList();
        Assert.Equal(["Removed", "Placed", "Moved"], pieces.Select(answer => answer.What));
        Assert.Equal(new long[][] { [added], [ids[0]], [ids[1]] }, pieces.Select(answer => answer.Ids));
        Assert.Equal(saved, PiecesNow());
        _store.Flush();
        Assert.Equal(saved, _store.LoadOrCreate(Owner).Pieces.OrderBy(piece => piece.Id));
    }

    [Fact]
    public void Everyone_on_the_island_goes_into_flight_first_and_hears_the_change_and_then_that_it_was_brought_back()
    {
        Enter(Bob);
        Place(0f);
        _backups.Save(Ann, Owner, 2, "");
        Place(100f);

        _backups.BringBack(Ann, Owner, 2);

        Assert.Equal(["Flight", "Removed", "BroughtBack"], _answers.Where(answer => answer.To == Bob).Select(answer => answer.What));
        Assert.Equal(["Flight", "Removed", "BroughtBack", "Backups"], _answers.Where(answer => answer.To == Ann).Select(answer => answer.What));
        Assert.True(_answers.FindLastIndex(answer => answer.What == "Flight") < _answers.FindIndex(answer => answer.What == "Removed"));
    }

    // Their steps point at a state of the island that is gone.
    [Fact]
    public void Bringing_back_ends_every_builders_undo_and_redo()
    {
        Enter(Bob);
        Place(0f);
        _backups.Save(Ann, Owner, 1, "");
        Place(100f);
        Place(200f);
        _builds.Undo(Ann, Owner);
        _builds.Place(Bob, Owner, tag: 1, [Wall], At(300f));

        _backups.BringBack(Ann, Owner, 1);
        _answers.Clear();
        _builds.Undo(Ann, Owner);
        _builds.Redo(Ann, Owner);
        _builds.Undo(Bob, Owner);

        Assert.Equal(Enumerable.Repeat(nameof(BuildRefusal.NothingToUndo), 3), _answers.Select(answer => answer.What));
        Assert.Equal(1, Island.Count);
    }

    [Fact]
    public void The_weather_comes_back_with_the_pieces_and_is_written()
    {
        Place(0f);
        _builds.SetWeather(Ann, Owner, "thunderstorm");
        _backups.Save(Ann, Owner, 1, "");
        _builds.SetWeather(Ann, Owner, "clear");
        _answers.Clear();

        _backups.BringBack(Ann, Owner, 1);

        Assert.Equal("thunderstorm", Island.Weather);
        Assert.Contains(_answers, answer => answer.What == "Weather thunderstorm");
        _store.Flush();
        Assert.Equal("thunderstorm", _store.LoadOrCreate(Owner).Weather);
    }

    [Fact]
    public async Task The_ground_comes_back_with_the_pieces_and_is_written()
    {
        Place(0f);
        _builds.SetGround(Ann, Owner, "snow");
        _backups.Save(Ann, Owner, 1, "");
        _builds.SetGround(Ann, Owner, "grass");
        _answers.Clear();

        _backups.BringBack(Ann, Owner, 1);

        Assert.Equal("snow", Island.Ground);
        Assert.Contains(_answers, answer => answer.What == "Ground snow");
        _store.Flush();
        Assert.Equal("snow", _store.LoadOrCreate(Owner).Ground);
        Assert.Equal("snow", Assert.Single(await _store.LoadBackups(Island.Id)).Ground);
    }

    // The way back after clearing an island by mistake.
    [Fact]
    public void An_island_with_no_pieces_is_not_saved_but_can_still_be_brought_back()
    {
        _backups.Save(Ann, Owner, 1, "");
        Assert.Equal(nameof(BuildRefusal.NothingToSave), _answers.Single().What);

        var ids = Place(0f, 100f);
        _backups.Save(Ann, Owner, 1, "");
        _builds.Remove(Ann, Owner, tag: 2, ids);
        _answers.Clear();

        _backups.BringBack(Ann, Owner, 1);

        Assert.Equal(2, Island.Count);
        Assert.Equal(ids.Order(), Island.Pieces.Select(piece => piece.Id).Order());
    }

    [Fact]
    public void A_second_bringing_back_within_ten_seconds_is_refused()
    {
        Place(0f);
        _backups.Save(Ann, Owner, 1, "");
        _backups.BringBack(Ann, Owner, 1);
        _answers.Clear();

        _now += IslandBackups.BringBackWait - TimeSpan.FromSeconds(1);
        _backups.BringBack(Ann, Owner, 1);

        Assert.Equal(nameof(BuildRefusal.TooSoon), _answers.Single().What);

        _answers.Clear();
        _now += TimeSpan.FromSeconds(1);
        _backups.BringBack(Ann, Owner, 1);

        Assert.Contains(_answers, answer => answer.What == "BroughtBack");
    }

    // Each save copies the island on the store's thread, which a join's read of an island waits behind.
    [Fact]
    public void A_second_save_within_a_few_seconds_is_refused_in_any_slot()
    {
        Place(0f);
        _backups.Save(Ann, Owner, 1, "First");
        _answers.Clear();

        _now += IslandBackups.SaveWait - TimeSpan.FromSeconds(1);
        _backups.Save(Ann, Owner, 1, "Over it");
        _backups.Save(Ann, Owner, 2, "Beside it");

        Assert.Equal(Enumerable.Repeat(nameof(BuildRefusal.TooSoon), 2), _answers.Select(answer => answer.What));
        Assert.Equal("First", Shown(1).Note);
        Assert.False(Shown(2).Saved);

        _now += TimeSpan.FromSeconds(1);
        _backups.Save(Ann, Owner, 2, "Beside it");

        Assert.Equal("Beside it", Shown(2).Note);
    }

    // Who may come and where they arrive are no part of a backup: bringing one back would open a closed island.
    [Fact]
    public void Bringing_back_never_changes_who_may_come_the_bars_or_where_arrivals_stand()
    {
        Place(0f);
        _backups.Save(Ann, Owner, 1, "");
        var barred = new IslandBar(Guid.NewGuid(), "Griefer", _now);
        var spot = new ArrivalSpot(new Vector3(100f, 200f, 300f), 90f);
        Island.Access = AccessMode.Invited;
        Island.Arrival = spot;
        Island.Bars[barred.Account] = barred;
        _store.SaveAccess(Island.Id, AccessMode.Invited);
        _store.SaveArrival(Island.Id, spot);
        _store.SaveBar(Island.Id, barred);
        _now += IslandBackups.BringBackWait;

        _backups.BringBack(Ann, Owner, 1);

        Assert.Equal(AccessMode.Invited, Island.Access);
        Assert.Equal(spot, Island.Arrival);
        Assert.Equal([barred], Island.Bars.Values);
        _store.Flush();
        var read = _store.LoadOrCreate(Owner);
        Assert.Equal(AccessMode.Invited, read.Access);
        Assert.Equal(spot, read.Arrival);
        Assert.Equal([barred], read.Bars.Values);
    }

    // A key a later build dropped, or a file written by hand: the owner could not pick it either.
    [Fact]
    public void A_weather_this_build_does_not_know_is_brought_back_and_shown_as_the_games_own()
    {
        var carl = PlayerIds.Number(3);
        var account = Guid.NewGuid();
        var island = _store.LoadOrCreate(account).Id;
        _store.SaveBackup(island, 1, "", "sandstorm", _now);
        _sessions.Enter(carl, account);
        _store.Flush();
        _builds.SetWeather(carl, account, "fog");

        _backups.BringBack(carl, account, 1);

        Assert.Equal(IslandWeathers.TheGames, _sessions.TryFind(carl, out var session) ? session.Island.Weather : null);
        Assert.Equal(IslandWeathers.TheGames, _shown[carl].Slots[0].Weather);
        _store.Flush();
        Assert.Equal(IslandWeathers.TheGames, _store.LoadOrCreate(account).Weather);
    }

    [Fact]
    public void Nobody_but_the_owner_saves_empties_brings_back_or_is_shown_the_backups()
    {
        var stranger = Guid.NewGuid();
        Enter(Bob, stranger);
        Place(0f);
        _backups.Save(Ann, Owner, 1, "");
        _answers.Clear();

        _backups.Ask(Bob, stranger);
        _backups.Save(Bob, stranger, 2, "");
        _backups.Clear(Bob, stranger, 1);
        _backups.BringBack(Bob, stranger, 1);

        Assert.Equal(Enumerable.Repeat(nameof(BuildRefusal.NotYours), 3), _answers.Select(answer => answer.What));
        Assert.False(_shown.ContainsKey(Bob));
        Assert.True(Shown(1).Saved);
    }

    [Theory]
    [InlineData(0, "")]
    [InlineData(4, "")]
    [InlineData(1, "A note longer than thirty-two letters")]
    [InlineData(1, "Two\nlines")]
    public void A_slot_out_of_range_or_a_note_the_page_would_not_send_is_refused(int slot, string note)
    {
        Place(0f);

        _backups.Save(Ann, Owner, slot, note);

        Assert.Equal(nameof(BuildRefusal.Malformed), _answers.Single().What);
        Assert.False(_shown.ContainsKey(Ann));
    }

    [Fact]
    public async Task An_emptied_slot_holds_nothing_on_disk_and_cannot_be_brought_back()
    {
        Place(0f);
        _backups.Save(Ann, Owner, 3, "For now");

        _backups.Clear(Ann, Owner, 3);

        Assert.False(Shown(3).Saved);
        _answers.Clear();
        _backups.BringBack(Ann, Owner, 3);
        _backups.Clear(Ann, Owner, 3);
        Assert.Equal(Enumerable.Repeat(nameof(BuildRefusal.NoSuchBackup), 2), _answers.Select(answer => answer.What));
        _store.Flush();
        Assert.Empty(await _store.LoadBackups(Island.Id));
    }

    [Fact]
    public void Each_slot_says_how_long_ago_it_was_saved_and_how_much_bringing_it_back_would_change()
    {
        var ids = Place(0f, 100f, 200f);
        _backups.Save(Ann, Owner, 1, "");
        _builds.Remove(Ann, Owner, 2, [ids[0]]);
        _builds.Move(Ann, Owner, 3, [ids[1]], At(150f));
        Place(300f, 400f);
        _now += TimeSpan.FromHours(2);

        _backups.Ask(Ann, Owner);

        // The first stands again, the second moves back, the two new ones go
        Assert.Equal(0, _shown[Ann].Saved);
        Assert.Equal(4, _shown[Ann].Pieces);
        Assert.Equal(new BackupSlot(1, true, "", "", 7_200, 3, 4), Shown(1));
    }

    [Fact]
    public void The_owner_is_told_the_backups_once_they_are_read_however_soon_they_asked()
    {
        var carl = PlayerIds.Number(3);
        var account = Guid.NewGuid();
        _sessions.Enter(carl, account);

        _backups.Ask(carl, account);
        _store.Flush();
        _backups.Update();
        _backups.Update();

        Assert.Single(_answers, answer => answer.To == carl && answer.What == "Backups");
    }

    [Fact]
    public void More_pieces_than_a_message_carries_go_in_parts()
    {
        var first = Place([.. Enumerable.Range(0, PieceWire.MostPerMessage).Select(index => index * 10f)]);
        var second = Place([.. Enumerable.Range(0, 50).Select(index => 5_000f + index * 10f)]);
        _backups.Save(Ann, Owner, 1, "");
        _builds.Remove(Ann, Owner, tag: 2, first);
        _builds.Remove(Ann, Owner, tag: 3, second);
        _answers.Clear();

        _backups.BringBack(Ann, Owner, 1);

        Assert.Equal([PieceWire.MostPerMessage, 50], _answers.Where(answer => answer.What == "Placed").Select(answer => answer.Ids.Length));
    }

    // Written then, a slot would be written over by what the read brings.
    [Fact]
    public void Backups_that_could_not_be_read_are_never_changed_and_the_log_says_so_once()
    {
        var carl = PlayerIds.Number(3);
        var account = Guid.NewGuid();
        Run("DROP TABLE island_backup_pieces");
        _sessions.Enter(carl, account);
        _store.Flush();

        _backups.Save(carl, account, 1, "");
        _backups.BringBack(carl, account, 1);

        Assert.Equal(Enumerable.Repeat(nameof(BuildRefusal.BackupsUnread), 2), _answers.Select(answer => answer.What));
        Assert.Contains("could not be read", Assert.Single(_log.Errors));
    }

    private void Run(string sql)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={DatabasePath};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    // What went to a game: to whom, what, and the ids of the pieces it named.
    private readonly record struct Answer(PlayerId To, string What, long[] Ids);

    // The backups a player was shown: the slot a save was answered for, the island's pieces, and the slots.
    private readonly record struct ShownBackups(int Saved, int Pieces, BackupSlot[] Slots);
}
