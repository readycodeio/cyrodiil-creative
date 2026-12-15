using CyrodiilCreative.Common;
using Microsoft.Extensions.Logging;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Network;

// What the server says is raised as events, so the services act on it without needing each other, and send through
// this class. A handler that throws is logged under the message that brought it, and the frame goes on.
[RpcHandlersFor(typeof(CreativeContracts))]
internal sealed partial class RpcHandlers(ILogger logger)
{
    public event Action<long, float[], string, int, int, bool>? IslandBegan;

    public event Action<long, long[], string[], float[]>? IslandPiecesArrived;

    public event Action<long>? IslandEnded;

    public event Action? IslandOutOfReach;

    public event Action<int>? LeftAwayArrived;

    public event Action<int>? ReturnedArrived;

    public event Action<long, string>? IslandWeatherArrived;

    public event Action<long, string>? IslandGroundArrived;

    public event Action<long, float>? IslandHourArrived;

    public event Action<long, int>? IslandClearedArrived;

    public event Action<long, string, float[]>? IslandSizedArrived;

    public event Action<long, int, long[], string[], float[]>? PiecesPlaced;

    public event Action<long, int, long[], float[]>? PiecesMoved;

    public event Action<long, int, long[]>? PiecesRemoved;

    public event Action<int, string>? BuildRefused;

    public event Action<string[]>? AccountFavouritesArrived;

    public event Action<string[]>? AccountRecentArrived;

    public event Action<long, int, int, string[]?, string[]?, long[]?>? IslandBackupsArrived;

    public event Action<long>? IslandBroughtBack;

    public event Action<long[]?, string[]?, string[]?, float[]?>? SavedGroupsArrived;

    public event Action<long, string[]?, float[]?>? GroupPiecesArrived;

    public event Action<long, string, bool, string[]?, string[]?, bool>? IslandAccessArrived;

    public event Action<long, long[]?, string[]?, long[]?>? IslandPeopleArrived;

    public event Action<long, string, int, bool>? RoleArrived;

    public event Action<string[]?, string[]?, string[]?, string[]?, long[]?>? IslandListArrived;

    public event Action<long[]?, string[]?>? OnlinePlayersArrived;

    public event Action<string, string>? InvitedArrived;

    public event Action<long, string[]?, string[]?, long[]?>? CoBuildersArrived;

    public event Action<string, string>? SentHomeArrived;

    public event Action<string[]>? GuidesSeenArrived;

    partial void OnIslandBegin(long island, float[] frame, string location, int mostPieces, int role, bool mayBuild) =>
        Run(nameof(OnIslandBegin), () => IslandBegan?.Invoke(island, frame, location ?? "", mostPieces, role, mayBuild));

    partial void OnIslandPieces(long island, long[] ids, string[] keys, float[] numbers) =>
        Run(nameof(OnIslandPieces), () => IslandPiecesArrived?.Invoke(island, ids, keys, numbers));

    partial void OnIslandEnd(long island) =>
        Run(nameof(OnIslandEnd), () => IslandEnded?.Invoke(island));

    partial void OnIslandWeather(long island, string weather) =>
        Run(nameof(OnIslandWeather), () => IslandWeatherArrived?.Invoke(island, weather ?? ""));

    partial void OnIslandGround(long island, string ground) =>
        Run(nameof(OnIslandGround), () => IslandGroundArrived?.Invoke(island, ground ?? ""));

    partial void OnIslandHour(long island, float shift) =>
        Run(nameof(OnIslandHour), () => IslandHourArrived?.Invoke(island, shift));

    partial void OnIslandCleared(long island, int count) =>
        Run(nameof(OnIslandCleared), () => IslandClearedArrived?.Invoke(island, count));

    partial void OnIslandSized(long island, string size, float[] frame) =>
        Run(nameof(OnIslandSized), () => IslandSizedArrived?.Invoke(island, size ?? "", frame ?? []));

    partial void OnIslandOutOfReach() =>
        Run(nameof(OnIslandOutOfReach), () => IslandOutOfReach?.Invoke());

    partial void OnLeftAway(int pawn) => Run(nameof(OnLeftAway), () => LeftAwayArrived?.Invoke(pawn));

