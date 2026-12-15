using CyrodiilCreative.Common;
using Microsoft.Extensions.Logging;
using ReadyM.Api.Idents;
using ReadyM.Relay.Server.Sdk.Rpc;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Server.Network;

// Raises what the games ask, so this class knows nothing of islands. A handler that throws is logged under the message
// that brought it and the rest of the tick goes on. An array a game sent empty comes as none at all.
[RpcHandlersFor(typeof(CreativeContracts))]
internal sealed partial class RpcHandlers(ILogger logger)
{
    public event Action<PlayerId, int>? IslandAsked;

    public event Action<PlayerId, int, string[]?, float[]?>? PiecesPlaceAsked;

    public event Action<PlayerId, int, long[]?, float[]?>? PiecesMoveAsked;

    public event Action<PlayerId, int, long[]?>? PiecesRemoveAsked;

    public event Action<PlayerId>? AllPiecesRemoveAsked;

    public event Action<PlayerId>? UndoAsked;

    public event Action<PlayerId>? RedoAsked;

    public event Action<PlayerId, int>? GroundReported;

    public event Action<PlayerId, bool>? FlyingAsked;

    public event Action<PlayerId>? ReturnAsked;

    public event Action<PlayerId, string?>? WeatherAsked;

    public event Action<PlayerId, string?>? GroundAsked;

    public event Action<PlayerId, string?>? HourAsked;

    public event Action<PlayerId, string?>? SizeAsked;

    public event Action<PlayerId, string?>? LocationAsked;

    public event Action<PlayerId, long, float[]?>? ReferenceClearAsked;

    public event Action<PlayerId>? ReferencesRestoreAsked;

    public event Action<PlayerId, string?, bool>? FavouriteAsked;

    public event Action<PlayerId>? BackupsAsked;

    public event Action<PlayerId, int, string?>? BackupSaveAsked;

    public event Action<PlayerId, int>? BackupClearAsked;

    public event Action<PlayerId, int>? BackupBringBackAsked;

    public event Action<PlayerId, string?, long[]?, float[]?, string?>? GroupSaveAsked;

    public event Action<PlayerId, long, string?>? GroupRenameAsked;

    public event Action<PlayerId, long>? GroupDeleteAsked;

    public event Action<PlayerId, long>? GroupPiecesAsked;

    public event Action<PlayerId, string?>? AccessAsked;

    public event Action<PlayerId, long>? SendHomeAsked;

    public event Action<PlayerId, long>? BarAsked;

    public event Action<PlayerId, string?>? UnbarAsked;

    public event Action<PlayerId, float>? ArrivalSetAsked;

    public event Action<PlayerId>? ArrivalResetAsked;

    public event Action<PlayerId>? IslandsAsked;

    public event Action<PlayerId, string?>? VisitAsked;

    public event Action<PlayerId>? GoHomeAsked;

    public event Action<PlayerId, long>? InviteAsked;

    public event Action<PlayerId, long, bool>? CoBuilderAsked;

    public event Action<PlayerId, string?>? CoBuilderRemoveAsked;

    public event Action<PlayerId, bool>? CoBuildersAloneAsked;

    public event Action<PlayerId, string?>? GuideSeen;

    partial void OnAskIsland(RpcContext context, int pawn) => Run(nameof(OnAskIsland), () => IslandAsked?.Invoke(context.Sender, pawn));

    partial void OnPlacePieces(RpcContext context, int tag, string[] keys, float[] numbers) =>
        Run(nameof(OnPlacePieces), () => PiecesPlaceAsked?.Invoke(context.Sender, tag, keys, numbers));

    partial void OnMovePieces(RpcContext context, int tag, long[] ids, float[] numbers) =>
        Run(nameof(OnMovePieces), () => PiecesMoveAsked?.Invoke(context.Sender, tag, ids, numbers));

    partial void OnRemovePieces(RpcContext context, int tag, long[] ids) =>
        Run(nameof(OnRemovePieces), () => PiecesRemoveAsked?.Invoke(context.Sender, tag, ids));

    partial void OnRemoveAllPieces(RpcContext context) => Run(nameof(OnRemoveAllPieces), () => AllPiecesRemoveAsked?.Invoke(context.Sender));

    partial void OnUndo(RpcContext context) => Run(nameof(OnUndo), () => UndoAsked?.Invoke(context.Sender));

    partial void OnRedo(RpcContext context) => Run(nameof(OnRedo), () => RedoAsked?.Invoke(context.Sender));

    partial void OnReportGround(RpcContext context, int pawn) =>
        Run(nameof(OnReportGround), () => GroundReported?.Invoke(context.Sender, pawn));

    partial void OnSetFlying(RpcContext context, bool flying) => Run(nameof(OnSetFlying), () => FlyingAsked?.Invoke(context.Sender, flying));

    partial void OnReturnToIsland(RpcContext context) => Run(nameof(OnReturnToIsland), () => ReturnAsked?.Invoke(context.Sender));

    partial void OnSetWeather(RpcContext context, string weather) => Run(nameof(OnSetWeather), () => WeatherAsked?.Invoke(context.Sender, weather));

