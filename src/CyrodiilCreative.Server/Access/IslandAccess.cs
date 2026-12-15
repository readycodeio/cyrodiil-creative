using System.Globalization;
using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Players;
using CyrodiilCreative.Server.Accounts;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Access;

// What the server tells the games of an island's access (CreativeContracts), and what it needs of the connection.
internal interface IAccessAnswers
{
    // Who may come onto the island, to its owner: an AccessWire key, whether arrivals stand where the owner set, the
    // accounts barred with their nicknames, the newest bar first, and whether its co-builders build while the owner is
    // away.
    void ShowAccess(PlayerId to, long island, string access, bool arrival, string[] barred, string[] names, bool coBuildersAlone);

    // The guest goes to their own island, and is told why there with the owner's nickname (IslandGate.SendHome). They
    // are on it once this returns, or were kicked where it could not be read or entered: it does not throw for that.
    void SendHome(PlayerId guest, string owner, HomeReason reason);

    // The player was invited onto the island of this owner (the account's GUID text), who goes by this nickname.
    void Invited(PlayerId to, string owner, string name);

    // A connected player by the platform's number for them, with their account: false for none.
    bool TryFindPlayer(long number, out PlayerId player, out Guid account);

    // The nickname a connected player goes by, empty while the server does not know it.
    string NicknameOf(PlayerId player);

    void Refused(PlayerId to, BuildRefusal refusal);
}

// An owner asked an account onto their island: by the nickname the owner went by then, until when it waits in the
// invited player's list, and when the invited player was last told.
internal readonly record struct Invitation(Guid Owner, string OwnerName, Guid Invitee, DateTimeOffset Until, DateTimeOffset ToldAt);

// Who may come onto each island and build on it, its owner's alone to say (by account): nobody else, those invited
// while the owner is on it and its co-builders (while the owner is away too, unless the owner turns that off), or
// anyone; who of those on it goes home, and whose account may not come
// again; who builds on it with the owner; where arrivals stand. A change of access sends home everyone it no longer lets
// stay (IslandSession.Keeps; every way onto an island asks IslandSession.Admits). The owner's game is told the access
// with the island and after each change; who is on the island and who builds on it is IslandPeople's to tell. A bar is
// listed by the nickname its account was last seen with, as the store keeps it (accounts). A backup never touches any
// of it. Update thread only.
internal sealed class IslandAccess(IslandSessions sessions, IslandStore store, IslandShape usual, IAccessAnswers answers, Func<DateTimeOffset>? clock = null)
{
    // How long an invitation waits, and how long after the invited player was told they are not told again: their line
    // is up that long.
    public static readonly TimeSpan InvitationWait = TimeSpan.FromSeconds(VisitWire.InvitationSeconds);

    public static readonly TimeSpan InvitationLine = TimeSpan.FromSeconds(VisitWire.InvitationLineSeconds);

    // The most invitations of one owner that wait at once: one past them ends the oldest.
    public const int MostInvitations = 16;

    // A bar made while its player's nickname was not known, and the store's read of the one its account was last seen
    // with.
    private sealed record Naming(IslandSession Session, Guid Account, Task<string?> Read);

    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    private readonly List<Naming> _naming = [];

    private readonly List<Invitation> _invitations = [];

    // The owner's game asks for its island: it is told the access, and the island's invitations that still wait let
    // their accounts on again (the island may have been let go and read anew since). Anyone else is told nothing.
    public void Ask(PlayerId player, Guid account)
    {
        if (!sessions.TryFind(player, out var session) || session.Island.Owner != account)
            return;

        var now = _clock();
        foreach (var invitation in _invitations)
        {
            if (invitation.Owner == account && invitation.Until > now)
                session.Asked.Add(invitation.Invitee);
        }

        Show(player, session.Island);
    }

    // The invitations that wait for this account, the newest first.
    public IReadOnlyList<Invitation> InvitationsTo(Guid account)
    {
        var now = _clock();
        return [.. _invitations.Where(each => each.Invitee == account && each.Until > now).OrderByDescending(each => each.Until)];
    }

    // The server learned the nickname a connected player goes by and wrote it as their account's last: a bar or a
    // co-builder of the account on an island in use is listed by it from now, and the island's owner, if on it, is told.
    // An island of theirs in use is named by it.
    public void Named(Guid account, string nickname)
    {
        foreach (var session in sessions.All)
        {
            var island = session.Island;
            if (island.Owner == account)
                island.OwnerName = nickname;

            if (island.CoBuilders.TryGetValue(account, out var builder) && builder.Nickname != nickname)
                island.CoBuilders[account] = builder with { Nickname = nickname };

            if (island.Bars.TryGetValue(account, out var bar) && bar.Nickname != nickname)
            {
                island.Bars[account] = bar with { Nickname = nickname };
                ShowOwner(session);
            }
        }
    }

