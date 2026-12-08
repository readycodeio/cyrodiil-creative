using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;

namespace CyrodiilCreative.Tests.Building;

public sealed class BuildDeskTests
{
    private const string Wall = "StoneWall01";
    private const string Chair = "Chair01";
    private const int MostPieces = 5;

    private static readonly IslandShape Shape = new(Side: 12_800f, Height: 12_800f, Depth: 1_600f);

    private static readonly PieceCatalogue Catalogue = new([
        new PieceEntry(Wall, "/Game/Forms/worldobjects/static/StoneWall01.StoneWall01"),
        new PieceEntry(Chair, "/Game/Forms/worldobjects/furniture/Chair01.Chair01"),
    ]);

    private long _lastId;

    private readonly Island _island = new(id: 1, owner: Guid.NewGuid(), pieces: []);

    private BuildDesk Desk => new(Catalogue, Shape, MostPieces, () => ++_lastId);

    private static PieceSpot At(float x, float y = 0f, float z = 0f, float yaw = 0f, float scale = 1f) =>
        new(new Vector3(x, y, z), new Vector3(0f, yaw, 0f), scale);

    private static float[] Numbers(params PieceSpot[] spots) => PieceWire.Write(spots);

    [Fact]
    public void A_piece_placed_stands_on_the_island_under_a_new_id()
    {
        var refusal = Desk.TryPlace(_island, [Wall], Numbers(At(100f)), out var change);

        Assert.Equal(BuildRefusal.None, refusal);
        var placed = Assert.Single(change.Placed);
        Assert.Equal(1, placed.Id);
        Assert.True(_island.TryFind(placed.Id, out var standing));
        Assert.Equal(At(100f), standing.Spot);
    }

    [Fact]
    public void A_key_in_another_letter_case_is_stored_as_the_catalogue_writes_it()
    {
        Desk.TryPlace(_island, ["stonewall01"], Numbers(At(0f)), out var change);

        Assert.Equal(Wall, Assert.Single(change.Placed).Key);
    }

    [Fact]
    public void A_piece_the_catalogue_does_not_list_is_refused_and_nothing_is_placed()
    {
        var refusal = Desk.TryPlace(_island, [Wall, "NoSuchThing"], Numbers(At(0f), At(100f)), out var change);

        Assert.Equal(BuildRefusal.UnknownPiece, refusal);
        Assert.Empty(change.Edits);
        Assert.Equal(0, _island.Count);
    }

    [Fact]
    public void A_piece_outside_the_island_is_refused()
    {
        var beyond = Shape.HalfSide + IslandShape.Overhang + 1f;

        Assert.Equal(BuildRefusal.OutsideIsland, Desk.TryPlace(_island, [Wall], Numbers(At(beyond)), out _));
        Assert.Equal(BuildRefusal.OutsideIsland, Desk.TryPlace(_island, [Wall], Numbers(At(0f, z: Shape.Height + 1f)), out _));
        Assert.Equal(BuildRefusal.OutsideIsland, Desk.TryPlace(_island, [Wall], Numbers(At(0f, z: -Shape.Depth - 1f)), out _));
        Assert.Equal(0, _island.Count);
    }

    [Theory]
    [InlineData(float.NaN, 1f)]
    [InlineData(float.PositiveInfinity, 1f)]
    [InlineData(0f, 0f)]
    [InlineData(0f, PieceSpot.MostScale + 0.5f)]
    [InlineData(0f, -1f)]
    public void A_spot_that_is_no_number_or_a_scale_out_of_range_is_refused(float x, float scale)
    {
        Assert.Equal(BuildRefusal.Malformed, Desk.TryPlace(_island, [Wall], Numbers(At(x, scale: scale)), out _));
    }

    [Fact]
    public void Numbers_that_are_not_as_many_as_a_piece_takes_are_refused()
    {
        Assert.Equal(BuildRefusal.Malformed, Desk.TryPlace(_island, [Wall, Chair], Numbers(At(0f)), out _));
        Assert.Equal(BuildRefusal.Malformed, Desk.TryPlace(_island, [], [], out _));
    }

