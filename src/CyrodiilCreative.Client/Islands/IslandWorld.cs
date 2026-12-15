using System.Numerics;
using CyrodiilCreative.Client.Network;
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
internal sealed partial class IslandWorld(ILocalProps props, ILocalSky sky, PawnWatch pawn, RpcHandlers rpc, ILogger logger) : IBuildLink
{
    // The game stands solid props again 5 seconds after a new pawn, and one that stood sooner blocks nothing: the
    // ground is not said to stand before that, with a second to spare.
    private const float GroundSettleSeconds = 6f;

    // An island with no slab stands on the game's own land, which comes with the load. Where the game finds no
    // landscape under the island's origin (a place whose ground is a mesh of the game's, not its terrain), the land is
    // taken to stand once the pawn has been in the world this long: nobody is held in the air for good.
    private const float LandSettleSeconds = 20f;

    // The server is asked again this often while the island has not come: an answer can be lost to a failed read.
    private const float AskAgainSeconds = 5f;

    // How often the pieces that stand are counted while the island rises.
    private const float RisingCheckSeconds = 0.25f;

    private float _risingCheckedAt = float.MinValue;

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

    public IslandModel Model => _model ??= new IslandModel(props, Catalogue, Measures, this, sky);

    // The server refused a change, or the island cannot be reached from where the character is.
    public event Action<BuildRefusal>? Refused;

    public event Action? OutOfReach;

    // A backup was brought back on the island: its changes have all come, and the island rises again.
    public event Action? BroughtBack;

    // The game asks the server for its island anew, for a new pawn (a load, a reconnect): what the server told for the
    // pawn before may be of another connection, and it is told again with the island.
    public event Action? AskedAnew;

    // The server said what the player is on the island the game shows, and whether they may build there now.
    public event Action<long, string, IslandRole, bool>? RoleSet;

    public void PlacePieces(int tag, string[] keys, float[] numbers) => rpc.SendPlacePieces(tag, keys, numbers);

    public void MovePieces(int tag, long[] ids, float[] numbers) => rpc.SendMovePieces(tag, ids, numbers);

    public void RemovePieces(int tag, long[] ids) => rpc.SendRemovePieces(tag, ids);

    // The owner takes every piece off the island. Nothing shows ahead of the server's answer, which is one change.
    public void RemoveAllPieces() => rpc.SendRemoveAllPieces();

    // The server heard that the ground stands for the pawn the game has now: it lets the player walk.
    public bool HasReportedGround => _groundReportedFor == pawn.Number;

    // The pawn the server left where its player's own travel took it, off the island (LeftAway), 0 for none. The game's
    // own land is its ground there, so it walks as one whose island's ground stands.
    public int LeftAwayFor { get; private set; }

    // The player's character is off the island (IslandShape.IsOff), as the flight last saw it: they travelled by the
    // game's map or flew away. Not while nothing says where it is.
    public bool IsOff { get; private set; }

    // Where the character stands in the world, null for none. The flight says it every frame, which reads it anyway.
    public void SeeCharacter(Vector3? at) => IsOff = at is { } place && Model.Frame is { } frame && frame.Shape.IsOff(frame.ToLocal(place));

    private void Start()
    {
        rpc.LeftAwayArrived += OnLeftAway;
        rpc.IslandBegan += OnBegan;
        rpc.IslandPiecesArrived += OnPiecesArrived;
        rpc.IslandEnded += OnEnded;
        rpc.IslandOutOfReach += OnOutOfReach;
        rpc.IslandWeatherArrived += OnWeather;
        rpc.IslandGroundArrived += OnGround;
        rpc.IslandHourArrived += OnHour;
        rpc.IslandClearedArrived += OnCleared;
        rpc.IslandSizedArrived += OnSized;
        rpc.PiecesPlaced += OnPlaced;
        rpc.PiecesMoved += OnMoved;
        rpc.PiecesRemoved += OnRemoved;
        rpc.BuildRefused += OnRefused;
        rpc.IslandBroughtBack += OnBroughtBack;
        rpc.RoleArrived += OnRole;
    }

