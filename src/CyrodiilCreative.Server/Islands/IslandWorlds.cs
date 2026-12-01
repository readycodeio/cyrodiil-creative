using Microsoft.Extensions.Logging;
using ReadyM.Api.Idents;
using ReadyM.SDK.Attributes;
using ReadyM.SDK.Server.Dimensions;

namespace CyrodiilCreative.Server.Islands;

// The world of its own each island in use stands in: a dimension of the platform's over every area, so the islands
// stand in one place and nobody meets another island's players or what they did to the game's world. It is made as the
// island's first visitor comes, and the platform deletes it once nobody is in it. It is not saved: what an island
// holds is in the mode's own store, and the rest of such a world starts as the game's does.
[Service]
internal sealed partial class IslandWorlds(IDimensions dimensions, ILogger logger)
{
    // The player in the island's world: from their game's next join of an area, or, standing in one, after the reload
    // the platform asks their game for. False when the platform refused, and the player stays in the world they are in.
    public bool TryEnter(PlayerId player, Room room)
    {
        try
        {
            if (room.World is { } world && dimensions.Exists(world) && TryMove(player, world))
                return true;

            world = dimensions.Create(new DimensionOptions { DeleteWhenEmpty = true });
            room.World = world;
            dimensions.SetPlayerDimension(player, world);
            logger.LogInformation("[CyrodiilCreative] Island #{Island} stands in a world of its own, {World}.", room.Island.Id, world);
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or KeyNotFoundException or ArgumentException)
        {
            logger.LogWarning(exception, "[CyrodiilCreative] {Player} could not be put in the world of island #{Island}.", player, room.Island.Id);
            return false;
        }
    }

    private bool TryMove(PlayerId player, DimensionId world)
    {
        try
        {
            dimensions.SetPlayerDimension(player, world);
            return true;
        }
        catch (InvalidOperationException)
        {
            // Being deleted, its last visitor having just left: the island gets a new one.
            return false;
        }
    }
}