    [Fact]
    public void An_island_takes_no_more_pieces_than_it_may_hold()
    {
        var keys = Enumerable.Repeat(Wall, MostPieces).ToArray();
        var spots = Enumerable.Range(0, MostPieces).Select(index => At(index * 100f)).ToArray();
        Assert.Equal(BuildRefusal.None, Desk.TryPlace(_island, keys, Numbers(spots), out _));

        Assert.Equal(BuildRefusal.IslandFull, Desk.TryPlace(_island, [Chair], Numbers(At(0f)), out _));
        Assert.Equal(MostPieces, _island.Count);
    }

    [Fact]
    public void More_pieces_than_a_message_carries_are_refused()
    {
        var count = PieceWire.MostPerMessage + 1;
        var roomy = new BuildDesk(Catalogue, Shape, count * 2, () => ++_lastId);

        var refusal = roomy.TryPlace(_island, Enumerable.Repeat(Wall, count).ToArray(), Numbers(Enumerable.Repeat(At(0f), count).ToArray()), out _);

        Assert.Equal(BuildRefusal.TooMany, refusal);
    }

    [Fact]
    public void A_move_keeps_the_piece_and_its_key_and_changes_how_it_stands()
    {
        Desk.TryPlace(_island, [Wall], Numbers(At(0f)), out var placed);
        var id = placed.Placed.Single().Id;

        var refusal = Desk.TryMove(_island, [id], Numbers(At(300f, yaw: 450f, scale: 2f)), out var change);

        Assert.Equal(BuildRefusal.None, refusal);
        var edit = Assert.Single(change.Edits);
        Assert.Equal(At(0f), edit.Before!.Value.Spot);
        // An angle is kept within one turn
        Assert.Equal(At(300f, yaw: 90f, scale: 2f), edit.After!.Value.Spot);
        Assert.Equal(Wall, edit.After.Value.Key);
        Assert.Equal(1, _island.Count);
    }

    [Fact]
    public void A_move_of_a_piece_that_is_not_there_moves_none_of_the_pieces_asked()
    {
        Desk.TryPlace(_island, [Wall], Numbers(At(0f)), out var placed);
        var id = placed.Placed.Single().Id;

        var refusal = Desk.TryMove(_island, [id, 999], Numbers(At(500f), At(600f)), out _);

        Assert.Equal(BuildRefusal.NoSuchPiece, refusal);
        _island.TryFind(id, out var standing);
        Assert.Equal(At(0f), standing.Spot);
    }

    [Fact]
    public void A_move_to_where_the_piece_stands_changes_nothing()
    {
        Desk.TryPlace(_island, [Wall], Numbers(At(0f)), out var placed);

        Assert.Equal(BuildRefusal.None, Desk.TryMove(_island, [placed.Placed.Single().Id], Numbers(At(0f)), out var change));
        Assert.Empty(change.Edits);
    }

    [Fact]
    public void A_removed_piece_is_gone_and_the_change_remembers_it()
    {
        Desk.TryPlace(_island, [Wall, Chair], Numbers(At(0f), At(100f)), out var placed);
        var chair = placed.Placed.Single(piece => piece.Key == Chair);

        Assert.Equal(BuildRefusal.None, Desk.TryRemove(_island, [chair.Id], out var change));

        Assert.Equal([chair.Id], change.Removed);
        Assert.Equal(chair, Assert.Single(change.Edits).Before);
        Assert.False(_island.TryFind(chair.Id, out _));
        Assert.Equal(1, _island.Count);
    }

