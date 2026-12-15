namespace CyrodiilCreative.Common.Building;

// Why the server did not make a change a builder asked for. Sent by name.
public enum BuildRefusal
{
    None = 0,

    // The player may not make that change on the island they are on: it is another's they do not build on, they build on
    // it as a co-builder and its owner is away, or it is a setting of the owner's alone (the weather, backups, access).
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

    // The account's favourites hold as many pieces as they may (PieceLists).
    FavouritesFull = 11,

    // An island with no pieces is not saved as a backup.
    NothingToSave = 12,

    // A backup slot with nothing saved in it.
    NoSuchBackup = 13,

    // The island's backups have not been read from the store yet, or could not be.
    BackupsUnread = 14,

    // A backup was brought back on the island a moment ago, or a slot of it saved, or a group saved, or the player
    // visited an island or went home a moment ago (two at once, then one in five seconds), or most of the island was
    // removed or brought back twice in a few seconds (IslandSession.WholeChanges).
    TooSoon = 15,

    // The account keeps as many saved groups as it may (GroupWire.MostGroups).
    GroupsFull = 16,

    // A saved group the account does not have, or no longer.
    NoSuchGroup = 17,

    // The account's saved groups have not been read from the store yet, or could not be.
    GroupsUnread = 18,

    // Arrivals were to stand where the owner's character is not on or over the island, or where the server cannot see
    // it.
    ArrivalOutside = 19,

    // The island keeps as many accounts barred as it may (AccessWire.MostBars).
    BarsFull = 20,

    // The player to send home or bar is not on the owner's island, or no longer.
    NotOnIsland = 21,

    // The island to visit does not let the player on: it is private, by invitation and they were not asked or its owner
    // is away, or it bars them.
    IslandClosed = 22,

    // The island to visit has as many on it as it takes (VisitWire.MostOnIsland).
    IslandCrowded = 23,

    // The island to visit was never made: its owner never played.
    NoSuchIsland = 24,

    // The island to go to could not be read from the store in time: the player stays where they are.
    IslandUnread = 25,

    // The list of islands to visit could not be read from the store.
    IslandsUnread = 26,

    // Nobody is invited onto a private island.
    IslandPrivate = 27,

    // The player to invite is not connected, or no longer.
    NotOnline = 28,

    // The island keeps as many co-builders as it may (VisitWire.MostCoBuilders).
    CoBuildersFull = 29,

    // The player is on their way to another island (a visit, the way home, sent home), or with their island to another
    // location: the server has them there already, and their game still shows the island they leave until it has
    // loaded. A change of pieces asked meanwhile, in an island's own measures, would land on the island they go to.
    OnTheWay = 30,

    // What was to be cleared is no reference of the game's files (WorldRefs): the ground, a tree, a person, or a thing
    // a game made as it ran.
    NotOfTheWorld = 31,

    // The island stands without as many references of the game's world as it may at its location
    // (WorldRefs.MostCleared).
    ClearedFull = 32,

    // Pieces stand outside the size the island was to have (IslandSizes): they are never taken away for it.
    PiecesOutside = 33,

    // Pieces of the backup to bring back stood where the island, smaller since, has no room now.
    BackupOutside = 34,

    // What the undo or the redo would stand again has no room on the island, made smaller since. The change is kept: it
    // can be taken back once the island is larger.
    NoRoomForUndo = 35,
}
