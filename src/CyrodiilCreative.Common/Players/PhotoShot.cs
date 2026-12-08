using OblivionMP.SDK.Common.ScreenFilters;

namespace CyrodiilCreative.Common.Players;

// The rows of the photo mode's panel, from the top: the look, and the four settings a player changes after it.
public enum PhotoRow
{
    Look,
    Vignette,
    Grain,
    Focus,
    Aperture,
}

// What the photo mode shows over the game: a look by its key, and the vignette, the grain, the focus and the aperture
// as stops, which the arrows go through a step at a time.
//
// A part of the platform's filter that is set takes the place of the game's own value for it, and nothing says what
// the game's own is. So the first stop of the vignette and of the grain leaves the part to the game, and the stops
// after it are tenths, 10% to 100%. The focus is off at its first stop, and after it sharp at one of Distances from
// the camera. The aperture is one of Apertures, a lens's f-numbers, and says nothing while the focus is off.
public readonly record struct PhotoShot(string Look, int Vignette, int Grain, int Focus, int Aperture)
{
    // The last stop of the vignette and of the grain: all of it.
    public const int Tenths = 10;

    public const int NoFocus = 0;

    // How far from the camera the picture is sharp at each stop of the focus after the first, in centimetres.
    public static readonly float[] Distances = [50f, 75f, 100f, 150f, 200f, 300f, 400f, 600f, 800f, 1200f, 1600f, 2400f, 3200f, 4800f, 6400f];

    // The f-numbers, from the one that blurs the most to the one that blurs the least: the platform's whole range.
    public static readonly float[] Apertures = [1f, 1.4f, 2f, 2.8f, 4f, 5.6f, 8f, 11f, 16f, 22f, 32f];

    // The aperture of a look that says none, f/2.8: a focus switched on blurs what is behind, and not all of it.
    public const int UsualAperture = 3;

    // A look as it comes, before the player changed anything.
    public static PhotoShot Of(PhotoLook look) => new(look.Key, look.Vignette, look.Grain, look.Focus, look.Aperture);

    // The stop of the focus that is sharp at a distance, and the stop of an aperture, for a look's own.
    public static int FocusAt(float centimetres) => StopOf(Distances, centimetres) + 1;

    public static int ApertureAt(float number) => StopOf(Apertures, number);

    public bool HasFocus => Focus != NoFocus;

    // The parts as the filter takes them: null for a part left to the game.
    public float? VignetteShare => Vignette > 0 ? Vignette / (float)Tenths : null;

    public float? GrainShare => Grain > 0 ? Grain / (float)Tenths : null;

    public float? FocusDistance => HasFocus ? Distances[Focus - 1] : null;

    public float ApertureNumber => Apertures[Aperture];

    // The player changed something since the look was picked.
    public bool IsChanged => this != Of(PhotoLooks.Find(Look));

    // An arrow to the left (below 0) or the right (above) on a row: the look before or the next, round at the ends,
    // which comes as it is defined; or a setting a stop down or up, no farther than its ends.
    public PhotoShot Step(PhotoRow row, int direction)
    {
        var step = Math.Sign(direction);
        return row switch
        {
            PhotoRow.Look => step == 0 ? this : Of(PhotoLooks.Next(Look, step)),
            PhotoRow.Vignette => this with { Vignette = Math.Clamp(Vignette + step, 0, Tenths) },
            PhotoRow.Grain => this with { Grain = Math.Clamp(Grain + step, 0, Tenths) },
            PhotoRow.Focus => this with { Focus = Math.Clamp(Focus + step, NoFocus, Distances.Length) },
            PhotoRow.Aperture => this with { Aperture = Math.Clamp(Aperture + step, 0, Apertures.Length - 1) },
            _ => this,
        };
    }

    // The row an arrow up (below 0) or down (above) goes to, round at the ends. The aperture is passed over while the
    // focus is off: it says nothing then.
    public PhotoRow NextRow(PhotoRow row, int direction)
    {
        var rows = HasFocus ? (int)PhotoRow.Aperture + 1 : (int)PhotoRow.Aperture;
        return (PhotoRow)((Math.Min((int)row, rows - 1) + Math.Sign(direction) + rows) % rows);
    }

    // The platform's filter of this shot.
    public ScreenFilter ToFilter()
    {
        var look = PhotoLooks.Find(Look);
        return new ScreenFilter
        {
            Saturation = look.Saturation,
            Contrast = look.Contrast,
            Tint = look.Tint,
            Vignette = VignetteShare,
            Grain = GrainShare,
            Focus = FocusDistance is { } distance ? new ScreenFocus(distance, ApertureNumber) : null,
        };
    }

    private static int StopOf(float[] stops, float value)
    {
        var at = Array.IndexOf(stops, value);
        return at >= 0 ? at : throw new ArgumentOutOfRangeException(nameof(value), value, "No stop of the photo mode has this value.");
    }
}
