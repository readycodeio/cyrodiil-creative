using System.Numerics;

namespace CyrodiilCreative.Common.Players;

// A look of the photo mode: how the colours of the picture are changed (a part left null stays as the game has it,
// as in the platform's ScreenFilter), and the vignette, grain and focus the look comes with, each as a stop of
// PhotoShot, which the player then changes.
public sealed record PhotoLook(string Key)
{
    public float? Saturation { get; init; }

    public float? Contrast { get; init; }

    public Vector3? Tint { get; init; }

    public int Vignette { get; init; }

    public int Grain { get; init; }

    public int Focus { get; init; } = PhotoShot.NoFocus;

    public int Aperture { get; init; } = PhotoShot.UsualAperture;
}

// The looks of the photo mode, by key, in the order their pictures stand. The game says them to the page as it loads
// (PhotoMode.WriteLooks), which has their names alone, so a look is defined here and nowhere else. Where the
// platform's manual has an example of a look (docs/features/screen-filter/manual.md in oblivion-mod), its numbers are
// the ones here.
public static class PhotoLooks
{
    private static readonly PhotoLook[] Looks =
    [
        new("natural"),
        new("vivid") { Saturation = 1.3f, Contrast = 1.1f },
        new("warm") { Tint = new Vector3(1.1f, 1f, 0.9f) },
        new("cold") { Tint = new Vector3(0.9f, 1f, 1.1f) },
        new("soft") { Saturation = 0.85f, Contrast = 0.8f },
        new("golden") { Saturation = 1.1f, Tint = new Vector3(1.2f, 1f, 0.75f), Vignette = 3 },
        new("sepia") { Saturation = 0f, Tint = new Vector3(1.2f, 1f, 0.8f), Vignette = 4 },
        new("mono") { Saturation = 0f, Contrast = 1.2f },
        new("noir") { Saturation = 0f, Contrast = 1.5f, Vignette = 6, Grain = 3 },
        new("oldfilm") { Saturation = 0.3f, Vignette = 7, Grain = 6 },
        new("moonlight") { Saturation = 0.45f, Contrast = 1.15f, Tint = new Vector3(0.6f, 0.8f, 1.15f), Vignette = 5 },
        new("portrait") { Vignette = 3, Focus = PhotoShot.FocusAt(300f), Aperture = PhotoShot.ApertureAt(1.4f) },
    ];

    public static IReadOnlyList<PhotoLook> All => Looks;

    // The look the mode starts on: nothing of the picture changed.
    public static PhotoLook First => Looks[0];

    // The look of a key, the first for a key this build does not know.
    public static PhotoLook Find(string key) => Looks[IndexOf(key)];

    // The look after one (above 0) or before it (below), round at the ends.
    public static PhotoLook Next(string key, int direction) => Looks[(IndexOf(key) + Math.Sign(direction) + Looks.Length) % Looks.Length];

    private static int IndexOf(string key) => Math.Max(0, Array.FindIndex(Looks, look => look.Key == key));
}
