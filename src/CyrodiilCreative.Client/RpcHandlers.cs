using CyrodiilCreative.Common;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client;

// What the server says is raised as events, so the services act on it without needing each other, and send through
// this class.
[RpcHandlersFor(typeof(CreativeContracts))]
internal sealed partial class RpcHandlers
{
    public event Action<long, float[], int, bool>? IslandBegan;

    public event Action<long, long[], string[], float[]>? IslandPiecesArrived;

    public event Action<long>? IslandEnded;

    public event Action? IslandOutOfReach;

    public event Action<long, int, long[], string[], float[]>? PiecesPlaced;

    public event Action<long, int, long[], float[]>? PiecesMoved;

    public event Action<long, int, long[]>? PiecesRemoved;

    public event Action<int, string>? BuildRefused;

    partial void OnIslandBegin(long island, float[] frame, int mostPieces, bool mayBuild) => IslandBegan?.Invoke(island, frame, mostPieces, mayBuild);

    partial void OnIslandPieces(long island, long[] ids, string[] keys, float[] numbers) => IslandPiecesArrived?.Invoke(island, ids, keys, numbers);

    partial void OnIslandEnd(long island) => IslandEnded?.Invoke(island);

    partial void OnIslandOutOfReach() => IslandOutOfReach?.Invoke();

    partial void OnPiecesPlaced(long island, int tag, long[] ids, string[] keys, float[] numbers) => PiecesPlaced?.Invoke(island, tag, ids, keys, numbers);

    partial void OnPiecesMoved(long island, int tag, long[] ids, float[] numbers) => PiecesMoved?.Invoke(island, tag, ids, numbers);

    partial void OnPiecesRemoved(long island, int tag, long[] ids) => PiecesRemoved?.Invoke(island, tag, ids);

    partial void OnBuildRefused(int tag, string reason) => BuildRefused?.Invoke(tag, reason);
}
