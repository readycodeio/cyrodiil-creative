using CyrodiilCreative.Server.Islands;
using Microsoft.Extensions.Logging;
using ReadyM.Api.DI;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Server;

[ModEntry]
internal sealed partial class Mod
{
    private void Init(IDependencyResolver services)
    {
        var ledger = services.Resolve<IslandLedger>();
        var config = services.Resolve<CreativeConfig>();
        ledger.Open();
        services.Resolve<ILogger>().LogInformation("[CyrodiilCreative] Server half up. {Pieces} pieces in the catalogue, islands in {Store}, in the area {Area}.",
            ledger.Catalogue.Count, ledger.Store.FilePath, config.Island.Area);
    }
}
