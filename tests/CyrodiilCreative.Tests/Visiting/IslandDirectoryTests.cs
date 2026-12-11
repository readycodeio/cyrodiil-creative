using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server.Access;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Server.Visiting;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Visiting;

// The islands a player may visit (IslandDirectory): which are listed and in what order, and how the store's read is
// asked for and shared.
public sealed class IslandDirectoryTests : IDisposable, IDirectoryAnswers
{
    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly PlayerId Bob = PlayerIds.Number(2);

    private static readonly Guid Anns = Guid.NewGuid();

    private static readonly Guid Bobs = Guid.NewGuid();

    private static readonly IReadOnlySet<Guid> Nobody = new HashSet<Guid>();

    private readonly TempFolder _folder = new();

    private readonly ListLogger _log = new();

    private readonly IslandStore _store;

    private readonly IslandSessions _sessions;

    private DateTimeOffset _now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    // The store's reads as the directory asks for them: each answered when a test says.
    private readonly List<TaskCompletionSource<IReadOnlyList<ListedIsland>>> _reads = [];

    private readonly List<ShownIslands> _shown = [];

    private readonly List<ShownPlayers> _players = [];

    private readonly List<Refusal> _refused = [];

    private readonly IslandDirectory _directory;

    public IslandDirectoryTests()
    {
        _store = new IslandStore(Path.Combine(_folder.Path, "islands.sqlite"), _log);
        _sessions = new IslandSessions(_store);
        _directory = new IslandDirectory(_sessions, Read, _ => [], Online, this, _log, () => _now);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    void IDirectoryAnswers.ShowIslands(PlayerId to, IReadOnlyList<IslandCard> cards) => _shown.Add(new ShownIslands(to, cards));

    void IDirectoryAnswers.ShowPlayers(PlayerId to, long[] players, string[] names) => _players.Add(new ShownPlayers(to, players, names));

    void IDirectoryAnswers.Refused(PlayerId to, BuildRefusal refusal) => _refused.Add(new Refusal(to, refusal));

    private Task<IReadOnlyList<ListedIsland>> Read(int most)
    {
        var read = new TaskCompletionSource<IReadOnlyList<ListedIsland>>();
        _reads.Add(read);
        return read.Task;
    }

    private static IReadOnlyCollection<OnlinePlayer> Online() => [new(Ann, Anns, "Valen"), new(Bob, Bobs, "Martin"), new(PlayerIds.Number(3), Guid.NewGuid(), "")];

    private static ListedIsland Listed(Guid owner, AccessMode access = AccessMode.Public, int pieces = 20, string name = "", IReadOnlySet<Guid>? builders = null,
        IReadOnlySet<Guid>? bars = null, bool alone = true) =>
        new(Math.Abs(owner.GetHashCode()), owner, name, access, "", pieces, builders ?? Nobody, bars ?? Nobody, alone);

    private static List<IslandCard> Compose(IReadOnlyList<ListedIsland> listed, IEnumerable<IslandSession>? inUse = null, IReadOnlyList<Invitation>? invitations = null,
        IReadOnlySet<Guid>? online = null) =>
        IslandDirectory.Compose(Bobs, listed, inUse ?? [], invitations ?? [], online ?? Nobody, new Dictionary<Guid, string>());

    private static string Text(Guid account) => account.ToString("D");

    // The plan's "Done when": a private island never appears in another's list; a public one with 10 pieces does while
    // its owner is offline.
    [Fact]
    public void Lists_invitations_first_then_islands_one_builds_on_then_open_ones_and_never_private_barring_or_ones_own()
    {
        Guid invitedBy = Guid.NewGuid(), building = Guid.NewGuid(), open = Guid.NewGuid(), barring = Guid.NewGuid(), offline = Guid.NewGuid();
        Guid alone = Guid.NewGuid();
        ListedIsland[] listed =
        [
            Listed(open, pieces: 900),
            Listed(building, AccessMode.Invited, builders: new HashSet<Guid> { Bobs }),
            Listed(invitedBy, AccessMode.Invited, name: "Valen"),
            Listed(barring, pieces: 2000, bars: new HashSet<Guid> { Bobs }),
            Listed(Bobs, pieces: 5000),
            Listed(offline, AccessMode.Invited, builders: new HashSet<Guid> { Bobs }, alone: false),
            Listed(alone, AccessMode.Invited, builders: new HashSet<Guid> { Bobs }),
        ];

        var cards = Compose(listed, invitations: [new Invitation(invitedBy, "Valen", Bobs, _now.AddMinutes(5), _now)],
            online: new HashSet<Guid> { invitedBy, building, open, barring });

        // An island one builds on is listed while its owner is away only when it lets its co-builders build alone
        Assert.Equal([Text(invitedBy), Text(building), Text(alone), Text(open)], cards.Select(card => card.Owner));
        Assert.Equal([true, false, false, false], cards.Select(card => card.Invited));
        Assert.Equal([false, true, true, false], cards.Select(card => card.CoBuilder));
        Assert.Equal("Valen", cards[0].Name);

        // An owner who is not on their island is connected, on another one, or is not on the server at all.
        Assert.Equal([true, true, false, true], cards.Select(card => card.OwnerOnline));
        Assert.All(cards, card => Assert.False(card.OwnerHere));
    }

    // Where an island stands is on its card: as the store read it, and of an island in use as it stands now.
    [Fact]
    public void An_islands_card_says_the_location_it_stands_at()
    {
        Guid away = Guid.NewGuid(), moved = Guid.NewGuid();
        var listed = new List<ListedIsland> { Listed(away) with { Location = "bruma" }, Listed(moved) with { Location = "bruma" } };
        var inUse = new IslandSession(new Island(1, moved, []) { Access = AccessMode.Public, Location = "kvatch" });
        inUse.Add(Ann, moved);

        var cards = Compose(listed, inUse: [inUse], online: new HashSet<Guid> { moved });

        Assert.Equal([Text(moved), Text(away)], cards.Select(card => card.Owner));
        Assert.Equal(["kvatch", "bruma"], cards.Select(card => card.Location));
        Assert.Equal([true, false], cards.Select(card => card.OwnerOnline));
    }

    [Fact]
    public void Lists_an_open_island_of_an_owner_not_connected_only_with_ten_pieces_at_most_fifty_with_those_with_people_first()
    {
        Guid small = Guid.NewGuid(), smallOnline = Guid.NewGuid(), busy = Guid.NewGuid();
        var listed = new List<ListedIsland> { Listed(small, pieces: VisitWire.LeastPiecesListed - 1), Listed(smallOnline, pieces: 1) };
        listed.AddRange(Enumerable.Range(0, 60).Select(each => Listed(Guid.NewGuid(), pieces: 100 + each)));
        var crowd = new IslandSession(new Island(1, busy, [], "fog") { Access = AccessMode.Public, OwnerName = "Valen" });
        crowd.Add(Ann, busy);
        crowd.Add(PlayerIds.Number(4), Guid.NewGuid());

        var cards = Compose(listed, inUse: [crowd], online: new HashSet<Guid> { smallOnline, busy });

        Assert.Equal(VisitWire.MostListed, cards.Count);
        Assert.Equal(new IslandCard(Text(busy), "Valen", "fog", 0, 2, true, false, false, OwnerOnline: true), cards[0]);
        Assert.Equal(159, cards[1].Pieces);
        Assert.DoesNotContain(Text(small), cards.Select(card => card.Owner));
        Assert.DoesNotContain(Text(smallOnline), cards.Take(VisitWire.MostListed).Select(card => card.Owner));
    }

    // The island was made private since the store's read: as it is now, it is not listed.
    [Fact]
    public void Lists_an_island_in_use_as_it_is_now()
    {
        Guid closed = Guid.NewGuid(), opened = Guid.NewGuid();
        var nowPrivate = new IslandSession(new Island(1, closed, []) { Access = AccessMode.Private });
        var nowPublic = new IslandSession(new Island(2, opened, [], "snow") { Access = AccessMode.Public });
        nowPublic.Add(Ann, opened);

        var cards = Compose([Listed(closed)], inUse: [nowPrivate, nowPublic], online: new HashSet<Guid> { opened });

        var card = Assert.Single(cards);
        Assert.Equal(Text(opened), card.Owner);
        Assert.Equal("snow", card.Weather);
        Assert.True(card.OwnerHere);
    }

    // One read of the store answers everyone who asks while it is out, and for a few seconds after.
    [Fact]
    public void Answers_everyone_from_one_read_of_the_store_and_reads_again_once_it_is_old()
    {
        _directory.Ask(Ann, Anns);
        _directory.Ask(Bob, Bobs);
        _directory.Update();
        Assert.Single(_reads);
        Assert.Empty(_shown);

        _reads[0].SetResult([Listed(Anns)]);
        _directory.Update();
        Assert.Equal([Ann, Bob], _shown.Select(each => each.To));
        Assert.Single(_shown.Single(each => each.To == Bob).Cards);

        _now += IslandDirectory.Fresh / 2;
        _directory.Ask(Bob, Bobs);
        Assert.Single(_reads);
        Assert.Equal(3, _shown.Count);

        _now += IslandDirectory.Fresh;
        _directory.Ask(Bob, Bobs);
        Assert.Equal(2, _reads.Count);
    }

    [Fact]
    public void Tells_whom_one_may_invite_the_other_connected_players_by_name_and_those_without_one_last()
    {
        _directory.Ask(Ann, Anns);
        _reads[0].SetResult([]);
        _directory.Update();

        Assert.Equal([(long)Bob.RawValue, PlayerIds.Number(3).RawValue], _players.Single().Players);
        Assert.Equal(["Martin", ""], _players.Single().Names);
    }

    [Fact]
    public void Says_to_everyone_who_waited_that_the_read_failed_and_reads_again_at_the_next_ask()
    {
        _directory.Ask(Ann, Anns);
        _directory.Ask(Bob, Bobs);
        _directory.Leave(Bob);
        _reads[0].SetException(new TimeoutException("stuck"));

        _directory.Update();
        _directory.Ask(Ann, Anns);

        Assert.Equal([new Refusal(Ann, BuildRefusal.IslandsUnread)], _refused);
        Assert.Equal(2, _reads.Count);
        Assert.Contains(_log.Errors, line => line.Contains("could not be read"));
    }

    // The islands a game was shown.
    private readonly record struct ShownIslands(PlayerId To, IReadOnlyList<IslandCard> Cards);

    // The players a game was shown, by number and name.
    private readonly record struct ShownPlayers(PlayerId To, long[] Players, string[] Names);

    // A refusal a game was told.
    private readonly record struct Refusal(PlayerId To, BuildRefusal Why);
}
