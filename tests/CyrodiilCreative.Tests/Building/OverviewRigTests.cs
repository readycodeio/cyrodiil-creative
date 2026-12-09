using System.Numerics;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Tests.Fakes;

namespace CyrodiilCreative.Tests.Building;

// The camera of the view from above: where it stands for its focus, and how the builder moves it.
public sealed class OverviewRigTests
{
    private static readonly IslandShape Shape = new(12_800f, 12_800f, 1_600f);

    [Fact]
    public void The_camera_stands_behind_its_focus_and_over_it_looking_the_way_the_builder_looked()
    {
        var rig = OverviewRig.Over(new Vector3(100f, 200f, 37f), yaw: 0f);

        // The focus is on the ground, whatever height the character stood at
        Assert.Equal(new Vector3(100f, 200f, 0f), rig.Focus);
        var eye = rig.Eye;
        Assert.True(eye.X < 100f);
        Assert.Equal(200f, eye.Y, 2);
        Assert.Equal(OverviewRig.StartDistance, Vector3.Distance(eye, rig.Focus), 1);
        Assert.Equal(MathF.Sin(OverviewRig.StartPitch * MathF.PI / 180f) * OverviewRig.StartDistance, eye.Z, 1);

        // Turned a quarter to the right, the game's way of counting a yaw, it looks along Y
        var turned = OverviewRig.Over(Vector3.Zero, yaw: 90f);
        Assert.Equal(0f, turned.Ahead.X, 3);
        Assert.Equal(1f, turned.Ahead.Y, 3);
        Assert.Equal(-1f, turned.Right.X, 3);
    }

    [Fact]
    public void The_move_keys_carry_the_focus_along_the_view_faster_from_farther_off_and_in_a_hurry()
    {
        var rig = OverviewRig.Over(Vector3.Zero, yaw: 0f);

        var ahead = rig.Pan(new Vector2(0f, 1f), isHurried: false, 0.05f, Shape);
        var right = rig.Pan(new Vector2(1f, 0f), isHurried: false, 0.05f, Shape);
        var far = rig.Zoom(4).Pan(new Vector2(0f, 1f), isHurried: false, 0.05f, Shape);
        var hurried = rig.Pan(new Vector2(0f, 1f), isHurried: true, 0.05f, Shape);

        Assert.Equal(OverviewRig.StartDistance * OverviewRig.PanShare * 0.05f, ahead.Focus.X, 2);
        Assert.Equal(0f, ahead.Focus.Y, 2);
        Assert.Equal(ahead.Focus.X, right.Focus.Y, 2);
        Assert.True(far.Focus.X > ahead.Focus.X);
        Assert.True(hurried.Focus.X > ahead.Focus.X);

        // Two keys at once go no faster than one, and a hitch carries it no farther than a tenth of a second
        var both = rig.Pan(new Vector2(1f, 1f), isHurried: false, 0.05f, Shape);
        Assert.Equal(ahead.Focus.X, both.Focus.Length(), 2);
        Assert.Equal(rig.Pan(new Vector2(0f, 1f), isHurried: false, 0.1f, Shape), rig.Pan(new Vector2(0f, 1f), isHurried: false, 5f, Shape));
    }

    [Fact]
    public void The_focus_stays_over_the_island_as_far_past_its_edge_as_a_piece_may_stand()
    {
        var rig = OverviewRig.Over(new Vector3(7_900f, 0f, 0f), yaw: 0f).Zoom(8);

        for (var step = 0; step < 100; step++)
            rig = rig.Pan(new Vector2(0f, 1f), isHurried: true, 0.1f, Shape);

        Assert.Equal(Shape.HalfSide + IslandShape.Overhang, rig.Focus.X);
        Assert.True(Shape.Contains(rig.Focus));
    }

    [Fact]
    public void A_drag_turns_the_ground_with_the_hand_and_tilts_within_its_ends_and_the_wheel_goes_within_its_own()
    {
        var rig = OverviewRig.Over(Vector3.Zero, yaw: 10f);

        Assert.Equal(10f - OverviewRig.TurnDegrees / 4f, rig.Orbit(0.25f, 0f).Yaw, 2);
        Assert.Equal(OverviewRig.StartPitch + OverviewRig.TiltDegrees / 10f, rig.Orbit(0f, 0.1f).Pitch, 2);
        Assert.Equal(OverviewRig.MostPitch, rig.Orbit(0f, 1f).Pitch);
        Assert.Equal(OverviewRig.LeastPitch, rig.Orbit(0f, -1f).Pitch);
        Assert.InRange(rig.Orbit(1f, 0f).Orbit(1f, 0f).Yaw, -180f, 180f);

        Assert.Equal(OverviewRig.StartDistance * OverviewRig.ZoomStep, rig.Zoom(1).Distance, 1);
        Assert.Equal(OverviewRig.MostDistance, rig.Zoom(40).Distance);
        Assert.Equal(OverviewRig.LeastDistance, rig.Zoom(-40).Distance);
    }

    [Fact]
    public void The_turning_keys_turn_and_tilt_the_view_by_the_time_they_are_held_and_no_farther_than_a_hitch_allows()
    {
        var rig = OverviewRig.Over(Vector3.Zero, yaw: 10f);

        Assert.Equal(10f + OverviewRig.KeyTurnDegrees * 0.05f, rig.Turn(1f, 0f, 0.05f).Yaw, 3);
        Assert.Equal(10f - OverviewRig.KeyTurnDegrees * 0.05f, rig.Turn(-1f, 0f, 0.05f).Yaw, 3);
        Assert.Equal(OverviewRig.StartPitch + OverviewRig.KeyTiltDegrees * 0.05f, rig.Turn(0f, 1f, 0.05f).Pitch, 3);
        Assert.Equal(rig, rig.Turn(0f, 0f, 0.05f));

        // A second lost to a hitch turns the view as far as its longest step, and a tilt stops at the steepest view
        Assert.Equal(rig.Turn(1f, 0f, OverviewRig.LongestStepSeconds), rig.Turn(1f, 0f, 1f));
        var steep = rig;
        for (var step = 0; step < 100; step++)
            steep = steep.Turn(0f, 1f, OverviewRig.LongestStepSeconds);

        Assert.Equal(OverviewRig.MostPitch, steep.Pitch);
    }

    // Who has the mouse and keys: a window of the page covers the island, the view from above builds through the page.
    [Fact]
    public void A_page_that_builds_is_no_menu_but_has_the_keys_and_a_window_over_it_is_one()
    {
        var menus = new GameMenus(new ClosedChat());
        Assert.True(menus.HasGameKeys);

        // The view from above: the cursor shown is the page's own, and says nothing of a menu of the game's
        menus.IsPageBuilding = true;
        menus.ReportCursor(shown: true);
        Assert.False(menus.IsAnyOpen);
        Assert.False(menus.HasGameKeys);
        Assert.False(menus.IsGameMenuOpen);

        // The pieces opened over it
        menus.IsPageHolding = true;
        menus.IsPageBuilding = false;
        Assert.True(menus.IsAnyOpen);
        Assert.False(menus.HasGameKeys);

        // Back in the game's own view, a cursor is a menu of the game's again
        menus.IsPageHolding = false;
        Assert.True(menus.IsAnyOpen);
        Assert.True(menus.IsGameMenuOpen);
        menus.ReportCursor(shown: false);
        Assert.True(menus.HasGameKeys);
    }
}
