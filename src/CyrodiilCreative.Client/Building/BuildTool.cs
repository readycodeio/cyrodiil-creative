using System.Numerics;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Pieces;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.Props;
using OblivionMpCSharpMod.Input;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// Building, from the player's own view: the piece in hand hangs at the crosshair as a mesh without collision, where it
// would stand, and one press stands it there. The crosshair also takes a piece away or takes its like into the hand.
// What it aims at comes from the line the game's camera casts through the middle of the screen. The server checks
// every change again. Game thread only.
[Service]
internal sealed partial class BuildTool(ILocalProps props, IInput input, IslandWorld island, PawnWatch pawn, GameMenus menus)
{
    public const int Slots = 9;

    // The hand holds nothing, or a piece that is on no slot of the bar (taken with the crosshair, or from the catalogue).
    public const int NoSlot = -1;

    // How far the crosshair reaches into the world, in centimetres.
    private const float Reach = 8000f;

    // The middle of the screen, where the game's crosshair is, in shares of it.
    private const float Crosshair = 0.5f;

    private const float OutlineThickness = 3f;

    // Half the box drawn round a fire the crosshair is on, in centimetres, at scale 1.
    private static readonly Vector3 FlameBox = new(35f, 35f, 40f);

    private static readonly BuildAxis[] Axes = [BuildAxis.Yaw, BuildAxis.Pitch, BuildAxis.Roll];

    private readonly string?[] _bar = new string?[Slots];

    private readonly Dictionary<(string Asset, float Scale), PieceBox?> _boxes = [];

    private string? _held;
    private Vector3 _rotation;
    private float _scale = 1f;
    private float _lift;
    private float? _lockedZ;
    private int _stepIndex;
    private HeldPiece? _last;

    // What stands at the crosshair now: the spot, on the island, and whether a piece may stand there.
    private PieceSpot? _aimed;
    private BuildRefusal _unfit;

    private LocalPropHandle? _ghost;
    private (string Asset, float Scale) _ghostOf;
    private LocalPropHandle? _ghostBox;
    private (Vector3 Half, bool Fits) _ghostBoxOf;
    private LocalPropHandle? _hovered;
    private LocalPropHandle? _hoverBox;
    private long? _hoveredId;

    // The piece of the island in hand to be stood somewhere else, and what the hand held before it.
    private MovedPiece? _moving;

    // Where the last piece was stood, for the next of its row, and the way the builder looks.
    private PieceSpot? _lastSpot;
    private Vector3 _view;

    public bool IsOn { get; private set; }

    public bool IsMoving => _moving is not null;

    // The precise tool has the island for now (PreciseTool): the crosshair stands and takes nothing.
    public bool IsPrecise { get; set; }

    public int Slot { get; private set; } = NoSlot;

    public string Held => _held ?? string.Empty;

    public int StepsPerTile => BuildGrid.Steps[_stepIndex];

    public BuildAxis Axis { get; private set; }

    public float Scale => _scale;

    public float Lift => _lift;

    public bool IsHeightLocked => _lockedZ is not null;

    public bool Fits => _aimed is not null && _unfit == BuildRefusal.None;

    // Anything the page shows of the tool changed.
    public event Action? Changed;

    // The builder asked for something that cannot be: why.
    public event Action<BuildRefusal>? Refused;

    // A piece was stood, or taken away, by the builder: for the page's and the game's answer to it.
    public event Action? Placed;

    public event Action? Removed;

    public void Toggle()
    {
        IsOn = !IsOn;
        if (!IsOn)
        {
            CancelMove();
            ClearView();
        }

        Changed?.Invoke();
    }

    // The bar's pieces, as the page keeps them: a key a slot, empty for none.
    public void SetBar(IReadOnlyList<string> keys)
    {
        for (var index = 0; index < Slots; index++)
            _bar[index] = index < keys.Count && island.Catalogue.TryNormalize(keys[index], out var key) ? key : null;

        if (Slot != NoSlot)
            SelectSlot(Slot);
    }

    // A slot of the bar into the hand, or with NoSlot the hand emptied.
    public void SelectSlot(int slot)
    {
        if (slot is < NoSlot or >= Slots)
            return;

        CancelMove();
        Slot = slot;
        if (slot == NoSlot || _bar[slot] is not { } key)
            Empty();
        else
            Take(key, Vector3.Zero, 1f);

        Changed?.Invoke();
    }

    // A piece into the hand that is on no slot: out of the catalogue.
    public void Hold(string key)
    {
        if (!island.Catalogue.TryNormalize(key, out var known))
            return;

        CancelMove();
        Slot = Array.IndexOf(_bar, known);
        Take(known, Vector3.Zero, 1f);
        Changed?.Invoke();
    }

