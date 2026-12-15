using System.Numerics;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Tests.Fakes;
using OblivionMP.SDK;

namespace CyrodiilCreative.Tests.Islands;

public sealed class IslandModelTests
{
    private const long IslandId = 7;
    private const int MostPieces = 2_000;
    private const string Wall = "StoneWall01";
    private const string WallAsset = "/Game/Forms/worldobjects/static/StoneWall01.StoneWall01";
    private const string Chair = "Chair01";
    private const string ChairAsset = "/Game/Forms/worldobjects/furniture/Chair01.Chair01";
    private const string Wheat = "WheatPlant";
    private const string WheatAsset = "/Game/Forms/worldobjects/flora/WheatPlant.WheatPlant";
    private const string Fire = "fire.campfire";
    private const string FireAsset = "/Game/Art/FX/Environment/NS_Static_Campfire_01.NS_Static_Campfire_01";
    private const string Shrub = "ShrubBoxwood";
    private const string ShrubAsset = "/Game/Art/Foliage/Plants/SM_shrubboxwood.SM_shrubboxwood";

    private static readonly IslandFrame Frame = new(new Vector3(-294_400f, 68_200f, 250f), new IslandShape(12_800f, 12_800f, 1_600f));

    private readonly FakeLocalProps _props = new();

    private readonly RecordingLink _link = new();

    private readonly FakeLocalSky _sky = new();

    private readonly IslandModel _model;

    public IslandModelTests()
    {
        var catalogue = new PieceCatalogue([
            new PieceEntry(Wall, WallAsset),
            new PieceEntry(Chair, ChairAsset),
            new PieceEntry(Wheat, WheatAsset, Collides: false),
            new PieceEntry(Fire, FireAsset, Collides: false, Light: new PieceLight(255, 150, 60, 900f)),
            new PieceEntry(Shrub, ShrubAsset, Hittable: false),
        ]);
        _model = new IslandModel(_props, catalogue, new PieceMeasures(_props, catalogue), _link, _sky);
    }

    private static PieceSpot At(float x, float yaw = 0f, float scale = 1f) => new(new Vector3(x, 0f, 0f), new Vector3(0f, yaw, 0f), scale);

    // The server sends the island whole.
    private static Arriving Piece(long id, string key, PieceSpot spot) => new(id, key, spot);

    private void Arrive(params Arriving[] pieces)
    {
        _model.Begin(IslandId, Frame, MostPieces, IslandRole.Owner, mayBuild: true);
        _model.AddArriving(IslandId, pieces.Select(piece => piece.Id).ToArray(), pieces.Select(piece => piece.Key).ToArray(),
            pieces.Select(piece => piece.Spot).ToArray());
        _model.End(IslandId);
    }

    // The old slab stays under whoever stands on it until the new one has its collision.
    [Fact]
    public void Another_size_lays_another_slab_under_the_pieces_and_the_old_one_goes_once_it_stands()
    {
        Arrive(Piece(1, Wall, At(100f)));
        _model.SetGround(IslandId, "snow");
        var larger = new IslandFrame(Frame.Origin, IslandSizes.Of(Frame.Shape, "large"));
        _props.SolidsStand = false;

        _model.SetSize(IslandId, "large", larger);
        _model.SettleSlab();

        Assert.Equal([Frame.Shape.SlabScale, larger.Shape.SlabScale], _props.StandingAs(IslandShape.SlabAsset).Select(slab => slab.Scale));
        Assert.Equal(larger, _model.Frame);

        _props.SolidsStand = true;
        _model.SettleSlab();

        var slab = Assert.Single(_props.StandingAs(IslandShape.SlabAsset));
        Assert.Equal(larger.Shape.SlabScale, slab.Scale);
        Assert.Equal(larger.ToWorld(larger.Shape.SlabCenter), slab.Position);
        // Its top is where the old one's was, and it is laid with the island's ground
        Assert.Equal(Frame.Origin.Z, slab.Position.Z + larger.Shape.HalfSide, precision: 1);
        Assert.Single(_props.Surfaces);
        Assert.Single(_props.StandingAs(WallAsset));

        _model.Clear();
        Assert.Empty(_props.Standing);
    }

    [Fact]
    public void Changed_again_before_the_new_slab_stands_the_one_people_stand_on_is_the_one_that_stays()
    {
        Arrive();
        _props.SolidsStand = false;

        _model.SetSize(IslandId, "large", new IslandFrame(Frame.Origin, IslandSizes.Of(Frame.Shape, "large")));
        _model.SetSize(IslandId, "small", new IslandFrame(Frame.Origin, IslandSizes.Of(Frame.Shape, "small")));
        _model.SettleSlab();
        Assert.Equal([128f, 64f], _props.StandingAs(IslandShape.SlabAsset).Select(slab => slab.Scale));

        _props.SolidsStand = true;
        _model.SettleSlab();
        Assert.Equal(64f, Assert.Single(_props.StandingAs(IslandShape.SlabAsset)).Scale);
    }

    [Fact]
    public void Every_size_says_how_many_pieces_would_stand_outside_of_it_as_they_come_and_go()
    {
        Arrive(Piece(1, Wall, At(100f)), Piece(2, Wall, At(5_000f)), Piece(3, Wall, At(7_900f)));

        Assert.Equal([new IslandSizeRoom("small", 6_400f, 2), new IslandSizeRoom(IslandSizes.Usual, 12_800f, 0), new IslandSizeRoom("large", 19_200f, 0)], _model.Sizes);

        _model.OnRemoved(IslandId, tag: 0, [2, 3]);
        Assert.Equal(0, _model.Sizes[0].Outside);

        _model.SetSize(IslandId, "small", new IslandFrame(Frame.Origin, IslandSizes.Of(Frame.Shape, "small")));
        Assert.Equal([6_400f, 12_800f, 19_200f], _model.Sizes.Select(size => size.Side));
    }

