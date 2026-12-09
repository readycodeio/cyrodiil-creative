using CyrodiilCreative.Common.Building;

namespace CyrodiilCreative.Tests.Building;

// The hold that takes pieces away, and the turn that goes on while its key is held: what each does frame by frame.
public sealed class RemoveHoldTests
{
    private const long Wall = 7;
    private const long Chair = 8;

    // How long a hold takes, whatever it is set to.
    private const float S = RemoveHold.Seconds;

    [Fact]
    public void A_piece_goes_once_the_button_was_held_on_it_for_the_hold_and_not_before()
    {
        var hold = new RemoveHold();
        hold.Begin();

        Assert.Null(hold.Advance(10f, Wall));
        Assert.Equal(Wall, hold.Target);
        Assert.Null(hold.Advance(10f + S / 2f, Wall));
        Assert.Null(hold.Advance(10f + S - 0.01f, Wall));
        Assert.Equal(Wall, hold.Advance(10f + S, Wall));
        Assert.Null(hold.Target);
    }

    [Fact]
    public void Held_on_the_button_takes_the_next_piece_after_a_hold_of_its_own()
    {
        var hold = new RemoveHold();
        hold.Begin();
        hold.Advance(0f, Wall);
        Assert.Equal(Wall, hold.Advance(S, Wall));
        Assert.Equal(1, hold.Begun);

        // The wall is gone: the chair behind it is at the aim, and its ring starts anew
        Assert.Null(hold.Advance(S + 0.02f, Chair));
        Assert.Equal(Chair, hold.Target);
        Assert.Equal(2, hold.Begun);
        Assert.Null(hold.Advance(2f * S - 0.05f, Chair));
        Assert.Equal(Chair, hold.Advance(2f * S + 0.03f, Chair));

        // Over nothing the button holds on nothing, and the next piece the aim comes onto starts its own
        Assert.Null(hold.Advance(2f * S + 0.1f, null));
        Assert.Null(hold.Advance(5f, null));
        Assert.Null(hold.Target);
        Assert.True(hold.IsOn);
        Assert.Null(hold.Advance(5.1f, Wall));
        Assert.Null(hold.Advance(5.1f + S - 0.05f, Wall));
        Assert.Equal(Wall, hold.Advance(5.1f + S + 0.01f, Wall));
        Assert.Equal(3, hold.Begun);
    }

    [Fact]
    public void The_aim_gone_onto_another_piece_starts_the_hold_anew_and_the_button_up_ends_it()
    {
        var hold = new RemoveHold();
        hold.Begin();
        hold.Advance(0f, Wall);
        Assert.Null(hold.Advance(0.9f * S, Chair));
        Assert.Null(hold.Advance(1.5f * S, Chair));
        Assert.Equal(Chair, hold.Target);

        hold.End();
        Assert.False(hold.IsOn);
        Assert.Null(hold.Target);
        Assert.Null(hold.Advance(9f, Chair));
        Assert.Null(hold.Target);
    }

    [Fact]
    public void A_press_alone_takes_nothing_and_nothing_is_held_on_before_the_button_is_down()
    {
        var hold = new RemoveHold();
        Assert.Null(hold.Advance(0f, Wall));
        Assert.Null(hold.Advance(3f, Wall));
        Assert.Null(hold.Target);
        Assert.Equal(0, hold.Begun);
    }

    // A piece just placed has an id of the game's own until the server names it.
    [Fact]
    public void A_hold_begun_on_a_piece_just_placed_goes_on_as_the_servers_id_for_it_comes()
    {
        var hold = new RemoveHold();
        hold.Begin();
        hold.Advance(0f, -3);

        hold.Rename(-3, 41);
        hold.Rename(-4, 99);

        Assert.Equal(41, hold.Target);
        Assert.Null(hold.Advance(S / 2f, 41));
        Assert.Equal(41, hold.Advance(S, 41));
        Assert.Equal(1, hold.Begun);
    }

    [Fact]
    public void A_turn_key_held_turns_once_then_waits_then_goes_on_at_a_steady_rate()
    {
        var turn = new HeldTurn();
        Assert.Equal(0, turn.Advance(0f));

        turn.Press(direction: -1, isFine: true, now: 2f);
        Assert.Equal(-1, turn.Direction);
        Assert.True(turn.IsFine);
        Assert.Equal(0, turn.Advance(2.1f));
        Assert.Equal(0, turn.Advance(2f + HeldTurn.AfterSeconds - 0.01f));
        Assert.Equal(1, turn.Advance(2f + HeldTurn.AfterSeconds));
        Assert.Equal(0, turn.Advance(2f + HeldTurn.AfterSeconds + 0.05f));
        Assert.Equal(1, turn.Advance(2f + HeldTurn.AfterSeconds + HeldTurn.EverySeconds));

        // Sixty frames a second for a second: ten steps, give or take the one on the edge
        var steps = 0;
        var from = 2f + HeldTurn.AfterSeconds + HeldTurn.EverySeconds;
        for (var frame = 1; frame <= 60; frame++)
            steps += turn.Advance(from + frame / 60f);

        Assert.InRange(steps, 9, 10);

        turn.Release();
        Assert.Equal(0, turn.Advance(99f));
    }

    [Fact]
    public void A_hitch_turns_a_few_steps_at_most_and_the_rest_is_let_go()
    {
        var turn = new HeldTurn();
        turn.Press(direction: 1, isFine: false, now: 0f);

        Assert.Equal(HeldTurn.MostStepsAtOnce, turn.Advance(30f));
        Assert.Equal(0, turn.Advance(30.01f));
        Assert.Equal(1, turn.Advance(30f + HeldTurn.EverySeconds));
    }
}
