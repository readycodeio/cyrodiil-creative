using System.Numerics;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Players;

namespace CyrodiilCreative.Server;

// Where the islands stand and how big one is. Lengths in centimetres, as the server measures the world.
internal sealed class IslandSettings
{
    // The area every island stands in: an exterior world space, by the platform's name for it.
    public string Area { get; set; } = "L_Tamriel";

    // The middle of the top of every island's slab: each island in use stands in a world of its own, so all stand in
    // the one place. The shipped spot is over the Abecean Sea south-west of Anvil, a little above the water.
    public float OriginX { get; set; } = -294_400f;

    public float OriginY { get; set; } = 68_200f;

    public float OriginZ { get; set; } = 250f;

    // The slab's side, how high over it a piece may stand and how deep under its top.
    public float Side { get; set; } = 12_800f;

    public float Height { get; set; } = 12_800f;

    public float Depth { get; set; } = 1_600f;

    // The most pieces an island holds.
    public int MostPieces { get; set; } = 2_000;

    // How high over the middle of the slab a player arrives: where a character stands on it (the game keeps a character
    // at its middle), so that they are on their feet from the start and are not seen coming down.
    public float ArrivalHeight { get; set; } = FlightRules.MiddleHeight + FlightRules.LandingGap;

    public IslandShape Shape => new(Side, Height, Depth);

    public Vector3 Origin => new(OriginX, OriginY, OriginZ);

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
