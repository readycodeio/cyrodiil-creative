using System.Text.Json;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Network;
using CyrodiilCreative.Common.Players;
using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The guides the account has seen (GuidesCopy), for the page, which decides when a card or the checklist shows; and a
// guide the page says was seen, which goes to the server to be kept for every machine. After every new pawn the copy
// waits for the server again, which sends it with the island. The welcome rises with the game's own sound of a new place
// found: the account's island, the first time.
[Service]
internal sealed partial class OwnGuides(RpcHandlers rpc, IslandWorld island, ILocalProps props, ISounds sounds)
{
    private const string WelcomeSound = "/Game/WwiseAudio/Interface/HUD/Redesign/ui_hud_area_new.ui_hud_area_new";

    private readonly GuidesCopy _copy = new();

    public int Version => _copy.Version;

    private void Start()
    {
        rpc.GuidesSeenArrived += _copy.Take;
        island.AskedAnew += _copy.Forget;
    }

    private void Stop()
    {
        rpc.GuidesSeenArrived -= _copy.Take;
        island.AskedAnew -= _copy.Forget;
    }

    // The page closed a guide's card, or the checklist is done. A name not of Guides is passed over.
    public void See(string guide)
    {
        if (_copy.Mark(guide))
            rpc.SendSeenGuide(guide);
    }

    // A card rose on the page; again: shown again from a "?", which rises with no sound.
    public void Rose(string guide, bool again)
    {
        if (guide == Guides.Welcome && !again && props.TryTraceScreen(Aim.ScreenMiddle, Aim.ScreenMiddle, 1f, out var view))
            sounds.PlayAt(WelcomeSound, view.Origin);
    }

    // For the page (GuidesCopy.Write).
    public void Write(Utf8JsonWriter json) => _copy.Write(json);
}
