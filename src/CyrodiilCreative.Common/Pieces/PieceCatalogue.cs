using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace CyrodiilCreative.Common.Pieces;

// The pieces a builder may stand: each one's key (the game form's editor id, which a saved island keeps) and the asset
// the game stands it as. Both halves read the same list, built into this assembly, so the server knows every key a game
// can send and a game finds the asset of every key the server sends.
public sealed class PieceCatalogue
{
    private const string Resource = "pieces.tsv";
    private const char Separator = '\t';

    // What a line may say after its asset: the piece is walked through, it brings a light of these four numbers, it is
    // an effect with no mesh, or the game's line through the screen cannot hit its mesh.
    private const string WalkedThrough = "walk";
    private const string LightPrefix = "light=";
    private const string AnEffect = "effect";
    private const string NotHittable = "nohit";

    // A key reads the same in any letter case, as the game's own editor ids do.
    private readonly Dictionary<string, PieceEntry> _byKey = new(StringComparer.OrdinalIgnoreCase);

    // A key names one piece: a second piece under a key, in any letter case, would change what the islands that hold
    // the key show.
    public PieceCatalogue(IEnumerable<PieceEntry> pieces)
    {
        foreach (var piece in pieces)
        {
            if (!_byKey.TryAdd(piece.Key, piece))
                throw new FormatException($"The catalogue names two pieces by the key '{piece.Key}'.");
        }
    }

    public int Count => _byKey.Count;

    public IEnumerable<string> Keys => _byKey.Values.Select(entry => entry.Key);

    public bool Holds(string key) => _byKey.ContainsKey(key);

    public bool TryFind(string key, [NotNullWhen(true)] out PieceEntry? entry) => _byKey.TryGetValue(key, out entry);

    // The key as the catalogue writes it, whatever letter case it came in.
    public bool TryNormalize(string key, [NotNullWhen(true)] out string? normalized)
    {
        normalized = _byKey.TryGetValue(key, out var entry) ? entry.Key : null;
        return normalized is not null;
    }

    public bool TryFindAsset(string key, [NotNullWhen(true)] out string? asset)
    {
        asset = _byKey.TryGetValue(key, out var entry) ? entry.Asset : null;
        return asset is not null;
    }

    // The catalogue this assembly carries.
    public static PieceCatalogue LoadShipped()
    {
        using var stream = typeof(PieceCatalogue).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidOperationException($"The assembly carries no {Resource}: run tools/catalogue/build.mjs and build again.");
        using var reader = new StreamReader(stream);
        return new PieceCatalogue(Parse(reader.ReadToEnd()));
    }

    // A line is a key, a tab and an asset, and then, each after a tab of its own, what else holds of the piece.
    internal static IEnumerable<PieceEntry> Parse(string text)
    {
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split(Separator);
            if (parts.Length < 2 || parts[0].Length == 0 || parts[1].Length == 0)
                throw new FormatException($"The line '{line}' of {Resource} is not a key, a tab and an asset.");

            var collides = true;
            var hittable = true;
            var effect = false;
            PieceLight? light = null;
            foreach (var extra in parts.Skip(2))
            {
                if (extra == WalkedThrough)
                    collides = false;
                else if (extra == NotHittable)
                    hittable = false;
                else if (extra == AnEffect)
                    effect = true;
                else if (extra.StartsWith(LightPrefix, StringComparison.Ordinal))
                    light = ParseLight(extra[LightPrefix.Length..], line);
                else
                    throw new FormatException($"The line '{line}' of {Resource} says '{extra}', which is not '{WalkedThrough}', '{NotHittable}', '{AnEffect}' or a light.");
            }

            yield return new PieceEntry(parts[0], parts[1], collides, light, hittable, effect);
        }
    }

    private static PieceLight ParseLight(string text, string line)
    {
        var numbers = text.Split(',');
        if (numbers.Length == 4
            && byte.TryParse(numbers[0], NumberStyles.None, CultureInfo.InvariantCulture, out var red)
            && byte.TryParse(numbers[1], NumberStyles.None, CultureInfo.InvariantCulture, out var green)
            && byte.TryParse(numbers[2], NumberStyles.None, CultureInfo.InvariantCulture, out var blue)
            && float.TryParse(numbers[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var reach) && reach > 0f)
        {
            return new PieceLight(red, green, blue, reach);
        }

        throw new FormatException($"The line '{line}' of {Resource} names a light that is not red, green, blue and a reach.");
    }
}
