using CyrodiilCreative.Server.Islands;

namespace CyrodiilCreative.Tests.Islands;

public sealed class IslandWeathersTests
{
    [Fact]
    public void A_weather_is_known_by_its_key_or_is_the_games_own()
    {
        Assert.True(IslandWeathers.IsKnown("clear"));
        Assert.True(IslandWeathers.IsKnown(IslandWeathers.TheGames));
        Assert.False(IslandWeathers.IsKnown("sunny"));
        Assert.False(IslandWeathers.IsKnown("Clear"));
    }

    // The game of the area's master client says the weather it shows: one that is not the island's is refused, the
    // island's own and any while the island is in the game's own weather are taken.
    [Fact]
    public void A_game_saying_another_weather_contradicts_the_island_held_in_one()
    {
        Assert.True(IslandWeathers.TryFindForm("clear", out var clear));
        Assert.True(IslandWeathers.TryFindForm("fog", out var fog));

        Assert.True(IslandWeathers.Contradicts("clear", fog));
        Assert.False(IslandWeathers.Contradicts("clear", clear));
        Assert.False(IslandWeathers.Contradicts(IslandWeathers.TheGames, fog));
    }

    // Tamriel's plain weathers, as Cyrodiil Roleplay sets them too: a key's form is forever, as the key is.
    [Fact]
    public void Each_weather_is_the_form_of_tamriels_own()
    {
        var forms = IslandWeathers.Keys.ToDictionary(key => key, key => IslandWeathers.TryFindForm(key, out var form) ? form : 0u);

        Assert.Equal(
            new Dictionary<string, uint>
            {
                ["clear"] = 0x00038EEE,
                ["cloudy"] = 0x00038EF0,
                ["overcast"] = 0x00038EEC,
                ["fog"] = 0x00038EEF,
                ["rain"] = 0x00038EF2,
                ["thunderstorm"] = 0x00038EF1,
                ["snow"] = 0x00038EED,
            },
            forms);
    }
}