    [Fact]
    public void The_same_piece_twice_in_one_change_is_refused()
    {
        Desk.TryPlace(_island, [Wall], Numbers(At(0f)), out var placed);
        var id = placed.Placed.Single().Id;

        Assert.Equal(BuildRefusal.Malformed, Desk.TryRemove(_island, [id, id], out _));
        Assert.Equal(BuildRefusal.Malformed, Desk.TryMove(_island, [id, id], Numbers(At(1f), At(2f)), out _));
        Assert.Equal(1, _island.Count);
    }

    [Fact]
    public void Taking_a_placement_back_removes_the_piece_and_making_it_again_stands_it_under_the_same_id()
    {
        Desk.TryPlace(_island, [Wall], Numbers(At(0f)), out var placed);
        var piece = placed.Placed.Single();

        Assert.Equal(BuildRefusal.None, Desk.TryReplay(_island, placed, reversed: true, out var undone));
        Assert.Equal([piece.Id], undone.Removed);
        Assert.Equal(0, _island.Count);

        Assert.Equal(BuildRefusal.None, Desk.TryReplay(_island, placed, reversed: false, out var redone));
        Assert.Equal(piece, Assert.Single(redone.Placed));
        Assert.True(_island.TryFind(piece.Id, out _));
    }

    [Fact]
    public void Taking_a_move_back_puts_the_piece_where_it_stood()
    {
        Desk.TryPlace(_island, [Wall], Numbers(At(0f)), out var placed);
        var id = placed.Placed.Single().Id;
        Desk.TryMove(_island, [id], Numbers(At(700f)), out var moved);

        Assert.Equal(BuildRefusal.None, Desk.TryReplay(_island, moved, reversed: true, out _));

        _island.TryFind(id, out var standing);
        Assert.Equal(At(0f), standing.Spot);
    }

    [Fact]
    public void Taking_back_a_change_whose_pieces_are_all_gone_does_nothing()
    {
        Desk.TryPlace(_island, [Wall], Numbers(At(0f)), out var placed);
        Desk.TryRemove(_island, [placed.Placed.Single().Id], out _);

        Assert.Equal(BuildRefusal.NothingToUndo, Desk.TryReplay(_island, placed, reversed: true, out var change));
        Assert.Empty(change.Edits);
    }

    [Fact]
    public void Taking_a_removal_back_leaves_out_what_no_longer_fits_the_island()
    {
        var keys = Enumerable.Repeat(Wall, MostPieces).ToArray();
        Desk.TryPlace(_island, keys, Numbers(Enumerable.Range(0, MostPieces).Select(index => At(index * 100f)).ToArray()), out var placed);
        var ids = placed.Placed.Select(piece => piece.Id).ToArray();
        Desk.TryRemove(_island, ids[..2], out var removed);
        // Someone fills one of the two places freed
        Desk.TryPlace(_island, [Chair], Numbers(At(0f)), out _);

        Assert.Equal(BuildRefusal.None, Desk.TryReplay(_island, removed, reversed: true, out var undone));

        Assert.Single(undone.Placed);
        Assert.Equal(MostPieces, _island.Count);
    }

    [Fact]
    public void An_array_the_game_sent_empty_or_not_at_all_is_malformed_and_changes_nothing()
    {
        Desk.TryPlace(_island, [Wall], Numbers(At(0f)), out _);

        Assert.Equal(BuildRefusal.Malformed, Desk.TryPlace(_island, null, null, out _));
        Assert.Equal(BuildRefusal.Malformed, Desk.TryPlace(_island, [Wall], null, out _));
        Assert.Equal(BuildRefusal.Malformed, Desk.TryMove(_island, null, Numbers(At(5f)), out _));
        Assert.Equal(BuildRefusal.Malformed, Desk.TryMove(_island, [1], null, out _));
        Assert.Equal(BuildRefusal.Malformed, Desk.TryRemove(_island, null, out _));
        Assert.Equal(BuildRefusal.UnknownPiece, Desk.TryPlace(_island, [null!], Numbers(At(0f)), out _));
        Assert.Equal(1, _island.Count);
    }

