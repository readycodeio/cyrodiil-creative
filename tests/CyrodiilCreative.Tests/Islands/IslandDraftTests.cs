using System.Numerics;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Tests.Islands;

public sealed class IslandDraftTests
{
    private const string Wall = "StoneWall01";

    private readonly IslandDraft _draft = new();

    private static PieceSpot At(float x) => new(new Vector3(x, 0f, 0f), Vector3.Zero, 1f);

    private void Hold(params (long Id, float X)[] pieces) => _draft.Reset(pieces.Select(piece => new DraftPiece(piece.Id, Wall, At(piece.X))));

    private float XOf(long id) => _draft.TryFind(id, out var piece) ? piece.Spot.Position.X : float.NaN;

    [Fact]
    public void A_change_shows_at_once_and_is_asked_of_the_server_under_a_tag_of_its_own()
    {
        Hold((1, 0f));

        var moved = _draft.Move([1], [At(100f)])!;
        var removed = _draft.Remove([1])!;

        Assert.Equal(DraftKind.Move, Assert.Single(moved.ToSend).Kind);
        Assert.Equal(DraftKind.Remove, Assert.Single(removed.ToSend).Kind);
        Assert.NotEqual(moved.ToSend[0].Tag, removed.ToSend[0].Tag);
        Assert.All([moved.ToSend[0].Tag, removed.ToSend[0].Tag], tag => Assert.True(tag > 0));
        Assert.Equal(0, _draft.Count);
    }

    [Fact]
    public void A_move_to_where_the_piece_shows_already_and_a_removal_of_nothing_are_no_change()
    {
        Hold((1, 0f));

        Assert.Null(_draft.Move([1], [At(0f)]));
        Assert.Null(_draft.Move([9], [At(50f)]));
        Assert.Null(_draft.Remove([9]));
    }

    [Fact]
    public void A_refused_change_falls_back_to_what_the_server_holds_now_not_to_what_stood_when_it_was_made()
    {
        Hold((1, 0f));
        var mine = _draft.Move([1], [At(100f)])!.ToSend[0].Tag;

        // Another builder moved the piece meanwhile.
        _draft.OnMoved(tag: 0, [1], [At(700f)]);
        Assert.Equal(100f, XOf(1));

        Assert.NotNull(_draft.OnRefused(mine));
        Assert.Equal(700f, XOf(1));
    }

    [Fact]
    public void A_piece_another_builder_removed_stays_gone_under_a_move_of_ones_own()
    {
        Hold((1, 0f));
        _draft.Move([1], [At(100f)]);

        var outcome = _draft.OnRemoved(tag: 0, [1]);

        Assert.Contains(1, outcome.Touched);
        Assert.False(_draft.TryFind(1, out _));
    }

    [Fact]
    public void Pieces_the_builder_stood_take_the_servers_ids_in_every_change_that_waits()
    {
        Hold();
        var placed = _draft.Place([Wall, Wall], [At(0f), At(100f)], out var own);
        Assert.All(own, id => Assert.True(id < 0));

        // Moved and removed before the server named them: neither is asked yet.
        Assert.Empty(_draft.Move([own[0]], [At(50f)])!.ToSend);
        Assert.Empty(_draft.Remove([own[1]])!.ToSend);
        Assert.Equal(1, _draft.Count);

        var named = _draft.OnPlaced(placed.ToSend[0].Tag, [41, 42], [Wall, Wall], [At(0f), At(100f)]);

        Assert.Equal([(own[0], 41L), (own[1], 42L)], named.Renamed);
        Assert.Equal([DraftKind.Move, DraftKind.Remove], named.ToSend.Select(ask => ask.Kind));
        Assert.Equal([41], named.ToSend[0].Ids);
        Assert.Equal([42], named.ToSend[1].Ids);
        Assert.Equal(50f, XOf(41));
        Assert.False(_draft.TryFind(42, out _));
        Assert.False(_draft.TryFind(own[0], out _));
    }

    [Fact]
    public void A_refused_placement_takes_with_it_what_was_to_be_done_with_its_pieces()
    {
        Hold((1, 0f));
        var placed = _draft.Place([Wall], [At(0f)], out var own);
        _draft.Move([own[0], 1], [At(50f), At(60f)]);

        var refused = _draft.OnRefused(placed.ToSend[0].Tag)!;

        // The move of the piece the server knows is all that is left of the change, and is asked now.
        var ask = Assert.Single(refused.ToSend);
        Assert.Equal([1], ask.Ids);
        Assert.Equal([At(60f)], ask.Spots);
        Assert.False(_draft.TryFind(own[0], out _));
        Assert.Equal(60f, XOf(1));
    }

    [Fact]
    public void The_servers_answer_to_a_change_puts_its_word_in_the_changes_place()
    {
        Hold((1, 0f));
        var tag = _draft.Move([1], [At(100f)])!.ToSend[0].Tag;

        // The server tidied the stance.
        _draft.OnMoved(tag, [1], [At(99f)]);

        Assert.Equal(99f, XOf(1));
        Assert.Null(_draft.OnRefused(tag));
    }

    [Fact]
    public void An_answer_with_no_piece_still_answers_its_tag()
    {
        Hold((1, 0f));
        var tag = _draft.Move([1], [At(100f)])!.ToSend[0].Tag;

        _draft.OnMoved(tag, [], []);

        // The server holds the piece where it was: nothing of the builder's lies over it any more.
        Assert.Equal(0f, XOf(1));
    }

    [Fact]
    public void The_island_sent_whole_is_the_truth_and_what_waited_is_forgotten()
    {
        Hold((1, 0f));
        var tag = _draft.Move([1], [At(100f)])!.ToSend[0].Tag;
        _draft.Place([Wall], [At(300f)], out var own);

        var outcome = _draft.Reset([new DraftPiece(1, Wall, At(5f)), new DraftPiece(2, Wall, At(6f))]);

        Assert.Subset(outcome.Touched, new HashSet<long> { 1, 2, own[0] });
        Assert.Equal(5f, XOf(1));
        Assert.Equal(2, _draft.Count);
        Assert.Null(_draft.OnRefused(tag));
    }
}