    partial void OnSetGround(RpcContext context, string ground) => Run(nameof(OnSetGround), () => GroundAsked?.Invoke(context.Sender, ground));

    partial void OnSetHour(RpcContext context, string hour) => Run(nameof(OnSetHour), () => HourAsked?.Invoke(context.Sender, hour));

    partial void OnSetSize(RpcContext context, string size) => Run(nameof(OnSetSize), () => SizeAsked?.Invoke(context.Sender, size));

    partial void OnSetLocation(RpcContext context, string location) => Run(nameof(OnSetLocation), () => LocationAsked?.Invoke(context.Sender, location));

    partial void OnClearReference(RpcContext context, long reference, float[] at) =>
        Run(nameof(OnClearReference), () => ReferenceClearAsked?.Invoke(context.Sender, reference, at));

    partial void OnRestoreReferences(RpcContext context) => Run(nameof(OnRestoreReferences), () => ReferencesRestoreAsked?.Invoke(context.Sender));

    partial void OnSetFavourite(RpcContext context, string key, bool on) =>
        Run(nameof(OnSetFavourite), () => FavouriteAsked?.Invoke(context.Sender, key, on));

    partial void OnAskBackups(RpcContext context) => Run(nameof(OnAskBackups), () => BackupsAsked?.Invoke(context.Sender));

    partial void OnSaveBackup(RpcContext context, int slot, string note) =>
        Run(nameof(OnSaveBackup), () => BackupSaveAsked?.Invoke(context.Sender, slot, note));

    partial void OnClearBackup(RpcContext context, int slot) => Run(nameof(OnClearBackup), () => BackupClearAsked?.Invoke(context.Sender, slot));

    partial void OnBringBackBackup(RpcContext context, int slot) =>
        Run(nameof(OnBringBackBackup), () => BackupBringBackAsked?.Invoke(context.Sender, slot));

    partial void OnSaveGroup(RpcContext context, string name, long[] ids, float[] shape, string cover) =>
        Run(nameof(OnSaveGroup), () => GroupSaveAsked?.Invoke(context.Sender, name, ids, shape, cover));

    partial void OnRenameGroup(RpcContext context, long group, string name) =>
        Run(nameof(OnRenameGroup), () => GroupRenameAsked?.Invoke(context.Sender, group, name));

    partial void OnDeleteGroup(RpcContext context, long group) => Run(nameof(OnDeleteGroup), () => GroupDeleteAsked?.Invoke(context.Sender, group));

    partial void OnAskGroupPieces(RpcContext context, long group) =>
        Run(nameof(OnAskGroupPieces), () => GroupPiecesAsked?.Invoke(context.Sender, group));

    partial void OnSetAccess(RpcContext context, string access) => Run(nameof(OnSetAccess), () => AccessAsked?.Invoke(context.Sender, access));

    partial void OnSendHome(RpcContext context, long player) => Run(nameof(OnSendHome), () => SendHomeAsked?.Invoke(context.Sender, player));

    partial void OnBar(RpcContext context, long player) => Run(nameof(OnBar), () => BarAsked?.Invoke(context.Sender, player));

    partial void OnUnbar(RpcContext context, string account) => Run(nameof(OnUnbar), () => UnbarAsked?.Invoke(context.Sender, account));

    partial void OnSetArrival(RpcContext context, float yaw) => Run(nameof(OnSetArrival), () => ArrivalSetAsked?.Invoke(context.Sender, yaw));

    partial void OnResetArrival(RpcContext context) => Run(nameof(OnResetArrival), () => ArrivalResetAsked?.Invoke(context.Sender));

    partial void OnAskIslands(RpcContext context) => Run(nameof(OnAskIslands), () => IslandsAsked?.Invoke(context.Sender));

    partial void OnVisit(RpcContext context, string owner) => Run(nameof(OnVisit), () => VisitAsked?.Invoke(context.Sender, owner));

    partial void OnGoHome(RpcContext context) => Run(nameof(OnGoHome), () => GoHomeAsked?.Invoke(context.Sender));

    partial void OnInvite(RpcContext context, long player) => Run(nameof(OnInvite), () => InviteAsked?.Invoke(context.Sender, player));

    partial void OnSetCoBuilder(RpcContext context, long player, bool on) =>
        Run(nameof(OnSetCoBuilder), () => CoBuilderAsked?.Invoke(context.Sender, player, on));

    partial void OnRemoveCoBuilder(RpcContext context, string account) =>
        Run(nameof(OnRemoveCoBuilder), () => CoBuilderRemoveAsked?.Invoke(context.Sender, account));

    partial void OnSetCoBuildersAlone(RpcContext context, bool alone) =>
        Run(nameof(OnSetCoBuildersAlone), () => CoBuildersAloneAsked?.Invoke(context.Sender, alone));

    partial void OnSeenGuide(RpcContext context, string guide) => Run(nameof(OnSeenGuide), () => GuideSeen?.Invoke(context.Sender, guide));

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