    [Fact]
    public void More_pieces_than_a_message_carries_are_too_many_before_anything_of_them_is_read()
    {
        var many = Enumerable.Range(1, PieceWire.MostPerMessage + 1).Select(id => (long)id).ToArray();

        // The numbers do not even match the count: the count is judged first.
        Assert.Equal(BuildRefusal.TooMany, Desk.TryMove(_island, many, [], out _));
        Assert.Equal(BuildRefusal.TooMany, Desk.TryRemove(_island, many, out _));
        Assert.Equal(BuildRefusal.TooMany, Desk.TryPlace(_island, [.. many.Select(_ => Wall)], [], out _));
    }

    [Fact]
    public void Taking_a_move_back_leaves_alone_a_piece_someone_moved_since()
    {
        Desk.TryPlace(_island, [Wall, Wall], Numbers(At(0f), At(100f)), out var placed);
        var ids = placed.Placed.Select(piece => piece.Id).ToArray();
        Desk.TryMove(_island, ids, Numbers(At(700f), At(800f)), out var moved);
        // Another builder moves the second piece on
        Desk.TryMove(_island, [ids[1]], Numbers(At(900f)), out _);

        Assert.Equal(BuildRefusal.None, Desk.TryReplay(_island, moved, reversed: true, out var undone));

        Assert.Equal([ids[0]], undone.Moved.Select(piece => piece.Id));
        _island.TryFind(ids[1], out var theirs);
        Assert.Equal(At(900f), theirs.Spot);
    }

    [Fact]
    public void A_piece_keeps_whether_it_is_walked_through()
    {
        Desk.TryPlace(_island, [Wall], Numbers(At(0f) with { Collides = false }), out var placed);

        Assert.False(placed.Placed.Single().Spot.Collides);
    }


    // -- the game's own world -------------------------------------------------------------------------------------------

    private const long Rock = 0x000250A2;
    private const long Ruin = 0x00028F66;

    // Where the builder's game says the line through the screen hit: inside the island's room, or past its edge.
    private static readonly float[] Inside = [300f, -200f, 50f];
    private static readonly float[] Outside = [Shape.HalfSide + IslandShape.Overhang + 1f, 0f, 0f];

    [Fact]
    public void A_reference_cleared_is_one_the_island_stands_without_at_its_location()
    {
        _island.Location = "kvatch";

        Assert.Equal(BuildRefusal.None, Desk.TryClear(_island, Rock, Inside, out var change));

        Assert.Equal([new ClearEdit("kvatch", (uint)Rock, Cleared: true)], change.Clears);
        Assert.Empty(change.Edits);
        Assert.False(change.IsEmpty);
        Assert.Equal([(uint)Rock], _island.Cleared);
    }

    [Fact]
    public void What_is_no_reference_of_the_games_files_or_was_hit_outside_the_island_is_refused()
    {
        Assert.Equal(BuildRefusal.NotOfTheWorld, Desk.TryClear(_island, 0, Inside, out _));
        Assert.Equal(BuildRefusal.NotOfTheWorld, Desk.TryClear(_island, 0xFF000010, Inside, out _));
        Assert.Equal(BuildRefusal.NotOfTheWorld, Desk.TryClear(_island, -1, Inside, out _));
        Assert.Equal(BuildRefusal.OutsideIsland, Desk.TryClear(_island, Rock, Outside, out _));
        Assert.Equal(BuildRefusal.Malformed, Desk.TryClear(_island, Rock, null, out _));
        Assert.Equal(BuildRefusal.Malformed, Desk.TryClear(_island, Rock, [1f, 2f], out _));
        Assert.Equal(BuildRefusal.Malformed, Desk.TryClear(_island, Rock, [1f, float.NaN, 3f], out var change));
        Assert.True(change.IsEmpty);
        Assert.Empty(_island.Cleared);
    }