    [Fact]
    public void A_new_piece_blocks_the_way_or_not_as_the_catalogue_says_of_its_kind()
    {
        Arrive();

        _model.Place(Wall, At(0f));
        _model.Place(Wheat, At(200f));

        var wall = _props.Standing.Single(prop => prop.Value.Asset == WallAsset).Key;
        var wheat = _props.Standing.Single(prop => prop.Value.Asset == WheatAsset).Key;
        Assert.True(_props.Collides[wall]);
        Assert.False(_props.Collides[wheat]);
        // The server is told, so every other game stands it the same way
        Assert.Equal([1f, 0f], _link.Placed.Select(sent => sent.Numbers[PieceWire.NumbersPerPiece - 1]));
    }

    [Fact]
    public void A_piece_stood_anew_when_it_stops_blocking_the_way()
    {
        Arrive(Piece(1, Wall, At(100f)));
        var before = _props.Placements;

        _model.OnMoved(IslandId, tag: 0, [1], [At(100f) with { Collides = false }]);

        var wall = _props.Standing.Single(prop => prop.Value.Asset == WallAsset).Key;
        Assert.False(_props.Collides[wall]);
        Assert.Equal(before + 1, _props.Placements);
    }

    [Fact]
    public void Pieces_moved_together_are_one_change_which_the_server_can_refuse_whole()
    {
        Arrive(Piece(1, Wall, At(100f)), Piece(2, Chair, At(500f)), Piece(3, Wall, At(900f)));

        // The third stands as asked already: it is left out
        Assert.True(_model.MoveMany([1, 2, 3], [At(150f), At(550f), At(900f)]));

        var sent = Assert.Single(_link.Moved);
        Assert.Equal([1L, 2L], sent.Ids);
        Assert.Equal(2 * PieceWire.NumbersPerPiece, sent.Numbers.Length);
        Assert.Contains(_props.StandingAs(WallAsset), wall => wall.Position == Frame.Origin + new Vector3(150f, 0f, 0f));

        Assert.True(_model.OnRefused(sent.Tag));
        Assert.Contains(_props.StandingAs(WallAsset), wall => wall.Position == Frame.Origin + new Vector3(100f, 0f, 0f));
        Assert.Equal(Frame.Origin + new Vector3(500f, 0f, 0f), Assert.Single(_props.StandingAs(ChairAsset)).Position);
        Assert.False(_model.MoveMany([1], [At(100f)]));
    }

    [Fact]
    public void Copies_stood_together_take_the_servers_ids_and_say_so()
    {
        Arrive(Piece(1, Wall, At(100f)));
        var renamed = new List<DraftRename>();
        _model.Renamed += (was, now) => renamed.Add(new DraftRename(was, now));

        var copies = _model.PlaceMany([Wall, Wheat], [At(300f), At(400f) with { Collides = false }]);

        Assert.Equal(2, copies.Count);
        Assert.All(copies, id => Assert.True(id < 0));
        var sent = Assert.Single(_link.Placed);
        Assert.Equal([Wall, Wheat], sent.Keys);

        _model.OnPlaced(IslandId, sent.Tag, [10, 11], [Wall, Wheat], [At(300f), At(400f) with { Collides = false }]);

        Assert.Equal([new DraftRename(copies[0], 10), new DraftRename(copies[1], 11)], renamed);
        Assert.True(_model.TryFind(10, out _));
        Assert.False(_model.TryFind(copies[0], out _));
        Assert.Empty(_model.PlaceMany(["NoSuchPiece"], [At(0f)]));
    }

    // The page's checklist ticks "Place a piece" on the builder's own placings: one a placing, whatever the server says of
    // it after, and none for a key with no asset.
    [Fact]
    public void Every_placing_of_the_builders_own_is_counted_once_whatever_becomes_of_it()
    {
        Arrive(Piece(1, Wall, At(100f)));

        _model.PlaceMany([Wall, Wheat], [At(300f), At(400f)]);
        _model.Place(Wall, At(500f));
        _model.PlaceMany(["NoSuchPiece"], [At(0f)]);
        _model.OnRefused(_link.Placed[^1].Tag);

        Assert.Equal(2, _model.Placings);
    }

    [Fact]
    public void Pieces_taken_away_together_come_back_together_when_the_server_refuses()
    {
        Arrive(Piece(1, Wall, At(100f)), Piece(2, Chair, At(500f)));

        Assert.True(_model.RemoveMany([1, 2, 99]));

        Assert.Equal(0, _model.Count);
        var sent = Assert.Single(_link.Removed);
        Assert.Equal([1L, 2L], sent.Ids);

        _model.OnRefused(sent.Tag);
        Assert.Equal(2, _model.Count);
        Assert.Single(_props.StandingAs(WallAsset));
        Assert.Single(_props.StandingAs(ChairAsset));
    }

    [Fact]
    public void A_piece_shown_elsewhere_for_a_drag_is_still_where_the_island_has_it()
    {
        Arrive(Piece(1, Wall, At(100f)));

        _model.Preview(1, At(700f, yaw: 30f));
        Assert.Equal(Frame.Origin + new Vector3(700f, 0f, 0f), Assert.Single(_props.StandingAs(WallAsset)).Position);
        Assert.True(_model.TryFind(1, out var piece));
        Assert.Equal(At(100f), piece.Spot);
        Assert.Empty(_link.Moved);

        _model.Unpreview(1);
        Assert.Equal(Frame.Origin + new Vector3(100f, 0f, 0f), Assert.Single(_props.StandingAs(WallAsset)).Position);
    }

    [Fact]
    public void A_piece_lifted_comes_down_and_stands_again_put_back_or_moved()
    {
        Arrive(Piece(1, Wall, At(100f)), Piece(2, Chair, At(500f)));

        Assert.True(_model.Lift(1));
        Assert.Empty(_props.StandingAs(WallAsset));
        Assert.Equal(2, _model.Count);

        _model.PutBack(1);
        Assert.Equal(Frame.Origin + new Vector3(100f, 0f, 0f), Assert.Single(_props.StandingAs(WallAsset)).Position);
        Assert.Empty(_link.Moved);

        Assert.True(_model.Lift(1));
        Assert.True(_model.Move(1, At(900f, yaw: 45f)));
        var wall = Assert.Single(_props.StandingAs(WallAsset));
        Assert.Equal(Frame.Origin + new Vector3(900f, 0f, 0f), wall.Position);
        Assert.Equal([1L], Assert.Single(_link.Moved).Ids);
    }

