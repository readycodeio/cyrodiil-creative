using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Client.Players;
using OblivionMP.SDK;
using OblivionMpCSharpMod.Input;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The keys and the mouse of building.
//
// B turns building on and off, and H changes between flying and walking: two keys the game leaves alone, heard
// whenever the player is in the world.
//
// While building, the tool's keys are taken before the game sees them, so Q does not also toggle the game's autorun
// and Tab does not also open its menu. Such a bind fires whatever has the keyboard, a text field too, so the keys are
// the tool's only while building and are given back the moment the catalogue or the chat's line opens, or building
// ends.
//
// The mouse buttons cannot be taken from the game: a press is heard here and by the game both, which swings the
// character's arm at it. The server hides a flying builder's character, so nothing of that shows.
[Service]
internal sealed partial class BuildKeys(
    IInput input,
    BuildTool tool,
    PreciseTool precise,
    BuildOverlay overlay,
    Flight flight,
    GameMenus menus,
    PawnWatch pawn,
    RpcHandlers rpc)
{
    private static readonly Key[] SlotKeys = [Key.ONE, Key.TWO, Key.THREE, Key.FOUR, Key.FIVE, Key.SIX, Key.SEVEN, Key.EIGHT, Key.NINE];

    // How long R is held to set the piece straight again, in seconds: a tap changes the axis.
    private const float StraightenAfterSeconds = 0.5f;

    private readonly List<IDisposable> _taken = [];

    // The two keys heard while the builder looks round in the precise tool: back to the cursor, and out of the tool.
    private readonly List<IDisposable> _lookKeys = [];

    private float? _axisKeyDownAt;

    private void Start()
    {
        input.RegisterKeyBind(Key.B, OnToggleBuilding, KeySource.Polled);
        input.RegisterKeyBind(Key.H, OnToggleFlying, KeySource.Polled);
        input.RegisterKeyBind(Key.LEFT_MOUSE_BUTTON, () => WhileAiming(tool.Place), KeySource.Polled);
        input.RegisterKeyBind(Key.RIGHT_MOUSE_BUTTON, () => WhileAiming(tool.RemoveAimed), KeySource.Polled);
        input.RegisterKeyBind(Key.MIDDLE_MOUSE_BUTTON, () => WhileAiming(tool.PickAimed), KeySource.Polled);
    }

    private void Stop()
    {
        GiveBack();
        foreach (var bind in _lookKeys)
            bind.Dispose();

        _lookKeys.Clear();
    }

    // The tool's keys are held exactly while they are the tool's.
    [UpdateOrder(5)]
    private void Update()
    {
        var wanted = tool.IsOn && !precise.IsOn && pawn.InWorld && !menus.IsAnyOpen;
        if (wanted && _taken.Count == 0)
            Take();
        else if (!wanted && _taken.Count > 0)
            GiveBack();

        // While the page has the mouse and keys it hears them itself.
        var looking = precise.IsOn && precise.IsLooking && pawn.InWorld && !menus.IsAnyOpen;
        if (looking && _lookKeys.Count == 0)
        {
            _lookKeys.Add(input.RegisterKeyBind(Key.TAB, () => precise.Look(looking: false, held: false), KeySource.BeforeGame));
            _lookKeys.Add(input.RegisterKeyBind(Key.P, precise.Leave, KeySource.BeforeGame));
        }
        else if (!looking && _lookKeys.Count > 0)
        {
            foreach (var bind in _lookKeys)
                bind.Dispose();

            _lookKeys.Clear();
        }

        // R held: the piece straight and whole again, once.
        if (_axisKeyDownAt is { } since)
        {
            if (!input.IsKeyDown(Key.R))
                _axisKeyDownAt = null;
            else if (Time.Elapsed - since >= StraightenAfterSeconds)
            {
                _axisKeyDownAt = null;
                tool.Straighten();
            }
        }
    }

    private void Take()
    {
        for (var slot = 0; slot < SlotKeys.Length; slot++)
        {
            var picked = slot;
            Bind(SlotKeys[slot], () => tool.SelectSlot(picked));
        }

        Bind(Key.ZERO, () => tool.SelectSlot(BuildTool.NoSlot));
        Bind(Key.Q, () => tool.Turn(-1));
        Bind(Key.E, () => tool.Turn(1));
        Bind(Key.R, OnAxisKey);
        Bind(Key.X, () => tool.Resize(-1));
        Bind(Key.C, () => tool.Resize(1));
        Bind(Key.F, () => tool.Raise(1));
        Bind(Key.V, () => tool.Raise(-1));
        Bind(Key.G, tool.NextGrid);
        Bind(Key.T, tool.HoldLast);
        Bind(Key.M, tool.Grab);
        Bind(Key.N, tool.PlaceNext);
        Bind(Key.L, overlay.ToggleHidden);
        Bind(Key.P, precise.Enter);
        Bind(Key.Z, rpc.SendUndo);
        Bind(Key.Y, rpc.SendRedo);
        Bind(Key.TAB, overlay.OpenCatalogue);
    }

    private void GiveBack()
    {
        foreach (var bind in _taken)
            bind.Dispose();

        _taken.Clear();
        _axisKeyDownAt = null;
    }

    private void Bind(Key key, Action action) => _taken.Add(input.RegisterKeyBind(key, action, KeySource.BeforeGame));

    private void OnAxisKey()
    {
        tool.NextAxis();
        _axisKeyDownAt = Time.Elapsed;
    }

    private void OnToggleBuilding()
    {
        if (pawn.InWorld && !menus.IsAnyOpen)
            tool.Toggle();
    }

    // Flying to walking and back. The server refuses walking until the island's ground stands in this game.
    private void OnToggleFlying()
    {
        if (!pawn.InWorld || menus.IsAnyOpen)
            return;

        var flying = flight.IsFlying;
        if (flying)
            flight.Land();

        rpc.SendSetFlying(!flying);
    }

    private void WhileAiming(Action act)
    {
        if (tool.CanAct)
            act();
    }
}
