using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.Props;

namespace CyrodiilCreative.Client.Islands;

// The island as this game shows it: the slab, and a mesh of this game's own for every piece (a prop the server placed
// for everyone would stand in every player's world). Which pieces show, and where, is the draft's to say (IslandDraft):
// what the server holds with the builder's unanswered changes over it. This class stands, moves and takes down the
// meshes as the draft changes, asks the server what the draft has to ask, and finds the piece a line of the screen is
// on. Game thread only.
internal sealed class IslandModel(ILocalProps props, PieceCatalogue catalogue, PieceMeasures measures, IBuildLink link)
{
    // A light of the catalogue's own hangs this far over its piece's origin, so the ground under a fire is lit too.
    private const float LightOverOrigin = 40f;

    // How bright a light is for its reach: an eighth of a candela for each of the game's units it reaches.
    private const float CandelasPerCentimetre = 1f / 8f / BuildGrid.CentimetresPerUnit;

    // A small light casts no shadows: a room of candles would cost the game a shadow pass each.
    private const float ShadowsFromReach = 600f;

    private readonly IslandDraft _draft = new();

    private readonly Dictionary<long, LocalPiece> _pieces = [];

    private readonly Dictionary<LocalPropHandle, long> _idOfHandle = [];

    // The island as the server is sending it, between its beginning and its end.
    private List<DraftPiece>? _arriving;

    // Pieces the game's own line through the screen cannot hit: a fire, which has no mesh, and a piece that is walked
    // through, which the game stands without collision. They are found by their boxes.
    private readonly HashSet<long> _unseen = [];

    private LocalPropHandle? _slab;

    public long IslandId { get; private set; }

    public IslandFrame? Frame { get; private set; }

    public int MostPieces { get; private set; }

    public bool MayBuild { get; private set; }

    // The server has sent the island whole since the game last asked.
    public bool IsComplete { get; private set; }

    public int Count => _pieces.Count;

    public event Action? Changed;

    // A piece the builder stood ahead of the server's answer has the server's id from now: the old id, then the new.
    public event Action<long, long>? Renamed;

    // The ground stands in this game, with its collision: a solid mesh has no actor until the game lets it.
    public bool GroundStands => _slab is { } slab && props.TryLocate(slab, out _, out _);

    public IReadOnlyCollection<LocalPiece> Pieces => _pieces.Values;

    public bool TryFind(long id, [NotNullWhen(true)] out LocalPiece? piece) => _pieces.TryGetValue(id, out piece);

    public bool TryFind(LocalPropHandle handle, [NotNullWhen(true)] out LocalPiece? piece)
    {
        piece = null;
        return _idOfHandle.TryGetValue(handle, out var id) && _pieces.TryGetValue(id, out piece);
    }

    // The piece a line of the screen is on, within the reach: the mesh the game's line hit first, or a piece that line
    // cannot hit (a fire, a piece walked through) which it comes to before that.
    public bool TryFindAimed(ScreenTrace trace, float reach, [NotNullWhen(true)] out LocalPiece? piece)
    {
        var within = trace.Hit == ScreenHit.Nothing ? reach : Vector3.Distance(trace.Origin, trace.Location);
        if (TryFindOnLine(trace.Origin, trace.Direction, within, out piece))
            return true;

        piece = null;
        return trace.Hit == ScreenHit.LocalProp && TryFind(trace.Prop, out piece);
    }

    // The piece the game's line cannot hit whose box the line from the origin along the direction comes into first,
    // within the reach.
    public bool TryFindOnLine(Vector3 origin, Vector3 direction, float reach, [NotNullWhen(true)] out LocalPiece? found)
    {
        found = null;
        if (Frame is not { } frame)
            return false;

        var nearest = reach;
        foreach (var id in _unseen)
        {
            if (!_pieces.TryGetValue(id, out var piece) || piece.Handle is null || !measures.TryMeasure(piece.Key, piece.Spot.Scale, out var box))
                continue;

            var entry = box.FindEntry(origin - frame.ToWorld(piece.Spot.Position), direction, piece.Spot.Rotation);
            if (entry is not { } along || along > nearest)
                continue;

            nearest = along;
            found = piece;
        }

        return found is not null;
    }

    // The builder takes a piece in hand to carry it somewhere else: its mesh comes down, the piece stays the island's.
    public bool Lift(long id)
    {
        if (id < 0 || !_pieces.TryGetValue(id, out var piece) || piece.Handle is null)
            return false;

        TakeDown(piece);
        _pieces[id] = piece with { Handle = null, Light = null };
        return true;
    }

    // A piece lifted and not moved stands where it stood.
    public void PutBack(long id)
    {
        if (_pieces.TryGetValue(id, out var piece) && piece.Handle is null)
            Stand(piece);
    }

