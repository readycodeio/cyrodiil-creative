using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Building;

public sealed class IslandBuildsTests : IDisposable, IBuildAnswers
{
    private const string Wall = "StoneWall01";

    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly PlayerId Bob = PlayerIds.Number(2);

    private static readonly Guid Owner = Guid.NewGuid();

    private readonly TempFolder _folder = new();

    private readonly IslandStore _store;

    private readonly IslandSessions _sessions;

    private readonly IslandBuilds _builds;

    private readonly List<Answer> _answers = [];

    private readonly List<BuildChange> _saved = [];

    private readonly List<string> _savedWeathers = [];

    private readonly List<string> _savedGrounds = [];

    private readonly List<float> _savedHourShifts = [];

    private readonly List<string> _savedSizes = [];

    // The server's clock, in seconds.
    private float _now;

    // The hour of the day the world's clock says: ten in the morning until a test says otherwise.
    private float _worldHour = 10f;

    // The pieces each placing used, by the builder who placed them.
    private readonly List<Use> _used = [];

    // What was counted for the builders' accounts: who, pieces placed, pieces removed.
    private readonly List<Built> _built = [];

    // Ann as the server's host keeps her while she is connected: IslandGate marks her on her way to another island.
    private readonly Visitor _ann = new(Ann, Owner);

