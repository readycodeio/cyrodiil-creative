using System.Diagnostics.CodeAnalysis;
using CyrodiilCreative.Server.Storage;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Islands;

// Which islands are in use and who is on which. An island is read from the store as its first visitor comes and let
// go as its last one leaves: every change was written as it was made. Update thread only.
internal sealed class IslandSessions(IslandStore store)
{
    private readonly Dictionary<Guid, IslandSession> _ofOwner = [];

    private readonly Dictionary<PlayerId, IslandSession> _ofVisitor = [];

    public int InUse => _ofOwner.Count;

    public bool TryFind(PlayerId visitor, [NotNullWhen(true)] out IslandSession? session) => _ofVisitor.TryGetValue(visitor, out session);

    // The visitor on the island of this account, which is read or made now if nobody was on it. Whatever island the
    // visitor was on before, they leave.
    public IslandSession Enter(PlayerId visitor, Guid owner)
    {
        if (_ofVisitor.TryGetValue(visitor, out var current))
        {
            if (current.Island.Owner == owner)
                return current;

            Leave(visitor);
        }

        if (!_ofOwner.TryGetValue(owner, out var session))
            _ofOwner[owner] = session = new IslandSession(store.LoadOrCreate(owner));

        session.Add(visitor);
        _ofVisitor[visitor] = session;
        return session;
    }

    public void Leave(PlayerId visitor)
    {
        if (!_ofVisitor.Remove(visitor, out var session))
            return;

        session.Remove(visitor);
        if (session.IsEmpty)
            _ofOwner.Remove(session.Island.Owner);
    }
}