    // The server begins to send an island. Another island, or the same one somewhere else in the world, and nothing of
    // what stood stays.
    public void Begin(long island, IslandFrame frame, int mostPieces, bool mayBuild)
    {
        if (island != IslandId || frame != Frame)
            Clear();

        IslandId = island;
        Frame = frame;
        MostPieces = mostPieces;
        MayBuild = mayBuild;
        IsComplete = false;
        _arriving = [];
        _slab ??= props.Place(new Prop(IslandShape.SlabAsset, frame.ToWorld(frame.Shape.SlabCenter), Vector3.Zero, frame.Shape.SlabScale), collides: true);
    }

    public void AddArriving(long island, long[] ids, string[] keys, PieceSpot[] spots)
    {
        if (_arriving is null || island != IslandId)
            return;

        for (var index = 0; index < ids.Length; index++)
            _arriving.Add(new DraftPiece(ids[index], keys[index], spots[index]));
    }

    // The island has arrived: what stands and is still on it stays as it is (a mesh this game stood survives a load),
    // what is no longer on it comes down, and the rest is stood.
    public void End(long island)
    {
        if (_arriving is not { } arriving || island != IslandId)
            return;

        _arriving = null;
        IsComplete = true;
        Apply(_draft.Reset(arriving));
    }

    // The game asks the server for the island anew (a new pawn): what it holds is not the whole island until the
    // server has sent it again.
    public void Expect() => IsComplete = false;

    // Everything of the island this game shows comes down.
    public void Clear()
    {
        _arriving = null;
        Frame = null;
        IslandId = 0;
        MostPieces = 0;
        MayBuild = false;
        IsComplete = false;
        if (_slab is { } slab)
            props.Remove(slab);

        _slab = null;
        Apply(_draft.Reset([]));
    }

    // A new piece of the builder's own: it stands at once, and the server is asked. Null when its key names no asset.
    // It blocks the way or not as the catalogue says of its kind.
    public long? Place(string key, PieceSpot spot)
    {
        if (!catalogue.TryFind(key, out var entry))
            return null;

        var ids = PlaceMany([key], [spot with { Collides = entry.Collides }]);
        return ids.Count == 0 ? null : ids[0];
    }

    // New pieces stood together, as one change: copies of what stands, each blocking the way or not as its spot says.
    // Their ids, of this game's own until the server names them. Empty when a key names no asset.
    public IReadOnlyList<long> PlaceMany(IReadOnlyList<string> keys, IReadOnlyList<PieceSpot> spots)
    {
        if (Frame is null || keys.Count == 0 || keys.Count != spots.Count || keys.Any(key => !catalogue.Holds(key)))
            return [];

        Apply(_draft.Place(keys, spots, out var ids));
        return ids;
    }

    public bool Move(long id, PieceSpot spot) => MoveMany([id], [spot]);

    // Pieces moved together, as one change: they move at once, and the server is asked. Those that stand as asked
    // already are left out. False when none moved.
    public bool MoveMany(IReadOnlyList<long> ids, IReadOnlyList<PieceSpot> spots) => TryApply(_draft.Move(ids, spots));

    public bool Remove(long id) => RemoveMany([id]);

    // Pieces taken away together, as one change: they go at once, and the server is asked. False when none stood.
    public bool RemoveMany(IReadOnlyList<long> ids) => TryApply(_draft.Remove(ids));

    // A piece shown somewhere else for a moment, while the builder drags it: its mesh moves, the island's own record of
    // it does not, and nothing is asked of the server.
    public void Preview(long id, PieceSpot spot)
    {
        if (Frame is not { } frame || !_pieces.TryGetValue(id, out var piece) || piece.Handle is not { } handle)
            return;

        MoveMesh(handle, piece.Light, frame.ToWorld(spot.Position), spot.Rotation);
    }

    // The piece shown where the island has it again.
    public void Unpreview(long id)
    {
        if (_pieces.TryGetValue(id, out var piece))
            Preview(id, piece.Spot);
    }

    // What the server says of the island's pieces. Tag: the builder's own when the server answers a change of theirs.
    public void OnPlaced(long island, int tag, long[] ids, string[] keys, PieceSpot[] spots)
    {
        if (island == IslandId)
            Apply(_draft.OnPlaced(tag, ids, keys, spots));
    }

    public void OnMoved(long island, int tag, long[] ids, PieceSpot[] spots)
    {
        if (island == IslandId)
            Apply(_draft.OnMoved(tag, ids, spots));
    }

    public void OnRemoved(long island, int tag, long[] ids)
    {
        if (island == IslandId)
            Apply(_draft.OnRemoved(tag, ids));
    }

