using System.Text.Json;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Network;
using CyrodiilCreative.Common.Islands;
using Microsoft.Extensions.Logging;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// Going to other islands: the islands the player may visit and the players they may invite (VisitsCopy), for the
// Islands tab, which asks for them as it shows them; a visit, the way home and an invitation as the page asks; and what
// the player hears of it, kept until the page shows it over the island they are on: who invited them, and as a
// co-builder whether they may build now (RoleWatch).
[Service]
internal sealed partial class OwnVisits(RpcHandlers rpc, IslandWorld island, ILogger logger)
{
    private readonly VisitsCopy _copy = new();

    private readonly RoleWatch _roles = new();

    // The nickname of the owner who invited the player, until the page has shown it.
    private string? _invitedBy;

    private Toast? _notice;

    // Counts every change, so the page is sent the islands again only when they changed.
    public int Version => _copy.Version;

    private void Start()
    {
        rpc.IslandListArrived += OnIslands;
        rpc.OnlinePlayersArrived += OnPlayers;
        rpc.InvitedArrived += OnInvited;
        island.RoleSet += OnRole;
        island.AskedAnew += _copy.Forget;
    }

    private void Stop()
    {
        rpc.IslandListArrived -= OnIslands;
        rpc.OnlinePlayersArrived -= OnPlayers;
        rpc.InvitedArrived -= OnInvited;
        island.RoleSet -= OnRole;
        island.AskedAnew -= _copy.Forget;
    }

    public void Ask() => rpc.SendAskIslands();

    // The owner's account as the list said it.
    public void Visit(string owner) => rpc.SendVisit(owner);

    public void GoHome() => rpc.SendGoHome();

    public void Invite(long player) => rpc.SendInvite(player);

    // For the page (VisitsCopy.Write).
    public void Write(Utf8JsonWriter json) => _copy.Write(json);

    // Who invited the player, once.
    public bool TryTakeInvitation(out string owner)
    {
        owner = _invitedBy ?? "";
        var had = _invitedBy is not null;
        _invitedBy = null;
        return had;
    }

    // What the player hears of building as a co-builder, once: a BuildNotice and the owner's name.
    public bool TryTakeNotice(out string code, out string owner)
    {
        code = _notice?.Code ?? "";
        owner = _notice?.Name ?? "";
        _notice = null;
        return code.Length > 0;
    }

    private void OnIslands(string[]? owners, string[]? names, string[]? weathers, string[]? locations, long[]? numbers)
    {
        if (!_copy.TakeIslands(owners, names, weathers, locations, numbers))
            logger.LogError("[CyrodiilCreative] The server sent {Count} islands to visit whose names, weathers, locations and numbers do not pair up.", owners?.Length ?? 0);
    }

    private void OnPlayers(long[]? players, string[]? names)
    {
        if (!_copy.TakePlayers(players, names))
            logger.LogError("[CyrodiilCreative] The server sent the players connected with numbers that do not pair with their names.");
    }

    private void OnInvited(string owner, string name) => _invitedBy = name;

    private void OnRole(long islandId, string owner, IslandRole role, bool mayBuild)
    {
        if (_roles.Take(islandId, role, mayBuild) is { } code)
            _notice = new Toast(code, owner);
    }
}
