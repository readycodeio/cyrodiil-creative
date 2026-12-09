using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Tests.Building;

public sealed class GridPatchTests
{
    private const float Tile = BuildGrid.TileCentimetres;

    public static TheoryData<float> Sizes => [.. BuildGrid.Sizes];

    // Plans a piece may have: a small one on a tile line, a wall turned off the axes between lines, a floor of a tile
    // far out on the island, a hall four tiles wide.
    private static readonly Footprint[] Plans =
    [
        new(new Vector3(0f, 0f, 0f), new Vector2(15f, 10f), 0f),
        new(new Vector3(Tile * 3f + 20f, -Tile * 2f - 30f, 250f), new Vector2(Tile / 2f, 12f), 30f),
        new(new Vector3(Tile * 40.3f + 1f, -Tile * 17.8f, -120f), new Vector2(Tile / 2f, Tile / 2f), 90f),
        new(new Vector3(Tile * 0.4f, Tile * 0.55f, 0f), new Vector2(Tile * 2f, Tile * 2f), 0f),
    ];

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Every_line_lies_on_a_line_of_the_grid_at_the_piece_s_height_in_a_set_order(float stepsPerTile)
    {
        var step = Tile / stepsPerTile;
        foreach (var plan in Plans)
        {
            var patch = GridPatch.Around(plan, step);

            Assert.Equal(GridPatch.LineCount, patch.Length);
            // A slot keeps its thickness at every size and place, so a line is moved and never drawn anew
            Assert.All(patch.Take(GridPatch.WideLines), line => Assert.True(line.Wide));
            Assert.All(patch.Skip(GridPatch.WideLines), line => Assert.False(line.Wide));
            Assert.All(patch.Where(line => line.Shown), line =>
            {
                Assert.Equal(plan.Center.Z + GridPatch.Lift, line.From.Z);
                Assert.Equal(plan.Center.Z + GridPatch.Lift, line.To.Z);
                var alongY = line.From.X == line.To.X;
                Assert.True(alongY || line.From.Y == line.To.Y);
                var fixedAt = alongY ? line.From.X : line.From.Y;
                Assert.True(OnMultiple(fixedAt, line.Wide ? MathF.Max(step, Tile) : step, step), $"{line} is off the grid");
            });
        }
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void The_wide_lines_end_on_a_circle_round_the_plan_as_wide_at_every_size_finer_than_two_tiles(float stepsPerTile)
    {
        var step = Tile / stepsPerTile;
        var radius = GridPatch.RadiusAt(step);
        Assert.Equal(stepsPerTile >= 1f ? GridPatch.TilesRound * Tile : 3f * Tile, radius, 1);
        foreach (var plan in Plans)
        {
            var middle = new Vector2(plan.Center.X, plan.Center.Y);
            var wide = GridPatch.Around(plan, step).Where(line => line.Shown && line.Wide).ToArray();

            Assert.NotEmpty(wide);
            Assert.All(wide, line =>
            {
                Assert.Equal(radius, Vector2.Distance(middle, new Vector2(line.From.X, line.From.Y)), 1);
                Assert.Equal(radius, Vector2.Distance(middle, new Vector2(line.To.X, line.To.Y)), 1);
            });
            // Every wide line of the grid that crosses the circle is there, but for one that would only touch it
            var crossing = Enumerable.Range(-10, 21)
                .Select(line => BuildGrid.SnapTo(middle.X, MathF.Max(step, Tile)) + line * MathF.Max(step, Tile))
                .Count(x => MathF.Abs(x - middle.X) < radius - 1f);
            Assert.Equal(crossing, wide.Count(line => line.From.X == line.To.X));
        }
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void No_line_is_drawn_over_another(float stepsPerTile)
    {
        var step = Tile / stepsPerTile;
        foreach (var plan in Plans)
        {
            var shown = GridPatch.Around(plan, step).Where(line => line.Shown).ToArray();
            for (var a = 0; a < shown.Length; a++)
            for (var b = a + 1; b < shown.Length; b++)
                Assert.False(Overlap(shown[a], shown[b], step), $"{shown[a]} lies over {shown[b]}");
        }
    }

    [Fact]
    public void At_whole_tiles_and_two_tiles_there_are_only_wide_lines()
    {
        foreach (var plan in Plans)
        {
            Assert.DoesNotContain(GridPatch.Around(plan, Tile), line => line.Shown && !line.Wide);
            Assert.DoesNotContain(GridPatch.Around(plan, Tile * 2f), line => line.Shown && !line.Wide);
        }
    }

    [Fact]
    public void At_a_fine_step_its_own_lines_cross_the_plan_and_two_steps_past_it_and_no_further()
    {
        const float eighth = Tile / 8f;
        var plan = new Footprint(new Vector3(Tile * 3f + eighth * 3f, Tile * 0.5f, 40f), new Vector2(30f, 20f), 0f);
        var fine = GridPatch.Around(plan, eighth).Where(line => line.Shown && !line.Wide).ToArray();
        var alongY = fine.Where(line => line.From.X == line.To.X).ToArray();
        var alongX = fine.Where(line => line.From.Y == line.To.Y).ToArray();

        // Every line of the step across the plan and two steps past it, off the tile lines
        var expected = Enumerable.Range(-20, 41)
            .Select(steps => BuildGrid.SnapTo(plan.Center.X, eighth) + steps * eighth)
            .Where(x => MathF.Abs(x - plan.Center.X) <= plan.Half.X + GridPatch.StepsPast * eighth + 0.1f)
            .Where(x => !OnMultiple(x, Tile, eighth))
            .ToArray();
        Assert.Equal(expected.Length, alongY.Length);
        Assert.All(expected, x => Assert.Contains(alongY, line => MathF.Abs(line.From.X - x) < 0.1f));
        // As long as the plan is deep and two steps past it each way
        Assert.All(alongY, line =>
        {
            Assert.Equal(plan.Center.Y - plan.Half.Y - GridPatch.StepsPast * eighth, line.From.Y, 1);
            Assert.Equal(plan.Center.Y + plan.Half.Y + GridPatch.StepsPast * eighth, line.To.Y, 1);
        });
        Assert.NotEmpty(alongX);
        Assert.All(alongX, line => Assert.InRange(MathF.Abs(line.From.Y - plan.Center.Y), 0f, plan.Half.Y + GridPatch.StepsPast * eighth + 0.1f));
    }

    [Fact]
    public void A_plan_too_wide_for_the_step_s_lines_has_those_nearest_its_edges()
    {
        const float eighth = Tile / 8f;
        var hall = new Footprint(Vector3.Zero, new Vector2(Tile * 2f, Tile * 2f), 0f);
        var alongY = GridPatch.Around(hall, eighth).Where(line => line.Shown && !line.Wide && line.From.X == line.To.X).ToArray();

        // 32 lines of the step would cross it: the middle ones are left out
        Assert.Equal(GridPatch.FineAnAxis, alongY.Length);
        Assert.All(alongY, line => Assert.InRange(MathF.Abs(line.From.X), Tile * 0.75f, Tile * 2f + GridPatch.StepsPast * eighth + 0.1f));
        Assert.Contains(alongY, line => line.From.X < 0f);
        Assert.Contains(alongY, line => line.From.X > 0f);
    }

    [Fact]
    public void A_piece_that_stays_on_one_spot_of_the_grid_keeps_its_patch_and_one_that_moves_a_step_moves_it()
    {
        const float quarter = Tile / 4f;
        var plan = new Footprint(new Vector3(quarter * 5f, quarter * 3f, 0f), new Vector2(20f, 20f), 0f);

        Assert.Equal(GridPatch.Around(plan, quarter), GridPatch.Around(plan, quarter));
        var moved = GridPatch.Around(plan with { Center = plan.Center + new Vector3(quarter, 0f, 0f) }, quarter);
        Assert.NotEqual(GridPatch.Around(plan, quarter), moved);
    }

    [Fact]
    public void The_pad_fills_the_plan_under_the_lines()
    {
        var plan = new Footprint(new Vector3(100f, -50f, 30f), new Vector2(40f, 25f), 45f);
        var pad = GridPatch.PadUnder(plan);

        Assert.Equal(new Vector3(100f, -50f, 30f + GridPatch.PadLift), pad.Center);
        Assert.Equal(new Vector2(40f, 25f), new Vector2(pad.Half.X, pad.Half.Y));
        Assert.Equal(45f, pad.Yaw);
        // The pad's top under the lines' middle, its bottom over the floor
        Assert.True(pad.Center.Z + pad.Half.Z < plan.Center.Z + GridPatch.Lift);
        Assert.True(pad.Center.Z - pad.Half.Z > plan.Center.Z);
    }

    [Theory]
    [InlineData("snow", true, true)]
    [InlineData(IslandGrounds.Plain, true, true)]
    [InlineData("grass", true, false)]
    [InlineData("lavarock", true, false)]
    [InlineData("snow", false, false)]
    public void The_lines_are_dark_on_the_light_grounds_alone(string ground, bool onSlab, bool dark)
    {
        Assert.True(ground == IslandGrounds.Plain || IslandGrounds.TryFind(ground, out _));
        Assert.Equal(dark, GridPatch.DarkLinesOn(ground, onSlab));
    }

    [Fact]
    public void A_plan_is_the_piece_s_base_where_its_lowest_point_stands_turned_with_it()
    {
        var box = new PieceBox(new Vector3(-10f, -20f, -5f), new Vector3(30f, 20f, 50f));
        var spot = new PieceSpot(new Vector3(100f, 200f, 10f), new Vector3(0f, 90f, 0f), 1f);
        var plan = Footprint.Of(spot, box);

        Assert.Equal(100f, plan.Center.X, 2);
        Assert.Equal(210f, plan.Center.Y, 2);
        Assert.Equal(5f, plan.Center.Z, 2);
        Assert.Equal(new Vector2(20f, 20f), plan.Half);
        Assert.Equal(90f, plan.Yaw);

        var wall = Footprint.Of(spot with { Rotation = new Vector3(0f, 90f, 0f) }, new PieceBox(new Vector3(-50f, -5f, 0f), new Vector3(50f, 5f, 200f)));
        Assert.Equal(5f, wall.Reach.X, 2);
        Assert.Equal(50f, wall.Reach.Y, 2);

        // Pitched, the upright box it fills, with no yaw
        var tipped = Footprint.Of(spot with { Rotation = new Vector3(90f, 0f, 0f) }, box);
        Assert.Equal(0f, tipped.Yaw);
        Assert.Equal(box.Turned(new Vector3(90f, 0f, 0f)).Min.Z + 10f, tipped.Center.Z, 2);

        Assert.Equal(new Footprint(spot.Position, Vector2.Zero, 90f), Footprint.Of(spot, null));
    }

    private static bool OnMultiple(float at, float of, float step) =>
        MathF.Abs(at - MathF.Round(at / of) * of) < step * 0.01f;

    // Two lines along one axis, at one place, that share a stretch.
    private static bool Overlap(GridPatch.Line a, GridPatch.Line b, float step)
    {
        var tolerance = step * 0.01f;
        var aAlongY = a.From.X == a.To.X;
        if (aAlongY != (b.From.X == b.To.X))
            return false;

        var aAt = aAlongY ? a.From.X : a.From.Y;
        var bAt = aAlongY ? b.From.X : b.From.Y;
        var aFrom = aAlongY ? a.From.Y : a.From.X;
        var aTo = aAlongY ? a.To.Y : a.To.X;
        var bFrom = aAlongY ? b.From.Y : b.From.X;
        var bTo = aAlongY ? b.To.Y : b.To.X;
        return MathF.Abs(aAt - bAt) < tolerance && aFrom < bTo - tolerance && bFrom < aTo - tolerance;
    }
}
