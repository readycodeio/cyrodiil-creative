using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Network;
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
// changes between walking and flying, as in Minecraft's creative mode, and H shows the page's card of all keys, or
// puts it away: heard whenever the player is in the world, and left to the game as well, which jumps on Space and has
// no use for B or H.
// On an island the player may not build on (a visit), B opens the island's panel instead: the way home and to other
// islands. So does Tab there, taken before the game, whose own menu it would open: a visitor who looks for the way
// home tries the key that opens the pieces at home. O opens that panel on any island, building or not: its owner's
// sections, or away from home the way home and who is on the island. The game has no use for O. The same key closes
// the panel, on the page, which has the keys while it is open: the press that closed it is not the game's to open it
// again on (PanelKey).
//
// The left mouse button places. The right one lets go of what the hand carries of the island (a piece being moved, a
// saved group), and with nothing carried takes the piece at the crosshair away once it was held on it for a second,
// and then each next one it is held on (BuildTool.BeginRemove): a click alone removes nothing, so a slip of the hand
// costs no piece.
//
// G tapped turns the grid on and off: off is no grid, and on again is the size it had. Held past a moment, the page
// shows the grid's five sizes side by side for as long as the key stays down, and the mouse wheel goes through them
// and not through the bar (BuildTool.Wheel): letting G go keeps the size, and a hold never turns the grid off. No other
// key changes the size. L shows and hides the grid's lines.
//
// Q and E turn the piece in hand a step, and held, on and on. With Ctrl held the step is one degree. T sets how the
// piece holds to the surface the aim is on: not at all, standing on it (a candle out from a wall), or with its back to
// it (a torch in its holder).
//
// The wheel goes through the bar, and with Shift held in flight it sets how fast the flyer flies (Flight.StepPace): up
// faster, down slower. With building off that is the one thing taken of the wheel, and only in flight. With Ctrl held
// the wheel turns what is in hand, a notch a step, as a tap of Q (up) or E (down): players looked for the turn on the
// wheel, as other building games have it, and Ctrl is the key of the fine turn already. That press of Ctrl takes a
// flyer no way down. With Alt held, which holds the height, the wheel raises and lowers what is in hand as F and V
// do, up for higher: one key for all that is of the height.
//
// Ctrl and Delete, held together, take every piece off the island: the owner's alone, with a ring and the count of what
// goes at the crosshair, and one step of undo (BuildTool.PressClearKey).
//
// N stands the next piece of a row as the key comes up. Held a moment first, the piece shows where it would stand, on
// the side of the last one nearest the way the builder looks, and stands there as the key comes up (BuildTool.AimRow).
//
// While building, the tool's keys, the mouse's buttons and its wheel are taken before the game sees them: a click
// does not also swing the character's arm or raise its guard, the middle button (a copy) does not also switch the
// view, Q does not also toggle the game's autorun, Tab does not also open its menu, and F5 (the next view,
// CameraViews) does not also save.
// Such a bind fires whatever has the keyboard and the mouse, a page too, so they are the tool's only while building
// and are given back the moment the page takes them (its catalogue, the precise tool) or the chat's line opens, or
// building ends. A bind with no modifiers takes its key whatever modifier is held: Alt holds the height while a click
// places, and Shift and Ctrl fly faster and down. B, Space and H are heard with any of the three held.
//
// F1 hides everything of the page and brings it back, as in Minecraft, on any island, building or not: it is taken
// from the game whenever the game has the keys, whose own F1 opens the character's statistics (its menu has them too,
// under Tab). Not in the precise tool, which is worked on the page.
//
// U goes up into the view from above (Overview), which is none of F5's views. There the page has the
// mouse and keys and says what the builder does with them: none of the binds here are held then, H and O are the
// page's to hear, and B and Space twice do nothing until the builder is down again.
//
// Undo and redo are Ctrl+Z, and Ctrl+Y or Ctrl+Shift+Z, as in an editor, so that Z or Y hit on the way to a key beside
// them takes nothing back. Z and Y without Ctrl are left to the game.
//
// F10 goes into the photo mode (PhotoMode) and out of it, on any island, building or not. The game shows its frame
// counter on F10, so the key is taken from it for as long as the mod runs. While it is on, the tool's keys are given back and the mode's own are taken: the arrows (up
// and down a row of its panel, left and right what the row holds), Backspace (the look as it comes), F5 as
// while building, and Esc, which leaves the mode where it would open the game's menu over it. B, O and Tab do nothing
// until the mode is left, so no window opens over a filtered game, and the mouse's buttons neither: a click by a
// builder's habit would swing the character's arm into the picture. With the page hidden (F1) an arrow or Backspace
// brings it back and does nothing else, so nothing changes unseen.
[Service]
internal sealed partial class BuildKeys(
    IInput input,
    BuildTool tool,
    PreciseTool precise,
    BuildOverlay overlay,
    IslandWorld island,
    Flight flight,
    Overview overview,
    PhotoMode photo,
    BuildSounds sounds,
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

    // Tab on an island the player may not build on: held while the game has the keys there.
    private IDisposable? _awayTab;

    // Shift and the wheel in flight, held while building is off: with it on, the tool's own wheel hears Shift.
    private readonly List<IDisposable> _paceKeys = [];

    // F1, held while the game has the keys.
    private IDisposable? _hideKey;

    // The photo mode's keys, held while it is on and the game has the keys.
    private readonly List<IDisposable> _photoKeys = [];

    // How long N is held before the next piece of the row shows where it would stand, in seconds: a tap, an unhurried
    // one too, stands it the way the row goes.
    private const float AimRowAfterSeconds = 0.35f;

    private float? _axisKeyDownAt;

    // Since when N is down, null while it is up, and whether it was held long enough to aim the row.
    private float? _rowKeyDownAt;
    private bool _rowAimed;

    private readonly DoubleTap _spaceTaps = new(FlightRules.DoubleTapSeconds);

    // Whose a press of O is: the page's while the panel it closes is open, and until the key comes up after.
    private PanelKey _islandKey;

    private void Start()
    {
        Hear(Key.B, OnToggleBuilding);
        Hear(Key.SPACE, OnSpace);
        Hear(Key.H, OnAllKeysKey);
        Hear(Key.O, OnIslandKey);

        // With no modifier held: Alt+F10 and the like are other programs' own. Taken from the game, whose own F10 puts
        // its frame counter on the screen (DisplayPerformanceDebugInfo in its DefaultInput.ini): heard as well as
        // taken, the counter came on with the photo mode and stood in the pictures.
        input.RegisterKeyBind(Key.F10, OnPhotoKey, KeySource.BeforeGame);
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
        GiveBackPhotoKeys();
        GiveBackPaceKeys();
        _awayTab?.Dispose();
        _awayTab = null;
        _hideKey?.Dispose();
        _hideKey = null;
    }

    private void GiveBackPhotoKeys()
    {
        foreach (var bind in _photoKeys)
            bind.Dispose();

        _photoKeys.Clear();
    }

    private void GiveBackPaceKeys()
    {
        foreach (var bind in _paceKeys)
            bind.Dispose();

        _paceKeys.Clear();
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
        _islandKey.Advance(overlay.IsWindowOpen, input.IsKeyDown(Key.O));

        var wanted = tool.IsOn && !precise.IsOn && !photo.IsOn && pawn.InWorld && menus.HasGameKeys;
        if (wanted && _taken.Count == 0)
            Take();
        else if (!wanted && _taken.Count > 0)
            GiveBack();

        var shooting = photo.IsOn && pawn.InWorld && menus.HasGameKeys;
        if (shooting && _photoKeys.Count == 0)
            TakePhotoKeys();
        else if (!shooting && _photoKeys.Count > 0)
            GiveBackPhotoKeys();

        // While the page has the mouse and keys it hears them itself.
        var looking = precise.IsOn && precise.IsLooking && pawn.InWorld && menus.HasGameKeys;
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

        var away = !wanted && !precise.IsOn && !photo.IsOn && pawn.InWorld && menus.HasGameKeys && island.Model is { Frame: not null, MayBuild: false };
        if (away && _awayTab is null)
        {
            _awayTab = input.RegisterKeyBind(Key.TAB, overlay.OpenIslands, KeySource.BeforeGame);
        }
        else if (!away && _awayTab is not null)
        {
            _awayTab.Dispose();
            _awayTab = null;
        }

        var flying = !wanted && pawn.InWorld && menus.HasGameKeys && flight.IsAloft;
        if (flying && _paceKeys.Count == 0)
        {
            _paceKeys.Add(input.RegisterKeyBind(ModifierKeys.Shift, Key.MOUSE_WHEEL_UP, () => OnPaceWheel(1), KeySource.BeforeGame));
            _paceKeys.Add(input.RegisterKeyBind(ModifierKeys.Shift, Key.MOUSE_WHEEL_DOWN, () => OnPaceWheel(-1), KeySource.BeforeGame));
        }
        else if (!flying && _paceKeys.Count > 0)
        {
            GiveBackPaceKeys();
        }

        var mayHide = pawn.InWorld && menus.HasGameKeys && !precise.IsOn;
        if (mayHide && _hideKey is null)
        {
            _hideKey = input.RegisterKeyBind(Key.F1, overlay.ToggleHidden, KeySource.BeforeGame);
        }
        else if (!mayHide && _hideKey is not null)
        {
            _hideKey.Dispose();
            _hideKey = null;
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

        // N: held, the next piece of the row shows; up, it stands.
        if (_rowKeyDownAt is { } down)
        {
            if (!input.IsKeyDown(Key.N))
            {
                _rowKeyDownAt = null;
                tool.PlaceNext(_rowAimed);
            }
            else if (!_rowAimed && Time.Elapsed - down >= AimRowAfterSeconds)
            {
                _rowAimed = true;
                tool.AimRow(aiming: true);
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
        Bind(Key.RIGHT_MOUSE_BUTTON, OnRightButton);
        Bind(Key.MIDDLE_MOUSE_BUTTON, tool.PickAimed);
        Bind(Key.MOUSE_WHEEL_UP, () => OnWheel(-1));
        Bind(Key.MOUSE_WHEEL_DOWN, () => OnWheel(1));

        // With Shift too, by binds of its own: the platform goes to the one on exactly the modifiers held first, and
        // keeps that combination after its last bind is gone (_paceKeys), when it declines the notch and the game has it.
        Bind(ModifierKeys.Shift, Key.MOUSE_WHEEL_UP, () => OnWheel(-1));
        Bind(ModifierKeys.Shift, Key.MOUSE_WHEEL_DOWN, () => OnWheel(1));
        Bind(Key.F5, OnViewKey);

        // Ctrl is the tool's modifier (undo, redo) and the flight's way down, never the game's crouch while building.
        Bind(Key.LEFT_CONTROL, static () => { });
        Bind(Key.RIGHT_CONTROL, static () => { });
        Bind(Key.Q, () => OnTurnKey(-1));
        Bind(Key.E, () => OnTurnKey(1));
        Bind(Key.R, OnAxisKey);
        Bind(Key.X, () => tool.Resize(-1));
        Bind(Key.C, () => tool.Resize(1));
        Bind(Key.F, () => tool.Raise(1));
        Bind(Key.V, () => tool.Raise(-1));
        Bind(Key.G, () => tool.PressGridKey(Time.Elapsed));

        Bind(Key.L, tool.ToggleGridLines);
        Bind(Key.T, tool.NextSurface);
        Bind(Key.M, tool.Grab);
        Bind(Key.N, OnRowKey);
        Bind(Key.P, precise.Enter);
        Bind(Key.U, () => overview.Enter());
        Bind(ModifierKeys.Control, Key.Z, OnUndo);
        Bind(ModifierKeys.Control, Key.Y, OnRedo);
        Bind(ModifierKeys.Control | ModifierKeys.Shift, Key.Z, OnRedo);
        Bind(ModifierKeys.Control, Key.DEL, OnClearKey);
        Bind(Key.TAB, overlay.OpenCatalogue);
    }

    // The photo mode's keys. Tab and the mouse's buttons are taken to do nothing: the game would open its menu and
    // swing the character's arm.
    private void TakePhotoKeys()
    {
        void Take(Key key, Action action) => _photoKeys.Add(input.RegisterKeyBind(key, action, KeySource.BeforeGame));

        Take(Key.UP_ARROW, () => ChangePhoto(() => photo.StepRow(-1)));
        Take(Key.DOWN_ARROW, () => ChangePhoto(() => photo.StepRow(1)));
        Take(Key.LEFT_ARROW, () => ChangePhoto(() => photo.Change(-1, Time.Elapsed)));
        Take(Key.RIGHT_ARROW, () => ChangePhoto(() => photo.Change(1, Time.Elapsed)));
        Take(Key.BACKSPACE, () => ChangePhoto(photo.Reset));
        Take(Key.F5, OnViewKey);
        Take(Key.ESCAPE, photo.Leave);
        foreach (var idle in (Key[])[Key.TAB, Key.LEFT_MOUSE_BUTTON, Key.RIGHT_MOUSE_BUTTON, Key.MIDDLE_MOUSE_BUTTON])
            Take(idle, static () => { });
    }

    // A key that changes the picture: with the page hidden (F1) it brings the page back and changes nothing.
    private void ChangePhoto(Action change)
    {
        if (overlay.IsHidden)
            overlay.ToggleHidden();
        else
            change();
    }

    private void GiveBack()
    {
        foreach (var bind in _taken)
            bind.Dispose();

        _taken.Clear();
        _axisKeyDownAt = null;

        // The keys went to a page or a menu with G, N or the right button held: the grid's sizes go and nothing is
        // switched as G comes up, nothing stands as N comes up, and nothing goes.
        tool.LetGoOfGridKey();
        _rowKeyDownAt = null;
        tool.AimRow(aiming: false);
        tool.EndRemove();
    }

    private void Bind(Key key, Action action) => _taken.Add(input.RegisterKeyBind(key, action, KeySource.BeforeGame));

    private void Bind(ModifierKeys modifiers, Key key, Action action)
        => _taken.Add(input.RegisterKeyBind(modifiers, key, action, KeySource.BeforeGame));

    // A notch of the wheel while building, up (-1) or down: through the bar or the grid's sizes, which show while G is
    // held, with Shift in flight how fast the flyer flies, with Ctrl a turn of what is in hand, and with Alt its
    // height, up for higher. The bind takes the wheel whatever modifier is held but Shift, which has binds of its own.
    private void OnWheel(int direction)
    {
        if (flight.IsAloft && !tool.IsPickingGrid && input.IsKeyDown(ModifierKeys.Shift))
        {
            OnPaceWheel(-direction);
        }
        else if (!tool.IsPickingGrid && input.IsKeyDown(ModifierKeys.Control))
        {
            flight.KeepCtrlForWheel();
            tool.TurnOnce(direction);
        }
        else if (!tool.IsPickingGrid && input.IsKeyDown(ModifierKeys.Alt))
        {
            tool.Raise(-direction);
        }
        else
        {
            tool.Wheel(direction);
        }
    }

    // Ctrl and Delete: with the page hidden (F1) they bring it back and take nothing, since its ring and its count are
    // what says that the whole island is about to go.
    private void OnClearKey()
    {
        if (overlay.IsHidden)
            overlay.ToggleHidden();
        else
            tool.PressClearKey(Time.Elapsed);
    }

    private void OnPaceWheel(int direction)
    {
        if (flight.StepPace(direction))
            sounds.Play(BuildSound.Step);
    }

    private void OnRightButton()
    {
        if (tool.IsCarrying)
            tool.LetGo();
        else
            tool.BeginRemove(Time.Elapsed);
    }

    // Q, E: a step of a turn, and held, on and on (BuildTool.BeginTurn). With Ctrl, by a degree: the bind takes its
    // key whatever modifier is held.
    private void OnTurnKey(int direction) => tool.BeginTurn(direction, fine: input.IsKeyDown(ModifierKeys.Control), Time.Elapsed);

    private void OnRowKey()
    {
        _rowKeyDownAt ??= Time.Elapsed;
        _rowAimed = false;
    }

    private void OnUndo()
    {
        sounds.Play(BuildSound.Undo);
        rpc.SendUndo();
    }

    private void OnRedo()
    {
        sounds.Play(BuildSound.Redo);
        rpc.SendRedo();
    }

    private void OnAxisKey()
    {
        tool.NextAxis();
        _axisKeyDownAt = Time.Elapsed;
    }

    private void OnToggleBuilding()
    {
        if (!pawn.InWorld || !menus.HasGameKeys || photo.IsOn)
            return;

        if (island.Model is { Frame: not null, MayBuild: false })
            overlay.OpenIslands();
        else
            tool.Toggle();
    }

    // O: the island's panel. Not while a page, the chat's line or a menu has the keys: an O typed there is a letter.
    // And not the press the page just closed the panel on, which the game may hear after the keys are its own again.
    private void OnIslandKey()
    {
        if (pawn.InWorld && menus.HasGameKeys && !photo.IsOn && island.Model.Frame is not null && _islandKey.IsGames)
            overlay.OpenIslands();
    }

    // F10: the photo mode, and out of it. Not in the precise tool, whose cursor and panel are the page's, nor in the
    // view from above, where the page has the keys.
    private void OnPhotoKey()
    {
        if (!pawn.InWorld || !menus.HasGameKeys || precise.IsOn)
            return;

        if (photo.IsOn)
            photo.Leave();
        else if (island.Model.Frame is not null)
            photo.Enter();
    }

    // Space twice: flying, or down to walk. Presses heard while a page, the chat's line or a menu has the keys are not
    // the flight's, and none of them is the first of a pair either. Walking waits until the server has heard that the
    // island's ground stands in this game, and while the island rises again (a backup brought back): a floor not yet
    // standing is air.
    private void OnSpace()
    {
        if (!pawn.InWorld || !menus.HasGameKeys)
        {
            _spaceTaps.Forget();
            return;
        }

        if (_spaceTaps.Press(Time.Elapsed) && !flight.Toggle())
            overlay.Toast(BuildRefusal.NoGroundYet);
    }

    // F5 alone: the next of the game's own three views. The view from above is none of them: it has a key of its own,
    // U. With Ctrl and Shift F5 is the platform's own reload of the pages, which hears it as well.
    private void OnViewKey()
    {
        if (input.IsKeyDown(ModifierKeys.Control) || input.IsKeyDown(ModifierKeys.Shift) || input.IsKeyDown(ModifierKeys.Alt))
            return;

        views.Next();
    }

    // H: the card of all keys, up or away. The page hears the key itself while it has the keys (the view from
    // above), and an H typed in the catalogue's search is a letter.
    private void OnAllKeysKey()
    {
        if (pawn.InWorld && menus.HasGameKeys)
            overlay.ToggleKeys();
    }
}
