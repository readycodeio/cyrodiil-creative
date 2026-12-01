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
