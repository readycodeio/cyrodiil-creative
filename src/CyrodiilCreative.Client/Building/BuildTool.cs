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

// Building, from the player's own view: the piece in hand hangs at the crosshair as a mesh without collision, where it
// would stand, and one press stands it there. The crosshair also takes a piece away or takes its like into the hand.
// What it aims at comes from the line the game's camera casts through the middle of the screen. The server checks
// every change again.
//
// The hand may hold a saved group instead of a piece (GroupHand): its bottom centre rests at the crosshair, it turns
// round the upright line and raises as a piece does, and a press stands all of it as one placing, or none of it. It
// stays in hand for the next one; a slot, the right mouse button, the catalogue or the end of building let it go.
// Game thread only.
[Service]
internal sealed partial class BuildTool(ILocalProps props, IInput input, IslandWorld island, PawnWatch pawn, GameMenus menus)
{
    public const int Slots = 9;

    // The hand holds nothing, or a piece that is on no slot of the bar (taken with the crosshair, or from the catalogue).
    public const int NoSlot = -1;

    private static readonly BuildAxis[] Axes = [BuildAxis.Yaw, BuildAxis.Pitch, BuildAxis.Roll];

    private readonly string?[] _bar = new string?[Slots];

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

    // A saved group in hand, and where its pieces would stand now.
    private readonly GroupHand _group = new(props, island.Catalogue);

    // The pieces the last stamp of the group in hand stood, by id: the precise tool picks them, right after it.
    private readonly List<long> _stamped = [];

    public bool IsOn { get; private set; }

    // The island building was turned on for, 0 until it stood in this game.
    private long _builtOn;

    // The arrival building last came on by itself for: the pawn's number (PawnWatch.Number) and the island's id.
    private (int Pawn, long Island) _cameOnFor;

    // The pawn's number as the last frame saw it.
    private int _pawnNumber;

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

    // The saved group in hand, null for none.
    public HeldGroup? Group => _group.Group;

    // Counts each time the builder chose what the hand holds (a slot, the catalogue, a piece at the crosshair, a group,
    // letting go), and each time building went on or off: a saved group asked for before, whose pieces come later, does
    // not land in the hand over what was chosen since (OwnGroups).
    public int HandChoices { get; private set; }

    // How many times the builder turned what is in hand (Q, E) since the game started: the page's checklist ticks "Turn
    // it" on it.
    public int Turns { get; private set; }

    // The builder asked for something that cannot be: why.
    public event Action<BuildRefusal>? Refused;

    // Something to tell the builder that is no refusal: a BuildNotice.
    public event Action<string>? Noticed;

    private void Start() => island.Model.Renamed += OnRenamed;

    public void Toggle()
    {
        IsOn = !IsOn;
        _builtOn = island.Model.IslandId;
        HandChoices++;
        if (!IsOn)
        {
            CancelMove();
            DropGroup();
            ClearView();
        }
    }

    // Building ends, if it is on, as the player asks to visit an island or go home: the game shows the island it leaves,
    // in the same place as the one it goes to, until its load, and the server builds nothing for them meanwhile
    // (OnTheWay).
    public void End()
    {
        _cameOnFor = (_pawnNumber, island.Model.IslandId);
        if (IsOn)
            Toggle();
    }

    // A saved group into the hand, turned as it was saved, in place of whatever the hand held. One whose pieces the
    // catalogue has all dropped since it was saved has nothing to hold: the builder hears so.
    public void TakeGroup(HeldGroup group)
    {
        if (!IsOn)
            return;

        if (group.Keys.Length == 0)
        {
            Noticed?.Invoke(BuildNotice.GroupEmpty);
            return;
        }

        HandChoices++;
        CancelMove();
        Empty();
        Slot = NoSlot;
        _lift = 0f;
        _group.Take(group);
    }

    // The group in hand let go, as the catalogue opens: the builder takes something else from it.
    public void LetGoOfGroup()
    {
        HandChoices++;
        DropGroup();
    }

    // The pieces the last stamp stood that still stand, for the precise tool to pick: once, while the group is in hand.
    public IReadOnlyList<long> TakeStamped()
    {
        if (_group.Group is null)
            return [];

        long[] stamped = [.. _stamped.Where(id => island.Model.TryFind(id, out _))];
        _stamped.Clear();
        return stamped;
    }

