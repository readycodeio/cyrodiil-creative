namespace CyrodiilCreative.Common.Building;

// The island's key, O, which two halves hear: the game opens the island's panel on it, and the page, which has the
// keys while the panel is open, closes the panel on it. The game hears every press of the key whoever has the keys,
// and may be told of the press that closed the panel a moment after the page gave the keys back: taken for a new one,
// it would open the panel again at once. So a press that fell while the panel was open is the page's for as long as
// the key stays down, and the game's again once it has come up.
public struct PanelKey
{
    // The key went down, or was down, while the panel was open, and has not been seen up since.
    private bool _pages;

    // Whether a press heard now is the game's to act on.
    public readonly bool IsGames => !_pages;

    // A frame: whether the panel is open, and whether the key is down as the machine says.
    public void Advance(bool panelOpen, bool isDown)
    {
        if (panelOpen)
            _pages = true;
        else if (!isDown)
            _pages = false;
    }
}
