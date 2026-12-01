using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using Microsoft.Extensions.Logging;
using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Islands;

// The island in this game: asks the server for it after every new pawn, hands what the server says to the model, and
// tells the server once the ground stands so the player may walk.
[Service]
internal sealed partial class IslandWorld(ILocalProps props, PawnWatch pawn, RpcHandlers rpc, ILogger logger) : IBuildLink
{
    // The game stands solid props again 5 seconds after a new pawn, and one that stood sooner blocks nothing: the
    // ground is not said to stand before that, with a second to spare.
    private const float GroundSettleSeconds = 6f;

    // The server is asked again this often while the island has not come: an answer can be lost to a failed read.
    private const float AskAgainSeconds = 5f;

    private IslandModel? _model;

    private PieceMeasures? _measures;

    // The pawn (PawnWatch.Number) the server was last asked for, and the one whose ground was reported.
    private int _askedFor;
    private int _groundReportedFor;
    private float _askedAt;

    // A part of the island the server is sending did not read: what came is not the whole island.
    private bool _arrivalBroken;

    public PieceCatalogue Catalogue { get; } = PieceCatalogue.LoadShipped();

    public PieceMeasures Measures => _measures ??= new PieceMeasures(props, Catalogue);

    public IslandModel Model => _model ??= new IslandModel(props, Catalogue, Measures, this);

    // The server refused a change, or the island cannot be reached from where the character is.
    public event Action<BuildRefusal>? Refused;

    public event Action? OutOfReach;

    public void PlacePieces(int tag, string[] keys, float[] numbers) => rpc.SendPlacePieces(tag, keys, numbers);

    public void MovePieces(int tag, long[] ids, float[] numbers) => rpc.SendMovePieces(tag, ids, numbers);

    public void RemovePieces(int tag, long[] ids) => rpc.SendRemovePieces(tag, ids);

    // The server heard that the ground stands for the pawn the game has now: it lets the player walk.
    public bool HasReportedGround => _groundReportedFor == pawn.Number;

    private void Start()
    {
        rpc.IslandBegan += OnBegan;
        rpc.IslandPiecesArrived += OnPiecesArrived;
        rpc.IslandEnded += OnEnded;
        rpc.IslandOutOfReach += OnOutOfReach;
        rpc.PiecesPlaced += OnPlaced;
        rpc.PiecesMoved += OnMoved;
        rpc.PiecesRemoved += OnRemoved;
        rpc.BuildRefused += OnRefused;
    }

    private void Stop()
    {
        rpc.IslandBegan -= OnBegan;
        rpc.IslandPiecesArrived -= OnPiecesArrived;
        rpc.IslandEnded -= OnEnded;
        rpc.IslandOutOfReach -= OnOutOfReach;
        rpc.PiecesPlaced -= OnPlaced;
        rpc.PiecesMoved -= OnMoved;
        rpc.PiecesRemoved -= OnRemoved;
        rpc.BuildRefused -= OnRefused;
        _model?.Clear();
    }

    // An island of which a part did not read is not taken for whole: what is missing would come down. It stays
    // incomplete, and the server is asked again.
    private void OnEnded(long island)
    {
        if (!_arrivalBroken)
            Model.End(island);
    }

    private void OnOutOfReach() => OutOfReach?.Invoke();

    private void OnRemoved(long island, int tag, long[] ids) => Model.OnRemoved(island, tag, ids ?? []);

    [UpdateOrder(10)]
    private void Update()
    {
        if (!pawn.InWorld)
            return;

        if (pawn.Number != _askedFor)
        {
            _askedFor = pawn.Number;
            Model.Expect();
            Ask();
        }
        else if (!Model.IsComplete && Time.Elapsed - _askedAt >= AskAgainSeconds)
        {
            Ask();
        }

        if (_groundReportedFor != pawn.Number && Model.IsComplete && pawn.HasSettled(GroundSettleSeconds) && Model.GroundStands)
        {
            _groundReportedFor = pawn.Number;
            rpc.SendReportGround(pawn.Number);
        }
    }

    private void Ask()
    {
        _askedAt = Time.Elapsed;
        rpc.SendAskIsland(pawn.Number);
    }

    private void OnBegan(long island, float[] numbers, int mostPieces, bool mayBuild)
    {
        if (!IslandFrame.TryRead(numbers, out var frame))
        {
            logger.LogError("[CyrodiilCreative] The server sent island #{Island} with a frame of {Count} numbers that does not read.", island, numbers.Length);
            _arrivalBroken = true;
            return;
        }

        _arrivalBroken = false;
        Model.Begin(island, frame, mostPieces, mayBuild);
    }

    private void OnPiecesArrived(long island, long[] ids, string[] keys, float[] numbers)
    {
        if (TryRead(ids, keys, numbers, out var spots))
            Model.AddArriving(island, ids, keys, spots);
        else
            _arrivalBroken = true;
    }

    private void OnPlaced(long island, int tag, long[] ids, string[] keys, float[] numbers)
    {
        if (TryRead(ids, keys, numbers, out var spots))
            Model.OnPlaced(island, tag, ids, keys, spots);
    }

    private void OnMoved(long island, int tag, long[] ids, float[] numbers)
    {
        if (TryRead(ids, null, numbers, out var spots))
            Model.OnMoved(island, tag, ids ?? [], spots);
    }

    private void OnRefused(int tag, string reason)
    {
        Model.OnRefused(tag);
        if (!Enum.TryParse<BuildRefusal>(reason, out var refusal))
        {
            logger.LogError("[CyrodiilCreative] The server refused a change for '{Reason}', which is no reason this build knows.", reason);
            refusal = BuildRefusal.Malformed;
        }

        Refused?.Invoke(refusal);
    }

    // The platform hands over an array sent empty as none at all.
    private bool TryRead(long[]? ids, string[]? keys, float[]? numbers, out PieceSpot[] spots)
    {
        var count = ids?.Length ?? 0;
        if ((keys is null || keys.Length == count) && PieceWire.TryRead(numbers, count, out spots))
            return true;

        logger.LogError("[CyrodiilCreative] The server sent {Ids} pieces with {Keys} keys and {Numbers} numbers, which is not {PerPiece} numbers a piece.",
            count, keys?.Length ?? count, numbers?.Length ?? 0, PieceWire.NumbersPerPiece);
        spots = [];
        return false;
    }
}
