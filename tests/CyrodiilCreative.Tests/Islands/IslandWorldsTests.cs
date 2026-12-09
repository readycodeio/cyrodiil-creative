using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Islands;

public sealed class IslandWorldsTests
{
    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly PlayerId Bob = PlayerIds.Number(2);

    private readonly FakeDimensions _dimensions = new();

    private readonly ListLogger _logger = new();

    private readonly IslandSession _seven = SessionOf(7);

    private readonly IslandWorlds _worlds;

    private readonly FakeHiddenReferences _hidden = new();

    public IslandWorldsTests() => _worlds = new IslandWorlds(_dimensions, _hidden, _logger);

    [Fact]
    public void An_islands_first_visitor_gets_an_empty_world_over_every_area_that_goes_when_empty_and_is_not_saved()
    {
        Assert.Equal(WorldEntry.Moved, _worlds.Enter(Ann, _seven));

        var made = Assert.Single(_dimensions.Created);
        Assert.Null(made.Areas);
        Assert.True(made.DeleteWhenEmpty);
        Assert.False(made.Persistent);
        Assert.False(made.Seed);
        Assert.False(_dimensions.GetPlayerDimension(Ann).IsMain);
    }

    [Fact]
    public void Everyone_on_one_island_is_in_its_one_world_and_another_island_has_another()
    {
        _worlds.Enter(Ann, _seven);
        Assert.Equal(WorldEntry.AlreadyIn, _worlds.Enter(Ann, _seven));
        Assert.Equal(WorldEntry.Moved, _worlds.Enter(Bob, _seven));
        Assert.Single(_dimensions.Created);
        Assert.Equal(_dimensions.GetPlayerDimension(Ann), _dimensions.GetPlayerDimension(Bob));

        _worlds.Enter(Bob, SessionOf(8));
        Assert.Equal(2, _dimensions.Created.Count);
        Assert.NotEqual(_dimensions.GetPlayerDimension(Ann), _dimensions.GetPlayerDimension(Bob));
    }

    [Fact]
    public void An_island_whose_world_the_platform_deleted_gets_a_new_one()
    {
        _worlds.Enter(Ann, _seven);
        var first = _dimensions.GetPlayerDimension(Ann);
        _dimensions.Remove(first);

        Assert.Equal(WorldEntry.Moved, _worlds.Enter(Ann, _seven));
        Assert.Equal(2, _dimensions.Created.Count);
        Assert.NotEqual(first, _dimensions.GetPlayerDimension(Ann));
    }

    [Fact]
    public void An_island_whose_world_is_being_deleted_gets_a_new_one()
    {
        _worlds.Enter(Ann, _seven);
        var first = _dimensions.GetPlayerDimension(Ann);
        _dimensions.StartDeleting(first);

        Assert.Equal(WorldEntry.Moved, _worlds.Enter(Bob, _seven));
        Assert.NotEqual(first, _dimensions.GetPlayerDimension(Bob));
    }

    [Fact]
    public void A_player_the_platform_refuses_stays_where_they_are_and_no_world_is_left_behind()
    {
        _dimensions.Unknown.Add(Ann);

        Assert.Equal(WorldEntry.Refused, _worlds.Enter(Ann, _seven));

        Assert.True(_dimensions.GetPlayerDimension(Ann).IsMain);
        Assert.Null(_seven.World);
        Assert.Single(_dimensions.Deleted);
        Assert.Single(_logger.Errors);
    }

    // The platform reloads a player's game as it puts them in another world, and where that load starts is said before
    // it: for each player moved, while they are still in the world they leave, and not for one who is in it already.
    [Fact]
    public void Whoever_is_put_in_an_islands_world_is_told_of_before_the_platform_moves_them()
    {
        var told = new List<Leaving>();
        _worlds.Leaving = (player, session) => told.Add(new Leaving(player, session, _dimensions.GetPlayerDimension(player)));

        _worlds.Enter(Ann, _seven);
        _worlds.Enter(Ann, _seven);
        _worlds.Enter(Bob, _seven);

        Assert.Equal([new Leaving(Ann, _seven, DimensionId.Main), new Leaving(Bob, _seven, DimensionId.Main)], told);
    }

    // An island that moved to another location: its games have to load there, so it gets a world anew, and everyone
    // put in that one is in it together.
    [Fact]
    public void An_island_whose_world_is_renewed_gets_another_one_for_everyone_put_in_it_after()
    {
        _worlds.Enter(Ann, _seven);
        _worlds.Enter(Bob, _seven);
        var first = _seven.World;

        _worlds.Renew(_seven);

        Assert.Equal(WorldEntry.Moved, _worlds.Enter(Ann, _seven));
        Assert.Equal(WorldEntry.Moved, _worlds.Enter(Bob, _seven));
        Assert.NotEqual(first, _seven.World);
        Assert.Equal(_seven.World, _dimensions.GetPlayerDimension(Ann));
        Assert.Equal(_seven.World, _dimensions.GetPlayerDimension(Bob));
        Assert.Equal(2, _dimensions.Created.Count);
    }

