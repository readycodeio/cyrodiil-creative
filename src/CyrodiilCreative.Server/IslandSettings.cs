using System.Numerics;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Players;

namespace CyrodiilCreative.Server;

// Where an island stands in the world, by its location (IslandLocations): the area it is in, its frame there, where
// its arrivals stand in its own measures unless its owner set a spot, the way they look (null: as they came), and
// whether it stands on a slab of its own.
internal readonly record struct IslandSite(string Area, IslandFrame Frame, Vector3 Arrival, float? Yaw, bool HasSlab);

// Where the islands stand and how big one is. Lengths in centimetres, as the server measures the world.
internal sealed class IslandSettings
{
    // The area an island from scratch stands in: an exterior world space, by the platform's name for it.
    public string Area { get; set; } = "L_Tamriel";

    // The middle of the top of the slab of every island from scratch: each island in use stands in a world of its own,
    // so all stand in the one place. The shipped spot is over the Abecean Sea south-west of Anvil, a little above the
    // water.
    public float OriginX { get; set; } = -294_400f;

    public float OriginY { get; set; } = 68_200f;

    public float OriginZ { get; set; } = 250f;

    // The slab's side of an island of the usual size (IslandSizes: the owner picks a share of it), how high over it a
    // piece may stand and how deep under its top.
    public float Side { get; set; } = 12_800f;

    public float Height { get; set; } = 12_800f;

    public float Depth { get; set; } = 1_600f;

    // The most pieces an island holds.
    public int MostPieces { get; set; } = 2_000;

    // How high over the middle of the slab a player arrives, by their feet: a little over it, where a flyer lands
    // (FlightRules.LandingGap), so that they are on their feet from the start and are not seen coming down.
    public float ArrivalHeight { get; set; } = FlightRules.LandingGap;

    public IslandShape Shape => new(Side, Height, Depth);

    public Vector3 Origin => new(OriginX, OriginY, OriginZ);

    // Where an island at this location stands. From scratch, and at a key this build does not know: on its slab at the
    // config's origin, arrivals over the middle of it. Anywhere else: on the land at the location's spot, arrivals a
    // step over it, looking the way the location says. Its middle is the same at every size.
    public IslandSite SiteOf(string location, string size = IslandSizes.Usual)
    {
        var shape = IslandSizes.Of(Shape, size);
        return IslandLocations.TryFind(location, out var place)
            ? new IslandSite(place.Area, new IslandFrame(place.Spot, shape), new Vector3(0f, 0f, IslandLocations.ArrivalLift), place.Yaw, HasSlab: false)
            : new IslandSite(Area, new IslandFrame(Origin, shape), new Vector3(0f, 0f, ArrivalHeight), null, HasSlab: true);
    }

    public void Check()
    {
        if (string.IsNullOrWhiteSpace(Area))
            throw new InvalidOperationException("island.area names no area.");
        if (!(Side > 0f) || !(Height > 0f) || !(Depth >= 0f))
            throw new InvalidOperationException("island.side and island.height must be above 0, and island.depth not below it.");
        if (MostPieces < 1)
            throw new InvalidOperationException("island.mostPieces must be at least 1.");
        if (!(ArrivalHeight > 0f) || ArrivalHeight > Height)
            throw new InvalidOperationException("island.arrivalHeight must be above 0 and no more than island.height.");
        if (new[] { OriginX, OriginY, OriginZ }.Any(number => !float.IsFinite(number)))
            throw new InvalidOperationException("island.originX, originY and originZ must be numbers.");
    }
}