    public IslandBuildsTests()
    {
        _store = new IslandStore(Path.Combine(_folder.Path, "islands.sqlite"), new ListLogger());
        _sessions = new IslandSessions(_store);
        var catalogue = new PieceCatalogue([new PieceEntry(Wall, "/Game/Forms/worldobjects/static/StoneWall01.StoneWall01")]);
        var desk = new BuildDesk(catalogue, new IslandShape(12_800f, 12_800f, 1_600f), mostPieces: 10, _store.TakeNextPieceId);
        _builds = new IslandBuilds(_sessions, desk, (_, change) => _saved.Add(change), (_, weather) => _savedWeathers.Add(weather), this,
            id => id == Ann && _ann.ChangedIsland, (builder, placed, removed) => _built.Add(new Built(builder, placed, removed)),
            (_, ground) => _savedGrounds.Add(ground), (_, clears) => _cleared.AddRange(clears), (_, shift) => _savedHourShifts.Add(shift), () => _worldHour,
            (_, size) => _savedSizes.Add(size), () => _now);
        _sessions.Enter(Ann, Owner);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    void IBuildAnswers.Refused(PlayerId builder, int tag, BuildRefusal refusal) => _answers.Add(new Answer(builder, refusal.ToString(), tag, []));

    void IBuildAnswers.Placed(PlayerId to, long island, int tag, long[] ids, string[] keys, float[] numbers) => _answers.Add(new Answer(to, nameof(IBuildAnswers.Placed), tag, ids));

    void IBuildAnswers.Moved(PlayerId to, long island, int tag, long[] ids, float[] numbers) => _answers.Add(new Answer(to, nameof(IBuildAnswers.Moved), tag, ids));

    void IBuildAnswers.Removed(PlayerId to, long island, int tag, long[] ids) => _answers.Add(new Answer(to, nameof(IBuildAnswers.Removed), tag, ids));

    void IBuildAnswers.WeatherSet(IslandSession session) => _answers.Add(new Answer(default, session.Island.Weather, IslandBuilds.NoTag, []));

    void IBuildAnswers.GroundSet(IslandSession session) => _answers.Add(new Answer(default, $"Ground {session.Island.Ground}", IslandBuilds.NoTag, []));

    void IBuildAnswers.SizeSet(IslandSession session) => _answers.Add(new Answer(default, $"Size {session.Island.Size}", 0, []));

    void IBuildAnswers.HourSet(IslandSession session) => _answers.Add(new Answer(default, $"Hour {session.Island.HourShift}", IslandBuilds.NoTag, []));

    void IBuildAnswers.Used(PlayerId builder, string[] keys) => _used.Add(new Use(builder, keys));

    private static float[] At(params float[] xs) => PieceWire.Write([.. xs.Select(x => new PieceSpot(new Vector3(x, 0f, 0f), Vector3.Zero, 1f))]);

    private long PlaceOne(float x = 0f)
    {
        _builds.Place(Ann, Owner, tag: 1, [Wall], At(x));
        var id = _answers[^1].Ids.Single();
        _answers.Clear();
        return id;
    }

    [Fact]
    public void A_change_is_written_and_told_to_everyone_on_the_island_with_the_tag_for_the_builder_alone()
    {
        _sessions.Enter(Bob, Guid.NewGuid(), Owner);

        _builds.Place(Ann, Owner, tag: 7, [Wall], At(100f));

        Assert.Single(_saved);
        var told = _answers.OrderBy(answer => answer.To.RawValue).ToList();
        Assert.Equal([Ann, Bob], told.Select(answer => answer.To));
        Assert.Equal([7, IslandBuilds.NoTag], told.Select(answer => answer.Tag));
        Assert.All(_answers, answer => Assert.Equal(nameof(IBuildAnswers.Placed), answer.What));
    }

    [Fact]
    public void A_refused_change_is_told_to_the_builder_alone_and_nothing_is_written()
    {
        _sessions.Enter(Bob, Guid.NewGuid(), Owner);

        _builds.Move(Ann, Owner, tag: 3, [99], At(0f));

        Assert.Equal(Ann, _answers.Single().To);
        Assert.Equal(nameof(BuildRefusal.NoSuchPiece), _answers.Single().What);
        Assert.Equal(3, _answers.Single().Tag);
        Assert.Empty(_saved);
    }

    [Fact]
    public void A_visitor_who_does_not_own_the_island_builds_nothing()
    {
        _sessions.Enter(Bob, Guid.NewGuid(), Owner);

        _builds.Place(Bob, Guid.NewGuid(), tag: 2, [Wall], At(0f));
        _builds.Undo(Bob, Guid.NewGuid());

        Assert.Equal([nameof(BuildRefusal.NotYours), nameof(BuildRefusal.NotYours)], _answers.Select(answer => answer.What));
        Assert.Empty(_saved);
    }

    [Fact]
    public void A_move_that_changes_nothing_still_answers_the_builders_tag_and_is_not_written()
    {
        var id = PlaceOne(50f);
        _saved.Clear();

        _builds.Move(Ann, Owner, tag: 9, [id], At(50f));

        var answer = _answers.Single();
        Assert.Equal(Ann, answer.To);
        Assert.Equal(nameof(IBuildAnswers.Moved), answer.What);
        Assert.Equal(9, answer.Tag);
        Assert.Empty(answer.Ids);
        Assert.Empty(_saved);
    }

    [Fact]
    public void An_undo_takes_the_newest_change_back_and_a_redo_makes_it_again_under_no_tag()
    {
        var id = PlaceOne();

        _builds.Undo(Ann, Owner);
        Assert.Equal(nameof(IBuildAnswers.Removed), _answers.Single().What);
        Assert.Equal(IslandBuilds.NoTag, _answers.Single().Tag);
        Assert.Equal([id], _answers.Single().Ids);

        _answers.Clear();
        _builds.Redo(Ann, Owner);
        Assert.Equal(nameof(IBuildAnswers.Placed), _answers.Single().What);
        Assert.Equal(IslandBuilds.NoTag, _answers.Single().Tag);
        Assert.Equal([id], _answers.Single().Ids);
    }

    [Fact]
    public void The_owner_takes_every_piece_off_at_once_and_one_undo_brings_them_all_back()
    {
        long[] stood = [PlaceOne(0f), PlaceOne(100f), PlaceOne(200f)];
        _saved.Clear();

        _builds.RemoveAll(Ann, Owner);

        Assert.Equal(0, Session.Island.Count);
        Assert.Equal(stood, Assert.Single(_saved).Removed.Order());
        Assert.Equal(nameof(IBuildAnswers.Removed), _answers.Single().What);
        Assert.Equal(IslandBuilds.NoTag, _answers.Single().Tag);
        Assert.Equal(stood, _answers.Single().Ids.Order());

        _answers.Clear();
        _builds.Undo(Ann, Owner);
        Assert.Equal(stood, Session.Island.Pieces.Select(piece => piece.Id).Order());
        Assert.Equal(nameof(IBuildAnswers.Placed), _answers.Single().What);
    }

    [Fact]
    public void Nobody_but_the_owner_takes_every_piece_off_and_on_an_empty_island_nothing_is_said()
    {
        _builds.RemoveAll(Ann, Owner);
        Assert.Empty(_answers);
        Assert.Empty(_saved);

        PlaceOne();
        var bobs = Guid.NewGuid();
        Session.Island.CoBuilders[bobs] = new IslandCoBuilder(bobs, "Martin", DateTimeOffset.UnixEpoch);
        _sessions.Enter(Bob, bobs, Owner);
        _builds.RemoveAll(Bob, bobs);

        Assert.Equal(nameof(BuildRefusal.NotYours), _answers.Single().What);
        Assert.Equal(1, Session.Island.Count);
    }

    // A whole island at once, and the undo of it, is more than one message carries: everyone gets it in parts.
    [Fact]
    public void A_change_of_more_pieces_than_a_message_carries_is_told_in_parts_to_everyone()
    {
        const int Many = PieceWire.MostPerMessage + 10;
        _sessions.Enter(Bob, Guid.NewGuid(), Owner);
        for (var id = 1; id <= Many; id++)
            Session.Island.Stand(new StandingPiece(id, Wall, new PieceSpot(Vector3.Zero, Vector3.Zero, 1f)));

        _builds.RemoveAll(Ann, Owner);

        foreach (var visitor in (PlayerId[])[Ann, Bob])
        {
            var parts = _answers.Where(answer => answer.To == visitor).Select(answer => answer.Ids.Length);
            Assert.Equal([PieceWire.MostPerMessage, 10], parts);
        }
    }

    // What a builder's own hand stood and took away counts for their account: a move, an undo and a redo for nothing.
    [Fact]
    public void A_placing_and_a_removal_are_counted_for_the_builder_and_a_move_an_undo_and_a_redo_are_not()
    {
        var id = PlaceOne();
        _builds.Move(Ann, Owner, tag: 2, [id], PieceWire.Write([new PieceSpot(new Vector3(100f, 0f, 0f), Vector3.Zero, 1f)]));
        _builds.Undo(Ann, Owner);
        _builds.Redo(Ann, Owner);
        Assert.Equal([new Built(Ann, 1, 0)], _built);

        _builds.Remove(Ann, Owner, tag: 3, [id]);
        _builds.Undo(Ann, Owner);

        Assert.Equal([new Built(Ann, 1, 0), new Built(Ann, 0, 1)], _built);
    }

    // Only a placing of the builder's own uses a piece: what an undo or a redo stands again does not, nor a placing refused.
    [Fact]
    public void A_placing_uses_its_pieces_and_an_undo_or_a_redo_does_not()
    {
        PlaceOne();
        _builds.Undo(Ann, Owner);
        _builds.Redo(Ann, Owner);
        _builds.Place(Ann, Owner, 5, [Wall], At(99_999f));

        var use = Assert.Single(_used);
        Assert.Equal(Ann, use.Builder);
        Assert.Equal([Wall], use.Keys);
    }

    [Fact]
    public void An_undo_passes_over_a_change_of_which_nothing_is_left_and_says_so_when_there_is_none()
    {
        var first = PlaceOne(0f);
        var second = PlaceOne(100f);
        _builds.Remove(Ann, Owner, tag: 5, [second]);
        _answers.Clear();

        // The removal is taken back, then the second placement, then the first.
        _builds.Undo(Ann, Owner);
        _builds.Undo(Ann, Owner);
        _builds.Undo(Ann, Owner);
        Assert.Equal([nameof(IBuildAnswers.Placed), nameof(IBuildAnswers.Removed), nameof(IBuildAnswers.Removed)], _answers.Select(answer => answer.What));
        Assert.Equal([first], _answers[^1].Ids);

        _answers.Clear();
        _builds.Undo(Ann, Owner);
        Assert.Equal(nameof(BuildRefusal.NothingToUndo), _answers.Single().What);
    }

    // Ann is on her way to another island: the server has her on it already, and her game shows the one she leaves, in
    // the same place, until its load. Nothing she asks meanwhile is made, a stamp of a saved group (a placing) included,
    // on either island.
    [Fact]
    public void Nothing_is_built_undone_or_redone_while_the_builder_is_on_the_way_to_another_island()
    {
        var id = PlaceOne();
        _builds.Undo(Ann, Owner);
        _answers.Clear();
        _saved.Clear();
        _ann.ChangedIsland = true;

        _builds.Place(Ann, Owner, tag: 2, [Wall, Wall], At(100f, 200f));
        _builds.Move(Ann, Owner, tag: 3, [id], At(300f));
        _builds.Remove(Ann, Owner, tag: 4, [id]);
        _builds.Undo(Ann, Owner);
        _builds.Redo(Ann, Owner);

        Assert.Equal([2, 3, 4, IslandBuilds.NoTag, IslandBuilds.NoTag], _answers.Select(answer => answer.Tag));
        Assert.All(_answers, answer => Assert.Equal(Ann, answer.To));
        Assert.All(_answers, answer => Assert.Equal(nameof(BuildRefusal.OnTheWay), answer.What));
        Assert.Empty(_saved);
        Assert.Empty(Session.Island.Pieces);

        // Her game asked for the island it loaded: she builds again
        _ann.ChangedIsland = false;
        _answers.Clear();
        _builds.Redo(Ann, Owner);
        Assert.Equal([nameof(IBuildAnswers.Placed)], _answers.Select(answer => answer.What));
    }

    [Fact]
    public void A_redo_makes_again_only_what_the_undo_took_back()
    {
        _sessions.Enter(Bob, Guid.NewGuid(), Owner);
        _builds.Place(Ann, Owner, tag: 1, [Wall, Wall], At(0f, 100f));
        var ids = _answers.First(answer => answer.To == Ann).Ids;

        // Bob, who owns the island by the same account, removes the second piece. Ann's undo then takes back the first
        // alone, and her redo stands the first alone.
        _builds.Remove(Bob, Owner, tag: 1, [ids[1]]);
        _builds.Undo(Ann, Owner);
        _answers.Clear();
        _builds.Redo(Ann, Owner);

        Assert.All(_answers, answer => Assert.Equal([ids[0]], answer.Ids));
        Assert.True(_sessions.TryFind(Ann, out var session));
        Assert.False(session.Island.TryFind(ids[1], out _));
    }

    // -- the weather --------------------------------------------------------------------------------------------------

    [Fact]
    public void The_owner_holds_the_island_in_a_weather_and_gives_it_back_to_the_game()
    {
        _builds.SetWeather(Ann, Owner, "clear");
        _builds.SetWeather(Ann, Owner, IslandWeathers.TheGames);

        Assert.Equal(["clear", IslandWeathers.TheGames], _savedWeathers);
        Assert.Equal(["clear", IslandWeathers.TheGames], _answers.Select(answer => answer.What));
        Assert.True(_sessions.TryFind(Ann, out var session));
        Assert.Equal(IslandWeathers.TheGames, session.Island.Weather);
    }

    [Fact]
    public void The_weather_the_island_is_in_already_changes_nothing()
    {
        _builds.SetWeather(Ann, Owner, "fog");
        _builds.SetWeather(Ann, Owner, "fog");

        Assert.Single(_savedWeathers);
        Assert.Single(_answers);
    }

    [Theory]
    [InlineData("sunny")]
    [InlineData("Clear")]
    [InlineData(null)]
    public void A_weather_the_server_does_not_know_is_refused(string? weather)
    {
        _builds.SetWeather(Ann, Owner, weather);

        Assert.Equal(Ann, _answers.Single().To);
        Assert.Equal(nameof(BuildRefusal.Malformed), _answers.Single().What);
        Assert.Empty(_savedWeathers);
    }

    [Fact]
    public void Nobody_but_the_owner_changes_the_weather()
    {
        _builds.SetWeather(Ann, Guid.NewGuid(), "clear");

        Assert.Equal(nameof(BuildRefusal.NotYours), _answers.Single().What);
        Assert.Empty(_savedWeathers);
    }

    // -- the ground ---------------------------------------------------------------------------------------------------

    [Fact]
    public void The_owner_lays_the_islands_slab_with_a_ground_and_makes_it_plain_again()
    {
        Assert.Equal(IslandGrounds.NewIsland, Session.Island.Ground);

        _builds.SetGround(Ann, Owner, "snow");
        _builds.SetGround(Ann, Owner, "snow");
        _builds.SetGround(Ann, Owner, IslandGrounds.Plain);

        Assert.Equal(["snow", IslandGrounds.Plain], _savedGrounds);
        Assert.Equal(["Ground snow", "Ground "], _answers.Select(answer => answer.What));
        Assert.Equal(IslandGrounds.Plain, Session.Island.Ground);
    }

    [Theory]
    [InlineData("lava")]
    [InlineData("Snow")]
    [InlineData(null)]
    public void A_ground_the_server_does_not_know_is_refused(string? ground)
    {
        _builds.SetGround(Ann, Owner, ground);

        Assert.Equal(Ann, _answers.Single().To);
        Assert.Equal(nameof(BuildRefusal.Malformed), _answers.Single().What);
        Assert.Empty(_savedGrounds);
    }

    // -- the size -----------------------------------------------------------------------------------------------------

    [Fact]
    public void The_owner_makes_the_island_larger_and_builds_where_there_was_no_room()
    {
        const float Beyond = 8_500f;
        _builds.Place(Ann, Owner, tag: 1, [Wall], At(Beyond));
        Assert.Equal(nameof(BuildRefusal.OutsideIsland), _answers.Single().What);
        _answers.Clear();

        _builds.SetSize(Ann, Owner, "large");
        _builds.SetSize(Ann, Owner, "large");
        Assert.Equal(["large"], _savedSizes);
        Assert.Equal("Size large", _answers.Single().What);

        _builds.Place(Ann, Owner, tag: 2, [Wall], At(Beyond));
        Assert.Equal(1, Session.Island.Count);
    }

    // No piece is ever taken away for a size: the owner moves or removes it first.
    [Fact]
    public void A_size_some_piece_would_stand_outside_of_is_refused_and_taken_once_the_piece_is_gone()
    {
        PlaceOne(5_000f);

        _builds.SetSize(Ann, Owner, "small");
        Assert.Equal(nameof(BuildRefusal.PiecesOutside), _answers.Single().What);
        Assert.Equal(IslandSizes.Usual, Session.Island.Size);
        Assert.Empty(_savedSizes);

        _answers.Clear();
        _builds.RemoveAll(Ann, Owner);
        _builds.SetSize(Ann, Owner, "small");
        Assert.Equal("small", Session.Island.Size);

        // The undo of the removal would stand the piece in the water: it waits until the island is larger again
        _answers.Clear();
        _builds.Undo(Ann, Owner);
        Assert.Equal(nameof(BuildRefusal.NoRoomForUndo), _answers.Single().What);
        Assert.Equal(0, Session.Island.Count);

        _builds.SetSize(Ann, Owner, IslandSizes.Usual);
        _builds.Undo(Ann, Owner);
        Assert.Equal(1, Session.Island.Count);
    }

    // Cleared, made smaller and undone: the pieces with room would come back and the rest be gone for good.
    [Fact]
    public void An_undo_with_room_for_some_of_its_pieces_alone_brings_back_none_until_there_is_room_for_all()
    {
        PlaceOne(0f);
        PlaceOne(5_000f);
        _builds.RemoveAll(Ann, Owner);
        _builds.SetSize(Ann, Owner, "small");

        _builds.Undo(Ann, Owner);
        Assert.Equal(0, Session.Island.Count);

        _builds.SetSize(Ann, Owner, IslandSizes.Usual);
        _builds.Undo(Ann, Owner);
        Assert.Equal(2, Session.Island.Count);
    }

    // Each is written piece by piece, and everyone's joins wait behind it.
    [Fact]
    public void The_whole_island_goes_and_comes_back_at_once_and_then_only_every_few_seconds()
    {
        for (var id = 1; id <= PieceWire.MostPerMessage + 1; id++)
            Session.Island.Stand(new StandingPiece(id, Wall, new PieceSpot(Vector3.Zero, Vector3.Zero, 1f)));

        _builds.RemoveAll(Ann, Owner);
        // Ten pieces are the most this desk lets stand: what matters here is whether the undo is taken
        _builds.Undo(Ann, Owner);
        Assert.DoesNotContain(_answers, answer => answer.What == nameof(BuildRefusal.TooSoon));

        _answers.Clear();
        _now = 1f;
        for (var id = 1_000; id <= 1_000 + PieceWire.MostPerMessage; id++)
            Session.Island.Stand(new StandingPiece(id, Wall, new PieceSpot(Vector3.Zero, Vector3.Zero, 1f)));

        _builds.RemoveAll(Ann, Owner);
        Assert.Equal(nameof(BuildRefusal.TooSoon), _answers.Single().What);
        Assert.NotEqual(0, Session.Island.Count);

        _now = 6f;
        _builds.RemoveAll(Ann, Owner);
        Assert.Equal(0, Session.Island.Count);
    }

    [Fact]
    public void Nobody_but_the_owner_sets_the_size_and_no_size_the_server_does_not_know()
    {
        _builds.SetSize(Ann, Owner, "huge");
        _builds.SetSize(Ann, Owner, null);
        var bobs = Guid.NewGuid();
        Session.Island.CoBuilders[bobs] = new IslandCoBuilder(bobs, "Martin", DateTimeOffset.UnixEpoch);
        _sessions.Enter(Bob, bobs, Owner);
        _builds.SetSize(Bob, bobs, "large");

        Assert.Equal([nameof(BuildRefusal.Malformed), nameof(BuildRefusal.Malformed), nameof(BuildRefusal.NotYours)], _answers.Select(answer => answer.What));
        Assert.Empty(_savedSizes);
    }

    // -- the time of day ----------------------------------------------------------------------------------------------

    [Fact]
    public void The_owner_sets_the_islands_time_of_day_and_gives_it_the_worlds_time_again()
    {
        Assert.Equal(IslandHours.NoShift, Session.Island.HourShift);

        // Ten in the morning by the world's clock: noon is two hours ahead, and said twice it changes once
        _builds.SetHour(Ann, Owner, "noon");
        _builds.SetHour(Ann, Owner, "noon");
        _builds.SetHour(Ann, Owner, IslandHours.TheWorlds);

        Assert.Equal([2f, IslandHours.NoShift], _savedHourShifts);
        Assert.Equal(["Hour 2", "Hour 0"], _answers.Select(answer => answer.What));
        Assert.Equal(IslandHours.NoShift, Session.Island.HourShift);
    }

    [Fact]
    public void A_time_of_day_earlier_than_the_worlds_is_the_rest_of_the_day_ahead()
    {
        // Dawn, at six, while the world's clock says ten: twenty hours on
        _builds.SetHour(Ann, Owner, "dawn");

        Assert.Equal(20f, Session.Island.HourShift);
    }

    [Fact]
    public void The_islands_day_goes_on_so_the_same_time_set_later_is_another_shift()
    {
        _builds.SetHour(Ann, Owner, "noon");
        _worldHour = 11f;

        _builds.SetHour(Ann, Owner, "noon");

        Assert.Equal([2f, 1f], _savedHourShifts);
    }

    [Theory]
    [InlineData("teatime")]
    [InlineData("Noon")]
    [InlineData("12")]
    [InlineData(null)]
    public void A_time_of_day_the_server_does_not_know_is_refused(string? hour)
    {
        _builds.SetHour(Ann, Owner, hour);

        Assert.Equal(Ann, _answers.Single().To);
        Assert.Equal(nameof(BuildRefusal.Malformed), _answers.Single().What);
        Assert.Empty(_savedHourShifts);
    }

    [Fact]
    public void Nobody_but_the_owner_sets_the_time_of_day_not_even_a_co_builder()
    {
        var bobs = LetBobBuild();

        _builds.SetHour(Bob, bobs, "night");

        Assert.Equal(nameof(BuildRefusal.NotYours), _answers.Single().What);
        Assert.Empty(_savedHourShifts);
    }

    [Fact]
    public void Nobody_but_the_owner_lays_the_ground_not_even_a_co_builder()
    {
        var bobs = LetBobBuild();

        _builds.SetGround(Bob, bobs, "grass");

        Assert.Equal(nameof(BuildRefusal.NotYours), _answers.Single().What);
        Assert.Empty(_savedGrounds);
    }

    private IslandSession Session => _sessions.TryFind(Ann, out var session) ? session : throw new InvalidOperationException("Ann is on no island.");

    // Bob on Ann's island as one she lets build there.
    private Guid LetBobBuild()
    {
        var bobs = Guid.NewGuid();
        Session.Island.CoBuilders[bobs] = new IslandCoBuilder(bobs, "Martin", DateTimeOffset.UnixEpoch);
        _sessions.Enter(Bob, bobs, Owner);
        return bobs;
    }

    private long[] IdsTold(PlayerId to, int tag) => _answers.Single(answer => answer.To == to && answer.Tag == tag && answer.What == nameof(IBuildAnswers.Placed)).Ids;

    // The plan's "Done when": owner and co-builder build at once; each one's Ctrl+Z takes back only their own.
    [Fact]
    public void Owner_and_co_builder_build_at_once_and_each_ones_undo_takes_back_only_their_own()
    {
        var bobs = LetBobBuild();
        _builds.Place(Ann, Owner, tag: 1, [Wall], At(0f));
        _builds.Place(Bob, bobs, tag: 2, [Wall], At(200f));
        var bobsPiece = IdsTold(Bob, 2).Single();
        Assert.Equal(2, Session.Island.Count);

        _builds.Undo(Ann, Owner);
        Assert.Equal([bobsPiece], Session.Island.Pieces.Select(piece => piece.Id));

        _builds.Undo(Bob, bobs);
        Assert.Empty(Session.Island.Pieces);

        _answers.Clear();
        _builds.Undo(Ann, Owner);
        Assert.Equal([nameof(BuildRefusal.NothingToUndo)], _answers.Select(answer => answer.What));
    }

    [Fact]
    public void A_co_builder_builds_nothing_while_the_owner_is_away_on_an_island_that_does_not_let_them_and_never_sets_the_weather()
    {
        var bobs = LetBobBuild();
        Session.Island.CoBuildersAlone = false;
        _builds.SetWeather(Bob, bobs, "fog");

        _sessions.Leave(Ann);
        _builds.Place(Bob, bobs, tag: 3, [Wall], At(0f));

        Assert.Equal([nameof(BuildRefusal.NotYours), nameof(BuildRefusal.NotYours)], _answers.Select(answer => answer.What));
        Assert.Empty(_saved);
        Assert.Empty(_savedWeathers);
    }

    [Fact]
    public void A_co_builder_builds_while_the_owner_is_away_as_an_island_lets_them_unless_told_otherwise()
    {
        var bobs = LetBobBuild();

        _sessions.Leave(Ann);
        _builds.Place(Bob, bobs, tag: 3, [Wall], At(0f));

        Assert.Equal([nameof(IBuildAnswers.Placed)], _answers.Select(answer => answer.What));
    }

    // The owner's undo does not take a co-builder's change back: a co-builder moves or removes few pieces at once. A
    // placing is not held to it, so their saved group stands whole.
    [Fact]
    public void A_co_builder_moves_or_removes_at_most_twenty_pieces_at_once_and_the_owner_more()
    {
        var bobs = LetBobBuild();
        long[] many = [.. Enumerable.Range(1, VisitWire.MostPickedByCoBuilder + 1).Select(each => (long)each)];

        _builds.Remove(Bob, bobs, tag: 4, many);
        _builds.Move(Bob, bobs, tag: 5, many, At([.. many.Select(each => (float)each)]));
        _builds.Remove(Ann, Owner, tag: 6, many);

        Assert.Equal([Bob, Bob, Ann], _answers.Select(answer => answer.To));
        Assert.Equal([nameof(BuildRefusal.TooMany), nameof(BuildRefusal.TooMany), nameof(BuildRefusal.NoSuchPiece)], _answers.Select(answer => answer.What));
        Assert.Equal([4, 5, 6], _answers.Select(answer => answer.Tag));
    }

    // Twenty is the most, not past it: the precise tool of a co-builder picks that many.
    [Fact]
    public void A_co_builder_moves_and_removes_twenty_pieces_at_once()
    {
        var bobs = LetBobBuild();
        long[] twenty = [.. Enumerable.Range(0, VisitWire.MostPickedByCoBuilder).Select(each => StandOne(each * 100f))];

        _builds.Move(Bob, bobs, tag: 4, twenty, At([.. twenty.Select((_, each) => each * 100f + 50f)]));
        _builds.Remove(Bob, bobs, tag: 5, twenty);

        var told = _answers.Where(answer => answer.To == Bob).ToList();
        Assert.Equal([nameof(IBuildAnswers.Moved), nameof(IBuildAnswers.Removed)], told.Select(answer => answer.What));
        Assert.Equal([4, 5], told.Select(answer => answer.Tag));
        Assert.Equal([20, 20], told.Select(answer => answer.Ids.Length));
        Assert.Empty(Session.Island.Pieces);
    }

    // A piece as it stands on the island, put there as the store would have read it: past the desk's limit of ten.
    private long StandOne(float x)
    {
        var piece = new StandingPiece(_store.TakeNextPieceId(), Wall, new PieceSpot(new Vector3(x, 0f, 0f), Vector3.Zero, 1f));
        Session.Island.Stand(piece);
        return piece.Id;
    }

    // The co-builder placed a wall and the owner moved it since: the move is the owner's to take back, and the co-builder's
    // undo of the placing leaves the wall where it stands.
    [Fact]
    public void An_undo_of_a_placing_leaves_a_piece_another_builder_moved_since()
    {
        var bobs = LetBobBuild();
        _builds.Place(Bob, bobs, tag: 1, [Wall], At(0f));
        var wall = IdsTold(Bob, 1).Single();
        _builds.Move(Ann, Owner, tag: 2, [wall], At(300f));
        _answers.Clear();

        _builds.Undo(Bob, bobs);

        var answer = Assert.Single(_answers);
        Assert.Equal(Bob, answer.To);
        Assert.Equal(nameof(BuildRefusal.NothingToUndo), answer.What);
        Assert.True(Session.Island.TryFind(wall, out var moved));
        Assert.Equal(300f, moved.Spot.Position.X);

        _answers.Clear();
        _builds.Undo(Ann, Owner);

        Assert.True(Session.Island.TryFind(wall, out var back));
        Assert.Equal(0f, back.Spot.Position.X);
        Assert.All(_answers, answer => Assert.Equal(nameof(IBuildAnswers.Moved), answer.What));
    }


    // -- the game's own world -------------------------------------------------------------------------------------------

    private const long Rock = 0x000250A2;
    private const long Ruin = 0x00028F66;

    // Where the builder's game says the line through the screen hit, inside the island's room.
    private static readonly float[] Hit = [300f, -200f, 50f];

    // What whoever hides references in the island's world was told: each clearing and bringing back, in order.
    private readonly List<ClearEdit> _cleared = [];

    [Fact]
    public void A_builder_clears_a_reference_of_the_games_world_and_their_undo_and_redo_go_with_their_other_changes()
    {
        var wall = PlaceOne();
        _builds.Clear(Ann, Owner, Rock, Hit);

        Assert.Equal([new ClearEdit("", (uint)Rock, Cleared: true)], _cleared);
        Assert.Equal([(uint)Rock], Session.Island.Cleared);
        Assert.Equal([(uint)Rock], _saved[^1].Clears.Select(clear => clear.RefId));
        // Nothing of pieces is told, and no piece is counted for the builder's account
        Assert.Empty(_answers);
        Assert.Equal([new Built(Ann, 1, 0)], _built);

        // The newest change first: the rock comes back, then the wall goes
        _builds.Undo(Ann, Owner);
        Assert.Empty(Session.Island.Cleared);
        Assert.Equal(new ClearEdit("", (uint)Rock, Cleared: false), _cleared[^1]);
        Assert.True(Session.Island.TryFind(wall, out _));
        _builds.Undo(Ann, Owner);
        Assert.False(Session.Island.TryFind(wall, out _));

        _builds.Redo(Ann, Owner);
        _builds.Redo(Ann, Owner);
        Assert.True(Session.Island.TryFind(wall, out _));
        Assert.Equal([(uint)Rock], Session.Island.Cleared);
        Assert.Equal([true, false, true], _cleared.Select(clear => clear.Cleared));
    }

    [Fact]
    public void A_clearing_that_changes_nothing_is_neither_written_nor_told_nor_kept_for_an_undo()
    {
        _builds.Clear(Ann, Owner, Rock, Hit);
        _saved.Clear();
        _cleared.Clear();

        _builds.Clear(Ann, Owner, Rock, Hit);

        Assert.Empty(_saved);
        Assert.Empty(_cleared);
        Assert.Empty(_answers);
        Assert.Equal(1, Session.HistoryOf(Ann).UndoCount);
    }

    [Fact]
    public void A_guest_clears_nothing_and_what_cannot_be_cleared_is_refused_to_the_builder()
    {
        var guest = Guid.NewGuid();
        _sessions.Enter(Bob, guest, Owner);

        _builds.Clear(Bob, guest, Rock, Hit);
        _builds.Clear(Ann, Owner, 0, Hit);
        _builds.Clear(Ann, Owner, Rock, [99_999f, 0f, 0f]);

        Assert.Equal([Bob, Ann, Ann], _answers.Select(answer => answer.To));
        Assert.Equal([nameof(BuildRefusal.NotYours), nameof(BuildRefusal.NotOfTheWorld), nameof(BuildRefusal.OutsideIsland)], _answers.Select(answer => answer.What));
        Assert.Empty(Session.Island.Cleared);
        Assert.Empty(_cleared);
    }

    [Fact]
    public void Nobody_clears_anything_on_the_way_to_another_island()
    {
        _ann.ChangedIsland = true;

        _builds.Clear(Ann, Owner, Rock, Hit);

        Assert.Equal(nameof(BuildRefusal.OnTheWay), _answers.Single().What);
        Assert.Empty(Session.Island.Cleared);
    }

    // A co-builder clears as they build, and their undo brings back what they cleared. Bringing everything back is the
    // owner's: one change, which the owner's undo takes back, and after which a co-builder's undo of a clearing has
    // nothing left to bring back.
    [Fact]
    public void A_co_builder_clears_and_undoes_their_own_and_only_the_owner_brings_everything_back()
    {
        var bobs = LetBobBuild();
        _builds.Clear(Bob, bobs, Rock, Hit);
        _builds.Clear(Ann, Owner, Ruin, Hit);
        Assert.Equal([(uint)Rock, (uint)Ruin], Session.Island.Cleared.Order());

        _builds.RestoreAll(Bob, bobs);
        Assert.Equal(Bob, _answers.Single().To);
        Assert.Equal(nameof(BuildRefusal.NotYours), _answers.Single().What);
        Assert.Equal(2, Session.Island.Cleared.Count);

        _answers.Clear();
        _cleared.Clear();
        _builds.RestoreAll(Ann, Owner);
        Assert.Empty(Session.Island.Cleared);
        Assert.Equal(2, _cleared.Count);
        Assert.All(_cleared, clear => Assert.False(clear.Cleared));

        // Bob's rock stands again: his undo finds nothing to take back
        _builds.Undo(Bob, bobs);
        Assert.Equal(Bob, _answers.Single().To);
        Assert.Equal(nameof(BuildRefusal.NothingToUndo), _answers.Single().What);

        // The owner thinks better of it: both are gone again
        _builds.Undo(Ann, Owner);
        Assert.Equal([(uint)Rock, (uint)Ruin], Session.Island.Cleared.Order());

        _answers.Clear();
        _builds.RestoreAll(Ann, Owner);
        _builds.RestoreAll(Ann, Owner);
        Assert.Equal(nameof(BuildRefusal.NothingToUndo), _answers.Single().What);
    }

    // What went to a game: to whom, what (a refusal by name), under which tag, and the ids of the pieces it named.
    private readonly record struct Answer(PlayerId To, string What, int Tag, long[] Ids);

    // The pieces a placing used, by the builder who placed them.
    private readonly record struct Use(PlayerId Builder, string[] Keys);

    // What was counted for a builder's account: pieces placed and pieces removed.
    private readonly record struct Built(PlayerId Builder, int Placed, int Removed);
}
