using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Tests.Building;

public sealed class BuildAimTests
{
    // A screen twice as wide as it is high.
    private const float Wide = 2f;

    // A view from a point, looking along X with Y to its right and the world's down as its down, opening so that a point
    // at depth 100 shows at the screen's right edge 150 to the side, and at its bottom edge 50 below.
    private static ScreenView MakeView(Vector3 eye)
    {
        var center = Vector3.UnitX;
        var side = Vector3.Normalize(new Vector3(100f, 75f, 0f));
        var below = Vector3.Normalize(new Vector3(100f, 0f, -25f));
        Assert.True(ScreenView.TryMake(eye, center, side, 0.25f, below, 0.25f, out var view));
        return view;
    }

    [Fact]
    public void A_view_read_from_three_of_its_lines_says_where_any_point_shows()
    {
        var eye = new Vector3(1000f, 2000f, 300f);
        var view = MakeView(eye);

        Assert.True(view.TryProject(eye + new Vector3(500f, 0f, 0f), out var middle));
        Assert.Equal(new Vector2(0.5f, 0.5f), middle);

        // The lines it was read from come back where they were read
        Assert.True(view.TryProject(eye + new Vector3(100f, 75f, 0f), out var side));
        Assert.Equal(0.75f, side.X, 4);
        Assert.Equal(0.5f, side.Y, 4);
        Assert.True(view.TryProject(eye + new Vector3(100f, 0f, -25f), out var below));
        Assert.Equal(0.5f, below.X, 4);
        Assert.Equal(0.75f, below.Y, 4);

        // The edges, at any depth, and a point up and to the left
        Assert.True(view.TryProject(eye + new Vector3(400f, 600f, 200f), out var corner));
        Assert.Equal(1f, corner.X, 4);
        Assert.Equal(0f, corner.Y, 4);
        Assert.True(view.TryProject(eye + new Vector3(200f, -150f, 50f), out var upLeft));
        Assert.Equal(0.25f, upLeft.X, 4);
        Assert.Equal(0.25f, upLeft.Y, 4);
    }

    [Fact]
    public void A_view_shows_nothing_behind_the_eye_and_is_no_view_from_one_line()
    {
        var view = MakeView(Vector3.Zero);

        Assert.False(view.TryProject(new Vector3(-100f, 0f, 0f), out _));
        Assert.False(view.TryProject(Vector3.Zero, out _));
        Assert.False(ScreenView.TryMake(Vector3.Zero, Vector3.UnitX, Vector3.UnitX, 0.25f, Vector3.UnitX, 0.25f, out _));
        Assert.False(ScreenView.TryMake(Vector3.Zero, Vector3.Zero, Vector3.UnitY, 0.25f, Vector3.UnitZ, 0.25f, out _));
    }

    [Fact]
    public void A_view_turned_any_way_keeps_its_own_right_and_down()
    {
        // Looking down at the ground from above, the screen's right along -Y and its down along -X
        var eye = new Vector3(0f, 0f, 1000f);
        Assert.True(ScreenView.TryMake(eye, -Vector3.UnitZ, Vector3.Normalize(new Vector3(0f, -50f, -100f)), 0.25f,
            Vector3.Normalize(new Vector3(-50f, 0f, -100f)), 0.25f, out var view));

        Assert.True(view.TryProject(new Vector3(-1000f, -1000f, 0f), out var corner));
        Assert.Equal(1f, corner.X, 4);
        Assert.Equal(1f, corner.Y, 4);
        Assert.True(view.TryProject(new Vector3(500f, 0f, 0f), out var up));
        Assert.Equal(0.5f, up.X, 4);
        Assert.Equal(0.25f, up.Y, 4);
    }

    [Fact]
    public void A_drag_along_an_axis_goes_as_far_as_the_axis_shows_on_the_screen()
    {
        var start = new Vector2(0.5f, 0.5f);
        var tip = new Vector2(0.6f, 0.5f);

        // The axis shows a tenth of the screen long for 200 cm: a drag of a twentieth along it is 100 cm
        Assert.Equal(100f, PreciseMove.Along(new Vector2(0.3f, 0.3f), new Vector2(0.35f, 0.3f), start, tip, 200f, Wide), 2);
        Assert.Equal(-100f, PreciseMove.Along(new Vector2(0.3f, 0.3f), new Vector2(0.25f, 0.9f), start, tip, 200f, Wide), 2);
        // Across the axis nothing moves, and an axis seen end on moves nothing
        Assert.Equal(0f, PreciseMove.Along(new Vector2(0.3f, 0.3f), new Vector2(0.3f, 0.8f), start, tip, 200f, Wide), 2);
        Assert.Equal(0f, PreciseMove.Along(new Vector2(0.3f, 0.3f), new Vector2(0.9f, 0.8f), start, start, 200f, Wide));
    }