    [Fact]
    public void A_piece_the_server_has_not_named_yet_cannot_be_lifted()
    {
        Arrive();
        var own = _model.Place(Wall, At(0f));

        Assert.False(_model.Lift(own!.Value));
        Assert.Single(_props.StandingAs(WallAsset));
    }

    [Fact]
    public void A_piece_walked_through_is_found_by_the_line_through_its_box_as_it_is_turned()
    {
        _props.Bounds[WheatAsset] = new(new Vector3(-100f, -10f, 0f), new Vector3(100f, 10f, 150f));
        Arrive(Piece(1, Wheat, At(1000f, yaw: 90f) with { Collides = false }), Piece(2, Wall, At(2000f)));
        var eye = Frame.Origin + new Vector3(0f, 0f, 50f);

        // Turned a quarter, the box is 20 deep along the line and 200 wide across it.
        Assert.True(_model.TryFindOnLine(eye, Vector3.UnitX, 8000f, out var found));
        Assert.Equal(1, found.Id);
        Assert.True(_model.TryFindOnLine(eye + new Vector3(0f, 90f, 0f), Vector3.UnitX, 8000f, out _));
        Assert.False(_model.TryFindOnLine(eye + new Vector3(0f, 110f, 0f), Vector3.UnitX, 8000f, out _));
        Assert.False(_model.TryFindOnLine(eye, Vector3.UnitX, 980f, out _));
        Assert.False(_model.TryFindOnLine(eye + new Vector3(0f, 0f, 200f), Vector3.UnitX, 8000f, out _));
    }

    [Fact]
    public void A_mesh_is_measured_once_whatever_its_size()
    {
        _props.Bounds[WheatAsset] = new(new Vector3(-100f, -10f, 0f), new Vector3(100f, 10f, 150f));
        Arrive(Piece(1, Wheat, At(1000f) with { Collides = false }), Piece(2, Wheat, At(3000f, scale: 2f) with { Collides = false }));
        var eye = Frame.Origin + new Vector3(0f, 0f, 50f);

        _model.TryFindOnLine(eye, Vector3.UnitX, 8000f, out _);
        _model.TryFindOnLine(eye, Vector3.UnitX, 8000f, out _);

        Assert.Equal(1, _props.Measurements);
    }

    [Fact]
    public void A_fire_is_found_by_the_line_that_passes_near_its_flames()
    {
        Arrive(Piece(1, Fire, At(1000f) with { Collides = false }), Piece(2, Fire, At(3000f) with { Collides = false }), Piece(3, Wall, At(2000f)));
        var eye = Frame.Origin + new Vector3(0f, 0f, 30f);

        Assert.True(_model.TryFindOnLine(eye, Vector3.UnitX, 8000f, out var first));
        Assert.Equal(1, first.Id);
        // Nothing nearer than the first fire, and nothing off the line
        Assert.False(_model.TryFindOnLine(eye, Vector3.UnitX, 900f, out _));
        Assert.False(_model.TryFindOnLine(eye, Vector3.UnitY, 8000f, out _));
        Assert.False(_model.TryFindOnLine(eye + new Vector3(0f, 200f, 0f), Vector3.UnitX, 8000f, out _));
    }

    [Fact]
    public void A_piece_whose_mesh_the_games_line_cannot_hit_is_found_by_its_box_though_it_blocks_the_way()
    {
        var box = new PropBounds(new Vector3(-100f, -100f, 0f), new Vector3(100f, 100f, 150f));
        _props.Bounds[ShrubAsset] = box;
        _props.Bounds[WallAsset] = box;
        Arrive(Piece(1, Shrub, At(1000f)), Piece(2, Wall, At(3000f)));
        var eye = Frame.Origin + new Vector3(0f, 0f, 50f);

        Assert.True(_props.Collides[_props.Standing.Single(prop => prop.Value.Asset == ShrubAsset).Key]);
        Assert.True(_model.TryFindOnLine(eye, Vector3.UnitX, 8000f, out var found));
        Assert.Equal(1, found.Id);
        // A wall is the game's line's to find: its box is not looked at, or the line through an arch would find the arch
        Assert.False(_model.TryFindOnLine(eye + new Vector3(2000f, 0f, 0f), Vector3.UnitX, 8000f, out _));
    }

    [Fact]
    public void The_crosshair_finds_a_shrub_before_what_the_games_line_hit_and_not_behind_it()
    {
        _props.Bounds[ShrubAsset] = new(new Vector3(-100f, -100f, 0f), new Vector3(100f, 100f, 150f));
        Arrive(Piece(1, Shrub, At(1000f)), Piece(2, Wall, At(3000f)));
        var wall = _props.Standing.Single(prop => prop.Value.Asset == WallAsset).Key;
        var eye = Frame.Origin + new Vector3(0f, 0f, 50f);
        ScreenTrace Trace(Vector3 from, ScreenHit hit, float at, LocalPropHandle prop = default) =>
            new(from, Vector3.UnitX, hit, from + Vector3.UnitX * at, -Vector3.UnitX, prop, 0);

        // The game's line passes through the shrub and hits the wall behind it
        Assert.True(_model.TryFindAimed(Trace(eye, ScreenHit.LocalProp, 2900f, wall), 8000f, out var aimed));
        Assert.Equal(1, aimed.Id);
        Assert.True(_model.TryFindAimed(Trace(eye, ScreenHit.Nothing, 0f), 8000f, out aimed));
        Assert.Equal(1, aimed.Id);
        // Something nearer than the shrub hides it, and a line beside it finds the wall
        Assert.False(_model.TryFindAimed(Trace(eye, ScreenHit.World, 500f), 8000f, out _));
        Assert.True(_model.TryFindAimed(Trace(eye + new Vector3(0f, 200f, 0f), ScreenHit.LocalProp, 2900f, wall), 8000f, out aimed));
        Assert.Equal(2, aimed.Id);
    }

