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

    public event Action<PlayerId>? UndoAsked;

    public event Action<PlayerId>? RedoAsked;

    public event Action<PlayerId, int>? GroundReported;

    public event Action<PlayerId, bool>? FlyingAsked;

    partial void OnAskIsland(RpcContext context, int pawn) => Run(nameof(OnAskIsland), () => IslandAsked?.Invoke(context.Sender, pawn));

    partial void OnPlacePieces(RpcContext context, int tag, string[] keys, float[] numbers) =>
        Run(nameof(OnPlacePieces), () => PiecesPlaceAsked?.Invoke(context.Sender, tag, keys, numbers));

    partial void OnMovePieces(RpcContext context, int tag, long[] ids, float[] numbers) =>
        Run(nameof(OnMovePieces), () => PiecesMoveAsked?.Invoke(context.Sender, tag, ids, numbers));

    partial void OnRemovePieces(RpcContext context, int tag, long[] ids) =>
        Run(nameof(OnRemovePieces), () => PiecesRemoveAsked?.Invoke(context.Sender, tag, ids));

    partial void OnUndo(RpcContext context) => Run(nameof(OnUndo), () => UndoAsked?.Invoke(context.Sender));

    partial void OnRedo(RpcContext context) => Run(nameof(OnRedo), () => RedoAsked?.Invoke(context.Sender));

    partial void OnReportGround(RpcContext context, int pawn) =>
        Run(nameof(OnReportGround), () => GroundReported?.Invoke(context.Sender, pawn));

    partial void OnSetFlying(RpcContext context, bool flying) => Run(nameof(OnSetFlying), () => FlyingAsked?.Invoke(context.Sender, flying));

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
