using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Client.Players;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Players;
using OblivionMP.SDK;
using OblivionMpCSharpMod.Input;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The keys and the mouse of building.
//
// B turns building on and off (it comes on by itself on an island the player may build on, BuildTool), Space twice
// changes between walking and flying, as in Minecraft's creative mode, and H shows or hides the key hints: heard
// whenever the player is in the world, and left to the game as well, which jumps on Space and has no use for B or H.
// On an island the player may not build on (a visit), B opens the catalogue's Islands tab instead: the way home and to
// other islands.
//
// While building, the tool's keys, the mouse's buttons and its wheel are taken before the game sees them: a click
// does not also swing the character's arm or raise its guard, the middle button (a copy) does not also switch the
// view, Q does not also toggle the game's autorun, Tab does not also open its menu, F1 (the whole page away, as in
// Minecraft) does not also open the character's statistics, and F5 (the next view, CameraViews) does not also save.
// Such a bind fires whatever has the keyboard and the mouse, a page too, so they are the tool's only while building
// and are given back the moment the page takes them (its catalogue, the precise tool) or the chat's line opens, or
// building ends. A bind with no modifiers takes its key whatever modifier is held: Alt holds the height while a click
// places, and Shift and Ctrl fly faster and down. B, Space and H are heard with any of the three held.
//
// Undo and redo are Ctrl+Z, and Ctrl+Y or Ctrl+Shift+Z, as in an editor, so that Z or Y hit on the way to a key beside
// them takes nothing back. Z and Y without Ctrl are left to the game.
[Service]
internal sealed partial class BuildKeys(
    IInput input,
    BuildTool tool,
    PreciseTool precise,
    BuildOverlay overlay,
    IslandWorld island,
    Flight flight,
    CameraViews views,
    GameMenus menus,
    PawnWatch pawn,
    RpcHandlers rpc)
{
    private static readonly Key[] SlotKeys = [Key.ONE, Key.TWO, Key.THREE, Key.FOUR, Key.FIVE, Key.SIX, Key.SEVEN, Key.EIGHT, Key.NINE];

    // Every set of Alt, Ctrl and Shift. A polled bind fires only when exactly its own modifiers are held.
    private static readonly ModifierKeys[] AnyModifiers = [.. Enumerable.Range(0, 8).Select(held => (ModifierKeys)held)];

    // How long R is held to set the piece straight again, in seconds: a tap changes the axis.
    private const float StraightenAfterSeconds = 0.5f;

    private readonly List<IDisposable> _taken = [];

    // The keys heard while the builder looks round in the precise tool: back to the cursor, and out of the tool. The
    // mouse's buttons do nothing then, and are taken from the game too, which would swing the character's arm.
    private readonly List<IDisposable> _lookKeys = [];

    private float? _axisKeyDownAt;

    private readonly DoubleTap _spaceTaps = new(FlightRules.DoubleTapSeconds);

    private void Start()
    {
        Hear(Key.B, OnToggleBuilding);
        Hear(Key.SPACE, OnSpace);
        Hear(Key.H, OnHintsKey);
    }

    private void Hear(Key key, Action action)
    {
        foreach (var held in AnyModifiers)
            input.RegisterKeyBind(held, key, action, KeySource.Polled);
    }

    private void Stop()
    {
        GiveBack();
        GiveBackLookKeys();
    }

    private void GiveBackLookKeys()
    {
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
            foreach (var button in (Key[])[Key.LEFT_MOUSE_BUTTON, Key.RIGHT_MOUSE_BUTTON, Key.MIDDLE_MOUSE_BUTTON])
                _lookKeys.Add(input.RegisterKeyBind(button, static () => { }, KeySource.BeforeGame));
        }
        else if (!looking && _lookKeys.Count > 0)
        {
            GiveBackLookKeys();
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
        Bind(Key.LEFT_MOUSE_BUTTON, tool.Place);
        Bind(Key.RIGHT_MOUSE_BUTTON, tool.RemoveAimed);
        Bind(Key.MIDDLE_MOUSE_BUTTON, tool.PickAimed);
        Bind(Key.MOUSE_WHEEL_UP, () => tool.StepSlot(-1));
        Bind(Key.MOUSE_WHEEL_DOWN, () => tool.StepSlot(1));
        Bind(Key.F5, OnViewKey);

        // Ctrl is the tool's modifier (undo, redo) and the flight's way down, never the game's crouch while building.
        Bind(Key.LEFT_CONTROL, static () => { });
        Bind(Key.RIGHT_CONTROL, static () => { });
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
        Bind(Key.F1, overlay.ToggleHidden);
        Bind(Key.P, precise.Enter);
        Bind(ModifierKeys.Control, Key.Z, rpc.SendUndo);
        Bind(ModifierKeys.Control, Key.Y, rpc.SendRedo);
        Bind(ModifierKeys.Control | ModifierKeys.Shift, Key.Z, rpc.SendRedo);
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

    private void Bind(ModifierKeys modifiers, Key key, Action action)
        => _taken.Add(input.RegisterKeyBind(modifiers, key, action, KeySource.BeforeGame));

    private void OnAxisKey()
    {
        tool.NextAxis();
        _axisKeyDownAt = Time.Elapsed;
    }

    private void OnToggleBuilding()
    {
        if (!pawn.InWorld || menus.IsAnyOpen)
            return;

        if (island.Model is { Frame: not null, MayBuild: false })
            overlay.OpenIslands();
        else
            tool.Toggle();
    }

    // Space twice: flying, or down to walk. Presses heard while a page, the chat's line or a menu has the keys are not
    // the flight's, and none of them is the first of a pair either. Walking waits until the server has heard that the
    // island's ground stands in this game, and while the island rises again (a backup brought back): a floor not yet
    // standing is air.
    private void OnSpace()
    {
        if (!pawn.InWorld || menus.IsAnyOpen)
        {
            _spaceTaps.Forget();
            return;
        }

        if (_spaceTaps.Press(Time.Elapsed) && !flight.Toggle())
            overlay.Toast(BuildRefusal.NoGroundYet);
    }

    // F5 alone. With Ctrl and Shift it is the platform's own reload of the pages, which hears it as well.
    private void OnViewKey()
    {
        if (!input.IsKeyDown(ModifierKeys.Control) && !input.IsKeyDown(ModifierKeys.Shift) && !input.IsKeyDown(ModifierKeys.Alt))
            views.Next();
    }

    // H: the key hints away, or back. The page hears it itself while it has the keys (the precise tool's panel), and
    // the catalogue's search would hear an H typed in it.
    private void OnHintsKey()
    {
        if (pawn.InWorld && !menus.IsAnyOpen)
            overlay.ToggleHints();
    }
}