    // The server did not make the change with this tag: what this game showed ahead of it is taken back. False for a
    // tag that showed nothing ahead (an undo, or a change answered already).
    public bool OnRefused(int tag) => TryApply(_draft.OnRefused(tag));

    private bool TryApply(DraftOutcome? outcome)
    {
        if (outcome is null)
            return false;

        Apply(outcome);
        return true;
    }

    // The meshes follow the draft, the server is asked what the draft has to ask, and then whoever listens is told.
    private void Apply(DraftOutcome outcome)
    {
        foreach (var (was, now) in outcome.Renamed)
            Rename(was, now);

        foreach (var id in outcome.Touched)
        {
            if (_draft.TryFind(id, out var piece))
                Show(piece);
            else
                Drop(id);
        }

        foreach (var ask in outcome.ToSend)
            Send(ask);

        foreach (var (was, now) in outcome.Renamed)
            Renamed?.Invoke(was, now);

        Changed?.Invoke();
    }

    private void Send(DraftAsk ask)
    {
        switch (ask.Kind)
        {
            case DraftKind.Place:
                link.PlacePieces(ask.Tag, ask.Keys, PieceWire.Write(ask.Spots));
                break;
            case DraftKind.Move:
                link.MovePieces(ask.Tag, ask.Ids, PieceWire.Write(ask.Spots));
                break;
            case DraftKind.Remove:
                link.RemovePieces(ask.Tag, ask.Ids);
                break;
        }
    }

    // The piece shows as the draft has it: stood, moved or stood anew as it takes.
    private void Show(DraftPiece shown)
    {
        if (_pieces.TryGetValue(shown.Id, out var current))
        {
            if (current.Key == shown.Key && current.Spot == shown.Spot)
                return;

            // A mesh is moved where it stands. Another mesh, another size, or one that blocks the way where it did not,
            // is stood anew.
            if (current.Handle is { } handle && current.Key == shown.Key && current.Spot.Scale == shown.Spot.Scale
                && current.Spot.Collides == shown.Spot.Collides && Frame is { } frame)
            {
                MoveMesh(handle, current.Light, frame.ToWorld(shown.Spot.Position), shown.Spot.Rotation);
                _pieces[shown.Id] = current with { Spot = shown.Spot };
                return;
            }

            TakeDown(current);
        }

        var piece = new LocalPiece(shown.Id, shown.Key, shown.Spot, null);
        _pieces[shown.Id] = piece;
        if (catalogue.TryFind(shown.Key, out var entry) && (entry.IsFlame || !shown.Spot.Collides))
            _unseen.Add(shown.Id);
        else
            _unseen.Remove(shown.Id);

        Stand(piece);
    }

    // The mesh the builder stood ahead is the piece the server named, from now.
    private void Rename(long was, long now)
    {
        if (!_pieces.Remove(was, out var stood))
            return;

        _pieces[now] = stood with { Id = now };
        if (stood.Handle is { } handle)
            _idOfHandle[handle] = now;

        if (_unseen.Remove(was))
            _unseen.Add(now);
    }

    private void Stand(LocalPiece piece)
    {
        if (Frame is not { } frame || !catalogue.TryFind(piece.Key, out var entry))
            return;

        var at = frame.ToWorld(piece.Spot.Position);
        var handle = props.Place(new Prop(entry.Asset, at, piece.Spot.Rotation, piece.Spot.Scale), collides: piece.Spot.Collides);
        LocalPropHandle? light = entry.Light is { } glow
            ? props.PlaceLight(new PropLight(at + new Vector3(0f, 0f, LightOverOrigin), glow.Red, glow.Green, glow.Blue,
                glow.Reach * CandelasPerCentimetre, glow.Reach, glow.Reach >= ShadowsFromReach))
            : null;
        _pieces[piece.Id] = piece with { Handle = handle, Light = light };
        _idOfHandle[handle] = piece.Id;
    }

    private void MoveMesh(LocalPropHandle handle, LocalPropHandle? light, Vector3 at, Vector3 rotation)
    {
        props.Move(handle, at, rotation);
        if (light is { } glow)
            props.Move(glow, at + new Vector3(0f, 0f, LightOverOrigin), Vector3.Zero);
    }

    private void TakeDown(LocalPiece piece)
    {
        if (piece.Light is { } light)
            props.Remove(light);

        if (piece.Handle is not { } handle)
            return;

        props.Remove(handle);
        _idOfHandle.Remove(handle);
    }

    private void Drop(long id)
    {
        _unseen.Remove(id);
        if (_pieces.Remove(id, out var piece))
            TakeDown(piece);
    }
}