    // The bar's pieces, as the page keeps them: a key a slot, empty for none.
    public void SetBar(IReadOnlyList<string> keys)
    {
        for (var index = 0; index < Slots; index++)
            _bar[index] = index < keys.Count && island.Catalogue.TryNormalize(keys[index], out var key) ? key : null;

        // The slot the builder chose holds what the bar holds now: no new choice of theirs.
        if (Slot != NoSlot)
            TakeSlot(Slot);
    }

    // A slot of the bar into the hand, or with NoSlot the hand emptied.
    public void SelectSlot(int slot)
    {
        if (slot is < NoSlot or >= Slots)
            return;

        HandChoices++;
        TakeSlot(slot);
    }

    // The mouse wheel, as in Minecraft: the next slot of the bar (1 to the right, -1 to the left), round from the last to
    // the first. From the empty hand, the first slot or the last.
    public void StepSlot(int direction)
    {
        if (direction == 0)
            return;

        var from = Slot == NoSlot ? (direction > 0 ? -1 : Slots) : Slot;
        SelectSlot(((from + Math.Sign(direction)) % Slots + Slots) % Slots);
    }

    // The last piece stood, into the hand as it stood.
    public void HoldLast()
    {
        if (_last is not { } last)
            return;

        HandChoices++;
        CancelMove();
        Slot = Array.IndexOf(_bar, last.Key);
        Take(last.Key, last.Rotation, last.Scale);
    }

    // A group in hand turns round the upright line alone.
    public void Turn(int direction)
    {
        if ((_held is null && _group.Group is null) || direction == 0)
            return;

        var by = BuildSteps.TurnDegrees(StepsPerTile > 0) * Math.Sign(direction);
        Turns++;
        if (_group.Group is not null)
        {
            _group.Turn(by);
            return;
        }

        _rotation = Axis switch
        {
            BuildAxis.Yaw => _rotation with { Y = BuildGrid.TurnBy(_rotation.Y, by) },
            BuildAxis.Pitch => _rotation with { X = BuildGrid.TurnBy(_rotation.X, by) },
            BuildAxis.Roll => _rotation with { Z = BuildGrid.TurnBy(_rotation.Z, by) },
        };
    }

    // The next of yaw, pitch and roll for Turn. Not for a group in hand, which turns round the upright line alone.
    public void NextAxis()
    {
        if (_group.Group is null)
            Axis = Axes[(Array.IndexOf(Axes, Axis) + 1) % Axes.Length];
    }

    public void Straighten()
    {
        if (_group.Group is not null)
            return;

        _rotation = Vector3.Zero;
        _scale = 1f;
        _lift = 0f;
        Axis = BuildAxis.Yaw;
    }

    // A group in hand keeps its pieces' sizes.
    public void Resize(int direction)
    {
        if (_held is null)
            return;

        _scale = BuildSteps.NextScale(_scale, direction, StepsPerTile > 0);
    }

    // Up or down from where the piece rests, a step at a time.
    public void Raise(int direction)
    {
        if ((_held is null && _group.Group is null) || direction == 0)
            return;

        _lift = BuildGrid.StepToward(_lift, 0f, BuildSteps.LiftCentimetres(StepsPerTile > 0) * Math.Sign(direction));
    }

    public void NextGrid()
    {
        _stepIndex = (_stepIndex + 1) % BuildGrid.Steps.Length;
    }

    // The piece in hand stood where it hangs, or the group in hand.
    public void Place()
    {
        if (_group.Group is { } group)
        {
            Stamp(group);
            return;
        }

        // With nothing aimed (the game had no view to trace this frame) the press does nothing.
        if (_held is not { } key || !TryAct() || _aimed is not { } spot)
            return;

        if (_unfit != BuildRefusal.None)
        {
            Refused?.Invoke(_unfit);
            return;
        }

        if (_moving is { } moved)
        {
            // The piece keeps whether it blocks the way. Put down where it was lifted, nothing changed.
            var blocks = !island.Model.TryFind(moved.Id, out var lifted) || lifted.Spot.Collides;
            if (!island.Model.Move(moved.Id, spot with { Collides = blocks }))
                island.Model.PutBack(moved.Id);

            EndMove(moved);
            return;
        }

        if (island.Model.Place(key, spot) is null)
            return;

        _last = new HeldPiece(key, spot.Rotation, spot.Scale);
        _lastSpot = spot;
    }