    [Fact]
    public void A_drag_round_a_point_turns_by_the_angle_it_shows_whatever_the_screens_shape()
    {
        var center = new Vector2(0.5f, 0.5f);

        // A quarter turn on the screen: as far right as it then is down, in pixels
        Assert.Equal(90f, PreciseMove.AngleRound(center, new Vector2(0.6f, 0.5f), new Vector2(0.5f, 0.7f), Wide), 2);
        Assert.Equal(-90f, PreciseMove.AngleRound(center, new Vector2(0.6f, 0.5f), new Vector2(0.5f, 0.3f), Wide), 2);
        Assert.Equal(0f, PreciseMove.AngleRound(center, center, new Vector2(0.5f, 0.3f), Wide));
    }

    [Fact]
    public void Pieces_turned_together_go_round_their_middle_and_turn_by_as_much()
    {
        var pivot = new Vector3(100f, 100f, 0f);
        var east = new PieceSpot(new Vector3(300f, 100f, 50f), new Vector3(10f, 350f, 5f), 2f, Collides: false);

        var turned = PreciseMove.TurnRound(east, pivot, 90f);

        Assert.Equal(100f, turned.Position.X, 2);
        Assert.Equal(300f, turned.Position.Y, 2);
        Assert.Equal(50f, turned.Position.Z);
        Assert.Equal(new Vector3(10f, 80f, 5f), turned.Rotation);
        Assert.Equal(2f, turned.Scale);
        Assert.False(turned.Collides);
    }

    [Theory]
    [InlineData(1f, 0.2f, 0f, 1f, 0f)]
    [InlineData(-0.9f, 0.3f, 0f, -1f, 0f)]
    [InlineData(0.3f, 0.9f, 0f, 0f, 1f)]
    [InlineData(0.3f, -0.9f, 0f, 0f, -1f)]
    [InlineData(1f, 0.2f, 90f, 1f, 0f)]
    [InlineData(0.6f, 0.8f, 45f, 0.7071f, 0.7071f)]
    public void Away_from_the_builder_is_the_grids_line_nearest_the_view(float viewX, float viewY, float yaw, float x, float y)
    {
        var forward = PreciseMove.Forward(new Vector3(viewX, viewY, -0.7f), yaw);

        Assert.Equal(x, forward.X, 3);
        Assert.Equal(y, forward.Y, 3);
        Assert.Equal(0f, forward.Z);
        // The right is a quarter turn on, as the game counts a yaw
        Assert.Equal(PreciseMove.TurnRound(forward, Vector3.Zero, 90f).X, PreciseMove.RightOf(forward).X, 3);
    }

    [Theory]
    [InlineData(0f, 1f, 0f, 400f, 0f)]
    [InlineData(0f, -1f, 0f, -400f, 0f)]
    [InlineData(90f, 0f, 1f, 0f, 400f)]
    [InlineData(90f, 0f, -1f, 0f, -400f)]
    public void The_next_piece_of_a_row_stands_a_length_along_the_longer_side_toward_the_view(float yaw, float viewX, float viewY, float x, float y)
    {
        var wall = new PieceBox(new Vector3(-200f, -20f, 0f), new Vector3(200f, 20f, 300f));
        var last = new PieceSpot(new Vector3(1000f, 2000f, 50f), new Vector3(0f, yaw, 0f), 1f, Collides: false);

        var next = BuildRow.Next(last, wall, new Vector3(viewX, viewY, -0.5f));

        Assert.Equal(1000f + x, next.Position.X, 2);
        Assert.Equal(2000f + y, next.Position.Y, 2);
        Assert.Equal(50f, next.Position.Z);
        Assert.Equal(last.Rotation, next.Rotation);
        Assert.False(next.Collides);
    }

