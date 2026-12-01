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

    private static readonly PlayerId Ann = Players.Number(1);

    private static readonly PlayerId Bob = Players.Number(2);

    private static readonly Guid Owner = Guid.NewGuid();

    private readonly TempFolder _folder = new();

    private readonly IslandStore _store;

    private readonly IslandSessions _sessions;

    private readonly IslandBuilds _builds;

    private readonly List<(PlayerId To, string What, int Tag, long[] Ids)> _answers = [];

    private readonly List<BuildChange> _saved = [];

    public IslandBuildsTests()
    {
        _store = new IslandStore(Path.Combine(_folder.Path, "islands.sqlite"), new ListLogger());
        _sessions = new IslandSessions(_store);
        var catalogue = new PieceCatalogue([new PieceEntry(Wall, "/Game/Forms/worldobjects/static/StoneWall01.StoneWall01")]);
        var desk = new BuildDesk(catalogue, new IslandShape(12_800f, 12_800f, 1_600f), mostPieces: 10, _store.TakeNextPieceId);
        _builds = new IslandBuilds(_sessions, desk, (_, change) => _saved.Add(change), this);
        _sessions.Enter(Ann, Owner);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    void IBuildAnswers.Refused(PlayerId builder, int tag, BuildRefusal refusal) => _answers.Add((builder, refusal.ToString(), tag, []));

    void IBuildAnswers.Placed(PlayerId to, long island, int tag, long[] ids, string[] keys, float[] numbers) => _answers.Add((to, nameof(IBuildAnswers.Placed), tag, ids));

    void IBuildAnswers.Moved(PlayerId to, long island, int tag, long[] ids, float[] numbers) => _answers.Add((to, nameof(IBuildAnswers.Moved), tag, ids));

    void IBuildAnswers.Removed(PlayerId to, long island, int tag, long[] ids) => _answers.Add((to, nameof(IBuildAnswers.Removed), tag, ids));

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
        _sessions.Enter(Bob, Owner);

        _builds.Place(Ann, Owner, tag: 7, [Wall], At(100f));

        Assert.Single(_saved);
        Assert.Equal([(Ann, 7), (Bob, IslandBuilds.NoTag)], _answers.Select(answer => (answer.To, answer.Tag)).OrderBy(answer => answer.To.RawValue));
        Assert.All(_answers, answer => Assert.Equal(nameof(IBuildAnswers.Placed), answer.What));
    }

    [Fact]
    public void A_refused_change_is_told_to_the_builder_alone_and_nothing_is_written()
    {
        _sessions.Enter(Bob, Owner);

        _builds.Move(Ann, Owner, tag: 3, [99], At(0f));

        Assert.Equal((Ann, nameof(BuildRefusal.NoSuchPiece), 3), (_answers.Single().To, _answers.Single().What, _answers.Single().Tag));
        Assert.Empty(_saved);
    }

    [Fact]
    public void A_visitor_who_does_not_own_the_island_builds_nothing()
    {
        _sessions.Enter(Bob, Owner);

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
        Assert.Equal((Ann, nameof(IBuildAnswers.Moved), 9), (answer.To, answer.What, answer.Tag));
        Assert.Empty(answer.Ids);
        Assert.Empty(_saved);
    }

    [Fact]
    public void An_undo_takes_the_newest_change_back_and_a_redo_makes_it_again_under_no_tag()
    {
        var id = PlaceOne();

        _builds.Undo(Ann, Owner);
        Assert.Equal((nameof(IBuildAnswers.Removed), IslandBuilds.NoTag), (_answers.Single().What, _answers.Single().Tag));
        Assert.Equal([id], _answers.Single().Ids);

        _answers.Clear();
        _builds.Redo(Ann, Owner);
        Assert.Equal((nameof(IBuildAnswers.Placed), IslandBuilds.NoTag), (_answers.Single().What, _answers.Single().Tag));
        Assert.Equal([id], _answers.Single().Ids);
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

    [Fact]
    public void A_redo_makes_again_only_what_the_undo_took_back()
    {
        _sessions.Enter(Bob, Owner);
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
}