    // A candelabra: a pole 36 cm wide. The game's line misses it and hits the slab behind, or nothing.
    [Fact]
    public void The_crosshair_close_beside_a_slim_piece_finds_it_and_farther_off_or_behind_what_was_hit_does_not()
    {
        _props.Bounds[ChairAsset] = new(new Vector3(-18f, -18f, 0f), new Vector3(18f, 18f, 106f));
        Arrive(Piece(1, Chair, At(1000f)));
        var eye = Frame.Origin + new Vector3(0f, 0f, 50f);
        ScreenTrace Trace(Vector3 from, ScreenHit hit, float at) => new(from, Vector3.UnitX, hit, from + Vector3.UnitX * at, -Vector3.UnitX, default, 0);

        // 2 degrees at 10 m is 35 cm of room beside the box, which ends 18 cm from its middle
        Assert.True(_model.TryFindAimed(Trace(eye + new Vector3(0f, 40f, 0f), ScreenHit.Nothing, 0f), 8000f, out var aimed));
        Assert.Equal(1, aimed.Id);
        Assert.True(_model.TryFindAimed(Trace(eye + new Vector3(0f, -40f, 0f), ScreenHit.World, 3000f), 8000f, out _));
        Assert.False(_model.TryFindAimed(Trace(eye + new Vector3(0f, 70f, 0f), ScreenHit.Nothing, 0f), 8000f, out _));

        // From far off the room beside a piece is 60 cm at the most, not the metres two degrees would be
        var far = eye + new Vector3(-6000f, 0f, 0f);
        Assert.True(_model.TryFindAimed(Trace(far + new Vector3(0f, 70f, 0f), ScreenHit.Nothing, 0f), 8000f, out _));
        Assert.False(_model.TryFindAimed(Trace(far + new Vector3(0f, 90f, 0f), ScreenHit.Nothing, 0f), 8000f, out _));

        // What the line hit before it came to the piece hides it, and so does the reach
        Assert.False(_model.TryFindAimed(Trace(eye + new Vector3(0f, 40f, 0f), ScreenHit.World, 600f), 8000f, out _));
        Assert.False(_model.TryFindAimed(Trace(eye + new Vector3(0f, 40f, 0f), ScreenHit.Nothing, 0f), 900f, out _));
    }

    [Fact]
    public void A_line_through_a_pieces_box_that_hit_no_mesh_finds_it_before_one_it_only_passes_by_and_never_from_inside()
    {
        // A doorway: the box is as wide as the wall, the line goes through the opening
        _props.Bounds[WallAsset] = new(new Vector3(-20f, -200f, 0f), new Vector3(20f, 200f, 300f));
        _props.Bounds[ChairAsset] = new(new Vector3(-18f, -18f, 0f), new Vector3(18f, 18f, 106f));
        Arrive(Piece(1, Chair, At(500f) with { Position = new Vector3(500f, 45f, 0f) }), Piece(2, Wall, At(1000f)));
        var eye = Frame.Origin + new Vector3(0f, 0f, 50f);
        ScreenTrace Trace(Vector3 from, ScreenHit hit, float at) => new(from, Vector3.UnitX, hit, from + Vector3.UnitX * at, -Vector3.UnitX, default, 0);

        // The chair is nearer and only passed by, the doorway's box is passed through: the doorway
        Assert.True(_model.TryFindAimed(Trace(eye, ScreenHit.Nothing, 0f), 8000f, out var aimed));
        Assert.Equal(2, aimed.Id);

        // From inside the doorway's box it is not found, and the chair behind the eye is not either
        Assert.False(_model.TryFindAimed(Trace(eye + new Vector3(1000f, 0f, 0f), ScreenHit.Nothing, 0f), 8000f, out _));
    }

    [Fact]
    public void A_fire_brings_its_light_which_moves_and_goes_with_it()
    {
        Arrive(Piece(1, Fire, At(100f) with { Collides = false }));

        var light = Assert.Single(_props.Lights.Values);
        Assert.Equal(Frame.Origin + new Vector3(100f, 0f, 40f), light.Position);
        Assert.Equal(255, light.Red);
        Assert.Equal(150, light.Green);
        Assert.Equal(60, light.Blue);
        Assert.Equal(900f, light.Radius);

        _model.OnMoved(IslandId, tag: 0, [1], [At(300f) with { Collides = false }]);
        Assert.Equal(Frame.Origin + new Vector3(300f, 0f, 40f), Assert.Single(_props.Lights.Values).Position);

        _model.OnRemoved(IslandId, tag: 0, [1]);
        Assert.Empty(_props.Lights);
        Assert.Empty(_props.StandingAs(FireAsset));
    }

    [Fact]
    public void The_island_arrives_as_a_slab_and_its_pieces_stood_in_the_world()
    {
        Arrive(Piece(1, Wall, At(100f, yaw: 90f, scale: 2f)));

        var slab = Assert.Single(_props.StandingAs(IslandShape.SlabAsset));
        Assert.Equal(Frame.Origin + new Vector3(0f, 0f, -6_400f), slab.Position);
        Assert.Equal(128f, slab.Scale);

        var wall = Assert.Single(_props.StandingAs(WallAsset));
        Assert.Equal(Frame.Origin + new Vector3(100f, 0f, 0f), wall.Position);
        Assert.Equal(new Vector3(0f, 90f, 0f), wall.Rotation);
        Assert.Equal(2f, wall.Scale);
        Assert.True(_model.IsComplete);
        Assert.True(_model.MayBuild);
    }

    [Fact]
    public void The_slab_is_laid_with_the_islands_ground_and_plain_again_without_one()
    {
        Arrive();
        var slab = _props.Standing.Single(prop => prop.Value.Asset == IslandShape.SlabAsset).Key;
        Assert.Empty(_props.Surfaces);

        _model.SetGround(IslandId, "snow");

        var surface = _props.Surfaces[slab];
        Assert.Equal(IslandGrounds.Parent, surface.Material);
        Assert.Contains(surface.Textures, texture => texture.Texture.EndsWith("T_ChunkySnow_NNRD.T_ChunkySnow_NNRD") && texture.Layer == 0);
        Assert.Equal("/Game/Art/landscape/PM_Landscape_Snow.PM_Landscape_Snow", surface.PhysicalMaterial);

        // Another island's ground, and a key this build does not know, which is the plain slab
        _model.SetGround(IslandId + 1, "grass");
        Assert.Same(surface, _props.Surfaces[slab]);
        _model.SetGround(IslandId, "marble");
        Assert.Empty(_props.Surfaces);
        Assert.Equal(IslandGrounds.Plain, _model.Ground);
    }

