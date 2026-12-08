using System.Numerics;

namespace CyrodiilCreative.Common.Islands;

// A place of the game's own world an island can stand at: the area it is in, by the platform's name for it, a spot of
// the land there in the world's centimetres, which is the island's origin, and the way an arrival looks, a yaw in
// degrees. Each spot is one the game itself stands a character on, where a door of its lets one out, so it is on the
// ground and nothing stands in it (the asset catalog's places.json: a city's gates[].outside, a door's destination).
public sealed record IslandLocation(string Key, string Area, Vector3 Spot, float Yaw);

// The locations an island's owner picks from, by key. A key is kept with every island that holds it: never change what
// one means. The empty key is where every island stood before locations were: from scratch, on a slab of its own over
// the sea, at the origin the server's config names. Anywhere else an island has no slab: the land is its ground, as it
// lies, with what the game stands on it, and the island's building room is the same box round the spot.
public static class IslandLocations
{
    public const string Scratch = "";

    // How far over a location's spot an arrival stands, by its feet, when the owner set no spot: above the land rather
    // than in it, so the game sets the character down by a short drop.
    public const float ArrivalLift = 100f;

    private const string Tamriel = "L_Tamriel";

    public static readonly IReadOnlyList<IslandLocation> All =
    [
        // The hilltop before Kvatch's gate, the gate to Oblivion ahead: where the city's gate lets one out (door 0007214F).
        new("kvatch", Tamriel, new Vector3(-206963.1f, 22739.68f, 16374.35f), 86.65f),

        // The headland of Anvil's lighthouse, at the keeper's door (000308E8).
        new("anvil-lighthouse", Tamriel, new Vector3(-280792.46f, 53750.88f, 1281.9f), 220.54f),

        // Weye, on the shore of Lake Rumare across from the Imperial City, before the Wawnet Inn (00031383).
        new("lake-rumare", Tamriel, new Vector3(-655.12f, -91326.06f, 1607.53f), 89.4f),

        // Weatherleah, a clearing of the Great Forest south of Chorrol, at the farmhouse's door (0002B755).
        new("weatherleah", Tamriel, new Vector3(-107545.7f, -74750.16f, 13723.2f), 278.11f),

        // The snow under Bruma's east gate, in the Jerall Mountains (0000360C).
        new("bruma", Tamriel, new Vector3(40054.99f, -209588.1f, 36608.04f), 355.94f),

        // Water's Edge, a hamlet in the marsh of Blackwood north of Leyawiin, at a house's door (0004D6A5).
        new("waters-edge", Tamriel, new Vector3(116678.65f, 161761.09f, 149.87f), 338.76f),

        // Shardrock, a farm of the West Weald on the Gold Road, at the farmhouse's door (000315CF).
        new("shardrock", Tamriel, new Vector3(-155223.43f, -14575.24f, 9676.15f), 0.71f),

        // The rock in Niben Bay with the strange door on it, where that door lets one out (0008D313).
        new("niben-bay", Tamriel, new Vector3(127443.5f, 48887.22f, 915.71f), 173.56f),
    ];

    private static readonly Dictionary<string, IslandLocation> ByKey = All.ToDictionary(location => location.Key);

    // A location's key, or from scratch.
    public static bool IsKnown(string? key) => key == Scratch || (key is not null && ByKey.ContainsKey(key));

    // The location of a key, false for from scratch and for a key this build does not know: such an island stands on
    // its slab.
    public static bool TryFind(string? key, out IslandLocation location) => ByKey.TryGetValue(key ?? Scratch, out location!);

    // Whether an island at this location stands on a slab of its own: from scratch alone.
    public static bool HasSlab(string? key) => !TryFind(key, out _);
}
