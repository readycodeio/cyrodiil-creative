using System.Numerics;

namespace CyrodiilCreative.Common.Islands;

// A size an island can have: how wide it is, as a share of the side the server's config gives an island (128 m).
public readonly record struct IslandSize(string Key, float Share);

// The sizes the island's owner picks from, by key. A key is kept with every island that has it: never change what one
// means. The empty key is the size every island had before sizes were, and the one a new island has. Only the width
// changes, of the slab and of the building room over it: the room's height and depth stay, and so does the most pieces
// an island holds.
//
// No larger than one and a half: the shipped spot of an island from scratch lies off Anvil's lighthouse, and by the
// 2006 game's terrain the land stays 17 m under the water 96 m from the slab's middle and stands 9 m over it at 128 m,
// where a slab twice as wide would have its corner.
public static class IslandSizes
{
    public const string Usual = "";

    public static readonly IReadOnlyList<IslandSize> All = [new("small", 0.5f), new(Usual, 1f), new("large", 1.5f)];

    public static bool IsKnown(string? key) => All.Any(size => size.Key == key);

    // The shape of an island of this size, by the shape of the usual one, which a key this build does not know has too.
    public static IslandShape Of(IslandShape usual, string key)
    {
        foreach (var size in All)
        {
            if (size.Key == key)
                return usual with { Side = usual.Side * size.Share };
        }

        return usual;
    }

    // The shape of the usual island, by the shape one of this size has.
    public static IslandShape UsualOf(IslandShape shape, string key)
    {
        foreach (var size in All)
        {
            if (size.Key == key)
                return shape with { Side = shape.Side / size.Share };
        }

        return shape;
    }

    // How many of these spots, in the island's own measures, stand outside an island of this shape.
    public static int CountOutside(IslandShape shape, IEnumerable<Vector3> spots) => spots.Count(spot => !shape.Contains(spot));
}