    // The last piece stood, into the hand as it stood.
    public void HoldLast()
    {
        if (_last is not { } last)
            return;

        CancelMove();
        Slot = Array.IndexOf(_bar, last.Key);
        Take(last.Key, last.Rotation, last.Scale);
        Changed?.Invoke();
    }

    public void Turn(int direction)
    {
        if (_held is null || direction == 0)
            return;

        var by = BuildSteps.TurnDegrees(StepsPerTile > 0) * Math.Sign(direction);
        _rotation = Axis switch
        {
            BuildAxis.Yaw => _rotation with { Y = Stepped(_rotation.Y, by) },
            BuildAxis.Pitch => _rotation with { X = Stepped(_rotation.X, by) },
            BuildAxis.Roll => _rotation with { Z = Stepped(_rotation.Z, by) },
        };
        Changed?.Invoke();
    }

    // The next of yaw, pitch and roll for Turn. Held again on the last, the piece stands straight and whole again.
    public void NextAxis()
    {
        Axis = Axes[(Array.IndexOf(Axes, Axis) + 1) % Axes.Length];
        Changed?.Invoke();
    }

    public void Straighten()
    {
        _rotation = Vector3.Zero;
        _scale = 1f;
        _lift = 0f;
        Axis = BuildAxis.Yaw;
        Changed?.Invoke();
    }

    public void Resize(int direction)
    {
        if (_held is null)
            return;

        _scale = BuildSteps.NextScale(_scale, direction, StepsPerTile > 0);
        Changed?.Invoke();
    }

    // Up or down from where the piece rests, a step at a time.
    public void Raise(int direction)
    {
        if (_held is null || direction == 0)
            return;

        _lift = BuildGrid.StepToward(_lift, 0f, BuildSteps.LiftCentimetres(StepsPerTile > 0) * Math.Sign(direction));
        Changed?.Invoke();
    }

    public void NextGrid()
    {
        _stepIndex = (_stepIndex + 1) % BuildGrid.Steps.Length;
        Changed?.Invoke();
    }

    // The piece in hand stood where it hangs.
    public void Place()
    {
        if (!CanAct || _held is not { } key)
            return;

        if (_aimed is not { } spot || _unfit != BuildRefusal.None)
        {
            Refused?.Invoke(_unfit == BuildRefusal.None ? BuildRefusal.OutsideIsland : _unfit);
            return;
        }

        if (_moving is { } moved)
        {
            // The piece keeps whether it blocks the way. Put down where it was lifted, nothing changed.
            var blocks = !island.Model.TryFind(moved.Id, out var lifted) || lifted.Spot.Collides;
            if (!island.Model.Move(moved.Id, spot with { Collides = blocks }))
                island.Model.PutBack(moved.Id);

            EndMove(moved);
            Placed?.Invoke();
            return;
        }

        if (island.Model.Place(key, spot) is null)
            return;

        _last = new HeldPiece(key, spot.Rotation, spot.Scale);
        _lastSpot = spot;
        Placed?.Invoke();
    }

    // The next piece of a row: the like of the last one stood, edge to edge with it along its own longer side, toward
    // where the builder looks.
    public void PlaceNext()
    {
        if (!CanAct || _moving is not null || _last is not { } piece || _lastSpot is not { } last || island.Model.Frame is not { } frame
            || !island.Catalogue.TryFindAsset(piece.Key, out var asset) || Measure(asset, last.Scale) is not { } box)
        {
            return;
        }

        var next = BuildRow.Next(last, box, _view);
        if (next.Position == last.Position)
            return;

        var unfit = !frame.Shape.Contains(next.Position) ? BuildRefusal.OutsideIsland
            : island.Model.Count >= island.Model.MostPieces ? BuildRefusal.IslandFull
            : BuildRefusal.None;
        if (unfit != BuildRefusal.None)
        {
            Refused?.Invoke(unfit);
            return;
        }

        if (island.Model.Place(piece.Key, next) is null)
            return;

        _lastSpot = next;
        Placed?.Invoke();
    }

    // The piece at the crosshair taken away. With a piece of the island in hand, that one put back instead.
    public void RemoveAimed()
    {
        if (!CanAct)
            return;

        if (_moving is not null)
        {
            CancelMove();
            return;
        }

        if (!TryFindAimed(out var piece))
            return;

        Unhover();
        if (island.Model.Remove(piece.Id))
            Removed?.Invoke();
    }

