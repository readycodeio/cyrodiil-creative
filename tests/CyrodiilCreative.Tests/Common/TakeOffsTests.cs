using CyrodiilCreative.Common.Players;

namespace CyrodiilCreative.Tests.Common;

// Who has just taken off, for the effect a flight begins with.
public sealed class TakeOffsTests
{
    // Seen on foot twice running, a player is settled there.
    private readonly TakeOffs<int> _takeOffs = new(settledAfter: 2);
    private readonly List<int> _took = [];

    private List<int> See(params (int Player, bool Flying)[] seen)
    {
        _takeOffs.See(seen, _took);
        return [.. _took];
    }

    [Fact]
    public void One_seen_walking_for_a_while_and_then_flying_took_off_once()
    {
        Assert.Empty(See((1, false), (2, false)));
        Assert.Empty(See((1, false), (2, false)));
        Assert.Equal([2], See((1, false), (2, true)));
        Assert.Empty(See((1, false), (2, true)));

        // Down for a while and up again is another take-off
        Assert.Empty(See((1, false), (2, false)));
        Assert.Empty(See((1, false), (2, false)));
        Assert.Equal([1, 2], See((1, true), (2, true)));
    }

    // Someone who comes onto the island is seen on foot for a moment, and then held in flight where they arrive: no
    // take-off. Neither is one first seen in flight.
    [Fact]
    public void One_on_foot_for_only_a_moment_or_first_seen_in_flight_did_not_take_off()
    {
        Assert.Empty(See((1, true)));
        Assert.Empty(See((1, true), (2, false)));
        Assert.Empty(See((1, true), (2, true)));

        // Down for one look only, and up again
        Assert.Empty(See((1, false), (2, true)));
        Assert.Empty(See((1, true), (2, true)));
    }

    [Fact]
    public void One_gone_from_view_and_everyone_after_a_load_is_new_when_seen_again()
    {
        See((1, false), (2, false));
        See((1, false), (2, false));

        // 2 leaves the island and comes back, on foot for a moment before they are held
        Assert.Empty(See((1, false)));
        Assert.Empty(See((1, false), (2, false)));
        Assert.Empty(See((1, false), (2, true)));

        // A load: the game sees 1 anew
        _takeOffs.Forget();
        Assert.Empty(See((1, false)));
        Assert.Empty(See((1, true)));
    }
}
