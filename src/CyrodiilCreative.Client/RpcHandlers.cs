using CyrodiilCreative.Common;
using Microsoft.Extensions.Logging;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client;

// What the server says is raised as events, so the services act on it without needing each other, and send through
// this class. A handler that throws is logged under the message that brought it, and the frame goes on.
[RpcHandlersFor(typeof(CreativeContracts))]
internal sealed partial class RpcHandlers(ILogger logger)
{
    public event Action<long, float[], int, bool>? IslandBegan;

    public event Action<long, long[], string[], float[]>? IslandPiecesArrived;

    public event Action<long>? IslandEnded;

    public event Action? IslandOutOfReach;

    public event Action<long, int, long[], string[], float[]>? PiecesPlaced;

    public event Action<long, int, long[], float[]>? PiecesMoved;

    public event Action<long, int, long[]>? PiecesRemoved;

    public event Action<int, string>? BuildRefused;

    partial void OnIslandBegin(long island, float[] frame, int mostPieces, bool mayBuild) =>
        Run(nameof(OnIslandBegin), () => IslandBegan?.Invoke(island, frame, mostPieces, mayBuild));

    partial void OnIslandPieces(long island, long[] ids, string[] keys, float[] numbers) =>
        Run(nameof(OnIslandPieces), () => IslandPiecesArrived?.Invoke(island, ids, keys, numbers));

    partial void OnIslandEnd(long island) =>
        Run(nameof(OnIslandEnd), () => IslandEnded?.Invoke(island));

    partial void OnIslandOutOfReach() =>
        Run(nameof(OnIslandOutOfReach), () => IslandOutOfReach?.Invoke());

    partial void OnPiecesPlaced(long island, int tag, long[] ids, string[] keys, float[] numbers) =>
        Run(nameof(OnPiecesPlaced), () => PiecesPlaced?.Invoke(island, tag, ids, keys, numbers));

    partial void OnPiecesMoved(long island, int tag, long[] ids, float[] numbers) =>
        Run(nameof(OnPiecesMoved), () => PiecesMoved?.Invoke(island, tag, ids, numbers));

    partial void OnPiecesRemoved(long island, int tag, long[] ids) =>
        Run(nameof(OnPiecesRemoved), () => PiecesRemoved?.Invoke(island, tag, ids));

    partial void OnBuildRefused(int tag, string reason) =>
        Run(nameof(OnBuildRefused), () => BuildRefused?.Invoke(tag, reason));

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
