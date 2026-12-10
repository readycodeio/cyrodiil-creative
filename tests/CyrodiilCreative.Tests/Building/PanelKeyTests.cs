using CyrodiilCreative.Common.Building;

namespace CyrodiilCreative.Tests.Building;

// The island's key, which opens the panel in the game and closes it on the page: whose a press is, frame by frame.
public sealed class PanelKeyTests
{
    [Fact]
    public void A_press_with_the_panel_shut_is_the_games()
    {
        var key = new PanelKey();

        key.Advance(panelOpen: false, isDown: false);
        Assert.True(key.IsGames);

        // Down, and heard before the panel is open: this is the press that opens it
        key.Advance(panelOpen: false, isDown: true);
        Assert.True(key.IsGames);
    }

    [Fact]
    public void The_press_that_closed_the_panel_on_the_page_does_not_open_it_again()
    {
        var key = new PanelKey();
        key.Advance(panelOpen: true, isDown: false);

        // The page closes the panel as the key goes down, and the game is told of that press after
        key.Advance(panelOpen: true, isDown: true);
        key.Advance(panelOpen: false, isDown: true);
        Assert.False(key.IsGames);

        // Held on, it stays the page's
        key.Advance(panelOpen: false, isDown: true);
        Assert.False(key.IsGames);
    }

    [Fact]
    public void Once_the_key_came_up_the_next_press_opens_the_panel()
    {
        var key = new PanelKey();
        key.Advance(panelOpen: true, isDown: true);
        key.Advance(panelOpen: false, isDown: true);

        key.Advance(panelOpen: false, isDown: false);
        Assert.True(key.IsGames);
        key.Advance(panelOpen: false, isDown: true);
        Assert.True(key.IsGames);
    }

    [Fact]
    public void A_panel_closed_by_another_key_gives_the_key_back_at_the_next_frame()
    {
        var key = new PanelKey();
        key.Advance(panelOpen: true, isDown: false);

        // Esc closed it: the island's key was never down
        Assert.False(key.IsGames);
        key.Advance(panelOpen: false, isDown: false);
        Assert.True(key.IsGames);
    }

    [Fact]
    public void A_press_that_went_down_and_closed_the_panel_between_two_frames_is_still_the_pages()
    {
        var key = new PanelKey();

        // The last frame saw the panel open and the key up. Before the next one the key went down, the page closed
        // the panel, and the game hears the press: it is the page's by what the last frame saw
        key.Advance(panelOpen: true, isDown: false);
        Assert.False(key.IsGames);
    }
}