    private void Stop()
    {
        rpc.LeftAwayArrived -= OnLeftAway;
        rpc.RoleArrived -= OnRole;
        rpc.IslandBroughtBack -= OnBroughtBack;
        rpc.IslandBegan -= OnBegan;
        rpc.IslandPiecesArrived -= OnPiecesArrived;
        rpc.IslandEnded -= OnEnded;
        rpc.IslandOutOfReach -= OnOutOfReach;
        rpc.IslandWeatherArrived -= OnWeather;
        rpc.IslandGroundArrived -= OnGround;
        rpc.IslandHourArrived -= OnHour;
        rpc.IslandClearedArrived -= OnCleared;
        rpc.IslandSizedArrived -= OnSized;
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

    // Said of a pawn that is gone already (another load since), it is nothing to the one there is.
    private void OnLeftAway(int pawnNumber)
    {
        if (pawnNumber != pawn.Number)
            return;

        LeftAwayFor = pawnNumber;
        _groundReportedFor = pawnNumber;
    }

    private void OnWeather(long island, string weather) => Model.SetWeather(island, weather);

    private void OnGround(long island, string ground) => Model.SetGround(island, ground);

    private void OnHour(long island, float shift) => Model.SetHourShift(island, shift);

    private void OnCleared(long island, int count) => Model.SetCleared(island, count);

    private void OnSized(long island, string size, float[] numbers)
    {
        if (IslandFrame.TryRead(numbers, out var frame))
            Model.SetSize(island, size, frame);
        else
            logger.LogError("[CyrodiilCreative] The server sent island #{Island} at a size whose frame of {Count} numbers does not read.", island, numbers.Length);
    }

    // A role this build does not know is taken for a guest's, who builds nothing.
    private void OnRole(long island, string owner, int role, bool mayBuild)
    {
        var known = VisitWire.TryReadRole(role, out var read) ? read : IslandRole.Guest;
        if (Model.SetRole(island, owner, known, mayBuild && known != IslandRole.Guest))
            RoleSet?.Invoke(island, owner, known, Model.MayBuild);
    }

    // The owner holds the island in a weather, by the server's key, or gives it back to the game's own (empty).
    public void SetWeather(string weather) => rpc.SendSetWeather(weather);

    // The owner lays the island's slab with a ground, by its key, or makes it plain again (empty).
    public void SetGround(string ground) => rpc.SendSetGround(ground);

    // The owner makes the island smaller or larger, by a key (IslandSizes).
    public void SetSize(string size) => rpc.SendSetSize(size);

    // The owner sets the island's time of day, by its key, or gives it the world's time again (empty).
    public void SetHour(string hour) => rpc.SendSetHour(hour);

    // A builder clears a reference of the game's own world (WorldRefs), by its ref id and where the line through their
    // screen hit it, in the island's own measures. Nothing shows ahead of the server's answer: only the server takes a
    // reference out of the island's world.
    public void ClearReference(uint refId, Vector3 at) => rpc.SendClearReference(refId, [at.X, at.Y, at.Z]);

    // The owner brings back everything cleared at the location the island stands at.
    public void RestoreReferences() => rpc.SendRestoreReferences();

    // The owner moves the island to another location, by its key, or back to from scratch (empty): the server has the
    // game of everyone on it load there.
    public void SetLocation(string location) => rpc.SendSetLocation(location);

    private void OnRemoved(long island, int tag, long[] ids) => Model.OnRemoved(island, tag, ids ?? []);

    private void OnBroughtBack(long island)
    {
        if (island != Model.IslandId)
            return;

        Model.RiseAgain();
        BroughtBack?.Invoke();
    }

    [UpdateOrder(10)]
    private void Update()
    {
        if (!pawn.InWorld)
            return;

        if (pawn.Number != _askedFor)
        {
            _askedFor = pawn.Number;
            Model.Expect();
            AskedAnew?.Invoke();
            Ask();
        }
        else if (!Model.IsComplete && Time.Elapsed - _askedAt >= AskAgainSeconds)
        {
            Ask();
        }

        Model.SettleSlab();
        if (Model.IsRising && Time.Elapsed - _risingCheckedAt >= RisingCheckSeconds)
        {
            _risingCheckedAt = Time.Elapsed;
            Model.CheckRising(Time.Elapsed, pawn.HasSettled(GroundSettleSeconds));
        }

        // Walking waits for the whole island, not the slab alone: a floor not yet risen is air.
        if (_groundReportedFor != pawn.Number && Model.IsComplete && !Model.IsRising && pawn.HasSettled(GroundSettleSeconds)
            && (Model.GroundStands || (!Model.HasSlab && pawn.HasSettled(LandSettleSeconds))))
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

    // A role this build does not know is taken for a guest's, as with RoleOnIsland.
    private void OnBegan(long island, float[] numbers, string location, int mostPieces, int role, bool mayBuild)
    {
        if (!IslandFrame.TryRead(numbers, out var frame))
        {
            logger.LogError("[CyrodiilCreative] The server sent island #{Island} with a frame of {Count} numbers that does not read.", island, numbers.Length);
            _arrivalBroken = true;
            return;
        }

        _arrivalBroken = false;
        var known = VisitWire.TryReadRole(role, out var read) ? read : IslandRole.Guest;
        Model.Begin(island, frame, mostPieces, known, mayBuild && known != IslandRole.Guest, location);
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
