namespace CyrodiilCreative.Common.Building;

// Why the server did not make a change a builder asked for. Sent by name.
public enum BuildRefusal
{
    None = 0,

    // The player has no island to build on here, or it is another's.
    NotYours = 1,

    // A piece the catalogue does not list.
    UnknownPiece = 2,

    // A number that is none, a scale out of range, or a message that does not add up.
    Malformed = 3,

    // A piece's origin would stand outside the island.
    OutsideIsland = 4,

    // The island holds as many pieces as it may.
    IslandFull = 5,

    // A piece that is not on the island, or no longer.
    NoSuchPiece = 6,

    // More pieces in one change than a message carries.
    TooMany = 7,

    // Nothing to take back, or to do again.
    NothingToUndo = 8,

    // Walking was asked before the island's ground stood in the player's game.
    NoGroundYet = 9,

    // More changes in a while than the server takes from one game.
    TooFast = 10,
}
