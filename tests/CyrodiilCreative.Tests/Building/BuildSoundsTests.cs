using System.Reflection;
using CyrodiilCreative.Client.Building;

namespace CyrodiilCreative.Tests.Building;

// What is heard while building: the table of the game's sounds by name, and the gap that keeps one from rattling.
public sealed class BuildSoundsTests
{
    private static IEnumerable<string> NamesSaid() =>
        typeof(BuildSound).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetRawConstantValue()!);

    [Fact]
    public void Every_sound_the_tools_and_the_page_name_plays_one_of_the_games_interface_events()
    {
        Assert.Equal(NamesSaid().Order(), BuildSounds.Names.Order());
        foreach (var name in NamesSaid())
        {
            var path = BuildSounds.FindEvent(name);
            Assert.NotNull(path);
            Assert.StartsWith("/Game/WwiseAudio/Interface/", path);

            // An object path names its object twice: the package, a dot, the object
            var package = path[(path.LastIndexOf('/') + 1)..].Split('.');
            Assert.Equal(2, package.Length);
            Assert.Equal(package[0], package[1]);
        }
    }

    [Fact]
    public void A_name_the_table_does_not_have_plays_nothing() => Assert.Null(BuildSounds.FindEvent("anvil"));

    [Fact]
    public void A_sound_just_played_waits_out_its_gap_and_another_sound_does_not()
    {
        var gaps = new SoundGaps(0.05f);

        Assert.True(gaps.TryPlay(BuildSound.Slot, 10f));
        Assert.False(gaps.TryPlay(BuildSound.Slot, 10.02f));
        Assert.True(gaps.TryPlay(BuildSound.Place, 10.02f));
        Assert.True(gaps.TryPlay(BuildSound.Slot, 10.06f));
    }

    [Fact]
    public void A_clock_that_went_back_does_not_silence_a_sound()
    {
        var gaps = new SoundGaps(0.05f);
        gaps.TryPlay(BuildSound.Slot, 500f);

        // A reconnect starts the mod's clock anew
        Assert.True(gaps.TryPlay(BuildSound.Slot, 1f));
    }
}
