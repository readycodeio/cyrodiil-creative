using System.Globalization;
using System.Numerics;
using CyrodiilCreative.Common.Building;

namespace CyrodiilCreative.Common.Islands;

// A place of the game's own world an island can stand at: the area it is in, by the platform's name for it, a spot
// there in the world's centimetres, which is the island's origin, and the way an arrival looks, a yaw in degrees. Each
// spot is one the game itself stands a character at: where a door of its lets one out, or where a fast travel to a
// map marker ends (the asset catalog's places.json: a city's gates[].outside, a door's destination, a marker's own
// place). A door's spot is on the ground. A marker's height is the marker's own, a little over the land or under it:
// an arrival's own game looks for the land there before it walks (IslandModel.GroundStands, Flight).
public sealed record IslandLocation(string Key, string Area, Vector3 Spot, float Yaw);

// The locations an island's owner picks from, by key. A key is kept with every island that holds it: never change what
// one means. The empty key is where every island stood before locations were: from scratch, on a slab of its own over
// the sea, at the origin the server's config names. Anywhere else an island has no slab: the land is its ground, as it
// lies, with what the game stands on it, and the island's building room is the same box round the spot. Both halves
// read the same list, built into this assembly (locations.tsv, which tools/locations/build.mjs writes), so the server
// knows every key a game can send.
//
// A location may name references of the game's own world it stands without (WorldRefs says what a reference is): on
// this server Kvatch stands without its gate to Oblivion and its wall. They are written by hand in without.tsv, built
// into this assembly too, and the server takes them out of the world of every island that stands there.
public static class IslandLocations
{
    public const string Scratch = "";

    // How far over a location's spot an arrival stands, by its feet, when the owner set no spot: above the land rather
    // than in it, so the game sets the character down by a short drop.
    public const float ArrivalLift = 100f;

    private const string Resource = "locations.tsv";
    private const string WithoutResource = "without.tsv";
    private const char Separator = '\t';

    public static readonly IReadOnlyList<IslandLocation> All = LoadShipped();

    private static readonly Dictionary<string, IslandLocation> ByKey = All.ToDictionary(location => location.Key);

    private static readonly Dictionary<string, uint[]> WithoutByKey = ParseWithout(Read(WithoutResource));

    // The references of the game's own world an island at this location stands without, by ref id: none for from
    // scratch, for a key this build does not know, and for most places.
    public static IReadOnlyList<uint> Without(string? key) => WithoutByKey.TryGetValue(key ?? Scratch, out var refs) ? refs : [];

    // A location's key, or from scratch.
    public static bool IsKnown(string? key) => key == Scratch || (key is not null && ByKey.ContainsKey(key));

    // The location of a key, false for from scratch and for a key this build does not know: such an island stands on
    // its slab.
    public static bool TryFind(string? key, out IslandLocation location) => ByKey.TryGetValue(key ?? Scratch, out location!);

    // Whether an island at this location stands on a slab of its own: from scratch alone.
    public static bool HasSlab(string? key) => !TryFind(key, out _);

    private static IslandLocation[] LoadShipped() => [.. Parse(Read(Resource))];

    private static string Read(string resource)
    {
        using var stream = typeof(IslandLocations).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"The assembly carries no {resource}, which the build takes from Islands/{resource}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    // A line is a location's key, a ref id as eight hexadecimal digits, and what the reference is (its editor id or
    // its base form's, for whoever reads the file), a tab between each. A key that is no location's, an id that is
    // none of the game's files and a reference written twice for one location are refused: the file is written by
    // hand.
    internal static Dictionary<string, uint[]> ParseWithout(string text)
    {
        var without = new Dictionary<string, List<uint>>();
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split(Separator);
            if (parts.Length != 3 || !ByKey.ContainsKey(parts[0]) || parts[1].Length != 8 || parts[2].Length == 0
                || !uint.TryParse(parts[1], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var refId) || !WorldRefs.IsOfTheGamesFiles(refId))
                throw new FormatException($"The line '{line}' of {WithoutResource} is not a location's key, a ref id and what it is.");

            if (!without.TryGetValue(parts[0], out var refs))
                without[parts[0]] = refs = [];

            if (refs.Contains(refId))
                throw new FormatException($"{WithoutResource} names the reference {parts[1]} twice for '{parts[0]}'.");

            refs.Add(refId);
        }

        return without.ToDictionary(each => each.Key, each => each.Value.ToArray());
    }

    // A line is a key, an area, the spot's three numbers and the yaw, a tab between each.
    internal static IEnumerable<IslandLocation> Parse(string text)
    {
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split(Separator);
            var numbers = new float[4];
            if (parts.Length != 6 || parts[0].Length == 0 || parts[1].Length == 0
                || !parts.Skip(2).Select((part, index) => float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[index]) && float.IsFinite(numbers[index])).All(read => read))
                throw new FormatException($"The line '{line}' of {Resource} is not a key, an area, a spot and a yaw.");

            yield return new IslandLocation(parts[0], parts[1], new Vector3(numbers[0], numbers[1], numbers[2]), numbers[3]);
        }
    }
}