    // Takes the names the store read for bars, and ends the invitations whose time is up. Every tick.
    public void Update()
    {
        if (_naming.Count > 0)
            TakeNames();

        if (_invitations.Count == 0)
            return;

        var now = _clock();
        for (var at = _invitations.Count - 1; at >= 0; at--)
        {
            if (_invitations[at].Until <= now)
                End(at);
        }
    }

    // Everyone the new access does not let on goes home, told why. One whose own island cannot be read is kicked
    // instead (IAccessAnswers.SendHome does not throw for it), and the rest still go, and the owner is told. Private ends
    // the island's invitations.
    public void SetAccess(PlayerId owner, Guid account, string? key)
    {
        if (!TryFindOwn(owner, account, out var session))
            return;

        if (!AccessWire.TryRead(key, out var mode))
        {
            answers.Refused(owner, BuildRefusal.Malformed);
            return;
        }

        var island = session.Island;
        if (island.Access != mode)
        {
            island.Access = mode;
            store.SaveAccess(island.Id, mode);
            if (mode == AccessMode.Private)
            {
                for (var at = _invitations.Count - 1; at >= 0; at--)
                {
                    if (_invitations[at].Owner == account)
                        _invitations.RemoveAt(at);
                }

                session.Asked.Clear();
            }

            var reason = mode == AccessMode.Private ? HomeReason.MadePrivate : HomeReason.MadeInvited;
            var name = answers.NicknameOf(owner);
            foreach (var guest in session.Guests.ToList())
            {
                if (session.TryFindAccount(guest, out var guestAccount) && !session.Keeps(guest, guestAccount))
                    answers.SendHome(guest, name, reason);
            }
        }

        Show(owner, island);
    }

    public void SendHome(PlayerId owner, Guid account, long player)
    {
        if (TryFindOwn(owner, account, out var session) && TryFindGuest(owner, session, player, out var guest, out _))
            answers.SendHome(guest, answers.NicknameOf(owner), HomeReason.SentHome);
    }

    // Sent home as by SendHome, and their account may not come onto the island again until the bar is taken back: its
    // invitation ends, and it no longer builds there. Any other connection of the account on the island goes home with
    // them: the platform gives an account one player id, so there is none, and a second would otherwise stay on an
    // island that bars it.
    public void Bar(PlayerId owner, Guid account, long player)
    {
        if (!TryFindOwn(owner, account, out var session) || !TryFindGuest(owner, session, player, out var guest, out var barred))
            return;

        var island = session.Island;
        if (!island.Bars.ContainsKey(barred) && island.Bars.Count >= AccessWire.MostBars)
        {
            answers.Refused(owner, BuildRefusal.BarsFull);
            return;
        }

        // While the server has not learned the player's nickname, the store reads the one their account was last seen
        // with, without the update thread waiting (TakeNames).
        var bar = new IslandBar(barred, answers.NicknameOf(guest), _clock());
        island.Bars[barred] = bar;
        if (bar.Nickname.Length == 0)
            _naming.Add(new Naming(session, barred, store.LoadNickname(barred)));

        session.Asked.Remove(barred);
        _invitations.RemoveAll(each => each.Owner == account && each.Invitee == barred);
        if (island.CoBuilders.Remove(barred))
            store.DeleteCoBuilder(island.Id, barred);

        store.SaveBar(island.Id, bar);
        var name = answers.NicknameOf(owner);
        foreach (var each in session.Guests.ToList())
        {
            if (session.TryFindAccount(each, out var eachAccount) && eachAccount == barred)
                answers.SendHome(each, name, HomeReason.SentHome);
        }

        Show(owner, island);
    }

    // A bar taken back already is no refusal: the owner's game is told the bars as they are.
    public void Unbar(PlayerId owner, Guid account, string? barred)
    {
        if (!TryFindOwn(owner, account, out var session))
            return;

        var island = session.Island;
        if (Guid.TryParse(barred, CultureInfo.InvariantCulture, out var each) && island.Bars.Remove(each))
            store.DeleteBar(island.Id, each);

        Show(owner, island);
    }

