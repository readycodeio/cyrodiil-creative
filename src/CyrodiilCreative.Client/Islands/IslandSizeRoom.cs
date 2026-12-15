namespace CyrodiilCreative.Client.Islands;

// A size the island can have (IslandSizes), by its key: the side it would have, in centimetres, and how many of the
// pieces that stand now would be outside of it, so that the page offers no size the server would refuse.
internal readonly record struct IslandSizeRoom(string Key, float Side, int Outside);
