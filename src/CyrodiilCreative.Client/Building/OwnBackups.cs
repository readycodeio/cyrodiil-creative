using System.Text.Json;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Network;
using CyrodiilCreative.Common.Islands;
using Microsoft.Extensions.Logging;
using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The island's backups as the server last told its owner, for the card in the catalogue's Islands tab, and what the
// owner does there: save a slot, empty one, bring one back. The game asks for them again as the catalogue opens, so the
// card says how each slot differs from the island as it is then, and the server sends them with the island after every
// new pawn, until which the card waits (BackupsCopy). A save the server made is heard as the game's own sound of a book
// put down.
[Service]
internal sealed partial class OwnBackups(RpcHandlers rpc, IslandWorld island, ILocalProps props, ISounds sounds, ILogger logger)
{
    private const string SavedSound = "/Game/WwiseAudio/Interface/Pickup/ui_itm_pickup_book_down.ui_itm_pickup_book_down";

    private readonly BackupsCopy _copy = new();

    // Counts every change, so the page is sent the backups again only when they changed.
    public int Version => _copy.Version;

    private void Start()
    {
        rpc.IslandBackupsArrived += OnArrived;
        island.AskedAnew += _copy.Forget;
    }

    private void Stop()
    {
        rpc.IslandBackupsArrived -= OnArrived;
        island.AskedAnew -= _copy.Forget;
    }

    public void Ask() => rpc.SendAskBackups();

    public void Save(int slot, string note) => rpc.SendSaveBackup(slot, note);

    public void Clear(int slot) => rpc.SendClearBackup(slot);

    public void BringBack(int slot) => rpc.SendBringBackBackup(slot);

    private void OnArrived(long islandId, int saved, int pieces, string[]? notes, string[]? weathers, long[]? numbers)
    {
        if (!BackupWire.TryRead(notes, weathers, numbers, out var slots))
        {
            logger.LogError("[CyrodiilCreative] The server sent the backups of island #{Island} in a form that does not read.", islandId);
            return;
        }

        _copy.Take(islandId, saved, pieces, slots, Environment.TickCount64);
        if (saved > 0 && props.TryTraceScreen(Aim.ScreenMiddle, Aim.ScreenMiddle, 1f, out var view))
            sounds.PlayAt(SavedSound, view.Origin);
    }

    // For the page (BackupsCopy.Write): ready once the server has told the backups of the island the game shows since
    // the game last asked for it.
    public void Write(Utf8JsonWriter json) => _copy.Write(json, island.Model.IslandId, Environment.TickCount64);
}
