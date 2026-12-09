using System.Text.Json;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Network;
using CyrodiilCreative.Common.Islands;
using Microsoft.Extensions.Logging;
using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// Who may come to the island as the server last told its owner, who builds on it, and who else is on it (AccessCopy),
// for the access card in the catalogue's Islands tab, and what the owner does there: private, by invitation or public,
// kick, ban, unban, let build or no longer, whether co-builders build while the owner is away, where arrivals stand. The server sends it with the island
// after every new pawn, until which the card waits. And, for a guest, why they were sent home, kept until the page shows
// it.
[Service]
internal sealed partial class OwnAccess(RpcHandlers rpc, IslandWorld island, ICamera camera, ILogger logger)
{
    private readonly AccessCopy _copy = new();

    private Toast? _sentHome;

    // Counts every change, so the page is sent the access again only when it changed.
    public int Version => _copy.Version;

    private void Start()
    {
        rpc.IslandAccessArrived += OnAccess;
        rpc.IslandPeopleArrived += OnPeople;
        rpc.CoBuildersArrived += OnCoBuilders;
        rpc.SentHomeArrived += OnSentHome;
        island.AskedAnew += _copy.Forget;
    }

    private void Stop()
    {
        rpc.IslandAccessArrived -= OnAccess;
        rpc.IslandPeopleArrived -= OnPeople;
        rpc.CoBuildersArrived -= OnCoBuilders;
        rpc.SentHomeArrived -= OnSentHome;
        island.AskedAnew -= _copy.Forget;
    }

    // An AccessWire key.
    public void SetAccess(string access) => rpc.SendSetAccess(access);

    public void SendHome(long player) => rpc.SendSendHome(player);

    public void Bar(long player) => rpc.SendBar(player);

    public void Unbar(string account) => rpc.SendUnbar(account);

    // A connected player, by their number, builds on the island, or no longer.
    public void SetCoBuilder(long player, bool on) => rpc.SendSetCoBuilder(player, on);

    // The island's co-builders build while its owner is away too, or only while the owner is on it.
    public void SetCoBuildersAlone(bool alone) => rpc.SendSetCoBuildersAlone(alone);

    // A co-builder off the list by the account's text, connected or not.
    public void RemoveCoBuilder(string account) => rpc.SendRemoveCoBuilder(account);

    // Where the owner's character stands, which the server reads, looking the way the owner's view looks now.
    public void SetArrival()
    {
        if (camera.Look is { } look)
            rpc.SendSetArrival(look.Yaw);
    }

    public void ResetArrival() => rpc.SendResetArrival();

    // Why the player was sent home and by whom, once: a HomeReason by name, for the page's line.
    public bool TryTakeSentHome(out string code, out string owner)
    {
        code = _sentHome?.Code ?? "";
        owner = _sentHome?.Name ?? "";
        _sentHome = null;
        return code.Length > 0;
    }

    // For the page (AccessCopy.Write).
    public void Write(Utf8JsonWriter json) => _copy.Write(json, island.Model.IslandId);

    private void OnAccess(long islandId, string access, bool arrival, string[]? barred, string[]? names, bool coBuildersAlone)
    {
        if (!_copy.TakeAccess(islandId, access, arrival, barred, names, coBuildersAlone))
            logger.LogError("[CyrodiilCreative] The server sent the access of island #{Island} with bars that do not pair with their names.", islandId);
    }

    private void OnPeople(long islandId, long[]? players, string[]? names, long[]? roles)
    {
        if (!_copy.TakePeople(islandId, players, names, roles))
            logger.LogError("[CyrodiilCreative] The server sent who is on island #{Island} with players that do not pair with their names and roles.", islandId);
    }

    private void OnCoBuilders(long islandId, string[]? accounts, string[]? names, long[]? online)
    {
        if (!_copy.TakeCoBuilders(islandId, accounts, names, online))
            logger.LogError("[CyrodiilCreative] The server sent the co-builders of island #{Island} with accounts that do not pair with their names.", islandId);
    }

    // A reason this build does not know is said as a plain send home.
    private void OnSentHome(string owner, string reason)
    {
        var known = Enum.TryParse<HomeReason>(reason, out var parsed) && Enum.IsDefined(parsed) ? parsed : HomeReason.SentHome;
        _sentHome = new Toast(known.ToString(), owner);
    }
}
