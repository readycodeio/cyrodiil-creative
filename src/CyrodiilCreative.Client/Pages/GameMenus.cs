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

    // The mode's page holds the mouse and keys: its catalogue is open, or the precise tool has the cursor.
    public bool IsPageHolding { get; set; }

    public bool IsAnyOpen => _cursorShown || IsPageHolding || chat.IsOpen;

    // A menu of the game's own or the chat's line has the mouse or keys, and not the page: a guide's card waits for it to
    // close. The cursor is the page's own while it holds them, so it says nothing then.
    public bool IsGameMenuOpen => !IsPageHolding && (_cursorShown || chat.IsOpen);

    public void ReportCursor(bool shown) => _cursorShown = shown;
}
