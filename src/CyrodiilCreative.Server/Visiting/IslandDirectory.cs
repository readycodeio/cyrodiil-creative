using System.Globalization;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server.Access;
using CyrodiilCreative.Server.Islands;
using Microsoft.Extensions.Logging;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Visiting;

// An island that is not private, as the store read it for the list of islands to visit: its owner and the nickname
// they were last seen with, its access, weather and pieces, who builds on it, whom it bars, whether its co-builders
// come and build while its owner is away (Island.CoBuildersAlone), and the location it stands at (IslandLocations).
internal sealed record ListedIsland(long Id, Guid Owner, string OwnerName, AccessMode Access, string Weather, int Pieces, IReadOnlySet<Guid> CoBuilders,
    IReadOnlySet<Guid> Bars, bool CoBuildersAlone = true, string Location = IslandLocations.Scratch);

// A connected player, as the list of islands sees them.
internal readonly record struct OnlinePlayer(PlayerId Player, Guid Account, string Nickname);

// What the server tells a game of the islands it may visit (CreativeContracts).
internal interface IDirectoryAnswers
{
    void ShowIslands(PlayerId to, IReadOnlyList<IslandCard> cards);

    // The other players connected, by number and nickname: whom the owner may invite.
    void ShowPlayers(PlayerId to, long[] players, string[] names);

    void Refused(PlayerId to, BuildRefusal refusal);
}

