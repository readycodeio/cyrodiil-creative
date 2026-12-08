using Microsoft.Extensions.Logging;
using ReadyM.Api.Idents;
using ReadyM.SDK.Attributes;
using ReadyM.SDK.Server.Dimensions;

namespace CyrodiilCreative.Server.Islands;

// What putting a player in an island's world came to.
internal enum WorldEntry
{
    // The player was in it already.
    AlreadyIn,

    // The player is in it from their game's next join of an area. One who stands in an area has their game reloaded by
    // the platform, into the island's world.
    Moved,

    // The platform refused, and the player is in the world they were in.
    Refused,
}

// The world of its own each island in use stands in: a dimension of the platform's over every area, so the islands
// stand in one place and nobody meets another island's players or what they did to the game's world. It is made as the
// island's first visitor comes, and the platform deletes it once nobody is in it. It is not saved: what an island
// holds is in the mode's own store. It is not seeded either: seeded, each island's world would hold every actor of
// the game's world over again, made on the server's one thread as a visitor comes and run by that visitor's game.
[Service]
internal sealed partial class IslandWorlds(IDimensions dimensions, ILogger logger)
{
    // Called with a player about to be put in an island's world, before the platform is asked: the platform reloads
    // the player's game for the world, and what says where that load starts (IslandHost.StartAt) has to be said first.
    public Action<PlayerId, IslandSession>? Leaving { get; set; }

    public WorldEntry Enter(PlayerId player, IslandSession session)
    {
        try
        {
            if (session.World is { } world && dimensions.Exists(world))
            {
                if (dimensions.GetPlayerDimension(player) == world)
                    return WorldEntry.AlreadyIn;
                if (TryMove(player, session, world))
                    return WorldEntry.Moved;
            }

            world = dimensions.Create(new DimensionOptions { DeleteWhenEmpty = true, Seed = false });
            try
            {
                Leaving?.Invoke(player, session);
                dimensions.SetPlayerDimension(player, world);
            }
            catch
            {
                // The platform deletes an empty world only after a player has been in it: this one it would keep.
                dimensions.Delete(world);
                throw;
            }

            session.World = world;
            logger.LogInformation("[CyrodiilCreative] Island #{Island} stands in a world of its own, {World}.", session.Island.Id, world);
            return WorldEntry.Moved;
        }
        catch (Exception exception) when (exception is InvalidOperationException or KeyNotFoundException or ArgumentException)
        {
            logger.LogError(exception, "[CyrodiilCreative] {Player} could not be put in the world of island #{Island}.", player, session.Island.Id);
            return WorldEntry.Refused;
        }
    }

    // The island gets a world anew at its next Enter: it moved to another location, and everyone put in the new world
    // has their game reloaded by the platform, there, as for a visit. The world they leave goes once it is empty.
    public void Renew(IslandSession session) => session.World = null;

    private bool TryMove(PlayerId player, IslandSession session, DimensionId world)
    {
        try
        {
            Leaving?.Invoke(player, session);
            dimensions.SetPlayerDimension(player, world);
            return true;
        }
        catch (InvalidOperationException)
        {
            // Being deleted: the island gets a new one.
            return false;
        }
    }
}
