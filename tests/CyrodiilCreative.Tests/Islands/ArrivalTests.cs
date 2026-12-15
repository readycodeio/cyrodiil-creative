using CyrodiilCreative.Server.Islands;

namespace CyrodiilCreative.Tests.Islands;

public sealed class ArrivalTests
{
    [Fact]
    public void A_character_off_the_island_is_put_there_and_has_arrived_once_two_looks_in_a_row_find_it_there()
    {
        var arrival = new Arrival();
        Assert.True(arrival.IsNew);

        Assert.Equal(ArrivalStep.Move, arrival.Look(onIsland: false, now: 10f));
        Assert.False(arrival.IsNew);
        Assert.Equal(10f + Arrival.LookAgainSeconds, arrival.LookAgainAt);
        Assert.Equal(ArrivalStep.Wait, arrival.Look(onIsland: true, now: 11f));
        Assert.Equal(ArrivalStep.Arrived, arrival.Look(onIsland: true, now: 12f));
    }

    [Fact]
    public void A_look_that_finds_it_gone_again_starts_the_count_anew()
    {
        var arrival = new Arrival();
        arrival.Look(onIsland: false, now: 0f);

        Assert.Equal(ArrivalStep.Wait, arrival.Look(onIsland: true, now: 1f));
        Assert.Equal(ArrivalStep.Move, arrival.Look(onIsland: false, now: 2f));
        Assert.Equal(ArrivalStep.Wait, arrival.Look(onIsland: true, now: 3f));
        Assert.Equal(ArrivalStep.Arrived, arrival.Look(onIsland: true, now: 4f));
    }

    [Fact]
    public void A_character_on_the_island_already_is_not_moved()
    {
        var arrival = new Arrival();

        Assert.Equal(ArrivalStep.Wait, arrival.Look(onIsland: true, now: 0f));
        Assert.Equal(ArrivalStep.Arrived, arrival.Look(onIsland: true, now: 1f));
    }

    // Every island stands in the same place: where it stood on the island it came from is on this one too.
    [Fact]
    public void A_character_from_another_islands_world_is_put_where_arrivals_stand_though_it_is_on_the_island()
    {
        var arrival = new Arrival(moveFirst: true);

        Assert.Equal(ArrivalStep.Move, arrival.Look(onIsland: true, now: 0f));
        Assert.Equal(ArrivalStep.Wait, arrival.Look(onIsland: true, now: 1f));
        Assert.Equal(ArrivalStep.Arrived, arrival.Look(onIsland: true, now: 2f));
    }

    [Fact]
    public void A_character_the_game_never_takes_to_the_island_is_given_up_on()
    {
        var arrival = new Arrival();

        for (var move = 0; move < Arrival.MostMoves; move++)
            Assert.Equal(ArrivalStep.Move, arrival.Look(onIsland: false, now: move));

        Assert.Equal(ArrivalStep.GaveUp, arrival.Look(onIsland: false, now: 100f));
    }

    // The game's map took a player off the island they were on: they were brought back at once, through a second load.
    [Fact]
    public void One_whose_own_travel_took_them_off_the_island_stays_there_after_two_looks_and_nothing_holds_them()
    {
        var arrival = new Arrival(mayStayAway: true);

        Assert.Equal(ArrivalStep.Wait, arrival.Look(onIsland: false, now: 0f));
        Assert.False(arrival.IsHeld);
        Assert.Equal(ArrivalStep.Away, arrival.Look(onIsland: false, now: 1f));
        Assert.False(arrival.IsHeld);
    }

    [Fact]
    public void One_whose_own_load_ended_on_the_island_arrives_as_any_other_and_is_held_from_the_first_look()
    {
        var arrival = new Arrival(mayStayAway: true);

        Assert.Equal(ArrivalStep.Wait, arrival.Look(onIsland: true, now: 0f));
        Assert.True(arrival.IsHeld);
        Assert.Equal(ArrivalStep.Arrived, arrival.Look(onIsland: true, now: 1f));
    }

    // The server can still read the place the load left: the traveller would be brought back for it.
    [Fact]
    public void A_traveller_first_read_where_they_set_out_from_stays_where_they_went()
    {
        var arrival = new Arrival(mayStayAway: true);

        Assert.Equal(ArrivalStep.Wait, arrival.Look(onIsland: true, now: 0f));
        Assert.Equal(ArrivalStep.Wait, arrival.Look(onIsland: false, now: 1f));
        Assert.Equal(ArrivalStep.Away, arrival.Look(onIsland: false, now: 2f));
    }

    // Nothing held it while it read as off the island, and the ground may not have stood: where it is now, it may have
    // fallen to.
    [Fact]
    public void One_read_off_the_island_once_and_on_it_by_the_next_look_is_put_where_arrivals_stand()
    {
        var arrival = new Arrival(mayStayAway: true);
        arrival.Look(onIsland: false, now: 0f);

        Assert.Equal(ArrivalStep.Move, arrival.Look(onIsland: true, now: 1f));
        Assert.True(arrival.IsHeld);
        // Put there by the server, it is not travelling any more: off the island again, it is put back
        Assert.Equal(ArrivalStep.Move, arrival.Look(onIsland: false, now: 1.5f));
        Assert.Equal(ArrivalStep.Wait, arrival.Look(onIsland: true, now: 2f));
        Assert.Equal(ArrivalStep.Arrived, arrival.Look(onIsland: true, now: 3f));
    }

    [Fact]
    public void One_who_is_expected_on_the_island_is_held_from_the_first_look_wherever_it_is()
    {
        var arrival = new Arrival();
        arrival.Look(onIsland: false, now: 0f);

        Assert.True(arrival.IsHeld);
    }

    [Fact]
    public void A_game_may_ask_so_much_at_once_and_so_much_more_as_time_goes()
    {
        var budget = new AskBudget(atOnce: 3, perSecond: 2f);

        Assert.All(Enumerable.Range(0, 3), _ => Assert.True(budget.TrySpend(now: 5f)));
        Assert.False(budget.TrySpend(now: 5f));
        Assert.False(budget.TrySpend(now: 5.4f));
        Assert.True(budget.TrySpend(now: 5.5f));
        Assert.False(budget.TrySpend(now: 5.5f));

        // A long quiet fills it no further than what may be asked at once.
        Assert.All(Enumerable.Range(0, 3), _ => Assert.True(budget.TrySpend(now: 500f)));
        Assert.False(budget.TrySpend(now: 500f));
    }
}