    // The piece at the crosshair into the hand as itself, to be stood somewhere else: the next press of the place key
    // moves it there. Pressed again, it goes back where it stood.
    public void Grab()
    {
        if (!CanAct)
            return;

        if (_moving is not null)
        {
            CancelMove();
            return;
        }

        if (!TryFindAimed(out var piece))
            return;

        Unhover();
        if (!island.Model.Lift(piece.Id))
            return;

        _moving = new MovedPiece(piece.Id, _held is { } held ? new HeldPiece(held, _rotation, _scale) : null, Slot);
        Slot = NoSlot;
        Take(piece.Key, piece.Spot.Rotation, piece.Spot.Scale);
        Changed?.Invoke();
    }

    // The like of the piece at the crosshair into the hand, turned and sized as that one stands.
    public void PickAimed()
    {
        if (!CanAct || !TryFindAimed(out var piece))
            return;

        CancelMove();
        Slot = Array.IndexOf(_bar, piece.Key);
        Take(piece.Key, piece.Spot.Rotation, piece.Spot.Scale);
        Changed?.Invoke();
    }

    // Building, in the world, on an island of one's own, with nothing else holding the mouse and keys.
    public bool CanAct => IsOn && !IsPrecise && pawn.InWorld && island.Model is { Frame: not null, MayBuild: true } && !menus.IsAnyOpen;

    [UpdateOrder(20)]
    private void Update()
    {
        // The piece in hand went from the island meanwhile (an undo, the island sent anew): nothing is left to move.
        if (_moving is { } moved && !island.Model.TryFind(moved.Id, out _))
            EndMove(moved);

        if (!CanAct || island.Model.Frame is not { } frame || !props.TryTraceScreen(Crosshair, Crosshair, Reach, out var trace))
        {
            ClearView();
            return;
        }

        _view = trace.Direction;

        if (_held is not { } key || !island.Catalogue.TryFindAsset(key, out var asset))
        {
            HideGhost();
            Hover(trace);
            return;
        }

        Unhover();
        var box = Measure(asset, _scale);
        HoldHeight(input.IsKeyDown(ModifierKeys.Alt));
        Vector3? hit = trace.Hit == ScreenHit.Nothing ? null : frame.ToLocal(trace.Location);
        var spot = BuildAim.Find(hit, frame.ToLocal(trace.Origin), trace.Direction, box ?? default, _rotation, _scale, StepsPerTile, _lift, _lockedZ);
        var unfit = !frame.Shape.Contains(spot.Position) ? BuildRefusal.OutsideIsland
            : _moving is null && island.Model.Count >= island.Model.MostPieces ? BuildRefusal.IslandFull
            : BuildRefusal.None;

        var changed = unfit != _unfit || _aimed is null;
        _aimed = spot;
        _unfit = unfit;
        ShowGhost(asset, frame.ToWorld(spot.Position), spot, box);
        if (changed)
            Changed?.Invoke();
    }

    private void Stop()
    {
        CancelMove();
        ClearView();
    }

    private void CancelMove()
    {
        if (_moving is not { } moved)
            return;

        island.Model.PutBack(moved.Id);
        EndMove(moved);
    }

    // The hand holds again what it held before the piece was lifted.
    private void EndMove(MovedPiece moved)
    {
        _moving = null;
        Slot = moved.SlotBefore;
        if (moved.HandBefore is { } hand)
            Take(hand.Key, hand.Rotation, hand.Scale);
        else
            Empty();

        Changed?.Invoke();
    }

    // While the key is held the piece keeps the height it had when the key went down, so a row of walls or a floor over
    // nothing stays level whatever the crosshair passes over.
    private void HoldHeight(bool held)
    {
        var was = _lockedZ is not null;
        if (!held)
            _lockedZ = null;
        else if (_lockedZ is null && _aimed is { } aimed)
            _lockedZ = aimed.Position.Z;

        if (was != (_lockedZ is not null))
            Changed?.Invoke();
    }

    private bool TryFindAimed(out LocalPiece piece)
    {
        piece = null!;
        return props.TryTraceScreen(Crosshair, Crosshair, Reach, out var trace) && TryFindAimed(trace, out piece);
    }

    // The piece the line is on: the mesh it hits first, or a fire it passes before that (a flame has no mesh to hit).
    private bool TryFindAimed(ScreenTrace trace, out LocalPiece piece)
    {
        var reach = trace.Hit == ScreenHit.Nothing ? Reach : Vector3.Distance(trace.Origin, trace.Location);
        if (island.Model.TryFindOnLine(trace.Origin, trace.Direction, reach, out piece!))
            return true;

        return trace.Hit == ScreenHit.LocalProp && island.Model.TryFind(trace.Prop, out piece!);
    }

    private void Take(string key, Vector3 rotation, float scale)
    {
        _held = key;
        _rotation = rotation;
        _scale = Math.Clamp(scale, PieceSpot.LeastScale, PieceSpot.MostScale);
        _lift = 0f;
        _lockedZ = null;
    }

