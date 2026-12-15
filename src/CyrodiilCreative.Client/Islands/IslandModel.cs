using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Common.Players;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.Props;

namespace CyrodiilCreative.Client.Islands;

// The island as this game shows it: the slab, where the island has one (from scratch: IslandLocations), and a mesh of
// this game's own for every piece (a prop the server placed
// for everyone would stand in every player's world). Which pieces show, and where, is the draft's to say (IslandDraft):
// what the server holds with the builder's unanswered changes over it. This class stands, moves and takes down the
// meshes as the draft changes, asks the server what the draft has to ask, and finds the piece a line of the screen is
// on. Game thread only.
internal sealed class IslandModel(ILocalProps props, PieceCatalogue catalogue, PieceMeasures measures, IBuildLink link, ILocalSky sky)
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

    // Pieces the game's own line through the screen cannot hit: a fire, which has no mesh, a piece that is walked
    // through, which the game stands without collision, and one whose mesh has no simple collision in the game itself
    // (the catalogue says which). They are found by their boxes. No other piece is: the line through an arch would find
    // the arch's box.
    private readonly HashSet<long> _unseen = [];

    private LocalPropHandle? _slab;

    // The slab of the island's size before, until the one of its size now stands in this game.
    private LocalPropHandle? _leavingSlab;

    // What each size would make of the island (Sizes), null once its pieces or its size changed.
    private IslandSizeRoom[]? _sizes;

    public long IslandId { get; private set; }

    public IslandFrame? Frame { get; private set; }

    public int MostPieces { get; private set; }

    // The player may build on it now: its owner, or a co-builder while the owner is on it.
    public bool MayBuild { get; private set; }

    // What the player is on the island, and its owner's nickname (empty while the server has not said it), as the server
    // says them with the island and whenever they change.
    public IslandRole Role { get; private set; }

    public string OwnerName { get; private set; } = "";

    // The weather the island is held in, by the server's key: empty for the game's own.
    public string Weather { get; private set; } = "";

    // The ground the island's slab is laid with, by its key (IslandGrounds): empty for the plain slab.
    public string Ground { get; private set; } = IslandGrounds.Plain;

    // How big the island is, by its key (IslandSizes): empty for the usual size.
    public string Size { get; private set; } = IslandSizes.Usual;

    // Every size the island can have, with how many of its pieces would stand outside of it. None before it has a frame.
    public IReadOnlyList<IslandSizeRoom> Sizes => _sizes ??= FindSizes();

    // How many hours the island's sky is ahead of the world's clock (IslandHours): none for the world's own time.
    public float HourShift { get; private set; } = IslandHours.NoShift;

    // The location the island stands at, by its key (IslandLocations): empty for from scratch, on its slab.
    public string Location { get; private set; } = IslandLocations.Scratch;

    // How many references of the game's own world the island stands without at its location, by its builders' doing
    // (WorldRefs), as the server says it.
    public int Cleared { get; private set; }

    // The server has sent the island whole since the game last asked.
    public bool IsComplete { get; private set; }

    // How long, once the pawn has settled, the platform may raise no piece before the island counts as risen anyway: a
    // piece whose asset names no mesh never stands.
    public const float RisingStallSeconds = 3f;

    // The island's pieces that stand in this game: the platform raises them a few a frame after a load, nearest first.
    public int Standing { get; private set; }

    // Until the island has arrived and every piece of it stands (or none has risen for RisingStallSeconds): building and
    // walking wait, as a click could reach through a piece not yet standing.
    public bool IsRising { get; private set; } = true;

    // When a piece last rose, from the first count on: null until then.
    private float? _risenAt;

    // The pieces seen standing since the island began to rise, so each count asks the platform only about the others.
    private readonly HashSet<long> _risen = [];

    public int Count => _pieces.Count;

    // How many placings of the builder's own this game has made since it started, whatever became of them after: the
    // page's checklist ticks "Place a piece" on it.
    public int Placings { get; private set; }

    public event Action? Changed;

    // A piece the builder stood ahead of the server's answer has the server's id from now: the old id, then the new.
    public event Action<long, long>? Renamed;

    // The island stands on a slab of its own: from scratch alone.
    public bool HasSlab => IslandLocations.HasSlab(Location);

    // How far over a location's spot the land is looked for, where it is not under it, and how far from the spot one
    // may stand and still be at it, both in centimetres.
    public const float LandLookHeight = 3_000f;
    public const float SpotReach = 200f;

    // The ground stands in this game, with its collision: the slab, a solid mesh that has no actor until the game lets
    // it. An island with no slab stands on the game's own land: that is there once the game finds the landscape at
    // the island's origin, a spot on the ground or near it. It is looked for from where an arrival stands, a step over
    // the spot, down as far as a flyer's landing looks, and where it is not there, over the arrival (TryFindLandOver).
    // Not from higher than that: the game's line goes on beneath only so many things that stand on the land, and what
    // the builder stood over the spot would use them up.
    public bool GroundStands => _slab is { } slab
        ? props.TryLocate(slab, out _, out _)
        : Frame is { } frame && !HasSlab
            && (props.TryFindGround(frame.Origin.X, frame.Origin.Y, frame.Origin.Z + IslandLocations.ArrivalLift, FlightRules.LandingReach, out _)
                || TryFindLandOver(frame.Origin + new Vector3(0f, 0f, IslandLocations.ArrivalLift), out _));

    // The land over one whose feet are at the island's own spot, where the spot lies beneath it: a location's spot can
    // be a map marker's, whose height is the marker's own and not the ground's (IslandLocations), and an arrival let go
    // under the land would fall out of the world. Only at the spot, where the server stands an arrival, and on an
    // island with no slab: one who flew under the land elsewhere, to build there, is under it by choice.
    public bool TryFindLandOver(Vector3 feet, out float landZ)
    {
        landZ = 0f;
        if (Frame is not { } frame || HasSlab)
            return false;

        var top = frame.Origin.Z + LandLookHeight;
        return MathF.Abs(feet.X - frame.Origin.X) <= SpotReach && MathF.Abs(feet.Y - frame.Origin.Y) <= SpotReach && feet.Z < top
            && props.TryFindGround(frame.Origin.X, frame.Origin.Y, top, top - feet.Z, out landZ);
    }

    public IReadOnlyCollection<LocalPiece> Pieces => _pieces.Values;

    public bool TryFind(long id, [NotNullWhen(true)] out LocalPiece? piece) => _pieces.TryGetValue(id, out piece);

    public bool TryFind(LocalPropHandle handle, [NotNullWhen(true)] out LocalPiece? piece)
    {
        piece = null;
        return _idOfHandle.TryGetValue(handle, out var id) && _pieces.TryGetValue(id, out piece);
    }

    // How far beside a piece the line may pass and still find it, as an angle at the eye: about twice the ring round the
    // crosshair. The game's line hits a mesh's simple collision alone, and a candelabra's is a pole 36 cm wide: seen
    // from a few metres, in third person, the crosshair has to stand on it to the pixel.
    public const float NearDegrees = 2f;

    // And never farther beside it than this, in centimetres: from far off, as in the view from above, two degrees are
    // metres, and a click on the bare ground beside a wall would be a click on the wall.
    public const float MostNear = 60f;

    private static readonly float NearSlope = MathF.Tan(NearDegrees * MathF.PI / 180f);

    // The piece a line of the screen is on, within the reach: the mesh the game's line hit first, or a piece that line
    // cannot hit (a fire, a piece walked through, a shrub) which it comes to before that. Where the line hit no piece at
    // all (the slab, the world, nothing), the piece it passes through the box of, or passes close by, before that.
    public bool TryFindAimed(ScreenTrace trace, float reach, [NotNullWhen(true)] out LocalPiece? piece)
    {
        var within = trace.Hit == ScreenHit.Nothing ? reach : Vector3.Distance(trace.Origin, trace.Location);
        if (TryFindOnLine(trace.Origin, trace.Direction, within, out piece))
            return true;

        if (trace.Hit == ScreenHit.LocalProp && TryFind(trace.Prop, out piece))
            return true;

        return TryFindNear(trace.Origin, trace.Direction, within, out piece);
    }

    // The piece a line that hit none comes nearest to, within the reach: first one whose own box the line passes
    // through (the mesh has no collision there, or the box is roomier than the mesh), else one whose box it passes
    // within NearDegrees of, and of several the first it comes to. Never a piece the eye is inside the box of: a
    // builder in a house's shell who aims at the floor does not mean the house.
    private bool TryFindNear(Vector3 origin, Vector3 direction, float reach, [NotNullWhen(true)] out LocalPiece? found)
    {
        found = null;
        if (Frame is not { } frame)
            return false;

        var nearest = reach;
        var through = false;
        foreach (var piece in _pieces.Values)
        {
            if (piece.Handle is null || !measures.TryMeasure(piece.Key, piece.Spot.Scale, out var box))
                continue;

            // Most pieces are nowhere near the line: a ball round the piece tells so without turning its box.
            var from = origin - frame.ToWorld(piece.Spot.Position);
            var along = -Vector3.Dot(from, direction);
            var ball = MathF.Max(box.Min.Length(), box.Max.Length());
            var room = MathF.Min(NearSlope * MathF.Max(along, 0f), MostNear);
            var beside = MathF.Sqrt(MathF.Max(0f, from.LengthSquared() - along * along));
            if (along < -ball || along - ball > nearest || beside > ball + room)
                continue;

            var entry = box.FindEntry(from, direction, piece.Spot.Rotation);
            var isThrough = entry is not null;
            entry ??= new PieceBox(box.Min - new Vector3(room), box.Max + new Vector3(room)).FindEntry(from, direction, piece.Spot.Rotation);
            if (entry is not { } at || at <= 0f || at > reach || (through && !isThrough) || (through == isThrough && at > nearest))
                continue;

            nearest = at;
            through = isThrough;
            found = piece;
        }

        return found is not null;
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

    // The server begins to send an island, and says what the player is on it and the location it stands at. Another
    // island, or the same one somewhere else in the world, and nothing of what stood stays. Only an island from scratch
    // has a slab: anywhere else the game's own land is its ground.
    public void Begin(long island, IslandFrame frame, int mostPieces, IslandRole role, bool mayBuild, string location = IslandLocations.Scratch)
    {
        if (island != IslandId || frame != Frame || location != Location)
            Clear();

        IslandId = island;
        Frame = frame;
        Location = location;
        MostPieces = mostPieces;
        Role = role;
        MayBuild = mayBuild;
        IsComplete = false;
        _arriving = [];
        _sizes = null;
        if (HasSlab)
            _slab ??= PlaceSlab(frame);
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

    // The weather the server says this island is held in.
    public void SetWeather(long island, string weather)
    {
        if (island == IslandId)
            Weather = weather;
    }

    // The ground the server says this island's slab is laid with. A key this build does not know is the plain slab's.
    public void SetGround(long island, string ground)
    {
        var known = IslandGrounds.IsKnown(ground) ? ground : IslandGrounds.Plain;
        if (island != IslandId || known == Ground)
            return;

        Ground = known;
        LayGround();
    }

    // How big the server says this island is now, and its frame so. The island keeps its middle and its pieces: a new slab
    // is laid, and the old one goes once that stands (SettleSlab), so nobody on it falls between the two. A key this
    // build does not know is the usual size's: the frame is what counts.
    public void SetSize(long island, string size, IslandFrame frame)
    {
        if (island != IslandId || Frame is null)
            return;

        Size = IslandSizes.IsKnown(size) ? size : IslandSizes.Usual;
        _sizes = null;
        if (frame == Frame)
            return;

        Frame = frame;
        if (_slab is { } slab)
        {
            // Changed again before the last one's slab stood: that one never carried anybody, and the one that does stays.
            if (_leavingSlab is null)
                _leavingSlab = slab;
            else
                props.Remove(slab);

            _slab = PlaceSlab(frame);
            LayGround();
        }

        Changed?.Invoke();
    }

    // Every frame: the slab of the size before goes as the new one stands.
    public void SettleSlab()
    {
        if (_leavingSlab is not { } leaving || _slab is not { } slab || !props.TryLocate(slab, out _, out _))
            return;

        props.Remove(leaving);
        _leavingSlab = null;
    }

    private LocalPropHandle PlaceSlab(IslandFrame frame) =>
        props.Place(new Prop(IslandShape.SlabAsset, frame.ToWorld(frame.Shape.SlabCenter), Vector3.Zero, frame.Shape.SlabScale), collides: true);

    private IslandSizeRoom[] FindSizes()
    {
        if (Frame is not { } frame)
            return [];

        var usual = IslandSizes.UsualOf(frame.Shape, Size);
        return [.. IslandSizes.All.Select(size =>
        {
            var shape = IslandSizes.Of(usual, size.Key);
            return new IslandSizeRoom(size.Key, shape.Side, IslandSizes.CountOutside(shape, _pieces.Values.Select(piece => piece.Spot.Position)));
        })];
    }

    // How far ahead of the world's clock the server says this island's sky is: this game shows its sky so from now.
    // What is no shift is taken for none, the world's own time.
    public void SetHourShift(long island, float shift)
    {
        var known = IslandHours.IsShift(shift) ? shift : IslandHours.NoShift;
        if (island != IslandId || known == HourShift)
            return;

        HourShift = known;
        sky.ShiftHour(known);
    }

    // How many references of the game's world the server says this island stands without.
    public void SetCleared(long island, int count)
    {
        if (island == IslandId)
            Cleared = Math.Max(0, count);
    }

    // The slab drawn in the island's ground, or in its own grey. The platform keeps a surface through loads: it is laid
    // as the ground changes alone. A slab is stood anew only after Clear, which makes the ground plain.
    private void LayGround()
    {
        if (_slab is not { } slab)
            return;

        if (IslandGrounds.TryFind(Ground, out var ground))
            props.SetSurface(slab, IslandGrounds.SurfaceOf(ground));
        else
            props.ClearSurface(slab);
    }

    // What the server says the player is on this island, and whether they may build there now. False for another island.
    public bool SetRole(long island, string owner, IslandRole role, bool mayBuild)
    {
        if (island != IslandId || Frame is null)
            return false;

        OwnerName = owner;
        Role = role;
        MayBuild = mayBuild;
        return true;
    }

    // The game asks the server for the island anew (a new pawn): what it holds is not the whole island until the
    // server has sent it again, and its solid pieces stand again.
    public void Expect()
    {
        IsComplete = false;
        RiseAnew();
    }

    // Much of the island changed at once (a backup brought back): it rises until what was stood for it stands, and
    // building and walking wait meanwhile, as after a load.
    public void RiseAgain() => RiseAnew();

    // Counts the pieces that stand and says whether the island still rises, a few times a second while it does.
    // pawnSettled: the pawn has been the same for longer than the platform holds solid pieces after a load, so a piece
    // that stood before the load says it does not stand until it stands again, and the count can be trusted. Before
    // that, and until the island has arrived, it rises.
    public void CheckRising(float now, bool pawnSettled)
    {
        if (!IsRising)
            return;

        if (Frame is null || !IsComplete || !pawnSettled)
        {
            RiseAnew();
            return;
        }

        // A piece stood since the count began is waited for too; one in hand (moved by the builder) has no mesh of its
        // own and waits for nothing
        _risenAt ??= now;
        var waiting = 0;
        foreach (var piece in _pieces.Values)
        {
            if (piece.Handle is not { } handle || _risen.Contains(piece.Id))
                continue;

            if (props.TryLocate(handle, out _, out _))
            {
                _risen.Add(piece.Id);
                _risenAt = now;
            }
            else
                waiting++;
        }

        Standing = _pieces.Count - waiting;
        IsRising = waiting > 0 && now - _risenAt.Value < RisingStallSeconds;
        if (!IsRising)
            _risen.Clear();
    }

    private void RiseAnew()
    {
        IsRising = true;
        Standing = 0;
        _risenAt = null;
        _risen.Clear();
    }

    // Everything of the island this game shows comes down.
    public void Clear()
    {
        _arriving = null;
        Frame = null;
        IslandId = 0;
        MostPieces = 0;
        MayBuild = false;
        Role = IslandRole.Owner;
        OwnerName = "";
        Weather = "";
        Ground = IslandGrounds.Plain;
        // The platform keeps a sky's shift through loads, as a surface: it goes with the island it was set for.
        if (HourShift != IslandHours.NoShift)
            sky.ShiftHour(IslandHours.NoShift);

        HourShift = IslandHours.NoShift;
        Location = IslandLocations.Scratch;
        Cleared = 0;
        IsComplete = false;
        RiseAnew();
        if (_slab is { } slab)
            props.Remove(slab);

        if (_leavingSlab is { } leaving)
            props.Remove(leaving);

        _slab = null;
        _leavingSlab = null;
        Size = IslandSizes.Usual;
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
        if (ids.Length > 0)
            Placings++;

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
        _sizes = null;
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
        if (catalogue.TryFind(shown.Key, out var entry) && (entry.IsEffect || !entry.Hittable || !shown.Spot.Collides))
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
