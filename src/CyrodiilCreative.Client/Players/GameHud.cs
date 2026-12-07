using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Players;

// The game's own HUD (the bars of health, magicka and fatigue, the compass, the reticle) says nothing to a builder, and
// the mode's page shows what it needs. The platform keeps a hidden HUD hidden through loads and gives it back as the
// connection ends, so it is hidden for every pawn anew: the first of a connection needs it, the rest it costs nothing.
[Service]
internal sealed partial class GameHud(IUserInterface ui, PawnWatch pawn)
{
    // The pawn (PawnWatch.Number) the HUD was hidden for, none before the first.
    private int _hiddenFor;

    private void Update()
    {
        if (!pawn.InWorld || _hiddenFor == pawn.Number)
            return;

        _hiddenFor = pawn.Number;
        ui.SetGameHudVisible(false);
    }

    private void Stop() => ui.SetGameHudVisible(true);
}
