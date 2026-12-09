using System.Numerics;
using CyrodiilCreative.Client.Building;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Tests.Fakes;
using PawnWatch = CyrodiilCreative.Client.PawnWatch;
using RpcHandlers = CyrodiilCreative.Client.Network.RpcHandlers;

namespace CyrodiilCreative.Tests.Building;

// The tool made as the game makes it, in a game with no character: what it does without the world (the hand, the bar,
// building on and off), not what it does at the crosshair.
public sealed class BuildToolTests
{
    private const string Wall = "StoneWall01";

    private readonly FakeLocalProps _props = new();

    private static readonly IslandFrame Frame = new(Vector3.Zero, new IslandShape(12_800f, 12_800f, 1_600f));

    private readonly IslandWorld _island;

    private readonly BuildTool _tool;

    public BuildToolTests()
    {
        var pawn = new PawnWatch(new NoPlayers());
        _island = new IslandWorld(_props, pawn, new RpcHandlers(new ListLogger()), new ListLogger());
        _tool = new BuildTool(_props, new IdleInput(), _island, pawn, new GameMenus(new ClosedChat()));
        _tool.Toggle();
    }

    private static HeldGroup Group(long id, params string[] keys) =>
        new(id, "Gatehouse bay", keys, [.. keys.Select((_, index) => new PieceSpot(new Vector3(index * 100f, 0f, 0f), Vector3.Zero, 1f))], new Vector3(200f, 50f, 300f));

    // What the builder may do with the hand while a group's pieces are on their way, each a choice of what it holds.
    public static TheoryData<string> Choices => ["a slot", "the empty hand", "the catalogue opened", "building off and on", "another group"];

    private void Choose(string choice)
    {
        switch (choice)
        {
            case "a slot":
                _tool.SelectSlot(2);
                break;
            case "the empty hand":
                _tool.SelectSlot(BuildTool.NoSlot);
                break;
            case "the catalogue opened":
                _tool.LetGoOfGroup();
                break;
            case "building off and on":
                _tool.Toggle();
                _tool.Toggle();
                break;
            case "another group":
                _tool.TakeGroup(Group(4, Wall, Wall));
                break;
        }
    }

    // A group taken from the catalogue whose pieces come later: what the builder chose for the hand meanwhile stays.
    [Theory]
    [MemberData(nameof(Choices))]
    public void A_group_whose_pieces_come_after_another_choice_of_the_hand_stays_out_of_it(string choice)
    {
        var wanted = new WantedGroup();
        wanted.Want(9, _tool.HandChoices);

        Choose(choice);

        Assert.False(wanted.Came(9, _tool.HandChoices));
    }

    [Fact]
    public void A_group_whose_pieces_come_with_the_hand_as_it_was_goes_into_it_once()
    {
        _tool.SetBar([Wall]);
        _tool.SelectSlot(0);
        var wanted = new WantedGroup();
        wanted.Want(9, _tool.HandChoices);

        // The page says its bar again (a reload): the slot holds what it holds, no choice of the builder's.
        _tool.SetBar([Wall, Wall]);

        Assert.False(wanted.Came(4, _tool.HandChoices));
        Assert.True(wanted.Came(9, _tool.HandChoices));
        Assert.False(wanted.Came(9, _tool.HandChoices));
    }

    [Fact]
    public void Building_is_heard_going_on_and_off_by_the_players_hand_and_not_as_it_ends_by_itself()
    {
        var heard = new List<string>();
        _tool.Sounded += heard.Add;

        _tool.Toggle();
        _tool.Toggle();
        Assert.Equal([BuildSound.Off, BuildSound.On], heard);

        // A visit asked: building ends for the load, with nothing pressed for it
        _tool.End();

        Assert.False(_tool.IsOn);
        Assert.Equal([BuildSound.Off, BuildSound.On], heard);
    }

    [Fact]
    public void A_slot_and_a_turn_are_heard_and_the_bar_the_page_says_again_is_not()
    {
        var heard = new List<string>();
        _tool.SetBar([Wall]);
        _tool.Sounded += heard.Add;

        _tool.SelectSlot(0);
        _tool.Turn(1);
        _tool.SetBar([Wall, Wall]);

        Assert.Equal([BuildSound.Slot, BuildSound.Step], heard);
    }

    [Fact]
    public void A_group_whose_pieces_the_catalogue_all_dropped_says_so_and_leaves_the_hand_as_it_was()
    {
        _tool.SetBar([Wall]);
        _tool.SelectSlot(0);
        var heard = new List<string>();
        _tool.Noticed += heard.Add;

        _tool.TakeGroup(Group(9));

        Assert.Equal([BuildNotice.GroupEmpty], heard);
        Assert.Null(_tool.Group);
        Assert.Equal(0, _tool.Slot);
        Assert.Equal(Wall, _tool.Held);

        _tool.TakeGroup(Group(9, Wall, Wall));
        Assert.Equal(9, _tool.Group?.Id);
        Assert.Equal(BuildTool.NoSlot, _tool.Slot);
        Assert.Equal("", _tool.Held);
        Assert.Single(heard);
    }

    // The page's checklist ticks "Turn it" on a turn of what is in hand: an empty hand turns nothing.
    [Fact]
    public void A_turn_counts_only_with_something_in_hand()
    {
        _tool.Turn(1);
        Assert.Equal(0, _tool.Turns);

        _tool.SetBar([Wall]);
        _tool.SelectSlot(0);
        _tool.Turn(1);
        _tool.Turn(-1);
        _tool.TakeGroup(Group(9, Wall, Wall));
        _tool.Turn(1);

        Assert.Equal(3, _tool.Turns);
    }