    [Fact]
    public void A_row_goes_along_the_side_that_is_longer_and_a_piece_of_no_size_stays()
    {
        var deep = new PieceBox(new Vector3(-10f, -150f, 0f), new Vector3(10f, 150f, 300f));
        var last = new PieceSpot(Vector3.Zero, new Vector3(0f, 30f, 0f), 1f);

        var next = BuildRow.Next(last, deep, new Vector3(-0.5f, 0.86f, 0f));

        // The piece's right at 30 degrees is (-0.5, 0.866)
        Assert.Equal(-150f, next.Position.X, 1);
        Assert.Equal(259.8f, next.Position.Y, 1);
        Assert.Equal(last, BuildRow.Next(last, default, Vector3.UnitX));
    }

    // A wall 4 m long, 40 cm thick and 3 m high, turned by the yaw: aimed, the row goes to the side of it nearest the
    // way the builder looks, any of its six.
    [Theory]
    [InlineData(0f, 1f, 0.2f, -0.3f, 400f, 0f, 0f)]
    [InlineData(0f, -1f, 0.2f, -0.3f, -400f, 0f, 0f)]
    [InlineData(0f, 0.2f, 1f, -0.3f, 0f, 40f, 0f)]
    [InlineData(0f, 0.2f, -1f, -0.3f, 0f, -40f, 0f)]
    [InlineData(90f, 0.1f, 1f, 0f, 0f, 400f, 0f)]
    [InlineData(0f, 0.2f, 0.1f, 1f, 0f, 0f, 300f)]
    [InlineData(0f, 0.2f, 0.1f, -1f, 0f, 0f, -300f)]
    public void An_aimed_row_goes_to_the_side_nearest_the_view(float yaw, float viewX, float viewY, float viewZ, float x, float y, float z)
    {
        var wall = new PieceBox(new Vector3(-200f, -20f, 0f), new Vector3(200f, 20f, 300f));
        var last = new PieceSpot(new Vector3(1000f, 2000f, 50f), new Vector3(0f, yaw, 0f), 1f);

        var step = BuildRow.StepToward(last, wall, Vector3.Normalize(new Vector3(viewX, viewY, viewZ)));

        Assert.Equal(x, step.X, 2);
        Assert.Equal(y, step.Y, 2);
        Assert.Equal(z, step.Z, 2);
    }

    [Fact]
    public void A_builder_looking_down_at_a_floor_means_on_along_it_until_they_look_down_steeply()
    {
        var tile = new PieceBox(new Vector3(-64f, -64f, 0f), new Vector3(64f, 64f, 10f));
        var last = new PieceSpot(Vector3.Zero, Vector3.Zero, 1f);

        // 50 degrees down, as a builder looks at the floor before them from above
        var along = BuildRow.StepToward(last, tile, new Vector3(MathF.Cos(50f * MathF.PI / 180f), 0f, -MathF.Sin(50f * MathF.PI / 180f)));
        var under = BuildRow.StepToward(last, tile, new Vector3(MathF.Cos(75f * MathF.PI / 180f), 0f, -MathF.Sin(75f * MathF.PI / 180f)));

        Assert.Equal(new Vector3(128f, 0f, 0f), along);
        Assert.Equal(new Vector3(0f, 0f, -10f), under);
    }

    [Fact]
    public void An_aimed_row_of_a_tipped_piece_goes_along_the_pieces_own_sides()
    {
        // A wall leaned onto its side by a quarter turn of the roll: its own length still runs along X, its height
        // lies level, and its thickness stands upright.
        var wall = new PieceBox(new Vector3(-200f, -20f, 0f), new Vector3(200f, 20f, 300f));
        var last = new PieceSpot(Vector3.Zero, new Vector3(0f, 0f, 90f), 1f);

        var beside = BuildRow.StepToward(last, wall, Vector3.Normalize(new Vector3(0.1f, 1f, -0.2f)));
        var nothing = BuildRow.StepToward(last, default, Vector3.UnitX);

        // The size along the side the view is nearest: the wall's height, lying level now
        Assert.Equal(300f, beside.Length(), 1);
        Assert.Equal(0f, beside.X, 1);
        Assert.Equal(0f, beside.Z, 1);
        Assert.Equal(Vector3.Zero, nothing);
        Assert.Equal(Vector3.Zero, BuildRow.StepToward(last, wall, Vector3.Zero));
    }

    private static readonly Vector3 Eye = new(0f, 0f, 500f);

    private static readonly Vector3 Ahead = Vector3.UnitX;

    // A wall two metres high whose origin is 20 cm over its foot.
    private static readonly PieceBox WallBox = new(new Vector3(-90f, -10f, -20f), new Vector3(90f, 10f, 180f));

