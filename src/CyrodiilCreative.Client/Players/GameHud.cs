using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Players;

// The game's own HUD (the bars of health, magicka and fatigue, the compass) says nothing to a builder, and the mode's
// page shows what it needs. The game makes its HUD again with every pawn, so it is hidden once for each, as the pawn
// has settled, and shown again as the mod stops.
[Service]
internal sealed partial class GameHud(IUserInterface ui, PawnWatch pawn)
{
    // The game's UI is not there the moment a pawn comes, and then the platform switches nothing.
    private const float SettleSeconds = 1f;

    // The pawn (PawnWatch.Number) whose HUD was hidden, none before the first.
    private int _hiddenFor;

    private void Update()
    {
        if (_hiddenFor == pawn.Number || !pawn.HasSettled(SettleSeconds))
            return;

        _hiddenFor = pawn.Number;
        ui.SetGameHudVisible(false);
    }

    private void Stop()
    {
        if (pawn.InWorld)
            ui.SetGameHudVisible(true);
    }
}
