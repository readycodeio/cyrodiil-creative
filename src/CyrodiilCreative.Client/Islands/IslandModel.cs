using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.Props;

namespace CyrodiilCreative.Client.Islands;

// The island as this game shows it: its slab and its pieces, each a mesh this game alone stands, since a prop the
// server places for everyone would stand in every player's world. The server sends the island whole after every load
// and then only what changes. What the builder does shows at once, ahead of the server's answer: a piece placed stands
// under an id of this game's own until the server gives it one, and a change the server refuses is taken back.
// Game thread only.
internal sealed class IslandModel(ILocalProps props, PieceCatalogue catalogue, IBuildLink link)
{
    // A light of the catalogue's own hangs this far over its piece's origin, so the ground under a fire is lit too.
    private const float LightOverOrigin = 40f;

    // How bright a light is for its reach: an eighth of a candela for each of the game's units it reaches.
    private const float CandelasPerCentimetre = 1f / 8f / BuildGrid.CentimetresPerUnit;

    // A small light casts no shadows: a room of candles would cost the game a shadow pass each.
    private const float ShadowsFromReach = 600f;

    // A fire is aimed at when the crosshair's line passes this near the middle of its flames, which burn this far over
    // its origin, at its scale.
    private const float FlameRadius = 45f;
    private const float FlameMiddle = 30f;

    private readonly Dictionary<long, LocalPiece> _pieces = [];

    private readonly Dictionary<LocalPropHandle, long> _idOfHandle = [];

    // Pieces known but not stood yet: an island is stood a few pieces a frame, so a big one does not stop the game.
    private readonly Queue<long> _toStand = new();

    // The island as the server is sending it, between its beginning and its end.
    private Dictionary<long, LocalPiece>? _arriving;

    private readonly Dictionary<int, long[]> _pendingPlaces = [];

    private readonly Dictionary<int, LocalPiece[]> _pendingRemovals = [];

    private readonly Dictionary<int, LocalPiece[]> _pendingMoves = [];

    // Pieces removed again before the server gave them an id: taken away as soon as it does.
    private readonly HashSet<long> _doomed = [];

    // Pieces the crosshair's line cannot hit, having no mesh: the fires. They are found by how near the line passes.
    private readonly HashSet<long> _unseen = [];

    private LocalPropHandle? _slab;

    private long _lastOwnId;

    private int _lastTag;

    public long IslandId { get; private set; }

    public IslandFrame? Frame { get; private set; }

    public int MostPieces { get; private set; }

    public bool MayBuild { get; private set; }

    // The server has sent the island whole since the game last asked.
    public bool IsComplete { get; private set; }

    public int Count => _pieces.Count;

    public int WaitingToStand => _toStand.Count;

    public event Action? Changed;

    // A piece this game stood ahead of the server's answer has the server's id from now: the old id, then the new.
    public event Action<long, long>? Renamed;

    // The ground stands in this game, with its collision: a solid mesh has no actor until the game lets it.
    public bool GroundStands => _slab is { } slab && props.TryLocate(slab, out _, out _);

    public bool IsSlab(LocalPropHandle handle) => _slab == handle;

    public IReadOnlyCollection<LocalPiece> Pieces => _pieces.Values;

    public bool TryFind(long id, [NotNullWhen(true)] out LocalPiece? piece) => _pieces.TryGetValue(id, out piece);

    public bool TryFind(LocalPropHandle handle, [NotNullWhen(true)] out LocalPiece? piece)
    {
        piece = null;
        return _idOfHandle.TryGetValue(handle, out var id) && _pieces.TryGetValue(id, out piece);
    }

