using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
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

// Between the platform and the mode: who is connected, and what their games ask. A player is put in their island's
// world as they connect. Their game asks for the island each time it has a new pawn (a join, the end of a load): the
// server sends the island whole, brings the character to it (Arrival) and has it fly, since the ground stands in a
// game only some seconds after a load. What a builder asks to change goes to IslandBuilds, whose answers go out from
// here.
[Service]
internal sealed partial class IslandHost(
    IServerEvents events,
    IPlayers players,
    IEntities entities,
    RpcHandlers rpc,
    IslandLedger ledger,
    IslandWorlds worlds,
    CreativeConfig config,
    ILogger logger) : IBuildAnswers
{
    private readonly Dictionary<PlayerId, Visitor> _visitors = [];

    private AreaId _area;

    // Where every island stands: each in a world of its own, so all in the one place.
    private IslandFrame _frame;

    private IslandBuilds? _builds;

    private IslandBuilds Builds => _builds ??= new IslandBuilds(ledger.Sessions, ledger.Desk, ledger.Store.Save, this);

    private void Start()
    {
        _area = new AreaId(config.Island.Area);
        _frame = new IslandFrame(config.Island.Origin, config.Island.Shape);
        events.OnPlayerConnected += OnConnected;
        events.OnPlayerDisconnected += OnDisconnected;
        rpc.IslandAsked += OnIslandAsked;
        rpc.GroundReported += OnGroundReported;
        rpc.FlyingAsked += OnFlyingAsked;
        rpc.PiecesPlaceAsked += (id, tag, keys, numbers) => Change(id, tag, visitor => Builds.Place(id, visitor.Account, tag, keys, numbers));
        rpc.PiecesMoveAsked += (id, tag, ids, numbers) => Change(id, tag, visitor => Builds.Move(id, visitor.Account, tag, ids, numbers));
        rpc.PiecesRemoveAsked += (id, tag, ids) => Change(id, tag, visitor => Builds.Remove(id, visitor.Account, tag, ids));
        rpc.UndoAsked += id => Change(id, IslandBuilds.NoTag, visitor => Builds.Undo(id, visitor.Account));
        rpc.RedoAsked += id => Change(id, IslandBuilds.NoTag, visitor => Builds.Redo(id, visitor.Account));
    }

    private void Update()
    {
        foreach (var visitor in _visitors.Values)
        {
            if (visitor.Arrival is not { IsNew: false } arrival || Time.Elapsed < arrival.LookAgainAt)
                continue;

            // Nothing above this catches: a throw would skip every later service of every mod this tick, and come
            // again at the next.
            try
            {
                Arrive(visitor);
            }
            catch (Exception exception)
            {
                visitor.Arrival = null;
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

            // Before their game joins an area: it then joins the island's world and needs no reload. Refused, the
            // player is put in it as their game asks for the island.
            worlds.Enter(id, ledger.Sessions.Enter(id, account));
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
        if (_visitors.Remove(id))
            ledger.Sessions.Leave(id);
    }

    // The game asks for its island, naming the pawn it asks for. A game asks again for the same pawn while the island
    // has not come: it is then sent the island again, and nothing else of what a new pawn sets off is done twice.
    private void OnIslandAsked(PlayerId id, int pawn)
    {
        if (!_visitors.TryGetValue(id, out var visitor) || !visitor.IslandAsks.TrySpend(Time.Elapsed))
            return;

        var session = ledger.Sessions.Enter(id, visitor.Account);
        switch (worlds.Enter(id, session))
        {
            case WorldEntry.Moved:
                // The platform has the game reload into the island's world, and it asks again with its new pawn.
                return;
            case WorldEntry.Refused:
                // In the world they are in, the player would stand at the one origin with everyone else refused.
                logger.LogError("[CyrodiilCreative] {Player} has no world for island #{Island}, kicking.", id, session.Island.Id);
                players.Kick(id);
                return;
        }

        Send(id, session, session.MayBuild(visitor.Account));
        if (pawn != visitor.Pawn)
        {
            // A new pawn: whatever stood in the game before the load is gone, the ground with it.
            visitor.Pawn = pawn;
            visitor.HasGround = false;
            visitor.HasArrived = false;
        }
        else if (visitor.HasArrived || visitor.Arrival is not null)
        {
            return;
        }

        visitor.Arrival = new Arrival();
        Arrive(visitor);
    }

    private void Send(PlayerId id, IslandSession session, bool mayBuild)
    {
        var island = session.Island;
        rpc.SendIslandBegin(id, island.Id, _frame.Write(), ledger.Desk.MostPieces, mayBuild);
        foreach (var part in island.Pieces.Chunk(PieceWire.MostPerMessage))
        {
            PieceBatch.Write(part, out var ids, out var keys, out var numbers);
            rpc.SendIslandPieces(id, island.Id, ids, keys, numbers);
        }

        rpc.SendIslandEnd(id, island.Id);
    }

    // A look at a character on its way to the island, and what the look asks for. The server moves a character only
    // within the area it is in.
    private void Arrive(Visitor visitor)
    {
        if (visitor.Arrival is not { } arrival)
            return;

        if (!entities.TryLookup(visitor.Id, out MainCharacter main) || !entities.TryGetScope(main, out Area scope))
        {
            // No character in the world yet: the game asks again with its next pawn.
            visitor.Arrival = null;
            return;
        }

        if (scope.FullAreaId.Area != _area)
        {
            visitor.Arrival = null;
            if (arrival.IsNew)
                rpc.SendIslandOutOfReach(visitor.Id);
            return;
        }

        if (arrival.IsNew)
            SetFlying(visitor, flying: true);

        switch (arrival.Look(_frame.Shape.Contains(_frame.ToLocal(main.Position)), Time.Elapsed))
        {
            case ArrivalStep.Move:
                main.Position = _frame.ToWorld(new Vector3(0f, 0f, config.Island.ArrivalHeight));
                break;
            case ArrivalStep.Arrived:
                visitor.Arrival = null;
                visitor.HasArrived = true;
                break;
            case ArrivalStep.GaveUp:
                visitor.Arrival = null;
                logger.LogWarning("[CyrodiilCreative] {Player} did not arrive on its island after {Moves} moves.", visitor.Id, Arrival.MostMoves);
                break;
        }
    }

    private void OnGroundReported(PlayerId id, int pawn)
    {
        if (_visitors.TryGetValue(id, out var visitor) && pawn == visitor.Pawn)
            visitor.HasGround = true;
    }

    private void OnFlyingAsked(PlayerId id, bool flying)
    {
        if (!_visitors.TryGetValue(id, out var visitor) || !ledger.Sessions.TryFind(id, out _))
            return;

        if (!flying && !visitor.HasGround)
        {
            Refused(id, IslandBuilds.NoTag, BuildRefusal.NoGroundYet);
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
    }

    // A change a connected player asks for, within what one game may ask in a while.
    private void Change(PlayerId id, int tag, Action<Visitor> make)
    {
        if (!_visitors.TryGetValue(id, out var visitor))
            return;

        if (visitor.Changes.TrySpend(Time.Elapsed))
            make(visitor);
        else
            Refused(id, tag, BuildRefusal.TooFast);
    }

    public void Refused(PlayerId builder, int tag, BuildRefusal refusal) => rpc.SendBuildRefused(builder, tag, refusal.ToString());

    public void Placed(PlayerId to, long island, int tag, long[] ids, string[] keys, float[] numbers) =>
        rpc.SendPiecesPlaced(to, island, tag, ids, keys, numbers);

    public void Moved(PlayerId to, long island, int tag, long[] ids, float[] numbers) => rpc.SendPiecesMoved(to, island, tag, ids, numbers);

    public void Removed(PlayerId to, long island, int tag, long[] ids) => rpc.SendPiecesRemoved(to, island, tag, ids);
}