    private static PieceSpot Aim(Vector3? hit, int stepsPerTile = 0, float lift = 0f, float? lockedZ = null, Vector3 rotation = default, float scale = 1f) =>
        BuildAim.Find(hit, Eye, Ahead, WallBox, rotation, scale, stepsPerTile, lift, lockedZ);

    [Fact]
    public void A_piece_rests_its_lowest_point_on_what_the_crosshair_hits()
    {
        var spot = Aim(new Vector3(310f, 40f, 0f));

        Assert.Equal(new Vector3(310f, 40f, 20f), spot.Position);
    }

    [Fact]
    public void On_the_grid_a_piece_stands_on_the_nearest_step_and_keeps_the_height_of_what_it_rests_on()
    {
        var spot = Aim(new Vector3(BuildGrid.TileCentimetres * 1.9f, BuildGrid.TileCentimetres * -0.2f, 37f), stepsPerTile: 1);

        Assert.Equal(BuildGrid.TileCentimetres * 2f, spot.Position.X, precision: 2);
        Assert.Equal(0f, spot.Position.Y, precision: 2);
        Assert.Equal(57f, spot.Position.Z, precision: 2);
    }

    [Fact]
    public void In_the_open_air_a_piece_stands_a_fixed_way_ahead()
    {
        var spot = Aim(hit: null);

        Assert.Equal(Eye + Ahead * BuildAim.FreeDistance, spot.Position);
    }

    [Fact]
    public void A_lift_raises_the_piece_from_where_it_rests()
    {
        var spot = Aim(new Vector3(0f, 0f, 0f), lift: 50f);

        Assert.Equal(70f, spot.Position.Z);
    }

    [Fact]
    public void A_held_height_stays_whatever_the_crosshair_passes_over()
    {
        var overTheGround = Aim(new Vector3(100f, 0f, 0f), lockedZ: 365f);
        var overARoof = Aim(new Vector3(200f, 0f, 900f), lockedZ: 365f, lift: 50f);

        Assert.Equal(365f, overTheGround.Position.Z);
        Assert.Equal(365f, overARoof.Position.Z);
    }

    // The wall's foot is 20 cm under its origin: held at 320, its foot is on the level 300.
    private static PieceSpot AimHeld(Vector3? hit, Vector3 eye, Vector3 direction) =>
        BuildAim.Find(hit, eye, Vector3.Normalize(direction), WallBox, Vector3.Zero, 1f, stepsPerTile: 0, lift: 0f, lockedZ: 320f);

    [Fact]
    public void A_held_height_slides_over_its_level_past_the_edge_of_what_stands_there()
    {
        // From 5 m up, down and ahead at the ground 5 m off, past the edge of a raised floor: the piece stands where
        // the line crosses its level, 2 m off, and not over the ground far beyond
        var past = AimHeld(new Vector3(500f, 0f, 0f), new Vector3(0f, 0f, 500f), new Vector3(1f, 0f, -1f));

        Assert.Equal(200f, past.Position.X, 2);
        Assert.Equal(320f, past.Position.Z);

        // From under the level, up at the open sky: the same, from below
        var fromBelow = AimHeld(null, new Vector3(0f, 0f, 100f), new Vector3(1f, 0f, 1f));

        Assert.Equal(200f, fromBelow.Position.X, 2);
        Assert.Equal(320f, fromBelow.Position.Z);
    }

    [Fact]
    public void A_held_height_stays_over_what_the_line_hits_before_it_reaches_the_level()
    {
        // A tower's top at 4 m is in the way, 1 m off: the piece is over that, not a metre behind it
        var spot = AimHeld(new Vector3(100f, 0f, 400f), new Vector3(0f, 0f, 500f), new Vector3(1f, 0f, -1f));

        Assert.Equal(100f, spot.Position.X, 2);
        Assert.Equal(320f, spot.Position.Z);
    }

    [Fact]
    public void A_line_that_leaves_the_level_or_only_grazes_it_stands_the_piece_as_ever()
    {
        var eye = new Vector3(0f, 0f, 500f);

        // Up and away from a level below: the open air, a fixed way ahead
        var away = AimHeld(null, eye, new Vector3(1f, 0f, 1f));
        Assert.Equal(BuildAim.FreeDistance / MathF.Sqrt(2f), away.Position.X, 1);
        Assert.Equal(320f, away.Position.Z);

        // Barely down: the level is met 200 m off, too far to build at, so the ground the line is on counts
        var grazing = AimHeld(new Vector3(700f, 0f, 0f), eye, new Vector3(1f, 0f, -0.01f));
        Assert.Equal(700f, grazing.Position.X, 2);
        Assert.Null(BuildAim.FindLevel(eye, Vector3.Normalize(new Vector3(1f, 0f, -0.01f)), 300f));
        Assert.Null(BuildAim.FindLevel(eye, Vector3.UnitX, 300f));
    }

