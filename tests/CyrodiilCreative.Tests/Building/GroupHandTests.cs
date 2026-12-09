using System.Numerics;
using CyrodiilCreative.Client.Building;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Tests.Fakes;

namespace CyrodiilCreative.Tests.Building;

public sealed class GroupHandTests
{
    private const string WallAsset = "/Game/Forms/worldobjects/static/StoneWall01.StoneWall01";

    private const string LampAsset = "/Game/Forms/worldobjects/light/CathedralCryptLight01Grey128.CathedralCryptLight01Grey128";

    private const string FireAsset = "/Game/Effects/Fire/NS_Campfire.NS_Campfire";

    private static readonly PieceCatalogue Catalogue = new([
        new PieceEntry("StoneWall01", WallAsset),
        new PieceEntry("CathedralCryptLight01Grey128", LampAsset),
        new PieceEntry("fire.campfire", FireAsset, Collides: false, Light: new PieceLight(255, 150, 60, 800f)),
    ]);

    private static readonly IslandFrame Frame = new(new Vector3(-294_400f, 68_200f, 250f), new IslandShape(12_800f, 12_800f, 1_600f));

    private readonly FakeLocalProps _props = new();

    private readonly GroupHand _hand;

    public GroupHandTests() => _hand = new GroupHand(_props, Catalogue);

    private static HeldGroup Group(params string[] keys) =>
        new(7, "Gatehouse bay", keys, [.. keys.Select((_, index) => new PieceSpot(new Vector3(index * 100f, 0f, 0f), Vector3.Zero, 1f))], new Vector3(300f, 50f, 200f));

    private void Show(Vector3 at, bool fits = true)
    {
        _hand.StandAt(at);
        _hand.Show(Frame, fits);
    }

    [Fact]
    public void A_group_in_hand_shows_every_piece_where_it_stands_without_collision_and_a_box_round_it()
    {
        var group = Group("StoneWall01", "CathedralCryptLight01Grey128", "fire.campfire");
        _hand.Take(group);
        Assert.Empty(_hand.Spots);

        Show(new Vector3(1_000f, 0f, 0f));

        Assert.Equal([WallAsset, LampAsset, FireAsset], _props.Standing.Values.Select(prop => prop.Asset));
        Assert.Equal([1_000f, 1_100f, 1_200f], _props.Standing.Values.Select(prop => Frame.ToLocal(prop.Position).X));
        Assert.All(_props.Collides.Values, Assert.False);
        Assert.Single(_props.Boxes);
        Assert.Equal(GroupStamp.Stand(group.Spots, new Vector3(1_000f, 0f, 0f), 0f), _hand.Spots);
    }

    // Each mesh moved is two calls into the engine: the group's meshes and its box move only when the group moves by
    // more than a hair or turns, and its spots are written over, not made anew.
    [Fact]
    public void The_meshes_and_the_box_move_only_when_the_group_does_and_are_never_made_twice()
    {
        var group = Group("StoneWall01", "StoneWall01");
        _hand.Take(group);
        Show(new Vector3(1_000f, 0f, 0f));
        var placed = _props.Placements;
        var moved = _props.Moves;
        var spots = _hand.Spots;

        Show(new Vector3(1_000f, 0f, 0f));
        Assert.False(_hand.StandAt(new Vector3(1_000f + GroupHand.StillWithin * 0.9f, 0f, 0f)));
        _hand.Show(Frame, fits: true);
        Assert.Equal(moved, _props.Moves);

        _hand.Turn(90f);
        Show(new Vector3(1_000f, 0f, 0f));
        Assert.Equal(moved + 3, _props.Moves);

        Show(new Vector3(1_200f, 0f, 0f));
        Assert.Equal(moved + 6, _props.Moves);
        Assert.Equal(placed, _props.Placements);
        Assert.Equal([1_200f, 1_200f], _props.Standing.Values.Select(prop => MathF.Round(Frame.ToLocal(prop.Position).X)));
        Assert.Same(spots, _hand.Spots);
        Assert.Equal(GroupStamp.Stand(group.Spots, new Vector3(1_200f, 0f, 0f), 90f), _hand.Spots);
    }

    [Fact]
    public void A_group_of_more_than_thirty_pieces_leaves_its_lights_and_fires_out_of_the_hand()
    {
        var group = Group([.. Enumerable.Repeat("StoneWall01", 29), "CathedralCryptLight01Grey128", "fire.campfire"]);
        _hand.Take(group);

        Show(Vector3.Zero);

        Assert.Equal(29, _props.Standing.Count);
        Assert.All(_props.Standing.Values, prop => Assert.Equal(WallAsset, prop.Asset));
    }

    [Fact]
    public void A_group_that_may_not_stand_gets_a_box_of_the_other_colour_and_one_let_go_leaves_nothing()
    {
        _hand.Take(Group("StoneWall01", "StoneWall01"));
        Show(Vector3.Zero, fits: true);
        var fitting = Assert.Single(_props.Boxes.Values).Box;

        Show(Vector3.Zero, fits: false);
        Assert.NotEqual(fitting, Assert.Single(_props.Boxes.Values).Box);

        _hand.LetGo();
        Assert.Empty(_props.Standing);
        Assert.Empty(_props.Boxes);
        Assert.Null(_hand.Group);
        Assert.Empty(_hand.Spots);
    }
}
