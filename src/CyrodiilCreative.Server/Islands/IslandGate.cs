using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using Microsoft.Extensions.Logging;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Islands;

// Who goes onto which island, for the host (IslandHost): the island a player is to be on if its access lets them on
// it, else their own; a visit to another's island and the way back; sending a player home; and everyone on an island
// going with it as it moves to another location. In this order: the
// island they go to is read before they leave the one they are on, so a read that fails leaves them on it, on its
// owner's list, where Send home and Bar still reach them; what they are told is set once they are on their way; and a
// player the store or the platform cannot put on their own island is kicked, since the island they stand on no longer
// lets them on. Update thread only.
internal sealed class IslandGate(IslandSessions sessions, IslandWorlds worlds, Func<Guid, string> nicknameOf, Action<PlayerId> kick, ILogger logger)
{
    // The island the visitor is to be on (Visitor.Island) if its access lets them on it, every way onto an island asks
    // (IslandSessions.TryEnter); else their own, which always does. One who was on another's island goes home as one
    // sent there, and is told why once their game is home. Their island's world is the caller's to put them in. A
    // read of their own island that fails throws, as IslandSessions.Enter does, and leaves them where they were.
    public IslandSession Enter(Visitor visitor)
    {
        if (sessions.TryEnter(visitor.Id, visitor.Account, visitor.Island, out var session, out var refused))
            return session;

        var owner = visitor.Island;
        var elsewhere = sessions.TryFind(visitor.Id, out var current) && current.Island.Owner != visitor.Account;
        var home = sessions.Enter(visitor.Id, visitor.Account);
        visitor.Island = visitor.Account;
        if (elsewhere)
            OnTheWayHome(visitor, nicknameOf(owner), refused);

        return home;
    }

    // The visitor goes to the island of this owner, if it lets them on and has room, and its world, which the platform
    // follows with a reload of their game: they arrive where its arrivals stand. Refused, or where the island cannot be
    // read, they stay where they are, and the refusal says why. Their own island is the way home (GoHome).
    public BuildRefusal Visit(Visitor visitor, Guid owner)
    {
        if (owner == visitor.Account)
            return GoHome(visitor);

        if (sessions.TryFind(visitor.Id, out var current) && current.Island.Owner == owner)
            return BuildRefusal.None;

        IslandSession? session;
        EntryRefusal refused;
        try
        {
            if (!sessions.TryCome(visitor.Id, visitor.Account, owner, out session, out refused))
            {
                return refused switch
                {
                    EntryRefusal.Crowded => BuildRefusal.IslandCrowded,
                    EntryRefusal.NoIsland => BuildRefusal.NoSuchIsland,
                    _ => BuildRefusal.IslandClosed,
                };
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] {Player} was to visit the island of {Owner}, which could not be read: they stay where they are.", visitor.Id, owner);
            return BuildRefusal.IslandUnread;
        }

        visitor.Island = owner;
        Go(visitor, session, "visits");
        return BuildRefusal.None;
    }

    // The visitor goes back to their own island and its world. Where it cannot be read they stay where they are.
    public BuildRefusal GoHome(Visitor visitor)
    {
        if (sessions.TryFind(visitor.Id, out var current) && current.Island.Owner == visitor.Account)
            return BuildRefusal.None;

        IslandSession home;
        try
        {
            home = sessions.Enter(visitor.Id, visitor.Account);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] {Player} was to go home, and their island could not be read: they stay where they are.", visitor.Id);
            return BuildRefusal.IslandUnread;
        }

        visitor.Island = visitor.Account;
        Go(visitor, home, "goes home to");
        return BuildRefusal.None;
    }

    // To their own island and its world, which the platform follows with a reload of their game. They arrive where their
    // island's arrivals stand, and are told why, with the owner's nickname, once their game is home.
    public void SendHome(Visitor visitor, string owner, HomeReason reason)
    {
        var from = sessions.TryFind(visitor.Id, out var left) ? left.Island.Id : 0;
        IslandSession home;
        try
        {
            home = sessions.Enter(visitor.Id, visitor.Account);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] {Player} was to be sent home from island #{Island}, and their own could not be read, kicking.", visitor.Id, from);
            kick(visitor.Id);
            return;
        }

        visitor.Island = visitor.Account;
        OnTheWayHome(visitor, owner, reason);
        if (worlds.Enter(visitor.Id, home) == WorldEntry.Refused)
        {
            logger.LogError("[CyrodiilCreative] {Player} was sent home from island #{Island} and has no world for their own, kicking.", visitor.Id, from);
            kick(visitor.Id);
            return;
        }

        logger.LogInformation("[CyrodiilCreative] {Player} was sent home from island #{Island} ({Reason}).", visitor.Id, from, reason);
    }

    // The island moved to another location (IslandMoves): it gets a world anew, and each of these, who are on it, goes
    // along as on a visit. The platform reloads their games, and at their next pawn they arrive where its arrivals stand
    // now. Until then they build nothing: their games still show the island where it stood.
    public void Travel(IslandSession session, IReadOnlyCollection<Visitor> visitors)
    {
        worlds.Renew(session);
        foreach (var visitor in visitors)
            Go(visitor, session, "moves with");
    }

    // On the island now, and into its world: at their next pawn they arrive where its arrivals stand, wherever their
    // character stood. One the platform will not put in it is kicked: the island they stood on has them no more.
    private void Go(Visitor visitor, IslandSession session, string how)
    {
        visitor.ChangedIsland = true;
        visitor.SentHome = null;
        visitor.Arrival = null;
        if (worlds.Enter(visitor.Id, session) == WorldEntry.Refused)
        {
            logger.LogError("[CyrodiilCreative] {Player} has no world for island #{Island}, kicking.", visitor.Id, session.Island.Id);
            kick(visitor.Id);
            return;
        }

        logger.LogInformation("[CyrodiilCreative] {Player} {How} island #{Island}.", visitor.Id, how, session.Island.Id);
    }

    // At their next pawn they arrive where their own island's arrivals stand, wherever their character stood, and are
    // told why they are home.
    private static void OnTheWayHome(Visitor visitor, string owner, HomeReason reason)
    {
        visitor.ChangedIsland = true;
        visitor.SentHome = new Dismissal(owner, reason);
        visitor.Arrival = null;
    }
}
