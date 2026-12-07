using System.Numerics;
using CyrodiilCreative.Common.Building;

namespace CyrodiilCreative.Tests.Building;

public sealed class GridPatchTests
{
    private const float Step = BuildGrid.TileCentimetres / 2f;

    [Fact]
    public void The_patch_lies_on_the_grid_s_own_lines_at_the_piece_s_height_whatever_its_place_between_them()
    {
        var patch = GridPatch.Around(new Vector3(Step * 3f + 20f, -Step * 2f - 30f, 250f), Step);

        Assert.Equal(GridPatch.LineCount, patch.Length);
        Assert.All(patch, line =>
        {
            Assert.Equal(250f + GridPatch.Lift, line.From.Z);
            Assert.Equal(250f + GridPatch.Lift, line.To.Z);
            // Each line runs along one axis, on a multiple of the step
            var alongY = line.From.X == line.To.X;
            Assert.True(alongY || line.From.Y == line.To.Y);
            var fixedAt = alongY ? line.From.X : line.From.Y;
            Assert.Equal(MathF.Round(fixedAt / Step), fixedAt / Step, 3);
            Assert.Equal(2f * GridPatch.LinesEachWay * Step, Vector3.Distance(line.From, line.To), 2);
        });
    }

    [Fact]
    public void Two_lines_cross_under_the_piece_and_the_rest_grow_fainter_outward_in_an_order_that_never_changes()
    {
        var here = GridPatch.Around(new Vector3(0f, 0f, 0f), Step);
        var there = GridPatch.Around(new Vector3(Step * 5f, Step * 7f, 100f), Step);

        Assert.Equal(2, here.Count(line => line.Ring == 0));
        Assert.Contains(here, line => line.Ring == 0 && line.From.X == 0f && line.To.X == 0f);
        Assert.Contains(here, line => line.Ring == 0 && line.From.Y == 0f && line.To.Y == 0f);
        Assert.Equal(3, here.Max(line => line.Ring));
        // A patch moved keeps each line's ring, so its lines are moved and not drawn anew
        Assert.Equal(here.Select(line => line.Ring), there.Select(line => line.Ring));
        Assert.Equal(new Vector3(Step * 5f, Step * 7f, 0f), there[GridPatch.LinesEachWay * 2].From - here[GridPatch.LinesEachWay * 2].From - Vector3.UnitZ * 100f);
    }

    [Fact]
    public void A_piece_that_moves_between_two_lines_of_the_grid_keeps_its_patch()
    {
        var patch = GridPatch.Around(new Vector3(Step * 2f + 10f, Step, 0f), Step);
        var nudged = GridPatch.Around(new Vector3(Step * 2f - 15f, Step + 5f, 0f), Step);

        Assert.Equal(patch, nudged);
    }
}
