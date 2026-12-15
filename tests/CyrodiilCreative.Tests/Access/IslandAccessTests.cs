using System.Globalization;
using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Players;
using CyrodiilCreative.Server.Access;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Access;

public sealed class IslandAccessTests : IDisposable, IAccessAnswers
{
    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly PlayerId Bob = PlayerIds.Number(2);

    private static readonly PlayerId Carl = PlayerIds.Number(3);

    private static readonly PlayerId Dan = PlayerIds.Number(4);

    // A second connection of Bob's account, which the platform does not make: a guard's case.
    private static readonly PlayerId BobAgain = PlayerIds.Number(5);

    private static readonly Guid Owner = Guid.NewGuid();

    private static readonly IslandShape Shape = new(12_800f, 12_800f, 1_600f);

    private readonly TempFolder _folder = new();

    private readonly ListLogger _log = new();

    private readonly IslandStore _store;

    private readonly IslandSessions _sessions;

    private readonly IslandAccess _access;

    private readonly IslandGate _gate;

    // The server's clock, which a test moves on.
    private DateTimeOffset _now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    // Each player's account and nickname, as the connection knows them.
    private readonly Dictionary<PlayerId, Guid> _accounts;

    private readonly Dictionary<PlayerId, string> _names = new() { [Ann] = "Valen", [Bob] = "Martin", [Carl] = "", [Dan] = "Dar-Ma", [BobAgain] = "Martin" };

    // Each player as the server's host keeps them while they are connected.
    private readonly Dictionary<PlayerId, Visitor> _visitors = [];

    // Who was kicked: one the server could not send home.
    private readonly List<PlayerId> _kicked = [];

    // What went to the games, in order.
    private readonly List<Answer> _answers = [];

    // What each owner was shown last of the access.
    private readonly Dictionary<PlayerId, ShownAccess> _shown = [];

    // Who was told they are invited, by whose account and name.
    private readonly List<Invited> _invited = [];

    // Who was sent home, by whose name and why.
    private readonly List<GuestSentHome> _sentHome = [];

    public IslandAccessTests()
    {
        var bobs = Guid.NewGuid();
        _accounts = new() { [Ann] = Owner, [Bob] = bobs, [Carl] = Guid.NewGuid(), [Dan] = Guid.NewGuid(), [BobAgain] = bobs };
        _store = new IslandStore(DatabasePath, _log);
        _sessions = new IslandSessions(_store);
        _access = new IslandAccess(_sessions, _store, Shape, this, () => _now);
        _gate = new IslandGate(_sessions, new IslandWorlds(new FakeDimensions(), new FakeHiddenReferences(), _log), _ => "", _kicked.Add, _log);
        _sessions.Enter(Ann, Owner);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    private string DatabasePath => Path.Combine(_folder.Path, "islands.sqlite");

    void IAccessAnswers.ShowAccess(PlayerId to, long island, string access, bool arrival, string[] barred, string[] names, bool coBuildersAlone)
    {
        _shown[to] = new ShownAccess(access, arrival, barred, names, coBuildersAlone);
        _answers.Add(new Answer(to, "Access"));
    }

    void IAccessAnswers.Invited(PlayerId to, string owner, string name)
    {
        _invited.Add(new Invited(to, owner, name));
        _answers.Add(new Answer(to, "Invited"));
    }

    // Every player of the test is connected, by their number.
    bool IAccessAnswers.TryFindPlayer(long number, out PlayerId player, out Guid account)
    {
        foreach (var (each, eachAccount) in _accounts)
        {
            if ((long)each.RawValue == number)
            {
                player = each;
                account = eachAccount;
                return true;
            }
        }

        player = default;
        account = Guid.Empty;
        return false;
    }

    // As the server's host does: to their own island (IslandGate), or kicked.
    void IAccessAnswers.SendHome(PlayerId guest, string owner, HomeReason reason)
    {
        _sentHome.Add(new GuestSentHome(guest, owner, reason));
        _gate.SendHome(VisitorOf(guest), owner, reason);
    }

    string IAccessAnswers.NicknameOf(PlayerId player) => _names.GetValueOrDefault(player, "");

    void IAccessAnswers.Refused(PlayerId to, BuildRefusal refusal) => _answers.Add(new Answer(to, refusal.ToString()));

    private Island Island => _sessions.TryFind(Ann, out var session) ? session.Island : throw new InvalidOperationException("Ann is on no island.");

    private IslandSession Session => _sessions.TryFind(Ann, out var session) ? session : throw new InvalidOperationException("Ann is on no island.");

    private Visitor VisitorOf(PlayerId player)
    {
        if (!_visitors.TryGetValue(player, out var visitor))
            _visitors[player] = visitor = new Visitor(player, _accounts[player]);

        return visitor;
    }

    // A guest on the owner's island, as its access lets them on.
    private void Come(PlayerId guest)
    {
        Assert.True(_sessions.TryEnter(guest, _accounts[guest], Owner, out _, out _));
        VisitorOf(guest).Island = Owner;
    }

    private bool IsOnTheIsland(PlayerId player) => _sessions.TryFind(player, out var session) && session.Island.Owner == Owner;

    private List<string> Refusals(PlayerId to) => [.. _answers.Where(answer => answer.To == to && Enum.TryParse<BuildRefusal>(answer.What, out _)).Select(answer => answer.What)];

    private static string Text(Guid account) => account.ToString("D", CultureInfo.InvariantCulture);

    // Who is on the island is IslandPeople's to tell (IslandPeopleTests).
    [Fact]
    public void The_owner_is_told_the_access_with_the_island_and_nobody_else_is()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);

