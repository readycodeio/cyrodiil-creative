namespace CyrodiilCreative.Server.Islands;

// What to do with a character on its way to the island, after a look at where it is.
internal enum ArrivalStep
{
    // Nothing yet: it is looked at again.
    Wait,

    // It is on the island, and stays.
    Arrived,

    // It is not on the island: it is put there, and looked at again.
    Move,

    // It was put there as often as is tried, and is not there.
    GaveUp,

    // Its player took it off the island by the game's own travel: it stays where it is.
    Away,
}

// A character on its way to its island. The server puts it there and looks again some moments later, since the game
// does not always take the move, and puts it there again when it did not. One look that finds it there is not enough:
// right after the server wrote the position, or after a load, what the server reads can be a place the game never had.
// It has arrived once two looks in a row find it on the island. A character that comes from another island's world is
// put where arrivals stand at the first look whatever it finds: islands at one location stand in the same place, so
// where it stood on the other island is on this one too.
//
// A load on an island the character had arrived on already is its player's own doing (mayStayAway): the game's map took
// them somewhere, or near enough for it to be the island still. Found off the island by two looks in a row, it stays
// there, also where the look before them still read the place it left. One found there by a single look and on the
// island by the next was read wrong the first time, and nothing held it over ground that may not stand yet: it is put
// where arrivals stand, and from then on is an arrival as any other.
internal sealed class Arrival(bool moveFirst = false, bool mayStayAway = false)
{
    public const float LookAgainSeconds = 0.75f;

    public const int MostMoves = 6;

    public const int SightingsNeeded = 2;

    private int _moves;

    private int _sightings;

    private int _awaySightings;

    // No look was taken yet.
    public bool IsNew { get; private set; } = true;

    // The character is to be held in the air until its game finds the island's ground: from the first look on, but for
    // one that may be staying away, whom nothing holds until a look finds it on the island.
    public bool IsHeld { get; private set; }

    // When the character is looked at next, by the server's clock.
    public float LookAgainAt { get; private set; }

    public ArrivalStep Look(bool onIsland, float now)
    {
        var first = IsNew;
        IsNew = false;
        LookAgainAt = now + LookAgainSeconds;
        if (mayStayAway && !onIsland && _moves == 0)
        {
            _sightings = 0;
            return ++_awaySightings >= SightingsNeeded ? ArrivalStep.Away : ArrivalStep.Wait;
        }

        IsHeld = true;
        var misread = _awaySightings > 0;
        _awaySightings = 0;
        if (onIsland && !(first && moveFirst) && !misread)
            return ++_sightings >= SightingsNeeded ? ArrivalStep.Arrived : ArrivalStep.Wait;

        _sightings = 0;
        if (_moves >= MostMoves)
            return ArrivalStep.GaveUp;

        _moves++;
        return ArrivalStep.Move;
    }
}