    // The next piece of a row: the like of the last one stood, edge to edge with it along its own longer side, toward
    // where the builder looks.
    public void PlaceNext()
    {
        if (_moving is not null || _group.Group is not null || _last is not { } piece || _lastSpot is not { } last || !TryAct() || island.Model.Frame is not { } frame
            || !island.Measures.TryMeasure(piece.Key, last.Scale, out var box))
        {
            return;
        }

        var next = BuildRow.Next(last, box, _view);
        if (next.Position == last.Position)
            return;

        var unfit = Judge(frame, next, added: 1);
        if (unfit != BuildRefusal.None)
        {
            Refused?.Invoke(unfit);
            return;
        }

        if (island.Model.Place(piece.Key, next) is not null)
            _lastSpot = next;
    }

    // The piece at the crosshair taken away. With a piece of the island in hand, that one put back instead, and with a
    // group in hand, the group let go.
    public void RemoveAimed()
    {
        if (!MayBuild)
            return;

        if (_group.Group is not null)
        {
            LetGoOfGroup();
            return;
        }

        if (!TryAct())
            return;

        if (_moving is not null)
        {
            HandChoices++;
            CancelMove();
            return;
        }

        if (!TryFindAimed(out var piece))
            return;

        Unhover();
        island.Model.Remove(piece.Id);
    }

    // The piece at the crosshair into the hand as itself, to be stood somewhere else: the next press of the place key
    // moves it there. Pressed again, it goes back where it stood.
    public void Grab()
    {
        if (!TryAct())
            return;

        if (_moving is not null)
        {
            HandChoices++;
            CancelMove();
            return;
        }

        if (!TryFindAimed(out var piece))
            return;

        Unhover();
        if (!island.Model.Lift(piece.Id))
            return;

        HandChoices++;
        _moving = new MovedPiece(piece.Id, _held is { } held ? new HeldPiece(held, _rotation, _scale) : null, Slot);
        Slot = NoSlot;
        Take(piece.Key, piece.Spot.Rotation, piece.Spot.Scale);
    }

    // The like of the piece at the crosshair into the hand, turned and sized as that one stands.
    public void PickAimed()
    {
        if (!TryAct() || !TryFindAimed(out var piece))
            return;

        HandChoices++;
        CancelMove();
        Slot = Array.IndexOf(_bar, piece.Key);
        Take(piece.Key, piece.Spot.Rotation, piece.Spot.Scale);
    }

    // Building, in the world, on an island of one's own, with nothing else holding the mouse and keys.
    private bool MayBuild => IsOn && !IsPrecise && pawn.InWorld && island.Model is { Frame: not null, MayBuild: true } && !menus.IsAnyOpen;

    // Building, and the island stands whole in this game.
    private bool CanAct => MayBuild && !island.Model.IsRising;

    // Whether an action of the builder goes ahead. While the island still rises a click could reach through a piece not
    // yet standing to the one behind it: the action waits, and the builder hears why.
    private bool TryAct()
    {
        if (!MayBuild)
            return false;

        if (island.Model.IsRising)
            Noticed?.Invoke(BuildNotice.IslandRising);

        return !island.Model.IsRising;
    }

    // The player may no longer build on the island the game shows (a co-builder whose owner left), or the game shows
    // another island (a visit, the way home): building ends, and what the hand held of the island is let go, the moved
    // piece back where it stood and a group let go. The bar stays. Every frame, before the rest of the tool's.
    //
    // Building comes on by itself, as in Minecraft's creative mode, once for each arrival (the pawn of a load and the
    // island it shows) on an island the player may build on, once the island has come whole: B turns it off there for
    // good, and a visit asked, which ends it before the load, does not have it come back on the island the game still
    // shows, which the model keeps until the other island begins to come. A co-builder's comes back as they may build
    // again.
    public void FollowIsland() => FollowIsland(pawn.InWorld, pawn.Number);

