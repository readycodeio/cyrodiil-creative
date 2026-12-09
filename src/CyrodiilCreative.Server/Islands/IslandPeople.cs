using System.Globalization;
using CyrodiilCreative.Common.Islands;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Islands;

// What the server tells the games of who is on an island (CreativeContracts), and what it needs of the connection.
internal interface IPeopleAnswers
{
    // Who else is on the island: each one's number for the platform, nickname and IslandRole.
    void ShowPeople(PlayerId to, long island, long[] players, string[] names, long[] roles);

    // What the player is on the island: its owner's nickname, their role, and whether they may build now.
    void ShowRole(PlayerId to, long island, string owner, IslandRole role, bool mayBuild);

    // The island's co-builders, to its owner: each one's account as its GUID's text, nickname, and 1 while connected.
    void ShowCoBuilders(PlayerId to, long island, string[] accounts, string[] names, long[] online);

    // The nickname a connected player goes by, empty while the server does not know it.
    string NicknameOf(PlayerId player);

    // A player of this account is connected.
    bool IsOnline(Guid account);
}

// Who is on each island, told to everyone on it once their game has asked for the island: who else is on it and what
// they are there, what the player is there and whether they may build now (a co-builder of an island that does not let
// them build alone only while the owner is on it), and to the owner who builds on it with them, connected or not. Each
// is told again whenever it changed: the server compares every tick, so nothing is made while nothing changed. Update
// thread only.
internal sealed class IslandPeople(IslandSessions sessions, IPeopleAnswers answers)
{
    // What a player's game was last told, of the island it asked for.
    private sealed class Told(Guid account, long island)
    {
        public Guid Account { get; } = account;

        public long Island { get; } = island;

        public long[] Players { get; set; } = [];

        public string[] Names { get; set; } = [];

        public long[] Roles { get; set; } = [];

        public RoleTold? Role { get; set; }

        public Guid[] CoBuilders { get; set; } = [];

        public string[] CoBuilderNames { get; set; } = [];

        public long[] Online { get; set; } = [];
    }

    private readonly Dictionary<PlayerId, Told> _told = [];

    // The game asks for its island: it is told all of it now.
    public void Ask(PlayerId player, Guid account)
    {
        if (!sessions.TryFind(player, out var session))
        {
            _told.Remove(player);
            return;
        }

        var told = _told[player] = new Told(account, session.Island.Id);
        TellPeople(player, session, told);
        TellRole(player, session, told);
        if (account == session.Island.Owner)
            TellCoBuilders(player, session, told);
    }

    public void Leave(PlayerId player) => _told.Remove(player);

    // Tells each player what changed since they were last told. One on another island than the one their game asked
    // for is told nothing until it asks for that one: their game is on its way there.
    public void Update()
    {
        if (_told.Count == 0)
            return;

        List<PlayerId>? gone = null;
        foreach (var (player, told) in _told)
        {
            if (!sessions.TryFind(player, out var session) || session.Island.Id != told.Island || !session.TryFindAccount(player, out var account)
                || account != told.Account)
            {
                (gone ??= []).Add(player);
                continue;
            }

            if (!IsSamePeople(player, session, told))
                TellPeople(player, session, told);

            if (told.Role != RoleOf(session, account))
                TellRole(player, session, told);

            if (account == session.Island.Owner && !IsSameCoBuilders(session, told))
                TellCoBuilders(player, session, told);
        }

        if (gone is null)
            return;

        foreach (var player in gone)
            _told.Remove(player);
    }

    private static RoleTold RoleOf(IslandSession session, Guid account) =>
        new(session.Island.OwnerName, session.RoleOf(account), session.MayBuild(account));

    private void TellRole(PlayerId player, IslandSession session, Told told)
    {
        var role = RoleOf(session, told.Account);
        told.Role = role;
        answers.ShowRole(player, session.Island.Id, role.Owner, role.Role, role.MayBuild);
    }

    // Everyone on the island but the player, in the order the platform numbered them.
    private void TellPeople(PlayerId player, IslandSession session, Told told)
    {
        var others = session.Visitors.Where(each => each != player).OrderBy(each => each.RawValue).ToList();
        told.Players = [.. others.Select(each => (long)each.RawValue)];
        told.Names = [.. others.Select(answers.NicknameOf)];
        told.Roles = [.. others.Select(each => (long)RoleOn(session, each))];
        answers.ShowPeople(player, session.Island.Id, told.Players, told.Names, told.Roles);
    }

    // The co-builders as they were let build, the first first.
    private void TellCoBuilders(PlayerId owner, IslandSession session, Told told)
    {
        var builders = session.Island.CoBuilders.Values.OrderBy(each => each.AddedAt).ToList();
        told.CoBuilders = [.. builders.Select(each => each.Account)];
        told.CoBuilderNames = [.. builders.Select(each => each.Nickname)];
        told.Online = [.. builders.Select(each => answers.IsOnline(each.Account) ? 1L : 0L)];
        answers.ShowCoBuilders(owner, session.Island.Id, [.. told.CoBuilders.Select(each => each.ToString("D", CultureInfo.InvariantCulture))], told.CoBuilderNames,
            told.Online);
    }

    private static IslandRole RoleOn(IslandSession session, PlayerId player) =>
        session.TryFindAccount(player, out var account) ? session.RoleOf(account) : IslandRole.Guest;

    // The same others under the same nicknames and roles as the player's game was told.
    private bool IsSamePeople(PlayerId player, IslandSession session, Told told)
    {
        var count = 0;
        foreach (var each in session.Visitors)
        {
            if (each == player)
                continue;

            var at = Array.IndexOf(told.Players, (long)each.RawValue);
            if (at < 0 || told.Names[at] != answers.NicknameOf(each) || told.Roles[at] != (long)RoleOn(session, each))
                return false;

            count++;
        }

        return count == told.Players.Length;
    }

    private bool IsSameCoBuilders(IslandSession session, Told told)
    {
        var builders = session.Island.CoBuilders;
        if (builders.Count != told.CoBuilders.Length)
            return false;

        foreach (var builder in builders.Values)
        {
            var at = Array.IndexOf(told.CoBuilders, builder.Account);
            if (at < 0 || told.CoBuilderNames[at] != builder.Nickname || told.Online[at] != (answers.IsOnline(builder.Account) ? 1L : 0L))
                return false;
        }

        return true;
    }

    // What a player is on an island, by its owner's nickname, and whether they may build there now.
    private readonly record struct RoleTold(string Owner, IslandRole Role, bool MayBuild);
}
