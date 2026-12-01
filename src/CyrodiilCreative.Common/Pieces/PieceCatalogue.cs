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

    // What a line may say after its asset: the piece is walked through, or it brings a light of these four numbers.
    private const string WalkedThrough = "walk";
    private const string LightPrefix = "light=";

    // A key reads the same in any letter case, as the game's own editor ids do.
    private readonly Dictionary<string, PieceEntry> _byKey = new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, string> _keyOfAsset = new(StringComparer.OrdinalIgnoreCase);

    public PieceCatalogue(IEnumerable<PieceEntry> pieces)
    {
        foreach (var piece in pieces)
        {
            _byKey[piece.Key] = piece;
            // Several forms can stand as one asset: the first key names it when a game points at a mesh.
            _keyOfAsset.TryAdd(piece.Asset, piece.Key);
        }
    }

    public PieceCatalogue(IEnumerable<KeyValuePair<string, string>> pieces)
        : this(pieces.Select(piece => new PieceEntry(piece.Key, piece.Value)))
    {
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

    public bool TryFindKey(string asset, [NotNullWhen(true)] out string? key) => _keyOfAsset.TryGetValue(asset, out key);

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
            var parts = line.TrimEnd('\r').Split(Separator);
            if (parts.Length < 2 || parts[0].Length == 0 || parts[1].Length == 0)
                throw new FormatException($"The line '{line}' of {Resource} is not a key, a tab and an asset.");

            var collides = true;
            PieceLight? light = null;
            foreach (var extra in parts.Skip(2))
            {
                if (extra == WalkedThrough)
                    collides = false;
                else if (extra.StartsWith(LightPrefix, StringComparison.Ordinal))
                    light = ParseLight(extra[LightPrefix.Length..], line);
                else
                    throw new FormatException($"The line '{line}' of {Resource} says '{extra}', which is neither '{WalkedThrough}' nor a light.");
            }

            yield return new PieceEntry(parts[0], parts[1], collides, light);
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
