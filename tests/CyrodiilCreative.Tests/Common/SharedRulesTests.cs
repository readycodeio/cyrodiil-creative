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
    [InlineData(5000f, 0f, 4795f)]
    [InlineData(300f, 0f, 95f)]
    [InlineData(205f, 0f, 0f)]
    [InlineData(100f, 0f, 0f)]
    [InlineData(1200f, 800f, 195f)]
    public void A_flyer_is_set_down_with_its_feet_a_little_over_the_ground_and_never_raised(float eyeZ, float groundZ, float descent)
    {
        Assert.Equal(descent, FlightRules.FindDescent(eyeZ, groundZ));
    }

    [Fact]
    public void A_catalogue_line_says_when_a_piece_is_walked_through_or_brings_a_light()
    {
        var catalogue = new PieceCatalogue(PieceCatalogue.Parse(
            "StoneWall01\t/Game/A.A\nWheatPlant\t/Game/W.W\twalk\nfire.campfire\t/Game/F.F\twalk\tlight=255,150,60,900\n"));

        Assert.True(catalogue.TryFind("StoneWall01", out var wall));
        Assert.True(wall.Collides);
        Assert.Null(wall.Light);
        Assert.True(catalogue.TryFind("wheatplant", out var wheat));
        Assert.False(wheat.Collides);
        Assert.True(catalogue.TryFind("fire.campfire", out var fire));
        Assert.False(fire.Collides);
        Assert.Equal(new PieceLight(255, 150, 60, 900f), fire.Light);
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
    public void The_shipped_catalogue_stands_lights_as_their_forms_and_has_the_fires()
    {
        var catalogue = PieceCatalogue.LoadShipped();

        Assert.True(catalogue.TryFind("fire.campfire", out var fire));
        Assert.StartsWith("/Game/Art/FX/Environment/NS_", fire.Asset);
        Assert.NotNull(fire.Light);
        Assert.False(fire.Collides);
        // No form of the game's has a dot in its editor id: the catalogue's own pieces alone do
        Assert.All(catalogue.Keys.Where(key => key.Contains('.')), key => Assert.True(key.StartsWith("fire.") || key.StartsWith("kit."), key));
        // The parts of the game's town houses are bare meshes of its architecture
        Assert.True(catalogue.TryFind("kit.brumahouselower01_wall_a", out var wall));
        Assert.StartsWith("/Game/Art/Environment/Architecture/bruma/", wall.Asset);
        Assert.EndsWith(".SM_brumahouselower01_Wall_A", wall.Asset);
        Assert.True(wall.Collides);
        Assert.True(catalogue.Keys.Count(key => catalogue.TryFindAsset(key, out var asset) && asset.StartsWith("/Game/Forms/worldobjects/light/")) >= 30);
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
}
