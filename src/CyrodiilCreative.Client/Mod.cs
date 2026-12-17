using CyrodiilCreative.Client.Building;
using CyrodiilCreative.Client.Islands;
using Microsoft.Extensions.Logging;
using ReadyM.Api.DI;
using ReadyM.Cef.Rpc;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client;

[ModEntry]
internal sealed partial class Mod
{
    // The CEF registry finds page messages through ICefRpcHandler.
    private void Register(IDependencyRegistrar services) => services.RegisterMapping<ICefRpcHandler, BuildOverlay>();

    private void Init(IDependencyResolver services)
    {
        var island = services.Resolve<IslandWorld>();
        services.Resolve<ILogger>().LogInformation("[CyrodiilCreative] Client half up. {Pieces} pieces in the catalogue.", island.Catalogue.Count);
    }
}