    [Fact]
    public void A_piece_laid_on_its_side_rests_on_what_is_then_its_lowest_point()
    {
        // Rolled a quarter turn, the wall's 10 cm half thickness is what is under its origin
        var spot = Aim(new Vector3(0f, 0f, 0f), rotation: new Vector3(0f, 0f, 90f));

        Assert.Equal(10f, spot.Position.Z, precision: 2);
    }

    [Fact]
    public void The_spot_carries_the_turn_and_the_size_of_the_piece_in_hand()
    {
        var spot = Aim(new Vector3(0f, 0f, 0f), rotation: new Vector3(0f, 45f, 0f), scale: 2.5f);

        Assert.Equal(new Vector3(0f, 45f, 0f), spot.Rotation);
        Assert.Equal(2.5f, spot.Scale);
    }

    [Theory]
    [InlineData(1f, 1, 1.25f)]
    [InlineData(1f, -1, 0.75f)]
    [InlineData(10f, 1, 10f)]
    [InlineData(0.1f, -1, 0.1f)]
    [InlineData(1.1f, 1, 1.25f)]
    [InlineData(1.1f, -1, 1f)]
    public void On_the_grid_a_size_goes_to_the_next_of_the_fixed_sizes(float scale, int direction, float expected)
    {
        Assert.Equal(expected, BuildSteps.NextScale(scale, direction, onGrid: true), precision: 3);
    }

    [Fact]
    public void Off_the_grid_a_size_changes_a_little_at_a_time_and_stays_within_what_a_piece_may_have()
    {
        var bigger = BuildSteps.NextScale(1f, 1, onGrid: false);

        Assert.InRange(bigger, 1.01f, 1.1f);
        Assert.Equal(1f, BuildSteps.NextScale(bigger, -1, onGrid: false), precision: 3);
        Assert.Equal(PieceSpot.MostScale, BuildSteps.NextScale(PieceSpot.MostScale, 1, onGrid: false));
        Assert.Equal(PieceSpot.LeastScale, BuildSteps.NextScale(PieceSpot.LeastScale, -1, onGrid: false));
    }

    [Fact]
    public void A_box_turned_a_quarter_about_the_upright_axis_swaps_its_length_and_width()
    {
        var turned = WallBox.Turned(new Vector3(0f, 90f, 0f));

        Assert.Equal(20f, turned.Size.X, precision: 2);
        Assert.Equal(180f, turned.Size.Y, precision: 2);
        Assert.Equal(200f, turned.Size.Z, precision: 2);
        Assert.Equal(WallBox, WallBox.Turned(Vector3.Zero));
    }

    [Fact]
    public void A_line_comes_into_a_box_where_its_nearest_face_is_as_the_box_is_turned()
    {
        // 180 long, 20 wide, from 20 under its origin to 180 over it.
        var from = new Vector3(-1000f, 0f, 50f);

        Assert.Equal(910f, WallBox.FindEntry(from, Vector3.UnitX, Vector3.Zero)!.Value, precision: 2);
        // A quarter round the upright axis: its width faces the line now.
        Assert.Equal(990f, WallBox.FindEntry(from, Vector3.UnitX, new Vector3(0f, 90f, 0f))!.Value, precision: 2);
        Assert.NotNull(WallBox.FindEntry(from + new Vector3(0f, 80f, 0f), Vector3.UnitX, new Vector3(0f, 90f, 0f)));
        Assert.Null(WallBox.FindEntry(from + new Vector3(0f, 80f, 0f), Vector3.UnitX, Vector3.Zero));
    }

    [Fact]
    public void A_line_that_passes_a_box_by_or_leaves_it_behind_does_not_come_into_it()
    {
        Assert.Null(WallBox.FindEntry(new Vector3(-1000f, 0f, 500f), Vector3.UnitX, Vector3.Zero));
        Assert.Null(WallBox.FindEntry(new Vector3(1000f, 0f, 50f), Vector3.UnitX, Vector3.Zero));
        Assert.Null(WallBox.FindEntry(new Vector3(-1000f, 50f, 50f), Vector3.UnitX, Vector3.Zero));
        Assert.Equal(0f, WallBox.FindEntry(new Vector3(0f, 0f, 50f), Vector3.UnitX, Vector3.Zero));
    }