    [Fact]
    public void The_games_sky_is_shown_as_far_ahead_of_the_clock_as_the_island_says()
    {
        Arrive();
        Assert.Equal(0f, _sky.Shift);

        _model.SetHourShift(IslandId, 5.5f);

        Assert.Equal(5.5f, _sky.Shift);
        Assert.Equal(5.5f, _model.HourShift);

        // Another island's shift, and the same one said again
        _model.SetHourShift(IslandId + 1, 9f);
        _model.SetHourShift(IslandId, 5.5f);
        Assert.Equal(5.5f, _sky.Shift);
        Assert.Equal(1, _sky.Sets);

        _model.SetHourShift(IslandId, IslandHours.NoShift);

        Assert.Equal(0f, _sky.Shift);
        Assert.Equal(IslandHours.NoShift, _model.HourShift);
    }

    [Theory]
    [InlineData(24f)]
    [InlineData(-3f)]
    [InlineData(float.NaN)]
    public void What_is_no_shift_is_the_worlds_own_time(float shift)
    {
        Arrive();
        _model.SetHourShift(IslandId, 7f);

        _model.SetHourShift(IslandId, shift);

        Assert.Equal(0f, _sky.Shift);
        Assert.Equal(IslandHours.NoShift, _model.HourShift);
    }

    [Fact]
    public void The_games_sky_is_given_back_with_the_island_it_was_shifted_for()
    {
        Arrive();
        _model.SetHourShift(IslandId, 14f);
        Assert.Equal(14f, _sky.Shift);

        _model.Clear();

        Assert.Equal(0f, _sky.Shift);
        Assert.Equal(IslandHours.NoShift, _model.HourShift);

        // An island with the world's time sets nothing: another mod's shift is not this one's to end
        var sets = _sky.Sets;
        _model.Clear();
        Assert.Equal(sets, _sky.Sets);
    }

    [Fact]
    public void A_ground_is_laid_once_and_kept_through_a_load()
    {
        Arrive();
        _model.SetGround(IslandId, "sand");
        var surface = Assert.Single(_props.Surfaces).Value;

        // The game asks again after a load: the same island, the same ground
        Arrive();
        _model.SetGround(IslandId, "sand");

        Assert.Same(surface, Assert.Single(_props.Surfaces).Value);
    }

    [Fact]
    public void After_a_load_what_still_stands_is_left_alone_and_only_the_difference_changes()
    {
        Arrive(Piece(1, Wall, At(0f)), Piece(2, Wall, At(100f)), Piece(3, Chair, At(200f)));
        var placedBefore = _props.Placements;

        // Piece 2 moved and piece 3 went while the game was loading; piece 4 is new
        Arrive(Piece(1, Wall, At(0f)), Piece(2, Wall, At(150f)), Piece(4, Chair, At(400f)));

        Assert.Equal(placedBefore + 1, _props.Placements);
        Assert.Equal([Frame.Origin + new Vector3(0f, 0f, 0f), Frame.Origin + new Vector3(150f, 0f, 0f)],
            _props.StandingAs(WallAsset).Select(prop => prop.Position).OrderBy(position => position.X));
        Assert.Equal(Frame.Origin + new Vector3(400f, 0f, 0f), Assert.Single(_props.StandingAs(ChairAsset)).Position);
        Assert.Single(_props.StandingAs(IslandShape.SlabAsset));
    }

    [Fact]
    public void An_island_somewhere_else_in_the_world_is_stood_anew()
    {
        Arrive(Piece(1, Wall, At(0f)));
        var elsewhere = Frame with { Origin = Frame.Origin + new Vector3(-25_000f, 0f, 0f) };

        _model.Begin(IslandId, elsewhere, MostPieces, IslandRole.Owner, mayBuild: true);
        _model.AddArriving(IslandId, [1], [Wall], [At(0f)]);
        _model.End(IslandId);

        Assert.Equal(elsewhere.Origin, Assert.Single(_props.StandingAs(WallAsset)).Position);
        Assert.Equal(elsewhere.Origin + new Vector3(0f, 0f, -6_400f), Assert.Single(_props.StandingAs(IslandShape.SlabAsset)).Position);
    }

    [Fact]
    public void A_piece_the_builder_places_stands_at_once_and_takes_the_servers_id_when_it_answers()
    {
        Arrive();

        var own = _model.Place(Wall, At(300f));

        Assert.NotNull(own);
        Assert.True(own < 0);
        Assert.Single(_props.StandingAs(WallAsset));
        var asked = Assert.Single(_link.Placed);
        Assert.Equal([Wall], asked.Keys);

        _model.OnPlaced(IslandId, asked.Tag, [42], [Wall], [At(300f)]);

        Assert.False(_model.TryFind(own.Value, out _));
        Assert.True(_model.TryFind(42, out var named));
        // The mesh that stood ahead of the answer is the one that stands: nothing was stood twice
        Assert.Single(_props.StandingAs(WallAsset));
        Assert.True(_model.TryFind(named.Handle!.Value, out var byHandle));
        Assert.Equal(42, byHandle.Id);
        Assert.Equal(1, _model.Count);
    }

    [Fact]
    public void A_placed_piece_stands_as_the_server_says_where_the_two_differ()
    {
        Arrive();
        _model.Place(Wall, At(300f, yaw: 450f));

        _model.OnPlaced(IslandId, _link.Placed.Single().Tag, [42], [Wall], [At(300f, yaw: 90f)]);

        Assert.Equal(new Vector3(0f, 90f, 0f), Assert.Single(_props.StandingAs(WallAsset)).Rotation);
    }

    [Fact]
    public void A_placement_the_server_refuses_is_taken_back()
    {
        Arrive();
        _model.Place(Wall, At(300f));

        Assert.True(_model.OnRefused(_link.Placed.Single().Tag));

        Assert.Empty(_props.StandingAs(WallAsset));
        Assert.Equal(0, _model.Count);
    }

