using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Tests.Building;

// A piece that holds to the surface the aim is on: how it is turned, and where its origin is.
public sealed class BuildSurfaceTests
{
    // A candle: 20 wide, 60 high, its origin at the middle of its foot.
    private static readonly PieceBox Candle = new(new Vector3(-10f, -10f, 0f), new Vector3(10f, 10f, 60f));

    private static void AssertNear(Vector3 expected, Vector3 actual, float within = 0.01f) =>
        Assert.True(Vector3.Distance(expected, actual) <= within, $"Expected {expected}, got {actual}.");

    public static TheoryData<float, float, float> Normals => new()
    {
        { 0f, 0f, 1f },
        { 1f, 0f, 0f },
        { 0f, -1f, 0f },
        { -0.6f, 0f, 0.8f },
        { 0.3f, 0.5f, 0.81f },
        { 0.5f, -0.5f, -0.7f },
        { 0f, 0f, -1f },
    };

    [Theory]
    [MemberData(nameof(Normals))]
    public void A_piece_that_stands_on_a_surface_has_its_own_up_the_way_the_surface_faces(float x, float y, float z)
    {
        var normal = Vector3.Normalize(new Vector3(x, y, z));

        foreach (var turned in (Vector3[])[Vector3.Zero, new Vector3(0f, 75f, 0f), new Vector3(20f, -130f, 10f)])
        {
            var rotation = BuildSurface.StandOn(turned, normal);
            var (ahead, right, up) = PieceBox.AxesOf(rotation);
            var (wasAhead, wasRight, wasUp) = PieceBox.AxesOf(turned);

            // The builder's own turn is kept under the tip: the three axes keep their angles to each other and to up
            Assert.Equal(Vector3.Dot(wasUp, Vector3.UnitZ), Vector3.Dot(up, normal), 3);
            Assert.Equal(0f, Vector3.Dot(ahead, right), 3);
            Assert.Equal(0f, Vector3.Dot(ahead, up), 3);
            AssertNear(Vector3.Cross(up, ahead), right);
            Assert.Equal(Vector3.Dot(wasAhead, Vector3.UnitZ), Vector3.Dot(ahead, normal), 3);
        }

        // Not turned at all, its up is the normal itself
        AssertNear(normal, PieceBox.AxesOf(BuildSurface.StandOn(Vector3.Zero, normal)).Z);
    }

    [Fact]
    public void On_a_floor_a_piece_that_stands_on_the_surface_stands_as_it_always_does()
    {
        var turned = new Vector3(0f, 45f, 0f);
        var spot = BuildSurface.Find(new Vector3(100f, 200f, 0f), Vector3.UnitZ, Candle, turned, 1f, lift: 0f, SurfaceHold.StandOn);

        Assert.NotNull(spot);
        AssertNear(turned, spot.Value.Rotation);
        AssertNear(new Vector3(100f, 200f, 0f), spot.Value.Position);
    }

    // The hold changes nothing on a floor, for a piece the builder tipped too: it rests on its lowest point there.
    [Theory]
    [InlineData(90f, 0f, 0f)]
    [InlineData(-90f, 30f, 0f)]
    [InlineData(20f, -130f, 40f)]
    public void On_a_floor_a_tipped_piece_rests_where_it_does_without_the_hold(float pitch, float yaw, float roll)
    {
        var turned = new Vector3(pitch, yaw, roll);
        var floor = new Vector3(100f, 200f, 0f);

        var held = BuildSurface.Find(floor, Vector3.UnitZ, Candle, turned, 1f, lift: 0f, SurfaceHold.StandOn);
        var plain = BuildAim.Find(floor, floor + new Vector3(0f, 0f, 500f), -Vector3.UnitZ, Candle, turned, 1f, stepsPerTile: 0, lift: 0f, lockedZ: null);

        Assert.NotNull(held);
        AssertNear(plain.Position, held.Value.Position);
        Assert.Equal(0f, Candle.Turned(held.Value.Rotation).Min.Z + held.Value.Position.Z, 2);
    }