    // The owner, on their island, asks a connected player onto it, by their number. The invitation waits in that
    // player's list (InvitationWait) and lets their account on while the island is by invitation and the owner is on it;
    // the player is told, once in InvitationLine however often they are asked. A bar of the account is taken back: the
    // owner asked them by name. Not onto a private island, which lets nobody on.
    public void Invite(PlayerId owner, Guid account, long player)
    {
        if (!TryFindOwn(owner, account, out var session))
            return;

        var island = session.Island;
        if (island.Access == AccessMode.Private)
        {
            answers.Refused(owner, BuildRefusal.IslandPrivate);
            return;
        }

        if (!answers.TryFindPlayer(player, out var invited, out var invitee) || invitee == account)
        {
            answers.Refused(owner, BuildRefusal.NotOnline);
            return;
        }

        if (island.Bars.Remove(invitee))
        {
            store.DeleteBar(island.Id, invitee);
            Show(owner, island);
        }

        var now = _clock();
        var name = answers.NicknameOf(owner);
        session.Asked.Add(invitee);
        var at = _invitations.FindIndex(each => each.Owner == account && each.Invitee == invitee);
        if (at >= 0)
        {
            var was = _invitations[at];
            var told = now - was.ToldAt < InvitationLine;
            _invitations[at] = was with { OwnerName = name, Until = now + InvitationWait, ToldAt = told ? was.ToldAt : now };
            if (told)
                return;
        }
        else
        {
            var waiting = _invitations.Where(each => each.Owner == account).ToList();
            if (waiting.Count >= MostInvitations)
                End(_invitations.IndexOf(waiting.MinBy(each => each.Until)));

            _invitations.Add(new Invitation(account, name, invitee, now + InvitationWait, now));
        }

        answers.Invited(invited, account.ToString("D", CultureInfo.InvariantCulture), name);
    }

    // The owner lets a player on the island build on it, or no longer, by their number, as a bar
    // names one: the owner lets build someone they see there. One no longer let build stays on the island as one invited
    // until they leave it: they came as a co-builder.
    public void SetCoBuilder(PlayerId owner, Guid account, long player, bool on)
    {
        if (!TryFindOwn(owner, account, out var session) || !TryFindGuest(owner, session, player, out var other, out var builder))
            return;

        var island = session.Island;
        if (!on)
        {
            Unbuild(session, builder);
            Show(owner, island);
            return;
        }

        if (!island.CoBuilders.ContainsKey(builder))
        {
            if (island.CoBuilders.Count >= VisitWire.MostCoBuilders)
            {
                answers.Refused(owner, BuildRefusal.CoBuildersFull);
                return;
            }

            var added = new IslandCoBuilder(builder, answers.NicknameOf(other), _clock());
            island.CoBuilders[builder] = added;
            store.SaveCoBuilder(island.Id, added);
        }

        Show(owner, island);
    }

    // The island's co-builders build while its owner is away, or only while the owner is on it. The owner is on it as
    // they change it, so nobody's building ends now: it does as the owner leaves, if it is off by then (IslandPeople).
    public void SetCoBuildersAlone(PlayerId owner, Guid account, bool alone)
    {
        if (!TryFindOwn(owner, account, out var session))
            return;

        var island = session.Island;
        if (island.CoBuildersAlone != alone)
        {
            island.CoBuildersAlone = alone;
            store.SaveCoBuildersAlone(island.Id, alone);
        }

        Show(owner, island);
    }

    // A co-builder taken off the island's list by the account's text, as IslandCoBuilders said it: connected or not.
    // One no longer on the list is no refusal.
    public void RemoveCoBuilder(PlayerId owner, Guid account, string? builder)
    {
        if (!TryFindOwn(owner, account, out var session))
            return;

        if (Guid.TryParse(builder, CultureInfo.InvariantCulture, out var each))
            Unbuild(session, each);

        Show(owner, session.Island);
    }

    // Arrivals stand where the owner's character stands, which the server read at its feet: in the island's own
    // measures, null where it could not see the character. The spot is a little over the feet, where a flyer lands
    // (FlightRules.LandingGap), so feet on the slab's top are taken there even as they read a hair under it, and no
    // arrival starts in the floor. Only over the slab (IslandShape.IsArrivalSpot): every arrival is put there and
    // counts as arrived, so a spot in the slab or over the water would hold everyone there. On an island with no slab
    // (IslandLocations) the land lies lower in places, and the spot may too, down to the building room's depth. The
    // yaw is the way the owner's view looks, the game's to say.
    public void SetArrival(PlayerId owner, Guid account, Vector3? standsAt, float yaw)
    {
        if (!TryFindOwn(owner, account, out var session))
            return;

        if (!float.IsFinite(yaw))
        {
            answers.Refused(owner, BuildRefusal.Malformed);
            return;
        }

        var overFeet = standsAt + new Vector3(0f, 0f, FlightRules.LandingGap);
        var island = session.Island;
        if (overFeet is not { } at || !IsArrivalSpot(island, at))
        {
            answers.Refused(owner, BuildRefusal.ArrivalOutside);
            return;
        }

        island.Arrival = new ArrivalSpot(at, (yaw % 360f + 360f) % 360f);
        store.SaveArrival(island.Id, island.Arrival);
        Show(owner, island);
    }

