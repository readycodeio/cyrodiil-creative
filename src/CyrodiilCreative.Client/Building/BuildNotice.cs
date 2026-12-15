namespace CyrodiilCreative.Client.Building;

// The codes of the page's short lines that are not a refusal of the server's (BuildRefusal).
internal static class BuildNotice
{
    // The island is in the open world and the character is somewhere the server cannot move it from.
    public const string OutOfReach = "OutOfReach";

    // A piece let fall has nothing under it to land on.
    public const string NothingUnder = "NothingUnder";

    // A piece let fall stands in something already, so it cannot fall.
    public const string InTheWay = "InTheWay";

    // The server has not named the piece yet, a moment after it was stood: it cannot be taken up for the fall.
    public const string NotYet = "NotYet";

    // The island still rises in this game after a load: building waits until every piece stands.
    public const string IslandRising = "IslandRising";

    // The server kept a group the builder saved: where to find it.
    public const string GroupSaved = "GroupSaved";

    // The builder took a saved group whose pieces the catalogue has all dropped since: there is nothing to hold.
    public const string GroupEmpty = "GroupEmpty";

    // A co-builder may build on the island now: its owner is on it. Said with the owner's name.
    public const string MayBuildHere = "MayBuildHere";

    // A co-builder's building waits: the owner left the island, or is not on it as they come. Said with the owner's name.
    public const string OwnerLeft = "OwnerLeft";

    public const string OwnerAway = "OwnerAway";

    // The owner no longer lets the player build on the island. Said with the owner's name.
    public const string NoLongerBuilding = "NoLongerBuilding";

    // The owner took every piece off the island: how they come back.
    public const string IslandCleared = "IslandCleared";

    // The builder cleared a reference of the game's own world, the first time since the game started: how it comes back.
    public const string WorldCleared = "WorldCleared";
}