    [Fact]
    public void A_piece_removed_before_the_server_named_it_is_removed_as_soon_as_it_has()
    {
        Arrive();
        var own = _model.Place(Wall, At(300f))!.Value;

        Assert.True(_model.Remove(own));
        Assert.Empty(_props.StandingAs(WallAsset));
        Assert.Empty(_link.Removed);

        _model.OnPlaced(IslandId, _link.Placed.Single().Tag, [42], [Wall], [At(300f)]);

        Assert.Equal([42], Assert.Single(_link.Removed).Ids);
        Assert.Empty(_props.StandingAs(WallAsset));
        Assert.Equal(0, _model.Count);
    }

    [Fact]
    public void A_piece_moved_before_the_server_named_it_is_moved_there_as_soon_as_it_has()
    {
        Arrive();
        var own = _model.Place(Wall, At(300f))!.Value;

        Assert.True(_model.Move(own, At(500f)));
        Assert.Equal(Frame.Origin + new Vector3(500f, 0f, 0f), Assert.Single(_props.StandingAs(WallAsset)).Position);
        Assert.Empty(_link.Moved);

        _model.OnPlaced(IslandId, _link.Placed.Single().Tag, [42], [Wall], [At(300f)]);

        Assert.Equal([42], Assert.Single(_link.Moved).Ids);
        Assert.Equal(Frame.Origin + new Vector3(500f, 0f, 0f), Assert.Single(_props.StandingAs(WallAsset)).Position);
    }

    [Fact]
    public void The_answer_to_an_older_move_does_not_undo_a_newer_one()
    {
        Arrive(Piece(1, Wall, At(0f)));
        _model.Move(1, At(100f));
        _model.Move(1, At(200f));
        var position = () => Assert.Single(_props.StandingAs(WallAsset)).Position;

        _model.OnMoved(IslandId, _link.Moved[0].Tag, [1], [At(100f)]);
        Assert.Equal(Frame.Origin + new Vector3(200f, 0f, 0f), position());

        // The newer move is refused: the piece is where the server has it, not where it began.
        _model.OnRefused(_link.Moved[1].Tag);
        Assert.Equal(Frame.Origin + new Vector3(100f, 0f, 0f), position());
    }

    [Fact]
    public void A_listener_finds_a_renamed_piece_under_its_new_id()
    {
        Arrive();
        var own = _model.Place(Wall, At(300f))!.Value;
        var found = false;
        _model.Renamed += (_, now) => found = _model.TryFind(now, out var piece) && piece.Handle is not null;

        _model.OnPlaced(IslandId, _link.Placed.Single().Tag, [42], [Wall], [At(300f)]);

        Assert.True(found);
        Assert.False(_model.TryFind(own, out _));
    }

    [Fact]
    public void A_removal_shows_at_once_and_a_refused_one_stands_the_piece_again()
    {
        Arrive(Piece(1, Wall, At(0f, yaw: 30f, scale: 1.5f)));

        Assert.True(_model.Remove(1));
        Assert.Empty(_props.StandingAs(WallAsset));
        var asked = Assert.Single(_link.Removed);

        Assert.True(_model.OnRefused(asked.Tag));

        var back = Assert.Single(_props.StandingAs(WallAsset));
        Assert.Equal(new Vector3(0f, 30f, 0f), back.Rotation);
        Assert.Equal(1.5f, back.Scale);
        Assert.True(_model.TryFind(1, out _));
    }

    [Fact]
    public void A_removal_the_server_made_cannot_be_taken_back_by_a_late_refusal()
    {
        Arrive(Piece(1, Wall, At(0f)));
        _model.Remove(1);
        var tag = _link.Removed.Single().Tag;

        _model.OnRemoved(IslandId, tag, [1]);

        Assert.False(_model.OnRefused(tag));
        Assert.Empty(_props.StandingAs(WallAsset));
    }

    [Fact]
    public void A_move_keeps_the_mesh_and_a_new_size_stands_it_anew()
    {
        Arrive(Piece(1, Wall, At(0f)));
        var placedBefore = _props.Placements;

        Assert.True(_model.Move(1, At(500f, yaw: 45f)));
        Assert.Equal(placedBefore, _props.Placements);
        Assert.Equal(Frame.Origin + new Vector3(500f, 0f, 0f), Assert.Single(_props.StandingAs(WallAsset)).Position);

        Assert.True(_model.Move(1, At(500f, yaw: 45f, scale: 3f)));
        Assert.Equal(placedBefore + 1, _props.Placements);
        Assert.Equal(3f, Assert.Single(_props.StandingAs(WallAsset)).Scale);
        Assert.Equal(2, _link.Moved.Count);
    }

    [Fact]
    public void A_refused_move_puts_the_piece_back_where_it_stood()
    {
        Arrive(Piece(1, Wall, At(0f)));
        _model.Move(1, At(500f));

        Assert.True(_model.OnRefused(_link.Moved.Single().Tag));

        Assert.Equal(Frame.Origin, Assert.Single(_props.StandingAs(WallAsset)).Position);
    }

    [Fact]
    public void What_others_change_on_the_island_shows_here()
    {
        Arrive(Piece(1, Wall, At(0f)));

        _model.OnPlaced(IslandId, tag: 0, [2], [Chair], [At(100f)]);
        _model.OnMoved(IslandId, tag: 0, [1], [At(900f)]);
        Assert.Single(_props.StandingAs(ChairAsset));
        Assert.Equal(Frame.Origin + new Vector3(900f, 0f, 0f), Assert.Single(_props.StandingAs(WallAsset)).Position);

        _model.OnRemoved(IslandId, tag: 0, [1, 2]);
        Assert.Empty(_props.StandingAs(WallAsset));
        Assert.Empty(_props.StandingAs(ChairAsset));
    }

    [Fact]
    public void A_change_of_another_island_is_not_shown()
    {
        Arrive();

        _model.OnPlaced(IslandId + 1, tag: 0, [2], [Chair], [At(100f)]);

        Assert.Empty(_props.StandingAs(ChairAsset));
    }