// The islands a player may visit, as they ask for them: the invitations that wait for them first, the newest first; then
// the islands they build on whose owner is connected, or that let their co-builders build alone; then those open to anyone, the ones with people on them first, of
// an owner who is not connected only with VisitWire.LeastPiecesListed pieces, at most VisitWire.MostListed of them. A
// private island is never listed, nor one that bars the player, nor their own. The islands nobody is on come from the
// store, read without the update thread waiting and kept a few seconds for everyone who asks meanwhile; an island in use
// is listed as it is now. Update thread only.
internal sealed class IslandDirectory(
    IslandSessions sessions,
    Func<int, Task<IReadOnlyList<ListedIsland>>> read,
    Func<Guid, IReadOnlyList<Invitation>> invitationsTo,
    Func<IReadOnlyCollection<OnlinePlayer>> online,
    IDirectoryAnswers answers,
    ILogger logger,
    Func<DateTimeOffset>? clock = null)
{
    // How long one read of the store answers everyone who asks.
    public static readonly TimeSpan Fresh = TimeSpan.FromSeconds(5);

    // The most islands one read takes from the store, the most pieces first.
    public const int MostRead = 500;

    // The most other players a game is told of, by name.
    public const int MostPlayers = 100;

    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    private readonly Dictionary<PlayerId, Guid> _waiting = [];

    private Task<IReadOnlyList<ListedIsland>>? _reading;

    private DirectoryRead? _read;

    // The game asks: it is answered now from a read still fresh, or once the store has read the islands.
    public void Ask(PlayerId player, Guid account)
    {
        if (_read is { } fresh && _clock() - fresh.At < Fresh)
        {
            Answer(player, account, fresh.Islands);
            return;
        }

        _waiting[player] = account;
        _reading ??= read(MostRead);
    }

    public void Leave(PlayerId player) => _waiting.Remove(player);

    // Takes the store's read once it has come, and answers everyone who waits for it. Every tick.
    public void Update()
    {
        if (_reading is not { IsCompleted: true } done)
            return;

        _reading = null;
        var waiting = _waiting.ToList();
        _waiting.Clear();
        if (!done.IsCompletedSuccessfully)
        {
            logger.LogError(done.Exception, "[CyrodiilCreative] The islands to visit could not be read.");
            foreach (var (player, _) in waiting)
                answers.Refused(player, BuildRefusal.IslandsUnread);

            return;
        }

        _read = new DirectoryRead(done.Result, _clock());
        foreach (var (player, account) in waiting)
            Answer(player, account, done.Result);
    }

    private void Answer(PlayerId player, Guid account, IReadOnlyList<ListedIsland> listed)
    {
        var connected = online();
        var onlineAccounts = connected.Select(each => each.Account).ToHashSet();
        var names = new Dictionary<Guid, string>();
        foreach (var each in connected)
        {
            if (each.Nickname.Length > 0)
                names[each.Account] = each.Nickname;
        }

        answers.ShowIslands(player, Compose(account, listed, sessions.All, invitationsTo(account), onlineAccounts, names));

        var others = connected.Where(each => each.Player != player && each.Account != account)
            .OrderBy(each => each.Nickname.Length == 0)
            .ThenBy(each => each.Nickname, StringComparer.OrdinalIgnoreCase)
            .ThenBy(each => each.Player.RawValue)
            .Take(MostPlayers)
            .ToList();
        answers.ShowPlayers(player, [.. others.Select(each => (long)each.Player.RawValue)], [.. others.Select(each => each.Nickname)]);
    }

    // The cards for one player: the store's read with the islands in use over it, as they are now.
    public static List<IslandCard> Compose(Guid asker, IReadOnlyList<ListedIsland> listed, IEnumerable<IslandSession> inUse, IReadOnlyList<Invitation> invitations,
        IReadOnlySet<Guid> online, IReadOnlyDictionary<Guid, string> names)
    {
        var islands = new Dictionary<Guid, LiveIsland>();
        foreach (var island in listed)
            islands[island.Owner] = new LiveIsland(island, 0, false);

        foreach (var session in inUse)
        {
            var island = session.Island;
            if (island.Access == AccessMode.Private)
            {
                islands.Remove(island.Owner);
                continue;
            }

            var live = new ListedIsland(island.Id, island.Owner, island.OwnerName, island.Access, island.Weather, island.Count,
                island.CoBuilders.Keys.ToHashSet(), island.Bars.Keys.ToHashSet(), island.CoBuildersAlone, island.Location);
            islands[island.Owner] = new LiveIsland(live, session.Visitors.Count, session.OwnerIsHere);
        }

        islands.Remove(asker);
        foreach (var owner in islands.Where(each => each.Value.Island.Bars.Contains(asker)).Select(each => each.Key).ToList())
            islands.Remove(owner);

        var cards = new List<IslandCard>();
        var shown = new HashSet<Guid>();

        IslandCard Card(Guid owner, bool invited, bool coBuilder)
        {
            var (island, people, here) = islands[owner];
            shown.Add(owner);
            var name = names.TryGetValue(owner, out var now) ? now : island.OwnerName;
            return new IslandCard(owner.ToString("D", CultureInfo.InvariantCulture), name, island.Weather, island.Pieces, people, here, invited, coBuilder,
                island.Location, here || online.Contains(owner));
        }

        foreach (var invitation in invitations)
        {
            if (islands.ContainsKey(invitation.Owner) && !shown.Contains(invitation.Owner))
                cards.Add(Card(invitation.Owner, invited: true, coBuilder: islands[invitation.Owner].Island.CoBuilders.Contains(asker)));
        }

        var building = islands
            .Where(each => !shown.Contains(each.Key) && each.Value.Island.CoBuilders.Contains(asker)
                && (online.Contains(each.Key) || each.Value.Island.CoBuildersAlone))
            .OrderByDescending(each => each.Value.OwnerHere)
            .ThenByDescending(each => each.Value.People)
            .Select(each => each.Key)
            .ToList();
        foreach (var owner in building)
            cards.Add(Card(owner, invited: false, coBuilder: true));

        var open = islands
            .Where(each => !shown.Contains(each.Key) && each.Value.Island.Access == AccessMode.Public
                && (online.Contains(each.Key) || each.Value.Island.Pieces >= VisitWire.LeastPiecesListed))
            .OrderByDescending(each => each.Value.People)
            .ThenByDescending(each => each.Value.OwnerHere)
            .ThenByDescending(each => each.Value.Island.Pieces)
            .ThenBy(each => each.Value.Island.Id)
            .Take(VisitWire.MostListed)
            .Select(each => each.Key)
            .ToList();
        foreach (var owner in open)
            cards.Add(Card(owner, invited: false, coBuilder: false));

        return cards;
    }

    // The islands as the store last read them, and when.
    private readonly record struct DirectoryRead(IReadOnlyList<ListedIsland> Islands, DateTimeOffset At);

    // A listed island as it is now: how many are on it, and whether its owner is.
    private readonly record struct LiveIsland(ListedIsland Island, int People, bool OwnerHere);
}
