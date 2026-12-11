namespace CyrodiilCreative.Common.Islands;

// A time of day an island's owner can set it to: the hour of the day its sky then shows, 0 up to 24.
public sealed record IslandHour(string Key, float Hour);

// The times of day the island's owner picks from, by key, and the island's own time of day: how many hours its sky is
// ahead of the world's clock (its shift), none for an island that goes by the world's. The empty key asks for the
// world's time again. The clock is one for the whole server and is not touched: as its owner picks a time, the server
// works out the shift that makes it that time on the island now, and each game on the island shows its sky that far
// ahead (the platform's ILocalSky). The island's day goes on from there at the world's pace.
public static class IslandHours
{
    public const string TheWorlds = "";

    // The shift of an island that goes by the world's time.
    public const float NoShift = 0f;

    public const float HoursInDay = 24f;

    public static readonly IReadOnlyList<IslandHour> All =
    [
        new("dawn", 6f),
        new("morning", 9f),
        new("noon", 12f),
        new("afternoon", 15f),
        new("dusk", 19f),
        new("night", 0f),
    ];

    private static readonly Dictionary<string, IslandHour> ByKey = All.ToDictionary(hour => hour.Key);

    // A time of day's key, or the world's own time's.
    public static bool IsKnown(string? key) => key == TheWorlds || (key is not null && ByKey.ContainsKey(key));

    // The time of day of a key, false for the world's own time and for a key this build does not know.
    public static bool TryFind(string? key, out IslandHour hour) => ByKey.TryGetValue(key ?? TheWorlds, out hour!);

    // Whether a number is a shift: from 0 up to, not including, a day. Written so that what is no number is none.
    public static bool IsShift(float shift) => shift >= 0f && shift < HoursInDay;

    // How many hours a sky has to be ahead of a clock that says worldHour, to show the hour of the day asked for. A
    // sky behind the clock is one ahead of it by the rest of the day.
    public static float ShiftTo(float hour, float worldHour)
    {
        var shift = (hour - worldHour) % HoursInDay;
        if (shift < 0f)
            shift += HoursInDay;

        // A shift of a day is none, and so is what is no number (a clock that was never set)
        return IsShift(shift) ? shift : NoShift;
    }
}
