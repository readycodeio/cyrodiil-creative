using System.Globalization;
using System.Text;

namespace CyrodiilCreative.Server.Accounts;

// A nickname as the server keeps and sends it. The player's own game says it (the platform replicates it from the
// owner's game, up to 256 bytes), so it can be anything: it is cut to what a line and a list have room for, and what
// would hide text or turn the text after it around is taken out.
internal static class Nicknames
{
    // The most characters (Unicode scalar values, so a pair of surrogates is never split) a nickname keeps, the last an
    // ellipsis when it was cut.
    public const int MostCharacters = 32;

    private static readonly Rune Ellipsis = new('…');

    private static readonly Rune Space = new(' ');

    // Empty when nothing of it is left.
    public static string Clean(string? said)
    {
        if (string.IsNullOrEmpty(said))
            return "";

        var kept = new List<Rune>(Math.Min(said.Length, MostCharacters + 1));
        var spaced = false;
        foreach (var rune in said.EnumerateRunes())
        {
            if (IsHidden(rune))
                continue;

            // Any run of spaces is one, and none stands at either end.
            if (Rune.IsWhiteSpace(rune))
            {
                spaced = kept.Count > 0;
                continue;
            }

            if (spaced)
            {
                kept.Add(Space);
                spaced = false;
            }

            kept.Add(rune);
            if (kept.Count > MostCharacters)
            {
                kept.RemoveRange(MostCharacters - 1, kept.Count - (MostCharacters - 1));
                if (kept[^1] == Space)
                    kept.RemoveAt(kept.Count - 1);

                kept.Add(Ellipsis);
                break;
            }
        }

        var text = new StringBuilder(kept.Count * 2);
        foreach (var rune in kept)
            text.Append(rune.ToString());

        return text.ToString();
    }

    // Control characters, and the format ones: zero-width spaces and joiners, the byte order mark, the marks,
    // embeddings, overrides and isolates of the text's direction. And the Hangul fillers, which a game draws as nothing.
    private static bool IsHidden(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate
        || rune.Value is 0x115F or 0x1160 or 0x3164 or 0xFFA0;
}
