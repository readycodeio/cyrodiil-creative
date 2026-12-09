using System.Numerics;
using CyrodiilCreative.Common.Players;
using OblivionMP.SDK.Common.ScreenFilters;

namespace CyrodiilCreative.Tests.Players;

// The photo mode's looks and what the arrows do to a shot: the rules the game half and the page both stand on.
public sealed class PhotoShotTests
{
    private static PhotoShot Of(string look) => PhotoShot.Of(PhotoLooks.Find(look));

    [Fact]
    public void The_first_look_changes_nothing_of_the_picture()
    {
        Assert.Equal("natural", PhotoLooks.First.Key);
        Assert.Equal(new ScreenFilter(), PhotoShot.Of(PhotoLooks.First).ToFilter());
    }

    [Fact]
    public void Every_look_has_a_key_of_its_own_and_a_filter_within_what_the_platform_takes()
    {
        Assert.Equal(PhotoLooks.All.Count, PhotoLooks.All.Select(look => look.Key).Distinct().Count());

        foreach (var look in PhotoLooks.All)
        {
            Assert.Matches("^[a-z]+$", look.Key);
            var filter = PhotoShot.Of(look).ToFilter();
            Assert.InRange(filter.Saturation ?? 1f, 0f, ScreenFilter.MostSaturation);
            Assert.InRange(filter.Contrast ?? 1f, 0f, ScreenFilter.MostContrast);
            var tint = filter.Tint ?? Vector3.One;
            Assert.All([tint.X, tint.Y, tint.Z], share => Assert.InRange(share, 0f, ScreenFilter.MostTint));
            Assert.InRange(look.Vignette, 0, PhotoShot.Tenths);
            Assert.InRange(look.Grain, 0, PhotoShot.Tenths);
            Assert.InRange(look.Focus, PhotoShot.NoFocus, PhotoShot.Distances.Length);
            Assert.InRange(look.Aperture, 0, PhotoShot.Apertures.Length - 1);
        }
    }

    [Fact]
    public void The_looks_of_the_platforms_manual_have_its_numbers()
    {
        var sepia = Of("sepia").ToFilter();
        Assert.Equal(0f, sepia.Saturation);
        Assert.Equal(new Vector3(1.2f, 1f, 0.8f), sepia.Tint);

        var oldFilm = Of("oldfilm").ToFilter();
        Assert.Equal(0.3f, oldFilm.Saturation);
        Assert.Equal(0.7f, oldFilm.Vignette);
        Assert.Equal(0.6f, oldFilm.Grain);

        Assert.Equal(new ScreenFocus(Distance: 300f, Aperture: 1.4f), Of("portrait").ToFilter().Focus);
        Assert.Equal(new Vector3(0.9f, 1f, 1.1f), Of("cold").ToFilter().Tint);
    }

    [Fact]
    public void A_setting_at_its_first_stop_is_left_to_the_game_and_at_its_last_is_all_the_platform_takes()
    {
        var shot = Of("natural");
        Assert.Null(shot.ToFilter().Vignette);
        Assert.Null(shot.ToFilter().Grain);
        Assert.Null(shot.ToFilter().Focus);

        Assert.Equal(0.1f, shot.Step(PhotoRow.Vignette, 1).ToFilter().Vignette);
        Assert.Equal(0.1f, shot.Step(PhotoRow.Grain, 1).ToFilter().Grain);
        Assert.Equal(new ScreenFocus(PhotoShot.Distances[0], PhotoShot.Apertures[PhotoShot.UsualAperture]), shot.Step(PhotoRow.Focus, 1).ToFilter().Focus);

        var most = shot;
        for (var press = 0; press < 40; press++)
            most = most.Step(PhotoRow.Vignette, 1).Step(PhotoRow.Grain, 1).Step(PhotoRow.Focus, 1).Step(PhotoRow.Aperture, 1);

        var filter = most.ToFilter();
        Assert.Equal(1f, filter.Vignette);
        Assert.Equal(1f, filter.Grain);
        Assert.Equal(new ScreenFocus(PhotoShot.Distances[^1], ScreenFocus.NarrowestAperture), filter.Focus);
        Assert.Equal(most, most.Step(PhotoRow.Vignette, 1).Step(PhotoRow.Aperture, 1));

        var least = most;
        for (var press = 0; press < 40; press++)
            least = least.Step(PhotoRow.Vignette, -1).Step(PhotoRow.Grain, -1).Step(PhotoRow.Focus, -1).Step(PhotoRow.Aperture, -1);

        Assert.Equal(shot with { Aperture = 0 }, least);
        Assert.Equal(ScreenFocus.WidestAperture, least.ApertureNumber);
    }

    [Fact]
    public void The_distances_and_the_apertures_go_up_and_stay_within_the_platforms_range()
    {
        Assert.Equal(PhotoShot.Distances.Order(), PhotoShot.Distances);
        Assert.Equal(PhotoShot.Apertures.Order(), PhotoShot.Apertures);
        Assert.True(PhotoShot.Distances[0] > 0f);
        Assert.Equal(2.8f, PhotoShot.Apertures[PhotoShot.UsualAperture]);
        Assert.Throws<ArgumentOutOfRangeException>(() => PhotoShot.FocusAt(301f));
    }

    [Fact]
    public void The_looks_go_round_and_each_comes_with_its_own_settings()
    {
        var keys = new List<string>();
        var shot = Of("natural");
        for (var press = 0; press < PhotoLooks.All.Count; press++)
        {
            shot = shot.Step(PhotoRow.Look, 1);
            keys.Add(shot.Look);
        }

        Assert.Equal([.. PhotoLooks.All.Skip(1).Select(look => look.Key), "natural"], keys);
        Assert.Equal("portrait", Of("natural").Step(PhotoRow.Look, -1).Look);

        // What the player changed goes with the look it was changed on.
        var grainy = Of("sepia").Step(PhotoRow.Grain, 1);
        Assert.True(grainy.IsChanged);
        Assert.Equal(Of("mono"), grainy.Step(PhotoRow.Look, 1));
        Assert.False(Of("oldfilm").IsChanged);
        Assert.Equal(grainy, grainy.Step(PhotoRow.Look, 0));
    }

    [Fact]
    public void A_key_this_build_does_not_know_is_the_first_look()
    {
        Assert.Same(PhotoLooks.First, PhotoLooks.Find("no-such-look"));
        Assert.Equal(PhotoLooks.All[1], PhotoLooks.Next("no-such-look", 1));
    }

    [Fact]
    public void The_rows_go_round_and_pass_over_the_aperture_while_the_focus_is_off()
    {
        var plain = Of("natural");
        Assert.Equal(PhotoRow.Vignette, plain.NextRow(PhotoRow.Look, 1));
        Assert.Equal(PhotoRow.Look, plain.NextRow(PhotoRow.Focus, 1));
        Assert.Equal(PhotoRow.Focus, plain.NextRow(PhotoRow.Look, -1));

        var portrait = Of("portrait");
        Assert.Equal(PhotoRow.Aperture, portrait.NextRow(PhotoRow.Focus, 1));
        Assert.Equal(PhotoRow.Look, portrait.NextRow(PhotoRow.Aperture, 1));
        Assert.Equal(PhotoRow.Aperture, portrait.NextRow(PhotoRow.Look, -1));
    }
}