    // No undo may bring back what the location itself took: the gate at Kvatch is gone for every island there.
    [Fact]
    public void A_reference_the_island_stands_without_already_changes_nothing()
    {
        _island.Location = "kvatch";
        Desk.TryClear(_island, Rock, Inside, out _);

        Assert.Equal(BuildRefusal.None, Desk.TryClear(_island, Rock, Inside, out var again));
        Assert.True(again.IsEmpty);
        Assert.Equal(BuildRefusal.None, Desk.TryClear(_island, 0x0001E8A3, Inside, out var gate));
        Assert.True(gate.IsEmpty);
        Assert.Equal([(uint)Rock], _island.Cleared);
    }

    [Fact]
    public void An_island_stands_without_no_more_references_than_it_may_at_one_location()
    {
        for (var index = 0; index < WorldRefs.MostCleared; index++)
            Assert.Equal(BuildRefusal.None, Desk.TryClear(_island, 0x1000 + index, Inside, out _));

        Assert.Equal(BuildRefusal.ClearedFull, Desk.TryClear(_island, Rock, Inside, out var change));
        Assert.True(change.IsEmpty);

        // The limit is each location's own
        _island.Location = "kvatch";
        Assert.Equal(BuildRefusal.None, Desk.TryClear(_island, Rock, Inside, out _));
    }

    [Fact]
    public void Taking_a_clearing_back_brings_the_reference_back_and_making_it_again_clears_it()
    {
        Desk.TryClear(_island, Rock, Inside, out var cleared);

        Assert.Equal(BuildRefusal.None, Desk.TryReplay(_island, cleared, reversed: true, out var undone));
        Assert.Equal([new ClearEdit("", (uint)Rock, Cleared: false)], undone.Clears);
        Assert.Empty(_island.Cleared);

        Assert.Equal(BuildRefusal.None, Desk.TryReplay(_island, undone.Reverse(), reversed: false, out var redone));
        Assert.Equal([new ClearEdit("", (uint)Rock, Cleared: true)], redone.Clears);
        Assert.Equal([(uint)Rock], _island.Cleared);

        // Brought back by someone else meanwhile, there is nothing left of it to take back
        Desk.TryRestoreAll(_island, out _);
        Assert.Equal(BuildRefusal.NothingToUndo, Desk.TryReplay(_island, cleared, reversed: true, out _));
    }

    // A reference of one place means nothing at another: what was cleared stays that place's, and the island stands
    // without it again when it is back there.
    [Fact]
    public void A_clearing_is_kept_for_the_location_it_was_made_at_and_is_not_taken_back_from_another()
    {
        _island.Location = "kvatch";
        Desk.TryClear(_island, Rock, Inside, out var cleared);

        _island.Location = "bruma";
        Assert.Empty(_island.Cleared);
        Assert.Equal(BuildRefusal.NothingToUndo, Desk.TryReplay(_island, cleared, reversed: true, out _));
        Assert.Equal(BuildRefusal.NothingToUndo, Desk.TryRestoreAll(_island, out _));

        _island.Location = "kvatch";
        Assert.Equal([(uint)Rock], _island.Cleared);
    }

    [Fact]
    public void Everything_cleared_at_the_location_comes_back_as_one_change_that_can_be_taken_back()
    {
        Desk.TryClear(_island, Rock, Inside, out _);
        Desk.TryClear(_island, Ruin, Inside, out _);

        Assert.Equal(BuildRefusal.None, Desk.TryRestoreAll(_island, out var restored));

        Assert.Equal(2, restored.Clears.Count);
        Assert.All(restored.Clears, clear => Assert.False(clear.Cleared));
        Assert.Empty(_island.Cleared);
        Assert.Equal(BuildRefusal.NothingToUndo, Desk.TryRestoreAll(_island, out _));

        Assert.Equal(BuildRefusal.None, Desk.TryReplay(_island, restored, reversed: true, out _));
        Assert.Equal([(uint)Rock, (uint)Ruin], _island.Cleared.Order());
    }
}
