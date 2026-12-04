using System.Diagnostics.CodeAnalysis;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server.Storage;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Islands;

// Which islands are in use and who is on which. An island is read from the store as its first visitor comes and let
// go as its last one leaves: every change was written as it was made. Its backups are read then too, without waiting
// for them. Update thread only.
internal sealed class IslandSessions(IslandStore store)
{
    private readonly Dictionary<Guid, IslandSession> _ofOwner = [];

    private readonly Dictionary<PlayerId, IslandSession> _ofVisitor = [];

    public int InUse => _ofOwner.Count;

    public IReadOnlyCollection<IslandSession> All => _ofOwner.Values;

    public bool TryFind(PlayerId visitor, [NotNullWhen(true)] out IslandSession? session) => _ofVisitor.TryGetValue(visitor, out session);

    // The island in use that stands in this world of its own.
    public bool TryFindIn(DimensionId world, [NotNullWhen(true)] out IslandSession? session)
    {
        foreach (var each in _ofOwner.Values)
        {
            if (each.World == world)
            {
                session = each;
                return true;
            }
        }

        session = null;
        return false;
    }

    // The visitor on their own island.
    public IslandSession Enter(PlayerId visitor, Guid account) => Enter(visitor, account, account);

    // The visitor, of this account, on the island of this owner, which is read or made now if nobody was on it. Whatever
    // island the visitor was on before, they leave, once the one they go to was read: a read that fails (the store gave
    // up waiting for it) throws, and leaves them where they were, on an island that still has them. Nothing is asked of
    // the island's access: TryEnter asks it.
    public IslandSession Enter(PlayerId visitor, Guid account, Guid owner)
    {
        if (_ofVisitor.TryGetValue(visitor, out var current) && current.Island.Owner == owner)
            return current;

        return Move(visitor, account, _ofOwner.TryGetValue(owner, out var inUse) ? inUse : Open(store.LoadOrCreate(owner)));
    }

    // TryCome, with why a player who was elsewhere is sent home as they are told it (IslandSession.HomeReasonOf): an
    // account that never played has no island, which is as private as a new one.
    public bool TryEnter(PlayerId visitor, Guid account, Guid owner, [NotNullWhen(true)] out IslandSession? session, out HomeReason refused)
    {
        var entered = TryCome(visitor, account, owner, out session, out var why);
        refused = IslandSession.HomeReasonOf(why);
        return entered;
    }

    // The visitor on the island of this owner if its access lets their account on it (IslandSession.Admits) and it has
    // room for them, every way onto an island asks this. One on it already stays while the island keeps them
    // (IslandSession.Keeps): the owner's leaving sends nobody home. Refused, the visitor stays where they were, with why.
    // One's own island always lets one on, and is made at one's first coming. Another's is only read, and nothing is made
    // or read for one refused: an account that never played has no island; a refused island is not taken into use, and
    // neither its pieces nor its backups are read. A read that fails throws, as Enter's does.
    public bool TryCome(PlayerId visitor, Guid account, Guid owner, [NotNullWhen(true)] out IslandSession? session, out EntryRefusal refused)
    {
        session = null;
        refused = EntryRefusal.None;
        if (_ofOwner.TryGetValue(owner, out var inUse))
        {
            var there = _ofVisitor.TryGetValue(visitor, out var current) && current == inUse;
            if (there ? !inUse.Keeps(visitor, account) : !inUse.Admits(account))
            {
                refused = IslandSession.Why(inUse.Island, account);
                return false;
            }

            if (!there && account != owner && inUse.IsFull)
            {
                refused = EntryRefusal.Crowded;
                return false;
            }

            session = Enter(visitor, account, owner);
            return true;
        }

        // Another's island is read with its pieces only for one it lets on: its access and bars are read first, in the
        // same wait.
        var admitted = true;
        var island = owner == account ? store.LoadOrCreate(owner) : store.Load(owner, each => IslandSession.AdmitsOnto(each, account), out admitted);
        if (island is null)
        {
            refused = EntryRefusal.NoIsland;
            return false;
        }

        if (!admitted)
        {
            refused = IslandSession.Why(island, account);
            return false;
        }

        session = Move(visitor, account, Open(island));
        return true;
    }

    // The island in use of this owner, none while nobody is on it.
    public bool TryFindOf(Guid owner, [NotNullWhen(true)] out IslandSession? session) => _ofOwner.TryGetValue(owner, out session);

    public void Leave(PlayerId visitor)
    {
        if (!_ofVisitor.Remove(visitor, out var session))
            return;

        session.Remove(visitor);
        if (session.IsEmpty)
            _ofOwner.Remove(session.Island.Owner);
    }

    // The island read now into use, its backups read without waiting.
    private IslandSession Open(Island island) => _ofOwner[island.Owner] = new IslandSession(island, store.LoadBackups(island.Id));

    private IslandSession Move(PlayerId visitor, Guid account, IslandSession session)
    {
        Leave(visitor);
        session.Add(visitor, account);
        _ofVisitor[visitor] = session;
        return session;
    }
}