    // The plan's "Done when": the owner drops while a co-builder holds a group, and the co-builder has nothing in hand.
    // A visit, or the way home, starts with building off too.
    [Fact]
    public void Building_ends_with_the_group_in_hand_let_go_when_the_owner_leaves_and_on_another_island()
    {
        _island.Model.Begin(7, Frame, 2000, IslandRole.Owner, mayBuild: true);
        _tool.TakeGroup(Group(9, Wall, Wall));
        _tool.FollowIsland();
        Assert.True(_tool.IsOn);

        _island.Model.SetRole(7, "Valen", IslandRole.CoBuilder, mayBuild: false);
        _tool.FollowIsland();

        Assert.False(_tool.IsOn);
        Assert.Null(_tool.Group);

        _island.Model.SetRole(7, "Valen", IslandRole.CoBuilder, mayBuild: true);
        _tool.Toggle();
        _tool.FollowIsland();
        Assert.True(_tool.IsOn);

        _island.Model.Begin(8, Frame, 2000, IslandRole.Owner, mayBuild: true);
        _tool.FollowIsland();
        Assert.False(_tool.IsOn);
    }

    // Asked as a visit or the way home is sent, before the game has loaded the other island: building ends with the hand
    // let go, and asked again it stays off.
    [Fact]
    public void Building_ends_as_a_visit_is_asked_and_stays_off()
    {
        _island.Model.Begin(7, Frame, 2000, IslandRole.Owner, mayBuild: true);
        _tool.TakeGroup(Group(9, Wall, Wall));

        _tool.End();
        Assert.False(_tool.IsOn);
        Assert.Null(_tool.Group);

        _tool.End();
        Assert.False(_tool.IsOn);
    }

    // Building comes on by itself once an arrival, as in Minecraft's creative mode: B turns it off there for good, and the
    // next arrival (a load, another island) has it on again.
    [Fact]
    public void Building_comes_on_by_itself_once_an_arrival_and_stays_off_when_turned_off()
    {
        _tool.Toggle();
        Assert.False(_tool.IsOn);

        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.False(_tool.IsOn);

        _island.Model.Begin(7, Frame, 2000, IslandRole.Owner, mayBuild: true);
        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.False(_tool.IsOn);

        _island.Model.End(7);
        _tool.FollowIsland(inWorld: false, pawnNumber: 1);
        Assert.False(_tool.IsOn);

        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.True(_tool.IsOn);

        _tool.Toggle();
        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.False(_tool.IsOn);

        _tool.FollowIsland(inWorld: true, pawnNumber: 2);
        Assert.True(_tool.IsOn);
    }

    // A visit asked ends building before the load: the island the game still shows does not have it come back on, nor
    // the new pawn while the model still holds that island (the game asks for the other one only then), and the island
    // loaded does once it has come whole.
    [Fact]
    public void Building_stays_off_after_a_visit_is_asked_until_the_other_island_has_come()
    {
        _tool.Toggle();
        _island.Model.Begin(7, Frame, 2000, IslandRole.Owner, mayBuild: true);
        _island.Model.End(7);
        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.True(_tool.IsOn);

        _tool.End();
        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.False(_tool.IsOn);

        _island.Model.Expect();
        _tool.FollowIsland(inWorld: true, pawnNumber: 2);
        Assert.False(_tool.IsOn);

        _island.Model.Begin(8, Frame, 2000, IslandRole.CoBuilder, mayBuild: true);
        _tool.FollowIsland(inWorld: true, pawnNumber: 2);
        Assert.False(_tool.IsOn);

        _island.Model.End(8);
        _tool.FollowIsland(inWorld: true, pawnNumber: 2);
        Assert.True(_tool.IsOn);
    }

    // A co-builder whose owner leaves stops building, and builds again by itself as the owner comes back. On an island
    // the player may not build on, building never comes on.
    [Fact]
    public void A_co_builders_building_comes_back_as_they_may_build_again()
    {
        _tool.Toggle();
        _island.Model.Begin(7, Frame, 2000, IslandRole.CoBuilder, mayBuild: true);
        _island.Model.End(7);
        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.True(_tool.IsOn);

        _island.Model.SetRole(7, "Valen", IslandRole.CoBuilder, mayBuild: false);
        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.False(_tool.IsOn);
        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.False(_tool.IsOn);

        _island.Model.SetRole(7, "Valen", IslandRole.CoBuilder, mayBuild: true);
        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.True(_tool.IsOn);
    }

    // The mouse wheel goes through the bar as Minecraft's does, round from the last slot to the first and back, and from
    // the empty hand to the first or the last.
    [Fact]
    public void The_wheel_steps_through_the_bar_and_round()
    {
        _tool.SelectSlot(BuildTool.NoSlot);
        _tool.StepSlot(1);
        Assert.Equal(0, _tool.Slot);

        _tool.StepSlot(-1);
        Assert.Equal(BuildTool.Slots - 1, _tool.Slot);

        _tool.StepSlot(1);
        Assert.Equal(0, _tool.Slot);

        _tool.StepSlot(1);
        Assert.Equal(1, _tool.Slot);

        _tool.SelectSlot(BuildTool.NoSlot);
        _tool.StepSlot(-1);
        Assert.Equal(BuildTool.Slots - 1, _tool.Slot);

        _tool.StepSlot(0);
        Assert.Equal(BuildTool.Slots - 1, _tool.Slot);
    }
}
