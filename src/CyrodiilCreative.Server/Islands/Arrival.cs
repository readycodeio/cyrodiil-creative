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
}

// A character on its way to its island. The server puts it there and looks again some moments later, since the game
// does not always take the move, and puts it there again when it did not. One look that finds it there is not enough:
// right after the server wrote the position, or after a load, what the server reads can be a place the game never had.
// It has arrived once two looks in a row find it on the island.
internal sealed class Arrival
{
    public const float LookAgainSeconds = 0.75f;

    public const int MostMoves = 6;

    public const int SightingsNeeded = 2;

    private int _moves;

    private int _sightings;

    // No look was taken yet.
    public bool IsNew { get; private set; } = true;

    // When the character is looked at next, by the server's clock.
    public float LookAgainAt { get; private set; }

    public ArrivalStep Look(bool onIsland, float now)
    {
        IsNew = false;
        LookAgainAt = now + LookAgainSeconds;
        if (onIsland)
            return ++_sightings >= SightingsNeeded ? ArrivalStep.Arrived : ArrivalStep.Wait;

        _sightings = 0;
        if (_moves >= MostMoves)
            return ArrivalStep.GaveUp;

        _moves++;
        return ArrivalStep.Move;
    }
}
