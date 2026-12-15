using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Common.Players;
using CyrodiilCreative.Tests.Rules;

namespace CyrodiilCreative.Tests.Common;

public sealed class SharedRulesTests
{
    private static readonly IslandShape Shape = new(Side: 12_800f, Height: 12_800f, Depth: 1_600f);

    [Fact]
    public void The_slab_is_one_cube_whose_top_is_the_islands_ground()
    {
        Assert.Equal(128f, Shape.SlabScale);
        Assert.Equal(new Vector3(0f, 0f, -6_400f), Shape.SlabCenter);
    }

    [Fact]
    public void A_piece_may_stand_a_little_past_the_slabs_edge_but_no_farther()
    {
        Assert.True(Shape.Contains(new Vector3(Shape.HalfSide + IslandShape.Overhang, 0f, 0f)));
        Assert.False(Shape.Contains(new Vector3(Shape.HalfSide + IslandShape.Overhang + 1f, 0f, 0f)));
        Assert.True(Shape.IsOverSlab(new Vector3(Shape.HalfSide, -Shape.HalfSide, 9_999f)));
        Assert.False(Shape.IsOverSlab(new Vector3(Shape.HalfSide + 1f, 0f, 0f)));
    }

    [Fact]
    public void A_frame_turns_the_islands_measures_into_the_worlds_and_back()
    {
        var frame = new IslandFrame(new Vector3(-294_400f, 68_200f, 250f), Shape);
        var local = new Vector3(100f, -200f, 300f);

        Assert.Equal(local, frame.ToLocal(frame.ToWorld(local)));
        Assert.True(IslandFrame.TryRead(frame.Write(), out var read));
        Assert.Equal(frame, read);
    }

    [Theory]
    [InlineData(new float[] { 0f, 0f, 0f })]
    [InlineData(new float[] { 0f, 0f, 0f, 0f, 100f, 100f })]
    [InlineData(new float[] { float.NaN, 0f, 0f, 100f, 100f, 100f })]
    public void A_frame_that_does_not_add_up_is_not_read(float[] numbers)
    {
        Assert.False(IslandFrame.TryRead(numbers, out _));
    }

    [Fact]
    public void Pieces_come_off_the_wire_as_they_went_on()
    {
        PieceSpot[] spots =
        [
            new(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 6f), 7f),
            new(new Vector3(-10f, 0.5f, 99f), new Vector3(0f, 270f, 0f), 0.25f),
        ];

