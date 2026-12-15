using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Server;

// server/config.json, which never leaves the server.
[ModConfig]
internal sealed partial class CreativeConfig
{
    public DatabaseSettings Database { get; set; } = new();

    public IslandSettings Island { get; set; } = new();

    // Nobody takes harm: a fall off a tower or a visitor's sword does nothing.
    public bool NoHarm { get; set; } = true;

    // The game's own people and creatures are put away on every island (IslandQuiet).
    public bool NoNpcs { get; set; } = true;

    // No quest of the game's runs its script, for anyone on the server (IslandQuiet).
    public bool NoQuests { get; set; } = true;

    // A flying player's character is drawn by nobody, their own game included; walking, it shows again. Off: the
    // builder sees their character, as in a creative mode, and the game no longer swings its arm at the clicks of
    // building, which the mode takes from it. On hides a flyer should a game still react to them.
    public bool HideFlyers { get; set; }
}