    // The piece without a mesh that the line from the origin along the direction passes nearest its start, within the
    // reach: the crosshair on a fire.
    public bool TryFindOnLine(Vector3 origin, Vector3 direction, float reach, [NotNullWhen(true)] out LocalPiece? found)
    {
        found = null;
        if (Frame is not { } frame)
            return false;

        var nearest = reach;
        foreach (var id in _unseen)
        {
            if (!_pieces.TryGetValue(id, out var piece) || piece.Handle is null)
                continue;

            var middle = frame.ToWorld(piece.Spot.Position) + new Vector3(0f, 0f, FlameMiddle * piece.Spot.Scale);
            var along = Vector3.Dot(middle - origin, direction);
            if (along < 0f || along > nearest || Vector3.Distance(origin + direction * along, middle) > FlameRadius * piece.Spot.Scale)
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
        if (_pieces.TryGetValue(id, out var piece) && piece.Handle is null && !_toStand.Contains(id))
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
            _arriving[ids[index]] = new LocalPiece(ids[index], keys[index], spots[index], null);
    }

    // The island has arrived: what stands and is still on it stays as it is (a mesh this game stood survives a load),
    // what is no longer on it comes down, and the rest is stood.
    public void End(long island)
    {
        if (_arriving is not { } arriving || island != IslandId)
            return;

        _arriving = null;
        ForgetPending();
        foreach (var piece in _pieces.Values.ToList())
        {
            if (!arriving.ContainsKey(piece.Id))
                Drop(piece.Id);
        }

        foreach (var piece in arriving.Values)
            Set(piece.Id, piece.Key, piece.Spot, atOnce: false);

        IsComplete = true;
        Changed?.Invoke();
    }

    // The game asks the server for the island anew (a new pawn): what it holds is not the whole island until the
    // server has sent it again.
    public void Expect() => IsComplete = false;

    // Everything of the island this game shows comes down.
    public void Clear()
    {
        foreach (var piece in _pieces.Values)
            TakeDown(piece);

        _pieces.Clear();
        _idOfHandle.Clear();
        _unseen.Clear();
        _toStand.Clear();
        _arriving = null;
        ForgetPending();
        if (_slab is { } slab)
            props.Remove(slab);

        _slab = null;
        Frame = null;
        IslandId = 0;
        IsComplete = false;
        Changed?.Invoke();
    }

    // Stands some of the pieces that wait, at most this many.
    public void StandWaiting(int most)
    {
        var stood = 0;
        while (stood < most && _toStand.TryDequeue(out var id))
        {
            if (!_pieces.TryGetValue(id, out var piece) || piece.Handle is not null)
                continue;

            Stand(piece);
            stood++;
        }
    }

    // A new piece of the builder's own: it stands at once, and the server is asked. Null when its key names no asset.
    // It blocks the way or not as the catalogue says of its kind.
    public long? Place(string key, PieceSpot spot)
    {
        if (Frame is null || !catalogue.TryFind(key, out var entry))
            return null;

        spot = spot with { Collides = entry.Collides };
        var id = --_lastOwnId;
        Set(id, key, spot, atOnce: true);
        var tag = ++_lastTag;
        _pendingPlaces[tag] = [id];
        link.PlacePieces(tag, [key], PieceWire.Write([spot]));
        Changed?.Invoke();
        return id;
    }

    // New pieces stood together, as one change: copies of what stands, each blocking the way or not as its spot says.
    // Their ids, of this game's own until the server names them. Empty when a key names no asset.
    public IReadOnlyList<long> PlaceMany(IReadOnlyList<string> keys, IReadOnlyList<PieceSpot> spots)
    {
        if (Frame is null || keys.Count == 0 || keys.Count != spots.Count || keys.Any(key => !catalogue.Holds(key)))
            return [];

        var ids = new long[keys.Count];
        for (var index = 0; index < keys.Count; index++)
        {
            ids[index] = --_lastOwnId;
            Set(ids[index], keys[index], spots[index], atOnce: true);
        }

        var tag = ++_lastTag;
        _pendingPlaces[tag] = ids;
        link.PlacePieces(tag, keys.ToArray(), PieceWire.Write(spots.ToArray()));
        Changed?.Invoke();
        return ids;
    }

    // Pieces the server knows moved together, as one change: they move at once, and the server is asked. Those that
    // stand as asked already are left out. False when none moved.
    public bool MoveMany(IReadOnlyList<long> ids, IReadOnlyList<PieceSpot> spots)
    {
        var before = new List<LocalPiece>();
        var moved = new List<long>();
        var to = new List<PieceSpot>();
        for (var index = 0; index < ids.Count; index++)
        {
            if (ids[index] < 0 || !_pieces.TryGetValue(ids[index], out var piece) || piece.Spot == spots[index])
                continue;

            before.Add(piece with { Handle = null, Light = null });
            moved.Add(ids[index]);
            to.Add(spots[index]);
        }

        if (moved.Count == 0)
            return false;

        var tag = ++_lastTag;
        _pendingMoves[tag] = before.ToArray();
        for (var index = 0; index < moved.Count; index++)
            Set(moved[index], before[index].Key, to[index], atOnce: true);

        link.MovePieces(tag, moved.ToArray(), PieceWire.Write(to));
        Changed?.Invoke();
        return true;
    }

    // Pieces the server knows taken away together, as one change.
    public bool RemoveMany(IReadOnlyList<long> ids)
    {
        var gone = new List<LocalPiece>();
        foreach (var id in ids)
        {
            if (id >= 0 && _pieces.TryGetValue(id, out var piece))
                gone.Add(piece with { Handle = null, Light = null });
        }

        if (gone.Count == 0)
            return false;

        foreach (var piece in gone)
            Drop(piece.Id);

        var tag = ++_lastTag;
        _pendingRemovals[tag] = gone.ToArray();
        link.RemovePieces(tag, gone.Select(piece => piece.Id).ToArray());
        Changed?.Invoke();
        return true;
    }

    // A piece shown somewhere else for a moment, while the builder drags it: its mesh moves, the island's own record of
    // it does not, and nothing is asked of the server.
    public void Preview(long id, PieceSpot spot)
    {
        if (Frame is not { } frame || !_pieces.TryGetValue(id, out var piece) || piece.Handle is not { } handle)
            return;

        var at = frame.ToWorld(spot.Position);
        props.Move(handle, at, spot.Rotation);
        if (piece.Light is { } light)
            props.Move(light, at + new Vector3(0f, 0f, LightOverOrigin), Vector3.Zero);
    }

    // The piece shown where the island has it again.
    public void Unpreview(long id)
    {
        if (_pieces.TryGetValue(id, out var piece))
            Preview(id, piece.Spot);
    }

    // The builder takes a piece away: it goes at once, and the server is asked.
    public bool Remove(long id)
    {
        if (!_pieces.TryGetValue(id, out var piece))
            return false;

        Drop(id);
        if (id < 0)
        {
            // The server has not named it yet: it is taken away as soon as it has.
            _doomed.Add(id);
        }
        else
        {
            var tag = ++_lastTag;
            _pendingRemovals[tag] = [piece with { Handle = null }];
            link.RemovePieces(tag, [id]);
        }

        Changed?.Invoke();
        return true;
    }

    // The builder moves a piece the server knows: it moves at once, and the server is asked.
    public bool Move(long id, PieceSpot spot)
    {
        if (id < 0 || !_pieces.TryGetValue(id, out var piece) || piece.Spot == spot)
            return false;

        var tag = ++_lastTag;
        _pendingMoves[tag] = [piece with { Handle = null }];
        Set(id, piece.Key, spot, atOnce: true);
        link.MovePieces(tag, [id], PieceWire.Write([spot]));
        Changed?.Invoke();
        return true;
    }

    // Pieces stand on the island from now. With the builder's own tag they are the ones this game stood ahead, which
    // take the server's ids.
    public void OnPlaced(long island, int tag, long[] ids, string[] keys, PieceSpot[] spots)
    {
        if (island != IslandId)
            return;

        _pendingPlaces.Remove(tag, out var own);
        for (var index = 0; index < ids.Length; index++)
        {
            if (own is not null && index < own.Length)
            {
                var ownId = own[index];
                if (_doomed.Remove(ownId))
                {
                    var again = ++_lastTag;
                    _pendingRemovals[again] = [];
                    link.RemovePieces(again, [ids[index]]);
                    continue;
                }

                if (_pieces.Remove(ownId, out var stood))
                {
                    Rename(stood, ids[index], spots[index]);
                    continue;
                }
            }

            Set(ids[index], keys[index], spots[index], atOnce: false);
        }

        Changed?.Invoke();
    }

    public void OnMoved(long island, long[] ids, PieceSpot[] spots)
    {
        if (island != IslandId)
            return;

        for (var index = 0; index < ids.Length; index++)
        {
            if (_pieces.TryGetValue(ids[index], out var piece))
                Set(piece.Id, piece.Key, spots[index], atOnce: true);
        }

        Settle(_pendingMoves, ids);
        Changed?.Invoke();
    }

    public void OnRemoved(long island, long[] ids)
    {
        if (island != IslandId)
            return;

        foreach (var id in ids)
            Drop(id);

        Settle(_pendingRemovals, ids);
        Changed?.Invoke();
    }

    // The server did not make the change with this tag: what this game showed ahead of it is taken back. False for a tag
    // that showed nothing ahead (an undo, or a change already settled).
    public bool OnRefused(int tag)
    {
        var known = false;
        if (_pendingPlaces.Remove(tag, out var placed))
        {
            known = true;
            foreach (var id in placed)
            {
                _doomed.Remove(id);
                Drop(id);
            }
        }

        if (_pendingRemovals.Remove(tag, out var removed))
        {
            known = true;
            foreach (var piece in removed)
                Set(piece.Id, piece.Key, piece.Spot, atOnce: true);
        }

        if (_pendingMoves.Remove(tag, out var moved))
        {
            known = true;
            foreach (var piece in moved.Where(piece => _pieces.ContainsKey(piece.Id)))
                Set(piece.Id, piece.Key, piece.Spot, atOnce: true);
        }

        if (known)
            Changed?.Invoke();
        return known;
    }

    // The piece under this id is this key standing so, from now: stood, moved or stood anew as it takes.
    private void Set(long id, string key, PieceSpot spot, bool atOnce)
    {
        if (_pieces.TryGetValue(id, out var current))
        {
            if (current.Key == key && current.Spot == spot)
                return;

            // A mesh is moved where it stands. Another mesh, another size, or one that blocks the way where it did not,
            // is stood anew.
            if (current.Handle is { } handle && current.Key == key && current.Spot.Scale == spot.Scale
                && current.Spot.Collides == spot.Collides && Frame is { } frame)
            {
                var at = frame.ToWorld(spot.Position);
                props.Move(handle, at, spot.Rotation);
                if (current.Light is { } light)
                    props.Move(light, at + new Vector3(0f, 0f, LightOverOrigin), Vector3.Zero);

                _pieces[id] = current with { Spot = spot };
                return;
            }

            TakeDown(current);
        }

        var piece = new LocalPiece(id, key, spot, null);
        _pieces[id] = piece;
        if (catalogue.TryFind(key, out var entry) && entry.Light is not null)
            _unseen.Add(id);

        if (atOnce)
            Stand(piece);
        else
            _toStand.Enqueue(id);
    }

    // The piece this game stood ahead takes the server's id, and stands as the server says where the two differ.
    private void Rename(LocalPiece stood, long id, PieceSpot spot)
    {
        if (stood.Handle is { } handle)
            _idOfHandle[handle] = id;

        if (_unseen.Remove(stood.Id))
            _unseen.Add(id);

        Renamed?.Invoke(stood.Id, id);

        _pieces[id] = stood with { Id = id };
        Set(id, stood.Key, spot, atOnce: true);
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

    // A change the server made needs no taking back any more: its record goes once every piece it named has been heard of.
    private static void Settle(Dictionary<int, LocalPiece[]> pending, long[] ids)
    {
        foreach (var (tag, pieces) in pending.ToList())
        {
            if (pieces.All(piece => ids.Contains(piece.Id)))
                pending.Remove(tag);
        }
    }

    // After a load the server's island is the truth: what this game showed ahead of an answer is forgotten.
    private void ForgetPending()
    {
        foreach (var id in _pieces.Keys.Where(id => id < 0).ToList())
            Drop(id);

        _pendingPlaces.Clear();
        _pendingRemovals.Clear();
        _pendingMoves.Clear();
        _doomed.Clear();
    }
}