        Assert.True(PieceWire.TryRead(PieceWire.Write(spots), spots.Length, out var read));
        Assert.Equal(spots, read);
        Assert.False(PieceWire.TryRead(PieceWire.Write(spots), 3, out _));
    }

    [Fact]
    public void The_shipped_catalogue_names_every_piece_once_by_a_key_the_wire_carries()
    {
        var catalogue = PieceCatalogue.LoadShipped();

        Assert.True(catalogue.Count > 5_000);
        Assert.All(catalogue.Keys, key => Assert.InRange(key.Length, 1, PieceWire.LongestKey));
        Assert.All(catalogue.Keys, key =>
        {
            Assert.True(catalogue.TryFindAsset(key, out var asset));
            Assert.StartsWith("/Game/", asset);
        });
    }

    [Fact]
    public void A_catalogue_finds_a_key_in_any_letter_case_and_the_key_of_an_asset()
    {
        var catalogue = new PieceCatalogue(PieceCatalogue.Parse("StoneWall01\t/Game/A.A\nStoneWall01Copy\t/Game/A.A\nChair01\t/Game/B.B\n"));

        Assert.Equal(3, catalogue.Count);
        Assert.True(catalogue.TryNormalize("STONEWALL01", out var key));
        Assert.Equal("StoneWall01", key);
        Assert.True(catalogue.TryFindAsset("chair01", out var asset));
        Assert.Equal("/Game/B.B", asset);
        Assert.False(catalogue.Holds("Nothing"));
        // A key written twice, in any letter case, would change what the islands that hold it show.
        Assert.Throws<FormatException>(() => new PieceCatalogue(PieceCatalogue.Parse("StoneWall01\t/Game/A.A\nstonewall01\t/Game/B.B\n")));
        Assert.Throws<FormatException>(() => PieceCatalogue.Parse("NoTabHere\n").ToList());
    }

    [Theory]
    [InlineData(5000f, 0f, 4985f)]
    [InlineData(300f, 0f, 285f)]
    [InlineData(15f, 0f, 0f)]
    [InlineData(10f, 0f, 0f)]
    [InlineData(1200f, 800f, 385f)]
    public void A_flyer_is_set_down_with_its_feet_a_little_over_the_ground_and_never_raised(float feetZ, float groundZ, float descent)
    {
        Assert.Equal(descent, FlightRules.FindDescent(feetZ, groundZ));
    }

    [Theory]
    [InlineData(100f, 550f, 465f)]
    [InlineData(-800f, 550f, 1365f)]
    [InlineData(565f, 550f, 0f)]
    [InlineData(900f, 550f, 0f)]
    public void One_under_the_land_is_raised_to_stand_a_little_over_it_and_never_lowered(float feetZ, float landZ, float rise)
    {
        Assert.Equal(rise, FlightRules.FindRise(feetZ, landZ));
    }

    [Fact]
    public void A_flyer_brought_down_goes_at_its_speed_and_stops_where_the_descent_ends()
    {
        Assert.Equal(FlightRules.DescentSpeed * 0.05f, FlightRules.FindDescentStep(5000f, 0.05f), precision: 3);
        Assert.Equal(20f, FlightRules.FindDescentStep(20f, 0.05f));
        Assert.Equal(0f, FlightRules.FindDescentStep(0f, 0.05f));
        // A hitch carries it no farther than the longest step
        Assert.Equal(FlightRules.DescentSpeed * FlightRules.LongestStepSeconds, FlightRules.FindDescentStep(5000f, 3f), precision: 3);
    }

    [Fact]
    public void A_flyer_going_down_lands_once_a_step_reaches_the_ground_and_not_before()
    {
        Assert.True(FlightRules.ReachesGround(40f, new Vector3(0f, 0f, -45f)));
        Assert.True(FlightRules.ReachesGround(0f, new Vector3(5f, 0f, -1f)));
        Assert.False(FlightRules.ReachesGround(40f, new Vector3(0f, 0f, -30f)));
        // Level or up never lands, however close the ground
        Assert.False(FlightRules.ReachesGround(0f, new Vector3(30f, 0f, 0f)));
        Assert.False(FlightRules.ReachesGround(0f, new Vector3(0f, 0f, 10f)));
    }

    [Fact]
    public void Ctrl_takes_a_flyer_down_only_once_held_a_moment_and_never_for_an_undo_or_a_redo()
    {
        var down = new DownKey();

        Assert.False(down.Read(ctrl: true, letter: false, now: 10f));
        Assert.False(down.Read(ctrl: true, letter: false, now: 10.1f));
        Assert.True(down.Read(ctrl: true, letter: false, now: 10.25f));
        Assert.False(down.Read(ctrl: false, letter: false, now: 10.3f));

        // Ctrl+Z: Ctrl a moment before Z, and the rest of the hold after it, take the flyer nowhere
        Assert.False(down.Read(ctrl: true, letter: false, now: 20f));
        Assert.False(down.Read(ctrl: true, letter: true, now: 20.1f));
        Assert.False(down.Read(ctrl: true, letter: false, now: 21f));

        // Let go and held again, it goes down as before
        Assert.False(down.Read(ctrl: false, letter: false, now: 22f));
        Assert.False(down.Read(ctrl: true, letter: false, now: 23f));
        Assert.True(down.Read(ctrl: true, letter: false, now: 23.5f));
    }

    [Fact]
    public void Space_twice_in_quick_succession_counts_once_and_a_third_press_starts_anew()
    {
        var tap = new DoubleTap(FlightRules.DoubleTapSeconds);

        Assert.False(tap.Press(10f));
        Assert.True(tap.Press(10.2f));
        Assert.False(tap.Press(10.3f));
        Assert.True(tap.Press(10.5f));

        // Too slow, the second press is the first of a new pair
        Assert.False(tap.Press(20f));
        Assert.False(tap.Press(21f));
        Assert.True(tap.Press(21.1f));

        // A press forgotten (heard under a page) is no first of a pair
        Assert.False(tap.Press(30f));
        tap.Forget();
        Assert.False(tap.Press(30.1f));
    }

    [Fact]
    public void A_catalogue_line_says_when_a_piece_is_walked_through_brings_a_light_or_is_an_effect()
    {
        var catalogue = new PieceCatalogue(PieceCatalogue.Parse(
            "StoneWall01\t/Game/A.A\nWheatPlant\t/Game/W.W\twalk\nfire.campfire\t/Game/F.F\twalk\tlight=255,150,60,900\n"
            + "fx.mist\t/Game/M.M\twalk\teffect\n"));

        Assert.True(catalogue.TryFind("StoneWall01", out var wall));
        Assert.True(wall.Collides);
        Assert.Null(wall.Light);
        Assert.True(catalogue.TryFind("wheatplant", out var wheat));
        Assert.False(wheat.Collides);
        Assert.True(catalogue.TryFind("fire.campfire", out var fire));
        Assert.False(fire.Collides);
        Assert.Equal(new PieceLight(255, 150, 60, 900f), fire.Light);
        Assert.True(fire is { Effect: false, IsEffect: true });
        Assert.True(catalogue.TryFind("fx.mist", out var mist));
        Assert.True(mist is { Effect: true, IsEffect: true, IsFlame: false, Collides: false });
        Assert.False(wall.IsEffect);
        Assert.Throws<FormatException>(() => PieceCatalogue.Parse("A\t/Game/A.A\tglows\n").ToList());
        Assert.Throws<FormatException>(() => PieceCatalogue.Parse("A\t/Game/A.A\tlight=1,2,3\n").ToList());
    }

    [Fact]
    public void A_catalogue_line_says_when_the_games_line_cannot_hit_a_pieces_mesh()
    {
        var catalogue = new PieceCatalogue(PieceCatalogue.Parse(
            "StoneWall01\t/Game/A.A\nShrubBoxwood\t/Game/S.S\tnohit\nFern02\t/Game/F.F\twalk\tnohit\n"));

        Assert.True(catalogue.TryFind("StoneWall01", out var wall));
        Assert.True(wall.Hittable);
        // It still blocks the way: whether the mode finds it by its box says nothing of that
        Assert.True(catalogue.TryFind("ShrubBoxwood", out var shrub));
        Assert.False(shrub.Hittable);
        Assert.True(shrub.Collides);
        Assert.True(catalogue.TryFind("fern02", out var fern));
        Assert.False(fern.Hittable);
        Assert.False(fern.Collides);
        Assert.Throws<FormatException>(() => PieceCatalogue.Parse("A\t/Game/A.A\tNOHIT\n").ToList());
    }

    // The flag is the build's, from its list: a list changed and not built would show here.
    [Fact]
    public void The_shipped_catalogue_says_which_meshes_the_games_line_cannot_hit_as_the_builds_list_does()
    {
        var catalogue = PieceCatalogue.LoadShipped();
        var listed = File.ReadAllLines(Path.Combine(RepoRulesTests.FindRoot(), "tools", "catalogue", "nohit.tsv"))
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .Select(line => line.Split('\t')[0])
            .Order(StringComparer.Ordinal)
            .ToList();

        var unhittable = catalogue.Keys.Where(key => catalogue.TryFind(key, out var entry) && !entry.Hittable).Order(StringComparer.Ordinal).ToList();

        Assert.Equal(listed, unhittable);
        Assert.Contains("ShrubBoxwood", unhittable);
        Assert.Contains("cobweb01", unhittable);
        Assert.Contains("CastleDoor02", unhittable);
        Assert.Contains("kit.brumahousemiddle01_fill_01", unhittable);
        // A wall is hit by the game's line, and a chest the platform draws as its lid alone is the platform's to mend
        Assert.DoesNotContain("StoneWall01", unhittable);
        Assert.DoesNotContain("ChestJewelryMiddle01", unhittable);
    }

    [Fact]
    public void The_shipped_catalogue_stands_lights_as_their_forms_and_has_the_fires_and_the_effects()
    {
        var catalogue = PieceCatalogue.LoadShipped();

        Assert.True(catalogue.TryFind("fire.campfire", out var fire));
        Assert.StartsWith("/Game/Art/FX/Environment/NS_", fire.Asset);
        Assert.NotNull(fire.Light);
        Assert.False(fire.Collides);
        // No form of the game's has a dot in its editor id: the catalogue's own pieces alone do
        Assert.All(catalogue.Keys.Where(key => key.Contains('.')), key => Assert.True(key.StartsWith("fire.") || key.StartsWith("kit.") || key.StartsWith("fx."), key));
        // An effect that plays on and on is walked through and has no mesh: found by a box of its own, with no light
        Assert.True(catalogue.TryFind("fx.static-fireflies-01", out var fireflies));
        Assert.Equal("/Game/Art/FX/Crowd/NS_Static_Fireflies_01.NS_Static_Fireflies_01", fireflies.Asset);
        Assert.True(fireflies is { Effect: true, IsEffect: true, IsFlame: false, Collides: false, Light: null });
        Assert.True(fire.IsEffect);
        Assert.All(catalogue.Keys.Where(key => key.StartsWith("fx.")), key => Assert.True(catalogue.TryFind(key, out var each) && each.Effect && !each.Collides, key));
        // The parts of the game's town houses are bare meshes of its architecture
        Assert.True(catalogue.TryFind("kit.brumahouselower01_wall_a", out var wall));
        Assert.StartsWith("/Game/Art/Environment/Architecture/bruma/", wall.Asset);
        Assert.EndsWith(".SM_brumahouselower01_Wall_A", wall.Asset);
        Assert.True(wall.Collides);
        Assert.True(catalogue.Keys.Count(key => catalogue.TryFindAsset(key, out var asset) && asset.StartsWith("/Game/Forms/worldobjects/light/")) >= 30);
    }

    // A location's key is kept by every island that stands there. From scratch is the empty key, and the one place with
    // a slab: every other location is a spot of the game's own world, in an area the platform names.
    [Fact]
    public void Every_location_is_a_spot_of_the_games_world_under_a_key_of_its_own_and_only_from_scratch_has_a_slab()
    {
        Assert.Equal(IslandLocations.All.Count, IslandLocations.All.Select(location => location.Key).Distinct().Count());
        Assert.Equal(IslandLocations.All.Count, IslandLocations.All.Select(location => location.Spot).Distinct().Count());
        Assert.Equal("kvatch", IslandLocations.All[0].Key);
        Assert.True(IslandLocations.IsKnown(IslandLocations.Scratch));
        Assert.False(IslandLocations.TryFind(IslandLocations.Scratch, out _));
        Assert.True(IslandLocations.HasSlab(IslandLocations.Scratch));
        Assert.True(IslandLocations.HasSlab("atlantis"));
        Assert.False(IslandLocations.IsKnown("Kvatch"));
        Assert.False(IslandLocations.IsKnown(null));
        Assert.True(IslandLocations.TryFind("kvatch", out var kvatch));
        Assert.False(IslandLocations.HasSlab("kvatch"));
        Assert.Equal("L_Tamriel", kvatch.Area);
        foreach (var location in IslandLocations.All)
        {
            Assert.Matches("^[a-z0-9]+(-[a-z0-9]+)*$", location.Key);
            Assert.StartsWith("L_", location.Area);
            Assert.True(float.IsFinite(location.Spot.X) && float.IsFinite(location.Spot.Y) && float.IsFinite(location.Spot.Z));
            Assert.InRange(location.Yaw, 0f, 360f);
        }
    }

    // The list is built into the assembly (locations.tsv, from tools/locations/build.mjs): the first eight, each at a
    // door of the game's, and the map markers of Tamriel under the asset catalog's slugs. Islands stand at these keys:
    // none of them may come to mean another spot.
    [Theory]
    [InlineData("kvatch", -206963.1f, 22739.68f, 16374.35f, 86.65f)]
    [InlineData("anvil-lighthouse", -280792.46f, 53750.88f, 1281.9f, 220.54f)]
    [InlineData("lake-rumare", -655.12f, -91326.06f, 1607.53f, 89.4f)]
    [InlineData("weatherleah", -107545.7f, -74750.16f, 13723.2f, 278.11f)]
    [InlineData("bruma", 40054.99f, -209588.1f, 36608.04f, 355.94f)]
    [InlineData("waters-edge", 116678.65f, 161761.09f, 149.87f, 338.76f)]
    [InlineData("shardrock", -155223.43f, -14575.24f, 9676.15f, 0.71f)]
    [InlineData("niben-bay", 127443.5f, 48887.22f, 915.71f, 173.56f)]
    [InlineData("applewatchmapmarker", 8662.75f, -214710.4f, 38402.08f, 330.4f)]
    [InlineData("varuscampmapmarker", -260480.92f, -38028.05f, 7493.99f, 270f)]
    public void A_location_stands_where_it_always_stood(string key, float x, float y, float z, float yaw)
    {
        Assert.True(IslandLocations.TryFind(key, out var location));
        Assert.Equal(new IslandLocation(key, "L_Tamriel", new Vector3(x, y, z), yaw), location);
    }

    [Fact]
    public void The_shipped_list_holds_the_map_markers_of_tamriel_and_a_line_that_does_not_read_is_refused()
    {
        Assert.InRange(IslandLocations.All.Count, 300, 600);
        Assert.All(IslandLocations.All, location => Assert.Equal("L_Tamriel", location.Area));

        var read = Assert.Single(IslandLocations.Parse("fort\tL_Tamriel\t1.5\t-2\t300\t90\n"));
        Assert.Equal(new IslandLocation("fort", "L_Tamriel", new Vector3(1.5f, -2f, 300f), 90f), read);
        Assert.Throws<FormatException>(() => IslandLocations.Parse("fort\tL_Tamriel\t1.5\t-2\t300\n").ToList());
        Assert.Throws<FormatException>(() => IslandLocations.Parse("fort\tL_Tamriel\t1.5\t-2\tup\t90\n").ToList());
        Assert.Throws<FormatException>(() => IslandLocations.Parse("\tL_Tamriel\t1.5\t-2\t300\t90\n").ToList());
        Assert.Throws<FormatException>(() => IslandLocations.Parse("fort\tL_Tamriel\t1.5\t-2\tNaN\t90\n").ToList());
    }

    [Fact]
    public void Arrivals_on_an_island_with_no_slab_may_stand_under_its_origin_down_to_the_rooms_depth()
    {
        var under = new Vector3(0f, 0f, -Shape.Depth);

        Assert.False(Shape.IsArrivalSpot(under));
        Assert.True(Shape.IsArrivalSpot(under, onSlab: false));
        Assert.False(Shape.IsArrivalSpot(under with { Z = -Shape.Depth - 1f }, onSlab: false));
        Assert.False(Shape.IsArrivalSpot(new Vector3(Shape.HalfSide + 1f, 0f, 0f), onSlab: false));
    }

    // A time of day is an hour of the day, from 0 up to 24, under a key the page and the server share.
    [Fact]
    public void Every_time_of_day_is_an_hour_of_the_day_under_a_key_of_its_own()
    {
        Assert.Equal(IslandHours.All.Count, IslandHours.All.Select(hour => hour.Key).Distinct().Count());
        Assert.Equal(["dawn", "morning", "noon", "afternoon", "dusk", "night"], IslandHours.All.Select(hour => hour.Key));
        Assert.All(IslandHours.All, hour => Assert.InRange(hour.Hour, 0f, 23.99f));
        Assert.True(IslandHours.IsKnown(IslandHours.TheWorlds));
        Assert.False(IslandHours.TryFind(IslandHours.TheWorlds, out _));
        Assert.False(IslandHours.IsKnown("Noon"));
        Assert.False(IslandHours.IsKnown(null));
        Assert.True(IslandHours.TryFind("noon", out var noon));
        Assert.Equal(12f, noon.Hour);
    }

    // The platform's sky takes a shift from 0 up to, not including, 24 hours
    [Theory]
    [InlineData(12f, 10f, 2f)]
    [InlineData(6f, 10f, 20f)]
    [InlineData(0f, 23.5f, 0.5f)]
    [InlineData(19f, 19f, 0f)]
    [InlineData(12f, 0f, 12f)]
    public void The_shift_to_a_time_of_day_is_how_far_ahead_of_the_worlds_clock_it_lies(float hour, float worldHour, float shift)
    {
        Assert.Equal(shift, IslandHours.ShiftTo(hour, worldHour), 4);
    }

    [Fact]
    public void A_shift_is_always_one_the_platform_takes()
    {
        for (var worldHour = 0f; worldHour < 24f; worldHour += 0.37f)
            Assert.All(IslandHours.All, time => Assert.True(IslandHours.IsShift(IslandHours.ShiftTo(time.Hour, worldHour))));

        // A clock that says nothing gives no shift
        Assert.Equal(IslandHours.NoShift, IslandHours.ShiftTo(12f, float.NaN));
        Assert.False(IslandHours.IsShift(24f));
        Assert.False(IslandHours.IsShift(-1f));
        Assert.False(IslandHours.IsShift(float.NaN));
    }

    // A ground is laid by the game's object paths: each names its package's object twice, as /Game/A/B.B.
    [Fact]
    public void Every_ground_names_the_games_textures_and_physical_material_by_their_object_paths()
    {
        Assert.Equal(IslandGrounds.All.Count, IslandGrounds.All.Select(ground => ground.Key).Distinct().Count());
        Assert.True(IslandGrounds.IsKnown(IslandGrounds.Plain));
        Assert.False(IslandGrounds.TryFind(IslandGrounds.Plain, out _));
        Assert.False(IslandGrounds.IsKnown("Snow"));
        Assert.False(IslandGrounds.IsKnown(null));
        Assert.True(IslandGrounds.TryFind("snow", out var snow));
        Assert.EndsWith("T_ChunkySnow_NNRD.T_ChunkySnow_NNRD", snow.Packed);
        Assert.Equal("/Game/Art/landscape/PM_Landscape_Snow.PM_Landscape_Snow", snow.PhysicalMaterial);
        foreach (var ground in IslandGrounds.All)
        {
            Assert.Matches("^[a-z]+$", ground.Key);
            foreach (var path in new[] { ground.Colour, ground.Packed, ground.PhysicalMaterial, IslandGrounds.Parent })
                Assert.Matches(@"^/Game/(?:[^/.]+/)*([^/.]+)\.\1$", path);
            Assert.InRange(ground.TileCentimetres, 50f, 2000f);
        }
    }

    [Fact]
    public void A_tile_of_the_grid_is_128_of_the_games_units()
    {
        Assert.Equal(128f * 100f / 70f, BuildGrid.TileCentimetres, precision: 3);
        Assert.Equal(BuildGrid.TileCentimetres, BuildGrid.Snap(BuildGrid.TileCentimetres * 0.9f, stepsPerTile: 1), precision: 3);
        Assert.Equal(BuildGrid.TileCentimetres / 2f, BuildGrid.Snap(BuildGrid.TileCentimetres * 0.45f, stepsPerTile: 2), precision: 3);
        Assert.Equal(123.4f, BuildGrid.Snap(123.4f, stepsPerTile: 0));
    }

    [Theory]
    [InlineData(34f, 25f, 50f)]
    [InlineData(50f, 25f, 75f)]
    [InlineData(34f, -25f, 25f)]
    [InlineData(25f, -25f, 0f)]
    [InlineData(34f, 0f, 34f)]
    public void A_step_goes_to_the_next_whole_step_in_its_direction(float value, float by, float expected)
    {
        Assert.Equal(expected, BuildGrid.StepToward(value, origin: 0f, by), precision: 3);
    }

    [Theory]
    [InlineData(450f, 90f)]
    [InlineData(-90f, 270f)]
    [InlineData(360f, 0f)]
    [InlineData(15f, 15f)]
    public void An_angle_is_kept_within_one_turn(float degrees, float expected)
    {
        Assert.Equal(expected, BuildGrid.WrapDegrees(degrees), precision: 3);
    }

    [Fact]
    public void A_flyer_goes_where_the_camera_looks_and_up_and_down_on_their_own_keys()
    {
        var forward = Vector3.UnitX;
        var right = Vector3.UnitY;
        const float Seconds = 0.05f;

        var ahead = FlightRules.FindStep(forward, right, new Vector2(0f, 1f), rise: 0, isHurried: false, Seconds);
        var up = FlightRules.FindStep(forward, right, Vector2.Zero, rise: 1, isHurried: false, Seconds);
        var hurried = FlightRules.FindStep(forward, right, new Vector2(0f, 1f), rise: 0, isHurried: true, Seconds);
        var diagonal = FlightRules.FindStep(forward, right, new Vector2(1f, 1f), rise: 1, isHurried: false, Seconds);

        Assert.Equal(new Vector3(FlightRules.Speed * Seconds, 0f, 0f), ahead);
        Assert.Equal(new Vector3(0f, 0f, FlightRules.Speed * Seconds), up);
        Assert.Equal(FlightRules.HurriedSpeed * Seconds, hurried.Length(), precision: 3);
        // Three keys at once fly no faster than one
        Assert.Equal(FlightRules.Speed * Seconds, diagonal.Length(), precision: 3);
    }

    [Fact]
    public void A_hitch_carries_a_flyer_no_farther_than_the_longest_step()
    {
        var step = FlightRules.FindStep(Vector3.UnitX, Vector3.UnitY, new Vector2(0f, 1f), rise: 0, isHurried: false, seconds: 5f);

        Assert.Equal(FlightRules.Speed * FlightRules.LongestStepSeconds, step.Length(), precision: 3);
    }

    [Theory]
    [InlineData(25, 0.25f)]
    [InlineData(FlightPace.Usual, 1f)]
    [InlineData(200, 2f)]
    public void The_pace_a_flyer_chose_is_a_share_of_both_speeds(int pace, float share)
    {
        const float Seconds = 0.05f;
        var ahead = new Vector2(0f, 1f);

        var step = FlightRules.FindStep(Vector3.UnitX, Vector3.UnitY, ahead, rise: 0, isHurried: false, Seconds, pace);
        var hurried = FlightRules.FindStep(Vector3.UnitX, Vector3.UnitY, ahead, rise: 0, isHurried: true, Seconds, pace);

        Assert.Equal(FlightRules.Speed * share * Seconds, step.Length(), precision: 3);
        Assert.Equal(FlightRules.HurriedSpeed * share * Seconds, hurried.Length(), precision: 3);
    }

    [Fact]
    public void The_pace_goes_step_by_step_and_stops_at_both_ends()
    {
        Assert.Equal(150, FlightPace.Step(FlightPace.Usual, direction: 1));
        Assert.Equal(75, FlightPace.Step(FlightPace.Usual, direction: -1));
        Assert.Equal(FlightPace.Steps[^1], FlightPace.Step(FlightPace.Steps[^1], direction: 1));
        Assert.Equal(FlightPace.Steps[0], FlightPace.Step(FlightPace.Steps[0], direction: -1));
    }

    // The page keeps the pace on the player's machine: what it says may be of another build, or no pace at all.
    [Theory]
    [InlineData(100, 100)]
    [InlineData(140, 150)]
    [InlineData(0, 25)]
    [InlineData(int.MinValue, 25)]
    [InlineData(int.MaxValue, 200)]
    public void A_pace_the_page_kept_is_the_step_nearest_to_it(int said, int taken) => Assert.Equal(taken, FlightPace.Nearest(said));


    // Past the reach of its pieces and a walk beyond, at any height: a builder who flies high over the island is on it.
    [Fact]
    public void One_is_off_the_island_some_way_past_where_its_pieces_may_stand()
    {
        var shape = new IslandShape(12_800f, 12_800f, 1_600f);
        var reach = shape.HalfSide + IslandShape.Overhang;

        Assert.False(shape.IsOff(Vector3.Zero));
        Assert.False(shape.IsOff(new Vector3(reach + IslandShape.OffBeyond - 1f, 0f, 90_000f)));
        Assert.True(shape.IsOff(new Vector3(reach + IslandShape.OffBeyond + 1f, 0f, 0f)));
        Assert.True(shape.IsOff(new Vector3(0f, -reach - IslandShape.OffBeyond - 1f, 0f)));
    }

    // A size's key is kept with every island that has it: what one means never changes.
    [Fact]
    public void The_sizes_are_shares_of_the_usual_side_and_change_neither_height_nor_depth()
    {
        var usual = new IslandShape(12_800f, 12_800f, 1_600f);

        Assert.Equal(usual with { Side = 6_400f }, IslandSizes.Of(usual, "small"));
        Assert.Equal(usual, IslandSizes.Of(usual, IslandSizes.Usual));
        Assert.Equal(usual with { Side = 19_200f }, IslandSizes.Of(usual, "large"));
        Assert.Equal(usual, IslandSizes.Of(usual, "unknown"));
        Assert.All(IslandSizes.All, size => Assert.Equal(usual, IslandSizes.UsualOf(IslandSizes.Of(usual, size.Key), size.Key)));
    }

    // -- the game's own world -------------------------------------------------------------------------------------------

    // A ref id of the game's files is the same in every game. 0 names nothing, and from FF000000 up a game made the
    // thing as it ran: neither can be cleared.
    [Theory]
    [InlineData(0x0001E8A3L, true)]
    [InlineData(1L, true)]
    [InlineData(0xFEFFFFFFL, true)]
    [InlineData(0L, false)]
    [InlineData(-5L, false)]
    [InlineData(0xFF000000L, false)]
    [InlineData(0xFFF00123L, false)]
    [InlineData(0x100000000L, false)]
    public void Only_a_ref_id_of_the_games_files_names_a_reference(long refId, bool expected) =>
        Assert.Equal(expected, WorldRefs.IsOfTheGamesFiles(refId));

    [Fact]
    public void The_aim_is_on_a_reference_only_where_the_line_hit_the_games_world_inside_the_islands_room()
    {
        var inside = new Vector3(300f, -200f, 50f);
        var outside = new Vector3(Shape.HalfSide + IslandShape.Overhang + 1f, 0f, 0f);

        Assert.Equal(0x0001E8A3u, WorldRefs.FindAimed(hitWorld: true, 0x0001E8A3, inside, Shape));
        // The terrain, a tree and a prop the server placed have no ref id
        Assert.Null(WorldRefs.FindAimed(hitWorld: true, 0, inside, Shape));
        // A piece, a person or the open air is not the game's world
        Assert.Null(WorldRefs.FindAimed(hitWorld: false, 0x0001E8A3, inside, Shape));
        Assert.Null(WorldRefs.FindAimed(hitWorld: true, 0xFF000010, inside, Shape));
        Assert.Null(WorldRefs.FindAimed(hitWorld: true, 0x0001E8A3, outside, Shape));
    }

    // What a location stands without is written by hand (without.tsv). Kvatch stands without its gate to Oblivion, whose
    // map marker follows it, without what the gate brought (rocks and blades of the planes of Oblivion, a stump), and
    // without the city itself as far as it is references of the game's files: its wall with the towers and the gate,
    // the door in that gate, the road's wall and the guards' barricade.
    [Fact]
    public void Kvatch_stands_without_its_gate_to_oblivion_and_its_wall_and_most_places_without_nothing()
    {
        const uint cityGate = 0x0011947A;
        const uint doorInTheCityGate = 0x000147DB;
        var kvatch = IslandLocations.Without("kvatch");

        Assert.Equal(0x0001E8A3u, kvatch[0]);
        Assert.Contains(0x0000CEF7u, kvatch);
        Assert.Contains(0x00064D52u, kvatch);
        Assert.Contains(0x00064D45u, kvatch);
        Assert.Contains(cityGate, kvatch);
        Assert.Contains(doorInTheCityGate, kvatch);
        Assert.Equal(270, kvatch.Count);
        Assert.Equal(kvatch.Count, kvatch.Distinct().Count());
        Assert.All(kvatch, refId => Assert.True(WorldRefs.IsOfTheGamesFiles(refId)));
        Assert.True(kvatch.Count < WorldRefs.MostCleared);
        Assert.Empty(IslandLocations.Without(IslandLocations.Scratch));
        Assert.Empty(IslandLocations.Without("lake-rumare"));
        Assert.Empty(IslandLocations.Without("atlantis"));
        Assert.Empty(IslandLocations.Without(null));
    }

    [Fact]
    public void A_line_of_what_a_location_stands_without_that_does_not_read_is_refused()
    {
        var read = IslandLocations.ParseWithout("bruma\t0001E8A3\tAGate\nbruma\t00064D52\tARock\nkvatch\t00000007\tPlayerRef\n");

        Assert.Equal([0x0001E8A3u, 0x00064D52u], read["bruma"]);
        Assert.Equal([7u], read["kvatch"]);
        // A key that is no location's, an id that is not eight hexadecimal digits, one of no file of the game's, a line
        // with a part missing, and a reference named twice
        Assert.Throws<FormatException>(() => IslandLocations.ParseWithout("atlantis\t0001E8A3\tAGate\n"));
        Assert.Throws<FormatException>(() => IslandLocations.ParseWithout("bruma\t1E8A3\tAGate\n"));
        Assert.Throws<FormatException>(() => IslandLocations.ParseWithout("bruma\t0001E8AZ\tAGate\n"));
        Assert.Throws<FormatException>(() => IslandLocations.ParseWithout("bruma\t00000000\tNothing\n"));
        Assert.Throws<FormatException>(() => IslandLocations.ParseWithout("bruma\tFF000001\tMadeAtRunTime\n"));
        Assert.Throws<FormatException>(() => IslandLocations.ParseWithout("bruma\t0001E8A3\n"));
        Assert.Throws<FormatException>(() => IslandLocations.ParseWithout("bruma\t0001E8A3\tAGate\nbruma\t0001E8A3\tAgain\n"));
    }
}