    [Fact]
    public void A_piece_the_catalogue_does_not_list_is_not_placed_and_one_that_arrives_stands_as_nothing()
    {
        Arrive(Piece(1, "GoneFromTheCatalogue", At(0f)));

        Assert.Null(_model.Place("NoSuchThing", At(0f)));
        Assert.Empty(_link.Placed);
        // The island still counts it: the server holds it, and a later catalogue may know it again
        Assert.Equal(1, _model.Count);
        Assert.Single(_props.Standing);
    }

    [Fact]
    public void The_ground_stands_once_the_game_gives_the_slab_its_collision()
    {
        _props.SolidsStand = false;
        Arrive();
        Assert.False(_model.GroundStands);

        _props.SolidsStand = true;

        Assert.True(_model.GroundStands);
    }

    // Anywhere but from scratch the game's own land is the island's ground: no slab is stood, nothing is laid on one,
    // and the ground stands once the game has the landscape under the island's origin.
    [Fact]
    public void An_island_at_a_location_has_no_slab_and_its_ground_is_the_games_own_land()
    {
        Assert.True(IslandLocations.TryFind("kvatch", out var kvatch));
        var there = Frame with { Origin = kvatch.Spot };

        _model.Begin(IslandId, there, MostPieces, IslandRole.Owner, mayBuild: true, kvatch.Key);
        _model.AddArriving(IslandId, [1], [Wall], [At(100f)]);
        _model.End(IslandId);
        _model.SetGround(IslandId, "snow");

        Assert.Equal("kvatch", _model.Location);
        Assert.Empty(_props.StandingAs(IslandShape.SlabAsset));
        Assert.Empty(_props.Surfaces);
        Assert.Equal(kvatch.Spot + new Vector3(100f, 0f, 0f), Assert.Single(_props.StandingAs(WallAsset)).Position);
        Assert.False(_model.GroundStands);

        _props.Land = kvatch.Spot.Z - 40f;
        Assert.True(_model.GroundStands);

        // Land further under the island than a flyer's landing looks is none to walk on
        _props.Land = kvatch.Spot.Z - 40_000f;
        Assert.False(_model.GroundStands);

        // A spot under the land (a map marker's height is its own) has its ground over it, and not from any height
        _props.Land = kvatch.Spot.Z + IslandLocations.ArrivalLift + 1f;
        Assert.True(_model.GroundStands);
        _props.Land = kvatch.Spot.Z + IslandModel.LandLookHeight + 1f;
        Assert.False(_model.GroundStands);
    }

    // One held at a location's spot that lies under the land is told where the land is, to be brought up onto it. Not
    // away from the spot, where one is under the land by choice, not over the land, and never on a slab.
    [Fact]
    public void The_land_over_a_buried_spot_is_found_for_one_who_stands_at_the_spot()
    {
        Assert.True(IslandLocations.TryFind("kvatch", out var kvatch));
        _model.Begin(IslandId, Frame with { Origin = kvatch.Spot }, MostPieces, IslandRole.Owner, mayBuild: true, kvatch.Key);
        var held = kvatch.Spot + new Vector3(0f, 0f, IslandLocations.ArrivalLift);

        Assert.False(_model.TryFindLandOver(held, out _));

        _props.Land = kvatch.Spot.Z + 450f;
        Assert.True(_model.TryFindLandOver(held, out var land));
        Assert.Equal(kvatch.Spot.Z + 450f, land);
        // Fallen further under it before the server held them
        Assert.True(_model.TryFindLandOver(held - new Vector3(50f, -50f, 900f), out _));
        Assert.False(_model.TryFindLandOver(held + new Vector3(IslandModel.SpotReach + 1f, 0f, 0f), out _));
        Assert.False(_model.TryFindLandOver(held + new Vector3(0f, -IslandModel.SpotReach - 1f, 0f), out _));

        _props.Land = kvatch.Spot.Z + 20f;
        Assert.False(_model.TryFindLandOver(held, out _));

        Arrive();
        _props.Land = Frame.Origin.Z + 450f;
        Assert.False(_model.TryFindLandOver(Frame.Origin, out _));
    }

    [Fact]
    public void An_island_moved_to_a_location_and_back_is_stood_anew_there_with_its_slab_only_from_scratch()
    {
        Arrive(Piece(1, Wall, At(100f)));
        Assert.True(IslandLocations.TryFind("bruma", out var bruma));

        _model.Begin(IslandId, Frame with { Origin = bruma.Spot }, MostPieces, IslandRole.Owner, mayBuild: true, bruma.Key);
        _model.AddArriving(IslandId, [1], [Wall], [At(100f)]);
        _model.End(IslandId);

        Assert.Empty(_props.StandingAs(IslandShape.SlabAsset));
        Assert.Equal(bruma.Spot + new Vector3(100f, 0f, 0f), Assert.Single(_props.StandingAs(WallAsset)).Position);

        Arrive(Piece(1, Wall, At(100f)));

        Assert.Equal(IslandLocations.Scratch, _model.Location);
        Assert.Single(_props.StandingAs(IslandShape.SlabAsset));
        Assert.Equal(Frame.Origin + new Vector3(100f, 0f, 0f), Assert.Single(_props.StandingAs(WallAsset)).Position);
        Assert.True(_model.GroundStands);
    }

    [Fact]
    public void Leaving_takes_everything_down()
    {
        Arrive(Piece(1, Wall, At(0f)));
        _model.Place(Chair, At(100f));

        _model.Clear();

        Assert.Empty(_props.Standing);
        Assert.Equal(0, _model.Count);
        Assert.Null(_model.Frame);
    }

    // -- rising after a load --------------------------------------------------------------------------------------------

    [Fact]
    public void The_island_rises_until_every_piece_stands_and_building_waits_meanwhile()
    {
        Arrive(Piece(1, Wall, At(0f)), Piece(2, Chair, At(200f)), Piece(3, Wheat, At(400f)));
        var handles = _model.Pieces.OrderBy(piece => piece.Id).Select(piece => piece.Handle!.Value).ToList();
        _props.NotRisen.Add(handles[0]);
        _props.NotRisen.Add(handles[1]);

        _model.CheckRising(0f, pawnSettled: true);

        Assert.True(_model.IsRising);
        Assert.Equal(1, _model.Standing);

        _props.NotRisen.Remove(handles[0]);
        _model.CheckRising(0.25f, pawnSettled: true);

        Assert.True(_model.IsRising);
        Assert.Equal(2, _model.Standing);

        _props.NotRisen.Clear();
        _model.CheckRising(0.5f, pawnSettled: true);

        Assert.False(_model.IsRising);
        Assert.Equal(3, _model.Standing);
    }

