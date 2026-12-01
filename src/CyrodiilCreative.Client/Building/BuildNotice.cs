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
}