    public void FollowIsland(bool inWorld, int pawnNumber)
    {
        _pawnNumber = pawnNumber;
        if (IsOn && island.Model.Frame is not null)
        {
            if (_builtOn == 0)
                _builtOn = island.Model.IslandId;

            if (!island.Model.MayBuild)
            {
                Toggle();
                _cameOnFor = default;
            }
            else if (island.Model.IslandId != _builtOn)
            {
                Toggle();
            }
        }

        if (IsOn || !inWorld || island.Model is not { Frame: not null, MayBuild: true, IsComplete: true } model || (pawnNumber, model.IslandId) == _cameOnFor)
            return;

        _cameOnFor = (pawnNumber, model.IslandId);
        Toggle();
    }

    [UpdateOrder(20)]
    private void Update()
    {
        FollowIsland();

        // The piece in hand went from the island meanwhile (an undo, the island sent anew): nothing is left to move.
        if (_moving is { } moved && !island.Model.TryFind(moved.Id, out _))
            EndMove(moved);

        if (!CanAct || island.Model.Frame is not { } frame || !props.TryTraceScreen(Aim.ScreenMiddle, Aim.ScreenMiddle, Aim.Reach, out var trace))
        {
            ClearView();
            return;
        }

        _view = trace.Direction;
        Vector3? hit = trace.Hit == ScreenHit.Nothing ? null : frame.ToLocal(trace.Location);
        if (_group.Group is { } group)
        {
            ShowGroup(frame, group, hit, trace);
            return;
        }

        if (_held is not { } key || !island.Catalogue.TryFindAsset(key, out var asset))
        {
            HideGhost();
            Hover(trace);
            return;
        }

        Unhover();
        PieceBox? box = island.Measures.TryMeasure(key, _scale, out var measured) ? measured : null;
        HoldHeight(input.IsKeyDown(ModifierKeys.Alt));
        var spot = BuildAim.Find(hit, frame.ToLocal(trace.Origin), trace.Direction, box ?? default, _rotation, _scale, StepsPerTile, _lift, _lockedZ);
        // A piece the builder carries is on the island already: putting it down adds none.
        var unfit = Judge(frame, spot, added: _moving is null ? 1 : 0);

        _aimed = spot;
        _unfit = unfit;
        ShowGhost(asset, frame.ToWorld(spot.Position), spot, box);
    }

    // The group in hand hangs with its bottom centre where a piece would rest, its first piece on the grid as it stood
    // when saved (GroupStamp.OnGrid), and may stand there only whole: every piece on the island, and room for all. It
    // follows the aim only once it moved by more than a hair (GroupHand.StandAt).
    private void ShowGroup(IslandFrame frame, HeldGroup group, Vector3? hit, ScreenTrace trace)
    {
        HideGhost();
        Unhover();
        HoldHeight(input.IsKeyDown(ModifierKeys.Alt));
        var turn = new Vector3(0f, _group.Yaw, 0f);
        var anchor = BuildAim.Find(hit, frame.ToLocal(trace.Origin), trace.Direction, GroupStamp.Box(group.Size), turn, 1f, StepsPerTile, _lift, _lockedZ);
        _group.StandAt(GroupStamp.OnGrid(anchor.Position, group.Spots[0], _group.Yaw, StepsPerTile));

        var spots = _group.Spots;
        var unfit = BuildRules.JudgeCount(island.Model.Count, spots.Count, island.Model.MostPieces);
        for (var index = 0; index < spots.Count && unfit == BuildRefusal.None; index++)
            unfit = BuildRules.Judge(frame.Shape, spots[index]);

        _aimed = anchor with { Position = _group.At ?? anchor.Position };
        _unfit = unfit;
        _group.Show(frame, Fits);
    }

    // The group in hand stood where it hangs, as one placing: one step of undo, and the server takes all of it or none.
    // With nothing aimed (the game had no view to trace this frame, or the group came into the hand since the last
    // frame) the press does nothing, as with a piece.
    private void Stamp(HeldGroup group)
    {
        if (!TryAct() || _aimed is null || _group.Spots.Count != group.Keys.Length)
            return;

        if (_unfit != BuildRefusal.None)
        {
            Refused?.Invoke(_unfit);
            return;
        }

        var stood = island.Model.PlaceMany(group.Keys, _group.Spots);
        if (stood.Count == 0)
            return;

        _stamped.Clear();
        _stamped.AddRange(stood);
    }

