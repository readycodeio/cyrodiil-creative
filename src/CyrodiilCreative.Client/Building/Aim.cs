namespace CyrodiilCreative.Client.Building;

// What the crosshair and the cursor share.
internal static class Aim
{
    // How far a line of the screen reaches into the world, in centimetres.
    public const float Reach = 8000f;

    // The middle of the screen, where the game's crosshair is, in shares of it.
    public const float ScreenMiddle = 0.5f;

    // How thick the lines of an outline the mode draws are.
    public const float OutlineThickness = 3f;
}

// The colour of the box round what the builder holds: whether it may stand where it hangs.
internal readonly record struct OutlineColour(byte Red, byte Green, byte Blue)
{
    public static readonly OutlineColour Fits = new(235, 225, 190);
    public static readonly OutlineColour Unfit = new(225, 70, 60);
}