    [Fact]
    public void A_piece_stood_while_the_island_rises_is_waited_for_too()
    {
        Arrive(Piece(1, Wall, At(0f)), Piece(2, Chair, At(200f)));
        _props.NotRisen.Add(_model.Pieces.Single(piece => piece.Id == 1).Handle!.Value);
        _model.CheckRising(0f, pawnSettled: true);

        _model.OnPlaced(IslandId, 0, [3], [Wall], [At(400f)]);
        _props.NotRisen.Add(_model.Pieces.Single(piece => piece.Id == 3).Handle!.Value);
        _props.NotRisen.Remove(_model.Pieces.Single(piece => piece.Id == 1).Handle!.Value);
        _model.CheckRising(0.25f, pawnSettled: true);

        Assert.True(_model.IsRising);
        Assert.Equal(2, _model.Standing);
    }

    // Before the pawn has settled the platform holds solid pieces, and one that stood before the load still says it
    // stands: no count is trusted until then.
    [Fact]
    public void The_island_rises_until_the_pawn_has_settled_however_many_pieces_say_they_stand()
    {
        Arrive(Piece(1, Wall, At(0f)));

        _model.CheckRising(0f, pawnSettled: false);
        _model.CheckRising(30f, pawnSettled: false);

        Assert.True(_model.IsRising);
        Assert.Equal(0, _model.Standing);

        _model.CheckRising(30.25f, pawnSettled: true);

        Assert.False(_model.IsRising);
    }

    [Fact]
    public void An_island_not_yet_arrived_rises_whatever_the_pawn()
    {
        _model.Begin(IslandId, Frame, MostPieces, IslandRole.Owner, mayBuild: true);

        _model.CheckRising(0f, pawnSettled: true);
        _model.CheckRising(60f, pawnSettled: true);

        Assert.True(_model.IsRising);

        _model.End(IslandId);
        _model.CheckRising(60.25f, pawnSettled: true);

        Assert.False(_model.IsRising);
    }

    // A piece whose asset names no mesh never stands: the island counts as risen once none has risen for a while.
    [Fact]
    public void A_piece_that_never_stands_holds_the_island_only_until_nothing_has_risen_for_a_while()
    {
        Arrive(Piece(1, Wall, At(0f)), Piece(2, Chair, At(200f)));
        _props.NotRisen.Add(_model.Pieces.Single(piece => piece.Id == 2).Handle!.Value);

        _model.CheckRising(10f, pawnSettled: true);
        _model.CheckRising(10f + IslandModel.RisingStallSeconds - 0.25f, pawnSettled: true);

        Assert.True(_model.IsRising);

        _model.CheckRising(10f + IslandModel.RisingStallSeconds, pawnSettled: true);

        Assert.False(_model.IsRising);
        Assert.Equal(1, _model.Standing);
    }

    // A backup brought back stands many pieces at once: building and walking wait for them as after a load.
    [Fact]
    public void A_backup_brought_back_makes_the_island_rise_until_what_it_stood_stands()
    {
        Arrive(Piece(1, Wall, At(0f)));
        _model.CheckRising(0f, pawnSettled: true);
        Assert.False(_model.IsRising);

        _model.OnPlaced(IslandId, 0, [2, 3], [Wall, Chair], [At(200f), At(400f)]);
        _props.NotRisen.Add(_model.Pieces.Single(piece => piece.Id == 3).Handle!.Value);
        _model.RiseAgain();
        _model.CheckRising(1f, pawnSettled: true);

        Assert.True(_model.IsRising);
        Assert.Equal(2, _model.Standing);

        _props.NotRisen.Clear();
        _model.CheckRising(1.25f, pawnSettled: true);

        Assert.False(_model.IsRising);
        Assert.Equal(3, _model.Standing);
    }

    // After a load the platform stands the island's solid pieces again, and they say they do not stand until then.
    [Fact]
    public void A_new_pawn_makes_the_island_rise_again_until_its_pieces_stand_again()
    {
        Arrive(Piece(1, Wall, At(0f)), Piece(2, Chair, At(200f)));
        _model.CheckRising(0f, pawnSettled: true);
        Assert.False(_model.IsRising);

        _model.Expect();
        Arrive(Piece(1, Wall, At(0f)), Piece(2, Chair, At(200f)));
        var wall = _model.Pieces.Single(piece => piece.Id == 1).Handle!.Value;
        _props.NotRisen.Add(wall);
        _model.CheckRising(1f, pawnSettled: true);

        Assert.True(_model.IsRising);
        Assert.Equal(1, _model.Standing);

        _props.NotRisen.Remove(wall);
        _model.CheckRising(1.25f, pawnSettled: true);

        Assert.False(_model.IsRising);
        Assert.Equal(2, _model.Standing);
    }

    // The server says the role with the island: a co-builder's game is never taken for the owner's (the owner's settings
    // on the page, a precise tool that picks as many as the owner) until RoleOnIsland comes.
    [Fact]
    public void The_role_is_the_one_the_server_says_from_the_islands_beginning()
    {
        _model.Begin(IslandId, Frame, MostPieces, IslandRole.CoBuilder, mayBuild: true);
        Assert.Equal(IslandRole.CoBuilder, _model.Role);
        Assert.True(_model.MayBuild);

        _model.Begin(IslandId + 1, Frame, MostPieces, IslandRole.Guest, mayBuild: false);
        Assert.Equal(IslandRole.Guest, _model.Role);
        Assert.False(_model.MayBuild);

        _model.Begin(IslandId + 1, Frame, MostPieces, IslandRole.CoBuilder, mayBuild: false);
        Assert.Equal(IslandRole.CoBuilder, _model.Role);
        Assert.False(_model.MayBuild);
    }

    // A piece of the island as the server sends it.
    private readonly record struct Arriving(long Id, string Key, PieceSpot Spot);
}
