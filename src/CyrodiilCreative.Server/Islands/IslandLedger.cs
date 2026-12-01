using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Storage;
using Microsoft.Extensions.Logging;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Server.Islands;

// What the mode keeps for as long as the server runs: the catalogue, the store on disk, the islands in use and the
// rules of building. Opened once as the mod starts, so a store that cannot be opened stops the mod then, with the
// reason in the log, and not at the first player's join.
[Service]
internal sealed partial class IslandLedger(CreativeConfig config, ILogger logger)
{
    private IslandStore? _store;
    private IslandSessions? _sessions;
    private BuildDesk? _desk;

    public PieceCatalogue Catalogue { get; } = PieceCatalogue.LoadShipped();

    public IslandStore Store => _store ?? throw NotOpen();

    public IslandSessions Sessions => _sessions ?? throw NotOpen();

    public BuildDesk Desk => _desk ?? throw NotOpen();

    public void Open()
    {
        var island = config.Island;
        island.Check();
        var store = new IslandStore(config.Database.Resolve(), logger);
        _store = store;

        // The server never stops its mods in an orderly way: a change handed to the store in the last moment is
        // written before the process ends, as far as the process lets it.
        AppDomain.CurrentDomain.ProcessExit += (_, _) => FlushAtExit(store);
        _sessions = new IslandSessions(_store);
        _desk = new BuildDesk(Catalogue, island.Shape, island.MostPieces, _store.TakeNextPieceId);
    }

    private void FlushAtExit(IslandStore store)
    {
        try
        {
            store.Flush();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] The island store could not be flushed as the server stopped.");
        }
    }

    private static InvalidOperationException NotOpen() => new("The island ledger was used before the mod opened it.");
}