    partial void OnReturned(int pawn) => Run(nameof(OnReturned), () => ReturnedArrived?.Invoke(pawn));

    partial void OnPiecesPlaced(long island, int tag, long[] ids, string[] keys, float[] numbers) =>
        Run(nameof(OnPiecesPlaced), () => PiecesPlaced?.Invoke(island, tag, ids, keys, numbers));

    partial void OnPiecesMoved(long island, int tag, long[] ids, float[] numbers) =>
        Run(nameof(OnPiecesMoved), () => PiecesMoved?.Invoke(island, tag, ids, numbers));

    partial void OnPiecesRemoved(long island, int tag, long[] ids) =>
        Run(nameof(OnPiecesRemoved), () => PiecesRemoved?.Invoke(island, tag, ids));

    partial void OnBuildRefused(int tag, string reason) =>
        Run(nameof(OnBuildRefused), () => BuildRefused?.Invoke(tag, reason));

    // An array sent empty comes as none at all.
    partial void OnAccountFavourites(string[] keys) =>
        Run(nameof(OnAccountFavourites), () => AccountFavouritesArrived?.Invoke(keys ?? []));

    partial void OnAccountRecent(string[] keys) =>
        Run(nameof(OnAccountRecent), () => AccountRecentArrived?.Invoke(keys ?? []));

    partial void OnIslandBackups(long island, int saved, int pieces, string[] notes, string[] weathers, long[] numbers) =>
        Run(nameof(OnIslandBackups), () => IslandBackupsArrived?.Invoke(island, saved, pieces, notes, weathers, numbers));

    partial void OnIslandBroughtBack(long island) =>
        Run(nameof(OnIslandBroughtBack), () => IslandBroughtBack?.Invoke(island));

    partial void OnSavedGroups(long[] ids, string[] names, string[] covers, float[] numbers) =>
        Run(nameof(OnSavedGroups), () => SavedGroupsArrived?.Invoke(ids, names, covers, numbers));

    partial void OnGroupPieces(long group, string[] keys, float[] numbers) =>
        Run(nameof(OnGroupPieces), () => GroupPiecesArrived?.Invoke(group, keys, numbers));

    partial void OnIslandAccess(long island, string access, bool arrival, string[] barred, string[] names, bool coBuildersAlone) =>
        Run(nameof(OnIslandAccess), () => IslandAccessArrived?.Invoke(island, access ?? "", arrival, barred, names, coBuildersAlone));

    partial void OnIslandPeople(long island, long[] players, string[] names, long[] roles) =>
        Run(nameof(OnIslandPeople), () => IslandPeopleArrived?.Invoke(island, players, names, roles));

    partial void OnRoleOnIsland(long island, string owner, int role, bool mayBuild) =>
        Run(nameof(OnRoleOnIsland), () => RoleArrived?.Invoke(island, owner ?? "", role, mayBuild));

    partial void OnIslandList(string[] owners, string[] names, string[] weathers, string[] locations, long[] numbers) =>
        Run(nameof(OnIslandList), () => IslandListArrived?.Invoke(owners, names, weathers, locations, numbers));

    partial void OnOnlinePlayers(long[] players, string[] names) =>
        Run(nameof(OnOnlinePlayers), () => OnlinePlayersArrived?.Invoke(players, names));

    partial void OnInvited(string owner, string name) => Run(nameof(OnInvited), () => InvitedArrived?.Invoke(owner ?? "", name ?? ""));

    partial void OnIslandCoBuilders(long island, string[] accounts, string[] names, long[] online) =>
        Run(nameof(OnIslandCoBuilders), () => CoBuildersArrived?.Invoke(island, accounts, names, online));

    partial void OnSentHome(string owner, string reason) =>
        Run(nameof(OnSentHome), () => SentHomeArrived?.Invoke(owner ?? "", reason ?? ""));

    partial void OnGuidesSeen(string[] guides) => Run(nameof(OnGuidesSeen), () => GuidesSeenArrived?.Invoke(guides ?? []));

    private void Run(string name, Action work)
    {
        try
        {
            work();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] {Handler} failed.", name);
        }
    }
}
