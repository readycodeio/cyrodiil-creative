using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Tests.Building;

public sealed class GroupStampTests
{
    // A wall a tile long, a fifth of one thick and half a tile high, its origin at the middle of its foot.
    private static readonly PieceBox Wall = new(new Vector3(-64f, -12.8f, 0f), new Vector3(64f, 12.8f, 64f));

    // Twelve pieces of a corner: turned, sized, some walked through, one tipped and one tipped sideways.
    private static List<PieceSpot> Corner() =>
    [
        .. Enumerable.Range(0, 12).Select(index => new PieceSpot(
            new Vector3(1_000f + index * 37f, -500f + index * 11f, 20f + index * 5f),
            new Vector3(index == 3 ? 30f : 0f, index * 15f, index == 7 ? 340f : 0f),
            1f + index * 0.25f,
            Collides: index % 4 != 0)),
    ];

    // Where a mesh turned so has its own axis: a box of one point turns as the game's rotators turn a mesh
    // (PieceBox.Turned).
    private static Vector3 AxisOf(Vector3 rotation, Vector3 axis) => new PieceBox(axis, axis).Turned(rotation).Min;

    [Fact]
    public void A_group_measures_from_the_bottom_of_its_lowest_mesh_and_round_the_middle_of_its_box()
    {
        PieceSpot At(float x, float z) => new(new Vector3(x, 0f, z), Vector3.Zero, 1f);

        var (bottom, size) = GroupStamp.Measure([new MeasuredPiece(At(0f, 100f), Wall), new MeasuredPiece(At(256f, 150f), Wall)]);

        Assert.Equal(new Vector3(128f, 0f, 100f), bottom);
        Assert.Equal(new Vector3(384f, 25.6f, 114f), size);
    }

    [Fact]
    public void A_piece_the_game_cannot_measure_counts_by_its_origin_alone()
    {
        var (bottom, size) = GroupStamp.Measure([new MeasuredPiece(new PieceSpot(new Vector3(10f, 20f, 30f), Vector3.Zero, 1f), null), new MeasuredPiece(new PieceSpot(new Vector3(50f, 20f, 70f), Vector3.Zero, 1f), null)]);

        Assert.Equal(new Vector3(30f, 20f, 30f), bottom);
        Assert.Equal(new Vector3(40f, 0f, 40f), size);
    }

    [Fact]
    public void A_group_stamped_where_it_was_saved_stands_exactly_as_its_pieces_stood()
    {
        var corner = Corner();
        var (bottom, _) = GroupStamp.Measure(corner.Select(spot => new MeasuredPiece(spot, Wall.Scaled(spot.Scale))));
        var saved = corner.Select(spot => GroupStamp.FromBottom(spot, bottom)).ToList();

        var stamped = GroupStamp.Stand(saved, bottom, yaw: 0f);

        for (var index = 0; index < corner.Count; index++)
        {
            AssertNear(corner[index].Position, stamped[index].Position);
            Assert.Equal(corner[index] with { Position = stamped[index].Position }, stamped[index]);
        }
    }

