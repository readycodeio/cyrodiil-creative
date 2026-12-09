using CyrodiilCreative.Server.Storage;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Accounts;

// What an account did since it was last written: whole seconds on its own island and on the islands of others, pieces
// stood and taken away by its own hand, and visits to other islands made.
internal readonly record struct AccountTally(long SecondsAtHome, long SecondsAway, int Placed, int Removed, int Visits)
{
    public bool IsEmpty => SecondsAtHome == 0 && SecondsAway == 0 && Placed == 0 && Removed == 0 && Visits == 0;
}

// What the store keeps of an account (the accounts table).
internal sealed record AccountRecord(
    string Nickname,
    DateTimeOffset FirstSeen,
    DateTimeOffset LastSeen,
    int Joins,
    long SecondsAtHome,
    long SecondsAway,
    long PiecesPlaced,
    long PiecesRemoved,
    int Visits);

// The accounts' basic numbers: each connection is counted as it begins, and what a connected player does is tallied
// here and added to their account's row once a minute and as they leave, so a server that stops loses a minute of them
// at most, and a builder's every click is not a write of its own. The time a player is connected is theirs at home or
// away, by the island they are to be on: the way to another island counts for that island. Times are by the server's
// clock, in seconds. Update thread only.
internal sealed class AccountStats(IslandStore store)
{
    // How often a connected player's tally is written.
    public const float WriteEverySeconds = 60f;

    private readonly Dictionary<PlayerId, Held> _held = [];

    // A player connected, to their own island. One connected already under that number (a join the platform says twice)
    // is written first.
    public void Join(PlayerId player, Guid account, float now)
    {
        Leave(player, now);
        _held[player] = new Held(account, now);
        store.SaveJoin(account, DateTimeOffset.UtcNow);
    }

    // Where the player is to be now: on another's island, or their own. Said every tick, and heard as it changes: the
    // time until now was the other's.
    public void Stand(PlayerId player, bool away, float now)
    {
        if (!_held.TryGetValue(player, out var held) || held.IsAway == away)
            return;

        Count(held, now);
        held.IsAway = away;
    }

    // A change of the player's own hand stood and took away this many pieces.
    public void Built(PlayerId player, int placed, int removed)
    {
        if (!_held.TryGetValue(player, out var held))
            return;

        held.Placed += placed;
        held.Removed += removed;
    }

    // The player set out for another's island.
    public void Visited(PlayerId player)
    {
        if (_held.TryGetValue(player, out var held))
            held.Visits++;
    }

    public void Leave(PlayerId player, float now)
    {
        if (_held.Remove(player, out var held))
            Write(held, now);
    }

    // Writes the tallies that are due. Every tick.
    public void Update(float now)
    {
        foreach (var held in _held.Values)
        {
            if (now - held.WrittenAt >= WriteEverySeconds)
                Write(held, now);
        }
    }

    // The time since it was last counted goes to where the player was.
    private static void Count(Held held, float now)
    {
        var passed = MathF.Max(0f, now - held.CountedAt);
        held.CountedAt = now;
        if (held.IsAway)
            held.Away += passed;
        else
            held.AtHome += passed;
    }

    // Whole seconds are written, and the part of one left over counts toward the next writing.
    private void Write(Held held, float now)
    {
        Count(held, now);
        var home = (long)MathF.Floor(held.AtHome);
        var away = (long)MathF.Floor(held.Away);
        var tally = new AccountTally(home, away, held.Placed, held.Removed, held.Visits);
        held.AtHome -= home;
        held.Away -= away;
        held.WrittenAt = now;
        held.Placed = 0;
        held.Removed = 0;
        held.Visits = 0;
        if (!tally.IsEmpty)
            store.AddStats(held.Account, tally, DateTimeOffset.UtcNow);
    }

    private sealed class Held(Guid account, float since)
    {
        public Guid Account { get; } = account;

        public float WrittenAt { get; set; } = since;

        // Until when the time was counted, where the player is since, and the seconds not written yet.
        public float CountedAt { get; set; } = since;

        public bool IsAway { get; set; }

        public float AtHome { get; set; }

        public float Away { get; set; }

        public int Placed { get; set; }

        public int Removed { get; set; }

        public int Visits { get; set; }
    }
}
