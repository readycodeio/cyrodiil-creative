using System.Numerics;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;

namespace CyrodiilCreative.Tests.Building;

public sealed class BuildHistoryTests
{
    private static BuildChange Change(long id) =>
        new([new PieceEdit(null, new StandingPiece(id, "Wall", new PieceSpot(Vector3.Zero, Vector3.Zero, 1f)))]);

    [Fact]
    public void The_newest_change_is_the_one_taken_back_first()
    {
        var history = new BuildHistory();
        var first = Change(1);
        var second = Change(2);
        history.Record(first);
        history.Record(second);

        Assert.True(history.TryPeekUndo(out var newest));
        Assert.Same(second, newest);
        history.MarkUndone(second.Reverse());
        Assert.True(history.TryPeekUndo(out var next));
        Assert.Same(first, next);
    }

    [Fact]
    public void A_change_taken_back_can_be_made_again_until_a_new_change_is_made()
    {
        var history = new BuildHistory();
        var first = Change(1);
        history.Record(first);
        history.MarkUndone(first.Reverse());

        Assert.True(history.TryPeekRedo(out var again));
        Assert.Equal(first.Edits, again.Edits);

        history.Record(Change(2));
        Assert.False(history.TryPeekRedo(out _));
    }

    [Fact]
    public void A_change_made_again_can_be_taken_back_again()
    {
        var history = new BuildHistory();
        var first = Change(1);
        history.Record(first);
        history.MarkUndone(first.Reverse());
        history.MarkRedone(first);

        Assert.True(history.TryPeekUndo(out var newest));
        Assert.Same(first, newest);
        Assert.Equal(0, history.RedoCount);
    }

    [Fact]
    public void Only_what_was_taken_back_can_be_made_again()
    {
        var history = new BuildHistory();
        var both = new BuildChange([.. Change(1).Edits, .. Change(2).Edits]);
        history.Record(both);

        // Another builder removed piece 2 meanwhile: the undo took back piece 1 alone.
        history.MarkUndone(Change(1).Reverse());

        Assert.True(history.TryPeekRedo(out var again));
        Assert.Equal(Change(1).Edits, again.Edits);
    }

    [Fact]
    public void Only_the_newest_changes_are_kept()
    {
        var history = new BuildHistory(depth: 3);
        foreach (var id in Enumerable.Range(1, 5))
            history.Record(Change(id));

        Assert.Equal(3, history.UndoCount);
    }

    [Fact]
    public void With_nothing_done_there_is_nothing_to_take_back()
    {
        var history = new BuildHistory();

        Assert.False(history.TryPeekUndo(out _));
        Assert.False(history.TryPeekRedo(out _));
        history.MarkUndone(Change(1));
        history.DropUndo();
        Assert.Equal(0, history.UndoCount);
    }
}
