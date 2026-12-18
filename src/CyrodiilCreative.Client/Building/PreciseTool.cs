using System.Numerics;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.Props;
using OblivionMpCSharpMod.Input;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The precise tool: building with the mouse's cursor instead of the crosshair, for the builder who wants a piece exactly
// so. The page has the mouse and the keys and says what the builder does with them: a click picks a piece, a drag over
// the world picks every piece in its box, a drag on the gizmo moves or turns what is picked, and the keys and the
// panel's buttons move it a step at a time. While the right mouse button is held, or after Tab, the game has the mouse
// and keys back and the builder looks and flies as ever.
//
// Everything picked changes together, as one change the server takes or refuses whole and one step of undo.
//
// Where a point of the world shows on the screen is worked out here (ScreenView), not asked of the game: one such
// question is a call into the engine, and a gizmo that asks one for each of its points costs the game most of its
// frames. The view is read from the game three lines at a time, every frame the cursor is out: it does not stand
// still under the cursor. Game thread only.
[Service]
internal sealed partial class PreciseTool(
    ILocalProps props,
    IInput input,
    IslandWorld island,
    BuildTool tool,
    PawnWatch pawn,
    GameMenus menus)
{
    // The most pieces picked together: what one message to the server carries. A co-builder picks fewer (VisitWire):
    // the owner's undo does not take their change back.
    public const int MostTogether = PieceWire.MostPerMessage;

    public int MostPicked => island.Model.Role == IslandRole.CoBuilder ? VisitWire.MostPickedByCoBuilder : MostTogether;

    public static readonly float[] TurnSteps = [90f, 45f, 15f, 5f, 1f];

    public static readonly float[] LiftSteps = [100f, 50f, 25f, 10f, 5f, 1f];

    // The view is read through the middle of the screen and through a point this share of it to the side and below, no
    // further than this into the world (only the lines matter, not what they hit).
    private const float ViewShare = 0.25f;
    private const float ViewReach = 100f;

    // The gizmo is this long for each centimetre the view is from it, within these lengths, so it shows one size.
    private const float GizmoShare = 0.16f;
    private const float LeastGizmo = 30f;
    private const float MostGizmo = 6000f;
    private const int RingPoints = 32;

    // How far a piece moves a step of a key with the grid off, in centimetres, and what a drag then snaps to.
    private const float FreeStep = 10f;
    private const float FreeDragStep = 1f;

    // A piece let fall is dropped from this far over where it stands, and falls at most this far.
    private const float RestLift = 10f;
    private const float RestDrop = 20_000f;

    // A look held with the right mouse button ends when the button is up, asked no sooner than this after it began.
    private const float HoldSettleSeconds = 0.15f;


    // The pieces picked, in the order they were picked: the last is the one the gizmo's own axes follow.
    private readonly PreciseSelection _picked = new();

    // What of the picked pieces was last shown, and whether the island changed since: the outlines are worked out anew
    // only when one of the two did.
    private ShownPick? _shown;
    private bool _islandChanged = true;

    // Counts the changes of the island, and the size of what is picked as measured after the last of them.
    private int _islandChanges;
    private readonly PickMeasure _pickMeasure = new();
    private Func<Vector3>? _measureSize;

    // The ring's points on the screen, written anew every frame the ring shows.
    private readonly Vector2[] _ring = new Vector2[RingPoints];

    private readonly Dictionary<long, LocalPropHandle> _lit = [];

    private readonly Dictionary<long, Mark> _marked = [];

    private Drag? _drag;

    // How far the drag that goes has moved what is picked, along its arrow: the gizmo goes along with the pieces.
    private Vector3 _dragBy;
    private bool _lookHeld;
    private float _lookSince;
    // The way the builder looked when the view was last read: it stays while they look round.
    private Vector3 _view = Vector3.UnitX;

    // The view as last read from the game: null until it was, and while the game cannot say.
    private ScreenView? _screen;

    public bool IsOn { get; private set; }

    // The game has the mouse and keys back for now: the builder looks and flies.
    public bool IsLooking { get; private set; }

    // How many times the builder turned what is picked (Q, E, the wheel) since the game started: the page's checklist
    // ticks "Turn it" on it, as on a turn of the piece in hand.
    public int Turns { get; private set; }

    public PreciseGizmo Gizmo { get; private set; }

    // The gizmo's arrows and the move keys go along the picked piece's own turn, not the world's axes.
    public bool AlongPiece { get; private set; }

    // The tool starts on quarter tiles, not on the whole ones the crosshair starts on: a drag on the gizmo goes by the
    // grid's step, and one that waits for the mouse to have gone half a tile (0.9 m) before anything moves reads as a
    // gizmo that does nothing.
    public const int DefaultGridSize = 3;

    public float StepsPerTile { get; private set; } = BuildGrid.Sizes[DefaultGridSize];

    public float TurnStep { get; private set; } = 15f;

    public float LiftStep { get; private set; } = 25f;

    public IReadOnlyList<long> Picked => _picked.Ids;

    public bool IsDragging => _drag is not null;

    // The builder asked for something that cannot be: why.
    public event Action<BuildRefusal>? Refused;

    // Something to tell the builder that is no refusal: a BuildNotice.
    public event Action<string>? Noticed;

    // Something the builder did that is heard: a BuildSound.
    public event Action<string>? Sounded;

    private void Start()
    {
        island.Model.Renamed += OnRenamed;
        island.Model.Changed += OnIslandChanged;
    }

    private void Stop()
    {
        island.Model.Renamed -= OnRenamed;
        island.Model.Changed -= OnIslandChanged;
        Leave();
    }

    private void OnIslandChanged()
    {
        _islandChanged = true;
        _islandChanges++;
    }

    public void Enter()
    {
        if (IsOn || !tool.IsOn || tool.IsMoving || !pawn.InWorld || !menus.HasGameKeys || island.Model is not { Frame: not null, MayBuild: true })
            return;

        if (island.Model.IsRising)
        {
            Noticed?.Invoke(BuildNotice.IslandRising);
            return;
        }

        IsOn = true;
        IsLooking = false;
        tool.IsPrecise = true;
        Sounded?.Invoke(BuildSound.On);

        // Right after a group was stamped its pieces are picked, for a fine nudge of all of it.
        if (tool.TakeStamped() is { Count: > 0 } stamped)
            _picked.Replace(stamped);
    }

    public void Leave()
    {
        if (!IsOn)
            return;

        CancelDrag();
        _picked.Clear();
        ShowPicked();
        IsOn = false;
        IsLooking = false;
        tool.IsPrecise = false;
        Sounded?.Invoke(BuildSound.Off);
    }

    // The game takes the mouse and keys for a look round, or the page has them again. Held: for as long as the right
    // mouse button is down.
    public void Look(bool looking, bool held)
    {
        if (!IsOn || IsLooking == looking)
            return;

        CancelDrag();
        IsLooking = looking;
        _lookHeld = looking && held;
        _lookSince = Time.Elapsed;
        // The view moved while the builder looked round: it is read anew before anything is shown by it.
        _screen = null;
    }

    public void Set(string name, float value)
    {
        switch (name)
        {
            case "gizmo":
                Gizmo = value > 0f ? PreciseGizmo.Turn : PreciseGizmo.Move;
                break;
            case "along":
                AlongPiece = value > 0f;
                break;
            case "grid" when Array.IndexOf(BuildGrid.Steps, value) >= 0:
                StepsPerTile = value;
                break;
            case "turn" when Array.IndexOf(TurnSteps, value) >= 0:
                TurnStep = value;
                break;
            case "lift" when Array.IndexOf(LiftSteps, value) >= 0:
                LiftStep = value;
                break;
        }
    }

    // A click at a point of the screen: the piece there is picked alone, or with Add joins or leaves what is picked.
    // A click on nothing lets go of everything.
    public void Point(float x, float y, bool add)
    {
        if (!CanAct || !props.TryTraceScreen(x, y, Aim.Reach, out var trace))
            return;

        if (!island.Model.TryFindAimed(trace, Aim.Reach, out var found))
        {
            if (!add)
                _picked.Clear();
            return;
        }

        Pick(found.Id, add);
    }

    // A piece picked by its id: from the page's list of the island's pieces.
    public void Pick(long id, bool add)
    {
        if (!CanAct || !island.Model.TryFind(id, out _))
            return;

        if (!add)
            _picked.Replace([id]);
        else if (!_picked.Remove(id))
        {
            Join(id);
        }

        Sounded?.Invoke(BuildSound.Take);
    }

    // A box drawn on the screen: every piece whose origin shows inside it is picked, with Add beside what is picked.
    public void Box(float left, float top, float right, float bottom, bool add)
    {
        if (!CanAct || island.Model.Frame is not { } frame || _screen is not { } screen)
            return;

        if (!add)
            _picked.Clear();

        foreach (var piece in island.Model.Pieces)
        {
            if (piece.Handle is null || _picked.Contains(piece.Id) || !screen.TryProject(frame.ToWorld(piece.Spot.Position), out var at))
                continue;

            if (at.X >= left && at.X <= right && at.Y >= top && at.Y <= bottom && !Join(piece.Id))
                break;
        }
    }

    // Not for a co-builder, who picks too few for it.
    public void PickAll()
    {
        if (!CanAct || MostPicked < MostTogether)
            return;

        _picked.Clear();
        foreach (var piece in island.Model.Pieces)
        {
            if (!Join(piece.Id))
                break;
        }
    }

    public void LetGo()
    {
        CancelDrag();
        _picked.Clear();
    }

    // What is picked moves a step: forward is away from the builder, along the grid's line nearest the view (or the
    // piece's own, with AlongPiece), right is to the builder's right.
    public void Nudge(int forward, int right)
    {
        var step = BuildGrid.StepCentimetres(StepsPerTile, FreeStep);
        var away = PreciseMove.Forward(_view, AlongPiece ? Primary?.Spot.Rotation.Y ?? 0f : 0f);
        var by = (away * forward + PreciseMove.RightOf(away) * right) * step;
        Change(piece => piece.Spot with { Position = piece.Spot.Position + by });
    }

    public void Raise(int direction)
    {
        var by = new Vector3(0f, 0f, LiftStep * Math.Sign(direction));
        Change(piece => piece.Spot with { Position = piece.Spot.Position + by });
    }

    // What is picked turns together round its middle, keeping how the pieces stand to each other.
    public void Turn(int direction)
    {
        if (!TryFindPivot(out var pivot))
            return;

        var by = TurnStep * Math.Sign(direction);
        Turns++;
        Change(piece => PreciseMove.TurnRound(piece.Spot, pivot, by));
    }

    // Each picked piece tips forward or back, or leans to a side, where it stands.
    public void Tip(int direction) =>
        Change(piece => piece.Spot with { Rotation = piece.Spot.Rotation with { X = Stepped(piece.Spot.Rotation.X, direction) } });

    public void Lean(int direction) =>
        Change(piece => piece.Spot with { Rotation = piece.Spot.Rotation with { Z = Stepped(piece.Spot.Rotation.Z, direction) } });

    public void Resize(int direction) =>
        Change(piece => piece.Spot with { Scale = BuildSteps.NextScale(piece.Spot.Scale, direction, onGrid: true) });

    // Upright and its own size again.
    public void Straighten() =>
        Change(piece => piece.Spot with { Rotation = new Vector3(0f, piece.Spot.Rotation.Y, 0f), Scale = 1f });

    // What is picked blocks the way, or is walked through: all alike, the other way round from how all of it is.
    public void ToggleCollision()
    {
        var blocks = !AllCollide;
        Change(piece => piece.Spot with { Collides = blocks });
    }

    public void Delete()
    {
        if (!CanAct || _picked.Count == 0)
            return;

        CancelDrag();
        if (!island.Model.RemoveMany(_picked.Ids))
            return;

        _picked.Clear();
        Sounded?.Invoke(BuildSound.Remove);
    }

    // A copy of what is picked beside it, a length of the last picked piece's own along its longer side toward the
    // view, picked in its place: the next piece of a wall, or the next house of a street.
    public void Duplicate()
    {
        var pieces = PickedPieces().ToList();
        if (!CanAct || pieces.Count == 0 || Primary is not { } primary || island.Model.Frame is not { } frame)
            return;

        var next = Measure(primary) is { } box ? BuildRow.Next(primary.Spot, box, _view) : primary.Spot;
        var by = next.Position - primary.Spot.Position;
        if (by == Vector3.Zero)
            by = PreciseMove.Forward(_view, 0f) * BuildGrid.TileCentimetres;

        var spots = pieces.Select(piece => piece.Spot with { Position = piece.Spot.Position + by }).ToList();
        if (!Fits(frame, spots, added: spots.Count))
            return;

        var copies = island.Model.PlaceMany(pieces.Select(piece => piece.Key).ToList(), spots);
        if (copies.Count == 0)
            return;

        _picked.Replace(copies);
        Sounded?.Invoke(BuildSound.Place);
    }

    // The one picked piece let fall onto what is under its whole footprint, as it would fall standing upright. The
    // builder hears when it does not fall.
    public void DropToFloor()
    {
        if (!CanAct || _picked.Count != 1 || Primary is not { } piece || island.Model.Frame is not { } frame
            || !island.Catalogue.TryFindAsset(piece.Key, out var asset))
        {
            return;
        }

        CancelDrag();

        // Taken down for the fall, so it does not land on itself. A piece the server has not named cannot be yet.
        if (!island.Model.Lift(piece.Id))
        {
            Noticed?.Invoke(BuildNotice.NotYet);
            return;
        }

        var from = frame.ToWorld(piece.Spot.Position) + new Vector3(0f, 0f, RestLift);
        var falling = new Prop(asset, from, new Vector3(0f, piece.Spot.Rotation.Y, 0f), piece.Spot.Scale);
        var found = props.FindRest(falling, from, RestDrop, out var rest);
        var fallen = piece.Spot with { Position = frame.ToLocal(rest) };
        if (found == PropRest.Rests && Fits(frame, [fallen], added: 0) && island.Model.Move(piece.Id, fallen))
            return;

        island.Model.PutBack(piece.Id);
        if (found != PropRest.Rests)
            Noticed?.Invoke(found == PropRest.Blocked ? BuildNotice.InTheWay : BuildNotice.NothingUnder);
    }

    // A drag on the gizmo: Begin with the handle grabbed and where the mouse is, Move as it goes, End where it is let
    // go. Copy: what is picked stays, and a copy goes where the drag ends.
    public void BeginDrag(PreciseHandle handle, float x, float y, float aspect)
    {
        CancelDrag();
        _dragBy = Vector3.Zero;
        var pieces = PickedPieces().ToList();
        if (!CanAct || pieces.Count == 0 || island.Model.Frame is not { } frame || !TryFindPivot(out var pivot) || !(aspect > 0f)
            || _screen is not { } screen)
        {
            return;
        }

        var world = frame.ToWorld(pivot);
        var length = GizmoLength(screen, world);
        if (!screen.TryProject(world, out var center))
            return;

        var mouse = new Vector2(x, y);
        long[] ids = [.. pieces.Select(piece => piece.Id)];
        string[] keys = [.. pieces.Select(piece => piece.Key)];
        PieceSpot[] from = [.. pieces.Select(piece => piece.Spot)];
        if (handle == PreciseHandle.Ring)
        {
            // Which way the screen turns for a turn in the world is read off the screen itself: a point a little turned.
            var arm = new Vector3(length, 0f, 0f);
            var clockwise = screen.TryProject(world + arm, out var first)
                && screen.TryProject(PreciseMove.TurnRound(world + arm, world, 10f), out var second)
                && PreciseMove.AngleRound(center, first, second, aspect) < 0f ? -1f : 1f;
            _drag = new Drag(handle, ids, keys, from, pivot, Vector3.UnitZ, length, center, center, mouse, aspect, clockwise);
            return;
        }

        var axis = AxisOf(handle);
        if (!screen.TryProject(world + axis * length, out var tip))
            return;

        _drag = new Drag(handle, ids, keys, from, pivot, axis, length, center, tip, mouse, aspect, 1f);
    }

    public void MoveDrag(float x, float y)
    {
        if (_drag is not { } drag)
            return;

        var spots = Dragged(drag, new Vector2(x, y));
        _dragBy = drag.Handle == PreciseHandle.Ring ? Vector3.Zero : spots[0].Position - drag.From[0].Position;
        for (var index = 0; index < drag.Ids.Length; index++)
            island.Model.Preview(drag.Ids[index], spots[index]);
    }

    public void EndDrag(float x, float y, bool copy)
    {
        if (_drag is not { } drag)
            return;

        _drag = null;
        var spots = Dragged(drag, new Vector2(x, y));
        foreach (var id in drag.Ids)
            island.Model.Unpreview(id);

        if (island.Model.Frame is not { } frame || !Fits(frame, spots, added: copy ? spots.Length : 0))
            return;

        if (!copy)
        {
            if (island.Model.MoveMany(drag.Ids, spots))
                Sounded?.Invoke(BuildSound.Place);
            return;
        }

        var copies = island.Model.PlaceMany(drag.Keys, spots);
        if (copies.Count == 0)
            return;

        _picked.Replace(copies);
        Sounded?.Invoke(BuildSound.Place);
    }

    public void CancelDrag()
    {
        if (_drag is not { } drag)
            return;

        _drag = null;
        foreach (var id in drag.Ids)
            island.Model.Unpreview(id);
    }

    // Where the gizmo shows on the screen now, in shares of it: its middle, the tips of its arrows (null for one behind
    // the view) or the ring's points. False with nothing picked, during a look, or with its middle behind the view.
    public bool TryDescribeGizmo(out GizmoShape shape)
    {
        shape = default;
        if (!IsOn || IsLooking || _picked.Count == 0 || island.Model.Frame is not { } frame || _screen is not { } screen
            || !TryFindPivot(out var pivot))
        {
            return false;
        }

        // While a drag goes the gizmo goes along with what it moves, a step of the grid at a time as the pieces do, so
        // the builder sees the drag take and the arrow stays under the mouse. A drag round the ring leaves it in place.
        if (_drag is { } drag)
            pivot = drag.Pivot + _dragBy;

        var world = frame.ToWorld(pivot);
        if (!screen.TryProject(world, out var center))
            return false;

        var length = GizmoLength(screen, world);
        if (Gizmo == PreciseGizmo.Turn)
        {
            var points = 0;
            for (var index = 0; index < RingPoints; index++)
            {
                var at = PreciseMove.TurnRound(world + new Vector3(length, 0f, 0f), world, 360f * index / RingPoints);
                if (screen.TryProject(at, out var point))
                    _ring[points++] = point;
            }

            shape = new GizmoShape(center, null, null, null, _ring.AsMemory(0, points));
            return true;
        }

        shape = new GizmoShape(center, TipOf(PreciseHandle.X), TipOf(PreciseHandle.Y), TipOf(PreciseHandle.Z), default);
        return true;

        Vector2? TipOf(PreciseHandle handle) => screen.TryProject(world + AxisOf(handle) * length, out var tip) ? tip : null;
    }

    public LocalPiece? Primary => _picked.Last is { } last && island.Model.TryFind(last, out var piece) ? piece : null;

    // The bottom centre and size of the box round what is picked, as the game measures the pieces' meshes
    // (GroupStamp.Measure): what a saved group of them holds.
    public GroupBounds MeasurePicked() => GroupStamp.Measure(PickedPieces().Select(piece => new MeasuredPiece(piece.Spot, Measure(piece))));

    // The size of that box for the save card, measured again only after the pick or the island changed (PickMeasure).
    // Null for a pick no group could hold.
    public Vector3? PickedSize => _pickMeasure.SizeOf(_picked.Count, _picked.Version, _islandChanges, _measureSize ??= () => MeasurePicked().Size);

    // The picked piece whose box is the largest, whose picture shows a group of them. Null with nothing picked.
    public string? LargestPicked() =>
        PickedPieces().OrderByDescending(piece => Measure(piece) is { } box ? box.Size.X * box.Size.Y * box.Size.Z : 0f).FirstOrDefault()?.Key;

    public bool AllCollide => PickedPieces().All(piece => piece.Spot.Collides);

    private bool CanAct => IsOn && !IsLooking && island.Model is { Frame: not null, MayBuild: true, IsRising: false };

    [UpdateOrder(25)]
    private void Update()
    {
        if (!IsOn)
            return;

        if (!tool.IsOn || !pawn.InWorld || island.Model is not { Frame: not null, MayBuild: true })
        {
            Leave();
            return;
        }

        if (IsLooking && _lookHeld && Time.Elapsed - _lookSince >= HoldSettleSeconds && !input.IsKeyDown(Key.RIGHT_MOUSE_BUTTON))
            Look(looking: false, held: false);

        if (!IsLooking)
            ReadView();

        if (_islandChanged)
            _picked.Keep(id => island.Model.TryFind(id, out _));

        var showing = new ShownPick(_picked.Version, _drag is not null);
        if (_islandChanged || showing != _shown)
        {
            _islandChanged = false;
            _shown = showing;
            ShowPicked();
        }
    }

    // The view as the game has it now: its lines through the middle of the screen, beside it and below it.
    private void ReadView()
    {
        const float middle = Aim.ScreenMiddle;
        _screen = props.TryTraceScreen(middle, middle, ViewReach, out var center)
            && props.TryTraceScreen(middle + ViewShare, middle, ViewReach, out var side)
            && props.TryTraceScreen(middle, middle + ViewShare, ViewReach, out var below)
            && ScreenView.TryMake(ScreenView.FindEye(center.Origin, center.Direction, side.Origin, side.Direction),
                center.Direction, side.Direction, ViewShare, below.Direction, ViewShare, out var view)
            ? view
            : null;
        if (_screen is { } read)
            _view = read.Forward;
    }

    // The game outlines what is picked. A flame has no mesh to outline: a box marks it.
    private void ShowPicked()
    {
        foreach (var (id, handle) in _lit.ToList())
        {
            if (_picked.Contains(id) && island.Model.TryFind(id, out var piece) && piece.Handle == handle)
                continue;

            if (island.Model.TryFind(handle, out _))
                props.Highlight(handle, highlighted: false);

            _lit.Remove(id);
        }

        foreach (var (id, mark) in _marked.ToList())
        {
            if (_picked.Contains(id) && island.Model.TryFind(id, out var piece) && piece.Spot == mark.Spot && _drag is null)
                continue;

            props.Remove(mark.Box);
            _marked.Remove(id);
        }

        if (island.Model.Frame is not { } frame)
            return;

        foreach (var id in _picked.Ids)
        {
            if (!island.Model.TryFind(id, out var piece) || piece.Handle is not { } handle)
                continue;

            if (island.Catalogue.TryFind(piece.Key, out var entry) && entry.IsEffect)
            {
                if (_marked.ContainsKey(id) || _drag is not null || Measure(piece) is not { } flames)
                    continue;

                _marked[id] = new Mark(props.PlaceBox(new BoxOutline(frame.ToWorld(piece.Spot.Position) + flames.Center, flames.Size / 2f, 0f,
                    MarkColour.Red, MarkColour.Green, MarkColour.Blue, Aim.OutlineThickness)), piece.Spot);
            }
            else if (!_lit.ContainsKey(id))
            {
                props.Highlight(handle, highlighted: true);
                _lit[id] = handle;
            }
        }
    }

    // Every picked piece changed alike, as one change. Refused whole when any of them would leave the island.
    private void Change(Func<LocalPiece, PieceSpot> change)
    {
        var pieces = PickedPieces().ToList();
        if (!CanAct || pieces.Count == 0 || island.Model.Frame is not { } frame)
            return;

        CancelDrag();
        var spots = pieces.Select(change).ToList();
        if (Fits(frame, spots, added: 0) && island.Model.MoveMany(pieces.Select(piece => piece.Id).ToList(), spots))
            Sounded?.Invoke(BuildSound.Step);
    }

    // Whether every piece may stand so with this many more on the island, as the server will judge it. The builder
    // hears why not.
    private bool Fits(IslandFrame frame, IReadOnlyList<PieceSpot> spots, int added)
    {
        var refusal = BuildRules.JudgeCount(island.Model.Count, added, island.Model.MostPieces);
        for (var index = 0; index < spots.Count && refusal == BuildRefusal.None; index++)
            refusal = BuildRules.Judge(frame.Shape, spots[index]);

        if (refusal == BuildRefusal.None)
            return true;

        Refused?.Invoke(refusal);
        return false;
    }

    private bool Join(long id)
    {
        if (_picked.Count >= MostPicked)
        {
            Refused?.Invoke(BuildRefusal.TooMany);
            return false;
        }

        _picked.Add(id);
        return true;
    }

    private IEnumerable<LocalPiece> PickedPieces()
    {
        foreach (var id in _picked.Ids)
        {
            if (island.Model.TryFind(id, out var piece))
                yield return piece;
        }
    }

    // The middle of what is picked, on the island: the middle of each piece's box where the game can measure it.
    private bool TryFindPivot(out Vector3 pivot)
    {
        pivot = Vector3.Zero;
        var count = 0;
        foreach (var piece in PickedPieces())
        {
            var middle = Measure(piece) is { } box ? PreciseMove.TurnRound(box.Center, Vector3.Zero, piece.Spot.Rotation.Y) : Vector3.Zero;
            pivot += piece.Spot.Position + middle;
            count++;
        }

        if (count == 0)
            return false;

        pivot /= count;
        return true;
    }

    private PieceBox? Measure(LocalPiece piece) => island.Measures.TryMeasure(piece.Key, piece.Spot.Scale, out var box) ? box : null;

    private Vector3 AxisOf(PreciseHandle handle)
    {
        if (handle == PreciseHandle.Z)
            return Vector3.UnitZ;

        var forward = PreciseMove.TurnRound(Vector3.UnitX, Vector3.Zero, AlongPiece ? Primary?.Spot.Rotation.Y ?? 0f : 0f);
        return handle == PreciseHandle.X ? forward : PreciseMove.RightOf(forward);
    }

    private static float GizmoLength(ScreenView screen, Vector3 world) =>
        Math.Clamp(Vector3.Distance(screen.Eye, world) * GizmoShare, LeastGizmo, MostGizmo);

    private PieceSpot[] Dragged(Drag drag, Vector2 mouse)
    {
        if (drag.Handle == PreciseHandle.Ring)
        {
            var degrees = BuildGrid.SnapTo(PreciseMove.AngleRound(drag.Center, drag.Grabbed, mouse, drag.Aspect) * drag.Clockwise, TurnStep);
            return [.. drag.From.Select(spot => PreciseMove.TurnRound(spot, drag.Pivot, degrees))];
        }

        var step = drag.Handle == PreciseHandle.Z ? LiftStep : BuildGrid.StepCentimetres(StepsPerTile, FreeDragStep);
        var by = drag.Axis * BuildGrid.SnapTo(PreciseMove.Along(drag.Grabbed, mouse, drag.Center, drag.Tip, drag.Length, drag.Aspect), step);
        return [.. drag.From.Select(spot => spot with { Position = spot.Position + by })];
    }

    private float Stepped(float degrees, int direction) => BuildGrid.TurnBy(degrees, TurnStep * Math.Sign(direction));

    // A copy this game stood has the server's id from now: it stays picked, and dragged, under it.
    private void OnRenamed(long was, long now)
    {
        _picked.Rename(was, now);
        if (_drag is { } drag && Array.IndexOf(drag.Ids, was) is >= 0 and var dragged)
            drag.Ids[dragged] = now;
    }

    // The colour of the box that marks a picked fire.
    private static readonly OutlineColour MarkColour = new(235, 225, 190);

    // A drag on the gizmo: the pieces by id and key, where each stood when it began, the middle they move from or turn
    // round, and how the handle grabbed showed on the screen then.
    private sealed record Drag(
        PreciseHandle Handle,
        long[] Ids,
        string[] Keys,
        PieceSpot[] From,
        Vector3 Pivot,
        Vector3 Axis,
        float Length,
        Vector2 Center,
        Vector2 Tip,
        Vector2 Grabbed,
        float Aspect,
        float Clockwise);

    // What of the picked pieces was shown: the pick's version, and whether a drag was on.
    private readonly record struct ShownPick(int Version, bool Dragging);

    // The box that marks a picked fire, and the spot the fire stood at as it was made.
    private readonly record struct Mark(LocalPropHandle Box, PieceSpot Spot);
}

// What the gizmo does: arrows that move along an axis, or a ring that turns round the upright one.
internal enum PreciseGizmo
{
    Move,
    Turn,
}

// The part of the gizmo a drag has hold of.
internal enum PreciseHandle
{
    X,
    Y,
    Z,
    Ring,
}

// The gizmo as the page draws it over the game, in shares of the screen.
// The ring's points are a memory and not an array's segment: a segment of no array, which a shape with no ring has,
// throws when gone through, and the overlay goes through it every frame.
internal readonly record struct GizmoShape(Vector2 Center, Vector2? X, Vector2? Y, Vector2? Z, ReadOnlyMemory<Vector2> Ring);
