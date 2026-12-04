namespace CyrodiilCreative.Server.Islands;

// The weathers an island can be held in, by a key of the mode's own, and the game's weather form behind each. The empty
// key is the game's own weather, changing as it does everywhere. A key is written with its island and read back at
// every visit, so a key is forever: one may be added, none may change what it means.
internal static class IslandWeathers
{
    public const string TheGames = "";

    // The plain weathers of the outside world, Tamriel's own forms.
    private static readonly Dictionary<string, uint> Forms = new(StringComparer.Ordinal)
    {
        ["clear"] = 0x00038EEE,
        ["cloudy"] = 0x00038EF0,
        ["overcast"] = 0x00038EEC,
        ["fog"] = 0x00038EEF,
        ["rain"] = 0x00038EF2,
        ["thunderstorm"] = 0x00038EF1,
        ["snow"] = 0x00038EED,
    };

    public static IReadOnlyCollection<string> Keys => Forms.Keys;

    public static bool IsKnown(string key) => key == TheGames || Forms.ContainsKey(key);

    // The form the island is held in, none for the game's own weather or a key this build does not know.
    public static bool TryFindForm(string key, out uint form) => Forms.TryGetValue(key, out form);

    // Whether a weather a game says it shows goes against the one the island is held in. The game of the area's master
    // client says what its sky shows whenever that differs from the server's, and in the tick the island's weather
    // reaches it, it still says the one before: taken, that would undo the island's weather.
    public static bool Contradicts(string key, uint reportedForm) => TryFindForm(key, out var form) && reportedForm != form;
}
