using System.Numerics;
using CyrodiilCreative.Client.Building;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Tests.Fakes;
using OblivionMpCSharpMod.Input;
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

    private readonly IdleInput _input = new();

    public BuildToolTests()
    {
        var pawn = new PawnWatch(new NoPlayers());
        _island = new IslandWorld(_props, new FakeLocalSky(), pawn, new RpcHandlers(new ListLogger()), new ListLogger());
        _tool = new BuildTool(_props, _input, _island, pawn, new GameMenus(new ClosedChat()));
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

    // The page's Tilt chip: the piece in hand leans once it was turned round another line than the upright one, and
    // goes on leaning when R is back at the upright line. R held (Straighten) is what the page's "Reset piece" says:
    // the lean, the size and the height all go.
    [Fact]
    public void A_piece_turned_round_another_line_is_tipped_until_it_is_set_straight_which_resets_its_size_and_height_too()
    {
        _tool.SetBar([Wall]);
        _tool.SelectSlot(0);
        _tool.Turn(1);
        Assert.False(_tool.IsTipped);

        _tool.NextAxis();
        Assert.Equal(BuildAxis.Pitch, _tool.Axis);
        Assert.False(_tool.IsTipped);

        _tool.Turn(1);
        _tool.NextAxis();
        _tool.NextAxis();
        Assert.Equal(BuildAxis.Yaw, _tool.Axis);
        Assert.True(_tool.IsTipped);

        _tool.Resize(1);
        _tool.Raise(1);
        _tool.NextAxis();
        Assert.NotEqual(1f, _tool.Scale);
        Assert.NotEqual(0f, _tool.Lift);

        _tool.Straighten();

        Assert.False(_tool.IsTipped);
        Assert.Equal(BuildAxis.Yaw, _tool.Axis);
        Assert.Equal(1f, _tool.Scale);
        Assert.Equal(0f, _tool.Lift);
    }

    // Before the tool has looked at anything it has no view to go by: a tilt of an upright piece is then a turn of its
    // own pitch or roll, which is what a builder who sees the piece from its front gets.
    [Fact]
    public void With_no_view_yet_a_tilt_turns_the_pieces_own_pitch_and_roll()
    {
        _tool.SetBar([Wall]);
        _tool.SelectSlot(0);

        _tool.NextAxis();
        _tool.Turn(1);
        Assert.Equal(new Vector3(15f, 0f, 0f), _tool.Rotation);
        _tool.Turn(-1);
        _tool.Turn(-1);
        Assert.Equal(new Vector3(345f, 0f, 0f), _tool.Rotation);

        _tool.Turn(1);
        _tool.NextAxis();
        _tool.Turn(1);
        Assert.Equal(new Vector3(0f, 0f, 345f), _tool.Rotation);
    }

    // The view from above says which way it looks along the ground (Overview, every frame): forward is up the screen
    // there. E tips the piece's top away from the builder and Q toward them, whichever side of the piece that is.
    [Fact]
    public void In_the_view_from_above_forward_is_up_the_screen_whichever_way_the_piece_faces()
    {
        _tool.SetBar([Wall]);
        _tool.SelectSlot(0);
        _tool.AimAt(0.3f, 0.7f, 5_000f);
        _tool.NextAxis();

        // The view looks along +y, the piece's own side: its top goes toward +y, which is a turn of its roll
        _tool.LookAlong(Vector3.UnitY);
        _tool.Turn(1);
        Assert.Equal(new Vector3(0f, 0f, 15f), _tool.Rotation);
        Assert.True(PieceBox.AxesOf(_tool.Rotation).Z.Y > 0.2f);
        _tool.Turn(-1);
        Assert.Equal(Vector3.Zero, _tool.Rotation);
        Assert.False(_tool.IsTipped);

        // The view turned to look along -x, a little off: the same key now tips the top toward -x, a turn of its pitch
        _tool.LookAlong(Vector3.Normalize(new Vector3(-1f, 0.2f, 0f)));
        _tool.Turn(1);
        Assert.Equal(new Vector3(15f, 0f, 0f), _tool.Rotation);
        Assert.True(PieceBox.AxesOf(_tool.Rotation).Z.X < -0.2f);

        // Sideways, E tips it to the right of that view, which is -y, and Q to its left
        _tool.Straighten();
        _tool.NextAxis();
        _tool.NextAxis();
        Assert.Equal(BuildAxis.Roll, _tool.Axis);
        _tool.Turn(1);
        Assert.True(PieceBox.AxesOf(_tool.Rotation).Z.Y < -0.2f);
        _tool.Turn(-1);
        _tool.Turn(-1);
        Assert.True(PieceBox.AxesOf(_tool.Rotation).Z.Y > 0.2f);

        // The view turned to look along +y: E still tips it to that view's right, which is now -x
        _tool.Straighten();
        _tool.NextAxis();
        _tool.NextAxis();
        _tool.LookAlong(Vector3.UnitY);
        _tool.Turn(1);
        Assert.True(PieceBox.AxesOf(_tool.Rotation).Z.X < -0.2f);
        _tool.LookAlong(Vector3.Normalize(new Vector3(-1f, 0.2f, 0f)));

        // Back at the crosshair the view from above no longer counts
        _tool.Straighten();
        _tool.AimWithCrosshair();
        _tool.NextAxis();
        _tool.LookAlong(Vector3.UnitY);
        _tool.Turn(1);
        Assert.Equal(new Vector3(15f, 0f, 0f), _tool.Rotation);
    }

    // The frame the tilts go by turns with the piece round the upright line, and stays the builder's own once the
    // piece is tipped round both level lines, where the rotation's own yaw is another: every step back undoes its
    // step, and the piece reads as upright again.
    [Fact]
    public void A_piece_turned_and_then_tipped_round_both_lines_comes_back_upright_by_the_same_keys()
    {
        _tool.SetBar([Wall]);
        _tool.SelectSlot(0);
        _tool.AimAt(0.5f, 0.5f, 5_000f);
        _tool.LookAlong(Vector3.UnitY);

        // A quarter turn: the view along +y now looks the way the piece's own x points, from behind it
        for (var step = 0; step < 6; step++)
            _tool.Turn(1);

        Assert.Equal(new Vector3(0f, 90f, 0f), _tool.Rotation);

        _tool.NextAxis();
        _tool.Turn(1);
        _tool.Turn(1);
        Assert.Equal(new Vector3(330f, 90f, 0f), _tool.Rotation);

        _tool.NextAxis();
        _tool.Turn(1);
        _tool.Turn(1);
        Assert.True(_tool.IsTipped);
        Assert.NotEqual(90f, _tool.Rotation.Y);

        _tool.Turn(-1);
        _tool.Turn(-1);
        Assert.Equal(new Vector3(330f, 90f, 0f), _tool.Rotation);

        _tool.NextAxis();
        _tool.NextAxis();
        _tool.Turn(-1);
        _tool.Turn(-1);
        Assert.Equal(new Vector3(0f, 90f, 0f), _tool.Rotation);
        Assert.False(_tool.IsTipped);
    }

    // An empty hand leans nothing, and a group in hand is not set straight: it turns round the upright line alone.
    [Fact]
    public void Nothing_is_tipped_with_an_empty_hand_and_a_group_keeps_its_height_when_set_straight()
    {
        Assert.False(_tool.IsTipped);

        _tool.TakeGroup(Group(9, Wall, Wall));
        _tool.Raise(1);
        var lift = _tool.Lift;
        _tool.Straighten();

        Assert.False(_tool.IsTipped);
        Assert.NotEqual(0f, lift);
        Assert.Equal(lift, _tool.Lift);
    }

    // With no character in the world the tool looks at nothing: no piece is named at the aim.
    [Fact]
    public void No_piece_is_named_at_the_aim_before_the_tool_has_looked()
    {
        Assert.Equal(string.Empty, _tool.AimedKey);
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

    // The game's map took the player somewhere: there is nothing to build on there, and building waits until they are
    // back on the island.
    [Fact]
    public void Building_does_not_come_on_off_the_island_and_does_as_the_builder_comes_back()
    {
        _tool.Toggle();
        _island.Model.Begin(7, Frame, 2000, IslandRole.Owner, mayBuild: true);
        _island.Model.End(7);
        _island.SeeCharacter(new Vector3(500_000f, 0f, 0f));
        Assert.True(_island.IsOff);
        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.False(_tool.IsOn);

        _island.SeeCharacter(Vector3.Zero);
        Assert.False(_island.IsOff);
        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
        Assert.True(_tool.IsOn);

        // Flown off with building on, it stays on: they may be stepping back for a look
        _island.SeeCharacter(new Vector3(500_000f, 0f, 0f));
        _tool.FollowIsland(inWorld: true, pawnNumber: 1);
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

    // G tapped: the grid off, and on again at the size it had, as the key comes up.
    [Fact]
    public void G_tapped_turns_the_grid_off_and_on_at_the_size_it_had()
    {
        var heard = new List<string>();
        _tool.StepGrid(1);
        Assert.Equal(2f, _tool.StepsPerTile);
        _tool.Sounded += heard.Add;

        Tap(at: 1f);
        Assert.Equal(BuildGrid.NoGrid, _tool.StepsPerTile);

        Tap(at: 2f);
        Assert.Equal(2f, _tool.StepsPerTile);
        Assert.Equal([BuildSound.Step, BuildSound.Step], heard);
        Assert.False(_tool.IsPickingGrid);
    }

    // G held: the sizes show, the wheel goes through them and leaves the bar alone, and the key up keeps the size and
    // turns nothing off.
    [Fact]
    public void G_held_shows_the_sizes_and_the_wheel_then_steps_the_grid_and_not_the_bar()
    {
        _tool.SetBar([Wall, Wall, Wall]);
        _tool.SelectSlot(1);

        Hold(from: 1f, until: 1f + GridKey.PickAfterSeconds + 0.01f);
        Assert.True(_tool.IsPickingGrid);
        Assert.Equal(1f, _tool.StepsPerTile);

        _tool.Wheel(1);
        _tool.Wheel(1);
        Assert.Equal(4f, _tool.StepsPerTile);
        _tool.Wheel(-1);
        Assert.Equal(2f, _tool.StepsPerTile);
        Assert.Equal(1, _tool.Slot);

        // The ends hold: no way round from the finest to the coarsest
        for (var notch = 0; notch < 10; notch++)
            _tool.Wheel(1);

        Assert.Equal(8f, _tool.StepsPerTile);

        LetGo(at: 3f);
        Assert.False(_tool.IsPickingGrid);
        Assert.Equal(8f, _tool.StepsPerTile);

        // The sizes gone, the wheel is the bar's again
        _tool.Wheel(1);
        Assert.Equal(2, _tool.Slot);
        Assert.Equal(8f, _tool.StepsPerTile);
    }

    [Fact]
    public void A_size_picked_with_the_grid_off_turns_it_on_and_a_hold_alone_leaves_it_off()
    {
        Tap(at: 1f);
        Assert.Equal(BuildGrid.NoGrid, _tool.StepsPerTile);

        Hold(from: 2f, until: 3f);
        LetGo(at: 3.1f);
        Assert.Equal(BuildGrid.NoGrid, _tool.StepsPerTile);

        // The first notch brings the grid back at the size it had, the next steps from there
        Hold(from: 4f, until: 5f);
        _tool.Wheel(1);
        Assert.Equal(1f, _tool.StepsPerTile);
        _tool.Wheel(1);
        Assert.Equal(2f, _tool.StepsPerTile);
        LetGo(at: 5.1f);
        Assert.Equal(2f, _tool.StepsPerTile);
    }

    [Fact]
    public void The_sizes_go_and_nothing_is_switched_when_the_keys_are_taken_or_building_ends_with_G_held()
    {
        Hold(from: 1f, until: 2f);
        _tool.LetGoOfGridKey();
        Assert.False(_tool.IsPickingGrid);
        LetGo(at: 2.1f);
        Assert.Equal(1f, _tool.StepsPerTile);

        Hold(from: 3f, until: 4f);
        _tool.Toggle();
        _tool.FollowGridKey(4.1f);
        Assert.False(_tool.IsPickingGrid);
        LetGo(at: 4.2f);
        Assert.Equal(1f, _tool.StepsPerTile);

        // Building off: G is not the tool's
        _tool.PressGridKey(5f);
        LetGo(at: 5.1f);
        Assert.Equal(1f, _tool.StepsPerTile);
    }

    [Fact]
    public void The_sizes_coming_up_are_heard_once()
    {
        var heard = new List<string>();
        _tool.Sounded += heard.Add;

        Hold(from: 1f, until: 2f);
        _tool.FollowGridKey(2.5f);
        LetGo(at: 3f);

        Assert.Equal([BuildSound.Hover], heard);
    }

    private void Tap(float at)
    {
        _input.Down.Add(Key.G);
        _tool.PressGridKey(at);
        _tool.FollowGridKey(at + 0.02f);
        LetGo(at + 0.1f);
    }

    private void Hold(float from, float until)
    {
        _input.Down.Add(Key.G);
        _tool.PressGridKey(from);
        _tool.FollowGridKey(from + 0.02f);
        _tool.FollowGridKey(until);
    }

    private void LetGo(float at)
    {
        _input.Down.Remove(Key.G);
        _tool.FollowGridKey(at);
    }
}
