using System.Numerics;
using CyrodiilCreative.Client.Building;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Common.Building;

namespace CyrodiilCreative.Tests.Building;

public sealed class ClientPartsTests
{
    [Fact]
    public void What_a_page_shows_is_handed_out_only_when_it_differs_from_what_it_has()
    {
        var page = new PageJson();
        void Write(int count)
        {
            var json = page.Begin();
            json.WriteStartObject();
            json.WriteNumber("count", count);
            json.WriteEndObject();
        }

        Write(1);
        Assert.True(page.TryEnd(out var first));
        Assert.Equal("{\"count\":1}", first);

        Write(1);
        Assert.False(page.TryEnd(out _));

        Write(250);
        Assert.True(page.TryEnd(out var grown));
        Assert.Equal("{\"count\":250}", grown);

        // Shorter than what it has, and a head of it: still another state.
        Write(2);
        Assert.True(page.TryEnd(out var shorter));
        Assert.Equal("{\"count\":2}", shorter);
    }

    [Fact]
    public void A_page_that_loaded_anew_is_handed_the_state_it_had()
    {
        var page = new PageJson();
        page.Begin().WriteStringValue("same");
        page.TryEnd(out _);

        page.Forget();
        page.Begin().WriteStringValue("same");

        Assert.True(page.TryEnd(out var again));
        Assert.Equal("\"same\"", again);
    }

    [Fact]
    public void What_is_picked_keeps_its_order_and_says_when_it_changed()
    {
        var picked = new PreciseSelection();
        picked.Add(5);
        picked.Add(7);
        picked.Add(5);
        var version = picked.Version;

        Assert.Equal([5, 7], picked.Ids);
        Assert.Equal(7, picked.Last);
        Assert.True(picked.Contains(5));

        // Nothing changed: the same number.
        picked.Add(7);
        Assert.False(picked.Remove(9));
        picked.Keep(_ => true);
        Assert.Equal(version, picked.Version);

        picked.Rename(5, 50);
        Assert.Equal([50, 7], picked.Ids);
        Assert.False(picked.Contains(5));
        Assert.NotEqual(version, picked.Version);

        picked.Keep(id => id != 7);
        Assert.Equal([50], picked.Ids);
        Assert.False(picked.Contains(7));

        picked.Replace([1, 2, 2]);
        Assert.Equal([1, 2], picked.Ids);

        picked.Clear();
        Assert.Null(picked.Last);
        Assert.Equal(0, picked.Count);
    }

    [Fact]
    public void The_eye_is_where_two_lines_of_the_view_cross_not_where_one_starts()
    {
        var eye = new Vector3(-294_400f, 68_200f, 900f);
        var center = Vector3.Normalize(new Vector3(1f, 0.2f, -0.1f));
        var side = Vector3.Normalize(new Vector3(1f, 0.6f, -0.1f));

        // The game gives each line from a point a little way along it.
        var found = ScreenView.FindEye(eye + center * 10f, center, eye + side * 11f, side);

        Assert.Equal(eye.X, found.X, tolerance: 0.5f);
        Assert.Equal(eye.Y, found.Y, tolerance: 0.5f);
        Assert.Equal(eye.Z, found.Z, tolerance: 0.5f);
    }

    [Fact]
    public void Lines_that_start_at_the_eye_or_do_not_cross_give_the_first_ones_start()
    {
        var eye = new Vector3(100f, 200f, 300f);

        Assert.Equal(eye, ScreenView.FindEye(eye, Vector3.UnitX, eye, Vector3.Normalize(new Vector3(1f, 1f, 0f))));
        Assert.Equal(eye, ScreenView.FindEye(eye, Vector3.UnitX, eye + Vector3.UnitY, Vector3.UnitX));
    }

    [Fact]
    public void A_step_of_the_grid_is_a_share_of_a_tile_and_an_angle_a_step_on_stays_within_a_turn()
    {
        Assert.Equal(BuildGrid.TileCentimetres / 4f, BuildGrid.StepCentimetres(4, whenOff: 10f));
        Assert.Equal(10f, BuildGrid.StepCentimetres(0, whenOff: 10f));
        Assert.Equal(0f, BuildGrid.TurnBy(345f, 15f));
        Assert.Equal(345f, BuildGrid.TurnBy(0f, -15f));
        Assert.Equal(15f, BuildGrid.TurnBy(7f, 15f));
    }
}
