using System.Numerics;
using CyrodiilCreative.Common.Islands;

namespace CyrodiilCreative.Common.Building;

// A reference is one placed thing of the game's own world, as the game's files list it: this rock here, that wall
// there. Each has a ref id that is the same in every game. A builder clears one: it is taken out of their island's
// world, for everyone on the island, until it is brought back (the platform's hidden references). What the island
// stands without is kept for the location it stood at then: a reference of one place means nothing at another.
// What both halves hold a clearing to: a game asks these before it asks the server, and the server asks them again.
public static class WorldRefs
{
    // The most references an island stands without at one location. Far under what the platform hides in one world
    // (4096), which what the location itself stands without (IslandLocations.Without) counts toward too.
    public const int MostCleared = 1_000;

    // From here up an id is one a game made as it ran: it names another thing in every game, and nothing in the
    // game's files.
    private const uint FirstRunTimeId = 0xFF000000;

    // Whether the number is a ref id of the game's files: not 0, which names nothing, and not one made at run time.
    public static bool IsOfTheGamesFiles(long refId) => refId > 0 && refId < FirstRunTimeId;

    // The reference a builder's aim is on, for the hold that clears it: the line through the screen hit the game's own
    // world there (not a piece, not a person, not the open air), what it hit is a reference of the game's files (the
    // terrain, a tree and a bush are none, and have no ref id), and it hit it inside the island's room. Null for
    // anything else. At: where the line hit, in the island's own measures.
    public static uint? FindAimed(bool hitWorld, uint refId, Vector3 at, IslandShape shape) =>
        hitWorld && IsOfTheGamesFiles(refId) && shape.Contains(at) ? refId : null;
}
