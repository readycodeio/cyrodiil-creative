using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Tests.Common;

public sealed class PieceListsTests
{
    [Fact]
    public void A_piece_starred_goes_to_the_top_and_a_star_taken_away_leaves()
    {
        var lists = new PieceLists();

        Assert.True(lists.TrySetFavourite("StoneWall01", on: true));
        Assert.True(lists.TrySetFavourite("Brazier01", on: true));
        Assert.True(lists.TrySetFavourite("StoneWall01", on: true));

        Assert.Equal(["Brazier01", "StoneWall01"], lists.Favourites);

        Assert.True(lists.TrySetFavourite("Brazier01", on: false));
        Assert.True(lists.TrySetFavourite("Barrel01", on: false));

        Assert.Equal(["StoneWall01"], lists.Favourites);
    }

    [Fact]
    public void A_star_past_the_most_is_refused_and_changes_nothing()
    {
        var lists = new PieceLists(Enumerable.Range(0, PieceLists.MostFavourites).Select(index => $"Piece{index}"), []);

        Assert.False(lists.TrySetFavourite("OneMore", on: true));
        Assert.Equal(PieceLists.MostFavourites, lists.Favourites.Count);
        Assert.DoesNotContain("OneMore", lists.Favourites);

        Assert.True(lists.TrySetFavourite("Piece7", on: true));
        Assert.True(lists.TrySetFavourite("Piece7", on: false));
        Assert.True(lists.TrySetFavourite("OneMore", on: true));
    }

    // A wall placed ten times and a brazier once: the brazier first, then the wall, each once.
    [Fact]
    public void Pieces_placed_go_to_the_top_once_each_the_last_first()
    {
        var lists = new PieceLists();

        for (var time = 0; time < 10; time++)
            lists.Use(["StoneWall01"]);

        lists.Use(["Brazier01"]);

        Assert.Equal(["Brazier01", "StoneWall01"], lists.Recent);
    }

    [Fact]
    public void Using_the_piece_on_top_again_changes_nothing()
    {
        var lists = new PieceLists([], ["Brazier01", "StoneWall01"]);

        Assert.False(lists.Use(["Brazier01", "Brazier01"]));
        Assert.True(lists.Use(["StoneWall01"]));
        Assert.Equal(["StoneWall01", "Brazier01"], lists.Recent);
    }

    [Fact]
    public void The_oldest_recent_piece_falls_off_the_end()
    {
        var lists = new PieceLists([], Enumerable.Range(0, PieceLists.MostRecent).Select(index => $"Piece{index}"));

        lists.Use(["New"]);

        Assert.Equal(PieceLists.MostRecent, lists.Recent.Count);
        Assert.Equal("New", lists.Recent[0]);
        Assert.DoesNotContain($"Piece{PieceLists.MostRecent - 1}", lists.Recent);
    }

    // What the server read is kept as it was, but never more than the most, nor a key twice.
    [Fact]
    public void Lists_read_back_keep_their_order_within_the_most()
    {
        var lists = new PieceLists(["A", "B", "A"], Enumerable.Range(0, PieceLists.MostRecent + 5).Select(index => $"Piece{index}"));

        Assert.Equal(["A", "B"], lists.Favourites);
        Assert.Equal(PieceLists.MostRecent, lists.Recent.Count);
        Assert.Equal("Piece0", lists.Recent[0]);
    }
}
