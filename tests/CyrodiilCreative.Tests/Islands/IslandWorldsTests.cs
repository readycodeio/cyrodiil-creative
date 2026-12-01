using System.Numerics;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Tests.Fakes;
using LiteNetLib.Utils;
using ReadyM.Api.Idents;
using ReadyM.Api.Serialization;

namespace CyrodiilCreative.Tests.Islands;

public sealed class IslandWorldsTests
{
    private static readonly PlayerId Ann = Player(1);

    private static readonly PlayerId Bob = Player(2);

    private readonly FakeDimensions _dimensions = new();

    private readonly ListLogger _logger = new();

    private readonly Room _seven = RoomOf(7);

    private readonly IslandWorlds _worlds;

    public IslandWorldsTests() => _worlds = new IslandWorlds(_dimensions, _logger);

    [Fact]
    public void An_islands_first_visitor_gets_a_world_over_every_area_that_goes_when_empty_and_is_not_saved()
    {
        Assert.Equal(WorldEntry.Moved, _worlds.Enter(Ann, _seven));

        var made = Assert.Single(_dimensions.Created);
        Assert.Null(made.Areas);
        Assert.True(made.DeleteWhenEmpty);
        Assert.False(made.Persistent);
        Assert.True(made.Seed);
        Assert.False(_dimensions.GetPlayerDimension(Ann).IsMain);
    }

    [Fact]
    public void Everyone_on_one_island_is_in_its_one_world_and_another_island_has_another()
    {
        _worlds.Enter(Ann, _seven);
        Assert.Equal(WorldEntry.AlreadyIn, _worlds.Enter(Ann, _seven));
        Assert.Equal(WorldEntry.Moved, _worlds.Enter(Bob, _seven));
        Assert.Single(_dimensions.Created);
        Assert.Equal(_dimensions.GetPlayerDimension(Ann), _dimensions.GetPlayerDimension(Bob));

        _worlds.Enter(Bob, RoomOf(8));
        Assert.Equal(2, _dimensions.Created.Count);
        Assert.NotEqual(_dimensions.GetPlayerDimension(Ann), _dimensions.GetPlayerDimension(Bob));
    }

    [Fact]
    public void An_island_whose_world_the_platform_deleted_gets_a_new_one()
    {
        _worlds.Enter(Ann, _seven);
        var first = _dimensions.GetPlayerDimension(Ann);
        _dimensions.Remove(first);

        Assert.Equal(WorldEntry.Moved, _worlds.Enter(Ann, _seven));
        Assert.Equal(2, _dimensions.Created.Count);
        Assert.NotEqual(first, _dimensions.GetPlayerDimension(Ann));
    }

    [Fact]
    public void An_island_whose_world_is_being_deleted_gets_a_new_one()
    {
        _worlds.Enter(Ann, _seven);
        var first = _dimensions.GetPlayerDimension(Ann);
        _dimensions.StartDeleting(first);

        Assert.Equal(WorldEntry.Moved, _worlds.Enter(Bob, _seven));
        Assert.NotEqual(first, _dimensions.GetPlayerDimension(Bob));
    }

    [Fact]
    public void A_player_the_platform_refuses_stays_where_they_are_and_no_world_is_left_behind()
    {
        _dimensions.Unknown.Add(Ann);

        Assert.Equal(WorldEntry.Refused, _worlds.Enter(Ann, _seven));

        Assert.True(_dimensions.GetPlayerDimension(Ann).IsMain);
        Assert.Null(_seven.World);
        Assert.Single(_dimensions.Deleted);
        Assert.Single(_logger.Errors);
    }

    private static Room RoomOf(long islandId) =>
        new(new Island(islandId, Guid.NewGuid(), []), new IslandFrame(Vector3.Zero, new IslandShape(12_800f, 12_800f, 1_600f)));

    // A player id is the platform's to make: read here as it comes over the wire.
    private static PlayerId Player(ushort number)
    {
        var writer = new NetDataWriter();
        new VarUShort(number).Serialize(writer);
        var id = default(PlayerId);
        id.Deserialize(new NetDataReader(writer));
        return id;
    }
}
