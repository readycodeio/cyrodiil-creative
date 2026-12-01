using CyrodiilCreative.Client.Building;
using CyrodiilCreative.Client.Islands;
using Microsoft.Extensions.Logging;
using ReadyM.Api.DI;
using ReadyM.Cef.Rpc;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client;

[ModEntry]
internal sealed partial class Mod(IDependencyContainer services, IslandWorld island, ILogger logger)
{
    private void Init()
    {
        // The CEF registry finds page messages through ICefRpcHandler.
        services.RegisterSingleton<ICefRpcHandler>(services.Resolve<BuildOverlay>());

        logger.LogInformation("[CyrodiilCreative] Client half up. {Pieces} pieces in the catalogue.", island.Catalogue.Count);
    }
}