    private void Empty()
    {
        _held = null;
        _aimed = null;
        _lockedZ = null;
        HideGhost();
    }

    // With an empty hand the game outlines the piece the crosshair is on: the one a press would take away or pick.
    private void Hover(ScreenTrace trace)
    {
        var aimed = TryFindAimed(trace, out var piece) ? piece : null;
        if (aimed?.Id == _hoveredId)
            return;

        Unhover();
        if (aimed is not { Handle: { } handle } || island.Model.Frame is not { } frame)
            return;

        _hoveredId = aimed.Id;
        if (island.Catalogue.TryFind(aimed.Key, out var entry) && entry.Light is not null)
        {
            // A flame has no mesh for the game to outline: a box marks it.
            var middle = frame.ToWorld(aimed.Spot.Position) + new Vector3(0f, 0f, FlameBox.Z * aimed.Spot.Scale);
            _hoverBox = props.PlaceBox(new BoxOutline(middle, FlameBox * aimed.Spot.Scale, 0f, Colour.Fits.Red, Colour.Fits.Green, Colour.Fits.Blue,
                OutlineThickness));
        }
        else
        {
            props.Highlight(handle, highlighted: true);
            _hovered = handle;
        }
    }

    private void Unhover()
    {
        // The piece may have gone since: only one still standing has an outline to take away.
        if (_hovered is { } handle && island.Model.TryFind(handle, out _))
            props.Highlight(handle, highlighted: false);

        Remove(ref _hoverBox);
        _hovered = null;
        _hoveredId = null;
    }

    private void ShowGhost(string asset, Vector3 position, PieceSpot spot, PieceBox? box)
    {
        if (_ghost is { } ghost && _ghostOf == (asset, spot.Scale))
        {
            props.Move(ghost, position, spot.Rotation);
        }
        else
        {
            Remove(ref _ghost);
            _ghost = props.Place(new Prop(asset, position, spot.Rotation, spot.Scale), collides: false);
            _ghostOf = (asset, spot.Scale);
        }

        // The outline tells by its colour whether the piece may stand here. It is a box turned by the yaw alone, so a
        // piece that is pitched or rolled shows without one.
        if (box is not { } bounds || spot.Rotation.X != 0f || spot.Rotation.Z != 0f)
        {
            Remove(ref _ghostBox);
            return;
        }

        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, spot.Rotation.Y * MathF.PI / 180f);
        var center = position + Vector3.Transform(bounds.Center, turn);
        (Vector3 Half, bool Fits) shown = (Vector3.Max(bounds.Size / 2f, Vector3.One), Fits);

        // The outline follows the piece by a move. The game makes one anew only for another size or colour: the aim
        // shifts by a hair every frame (the height is the crosshair's own), and a box made each frame costs the game an
        // actor and a line in its log each time.
        if (_ghostBox is { } outline && shown == _ghostBoxOf)
        {
            props.Move(outline, center, new Vector3(0f, spot.Rotation.Y, 0f));
            return;
        }

        Remove(ref _ghostBox);
        var colour = shown.Fits ? Colour.Fits : Colour.Unfit;
        _ghostBox = props.PlaceBox(new BoxOutline(center, shown.Half, spot.Rotation.Y, colour.Red, colour.Green, colour.Blue, OutlineThickness));
        _ghostBoxOf = shown;
    }

    private void HideGhost()
    {
        Remove(ref _ghost);
        Remove(ref _ghostBox);
    }

    private void ClearView()
    {
        HideGhost();
        Unhover();
        _aimed = null;
    }

    // The game measures a mesh once for each size it is held at.
    private PieceBox? Measure(string asset, float scale)
    {
        if (_boxes.TryGetValue((asset, scale), out var known))
            return known;

        PieceBox? box = props.TryMeasure(asset, scale, out var bounds) ? new PieceBox(bounds.Min, bounds.Max) : null;
        // No world yet is no answer to keep.
        if (box is not null)
            _boxes[(asset, scale)] = box;
        return box;
    }

    private void Remove(ref LocalPropHandle? handle)
    {
        if (handle is { } placed)
            props.Remove(placed);

        handle = null;
    }

    private static float Stepped(float degrees, float by) => BuildGrid.WrapDegrees(BuildGrid.StepToward(degrees, 0f, by));

    private readonly record struct HeldPiece(string Key, Vector3 Rotation, float Scale);

    private readonly record struct MovedPiece(long Id, HeldPiece? HandBefore, int SlotBefore);

    private readonly record struct Colour(byte Red, byte Green, byte Blue)
    {
        public static readonly Colour Fits = new(235, 225, 190);
        public static readonly Colour Unfit = new(225, 70, 60);
    }
}