    [Fact]
    public void A_box_at_another_size_is_the_box_scaled_from_the_origin()
    {
        Assert.Equal(new PieceBox(new Vector3(-180f, -20f, -40f), new Vector3(180f, 20f, 360f)), WallBox.Scaled(2f));
    }

    [Fact]
    public void A_line_that_hits_nothing_is_on_the_islands_ground_carried_on_and_one_that_does_not_go_down_is_on_none()
    {
        var ground = BuildAim.FindGround(new Vector3(0f, 0f, 1000f), Vector3.Normalize(new Vector3(1f, 0f, -1f)));

        Assert.NotNull(ground);
        Assert.Equal(1000f, ground.Value.X, 1);
        Assert.Equal(0f, ground.Value.Z, 1);
        Assert.Null(BuildAim.FindGround(new Vector3(0f, 0f, 1000f), Vector3.UnitX));
        Assert.Null(BuildAim.FindGround(new Vector3(0f, 0f, 1000f), Vector3.UnitZ));
        Assert.Null(BuildAim.FindGround(new Vector3(0f, 0f, -50f), -Vector3.UnitZ));
    }

    // The aim is on what its line hit, but not on the world under the island's ground (the seabed past the slab):
    // there, and on nothing, it is on the ground carried on. A line that does not go down is on nothing at all.
    [Fact]
    public void The_aim_is_on_what_it_hit_or_on_the_ground_carried_on_and_on_nothing_over_the_sky()
    {
        var eye = new Vector3(0f, 0f, 1000f);
        var down = Vector3.Normalize(new Vector3(1f, 0f, -1f));
        var roof = new Vector3(300f, 0f, 700f);
        var seabed = new Vector3(3000f, 0f, -2000f);
        var cellar = new Vector3(1200f, 0f, -200f);

        Assert.Equal(roof, BuildAim.FindSurface(roof, hitWorld: false, eye, down));

        // A piece under the ground's height is a piece still, and what the world has over it is stood on
        Assert.Equal(cellar, BuildAim.FindSurface(cellar, hitWorld: false, eye, down));
        Assert.Equal(roof, BuildAim.FindSurface(roof, hitWorld: true, eye, down));

        var overSeabed = BuildAim.FindSurface(seabed, hitWorld: true, eye, down);
        Assert.NotNull(overSeabed);
        Assert.Equal(1000f, overSeabed.Value.X, 1);
        Assert.Equal(0f, overSeabed.Value.Z, 1);
        Assert.Equal(overSeabed, BuildAim.FindSurface(null, hitWorld: false, eye, down));

        Assert.Null(BuildAim.FindSurface(null, hitWorld: false, eye, Vector3.UnitX));
        Assert.Null(BuildAim.FindSurface(seabed, hitWorld: true, eye, Vector3.UnitX));
    }

    // Past the slab's edge the piece slides out on the ground's height, and does not jump back before the builder.
    [Fact]
    public void A_piece_aimed_past_the_islands_edge_rests_on_the_ground_carried_on_and_not_before_the_face()
    {
        var eye = new Vector3(6000f, 0f, 500f);
        var down = Vector3.Normalize(new Vector3(2f, 0f, -1f));
        var box = new PieceBox(new Vector3(-50f, -50f, 0f), new Vector3(50f, 50f, 200f));

        var surface = BuildAim.FindSurface(null, hitWorld: false, eye, down);
        var spot = BuildAim.Find(surface, eye, down, box, Vector3.Zero, 1f, stepsPerTile: 0, lift: 0f, lockedZ: null);

        Assert.Equal(7000f, spot.Position.X, 1);
        Assert.Equal(0f, spot.Position.Z, 1);

        // Level or up, the line is in the open air: a fixed way ahead, for a floor over nothing
        var level = BuildAim.Find(BuildAim.FindSurface(null, hitWorld: false, eye, Vector3.UnitX), eye, Vector3.UnitX, box, Vector3.Zero, 1f, 0, 0f, null);
        Assert.Equal(eye + Vector3.UnitX * BuildAim.FreeDistance, level.Position);
    }
}
