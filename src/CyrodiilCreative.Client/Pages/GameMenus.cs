using OblivionMp.ChatMod;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Pages;

// Whether something other than the world has the player's mouse and keys. The game draws its mouse cursor exactly
// while one of its own menus is up (the inventory, the map, a dialogue), and tells a mod nothing else about them: it
// hands the cursor to every page each tick, so the mode's page, which is always there, says when it comes and goes.
// The page's own catalogue shows a cursor too, which is the page's and not a menu of the game. The chat's line takes
// the keyboard alone, with no cursor, so the chat is asked: nothing else tells a mod that a text field has the keys
// (IInput.CanApplyInput is true for as long as the game runs).
[Service]
internal sealed partial class GameMenus(IChat chat)
{
    private bool _cursorShown;

    // The mode's page holds the mouse and keys for a window of its own: its catalogue is open, a guide's card is up, or
    // the precise tool has the cursor. Nothing of the crosshair's tool acts under it.
    public bool IsPageHolding { get; set; }

    // The mode's page holds the mouse and keys for the view from above (Overview): the builder builds with them, through
    // the page, which says each click and key. The cursor is the page's own then, and says nothing of a menu.
    public bool IsPageBuilding { get; set; }

    // Something stands between the builder and the island: a window of the page, a menu of the game or the chat's line.
    public bool IsAnyOpen => IsPageHolding || (!IsPageBuilding && (_cursorShown || chat.IsOpen));

    // The game has the mouse and keys, and with it the mode's own key binds: nothing is open and the page holds nothing.
    public bool HasGameKeys => !IsAnyOpen && !IsPageBuilding;

    // A menu of the game's own or the chat's line has the mouse or keys, and not the page: a guide's card waits for it to
    // close. The cursor is the page's own while it holds them, so it says nothing then.
    public bool IsGameMenuOpen => !IsPageHolding && !IsPageBuilding && (_cursorShown || chat.IsOpen);

    // A menu of the game's own is up, and not the chat's line: the page's HUD goes away under it, since the page is drawn
    // over the game and its bar and key hints stood across the game's pause menu.
    public bool IsOwnMenuOpen => IsGameMenuOpen && !chat.IsOpen;

    public void ReportCursor(bool shown) => _cursorShown = shown;
}
