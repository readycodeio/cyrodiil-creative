using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Islands;

// Who is on each island, what each one is there and may do, and to the owner who builds with them (IslandPeople).
public sealed class IslandPeopleTests : IDisposable, IPeopleAnswers
{
    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly PlayerId Bob = PlayerIds.Number(2);

    private static readonly PlayerId Carl = PlayerIds.Number(3);

    private static readonly Guid Owner = Guid.NewGuid();

    private static readonly Guid Bobs = Guid.NewGuid();

    private static readonly Guid Carls = Guid.NewGuid();

    private readonly TempFolder _folder = new();

    private readonly IslandStore _store;

    private readonly IslandSessions _sessions;

    private readonly IslandPeople _people;

    private readonly Dictionary<PlayerId, string> _names = new() { [Ann] = "Valen", [Bob] = "Martin", [Carl] = "" };

    private readonly HashSet<Guid> _online = [Owner, Bobs, Carls];

    // What went to each game, in order, and what each was told last.
    private readonly List<Answer> _answers = [];

    private readonly Dictionary<PlayerId, ShownPeople> _shown = [];

    private readonly Dictionary<PlayerId, ShownRole> _roles = [];

    private readonly Dictionary<PlayerId, ShownCoBuilders> _coBuilders = [];

    public IslandPeopleTests()
    {
        _store = new IslandStore(Path.Combine(_folder.Path, "islands.sqlite"), new ListLogger());
        _sessions = new IslandSessions(_store);
        _people = new IslandPeople(_sessions, this);
        var session = _sessions.Enter(Ann, Owner);
        session.Island.Access = AccessMode.Public;
        session.Island.OwnerName = "Valen";
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    void IPeopleAnswers.ShowPeople(PlayerId to, long island, long[] players, string[] names, long[] roles)
    {
        _shown[to] = new ShownPeople(players, names, roles);
        _answers.Add(new Answer(to, "People"));
    }

    void IPeopleAnswers.ShowRole(PlayerId to, long island, string owner, IslandRole role, bool mayBuild)
    {
        _roles[to] = new ShownRole(owner, role, mayBuild);
        _answers.Add(new Answer(to, "Role"));
    }

    void IPeopleAnswers.ShowCoBuilders(PlayerId to, long island, string[] accounts, string[] names, long[] online)
    {
        _coBuilders[to] = new ShownCoBuilders(accounts, names, online);
        _answers.Add(new Answer(to, "CoBuilders"));
    }

    string IPeopleAnswers.NicknameOf(PlayerId player) => _names.GetValueOrDefault(player, "");

    bool IPeopleAnswers.IsOnline(Guid account) => _online.Contains(account);

    private IslandSession Session => _sessions.TryFind(Ann, out var session) ? session : throw new InvalidOperationException("Ann is on no island.");

    private void Come(PlayerId player, Guid account) => Assert.True(_sessions.TryEnter(player, account, Owner, out _, out _));

    private int Count(PlayerId to, string what) => _answers.Count(answer => answer.To == to && answer.What == what);

    [Fact]
    public void Everyone_on_the_island_is_told_who_else_is_on_it_and_what_they_are_and_the_owner_who_builds_with_them()
    {
        Session.Island.CoBuilders[Bobs] = new IslandCoBuilder(Bobs, "Martin", DateTimeOffset.UnixEpoch);
        Come(Bob, Bobs);
        Come(Carl, Carls);

        _people.Ask(Ann, Owner);
        _people.Ask(Bob, Bobs);
        _people.Ask(Carl, Carls);

        Assert.Equal([(long)Bob.RawValue, Carl.RawValue], _shown[Ann].Players);
        Assert.Equal(["Martin", ""], _shown[Ann].Names);
        Assert.Equal([(long)IslandRole.CoBuilder, (long)IslandRole.Guest], _shown[Ann].Roles);
        Assert.Equal([(long)Ann.RawValue, Carl.RawValue], _shown[Bob].Players);
        Assert.Equal(["Valen", ""], _shown[Bob].Names);
        Assert.Equal([(long)IslandRole.Owner, (long)IslandRole.Guest], _shown[Bob].Roles);
        Assert.Equal(new ShownRole("Valen", IslandRole.Owner, true), _roles[Ann]);
        Assert.Equal(new ShownRole("Valen", IslandRole.CoBuilder, true), _roles[Bob]);
        Assert.Equal(new ShownRole("Valen", IslandRole.Guest, false), _roles[Carl]);
        Assert.Equal([Bobs.ToString("D")], _coBuilders[Ann].Accounts);
        Assert.Equal(["Martin"], _coBuilders[Ann].Names);
        Assert.Equal([1L], _coBuilders[Ann].Online);
        Assert.False(_coBuilders.ContainsKey(Bob));
    }

    [Fact]
    public void Who_is_on_the_island_is_told_again_when_someone_comes_goes_is_named_or_is_let_build_and_not_else()
    {
        _people.Ask(Ann, Owner);
        _answers.Clear();

        _people.Update();
        Assert.Empty(_answers);

        Come(Bob, Bobs);
        Come(Carl, Carls);
        _people.Update();
        Assert.Equal([(long)Bob.RawValue, Carl.RawValue], _shown[Ann].Players);
        Assert.Equal(["Martin", ""], _shown[Ann].Names);

        _names[Carl] = "Jauffre";
        _people.Update();
        Assert.Equal(["Martin", "Jauffre"], _shown[Ann].Names);

        Session.Island.CoBuilders[Carls] = new IslandCoBuilder(Carls, "Jauffre", DateTimeOffset.UnixEpoch);
        _people.Update();
        Assert.Equal([(long)IslandRole.Guest, (long)IslandRole.CoBuilder], _shown[Ann].Roles);
        Assert.Equal(["Jauffre"], _coBuilders[Ann].Names);

        _sessions.Leave(Bob);
        _people.Update();
        _people.Update();
        Assert.Equal([(long)Carl.RawValue], _shown[Ann].Players);
        Assert.Equal(4, Count(Ann, "People"));
        Assert.Equal(1, Count(Ann, "CoBuilders"));
    }

    // An island whose owner turned off building alone: building waits while the owner is away, and comes back with them.
    [Fact]
    public void A_co_builder_of_an_island_that_does_not_let_them_build_alone_builds_only_while_the_owner_is_on_it_and_is_told_each_time()
    {
        Session.Island.CoBuildersAlone = false;
        Session.Island.CoBuilders[Bobs] = new IslandCoBuilder(Bobs, "Martin", DateTimeOffset.UnixEpoch);
        Come(Bob, Bobs);
        _people.Ask(Bob, Bobs);
        Assert.True(_roles[Bob].MayBuild);

        var island = Session;
        _sessions.Leave(Ann);
        _people.Update();
        Assert.Equal(new ShownRole("Valen", IslandRole.CoBuilder, false), _roles[Bob]);
        Assert.False(island.MayBuild(Bobs));

        _sessions.Enter(Ann, Owner);
        _people.Update();
        Assert.True(_roles[Bob].MayBuild);
        Assert.Equal(3, Count(Bob, "Role"));
    }

    // As an island is unless its owner says otherwise: the owner's leaving changes nothing for a co-builder.
    [Fact]
    public void A_co_builder_goes_on_building_as_the_owner_leaves_and_is_told_nothing_new()
    {
        Session.Island.CoBuilders[Bobs] = new IslandCoBuilder(Bobs, "Martin", DateTimeOffset.UnixEpoch);
        Come(Bob, Bobs);
        _people.Ask(Bob, Bobs);

        var island = Session;
        _sessions.Leave(Ann);
        _people.Update();

        Assert.Equal(new ShownRole("Valen", IslandRole.CoBuilder, true), _roles[Bob]);
        Assert.True(island.MayBuild(Bobs));
        Assert.Equal(1, Count(Bob, "Role"));
    }

    [Fact]
    public void The_owner_sees_a_co_builder_as_connected_or_not_as_it_changes()
    {
        Session.Island.CoBuilders[Carls] = new IslandCoBuilder(Carls, "Jauffre", DateTimeOffset.UnixEpoch);
        _online.Remove(Carls);
        _people.Ask(Ann, Owner);
        Assert.Equal([0L], _coBuilders[Ann].Online);

        _online.Add(Carls);
        _people.Update();

        Assert.Equal([1L], _coBuilders[Ann].Online);
    }

    // On their way to another island, a player's game is told nothing of it until it asks for it there.
    [Fact]
    public void A_player_on_another_island_than_the_one_their_game_asked_for_is_told_nothing_until_it_asks()
    {
        Come(Bob, Bobs);
        _people.Ask(Bob, Bobs);
        _answers.Clear();

        _sessions.Enter(Bob, Bobs);
        _people.Update();
        Come(Carl, Carls);
        _people.Update();

        Assert.DoesNotContain(_answers, answer => answer.To == Bob);
        _people.Ask(Bob, Bobs);
        Assert.Equal(new ShownRole(string.Empty, IslandRole.Owner, true), _roles[Bob]);
        Assert.Empty(_shown[Bob].Players);
    }

    // What went to a game: to whom, and what.
    private readonly record struct Answer(PlayerId To, string What);

    // Who else is on the island, as a game was told last: players, their names and their roles.
    private readonly record struct ShownPeople(long[] Players, string[] Names, long[] Roles);

    // What a player is on the island, as their game was told last: by the owner's name, and whether they may build.
    private readonly record struct ShownRole(string Owner, IslandRole Role, bool MayBuild);

    // The co-builders, as the owner's game was told last: accounts, names and whether each is connected.
    private readonly record struct ShownCoBuilders(string[] Accounts, string[] Names, long[] Online);
}
