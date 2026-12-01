using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Network;
using LiteNetLib;
using Microsoft.Extensions.Logging;
using OblivionMP.SDK.Common.Archetypes;
using OblivionMP.SDK.Common.Archetypes.Mixins;
using ReadyM.Api.Idents;
using ReadyM.Relay.Server.Sdk.Players;
using ReadyM.SDK.Archetypes.Core;
using ReadyM.SDK.Attributes;
using ReadyM.SDK.Server.Entities;
using ReadyM.SDK.Server.Events;

namespace CyrodiilCreative.Server.Islands;

// Every player's island, between the games and the ledger. A player is put in their island's world as they connect.
// Their game asks for the island each time it has a new pawn (a join, the end of a load): the server sends the island
// whole, brings the character to it and has it fly, since the ground stands in a game only some seconds after a load.
// From then every change a builder asks for is checked, made, written and told to everyone on the island as it
// happens, a piece at a time and not the island again.
[Service]
internal sealed partial class IslandHost(
    IServerEvents events,
    IPlayers players,
    IEntities entities,
    RpcHandlers rpc,
    IslandLedger ledger,
    IslandWorlds worlds,
    CreativeConfig config,
    ILogger logger)
{
    // A character the server put on the island is looked at again this long after, and put there again if the game
    // did not take it, at most this many times.
    private const float ArrivalCheckSeconds = 0.75f;
    private const int MostArrivalTries = 6;
    private const int ArrivalSightingsNeeded = 2;

    // The tag of a change no game asked for by a tag of its own: an undo or a redo, and what everyone else hears.
    private const int NoTag = 0;

    private readonly Dictionary<PlayerId, Visitor> _visitors = [];

    private readonly Dictionary<ushort, PlayerId> _idOf = [];

    private AreaId _area;

    private void Start()
    {
        _area = new AreaId(config.Island.Area);
        events.OnPlayerConnected += OnConnected;
        events.OnPlayerDisconnected += OnDisconnected;
        rpc.IslandAsked += OnIslandAsked;
        rpc.PiecesPlaceAsked += OnPlaceAsked;
        rpc.PiecesMoveAsked += OnMoveAsked;
        rpc.PiecesRemoveAsked += OnRemoveAsked;
        rpc.UndoAsked += id => Replay(id, undo: true);
        rpc.RedoAsked += id => Replay(id, undo: false);
        rpc.GroundReported += OnGroundReported;
        rpc.FlyingAsked += OnFlyingAsked;
    }

    private void Update()
    {
        foreach (var visitor in _visitors.Values)
        {
            if (visitor.ArrivalCheckAt is not { } at || Time.Elapsed < at)
                continue;

            // Nothing above this catches: a throw would skip every later service of every mod this tick, and come
            // again at the next.
            try
            {
                CheckArrival(visitor);
            }
            catch (Exception exception)
            {
                visitor.ArrivalCheckAt = null;
                logger.LogError(exception, "[CyrodiilCreative] The arrival of {Player} could not be looked at, and is not again.", visitor.Id);
            }
        }
    }

    private void OnConnected(Player player, Guid readyMId)
    {
        try
        {
            var id = player.PlayerId;
            Forget(id);
            var account = readyMId != Guid.Empty ? readyMId : players.GetReadyMId(id) ?? Guid.Empty;
            if (account == Guid.Empty)
            {
                logger.LogError("[CyrodiilCreative] {Player} joined without a ReadyM account, kicking.", id);
                players.Kick(id);
                return;
            }

            _visitors[id] = new Visitor(id, account);
            _idOf[id.RawValue] = id;

            // Before their game joins an area: it then joins the island's world and needs no reload. Refused, the
            // player is put in it as their game asks for the island.
            worlds.Enter(id, ledger.Book.Enter(id.RawValue, account));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] A player's join could not be taken.");
        }
    }

    private void OnDisconnected(Player player, Guid readyMId, DisconnectReason reason)
    {
        try
        {
            Forget(player.PlayerId);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] A player's leaving could not be taken.");
        }
    }

    private void Forget(PlayerId id)
    {
        if (!_visitors.Remove(id))
            return;

        _idOf.Remove(id.RawValue);
        ledger.Book.Leave(id.RawValue);
    }

    private void OnIslandAsked(PlayerId id)
    {
        if (!_visitors.TryGetValue(id, out var visitor))
            return;

        // A new pawn: whatever stood in the game before the load is gone, the ground with it.
        visitor.HasGround = false;
        var room = ledger.Book.Enter(id.RawValue, visitor.Account);
        switch (worlds.Enter(id, room))
        {
            case WorldEntry.Moved:
                // The platform has the game reload into the island's world, and it asks again with its new pawn.
                return;
            case WorldEntry.Refused:
                // In the world they are in, the player would stand at the one origin with everyone else refused.
                logger.LogError("[CyrodiilCreative] {Player} has no world for island #{Island}, kicking.", id, room.Island.Id);
                players.Kick(id);
                return;
        }

        Send(id, room, room.MayBuild(visitor.Account));
        Bring(visitor, room, firstTry: true);
    }

    private void Send(PlayerId id, Room room, bool mayBuild)
    {
        var island = room.Island;
        rpc.SendIslandBegin(id, island.Id, room.Frame.Write(), ledger.Desk.MostPieces, mayBuild);
        foreach (var part in island.Pieces.Chunk(PieceWire.MostPerMessage))
        {
            rpc.SendIslandPieces(id, island.Id, part.Select(piece => piece.Id).ToArray(), part.Select(piece => piece.Key).ToArray(),
                PieceWire.Write(part.Select(piece => piece.Spot).ToArray()));
        }

        rpc.SendIslandEnd(id, island.Id);
    }

    // The character put over the middle of the island's slab, flying, unless it is on the island already. The server
    // moves a character only within the area it is in.
    private void Bring(Visitor visitor, Room room, bool firstTry)
    {
        if (!entities.TryLookup(visitor.Id, out MainCharacter main) || !entities.TryGetScope(main, out Area scope))
        {
            // No character in the world yet: the game asks again with its next pawn.
            visitor.ArrivalCheckAt = null;
            return;
        }

        if (scope.FullAreaId.Area != _area)
        {
            visitor.ArrivalCheckAt = null;
            if (firstTry)
                rpc.SendIslandOutOfReach(visitor.Id);
            return;
        }

        SetFlying(visitor, flying: true);
        if (firstTry)
            (visitor.ArrivalTries, visitor.ArrivalSightings) = (0, 0);

        // One look is not enough: right after the server wrote the position, or after a load, what it reads can be a
        // place the game never had. The character has arrived once two looks in a row find it on the island.
        if (room.Frame.Shape.Contains(room.Frame.ToLocal(main.Position)))
        {
            visitor.ArrivalSightings++;
            visitor.ArrivalCheckAt = visitor.ArrivalSightings >= ArrivalSightingsNeeded ? null : Time.Elapsed + ArrivalCheckSeconds;
            return;
        }

        visitor.ArrivalSightings = 0;

        if (visitor.ArrivalTries >= MostArrivalTries)
        {
            logger.LogWarning("[CyrodiilCreative] {Player} did not arrive on island #{Island} after {Tries} tries.", visitor.Id, room.Island.Id, visitor.ArrivalTries);
            visitor.ArrivalCheckAt = null;
            return;
        }

        visitor.ArrivalTries++;
        main.Position = room.Frame.ToWorld(new Vector3(0f, 0f, config.Island.ArrivalHeight));
        visitor.ArrivalCheckAt = Time.Elapsed + ArrivalCheckSeconds;
    }

    private void CheckArrival(Visitor visitor)
    {
        if (ledger.Book.TryFindRoom(visitor.Id.RawValue, out var room))
            Bring(visitor, room, firstTry: false);
        else
            visitor.ArrivalCheckAt = null;
    }

    private void OnGroundReported(PlayerId id)
    {
        if (_visitors.TryGetValue(id, out var visitor))
            visitor.HasGround = true;
    }

    private void OnFlyingAsked(PlayerId id, bool flying)
    {
        if (!_visitors.TryGetValue(id, out var visitor))
            return;

        if (!flying && !visitor.HasGround)
        {
            Refuse(id, NoTag, BuildRefusal.NoGroundYet);
            return;
        }

        SetFlying(visitor, flying);
    }

    // A flyer is out of the game's physics, and its own game moves it. With the setting on nobody draws it either, the
    // flyer included: the game still swings an arm at every click of the mouse, and a hidden character shows none of it.
    private void SetFlying(Visitor visitor, bool flying)
    {
        if (!entities.TryLookup(visitor.Id, out Player player))
            return;

        player.IgnoresCollision = flying;
        player.IsFrozen = flying;
        player.IsHidden = flying && config.HideFlyers;
        visitor.IsFlying = flying;
    }

    private void OnPlaceAsked(PlayerId id, int tag, string[] keys, float[] numbers)
    {
        if (!TryFindBuilder(id, tag, out var room))
            return;

        Finish(id, tag, room, ledger.Desk.TryPlace(room.Island, keys, numbers, out var change), change, record: true);
    }

    private void OnMoveAsked(PlayerId id, int tag, long[] ids, float[] numbers)
    {
        if (!TryFindBuilder(id, tag, out var room))
            return;

        Finish(id, tag, room, ledger.Desk.TryMove(room.Island, ids, numbers, out var change), change, record: true);
    }

    private void OnRemoveAsked(PlayerId id, int tag, long[] ids)
    {
        if (!TryFindBuilder(id, tag, out var room))
            return;

        Finish(id, tag, room, ledger.Desk.TryRemove(room.Island, ids, out var change), change, record: true);
    }

    private void Replay(PlayerId id, bool undo)
    {
        if (!TryFindBuilder(id, NoTag, out var room))
            return;

        var history = room.HistoryOf(id.RawValue);
        while (undo ? history.TryPeekUndo(out var recorded) : history.TryPeekRedo(out recorded))
        {
            var refusal = ledger.Desk.TryReplay(room.Island, recorded, reversed: undo, out var change);
            if (refusal == BuildRefusal.None)
            {
                if (undo)
                    history.MarkUndone(change);
                else
                    history.MarkRedone(change);

                Finish(id, NoTag, room, refusal, change, record: false);
                return;
            }

            // Nothing of this change is left to take back or make again: the one before it is next.
            if (undo)
                history.DropUndo();
            else
                history.DropRedo();
        }

        Refuse(id, NoTag, BuildRefusal.NothingToUndo);
    }

    private bool TryFindBuilder(PlayerId id, int tag, out Room room)
    {
        room = null!;
        if (_visitors.TryGetValue(id, out var visitor) && ledger.Book.TryFindRoom(id.RawValue, out var found) && found.MayBuild(visitor.Account))
        {
            room = found;
            return true;
        }

        Refuse(id, tag, BuildRefusal.NotYours);
        return false;
    }

    private void Refuse(PlayerId id, int tag, BuildRefusal refusal) => rpc.SendBuildRefused(id, tag, refusal.ToString());

    // A change made is written, kept for the builder's undo, and told to everyone on the island. The tag goes back to
    // the builder alone, with the pieces their game stood ahead of this answer.
    private void Finish(PlayerId builder, int tag, Room room, BuildRefusal refusal, BuildChange change, bool record)
    {
        if (refusal != BuildRefusal.None)
        {
            Refuse(builder, tag, refusal);
            return;
        }

        // A move to where the pieces stand already changes nothing: the builder's game still hears that its tag is
        // answered.
        if (change.Edits.Count == 0)
        {
            rpc.SendPiecesMoved(builder, room.Island.Id, tag, [], []);
            return;
        }

        ledger.Store.Save(room.Island.Id, change);
        if (record)
            room.HistoryOf(builder.RawValue).Record(change);

        var island = room.Island.Id;
        var placed = change.Placed.ToArray();
        var moved = change.Moved.ToArray();
        var removed = change.Removed.ToArray();
        long[] placedIds = [.. placed.Select(piece => piece.Id)];
        string[] placedKeys = [.. placed.Select(piece => piece.Key)];
        var placedNumbers = PieceWire.Write([.. placed.Select(piece => piece.Spot)]);
        long[] movedIds = [.. moved.Select(piece => piece.Id)];
        var movedNumbers = PieceWire.Write([.. moved.Select(piece => piece.Spot)]);
        foreach (var number in room.Visitors)
        {
            if (!_idOf.TryGetValue(number, out var visitor))
                continue;

            var theirs = visitor == builder ? tag : NoTag;
            if (placed.Length > 0)
                rpc.SendPiecesPlaced(visitor, island, theirs, placedIds, placedKeys, placedNumbers);

            if (moved.Length > 0)
                rpc.SendPiecesMoved(visitor, island, theirs, movedIds, movedNumbers);

            if (removed.Length > 0)
                rpc.SendPiecesRemoved(visitor, island, theirs, removed);
        }
    }
}
