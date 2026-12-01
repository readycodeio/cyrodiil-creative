using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server.Storage;

namespace CyrodiilCreative.Server.Islands;

// Which islands are in use and who is on which. An island is read from the store as its first visitor comes and let
// go as its last one leaves: every change was written as it was made. Every island stands at the one origin, each in
// a world of its own (IslandWorlds). Update thread only.
internal sealed class IslandBook(IslandStore store, Vector3 origin, IslandShape shape)
{
    private readonly Dictionary<long, Room> _rooms = [];

    private readonly Dictionary<ushort, Room> _roomOf = [];

    public int RoomsInUse => _rooms.Count;

    public bool TryFindRoom(ushort visitor, [NotNullWhen(true)] out Room? room) => _roomOf.TryGetValue(visitor, out room);

    // The visitor on the island of this account, which is read or made now if nobody was on it. Whatever island the
    // visitor was on before, they leave.
    public Room Enter(ushort visitor, Guid owner)
    {
        if (_roomOf.TryGetValue(visitor, out var current))
        {
            if (current.Island.Owner == owner)
                return current;

            Leave(visitor);
        }

        var room = _rooms.Values.FirstOrDefault(each => each.Island.Owner == owner) ?? Open(owner);
        room.Add(visitor);
        _roomOf[visitor] = room;
        return room;
    }

    public void Leave(ushort visitor)
    {
        if (!_roomOf.Remove(visitor, out var room))
            return;

        room.Remove(visitor);
        if (room.IsEmpty)
            _rooms.Remove(room.Island.Id);
    }

    private Room Open(Guid owner)
    {
        var island = store.LoadOrCreate(owner);
        return _rooms[island.Id] = new Room(island, new IslandFrame(origin, shape));
    }
}
