using CyrodiilCreative.Common.Islands;

namespace CyrodiilCreative.Tests.Islands;

// The list of islands to visit as a message carries it, and the roles of those on an island.
public sealed class VisitWireTests
{
    [Fact]
    public void The_islands_to_visit_read_as_they_were_written()
    {
        IslandCard[] cards =
        [
            new("a1", "Valen", "fog", 1420, 3, true, true, false, "kvatch", true),
            new("b2", "", "", 0, 0, false, false, true),
            new("c3", "Martin", "", 12, 0, false, false, false, OwnerOnline: true),
        ];

        VisitWire.Write(cards, out var owners, out var names, out var weathers, out var locations, out var numbers);

        Assert.Equal(cards.Length * VisitWire.NumbersPerCard, numbers.Length);
        Assert.Equal(["kvatch", IslandLocations.Scratch, IslandLocations.Scratch], locations);
        Assert.True(VisitWire.TryRead(owners, names, weathers, locations, numbers, out var read));
        Assert.Equal(cards, read);
    }

    // The platform hands over an array sent empty as none at all, and a game could be sent anything.
    [Fact]
    public void A_list_that_does_not_pair_up_reads_as_none_and_an_empty_one_as_empty()
    {
        Assert.False(VisitWire.TryRead(["a1"], ["Valen"], [], [""], [1, 2, 3], out _));
        Assert.False(VisitWire.TryRead(["a1"], ["Valen"], ["fog"], [], [1, 2, 3], out _));
        Assert.False(VisitWire.TryRead(["a1"], ["Valen"], ["fog"], [""], [1, 2], out _));
        Assert.True(VisitWire.TryRead(null, null, null, null, null, out var none));
        Assert.Empty(none);

        Assert.True(VisitWire.TryRead(["a1"], [null!], [null!], [null!], [-5, 99, 0], out var odd));
        Assert.Equal(new IslandCard("a1", "", "", 0, VisitWire.MostOnIsland, false, false, false, IslandLocations.Scratch), odd[0]);
    }

    [Fact]
    public void A_role_is_read_by_its_number_and_one_this_build_does_not_know_is_not()
    {
        Assert.True(VisitWire.TryReadRole(2, out var role));
        Assert.Equal(IslandRole.CoBuilder, role);
        Assert.False(VisitWire.TryReadRole(3, out _));
        Assert.False(VisitWire.TryReadRole(-1, out _));
    }

    // The owner's place is always kept: 31 others at most, room for every co-builder of the island at once.
    [Fact]
    public void An_island_takes_its_owner_and_31_others()
    {
        Assert.Equal(32, VisitWire.MostOnIsland);
        Assert.Equal(31, VisitWire.MostGuests);
        Assert.True(VisitWire.MostGuests >= VisitWire.MostCoBuilders);
    }
}
