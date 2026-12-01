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

    // A flying player's character is drawn by nobody, their own game included. The game swings an arm at every click
    // of the mouse, building or not, and a hidden character shows none of it. Walking, the character shows again.
    public bool HideFlyers { get; set; } = true;
}
