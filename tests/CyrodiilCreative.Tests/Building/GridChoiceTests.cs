using CyrodiilCreative.Common.Building;

namespace CyrodiilCreative.Tests.Building;

// The grid a builder chooses: its sizes, the key that goes through them all, and the two that go finer and coarser.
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
    public void The_next_grid_is_a_size_finer_then_none_then_round_to_the_coarsest()
    {
        var seen = new List<float>();
        var grid = GridChoice.Default;
        for (var press = 0; press < BuildGrid.Steps.Length; press++)
        {
            grid = grid.Next();
            seen.Add(grid.StepsPerTile);
        }

        Assert.Equal([2f, 4f, 8f, BuildGrid.NoGrid, 0.5f, 1f], seen);
        Assert.Equal(GridChoice.Default, grid);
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

        // Off after the finest: either bracket brings the eighths back, and steps from there after
        var off = finest.Next();
        Assert.Equal(BuildGrid.NoGrid, off.StepsPerTile);
        Assert.Equal(8f, off.Step(1).StepsPerTile);
        Assert.Equal(8f, off.Step(-1).StepsPerTile);
        Assert.Equal(4f, off.Step(-1).Step(-1).StepsPerTile);
    }
}
