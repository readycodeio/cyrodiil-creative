using OblivionMP.SDK.Common.Events;
using ReadyM.SDK.Attributes;
using ReadyM.SDK.Events;

namespace CyrodiilCreative.Server.Players;

// Nobody takes harm in a creative world: the server applies every change of health, so one refused here is not taken.
// Healing passes.
[Service]
internal sealed partial class Harm(CreativeConfig config)
{
    [EventHandler(Stage.Validate)]
    public void CheckHarm(in HealthChangedEvent change, EventContext context)
    {
        if (config.NoHarm && change.Amount < 0)
            context.Cancel();
    }
}