    // A piece of the last stamp has the server's id from now.
    private void OnRenamed(long was, long now)
    {
        var at = _stamped.IndexOf(was);
        if (at >= 0)
            _stamped[at] = now;
    }

    private void Stop()
    {
        island.Model.Renamed -= OnRenamed;
        CancelMove();
        DropGroup();
        ClearView();
    }

    private void TakeSlot(int slot)
    {
        CancelMove();
        Slot = slot;
        if (slot == NoSlot || _bar[slot] is not { } key)
            Empty();
        else
            Take(key, Vector3.Zero, 1f);
    }

    private void DropGroup()
    {
        if (_group.Group is null)
            return;

        _group.LetGo();
        _stamped.Clear();
        _aimed = null;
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
    }

    // While the key is held the piece keeps the height it had when the key went down, so a row of walls or a floor over
    // nothing stays level whatever the crosshair passes over.
    private void HoldHeight(bool held)
    {
        if (!held)
            _lockedZ = null;
        else if (_lockedZ is null && _aimed is { } aimed)
            _lockedZ = aimed.Position.Z;
    }

    // Whether the piece may stand so with this many more on the island, as the server will judge it.
    private BuildRefusal Judge(IslandFrame frame, PieceSpot spot, int added) =>
        BuildRules.Judge(frame.Shape, spot) is var refusal and not BuildRefusal.None
            ? refusal
            : BuildRules.JudgeCount(island.Model.Count, added, island.Model.MostPieces);

    private bool TryFindAimed(out LocalPiece piece)
    {
        piece = null!;
        return props.TryTraceScreen(Aim.ScreenMiddle, Aim.ScreenMiddle, Aim.Reach, out var trace) && island.Model.TryFindAimed(trace, Aim.Reach, out piece!);
    }

    private void Take(string key, Vector3 rotation, float scale)
    {
        DropGroup();
        _held = key;
        _rotation = rotation;
        _scale = Math.Clamp(scale, PieceSpot.LeastScale, PieceSpot.MostScale);
        _lift = 0f;
        _lockedZ = null;
    }

    private void Empty()
    {
        DropGroup();
        _held = null;
        _aimed = null;
        _lockedZ = null;
        HideGhost();
    }

    // With an empty hand the game outlines the piece the crosshair is on: the one a press would take away or pick.
    private void Hover(ScreenTrace trace)
    {
        var aimed = island.Model.TryFindAimed(trace, Aim.Reach, out var piece) ? piece : null;
        if (aimed?.Id == _hoveredId)
            return;

        Unhover();
        if (aimed is not { Handle: { } handle } || island.Model.Frame is not { } frame)
            return;

        _hoveredId = aimed.Id;
        if (island.Catalogue.TryFind(aimed.Key, out var entry) && entry.IsFlame && island.Measures.TryMeasure(aimed.Key, aimed.Spot.Scale, out var flames))
        {
            // A flame has no mesh for the game to outline: a box marks it.
            _hoverBox = props.PlaceBox(new BoxOutline(frame.ToWorld(aimed.Spot.Position) + flames.Center, flames.Size / 2f, 0f,
                OutlineColour.Fits.Red, OutlineColour.Fits.Green, OutlineColour.Fits.Blue, Aim.OutlineThickness));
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

        var center = position + PreciseMove.TurnRound(bounds.Center, Vector3.Zero, spot.Rotation.Y);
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
        var colour = shown.Fits ? OutlineColour.Fits : OutlineColour.Unfit;
        _ghostBox = props.PlaceBox(new BoxOutline(center, shown.Half, spot.Rotation.Y, colour.Red, colour.Green, colour.Blue, Aim.OutlineThickness));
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
        _group.Hide();
        Unhover();
        _aimed = null;
    }

    private void Remove(ref LocalPropHandle? handle)
    {
        if (handle is { } placed)
            props.Remove(placed);

        handle = null;
    }

    private readonly record struct HeldPiece(string Key, Vector3 Rotation, float Scale);

    private readonly record struct MovedPiece(long Id, HeldPiece? HandBefore, int SlotBefore);
}