    public void ResetArrival(PlayerId owner, Guid account)
    {
        if (!TryFindOwn(owner, account, out var session))
            return;

        var island = session.Island;
        if (island.Arrival is not null)
        {
            island.Arrival = null;
            store.SaveArrival(island.Id, null);
        }

        Show(owner, island);
    }

    // The island is smaller or larger: a spot the owner set that is no longer over it is put back, and the owner told.
    public void Resized(IslandSession session)
    {
        var island = session.Island;
        if (island.Arrival is not { } set || IsArrivalSpot(island, set.Position))
            return;

        island.Arrival = null;
        store.SaveArrival(island.Id, null);
        ShowOwner(session);
    }

    private bool IsArrivalSpot(Island island, Vector3 at) => IslandSizes.Of(usual, island.Size).IsArrivalSpot(at, IslandLocations.HasSlab(island.Location));

    // One on the island stays on it as one invited until they leave it.
    private void Unbuild(IslandSession session, Guid builder)
    {
        var island = session.Island;
        if (!island.CoBuilders.Remove(builder))
            return;

        store.DeleteCoBuilder(island.Id, builder);
        session.LetStay(builder);
    }

    // An invitation ends: its account is no longer let on by it. A player of it on the island stays on it until they
    // leave it, and is let on again only as anyone is.
    private void End(int at)
    {
        var invitation = _invitations[at];
        _invitations.RemoveAt(at);
        if (!sessions.TryFindOf(invitation.Owner, out var session))
            return;

        session.Asked.Remove(invitation.Invitee);
        session.LetStay(invitation.Invitee);
    }

    // The owner on their own island, by account: the island's settings are nobody else's.
    private bool TryFindOwn(PlayerId owner, Guid account, out IslandSession session)
    {
        if (sessions.TryFind(owner, out var found) && found.Island.Owner == account)
        {
            session = found;
            return true;
        }

        session = null!;
        answers.Refused(owner, BuildRefusal.NotYours);
        return false;
    }

    // Someone on the owner's island who is not its owner, by their number for the platform.
    private bool TryFindGuest(PlayerId owner, IslandSession session, long player, out PlayerId guest, out Guid account)
    {
        foreach (var each in session.Guests)
        {
            if (each.RawValue == player && session.TryFindAccount(each, out account))
            {
                guest = each;
                return true;
            }
        }

        guest = default;
        account = default;
        answers.Refused(owner, BuildRefusal.NotOnIsland);
        return false;
    }

    // The names the store has read for bars made while their player's nickname was not known. One the server learned
    // since (Named) stays, and a read that failed leaves the bar as it is: the next read of the island names it.
    private void TakeNames()
    {
        for (var at = _naming.Count - 1; at >= 0; at--)
        {
            var (session, account, read) = _naming[at];
            if (!read.IsCompleted)
                continue;

            _naming.RemoveAt(at);
            if (read.IsCompletedSuccessfully && read.Result is { Length: > 0 } nickname
                && session.Island.Bars.TryGetValue(account, out var bar) && bar.Nickname.Length == 0)
            {
                session.Island.Bars[account] = bar with { Nickname = Nicknames.Clean(nickname) };
                ShowOwner(session);
            }
        }
    }

    // The island's access to its owner, if they are on it.
    private void ShowOwner(IslandSession session)
    {
        foreach (var each in session.Visitors)
        {
            if (session.TryFindAccount(each, out var account) && account == session.Island.Owner)
                Show(each, session.Island);
        }
    }

    private void Show(PlayerId owner, Island island)
    {
        var bars = island.Bars.Values.OrderByDescending(bar => bar.BarredAt).ToList();
        answers.ShowAccess(owner, island.Id, AccessWire.Write(island.Access), island.Arrival is not null,
            [.. bars.Select(bar => bar.Account.ToString("D", CultureInfo.InvariantCulture))], [.. bars.Select(bar => bar.Nickname)], island.CoBuildersAlone);
    }
}