    // On a wall it rests on the wall however it was tipped: nothing of it is in the wall.
    [Fact]
    public void On_a_wall_a_tipped_piece_has_nothing_of_it_in_the_wall()
    {
        var wall = new Vector3(300f, 0f, 150f);
        var spot = BuildSurface.Find(wall, Vector3.UnitX, Candle, new Vector3(90f, 0f, 0f), 1f, lift: 0f, SurfaceHold.StandOn);

        Assert.NotNull(spot);
        Assert.Equal(wall.X, spot.Value.Position.X + Candle.Turned(spot.Value.Rotation).Min.X, 2);
    }

    [Fact]
    public void On_a_wall_it_stands_out_from_the_wall_with_its_foot_on_it_and_a_raise_takes_it_farther_out()
    {
        var wall = new Vector3(300f, 0f, 150f);
        var spot = BuildSurface.Find(wall, Vector3.UnitX, Candle, Vector3.Zero, 1f, lift: 0f, SurfaceHold.StandOn);

        Assert.NotNull(spot);
        AssertNear(wall, spot.Value.Position);
        AssertNear(Vector3.UnitX, PieceBox.AxesOf(spot.Value.Rotation).Z);

        // The box it fills reaches from the wall 60 out, and no way into it
        var filled = Candle.Turned(spot.Value.Rotation);
        Assert.Equal(0f, filled.Min.X, 2);
        Assert.Equal(60f, filled.Max.X, 2);

        var raised = BuildSurface.Find(wall, Vector3.UnitX, Candle, Vector3.Zero, 1f, lift: 25f, SurfaceHold.StandOn);
        AssertNear(wall + new Vector3(25f, 0f, 0f), raised!.Value.Position);
    }

    [Fact]
    public void A_piece_with_its_back_to_a_wall_stays_upright_and_faces_away_from_it_whichever_way_the_wall_runs()
    {
        var hit = new Vector3(0f, 500f, 180f);
        var holder = new Vector3(0f, 90f, 0f);

        var east = BuildSurface.Find(hit, Vector3.UnitX, Candle, holder, 1f, lift: 0f, SurfaceHold.BackTo);
        var north = BuildSurface.Find(hit, Vector3.UnitY, Candle, holder, 1f, lift: 10f, SurfaceHold.BackTo);
        var leaning = BuildSurface.Find(hit, Vector3.Normalize(new Vector3(-1f, 0f, 0.3f)), Candle, holder, 1f, lift: 0f, SurfaceHold.BackTo);

        // The builder's own turn is added to the way the wall faces, within a whole turn, and nothing tips
        AssertNear(new Vector3(0f, 90f, 0f), east!.Value.Rotation);
        AssertNear(new Vector3(0f, 180f, 0f), north!.Value.Rotation);
        AssertNear(new Vector3(0f, 270f, 0f), leaning!.Value.Rotation);

        // Its origin is on the wall where the aim is, and a raise goes up the wall
        AssertNear(hit, east.Value.Position);
        AssertNear(hit + new Vector3(0f, 0f, 10f), north.Value.Position);
    }

    [Fact]
    public void A_back_to_a_floor_or_a_ceiling_no_hold_and_a_normal_that_is_none_leave_the_piece_as_it_stands_without()
    {
        var hit = new Vector3(10f, 20f, 30f);

        Assert.Null(BuildSurface.Find(hit, Vector3.UnitZ, Candle, Vector3.Zero, 1f, 0f, SurfaceHold.BackTo));
        Assert.Null(BuildSurface.Find(hit, -Vector3.UnitZ, Candle, Vector3.Zero, 1f, 0f, SurfaceHold.BackTo));
        Assert.Null(BuildSurface.Find(hit, Vector3.UnitX, Candle, Vector3.Zero, 1f, 0f, SurfaceHold.Off));
        Assert.Null(BuildSurface.Find(hit, Vector3.Zero, Candle, Vector3.Zero, 1f, 0f, SurfaceHold.StandOn));
        Assert.Null(BuildSurface.Find(hit, new Vector3(float.NaN, 0f, 0f), Candle, Vector3.Zero, 1f, 0f, SurfaceHold.StandOn));
    }
}
