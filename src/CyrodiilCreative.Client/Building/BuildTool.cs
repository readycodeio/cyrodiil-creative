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
// With nothing carried, the right mouse button held on a piece for half a second takes it away, and held on, each next
// piece the aim comes onto after a hold of its own (RemoveHold).
//
// The same hold clears a reference of the game's own world (WorldRefs: a rock, a wall, a ruin the game itself stands
// at the island's location). What a press takes is decided as the button goes down: with the aim on a piece, or on
// nothing a hold takes, it takes pieces alone, as ever; with the aim on a reference of the game's, it takes those
// alone, each after a hold of its own. So a sweep over pieces never eats the land behind them. The game outlines no
// reference of its own world: the page says at the crosshair that the aim is on one, and draws the hold's ring in
// another colour. Nothing shows ahead of the server's answer either: the reference goes once the server has taken it
// out of the island's world, and until then it is passed over, so the hold does not ask for it twice.
//
// The builder aims with the game's crosshair, in the middle of the screen, or, in the view from above (Overview), with
// the mouse's cursor, wherever on the screen it is (AimAt): everything the tool does at its aim it does there.
//
// What the builder did is said as a sound's name too (Sounded, BuildSound), for BuildSounds to play: the tool itself
// plays nothing. Game thread only.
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

    // The yaw the builder gave the piece in hand round the upright line: the frame its tilts go by (BuildTilt), kept
    // apart since the rotation's own yaw is no longer it once the piece is tipped round both level lines.
    private float _heading;
    private float _scale = 1f;
    private float _lift;
    private float? _lockedZ;
    private GridChoice _grid = GridChoice.Default;

    // G, tapped or held (GridKey): while it is held past a moment the page shows the grid's sizes.
    private GridKey _gridKey;

    // The last piece stood with the crosshair, by its key: the next of its row is the like of it.
    private string? _lastKey;

    // Where on the screen the builder aims, in shares of it, how far into the world the line through it reaches, and
    // whether it is the cursor of the view from above.
    private float _aimX = Aim.ScreenMiddle;
    private float _aimY = Aim.ScreenMiddle;
    private float _reach = Aim.Reach;
    private bool _fromAbove;

    // The way the view from above looks along the ground (LookAlong): what is away from the builder there.
    private Vector3 _aheadFromAbove;

    // What stands at the aim now: the spot, on the island, and whether a piece may stand there.
    private PieceSpot? _aimed;
    private BuildRefusal _unfit;

    // The yaw a wall adds to the hand's own for a piece that shows with its back to it (SurfaceHold.BackTo), 0 for
    // none.
    private float _wallTurn;

    private LocalPropHandle? _ghost;
    private GhostMesh _ghostOf;
    private LocalPropHandle? _ghostBox;
    private OutlineBox _ghostBoxOf;
    private LocalPropHandle? _hovered;
    private LocalPropHandle? _hoverBox;
    private long? _hoveredId;

    // The right mouse button held to take pieces away, the button of the machine it is read from, and the outline of
    // the piece it is held on where the tool made one.
    private RemoveHold _hold;
    private Key _holdButton = Key.RIGHT_MOUSE_BUTTON;
    private LocalPropHandle? _removeLit;

    // The same button held to clear references of the game's own world: whether this press takes those (and not
    // pieces), the hold on the one at the aim, by its ref id, and the ones this press asked the server to clear, which
    // stand at the aim until the server's answer reaches the game.
    private bool _takesWorld;
    private RemoveHold _clearing;
    private readonly HashSet<uint> _askedToClear = [];

    // The builder was told once, since the game started, how a cleared reference comes back.
    private bool _toldOfClearing;

    // Q or E held: the turning goes on by itself (HeldTurn).
    private HeldTurn _turning;

    // The piece of the island in hand to be stood somewhere else, and what the hand held before it.
    private MovedPiece? _moving;

    // Where the last piece was stood, for the next of its row, and the way the builder looks.
    private PieceSpot? _lastSpot;
    private Vector3 _view;

    // From the last piece of the row to the next, once the row has a second piece: the row goes on the same way until
    // the builder aims it another way, or stands a piece with the crosshair. Null for a row not begun.
    private Vector3? _rowStep;

    // The builder holds the row's key: the next piece of the row shows where it would stand, on the side of the last one
    // nearest the way they look.
    private bool _aimingRow;
    private LocalPropHandle? _rowGhost;
    private GhostMesh _rowGhostOf;
    private LocalPropHandle? _rowBox;
    private OutlineBox _rowBoxOf;

    // Whether the row's next piece may stand where it shows, null while none shows.
    private bool? _rowFits;

    // A saved group in hand, and where its pieces would stand now.
    private readonly GroupHand _group = new(props, island.Catalogue);

    // The pieces the last stamp of the group in hand stood, by id: the precise tool picks them, right after it.
    private readonly List<long> _stamped = [];

    public bool IsOn { get; private set; }

    // The island building was turned on for, 0 until it stood in this game.
    private long _builtOn;

    // The arrival building last came on by itself for: the pawn's number (PawnWatch.Number) and the island's id.
    private PawnOnIsland _cameOnFor;

    // The pawn left off the island (IslandWorld.LeftAwayFor) that building ended for, so that B has it on again there.
    private int _awayFor;

    // The pawn's number as the last frame saw it.
    private int _pawnNumber;

    public bool IsMoving => _moving is not null;

    // The precise tool has the island for now (PreciseTool): the crosshair stands and takes nothing.
    public bool IsPrecise { get; set; }

    // The photo mode is on (PhotoMode): building waits as it is, and nothing of the tool shows in the picture.
    public bool IsSetAside { get; set; }

    public int Slot { get; private set; } = NoSlot;

    public string Held => _held ?? string.Empty;

    public float StepsPerTile => _grid.StepsPerTile;

    // Whether the grid's lines are drawn round the piece in hand (GridLines), that piece's ground plan now, in the
    // island's own measures (null with nothing shown), and whether it stands as a surface has it (T) and not on the
    // grid.
    public bool ShowsGridLines { get; private set; } = true;

    public Footprint? GhostFootprint { get; private set; }

    public bool GhostOnSurface { get; private set; }

    public BuildAxis Axis { get; private set; }

    // How the piece in hand holds to the surface the aim is on: not at all, standing on it, or with its back to it.
    public SurfaceHold Surface { get; private set; }

    public float Scale => _scale;

    public float Lift => _lift;

    // The turn the piece in hand has, as the builder gave it: pitch, yaw and roll in degrees (PieceSpot.Rotation).
    public Vector3 Rotation => _rotation;

    public bool IsHeightLocked => _lockedZ is not null;

    // The height what is in hand is held at (Alt), over the island's ground, in centimetres: 0 while none is held.
    public float LockedLevel => _lockedZ ?? 0f;

    // The piece in hand is tipped: turned round another line than the upright one (R, then Q or E), or taken so from
    // one that stands tipped. The page says so, since a piece that leans is the one thing Q and E do not undo. A piece
    // tipped and brought back by the same steps reads as upright again: a tilt leaves no rounding in its pitch and
    // roll (BuildTilt.OnStepDegrees).
    public bool IsTipped => _held is not null && (_rotation.X != 0f || _rotation.Z != 0f);

    // Whether what shows may stand where it shows: the piece or group in hand at the crosshair, or, while the row is
    // aimed, its next piece.
    public bool Fits => _rowFits ?? (_aimed is not null && _unfit == BuildRefusal.None);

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

    // Something the builder did that is heard: a BuildSound.
    public event Action<string>? Sounded;

    private void Start() => island.Model.Renamed += OnRenamed;

    // The view from above: the builder aims with the mouse's cursor, at this point of the screen, from a camera that
    // stands this far off at most.
    public void AimAt(float x, float y, float reach)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(reach))
            return;

        _aimX = Math.Clamp(x, 0f, 1f);
        _aimY = Math.Clamp(y, 0f, 1f);
        _reach = MathF.Max(reach, Aim.Reach);
        _fromAbove = true;
    }

    // The view from above looks this way along the ground (OverviewRig.Ahead), up the screen: a tilt of the piece in
    // hand goes by it there, since the line through the cursor leans wherever the cursor is.
    public void LookAlong(Vector3 ahead)
    {
        if (float.IsFinite(ahead.X) && float.IsFinite(ahead.Y))
            _aheadFromAbove = ahead with { Z = 0f };
    }

    // The game's own view again: the builder aims with the crosshair.
    public void AimWithCrosshair()
    {
        _aimX = Aim.ScreenMiddle;
        _aimY = Aim.ScreenMiddle;
        _reach = Aim.Reach;
        _fromAbove = false;
    }

    // B: building on or off, by the player's own hand, and heard.
    public void Toggle()
    {
        Switch();
        Sounded?.Invoke(IsOn ? BuildSound.On : BuildSound.Off);
    }

    // Building on or off without a sound: as it comes on by itself for an arrival, and ends with the right to build.
    private void Switch()
    {
        IsOn = !IsOn;
        _builtOn = island.Model.IslandId;
        HandChoices++;
        if (!IsOn)
        {
            CancelMove();
            DropGroup();
            _aimingRow = false;
            ClearView();
        }
    }

    // Building ends, if it is on, as the player asks to visit an island or go home, or moves their island to another
    // location: the game shows the island it leaves until its load, a piece is placed in an island's own measures, so
    // a click meanwhile would be a piece on the island they go to, and the server builds nothing for them meanwhile
    // (OnTheWay).
    public void End()
    {
        _cameOnFor = new PawnOnIsland(_pawnNumber, island.Model.IslandId);
        if (IsOn)
            Switch();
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
        Sounded?.Invoke(BuildSound.Take);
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
        Sounded?.Invoke(BuildSound.Slot);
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

    // The mouse wheel while building: the next slot of the bar, or while the grid's sizes show (G held), the next
    // size, 1 a size finer and -1 coarser, and the hand keeps what it holds. The sizes lie from the coarsest at the
    // left to the finest at the right, so the wheel goes through them the way it goes through the bar.
    public void Wheel(int direction)
    {
        if (IsPickingGrid)
            StepGrid(direction);
        else
            StepSlot(direction);
    }

    // Q, E: what is in hand turns a step, a piece round the line R set (Axis). Round the upright line it turns where
    // it stands, and its heading with it. Tipped, it goes by where the builder looks, whatever way it was turned
    // before (BuildTilt): forward, above zero (E) tips its top away from them and below zero (Q) toward them;
    // sideways, E tips it to their right and Q to their left.
    //
    // A group in hand turns round the upright line alone. Fine: by a degree, whatever the grid. Quiet: not heard, as
    // the steps of a held key are not.
    public void Turn(int direction, bool fine = false, bool quiet = false)
    {
        if ((_held is null && _group.Group is null) || direction == 0)
            return;

        var by = (fine ? BuildSteps.FineTurnDegrees : BuildSteps.TurnDegrees(StepsPerTile > 0)) * Math.Sign(direction);
        Turns++;
        if (!quiet)
            Sounded?.Invoke(BuildSound.Step);

        if (_group.Group is not null)
        {
            _group.Turn(by);
            return;
        }

        if (Axis == BuildAxis.Yaw)
        {
            var turned = BuildGrid.TurnBy(_heading, by);
            _rotation = BuildTilt.TurnUpright(_rotation, _heading, turned);
            _heading = turned;
            return;
        }

        var view = TiltView;
        _rotation = Axis == BuildAxis.Pitch
            ? BuildTilt.Forward(_rotation, _heading, view, by)
            : BuildTilt.Sideways(_rotation, _heading, view, by);
    }

    // Where the builder looks, for a tilt of the piece in hand: along the line through the crosshair, or in the view
    // from above the way that view looks (up the screen). A piece with its back to a wall (T) shows turned by the
    // wall's facing on top of the hand's own turn: the view is turned back by as much, so the tilt is right for the
    // piece as it shows.
    private Vector3 TiltView => PreciseMove.TurnRound(_fromAbove ? _aheadFromAbove : _view, Vector3.Zero, -_wallTurn);

    // Q or E went down: one step, and for as long as the key stays down the turning goes on by itself (KeepTurning,
    // every frame). The key is read from the machine, so this holds in the view from above too, where the page hears
    // the press and says it once.
    public void BeginTurn(int direction, bool fine, float now)
    {
        if ((_held is null && _group.Group is null) || direction == 0 || !MayBuild)
            return;

        Turn(direction, fine);
        _turning.Press(direction, fine, now);
    }

    // A notch of the wheel with Ctrl: one step and no more, as a tap of Q (below zero) or E.
    public void TurnOnce(int direction)
    {
        if (MayBuild)
            Turn(direction);
    }

    private void KeepTurning(float now)
    {
        if (_turning.Direction == 0)
            return;

        if (!MayBuild || !input.IsKeyDown(_turning.Direction < 0 ? Key.Q : Key.E))
        {
            _turning.Release();
            return;
        }

        for (var steps = _turning.Advance(now); steps > 0; steps--)
            Turn(_turning.Direction, _turning.IsFine, quiet: true);
    }

    // The next of yaw, pitch and roll for Turn. Not for a group in hand, which turns round the upright line alone.
    public void NextAxis()
    {
        if (_group.Group is not null)
            return;

        Axis = Axes[(Array.IndexOf(Axes, Axis) + 1) % Axes.Length];
        Sounded?.Invoke(BuildSound.Step);
    }

    // T: the next way the piece in hand holds to the surface the aim is on (SurfaceHold), round. A group in hand
    // stands upright whatever is set.
    public void NextSurface()
    {
        Surface = Surface switch
        {
            SurfaceHold.Off => SurfaceHold.StandOn,
            SurfaceHold.StandOn => SurfaceHold.BackTo,
            _ => SurfaceHold.Off,
        };
        Sounded?.Invoke(BuildSound.Step);
    }

    // R held: the piece in hand as it comes out of the catalogue, with no turn round any line, at its own size and
    // at no height over where it rests, and Q and E turning it round the upright line again. Not a group in hand.
    public void Straighten()
    {
        if (_group.Group is not null)
            return;

        _rotation = Vector3.Zero;
        _heading = 0f;
        _scale = 1f;
        _lift = 0f;
        Axis = BuildAxis.Yaw;
        Sounded?.Invoke(BuildSound.Step);
    }

    // A group in hand keeps its pieces' sizes.
    public void Resize(int direction)
    {
        if (_held is null)
            return;

        _scale = BuildSteps.NextScale(_scale, direction, StepsPerTile > 0);
        Sounded?.Invoke(BuildSound.Step);
    }

    // Up or down from where the piece rests, a step at a time. While its height is held (Alt) the level it is held at
    // goes up or down with it, by the same steps counted from the island's ground: a floor is laid a storey higher
    // without letting go of the key. The piece's own height goes too, so that it stays where the builder brought it
    // once the key comes up, over what it rested on: a height that went back with the key gave the builder nothing.
    public void Raise(int direction)
    {
        if ((_held is null && _group.Group is null) || direction == 0)
            return;

        var by = BuildSteps.LiftCentimetres(StepsPerTile > 0) * Math.Sign(direction);
        _lift = BuildGrid.StepToward(_lift, 0f, by);
        if (_lockedZ is { } level)
            _lockedZ = BuildGrid.StepToward(level, 0f, by);

        Sounded?.Invoke(BuildSound.Step);
    }

    // G tapped: the grid on, or off. Off is no grid, and on again is the size it had.
    public void ToggleGrid()
    {
        _grid = _grid.Toggle();
        Sounded?.Invoke(BuildSound.Step);
    }

    // The wheel while the grid's sizes show (G held): a grid a size finer (1) or coarser (-1). At the finest
    // and the coarsest it stays, without a sound. A grid that is off comes back at the size it had.
    public void StepGrid(int direction)
    {
        var stepped = _grid.Step(direction);
        if (stepped == _grid)
            return;

        _grid = stepped;
        Sounded?.Invoke(BuildSound.Step);
    }

    // The grid's sizes show on the page, for as long as G is held past a moment: the wheel then goes through them.
    public bool IsPickingGrid => _gridKey.IsPicking;

    // G went down. What it does is known as it comes up or stays down (FollowGridKey, every frame). The key is read
    // from the machine, so this holds in the view from above too, where the page hears the press and says it.
    public void PressGridKey(float now)
    {
        if (IsOn)
            _gridKey.Press(now);
    }

    // G is no longer the tool's (a window took the keys, building ended): the sizes go, and nothing is switched as
    // the key comes up.
    public void LetGoOfGridKey() => _gridKey.Release();

    // A frame of G: a tap come up turns the grid on or off, and a hold past its moment shows the sizes, heard once
    // as they come.
    public void FollowGridKey(float now)
    {
        if (!IsOn)
        {
            _gridKey.Release();
            return;
        }

        var wasPicking = _gridKey.IsPicking;
        if (_gridKey.Advance(now, input.IsKeyDown(Key.G)))
            ToggleGrid();
        else if (_gridKey.IsPicking && !wasPicking)
            Sounded?.Invoke(BuildSound.Hover);
    }

    // How long Ctrl and Delete are held before every piece of the island goes, in seconds: three times a piece's own
    // hold, with the count of what goes at the aim meanwhile.
    public const float ClearIslandSeconds = 1.5f;

    // Pieces gone within this long after the owner asked are what they asked for.
    private const float ClearedWithinSeconds = 5f;

    // Since when the two keys are held, null while they are not, and when the island was last asked to be cleared, null
    // once the builder was told that it is.
    private float? _clearKeySince;
    private float? _clearAskedAt;

    // Ctrl and Delete are held: the page draws the hold's ring and says how many pieces go.
    public bool IsClearingIsland => _clearKeySince is not null;

    // Ctrl and Delete went down: held on, they take every piece off the island (FollowClearKey, every frame). The owner's
    // alone, and nothing on an island with no piece.
    public void PressClearKey(float now)
    {
        if (!TryAct())
            return;

        if (island.Model.Role != IslandRole.Owner)
            Refused?.Invoke(BuildRefusal.NotYours);
        else if (island.Model.Count > 0)
            _clearKeySince ??= now;
    }

    // A frame of the two keys, read from the machine: let go sooner, the island stays as it is. And once the island is
    // clear after it was asked, the builder hears how its pieces come back.
    public void FollowClearKey(float now)
    {
        if (_clearKeySince is { } since)
        {
            if (!CanAct || !input.IsKeyDown(Key.DEL) || !input.IsKeyDown(ModifierKeys.Control))
                _clearKeySince = null;
            else if (now - since >= ClearIslandSeconds)
                ClearIsland(now);
        }

        if (_clearAskedAt is not { } asked)
            return;

        var cleared = island.Model.Count == 0;
        if (cleared || now - asked >= ClearedWithinSeconds)
            _clearAskedAt = null;

        if (cleared)
            Noticed?.Invoke(BuildNotice.IslandCleared);
    }

    // Every piece off the island, by the two keys or the button of the island's panel, where the page asks only once it
    // was held long enough. What the hand carries of the island is let go first.
    public void ClearIsland(float now)
    {
        _clearKeySince = null;
        if (island.Model is not { Frame: not null, Role: IslandRole.Owner, Count: > 0 })
            return;

        CancelMove();
        _clearAskedAt = now;
        island.RemoveAllPieces();
        Sounded?.Invoke(BuildSound.Remove);
    }

    // L: the grid's lines shown round the piece in hand, or not. The grid itself stays as it is.
    public void ToggleGridLines()
    {
        ShowsGridLines = !ShowsGridLines;
        Sounded?.Invoke(BuildSound.Step);
    }

    // The piece in hand stood where it hangs, or the group in hand.
    public void Place()
    {
        // From above the click comes with the cursor's place, said since the last frame looked: the piece stands where
        // the cursor is now, not where it hung a frame ago.
        if (_fromAbove)
            Look();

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
            Sounded?.Invoke(BuildSound.Place);
            return;
        }

        if (island.Model.Place(key, spot) is null)
            return;

        // A piece stood with the crosshair begins a row anew.
        _lastKey = key;
        _lastSpot = spot;
        _rowStep = null;
        Sounded?.Invoke(BuildSound.Place);
    }

    // The next piece of a row: the like of the last one stood, edge to edge with it. A row goes on the way it began:
    // its second piece along the last one's own longer side, toward where the builder looks, and each one after that
    // the same way on. Aimed (the builder held the key and saw where the piece would stand, AimRow), it goes to the side
    // of the last one nearest the way the builder looks, and the row goes on that way from there.
    public void PlaceNext(bool aimed = false)
    {
        _aimingRow = false;
        if (!TryFindNext(aimed, out var key, out var next, out var step) || !TryAct() || island.Model.Frame is not { } frame)
            return;

        var unfit = Judge(frame, next, added: 1);
        if (unfit != BuildRefusal.None)
        {
            Refused?.Invoke(unfit);
            return;
        }

        if (island.Model.Place(key, next) is null)
            return;

        _lastSpot = next;
        _rowStep = step;
        Sounded?.Invoke(BuildSound.Place);
    }

    // The builder holds the row's key, or let it go: while held, the next piece of the row shows where it would stand
    // (Update), and follows the way they look.
    public void AimRow(bool aiming) => _aimingRow = aiming && MayBuild;

    // The next piece of the row and the step to it from the last one. Nothing with a piece of the island or a group in
    // hand, before a first piece was stood, or for a piece with no size to go by.
    private bool TryFindNext(bool aimed, out string key, out PieceSpot next, out Vector3 step)
    {
        key = string.Empty;
        next = default;
        step = default;
        if (_moving is not null || _group.Group is not null || _lastKey is not { } lastKey || _lastSpot is not { } last
            || !island.Measures.TryMeasure(lastKey, last.Scale, out var box))
        {
            return false;
        }

        step = aimed ? BuildRow.StepToward(last, box, _view) : _rowStep ?? BuildRow.StepAlong(last, box, _view);
        key = lastKey;
        next = last with { Position = last.Position + step };
        return step != Vector3.Zero;
    }

    // The hand carries something of the island: a piece being moved, or a saved group. The right mouse button then lets
    // go of it, and takes nothing away.
    public bool IsCarrying => _moving is not null || _group.Group is not null;

    // The hand holds something a turn key turns: a piece, or a saved group.
    public bool HasInHand => _held is not null || _group.Group is not null;

    // The right mouse button is held on a piece, to take it away once it was held long enough, and how many such holds
    // began: the page draws its ring anew for each.
    public bool IsRemoving => _hold.Target is not null || IsClearing;

    public int RemoveHolds => _hold.Begun + _clearing.Begun;

    // The button is held on a reference of the game's own world, to clear it: the page draws that hold's ring in
    // another colour.
    public bool IsClearing => _clearing.Target is not null;

    // The empty hand's aim is on a reference of the game's own world that the button, held, would clear: the page says
    // so at the crosshair, since the game outlines no such thing.
    public bool AimsAtWorld { get; private set; }

    // The piece of the island the aim is on, by its catalogue key, empty for none: the one the middle button would
    // copy, M would move and the right button, held, would take away. With the empty hand it is the piece the game
    // outlines. With a piece in hand nothing outlines it, so the page names it under the crosshair. Empty while the
    // hand carries something of the island (a piece being moved, a saved group): those buttons then let go of it.
    public string AimedKey { get; private set; } = string.Empty;

    // The right mouse button went down with nothing carried: for as long as it stays down, the piece at the aim goes
    // once the button was held on it for RemoveHold.Seconds, and then the next the aim comes onto, after a hold of its
    // own (AdvanceRemoval, every frame). A press alone takes nothing away, so a slip of the hand costs no piece, and the
    // ring the page draws round the aim says how far along each hold is.
    public void BeginRemove(float now)
    {
        if (IsCarrying || _hold.IsOn || !TryAct())
            return;

        // The press came as the game's right button. With the mouse's buttons swapped in Windows that is the left one
        // of the machine, which is the one IsKeyDown reads: the hold follows whichever of the two is down now.
        _holdButton = !input.IsKeyDown(Key.RIGHT_MOUSE_BUTTON) && input.IsKeyDown(Key.LEFT_MOUSE_BUTTON) ? Key.LEFT_MOUSE_BUTTON : Key.RIGHT_MOUSE_BUTTON;

        // What the aim is on now decides what the press takes: the game's own world only when it went down on it.
        FindAimed(out _, out var reference);
        _takesWorld = reference is not null;
        _askedToClear.Clear();
        _hold.Begin();
        _clearing.Begin();
        AdvanceRemoval(now);
    }

    // The right mouse button came up, or was dragged: what it was held on stays.
    public void EndRemove()
    {
        LightHeld(null);
        _hold.End();
        _clearing.End();
    }

    // The hold goes on only with the button still down, which is the machine's own word (the page of the view from above
    // says its going up too, but its browser does not always hear one). The piece at the aim is the one held on: as
    // the aim comes onto another its hold begins anew, and a piece held on long enough is taken away.
    public void AdvanceRemoval(float now)
    {
        if (!_hold.IsOn)
            return;

        if (!input.IsKeyDown(_holdButton) || !CanAct || IsCarrying)
        {
            EndRemove();
            return;
        }

        FindAimed(out var aimed, out var reference);
        if (_takesWorld)
        {
            AdvanceClearing(now, reference);
            return;
        }

        var was = _hold.Target;
        var gone = _hold.Advance(now, aimed?.Id);
        if (_hold.Target != was)
            LightHeld(_hold.Target is null ? null : aimed);

        if (gone is not { } id)
            return;

        if (_hoveredId == id)
            Unhover();

        if (island.Model.Remove(id))
            Sounded?.Invoke(BuildSound.Remove);
    }

    // A press that takes the game's own world: the reference at the aim is the one held on, and held on long enough,
    // the server is asked to clear it. It stands there until the server's answer reaches the game: asked for, it is
    // passed over, and what the aim is on once it is gone starts a hold of its own.
    private void AdvanceClearing(float now, AimedReference? reference)
    {
        var aimed = reference is { } found && !_askedToClear.Contains(found.RefId) ? reference : null;
        if (_clearing.Advance(now, aimed?.RefId) is null || aimed is not { } held)
            return;

        _askedToClear.Add(held.RefId);
        island.ClearReference(held.RefId, held.At);
        Sounded?.Invoke(BuildSound.Remove);
        if (!_toldOfClearing)
        {
            _toldOfClearing = true;
            Noticed?.Invoke(BuildNotice.WorldCleared);
        }
    }

    // The piece the button is held on is outlined for as long as it is, so the builder sees which one goes. An empty
    // hand outlines the piece at its aim already (Hover): the tool makes an outline of its own only with something in
    // hand, and takes away only its own.
    private void LightHeld(LocalPiece? piece)
    {
        if (_removeLit is { } lit && lit != _hovered && island.Model.TryFind(lit, out _))
            props.Highlight(lit, highlighted: false);

        _removeLit = null;
        if (piece is not { Handle: { } handle } || _hoveredId == piece.Id)
            return;

        props.Highlight(handle, highlighted: true);
        _removeLit = handle;
    }

    // The right mouse button pressed with something carried: it is let go, a piece being moved back where it stood
    // and a saved group away. It takes nothing off the island.
    public void LetGo()
    {
        if (!MayBuild)
            return;

        if (_group.Group is not null)
        {
            LetGoOfGroup();
            Sounded?.Invoke(BuildSound.Back);
            return;
        }

        if (_moving is null || !TryAct())
            return;

        HandChoices++;
        CancelMove();
        Sounded?.Invoke(BuildSound.Back);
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
            Sounded?.Invoke(BuildSound.Back);
            return;
        }

        if (!TryFindAimed(out var piece))
            return;

        Unhover();
        if (!island.Model.Lift(piece.Id))
            return;

        HandChoices++;
        _moving = new MovedPiece(piece.Id, _held is { } held ? new HeldPiece(held, _rotation, _heading, _scale) : null, Slot, Surface);
        Slot = NoSlot;
        TakeAsItStands(piece.Key, piece.Spot.Rotation, piece.Spot.Scale);
        Sounded?.Invoke(BuildSound.Take);
    }

    // The like of the piece at the crosshair into the hand, turned and sized as that one stands. With the height held
    // (Alt) and something in hand, the hand keeps what it holds and takes that piece's level instead: what is in hand
    // stands as high as that piece does for as long as the key stays down, its origin level with that piece's own, as
    // the game's kits are laid (a storey's floors and walls share a height). So a floor goes on beside one that was
    // raised, and a wall stands on the level of the one across the room.
    public void PickAimed()
    {
        if (!TryAct() || !TryFindAimed(out var piece))
            return;

        if (HasInHand && input.IsKeyDown(ModifierKeys.Alt))
        {
            _lockedZ = piece.Spot.Position.Z;
            Sounded?.Invoke(BuildSound.Step);
            return;
        }

        HandChoices++;
        CancelMove();
        Slot = Array.IndexOf(_bar, piece.Key);
        TakeAsItStands(piece.Key, piece.Spot.Rotation, piece.Spot.Scale);
        Sounded?.Invoke(BuildSound.Take);
    }

    // Building, in the world, on an island of one's own, with nothing else holding the mouse and keys, and not set
    // aside for a picture.
    private bool MayBuild => IsOn && !IsPrecise && !IsSetAside && pawn.InWorld && island.Model is { Frame: not null, MayBuild: true } && !menus.IsAnyOpen;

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
    // again. One who travelled off the island by the game's map has nothing to build on there: building ends as the
    // server leaves them, and comes on only as they come back onto it.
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
                Switch();
                _cameOnFor = default;
            }
            else if (island.Model.IslandId != _builtOn)
            {
                Switch();
            }
        }

        if (IsOn && pawnNumber != 0 && island.LeftAwayFor == pawnNumber && _awayFor != pawnNumber)
        {
            _awayFor = pawnNumber;
            Switch();
        }

        if (IsOn || !inWorld || island.IsOff || island.Model is not { Frame: not null, MayBuild: true, IsComplete: true } model || new PawnOnIsland(pawnNumber, model.IslandId) == _cameOnFor)
            return;

        _cameOnFor = new PawnOnIsland(pawnNumber, model.IslandId);
        Switch();
    }

    [UpdateOrder(20)]
    private void Update()
    {
        FollowIsland();
        AdvanceRemoval(Time.Elapsed);
        KeepTurning(Time.Elapsed);
        FollowGridKey(Time.Elapsed);
        FollowClearKey(Time.Elapsed);

        // The piece in hand went from the island meanwhile (an undo, the island sent anew): nothing is left to move.
        if (_moving is { } moved && !island.Model.TryFind(moved.Id, out _))
            EndMove(moved);

        Look();
    }

    // What the builder aims at now, and what shows of it: the piece or group in hand where it would stand, the row's
    // next piece, or with an empty hand the outline of the piece at the aim. Every frame, and again before a placing
    // from above.
    private void Look()
    {
        AimsAtWorld = false;
        AimedKey = string.Empty;
        if (!CanAct || island.Model.Frame is not { } frame || !props.TryTraceScreen(_aimX, _aimY, _reach, out var trace))
        {
            ClearView();
            return;
        }

        _view = trace.Direction;

        // While the row is aimed, its next piece is all that shows: the hand's own would hang beside it, and a click
        // then stands nothing.
        if (ShowRow(frame))
        {
            HideGhost();
            Unhover();
            _aimed = null;
            return;
        }

        // What the line is on: what it hit, or the island's ground carried on (the sea past the slab), so a piece hangs
        // where the builder points and not a few steps before their face. With no ground either, the crosshair is in
        // the open air, where a piece stands a fixed way ahead (BuildAim.Find). From above that is the sky: the hand
        // shows nothing, and a click stands nothing.
        var hit = BuildAim.FindSurface(trace.Hit == ScreenHit.Nothing ? null : frame.ToLocal(trace.Location), trace.Hit == ScreenHit.World,
            frame.ToLocal(trace.Origin), trace.Direction);
        if (hit is null && _fromAbove && (_held is not null || _group.Group is not null))
        {
            HideGhost();
            _group.Hide();
            Unhover();
            _aimed = null;
            return;
        }

        if (_group.Group is { } group)
        {
            ShowGroup(frame, group, hit, trace);
            return;
        }

        if (_held is not { } key || !island.Catalogue.TryFindAsset(key, out var asset))
        {
            HideGhost();
            AimsAtWorld = !Hover(trace) && FindReference(frame, trace) is not null;
            return;
        }

        Unhover();

        // Nothing outlines the piece the aim is on while the hand holds one, and the buttons still act on it: the page
        // names it. The same search the empty hand makes every frame (Hover).
        if (_moving is null && island.Model.TryFindAimed(trace, _reach, out var standing))
            AimedKey = standing.Key;

        PieceBox? box = island.Measures.TryMeasure(key, _scale, out var measured) ? measured : null;
        HoldHeight(input.IsKeyDown(ModifierKeys.Alt));
        // Held to the surface (T), the piece stands on what the line itself hit, the way that surface faces. On the
        // ground carried on, in the open air, and where the hold does not apply, it stands as it always does.
        var onSurface = Surface != SurfaceHold.Off && trace.Hit != ScreenHit.Nothing && hit == frame.ToLocal(trace.Location)
            ? BuildSurface.Find(hit.Value, trace.Normal, box ?? default, _rotation, _scale, _lift, Surface)
            : null;
        GhostOnSurface = onSurface is not null;
        _wallTurn = onSurface is { } held && Surface == SurfaceHold.BackTo ? held.Rotation.Y - _rotation.Y : 0f;
        var spot = onSurface
            ?? BuildAim.Find(hit, frame.ToLocal(trace.Origin), trace.Direction, box ?? default, _rotation, _scale, StepsPerTile, _lift, _lockedZ);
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
        Sounded?.Invoke(BuildSound.Stamp);
    }

    // A piece has the server's id from now: one of the last stamp, the one the right button is held on (a hold begun on
    // a piece just placed goes on), the one the empty hand outlines.
    private void OnRenamed(long was, long now)
    {
        var at = _stamped.IndexOf(was);
        if (at >= 0)
            _stamped[at] = now;

        _hold.Rename(was, now);

        if (_hoveredId == was)
            _hoveredId = now;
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
        Surface = moved.SurfaceBefore;
        if (moved.HandBefore is { } hand)
        {
            Take(hand.Key, hand.Rotation, hand.Scale);
            _heading = hand.Heading;
        }
        else
            Empty();
    }

    // While the key is held the piece keeps the height it had when the key went down, so a row of walls or a floor over
    // nothing stays level whatever the crosshair passes over, and it slides over that level (BuildAim.Find). The middle
    // button then takes the level of the piece at the crosshair (PickAimed), and F and V move the level (Raise).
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
        return props.TryTraceScreen(_aimX, _aimY, _reach, out var trace) && island.Model.TryFindAimed(trace, _reach, out piece!);
    }

    // What the aim is on, for the hold that takes things away: a piece of the island, else a reference of the game's own
    // world inside the island's room (WorldRefs.FindAimed), else neither.
    private void FindAimed(out LocalPiece? piece, out AimedReference? reference)
    {
        piece = null;
        reference = null;
        if (island.Model.Frame is not { } frame || !props.TryTraceScreen(_aimX, _aimY, _reach, out var trace) || island.Model.TryFindAimed(trace, _reach, out piece))
            return;

        reference = FindReference(frame, trace);
    }

    private static AimedReference? FindReference(IslandFrame frame, ScreenTrace trace)
    {
        var at = frame.ToLocal(trace.Location);
        return WorldRefs.FindAimed(trace.Hit == ScreenHit.World, trace.RefId, at, frame.Shape) is { } refId ? new AimedReference(refId, at) : null;
    }

    private void Take(string key, Vector3 rotation, float scale)
    {
        DropGroup();
        _held = key;
        _rotation = rotation;
        _heading = rotation.Y;
        _scale = Math.Clamp(scale, PieceSpot.LeastScale, PieceSpot.MostScale);
        _lift = 0f;
        _lockedZ = null;
    }

    // A piece into the hand turned as one that stands is turned (a copy, a piece being moved).
    // What a surface gave that one is in its turn already, so the hold to a surface goes off: held on, it would tip
    // the piece a second time. T holds it to a surface again, from the turn it has.
    private void TakeAsItStands(string key, Vector3 rotation, float scale)
    {
        Take(key, rotation, scale);
        Surface = SurfaceHold.Off;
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
    // Whether the aim is on a piece.
    private bool Hover(ScreenTrace trace)
    {
        var aimed = island.Model.TryFindAimed(trace, _reach, out var piece) ? piece : null;
        AimedKey = aimed?.Key ?? string.Empty;
        if (aimed?.Id == _hoveredId)
            return aimed is not null;

        Unhover();
        if (aimed is not { Handle: { } handle } || island.Model.Frame is not { } frame)
            return aimed is not null;

        _hoveredId = aimed.Id;
        if (island.Catalogue.TryFind(aimed.Key, out var entry) && entry.IsEffect && island.Measures.TryMeasure(aimed.Key, aimed.Spot.Scale, out var flames))
        {
            // An effect has no mesh for the game to outline: a box marks it.
            _hoverBox = props.PlaceBox(new BoxOutline(frame.ToWorld(aimed.Spot.Position) + flames.Center, flames.Size / 2f, 0f,
                OutlineColour.Fits.Red, OutlineColour.Fits.Green, OutlineColour.Fits.Blue, Aim.OutlineThickness));
        }
        else
        {
            props.Highlight(handle, highlighted: true);
            _hovered = handle;
        }

        return true;
    }

    private void Unhover()
    {
        // The piece may have gone since: only one still standing has an outline to take away. The piece the right
        // button is held on keeps its outline until the hold ends (EndRemove), whatever the hand takes meanwhile.
        if (_hovered is { } handle && island.Model.TryFind(handle, out var piece))
        {
            if (_hold.Target == piece.Id)
                _removeLit = handle;
            else
                props.Highlight(handle, highlighted: false);
        }

        Remove(ref _hoverBox);
        _hovered = null;
        _hoveredId = null;
    }

    private void ShowGhost(string asset, Vector3 position, PieceSpot spot, PieceBox? box)
    {
        // The plan at the foot, not the origin: a mesh's origin is wherever its maker put it (BuildAim stands the box's
        // lowest on the hit)
        GhostFootprint = Footprint.Of(spot, box);
        if (_ghost is { } ghost && _ghostOf == new GhostMesh(asset, spot.Scale))
        {
            props.Move(ghost, position, spot.Rotation);
        }
        else
        {
            Remove(ref _ghost);
            _ghost = props.Place(new Prop(asset, position, spot.Rotation, spot.Scale), collides: false);
            _ghostOf = new GhostMesh(asset, spot.Scale);
        }

        // The outline tells by its colour whether the piece may stand here. It is a box turned by the yaw alone, so a
        // piece that is pitched or rolled shows without one.
        if (box is not { } bounds || spot.Rotation.X != 0f || spot.Rotation.Z != 0f)
        {
            Remove(ref _ghostBox);
            return;
        }

        var center = position + PreciseMove.TurnRound(bounds.Center, Vector3.Zero, spot.Rotation.Y);
        var shown = new OutlineBox(Vector3.Max(bounds.Size / 2f, Vector3.One), Fits);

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
        GhostFootprint = null;
        _wallTurn = 0f;
        Remove(ref _ghost);
        Remove(ref _ghostBox);
    }

    // While the builder holds the row's key: the next piece of the row as a mesh without collision where it would stand,
    // and round one that stands upright a box in the colour of whether it may. Made anew only for another piece, size or
    // colour, and moved otherwise, as the ghost in hand is. False when there is no row to aim, and nothing shows.
    private bool ShowRow(IslandFrame frame)
    {
        if (!_aimingRow || !TryFindNext(aimed: true, out var key, out var next, out _) || !island.Catalogue.TryFindAsset(key, out var asset))
        {
            HideRow();
            return false;
        }

        var position = frame.ToWorld(next.Position);
        if (_rowGhost is { } ghost && _rowGhostOf == new GhostMesh(asset, next.Scale))
        {
            props.Move(ghost, position, next.Rotation);
        }
        else
        {
            Remove(ref _rowGhost);
            _rowGhost = props.Place(new Prop(asset, position, next.Rotation, next.Scale), collides: false);
            _rowGhostOf = new GhostMesh(asset, next.Scale);
        }

        var fits = Judge(frame, next, added: 1) == BuildRefusal.None;
        _rowFits = fits;

        if (next.Rotation.X != 0f || next.Rotation.Z != 0f || !island.Measures.TryMeasure(key, next.Scale, out var bounds))
        {
            Remove(ref _rowBox);
            return true;
        }

        var center = position + PreciseMove.TurnRound(bounds.Center, Vector3.Zero, next.Rotation.Y);
        var shown = new OutlineBox(Vector3.Max(bounds.Size / 2f, Vector3.One), fits);
        if (_rowBox is { } outline && shown == _rowBoxOf)
        {
            props.Move(outline, center, new Vector3(0f, next.Rotation.Y, 0f));
            return true;
        }

        Remove(ref _rowBox);
        var colour = shown.Fits ? OutlineColour.Fits : OutlineColour.Unfit;
        _rowBox = props.PlaceBox(new BoxOutline(center, shown.Half, next.Rotation.Y, colour.Red, colour.Green, colour.Blue, Aim.OutlineThickness));
        _rowBoxOf = shown;
        return true;
    }

    private void HideRow()
    {
        Remove(ref _rowGhost);
        Remove(ref _rowBox);
        _rowFits = null;
    }

    private void ClearView()
    {
        HideGhost();
        HideRow();
        _group.Hide();
        Unhover();
        EndRemove();
        _aimed = null;
        AimsAtWorld = false;
        AimedKey = string.Empty;
    }

    private void Remove(ref LocalPropHandle? handle)
    {
        if (handle is { } placed)
            props.Remove(placed);

        handle = null;
    }

    private readonly record struct HeldPiece(string Key, Vector3 Rotation, float Heading, float Scale);

    private readonly record struct MovedPiece(long Id, HeldPiece? HandBefore, int SlotBefore, SurfaceHold SurfaceBefore);

    // A reference of the game's own world at the aim: its ref id, and where the line hit it, in the island's measures.
    private readonly record struct AimedReference(uint RefId, Vector3 At);

    // The mesh a ghost was made of, and at what size: it is made anew only for another.
    private readonly record struct GhostMesh(string Asset, float Scale);

    // A pawn of this game (PawnWatch.Number) on an island, by the island's id.
    private readonly record struct PawnOnIsland(int Pawn, long Island);
}