    private static IslandSession SessionOf(long islandId) => new(new Island(islandId, Guid.NewGuid(), []));


    // -- the game's own world -------------------------------------------------------------------------------------------

    private const uint Gate = 0x0001E8A3;
    private const uint Rock = 0x000250A2;
    private const uint Ruin = 0x00028F66;

    // The platform keeps what is hidden only while the dimension lives: every world made for an island is made without
    // what its location names and what its builders cleared there, before anyone is put in it.
    [Fact]
    public void A_world_is_made_without_what_the_location_stands_without_and_what_the_builders_cleared_there()
    {
        _seven.Island.Location = "kvatch";
        _seven.Island.Clear("kvatch", Rock);
        _seven.Island.Clear("bruma", Ruin);
        var hiddenAsTheyLeft = -1;
        _worlds.Leaving = (_, session) => hiddenAsTheyLeft = _hidden.Asked.Count;

        _worlds.Enter(Ann, _seven);

        var world = _seven.World!.Value;
        Assert.True(_hidden.IsHidden(world, Gate));
        Assert.True(_hidden.IsHidden(world, Rock));
        Assert.False(_hidden.IsHidden(world, Ruin));
        Assert.Equal(IslandLocations.Without("kvatch").Count + 1, _hidden.GetHidden(world).Count);
        Assert.Equal(_hidden.Asked.Count, hiddenAsTheyLeft);

        // The next one onto the island comes into the same world: nothing is hidden twice
        _worlds.Enter(Bob, _seven);
        Assert.Equal(hiddenAsTheyLeft, _hidden.Asked.Count);
    }

    [Fact]
    public void An_island_from_scratch_with_nothing_cleared_hides_nothing()
    {
        _worlds.Enter(Ann, _seven);

        Assert.Empty(_hidden.Asked);
    }

    [Fact]
    public void A_reference_cleared_or_brought_back_while_the_world_lives_is_hidden_or_shown_in_it()
    {
        _worlds.Enter(Ann, _seven);
        var world = _seven.World!.Value;

        _worlds.Follow(_seven, [new ClearEdit("", Rock, Cleared: true), new ClearEdit("", Ruin, Cleared: true)]);
        Assert.Equal([Rock, Ruin], _hidden.GetHidden(world).Order());

        _worlds.Follow(_seven, [new ClearEdit("", Rock, Cleared: false)]);
        Assert.Equal([Ruin], _hidden.GetHidden(world));

        // What is another location's is not this world's
        _worlds.Follow(_seven, [new ClearEdit("kvatch", Gate, Cleared: true)]);
        Assert.Equal([Ruin], _hidden.GetHidden(world));
    }

    // Moved to another location the island gets a world anew, without what that place stands without and what was
    // cleared there, and moved back, without the same things as before.
    [Fact]
    public void An_island_that_moved_stands_without_what_was_cleared_at_the_place_it_moved_to()
    {
        _seven.Island.Clear("", Rock);
        _worlds.Enter(Ann, _seven);
        var scratch = _seven.World!.Value;
        Assert.Equal([Rock], _hidden.GetHidden(scratch));

        _seven.Island.Location = "kvatch";
        _worlds.Renew(_seven);
        // Until the island has its world anew a clearing waits for it: it is hidden as that world is made
        _seven.Island.Clear("kvatch", Ruin);
        _worlds.Follow(_seven, [new ClearEdit("kvatch", Ruin, Cleared: true)]);
        _worlds.Enter(Ann, _seven);
        var kvatch = _seven.World!.Value;

        Assert.NotEqual(scratch, kvatch);
        Assert.True(_hidden.IsHidden(kvatch, Gate));
        Assert.True(_hidden.IsHidden(kvatch, Ruin));
        Assert.False(_hidden.IsHidden(kvatch, Rock));

        _seven.Island.Location = IslandLocations.Scratch;
        _worlds.Renew(_seven);
        _worlds.Enter(Ann, _seven);
        Assert.Equal([Rock], _hidden.GetHidden(_seven.World!.Value));
    }

    // A reference the platform will not hide costs nobody their island: the player is put in its world, with a thing
    // too many standing in it, and the log says so once for the world.
    [Fact]
    public void A_reference_the_platform_refuses_to_hide_is_said_in_the_log_and_the_player_still_enters()
    {
        _hidden.Most = 1;
        _seven.Island.Clear("", Rock);
        _seven.Island.Clear("", Ruin);
        _seven.Island.Clear("", Gate);

        Assert.Equal(WorldEntry.Moved, _worlds.Enter(Ann, _seven));

        Assert.Single(_hidden.GetHidden(_seven.World!.Value));
        Assert.Single(_logger.Errors);
        Assert.Empty(_dimensions.Deleted);
    }

    // A player told of as they are put in an island's world, and the world they were in then.
    private readonly record struct Leaving(PlayerId Player, IslandSession Session, DimensionId From);
}