    // Q: the group turns round the upright line through its bottom centre, and every piece turns with it: each of a
    // piece's own axes points where the quarter turn takes it, a tipped piece's too, whatever numbers say the turn.
    [Fact]
    public void A_group_turned_a_quarter_turns_every_piece_round_its_bottom_centre_and_keeps_how_each_is_sized_and_walked()
    {
        var corner = Corner();
        var (bottom, _) = GroupStamp.Measure(corner.Select(spot => new MeasuredPiece(spot, null)));
        var saved = corner.Select(spot => GroupStamp.FromBottom(spot, bottom)).ToList();
        var at = new Vector3(-2_000f, 3_000f, 400f);

        var stamped = GroupStamp.Stand(saved, at, yaw: 90f);

        for (var index = 0; index < corner.Count; index++)
        {
            var from = saved[index];
            AssertNear(at + new Vector3(-from.Position.Y, from.Position.X, from.Position.Z), stamped[index].Position);
            foreach (var axis in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ })
            {
                var quarter = AxisOf(from.Rotation, axis);
                AssertNear(new Vector3(-quarter.Y, quarter.X, quarter.Z), AxisOf(stamped[index].Rotation, axis), tolerance: 0.0001f);
            }

            Assert.Equal(from.Scale, stamped[index].Scale);
            Assert.Equal(from.Collides, stamped[index].Collides);
        }
    }

    // Two walls a tile long side by side on the grid: the box's middle is where they meet, half a tile off the grid.
    [Fact]
    public void A_group_saved_from_pieces_on_the_grid_stands_on_the_grid_again_turned_or_not()
    {
        var tile = BuildGrid.TileCentimetres;
        var wall = new PieceBox(new Vector3(-tile / 2f, -10f, 0f), new Vector3(tile / 2f, 10f, 100f));
        PieceSpot[] walls = [new(new Vector3(tile * 3f, tile, 0f), Vector3.Zero, 1f), new(new Vector3(tile * 4f, tile, 0f), Vector3.Zero, 1f)];
        var (bottom, _) = GroupStamp.Measure(walls.Select(spot => new MeasuredPiece(spot, wall)));
        var saved = walls.Select(spot => GroupStamp.FromBottom(spot, bottom)).ToList();

        foreach (var yaw in new[] { 0f, 90f, 270f })
        {
            var at = GroupStamp.OnGrid(new Vector3(BuildGrid.Snap(1_000f, 1), BuildGrid.Snap(-700f, 1), 50f), saved[0], yaw, stepsPerTile: 1);
            foreach (var spot in GroupStamp.Stand(saved, at, yaw))
            {
                Assert.Equal(BuildGrid.Snap(spot.Position.X, 1), spot.Position.X, tolerance: 0.01f);
                Assert.Equal(BuildGrid.Snap(spot.Position.Y, 1), spot.Position.Y, tolerance: 0.01f);
            }
        }

        Assert.Equal(new Vector3(12.5f, -3f, 7f), GroupStamp.OnGrid(new Vector3(12.5f, -3f, 7f), saved[0], 0f, stepsPerTile: 0));
    }

    [Fact]
    public void A_groups_box_stands_on_its_bottom_centre()
    {
        var box = GroupStamp.Box(new Vector3(620f, 400f, 550f));

        Assert.Equal(new Vector3(-310f, -200f, 0f), box.Min);
        Assert.Equal(new Vector3(310f, 200f, 550f), box.Max);
    }

    [Fact]
    public void A_groups_header_goes_over_the_wire_and_back_and_no_groups_come_as_no_arrays()
    {
        GroupHeader[] groups = [new(9, "Gatehouse bay", "NDGateHouse01", 14, new Vector3(620f, 400f, 550f)), new(4, "Lamp", "StreetLamp01", 2, new Vector3(40f, 40f, 300f))];

        GroupWire.Write(groups, out var ids, out var names, out var covers, out var numbers);

        Assert.True(GroupWire.TryRead(ids, names, covers, numbers, out var read));
        Assert.Equal(groups, read);
        Assert.True(GroupWire.TryRead(null, null, null, null, out var none));
        Assert.Empty(none);
        Assert.False(GroupWire.TryRead(ids, names, covers, numbers[..^1], out _));
        Assert.False(GroupWire.TryRead(ids, names[..1], covers, numbers, out _));
    }

    [Theory]
    [InlineData("  Gatehouse bay ", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("A name of forty-one letters, one too many", false)]
    [InlineData("Two\nlines", false)]
    public void A_groups_name_is_trimmed_and_one_to_forty_letters_of_text(string name, bool taken)
    {
        Assert.Equal(taken, GroupWire.TryTidyName(name, out var tidy));
        if (taken)
            Assert.Equal("Gatehouse bay", tidy);
    }

    [Fact]
    public void A_groups_shape_is_six_numbers_and_no_size_below_zero()
    {
        Assert.True(GroupWire.TryReadShape(GroupWire.WriteShape(new Vector3(1f, 2f, 3f), new Vector3(4f, 5f, 0f)), out var bottom, out var size));
        Assert.Equal(new Vector3(1f, 2f, 3f), bottom);
        Assert.Equal(new Vector3(4f, 5f, 0f), size);
        Assert.False(GroupWire.TryReadShape([1f, 2f, 3f, 4f, 5f], out _, out _));
        Assert.False(GroupWire.TryReadShape([1f, 2f, 3f, 4f, -5f, 6f], out _, out _));
        Assert.False(GroupWire.TryReadShape([1f, float.NaN, 3f, 4f, 5f, 6f], out _, out _));
        Assert.False(GroupWire.TryReadShape(null, out _, out _));
    }

    private static void AssertNear(Vector3 expected, Vector3 actual, float tolerance = 0.01f)
    {
        Assert.Equal(expected.X, actual.X, tolerance);
        Assert.Equal(expected.Y, actual.Y, tolerance);
        Assert.Equal(expected.Z, actual.Z, tolerance);
    }
}
