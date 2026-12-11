using CyrodiilCreative.Common.Building;

namespace CyrodiilCreative.Tests.Building;

// The grid a builder chooses: its sizes, the key that turns it on and off and, held, shows the sizes, and the two that
// go finer and coarser.
public sealed class GridChoiceTests
{
    [Fact]
    public void A_builder_starts_on_whole_tiles_and_the_sizes_go_from_two_tiles_to_an_eighth()
    {
        Assert.Equal(1f, GridChoice.Default.StepsPerTile);
        Assert.Equal([0.5f, 1f, 2f, 4f, 8f], BuildGrid.Sizes);
        Assert.Equal(BuildGrid.TileCentimetres * 2f, BuildGrid.StepCentimetres(BuildGrid.Sizes[0], whenOff: 1f), 3);
        Assert.Equal(BuildGrid.TileCentimetres / 8f, BuildGrid.StepCentimetres(BuildGrid.Sizes[^1], whenOff: 1f), 3);

        // Two tiles a step: a point past the middle of the pair goes to its far end
        Assert.Equal(BuildGrid.TileCentimetres * 2f, BuildGrid.Snap(BuildGrid.TileCentimetres * 1.1f, 0.5f), 3);
        Assert.Equal(0f, BuildGrid.Snap(BuildGrid.TileCentimetres * 0.9f, 0.5f), 3);
    }

    [Fact]
    public void A_tap_turns_the_grid_off_and_on_again_at_the_size_it_had()
    {
        var quarters = GridChoice.Default.Step(1).Step(1);
        Assert.Equal(4f, quarters.StepsPerTile);

        var off = quarters.Toggle();
        Assert.Equal(BuildGrid.NoGrid, off.StepsPerTile);
        Assert.Equal(quarters, off.Toggle());

        // The first time off and on: the size a builder starts with
        Assert.Equal(GridChoice.Default, GridChoice.Default.Toggle().Toggle());
    }

    [Fact]
    public void Finer_and_coarser_stop_at_the_ends_and_bring_a_grid_switched_off_back_as_it_was()
    {
        var grid = GridChoice.Default;

        Assert.Equal(2f, grid.Step(1).StepsPerTile);
        Assert.Equal(0.5f, grid.Step(-1).StepsPerTile);
        Assert.Equal(grid.Step(-1), grid.Step(-1).Step(-1));
        Assert.Equal(grid, grid.Step(0));

        var finest = grid;
        for (var press = 0; press < 10; press++)
            finest = finest.Step(1);

        Assert.Equal(8f, finest.StepsPerTile);

        // Off at the finest: a step either way brings the eighths back, and steps from there after
        var off = finest.Toggle();
        Assert.Equal(BuildGrid.NoGrid, off.StepsPerTile);
        Assert.Equal(8f, off.Step(1).StepsPerTile);
        Assert.Equal(8f, off.Step(-1).StepsPerTile);
        Assert.Equal(4f, off.Step(-1).Step(-1).StepsPerTile);
    }

    [Fact]
    public void G_let_go_within_a_moment_is_a_tap_and_turns_the_grid_as_it_comes_up()
    {
        var key = new GridKey();
        Assert.False(key.Advance(1f, isDown: false));

        key.Press(0f);
        Assert.False(key.Advance(0.02f, isDown: true));
        Assert.False(key.Advance(GridKey.PickAfterSeconds - 0.01f, isDown: true));
        Assert.False(key.IsPicking);
        Assert.True(key.Advance(GridKey.PickAfterSeconds, isDown: false));

        // Once a tap: the key up says nothing more
        Assert.False(key.Advance(2f, isDown: false));
    }

    [Fact]
    public void G_held_past_the_moment_shows_the_sizes_until_it_comes_up_and_turns_nothing()
    {
        var key = new GridKey();
        key.Press(0f);
        Assert.False(key.Advance(GridKey.PickAfterSeconds, isDown: true));
        Assert.True(key.IsPicking);

        // Said down again and again while held, as a page's browser says it: the same press
        key.Press(0.5f);
        Assert.False(key.Advance(1f, isDown: true));
        Assert.True(key.IsPicking);

        Assert.False(key.Advance(1.1f, isDown: false));
        Assert.False(key.IsPicking);

        // The next press is a new one, timed from its own start
        key.Press(7f);
        Assert.False(key.Advance(7.1f, isDown: true));
        Assert.False(key.IsPicking);
        Assert.True(key.Advance(7.15f, isDown: false));
    }

    [Fact]
    public void G_down_and_up_within_one_long_frame_is_a_tap_and_a_key_taken_away_is_neither()
    {
        var key = new GridKey();
        key.Press(1f);
        Assert.True(key.Advance(3f, isDown: false));

        // A window took the keys while G was held: the sizes go, and nothing is switched as it comes up
        key.Press(4f);
        key.Advance(5f, isDown: true);
        Assert.True(key.IsPicking);
        key.Release();
        Assert.False(key.IsPicking);
        Assert.False(key.Advance(5.1f, isDown: false));

        key.Press(6f);
        key.Release();
        Assert.False(key.Advance(6.1f, isDown: false));
    }
}
