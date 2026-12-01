using CyrodiilCreative.Server.Islands;
using Microsoft.Extensions.Logging;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Server;

[ModEntry]
internal sealed partial class Mod(IslandLedger ledger, CreativeConfig config, ILogger logger)
{
    private void Init()
    {
        ledger.Open();
        logger.LogInformation("[CyrodiilCreative] Server half up. {Pieces} pieces in the catalogue, islands in {Store}, in the area {Area}.",
            ledger.Catalogue.Count, ledger.Store.FilePath, config.Island.Area);
    }
}