        _access.Ask(Ann, Owner);
        _access.Ask(Bob, _accounts[Bob]);

        Assert.Equal(AccessWire.Public, _shown[Ann].Access);
        Assert.False(_shown[Ann].Arrival);
        Assert.DoesNotContain(_answers, answer => answer.To == Bob);
    }

    [Fact]
    public void Only_the_owner_by_account_changes_the_access_and_it_is_written()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);

        _access.SetAccess(Bob, _accounts[Bob], AccessWire.Private);
        _access.SetAccess(Ann, Guid.NewGuid(), AccessWire.Private);
        _access.SetAccess(Ann, Owner, "open");

        Assert.Equal([nameof(BuildRefusal.NotYours)], Refusals(Bob));
        Assert.Equal([nameof(BuildRefusal.NotYours), nameof(BuildRefusal.Malformed)], Refusals(Ann));
        Assert.Equal(AccessMode.Public, Island.Access);
        Assert.True(IsOnTheIsland(Bob));

        _access.SetAccess(Ann, Owner, AccessWire.Invited);
        Assert.Equal(AccessWire.Invited, _shown[Ann].Access);

        // As the island is read anew from the file, after a restart
        Assert.Equal(AccessMode.Invited, _store.LoadOrCreate(Owner).Access);
    }

    [Fact]
    public void Made_private_with_two_guests_on_it_both_go_home_told_why_and_by_whom()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);
        Come(Carl);

        _access.SetAccess(Ann, Owner, AccessWire.Private);

        Assert.Equal([new GuestSentHome(Bob, "Valen", HomeReason.MadePrivate), new GuestSentHome(Carl, "Valen", HomeReason.MadePrivate)], _sentHome.OrderBy(each => each.Guest.RawValue));
        Assert.False(IsOnTheIsland(Bob));
        Assert.False(IsOnTheIsland(Carl));
        Assert.True(IsOnTheIsland(Ann));
        Assert.Equal(AccessWire.Private, _shown[Ann].Access);
        Assert.False(_sessions.TryEnter(Bob, _accounts[Bob], Owner, out _, out _));
    }

    // Bob's own island cannot be read (the store gave up waiting for it), Carl's is in use: Bob is kicked and stays on
    // the owner's list until he is gone, Carl still goes home, and the owner is told the island is private.
    [Fact]
    public void Made_private_while_one_guests_island_cannot_be_read_the_rest_still_go_home_and_the_owner_is_told()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);
        Come(Carl);
        _sessions.Enter(Dan, _accounts[Dan], _accounts[Carl]);

        using (new HeldFile(DatabasePath))
            _access.SetAccess(Ann, Owner, AccessWire.Private);

        Assert.Equal([Bob, Carl], _sentHome.Select(each => each.Guest));
        Assert.Equal([Bob], _kicked);
        Assert.True(IsOnTheIsland(Bob));
        Assert.True(_sessions.TryFind(Carl, out var carls) && carls.Island.Owner == _accounts[Carl]);
        Assert.Equal(AccessWire.Private, _shown[Ann].Access);
    }

    [Fact]
    public void By_invitation_sends_home_those_not_asked_and_keeps_those_asked()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);
        Come(Carl);
        Session.Asked.Add(_accounts[Carl]);

        _access.SetAccess(Ann, Owner, AccessWire.Invited);

        Assert.Equal([new GuestSentHome(Bob, "Valen", HomeReason.MadeInvited)], _sentHome);
        Assert.True(IsOnTheIsland(Carl));
    }

    [Fact]
    public void A_guest_is_sent_home_by_their_number_and_one_not_on_the_island_is_refused()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);

        _access.SendHome(Ann, Owner, Carl.RawValue);
        _access.SendHome(Ann, Owner, Ann.RawValue);
        _access.SendHome(Bob, _accounts[Bob], Bob.RawValue);
        _access.SendHome(Ann, Owner, Bob.RawValue);

        Assert.Equal([nameof(BuildRefusal.NotOnIsland), nameof(BuildRefusal.NotOnIsland)], Refusals(Ann));
        Assert.Equal([nameof(BuildRefusal.NotYours)], Refusals(Bob));
        Assert.Equal([new GuestSentHome(Bob, "Valen", HomeReason.SentHome)], _sentHome);
        Assert.False(IsOnTheIsland(Bob));
        Assert.True(_sessions.TryEnter(Bob, _accounts[Bob], Owner, out _, out _));
    }

    // The island is let go and read anew from the file each time Bob tries to come back, as after a restart.
    [Fact]
    public void A_barred_guest_goes_home_and_cannot_come_back_after_reconnecting_until_the_bar_is_taken_back()
    {
        _access.SetAccess(Ann, Owner, AccessWire.Public);
        Come(Bob);

        _access.Bar(Ann, Owner, Bob.RawValue);

        Assert.Equal([new GuestSentHome(Bob, "Valen", HomeReason.SentHome)], _sentHome);
        Assert.False(IsOnTheIsland(Bob));
        Assert.Equal([Text(_accounts[Bob])], _shown[Ann].Barred);
        Assert.Equal(["Martin"], _shown[Ann].Names);

        // Everyone leaves, and Bob's game reconnects
        _sessions.Leave(Bob);
        _sessions.Leave(Ann);
        Assert.Equal(0, _sessions.InUse);
        Assert.False(_sessions.TryEnter(Bob, _accounts[Bob], Owner, out _, out var refused));
        Assert.Equal(HomeReason.SentHome, refused);
        Assert.Equal(0, _sessions.InUse);

        _sessions.Enter(Ann, Owner);
        Assert.Equal([new IslandBar(_accounts[Bob], "Martin", _now)], Island.Bars.Values);
        _access.Unbar(Ann, Owner, Text(_accounts[Bob]));
        Assert.Empty(_shown[Ann].Barred);
        _sessions.Leave(Ann);

        Assert.True(_sessions.TryEnter(Bob, _accounts[Bob], Owner, out var again, out _));
        Assert.Empty(again.Island.Bars);
    }

    // The platform gives an account one player id; were there a second on the island, it would go home too.
    [Fact]
    public void A_bar_sends_home_every_connection_of_the_account()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);
        Come(BobAgain);

        _access.Bar(Ann, Owner, Bob.RawValue);

        Assert.Equal([Bob, BobAgain], _sentHome.Select(each => each.Guest));
        Assert.False(IsOnTheIsland(Bob));
        Assert.False(IsOnTheIsland(BobAgain));
        Assert.Single(_shown[Ann].Barred);
    }

    // Carl's game had not said his nickname yet as he was barred: the bar is listed by it once the server learns it.
    [Fact]
    public void A_bar_made_before_the_guests_nickname_was_known_is_listed_by_it_once_the_server_learns_it()
    {
        Island.Access = AccessMode.Public;
        Come(Carl);
        _access.Bar(Ann, Owner, Carl.RawValue);
        Assert.Equal([""], _shown[Ann].Names);

        _access.Named(_accounts[Carl], "Jauffre");

        Assert.Equal(["Jauffre"], _shown[Ann].Names);
        Assert.Equal("Jauffre", Island.Bars[_accounts[Carl]].Nickname);
    }

    // Carl played before under a nickname, and this time was barred before his game said it: the bar is listed by the
    // one the store has, once the store has answered, without the update thread waiting for it.
    [Fact]
    public void A_bar_made_before_the_guests_nickname_was_known_is_listed_by_the_one_their_account_was_last_seen_with()
    {
        _store.SaveNickname(_accounts[Carl], "Jauffre", _now.AddDays(-1));
        Island.Access = AccessMode.Public;
        Come(Carl);
        _access.Bar(Ann, Owner, Carl.RawValue);
        Assert.Equal([""], _shown[Ann].Names);

        _store.Flush();
        _access.Update();

        Assert.Equal(["Jauffre"], _shown[Ann].Names);
    }

    // A player who goes by another nickname since is listed by it, so the owner knows them as others see them now.
    [Fact]
    public void A_bar_is_listed_by_the_nickname_its_account_was_last_seen_with()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);
        _access.Bar(Ann, Owner, Bob.RawValue);

        _store.SaveNickname(_accounts[Bob], "Martin Septim", _now.AddDays(1));

        Assert.Equal("Martin Septim", _store.LoadOrCreate(Owner).Bars[_accounts[Bob]].Nickname);
    }

    [Fact]
    public void An_unbar_of_an_account_not_barred_changes_nothing_and_says_the_bars_as_they_are()
    {
        _access.Unbar(Ann, Owner, Text(Guid.NewGuid()));
        _access.Unbar(Ann, Owner, "not an account");

        Assert.Empty(Refusals(Ann));
        Assert.Equal(2, _answers.Count(answer => answer.What == "Access"));
    }

    [Fact]
    public void Past_the_most_bars_an_island_keeps_another_is_refused_and_the_guest_stays()
    {
        Island.Access = AccessMode.Public;
        for (var each = 0; each < AccessWire.MostBars; each++)
        {
            var account = Guid.NewGuid();
            Island.Bars[account] = new IslandBar(account, "", _now);
        }

        Come(Bob);

        _access.Bar(Ann, Owner, Bob.RawValue);

        Assert.Equal([nameof(BuildRefusal.BarsFull)], Refusals(Ann));
        Assert.True(IsOnTheIsland(Bob));
        Assert.Empty(_sentHome);
    }

    [Fact]
    public void An_arrival_point_the_island_is_too_small_for_now_is_put_back_and_the_owner_told()
    {
        _access.SetArrival(Ann, Owner, new Vector3(5_000f, 0f, 0f), 0f);
        Assert.True(_shown[Ann].Arrival);
        Assert.True(_sessions.TryFind(Ann, out var session));

        Island.Size = "large";
        _access.Resized(session);
        Assert.NotNull(Island.Arrival);

        Island.Size = "small";
        _access.Resized(session);
        Assert.Null(Island.Arrival);
        Assert.False(_shown[Ann].Arrival);
        Assert.Null(_store.LoadOrCreate(Owner).Arrival);
    }

    [Fact]
    public void Arrivals_stand_where_the_owner_stands_looking_their_way_after_a_restart_too_until_reset()
    {
        _access.SetArrival(Ann, Owner, new Vector3(320f, -640f, 450f), -90f);

        Assert.Equal(new ArrivalSpot(new Vector3(320f, -640f, 450f + FlightRules.LandingGap), 270f), Island.Arrival);
        Assert.True(_shown[Ann].Arrival);
        Assert.Equal(Island.Arrival, _store.LoadOrCreate(Owner).Arrival);

        _access.ResetArrival(Ann, Owner);

        Assert.Null(Island.Arrival);
        Assert.False(_shown[Ann].Arrival);
        Assert.Null(_store.LoadOrCreate(Owner).Arrival);
    }

    [Fact]
    public void Arrivals_are_not_set_off_the_island_where_the_server_cannot_see_the_owner_with_no_yaw_or_by_anyone_else()
    {
        _access.SetArrival(Ann, Owner, new Vector3(Shape.HalfSide + IslandShape.Overhang + 1f, 0f, 0f), 0f);
        _access.SetArrival(Ann, Owner, null, 0f);
        _access.SetArrival(Ann, Owner, Vector3.Zero, float.NaN);
        _access.SetArrival(Bob, _accounts[Bob], Vector3.Zero, 0f);

        Assert.Equal([nameof(BuildRefusal.ArrivalOutside), nameof(BuildRefusal.ArrivalOutside), nameof(BuildRefusal.Malformed)], Refusals(Ann));
        Assert.Equal([nameof(BuildRefusal.NotYours)], Refusals(Bob));
        Assert.Null(Island.Arrival);
    }

    // Every arrival is put on the spot and counts as arrived there: one in the slab would stand in stone, one past its
    // edge over the water. Both are in the building room, which reaches under the slab's top and past its edge. The
    // spot is a little over the owner's feet, which may read a hair under the slab's top as they stand on it.
    [Fact]
    public void Arrivals_stand_only_over_the_slab_from_its_top_up_to_the_building_rooms_height()
    {
        var inTheSlab = new Vector3(0f, 0f, -100f);
        var overTheSea = new Vector3(Shape.HalfSide + 100f, 0f, 200f);
        var overTheRoom = new Vector3(0f, 0f, Shape.Height + 1f);
        Assert.True(Shape.Contains(inTheSlab) && Shape.Contains(overTheSea));

        _access.SetArrival(Ann, Owner, inTheSlab, 0f);
        _access.SetArrival(Ann, Owner, overTheSea, 0f);
        _access.SetArrival(Ann, Owner, overTheRoom, 0f);
        Assert.Equal(3, Refusals(Ann).Count(refusal => refusal == nameof(BuildRefusal.ArrivalOutside)));
        Assert.Null(Island.Arrival);

        var onTheTopAtItsCorner = new Vector3(Shape.HalfSide, -Shape.HalfSide, 0f);
        _access.SetArrival(Ann, Owner, onTheTopAtItsCorner, 0f);
        Assert.Equal(onTheTopAtItsCorner with { Z = FlightRules.LandingGap }, Island.Arrival?.Position);

        _access.SetArrival(Ann, Owner, new Vector3(0f, 0f, -1f), 0f);
        Assert.Equal(FlightRules.LandingGap - 1f, Island.Arrival?.Position.Z);

        _access.SetArrival(Ann, Owner, new Vector3(0f, 0f, Shape.Height - FlightRules.LandingGap), 0f);
        Assert.Equal(Shape.Height, Island.Arrival?.Position.Z);
        Assert.Equal(3, Refusals(Ann).Count);
    }

    // An island at a location has no slab: the land is its ground, and lies lower in places than the spot the island is
    // measured from. Arrivals may stand there, down to the building room's depth, and still not past the island's edge.
    [Fact]
    public void On_an_island_with_no_slab_arrivals_stand_on_the_land_down_to_the_building_rooms_depth()
    {
        Island.Location = "kvatch";
        var downTheHill = new Vector3(2_000f, 0f, -900f);

        _access.SetArrival(Ann, Owner, downTheHill, 0f);
        Assert.Equal(downTheHill with { Z = -900f + FlightRules.LandingGap }, Island.Arrival?.Position);

        _access.SetArrival(Ann, Owner, new Vector3(0f, 0f, -Shape.Depth - 100f), 0f);
        _access.SetArrival(Ann, Owner, new Vector3(Shape.HalfSide + 100f, 0f, 0f), 0f);
        Assert.Equal([nameof(BuildRefusal.ArrivalOutside), nameof(BuildRefusal.ArrivalOutside)], Refusals(Ann));
        Assert.Equal(-900f + FlightRules.LandingGap, Island.Arrival?.Position.Z);
    }

    [Fact]
    public void A_new_island_is_private_with_no_bars_and_arrivals_over_the_middle_of_the_slab()
    {
        var island = _store.LoadOrCreate(Guid.NewGuid());

        Assert.Equal(AccessMode.Private, island.Access);
        Assert.Null(island.Arrival);
        Assert.Empty(island.Bars);
    }

    private string OwnerText => Text(Owner);

    // The plan's "Done when": an invitation accepted brings the player on while the owner is there. It waits five minutes
    // in their list, and once it ends lets on nobody who has not come by then.
    [Fact]
    public void An_invitation_lets_its_player_on_while_the_owner_is_there_and_waits_in_their_list_until_it_ends()
    {
        Island.Access = AccessMode.Invited;

        _access.Invite(Ann, Owner, Bob.RawValue);
        _access.Invite(Ann, Owner, Carl.RawValue);

        Assert.Equal([new Invited(Bob, OwnerText, "Valen"), new Invited(Carl, OwnerText, "Valen")], _invited);
        Assert.Equal([Owner], _access.InvitationsTo(_accounts[Bob]).Select(each => each.Owner));
        Assert.False(_sessions.TryEnter(Dan, _accounts[Dan], Owner, out _, out _));
        Come(Bob);

        _now += IslandAccess.InvitationWait;
        _access.Update();

        Assert.Empty(_access.InvitationsTo(_accounts[Bob]));
        Assert.Empty(_access.InvitationsTo(_accounts[Carl]));
        Assert.True(Session.Keeps(Bob, _accounts[Bob]));
        Assert.False(_sessions.TryEnter(Carl, _accounts[Carl], Owner, out _, out _));
    }

    // Bob came by invitation and was still on the island as it ended: he stays while he is there, his next load too. Once
    // he left (home, or his game reconnected), the island lets him on only as it lets anyone on: an hour later, with no
    // invitation, it does not.
    [Fact]
    public void One_who_stayed_past_their_invitation_is_refused_once_they_left()
    {
        Island.Access = AccessMode.Invited;
        _access.Invite(Ann, Owner, Bob.RawValue);
        Come(Bob);

        _now += IslandAccess.InvitationWait;
        _access.Update();
        Assert.True(_sessions.TryEnter(Bob, _accounts[Bob], Owner, out _, out _));

        _sessions.Leave(Bob);
        _now += TimeSpan.FromHours(1);

        Assert.False(_sessions.TryEnter(Bob, _accounts[Bob], Owner, out _, out var refused));
        Assert.Equal(HomeReason.MadeInvited, refused);
        Assert.Empty(Session.Asked);
    }

    // Made by invitation while he stays past his invitation, Bob stays: he counts as one invited while he is on it.
    [Fact]
    public void One_who_stays_past_their_invitation_is_not_sent_home_by_a_change_to_by_invitation()
    {
        Island.Access = AccessMode.Public;
        _access.Invite(Ann, Owner, Bob.RawValue);
        Come(Bob);
        Come(Carl);
        _now += IslandAccess.InvitationWait;
        _access.Update();

        _access.SetAccess(Ann, Owner, AccessWire.Invited);

        Assert.Equal([new GuestSentHome(Carl, "Valen", HomeReason.MadeInvited)], _sentHome);
        Assert.True(IsOnTheIsland(Bob));
    }

    // The island was let go and read anew since the owner invited: their invitations still let their players on.
    [Fact]
    public void An_invitation_outlasts_the_island_being_let_go_while_it_waits()
    {
        _access.SetAccess(Ann, Owner, AccessWire.Invited);
        _access.Invite(Ann, Owner, Bob.RawValue);
        _sessions.Leave(Ann);

        _sessions.Enter(Ann, Owner);
        _access.Ask(Ann, Owner);

        Assert.True(_sessions.TryEnter(Bob, _accounts[Bob], Owner, out _, out _));
    }

    [Fact]
    public void Nobody_is_invited_onto_a_private_island_nor_one_not_connected_and_only_the_owner_invites()
    {
        _access.Invite(Ann, Owner, Bob.RawValue);
        Island.Access = AccessMode.Public;
        _access.Invite(Ann, Owner, 99);
        _access.Invite(Ann, Owner, Ann.RawValue);
        Come(Bob);
        _access.Invite(Bob, _accounts[Bob], Carl.RawValue);

        Assert.Equal([nameof(BuildRefusal.IslandPrivate), nameof(BuildRefusal.NotOnline), nameof(BuildRefusal.NotOnline)], Refusals(Ann));
        Assert.Equal([nameof(BuildRefusal.NotYours)], Refusals(Bob));
        Assert.Empty(_invited);
    }

    // Asked again while their line is still up, a player is not told again; later they are. The owner asked a barred
    // account by name: the bar is taken back.
    [Fact]
    public void An_invitation_asked_again_is_said_once_a_line_and_takes_back_a_bar()
    {
        Island.Access = AccessMode.Public;
        Island.Bars[_accounts[Bob]] = new IslandBar(_accounts[Bob], "Martin", _now);

        _access.Invite(Ann, Owner, Bob.RawValue);
        _now += IslandAccess.InvitationLine / 2;
        _access.Invite(Ann, Owner, Bob.RawValue);
        _now += IslandAccess.InvitationLine;
        _access.Invite(Ann, Owner, Bob.RawValue);

        Assert.Equal(2, _invited.Count);
        Assert.Single(_access.InvitationsTo(_accounts[Bob]));
        Assert.Empty(Island.Bars);
        Assert.Empty(_store.LoadOrCreate(Owner).Bars);
    }

    [Fact]
    public void Made_private_ends_every_invitation_of_the_island()
    {
        Island.Access = AccessMode.Invited;
        _access.Invite(Ann, Owner, Bob.RawValue);

        _access.SetAccess(Ann, Owner, AccessWire.Private);
        _access.SetAccess(Ann, Owner, AccessWire.Invited);

        Assert.Empty(_access.InvitationsTo(_accounts[Bob]));
        Assert.False(_sessions.TryEnter(Bob, _accounts[Bob], Owner, out _, out _));
    }

    // Kept with the island, under the nickname the account was last seen with, and taken off by the account's text
    // whether connected or not.
    [Fact]
    public void A_co_builder_is_kept_with_the_island_and_taken_off_by_their_account()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);

        _access.SetCoBuilder(Ann, Owner, Bob.RawValue, on: true);

        Assert.Equal([_accounts[Bob]], Island.CoBuilders.Keys);
        Assert.True(Session.MayBuild(_accounts[Bob]));
        _store.SaveNickname(_accounts[Bob], "Martin Septim", _now);
        Assert.Equal("Martin Septim", _store.LoadOrCreate(Owner).CoBuilders[_accounts[Bob]].Nickname);

        _access.RemoveCoBuilder(Ann, Owner, Text(_accounts[Bob]));

        Assert.Empty(Island.CoBuilders);
        Assert.False(Session.MayBuild(_accounts[Bob]));
        Assert.Empty(_store.LoadOrCreate(Owner).CoBuilders);
    }

    // On for an island as it is made; off, kept with the island and told to the owner. Nobody else changes it.
    [Fact]
    public void Whether_co_builders_build_while_the_owner_is_away_is_the_owners_to_say_and_is_kept_with_the_island()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);
        Assert.True(Island.CoBuildersAlone);

        _access.SetCoBuildersAlone(Bob, _accounts[Bob], alone: false);
        Assert.True(Island.CoBuildersAlone);
        Assert.Equal([nameof(BuildRefusal.NotYours)], Refusals(Bob));

        _access.SetCoBuildersAlone(Ann, Owner, alone: false);
        Assert.False(Island.CoBuildersAlone);
        Assert.False(_shown[Ann].CoBuildersAlone);
        Assert.False(_store.LoadOrCreate(Owner).CoBuildersAlone);

        _access.SetCoBuildersAlone(Ann, Owner, alone: true);
        Assert.True(_shown[Ann].CoBuildersAlone);
        Assert.True(_store.LoadOrCreate(Owner).CoBuildersAlone);
    }

    [Fact]
    public void Only_the_owner_lets_build_a_player_on_the_island_and_past_the_most_co_builders_another_is_refused()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);
        Come(Carl);
        _access.SetCoBuilder(Bob, _accounts[Bob], Carl.RawValue, on: true);
        _access.SetCoBuilder(Ann, Owner, 99, on: true);
        for (var each = 0; each < VisitWire.MostCoBuilders; each++)
        {
            var account = Guid.NewGuid();
            Island.CoBuilders[account] = new IslandCoBuilder(account, "", _now);
        }

        _access.SetCoBuilder(Ann, Owner, Carl.RawValue, on: true);

        Assert.Equal([nameof(BuildRefusal.NotYours)], Refusals(Bob));
        Assert.Equal([nameof(BuildRefusal.NotOnIsland), nameof(BuildRefusal.CoBuildersFull)], Refusals(Ann));
        Assert.False(Island.CoBuilders.ContainsKey(_accounts[Carl]));
    }

    // As a bar names one: a connected player who is not on the island, the owner themselves, and one barred (who is never
    // on it) are not let build, nor taken off by their number.
    [Fact]
    public void Only_a_player_on_the_island_is_let_build_by_their_number()
    {
        Island.Access = AccessMode.Public;
        Island.Bars[_accounts[Dan]] = new IslandBar(_accounts[Dan], "Dar-Ma", _now);

        _access.SetCoBuilder(Ann, Owner, Carl.RawValue, on: true);
        _access.SetCoBuilder(Ann, Owner, Ann.RawValue, on: true);
        _access.SetCoBuilder(Ann, Owner, Dan.RawValue, on: true);
        _access.SetCoBuilder(Ann, Owner, Carl.RawValue, on: false);

        Assert.Equal(4, Refusals(Ann).Count(refusal => refusal == nameof(BuildRefusal.NotOnIsland)));
        Assert.Empty(Island.CoBuilders);
        Assert.Empty(_store.LoadOrCreate(Owner).CoBuilders);
        Assert.Single(Island.Bars);
    }

    // By invitation lets co-builders on while the owner is there. One no longer let build stays as one invited while on
    // the island: they came as a co-builder, and their next load does not send them home. Once they left, they come
    // back only as anyone does.
    [Fact]
    public void A_co_builder_comes_by_invitation_and_stays_when_no_longer_let_build_until_they_leave()
    {
        Island.Access = AccessMode.Invited;
        Island.CoBuilders[_accounts[Bob]] = new IslandCoBuilder(_accounts[Bob], "Martin", _now);
        Come(Bob);

        _access.SetCoBuilder(Ann, Owner, Bob.RawValue, on: false);

        Assert.Empty(Island.CoBuilders);
        Assert.True(Session.Keeps(Bob, _accounts[Bob]));
        Assert.True(_sessions.TryEnter(Bob, _accounts[Bob], Owner, out _, out _));

        _sessions.Leave(Bob);

        Assert.False(_sessions.TryEnter(Bob, _accounts[Bob], Owner, out _, out _));
    }

    [Fact]
    public void A_bar_ends_the_accounts_invitation_and_its_building()
    {
        Island.Access = AccessMode.Public;
        Come(Bob);
        _access.Invite(Ann, Owner, Bob.RawValue);
        _access.SetCoBuilder(Ann, Owner, Bob.RawValue, on: true);

        _access.Bar(Ann, Owner, Bob.RawValue);

        Assert.Empty(_access.InvitationsTo(_accounts[Bob]));
        Assert.Empty(Island.CoBuilders);
        Assert.Empty(_store.LoadOrCreate(Owner).CoBuilders);
        Assert.False(IsOnTheIsland(Bob));
    }

    // What went to a game: to whom, and what (a refusal by name).
    private readonly record struct Answer(PlayerId To, string What);

    // The access an owner was shown.
    private readonly record struct ShownAccess(string Access, bool Arrival, string[] Barred, string[] Names, bool CoBuildersAlone);

    // A player told they are invited, by whose account and name.
    private readonly record struct Invited(PlayerId To, string Owner, string Name);

    // A guest sent home, by whose name and why.
    private readonly record struct GuestSentHome(PlayerId Guest, string Owner, HomeReason Reason);
}
