using CyrodiilCreative.Server.Accounts;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Accounts;

// The accounts' numbers, with a real store: what a connected player does is tallied and written once a minute and as
// they leave, their time as time at home or away.
public sealed class AccountStatsTests : IDisposable
{
    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly PlayerId Bob = PlayerIds.Number(2);

    private static readonly Guid Account = Guid.NewGuid();

    private readonly TempFolder _folder = new();

    private readonly IslandStore _store;

    private readonly AccountStats _stats;

    public AccountStatsTests()
    {
        _store = new IslandStore(Path.Combine(_folder.Path, "islands.sqlite"), new ListLogger());
        _stats = new AccountStats(_store);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    private async Task<AccountRecord> Read(Guid account) => (await _store.LoadStats(account))!;

    private async Task<Tally> Numbers(Guid account)
    {
        var kept = await Read(account);
        return new Tally(kept.SecondsAtHome, kept.SecondsAway, kept.PiecesPlaced, kept.PiecesRemoved, kept.Visits);
    }

    [Fact]
    public async Task A_connection_is_counted_as_it_begins_and_the_account_first_seen_then()
    {
        _stats.Join(Ann, Account, now: 100f);

        var kept = await Read(Account);
        Assert.Equal(1, kept.Joins);
        Assert.Equal(0L, kept.SecondsAtHome);
        Assert.Equal(0L, kept.SecondsAway);
        Assert.Equal("", kept.Nickname);
        Assert.InRange(DateTimeOffset.UtcNow - kept.FirstSeen, TimeSpan.Zero, TimeSpan.FromMinutes(5));
        Assert.Equal(kept.FirstSeen, kept.LastSeen);
    }

    [Fact]
    public async Task What_a_player_did_is_written_once_a_minute_and_as_they_leave_each_piece_and_second_once()
    {
        _stats.Join(Ann, Account, now: 100f);
        _stats.Built(Ann, placed: 5, removed: 0);
        _stats.Built(Ann, placed: 0, removed: 2);
        _stats.Visited(Ann);

        // Not yet due: nothing but the connection is written
        _stats.Update(now: 159.9f);
        Assert.Equal(new Tally(0, 0, 0, 0, 0), await Numbers(Account));

        _stats.Update(now: 160.5f);
        Assert.Equal(new Tally(60, 0, 5, 2, 1), await Numbers(Account));

        // The half second left over counts toward the next writing, and the pieces written are not written again
        _stats.Built(Ann, placed: 1, removed: 0);
        _stats.Leave(Ann, now: 190.5f);
        Assert.Equal(new Tally(90, 0, 6, 2, 1), await Numbers(Account));

        // Gone: nothing more is theirs
        _stats.Built(Ann, placed: 9, removed: 9);
        _stats.Stand(Ann, away: true, now: 200f);
        _stats.Update(now: 900f);
        Assert.Equal(new Tally(90, 0, 6, 2, 1), await Numbers(Account));
    }

    [Fact]
    public async Task The_time_is_the_own_islands_or_anothers_by_where_the_player_is_to_be_and_the_two_are_all_of_it()
    {
        _stats.Join(Ann, Account, now: 0f);

        // Said every tick, heard as it changes
        _stats.Stand(Ann, away: false, now: 10f);
        _stats.Stand(Ann, away: true, now: 40.25f);
        _stats.Stand(Ann, away: true, now: 50f);
        _stats.Stand(Ann, away: false, now: 100.75f);
        _stats.Leave(Ann, now: 130.5f);

        // 40.25 s at home, 60.5 s away, 29.75 s at home again
        Assert.Equal(new Tally(70, 60, 0, 0, 0), await Numbers(Account));
    }

    [Fact]
    public async Task Each_players_numbers_are_their_own_accounts_and_a_second_connection_adds_to_the_first()
    {
        var other = Guid.NewGuid();
        _stats.Join(Ann, Account, now: 0f);
        _stats.Join(Bob, other, now: 0f);
        _stats.Built(Bob, placed: 3, removed: 1);
        _stats.Stand(Bob, away: true, now: 4f);
        _stats.Leave(Ann, now: 30f);
        _stats.Leave(Bob, now: 10f);

        // A new connection begins at home again
        _stats.Join(Ann, Account, now: 500f);
        _stats.Leave(Ann, now: 512f);

        Assert.Equal(new Tally(42, 0, 0, 0, 0), await Numbers(Account));
        Assert.Equal(2, (await Read(Account)).Joins);
        Assert.Equal(new Tally(4, 6, 3, 1, 0), await Numbers(other));
    }

    // What the store kept of an account: seconds at home and away, pieces placed and removed, visits.
    private readonly record struct Tally(long SecondsAtHome, long SecondsAway, long PiecesPlaced, long PiecesRemoved, int Visits);
}
