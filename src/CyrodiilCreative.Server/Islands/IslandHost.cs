using System.Globalization;
using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Access;
using CyrodiilCreative.Server.Accounts;
using CyrodiilCreative.Server.Backups;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Network;
using CyrodiilCreative.Server.Visiting;
using LiteNetLib;
using Microsoft.Extensions.Logging;
using OblivionMP.SDK.Common;
using OblivionMP.SDK.Common.Archetypes;
using OblivionMP.SDK.Common.Archetypes.Mixins;
using OblivionMP.SDK.Common.Events;
using OblivionMP.SDK.Serverside.World;
using ReadyM.Api.Idents;
using ReadyM.Relay.Server.Sdk.Players;
using ReadyM.SDK.Archetypes.Core;
using ReadyM.SDK.Attributes;
using ReadyM.SDK.Events;
using ReadyM.SDK.Server.Entities;
using ReadyM.SDK.Server.Events;

namespace CyrodiilCreative.Server.Islands;

// Between the platform and the mode: who is connected, and what their games ask. A player is put in their island's
// world as they connect, if its access lets them on it (IslandGate). Their game asks for the island each time it has
// a new pawn (a join, the end of a load): the server sends the island whole, brings the character to it (Arrival),
// where the island's arrivals stand, and has it fly, since the ground stands in a game only some seconds after a load.
// A player who was on the island already and whose own travel (the game's map) took them off it is left where they
// went, in the island's world still, and comes back as they ask (Return).
// Where an island stands is its location's to say (IslandSettings.SiteOf), and its owner's to change (IslandMoves):
// before a player is put in an island's world, the platform is told that their game's next load starts where the
// island's arrivals stand (StartAt), so the load ends there and not where the character stood.
// What a builder asks to change goes to IslandBuilds, whose answers go out from here: the island's pieces, and the
// references of the game's own world it stands without, which IslandWorlds hides in its world. The island's weather is
// its owner's to set, and IslandSkies holds its world's sky in it. Each account's piece lists are AccountLists', read as
// the player joins and sent with the island, and its saved groups AccountGroups' and the guides it has seen
// AccountGuides', the same way. The island's backups are IslandBackups', read as the island comes into use and sent to
// its owner with the island. Who may come onto it and build on it, who is invited, who is sent home and where arrivals
// stand are IslandAccess'; who is on each island and what each may do there, IslandPeople's; the islands a player may
// visit, IslandDirectory's; putting a player on an island, a visit, the way home and sending one home are IslandGate's.
// A player's nickname is asked of the platform until their game has said it, and kept as the account's last. Each
// account's connections, time on its own island and on others', pieces stood and taken away and visits made are
// AccountStats'.
[Service]
internal sealed partial class IslandHost(
    IServerEvents events,
    IPlayers players,
    IEntities entities,
    RpcHandlers rpc,
    IslandLedger ledger,
    IslandWorlds worlds,
    IslandSkies skies,
    SpawnPoints spawnPoints,
    INetworkedEvents networked,
    CreativeConfig config,
    ILogger logger) : IBackupAnswers, IAccountAnswers, IGroupAnswers, IGuideAnswers, IAccessAnswers, IPeopleAnswers, IDirectoryAnswers
{
    // How often the platform is asked for the nickname of a player whose game has not said it yet.
    private const float NicknameAskSeconds = 1f;

    private readonly Dictionary<PlayerId, Visitor> _visitors = [];

    // The connected player of each account: the platform gives an account one.
    private readonly Dictionary<Guid, PlayerId> _ofAccount = [];

    private IslandBuilds? _builds;

    // A player put on another island's world builds nothing until their game asks for that island with a new pawn: it
    // shows the island they left until its load.
    private IslandBuilds Builds => _builds ??= new IslandBuilds(ledger.Sessions, ledger.Desk, ledger.Store.Save, ledger.Store.SaveWeather, this,
        id => _visitors.TryGetValue(id, out var visitor) && visitor.ChangedIsland, Stats.Built, ledger.Store.SaveGround, OnCleared,
        ledger.Store.SaveHourShift, WorldHour, ledger.Store.SaveSize, () => Time.Elapsed);

    private AccountStats? _stats;

    private AccountStats Stats => _stats ??= new AccountStats(ledger.Store);

    private AccountLists? _accounts;

    private AccountLists Accounts => _accounts ??= new AccountLists(ledger.Store, ledger.Catalogue, this, logger);

    private IslandBackups? _backups;

    private IslandBackups Backups => _backups ??= new IslandBackups(ledger.Sessions, ledger.Store, this, logger, shapeOf: ledger.Desk.ShapeOf);

    private AccountGroups? _groups;

    private AccountGroups Groups => _groups ??= new AccountGroups(ledger.Store, ledger.Sessions, ledger.Catalogue, this, logger);

    private AccountGuides? _guides;

    private AccountGuides SeenGuides => _guides ??= new AccountGuides(ledger.Store, this, logger);

    private IslandAccess? _access;

    private IslandAccess Access => _access ??= new IslandAccess(ledger.Sessions, ledger.Store, config.Island.Shape, this);

    private IslandGate? _gate;

    private IslandGate Gate => _gate ??= new IslandGate(ledger.Sessions, worlds, NicknameOfAccount, players.Kick, logger);

    private IslandPeople? _people;

    private IslandPeople People => _people ??= new IslandPeople(ledger.Sessions, this);

    private IslandDirectory? _listing;

    private IslandDirectory Listing => _listing ??= new IslandDirectory(ledger.Sessions, ledger.Store.LoadListed, Access.InvitationsTo, Online, this, logger);

    private IslandMoves? _moves;

    // Everyone on an island that moved goes along: the players on it are all connected, so each is a visitor here.
    private IslandMoves Moves => _moves ??= new IslandMoves(ledger.Sessions, ledger.Store.SaveLocation, ledger.Store.SaveArrival,
        session => Gate.Travel(session, [.. session.Visitors.Select(each => _visitors.GetValueOrDefault(each)).OfType<Visitor>()]));

    private void Start()
    {
        worlds.Leaving = StartAt;
        events.OnPlayerConnected += OnConnected;
        events.OnPlayerDisconnected += OnDisconnected;
        rpc.IslandAsked += OnIslandAsked;
        rpc.GroundReported += OnGroundReported;
        rpc.FlyingAsked += OnFlyingAsked;
        rpc.ReturnAsked += id => Go(id, Return);
        rpc.PiecesPlaceAsked += (id, tag, keys, numbers) => Change(id, tag, visitor => Builds.Place(id, visitor.Account, tag, keys, numbers));
        rpc.PiecesMoveAsked += (id, tag, ids, numbers) => Change(id, tag, visitor => Builds.Move(id, visitor.Account, tag, ids, numbers));
        rpc.PiecesRemoveAsked += (id, tag, ids) => Change(id, tag, visitor => Builds.Remove(id, visitor.Account, tag, ids));
        rpc.AllPiecesRemoveAsked += id => Change(id, IslandBuilds.NoTag, visitor => Builds.RemoveAll(id, visitor.Account));
        rpc.UndoAsked += id => Change(id, IslandBuilds.NoTag, visitor => Builds.Undo(id, visitor.Account));
        rpc.RedoAsked += id => Change(id, IslandBuilds.NoTag, visitor => Builds.Redo(id, visitor.Account));
        rpc.WeatherAsked += (id, weather) => Change(id, IslandBuilds.NoTag, visitor => Builds.SetWeather(id, visitor.Account, weather));
        rpc.GroundAsked += (id, ground) => Change(id, IslandBuilds.NoTag, visitor => Builds.SetGround(id, visitor.Account, ground));
        rpc.HourAsked += (id, hour) => Change(id, IslandBuilds.NoTag, visitor => Builds.SetHour(id, visitor.Account, hour));
        rpc.SizeAsked += (id, size) => Change(id, IslandBuilds.NoTag, visitor => Builds.SetSize(id, visitor.Account, size));
        rpc.LocationAsked += (id, location) => Go(id, visitor => Move(visitor, location));
        rpc.ReferenceClearAsked += (id, reference, at) => Change(id, IslandBuilds.NoTag, visitor => Builds.Clear(id, visitor.Account, reference, at));
        rpc.ReferencesRestoreAsked += id => Change(id, IslandBuilds.NoTag, visitor => Builds.RestoreAll(id, visitor.Account));
        rpc.FavouriteAsked += OnFavouriteAsked;
        rpc.BackupsAsked += OnBackupsAsked;
        rpc.BackupSaveAsked += (id, slot, note) => Change(id, IslandBuilds.NoTag, visitor => Backups.Save(id, visitor.Account, slot, note));
        rpc.BackupClearAsked += (id, slot) => Change(id, IslandBuilds.NoTag, visitor => Backups.Clear(id, visitor.Account, slot));
        rpc.BackupBringBackAsked += (id, slot) => Change(id, IslandBuilds.NoTag, visitor => Backups.BringBack(id, visitor.Account, slot));
        rpc.GroupSaveAsked += (id, name, ids, shape, cover) => Change(id, IslandBuilds.NoTag, _ => Groups.Save(id, name, ids, shape, cover));
        rpc.GroupRenameAsked += (id, group, name) => Change(id, IslandBuilds.NoTag, _ => Groups.Rename(id, group, name));
        rpc.GroupDeleteAsked += (id, group) => Change(id, IslandBuilds.NoTag, _ => Groups.Delete(id, group));
        rpc.GroupPiecesAsked += (id, group) => Change(id, IslandBuilds.NoTag, _ => Groups.AskPieces(id, group));
        rpc.AccessAsked += (id, access) => Change(id, IslandBuilds.NoTag, visitor => Access.SetAccess(id, visitor.Account, access));
        rpc.SendHomeAsked += (id, player) => Change(id, IslandBuilds.NoTag, visitor => Access.SendHome(id, visitor.Account, player));
        rpc.BarAsked += (id, player) => Change(id, IslandBuilds.NoTag, visitor => Access.Bar(id, visitor.Account, player));
        rpc.UnbarAsked += (id, account) => Change(id, IslandBuilds.NoTag, visitor => Access.Unbar(id, visitor.Account, account));
        rpc.ArrivalSetAsked += (id, yaw) => Change(id, IslandBuilds.NoTag, visitor => Access.SetArrival(id, visitor.Account, StandsAt(visitor), yaw));
        rpc.ArrivalResetAsked += id => Change(id, IslandBuilds.NoTag, visitor => Access.ResetArrival(id, visitor.Account));
        rpc.IslandsAsked += OnIslandsAsked;
        rpc.VisitAsked += (id, owner) =>
            Go(id, visitor => Guid.TryParse(owner, CultureInfo.InvariantCulture, out var each) ? Visit(visitor, each) : BuildRefusal.Malformed);
        rpc.GoHomeAsked += id => Go(id, Gate.GoHome);
        rpc.InviteAsked += (id, player) => Change(id, IslandBuilds.NoTag, visitor => Access.Invite(id, visitor.Account, player));
        rpc.CoBuilderAsked += (id, player, on) => Change(id, IslandBuilds.NoTag, visitor => Access.SetCoBuilder(id, visitor.Account, player, on));
        rpc.CoBuilderRemoveAsked += (id, account) => Change(id, IslandBuilds.NoTag, visitor => Access.RemoveCoBuilder(id, visitor.Account, account));
        rpc.CoBuildersAloneAsked += (id, alone) => Change(id, IslandBuilds.NoTag, visitor => Access.SetCoBuildersAlone(id, visitor.Account, alone));

        // Spends nothing of the budget of changes: a guide is written once a connection at most (AccountGuides), and the
        // player closing a card is never told it was too fast.
        rpc.GuideSeen += (id, guide) => SeenGuides.See(id, guide);
    }

    private void Update()
    {
        try
        {
            // A player's time is their own island's or another's, by the one they are to be on now.
            foreach (var visitor in _visitors.Values)
                _stats?.Stand(visitor.Id, away: visitor.Island != visitor.Account, Time.Elapsed);

            _stats?.Update(Time.Elapsed);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] The accounts' numbers could not be written.");
        }

        try
        {
            _accounts?.Update();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] The piece lists read could not be taken.");
        }

        try
        {
            _backups?.Update();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] The backups read could not be taken.");
        }

        try
        {
            _groups?.Update();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] The saved groups read could not be taken.");
        }

        try
        {
            _guides?.Update();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] The guides read could not be taken.");
        }

        try
        {
            LearnNicknames();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] The players' nicknames could not be asked of the platform.");
        }

        try
        {
            _access?.Update();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] The names of bars or the invitations could not be taken.");
        }

        try
        {
            _people?.Update();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] Who is on the islands could not be told to them.");
        }

        try
        {
            _listing?.Update();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] The islands to visit could not be told.");
        }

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

            var visitor = _visitors[id] = new Visitor(id, account);
            _ofAccount[account] = id;
            Stats.Join(id, account, Time.Elapsed);
            try
            {
                // Before their game joins an area: it then joins the island's world and needs no reload. Refused, the
                // player is put in it as their game asks for the island, and the island is read again then if its read
                // failed here (the store gave up waiting for it).
                worlds.Enter(id, Gate.Enter(visitor));
            }
            finally
            {
                // After the island, whose read the update thread waits for, so it does not wait for these too. However
                // that read ended: these are read only here, and a player without them would have no favourites, recent
                // pieces, saved groups or guides for the whole connection.
                Accounts.Join(id, account);
                Groups.Join(id, account);
                SeenGuides.Join(id, account);
            }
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
        if (!_visitors.Remove(id, out var visitor))
            return;

        if (_ofAccount.TryGetValue(visitor.Account, out var of) && of == id)
            _ofAccount.Remove(visitor.Account);

        ledger.Sessions.Leave(id);
        Accounts.Leave(id);
        _stats?.Leave(id, Time.Elapsed);
        _backups?.Leave(id);
        _groups?.Leave(id);
        _guides?.Leave(id);
        _people?.Leave(id);
        _listing?.Leave(id);
    }

    // The game asks for its island, naming the pawn it asks for. A game asks again for the same pawn while the island
    // has not come: it is then sent the island again, and nothing else of what a new pawn sets off is done twice.
    private void OnIslandAsked(PlayerId id, int pawn)
    {
        if (!_visitors.TryGetValue(id, out var visitor) || !visitor.IslandAsks.TrySpend(Time.Elapsed))
            return;

        var session = Gate.Enter(visitor);
        switch (worlds.Enter(id, session))
        {
            case WorldEntry.Moved:
                // The platform has the game reload into the island's world, and it asks again with its new pawn.
                visitor.IsExpected = true;
                return;
            case WorldEntry.Refused:
                // In the world they are in, the player would stand where the island does with everyone else refused.
                logger.LogError("[CyrodiilCreative] {Player} has no world for island #{Island}, kicking.", id, session.Island.Id);
                players.Kick(id);
                return;
        }

        Send(id, session, session.RoleOf(visitor.Account), session.MayBuild(visitor.Account));
        Accounts.Ask(id);
        Groups.Ask(id);
        SeenGuides.Ask(id);
        Backups.Ask(id, visitor.Account);
        Access.Ask(id, visitor.Account);
        People.Ask(id, visitor.Account);
        var changedIsland = false;
        if (pawn != visitor.Pawn)
        {
            // A new pawn: whatever stood in the game before the load is gone, the ground with it.
            visitor.Pawn = pawn;
            visitor.HasGround = false;
            visitor.HasArrived = false;
            visitor.IsReturning = false;
            changedIsland = visitor.ChangedIsland;
            visitor.ChangedIsland = false;
            visitor.IsExpected |= changedIsland;

            // Sent home: the game says why once it has its own island, not before its load into it.
            if (visitor.SentHome is { } sent)
            {
                visitor.SentHome = null;
                rpc.SendSentHome(id, sent.Owner, sent.Reason.ToString());
            }
        }
        else if (visitor.HasArrived || visitor.Arrival is not null)
        {
            return;
        }

        visitor.Arrival = new Arrival(moveFirst: changedIsland, mayStayAway: !visitor.IsExpected);
        Arrive(visitor);
    }

    // The island whole, with what the player is on it, so their game knows it from the start: RoleOnIsland follows with
    // the owner's nickname.
    private void Send(PlayerId id, IslandSession session, IslandRole role, bool mayBuild)
    {
        var island = session.Island;
        rpc.SendIslandBegin(id, island.Id, SiteOf(island).Frame.Write(), island.Location, ledger.Desk.MostPieces, (int)role, mayBuild);
        foreach (var part in island.Pieces.Chunk(PieceWire.MostPerMessage))
        {
            PieceBatch.Write(part, out var ids, out var keys, out var numbers);
            rpc.SendIslandPieces(id, island.Id, ids, keys, numbers);
        }

        rpc.SendIslandEnd(id, island.Id);
        rpc.SendIslandWeather(id, island.Id, island.Weather);
        rpc.SendIslandGround(id, island.Id, island.Ground);
        rpc.SendIslandHour(id, island.Id, island.HourShift);
        rpc.SendIslandCleared(id, island.Id, island.Cleared.Count);
        rpc.SendIslandSized(id, island.Id, island.Size, SiteOf(island).Frame.Write());
    }

    // The island's builders cleared references of the game's world, or brought some back: its world follows
    // (IslandWorlds.Follow), and everyone on it hears how many it stands without now.
    private void OnCleared(IslandSession session, IReadOnlyList<ClearEdit> clears)
    {
        worlds.Follow(session, clears);
        var island = session.Island;
        foreach (var each in session.Visitors)
            rpc.SendIslandCleared(each, island.Id, island.Cleared.Count);

        logger.LogInformation("[CyrodiilCreative] Island #{Island} stands without {Count} reference(s) of the game's world at '{Location}'.",
            island.Id, island.Cleared.Count, island.Location);
    }

    // Where an island stands in the world, by its location, and how big it is.
    private IslandSite SiteOf(Island island) => config.Island.SiteOf(island.Location, island.Size);

    // Where arrivals on an island stand, in its own measures, and the way they look (null: as they came): where its
    // owner set, else where its site says. A spot the island does not take now (the config changed its shape) is
    // passed over.
    private static ArrivalPlace ArrivalOn(Island island, IslandSite site) =>
        island.Arrival is { } set && site.Frame.Shape.IsArrivalSpot(set.Position, site.HasSlab) ? new ArrivalPlace(set.Position, set.Yaw) : new ArrivalPlace(site.Arrival, site.Yaw);

    // A player is about to be put in an island's world, and the platform will reload their game for it: the load starts
    // where the island's arrivals stand, in the island's area, wherever the character stood (the platform's spawn
    // point, which a load reads in place of the saved place). So a player who was inside a house, or on an island at
    // another location, comes out of the load on the island. The platform keeps the point with the character: it is set
    // again at every going. A point that could not be set stops nothing: the character is put on the island after the
    // load (Arrive).
    private void StartAt(PlayerId id, IslandSession session)
    {
        try
        {
            if (!entities.TryLookup(id, out MainCharacter main))
                return;

            var site = SiteOf(session.Island);
            var (spot, yaw) = ArrivalOn(session.Island, site);
            spawnPoints.Set(main, new SpawnPoint(new AreaId(site.Area), site.Frame.ToWorld(spot), yaw ?? main.Rotation));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] Where the game of {Player} starts on island #{Island} could not be set.", id, session.Island.Id);
        }
    }

    // The owner moves their island to another location, and everyone on it goes along (IslandMoves). Not on the way to
    // another island: the game still shows the one it leaves.
    private BuildRefusal Move(Visitor visitor, string? location)
    {
        if (visitor.ChangedIsland)
            return BuildRefusal.OnTheWay;

        var refusal = Moves.Move(visitor.Id, visitor.Account, location);
        if (refusal == BuildRefusal.None && ledger.Sessions.TryFind(visitor.Id, out var session))
            logger.LogInformation("[CyrodiilCreative] Island #{Island} stands at '{Location}'.", session.Island.Id, session.Island.Location);

        return refusal;
    }

    // A look at a character on its way to the island, and what the look asks for. The server moves a character only
    // within the area it is in. One in another area the platform moves (Fetch).
    private void Arrive(Visitor visitor)
    {
        if (visitor.Arrival is not { } arrival)
            return;

        if (!ledger.Sessions.TryFind(visitor.Id, out var session) || !entities.TryLookup(visitor.Id, out MainCharacter main)
            || !entities.TryGetScope(main, out Area scope))
        {
            // No character in the world yet: the game asks again with its next pawn.
            visitor.Arrival = null;
            return;
        }

        var site = SiteOf(session.Island);
        var (spot, yaw) = ArrivalOn(session.Island, site);
        if (scope.FullAreaId.Area != new AreaId(site.Area))
        {
            visitor.Arrival = null;
            if (arrival.IsNew)
                Fetch(visitor, site, spot, yaw);
            return;
        }

        visitor.Fetched = false;
        var wasHeld = arrival.IsHeld;
        var step = arrival.Look(site.Frame.Shape.Contains(site.Frame.ToLocal(main.Position)), Time.Elapsed);
        if (arrival.IsHeld && !wasHeld)
            SetFlying(visitor, flying: true);

        switch (step)
        {
            case ArrivalStep.Move:
                // Already in the island's area and held: a write, as a teleport would load the area again.
#pragma warning disable READYM054
                main.Position = site.Frame.ToWorld(spot);
#pragma warning restore READYM054
                if (yaw is { } look)
                    main.Rotation = look;
                break;
            case ArrivalStep.Arrived:
                visitor.Arrival = null;
                visitor.HasArrived = true;
                visitor.IsExpected = false;
                if (visitor.IsReturning)
                    rpc.SendReturned(visitor.Id, visitor.Pawn);

                visitor.IsReturning = false;
                break;
            case ArrivalStep.Away:
                // The game's own load ended there, so its land stands: the player walks and lands with no word of the
                // island's ground. One held in the air meanwhile is brought down by their own game, as it hears this.
                visitor.Arrival = null;
                visitor.HasArrived = true;
                visitor.HasGround = true;
                rpc.SendLeftAway(visitor.Id, visitor.Pawn);
                logger.LogInformation("[CyrodiilCreative] {Player} travelled off island #{Island}, and stays there.", visitor.Id, session.Island.Id);
                break;
            case ArrivalStep.GaveUp:
                visitor.Arrival = null;
                visitor.IsReturning = false;
                logger.LogWarning("[CyrodiilCreative] {Player} did not arrive on its island after {Moves} moves.", visitor.Id, Arrival.MostMoves);
                break;
        }
    }

    // The player goes back to where the island's arrivals stand, from wherever they are: the server writes the place, and
    // a game that is far from it loads there. In another area (a house the platform did not bring them out of) the
    // platform is asked again.
    private BuildRefusal Return(Visitor visitor)
    {
        if (visitor.ChangedIsland)
            return BuildRefusal.OnTheWay;

        visitor.IsExpected = true;
        visitor.IsReturning = true;
        visitor.Fetched = false;
        visitor.Arrival = new Arrival(moveFirst: true);
        Arrive(visitor);
        return BuildRefusal.None;
    }

    // The character stands in another area than its island: inside a house the game's own door let it into, or where
    // its save put it. The platform moves the player to where the island's arrivals stand, with a load of their game
    // (PlayerTeleportEvent), which then asks for the island again with its new pawn. Asked once: where that did not
    // bring them, they hear that the island is out of reach, and nothing loads their game over and over.
    private void Fetch(Visitor visitor, IslandSite site, Vector3 spot, float? yaw)
    {
        if (visitor.Fetched || !entities.TryLookup(visitor.Id, out Player player))
        {
            rpc.SendIslandOutOfReach(visitor.Id);
            return;
        }

        visitor.Fetched = true;
        visitor.IsExpected = true;
        networked.Raise(new PlayerTeleportEvent { Player = player, Area = new AreaId(site.Area), Position = site.Frame.ToWorld(spot), Rotation = yaw ?? 0f });
        logger.LogInformation("[CyrodiilCreative] {Player} stands in another area than its island, and is moved to {Area}.", visitor.Id, site.Area);
    }

    // Where the player's character stands, in the measures of the island they are on: null where the server cannot see
    // it, or it stands in another area than the island.
    private Vector3? StandsAt(Visitor visitor)
    {
        if (!ledger.Sessions.TryFind(visitor.Id, out var session) || !entities.TryLookup(visitor.Id, out MainCharacter main)
            || !entities.TryGetScope(main, out Area scope))
            return null;

        var site = SiteOf(session.Island);
        return scope.FullAreaId.Area == new AreaId(site.Area) ? site.Frame.ToLocal(main.Position) : null;
    }

    // The nickname of each player whose game has not said it yet, asked of the platform once a second: a game names its
    // player a moment after it connects. Cleaned (Visitor.TryName), and written as the account's last as it is learned,
    // and a bar of the account on an island in use is listed by it from then.
    private void LearnNicknames()
    {
        foreach (var visitor in _visitors.Values)
        {
            if (visitor.Nickname.Length > 0 || Time.Elapsed - visitor.NicknameAskedAt < NicknameAskSeconds)
                continue;

            visitor.NicknameAskedAt = Time.Elapsed;
            if (!entities.TryLookup(visitor.Id, out Player player) || !visitor.TryName(player.Nickname.ToString()))
                continue;

            ledger.Store.SaveNickname(visitor.Account, visitor.Nickname, DateTimeOffset.UtcNow);
            _access?.Named(visitor.Account, visitor.Nickname);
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

    // A flyer is out of the game's physics, and its own game moves it. With HideFlyers on nobody draws it either, the
    // flyer included.
    private void SetFlying(Visitor visitor, bool flying)
    {
        if (!entities.TryLookup(visitor.Id, out Player player))
            return;

        player.IgnoresCollision = flying;
        player.IsFrozen = flying;
        player.IsHidden = flying && config.HideFlyers;
    }

    // A visit the gate lets through is one more for the visitor's account.
    private BuildRefusal Visit(Visitor visitor, Guid owner)
    {
        var refusal = Gate.Visit(visitor, owner);
        if (refusal == BuildRefusal.None)
            Stats.Visited(visitor.Id);

        return refusal;
    }

    // A visit or the way home, within what one game may ask in a while: each reads an island the update thread waits
    // for, and has the game load. Refused, the player stays where they are and hears why.
    private void Go(PlayerId id, Func<Visitor, BuildRefusal> go)
    {
        if (!_visitors.TryGetValue(id, out var visitor))
            return;

        var refusal = visitor.Goings.TrySpend(Time.Elapsed) ? go(visitor) : BuildRefusal.TooSoon;
        if (refusal != BuildRefusal.None)
            Refused(id, IslandBuilds.NoTag, refusal);
    }

    // The page asks as its Islands tab shows the islands to visit: each answer goes over every island listed.
    private void OnIslandsAsked(PlayerId id)
    {
        if (!_visitors.TryGetValue(id, out var visitor))
            return;

        if (visitor.ListAsks.TrySpend(Time.Elapsed))
            Listing.Ask(id, visitor.Account);
        else
            Refused(id, IslandBuilds.NoTag, BuildRefusal.TooFast);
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

    // As the owner's catalogue opens. It spends of the budget of changes, as each works out how every slot differs from
    // the island, and past it the backups shown stay as they were.
    private void OnBackupsAsked(PlayerId id)
    {
        if (_visitors.TryGetValue(id, out var visitor) && visitor.Changes.TrySpend(Time.Elapsed))
            Backups.Ask(id, visitor.Account);
    }

    // A star spends of the builder's budget of changes, as each writes the account's favourites.
    private void OnFavouriteAsked(PlayerId id, string? key, bool on)
    {
        if (!_visitors.TryGetValue(id, out var visitor))
            return;

        if (visitor.Changes.TrySpend(Time.Elapsed))
            Accounts.SetFavourite(id, key, on);
        else
            Accounts.RefuseFavourite(id, BuildRefusal.TooFast);
    }

    public void Refused(PlayerId builder, int tag, BuildRefusal refusal) => rpc.SendBuildRefused(builder, tag, refusal.ToString());

    public void Placed(PlayerId to, long island, int tag, long[] ids, string[] keys, float[] numbers) =>
        rpc.SendPiecesPlaced(to, island, tag, ids, keys, numbers);

    public void Moved(PlayerId to, long island, int tag, long[] ids, float[] numbers) => rpc.SendPiecesMoved(to, island, tag, ids, numbers);

    public void Removed(PlayerId to, long island, int tag, long[] ids) => rpc.SendPiecesRemoved(to, island, tag, ids);

    public void Used(PlayerId builder, string[] keys) => Accounts.Use(builder, keys);

    public void Favourites(PlayerId to, string[] keys) => rpc.SendAccountFavourites(to, keys);

    public void Recent(PlayerId to, string[] keys) => rpc.SendAccountRecent(to, keys);

    public void Refused(PlayerId to, BuildRefusal refusal) => Refused(to, IslandBuilds.NoTag, refusal);

    public void ShowBackups(PlayerId to, long island, int saved, int pieces, string[] notes, string[] weathers, long[] numbers) =>
        rpc.SendIslandBackups(to, island, saved, pieces, notes, weathers, numbers);

    public void PutInFlight(PlayerId visitor)
    {
        if (_visitors.TryGetValue(visitor, out var each))
            SetFlying(each, flying: true);
    }

    public void BroughtBack(PlayerId to, long island) => rpc.SendIslandBroughtBack(to, island);

    public void ShowGroups(PlayerId to, IReadOnlyList<GroupHeader> groups)
    {
        GroupWire.Write(groups, out var ids, out var names, out var covers, out var numbers);
        rpc.SendSavedGroups(to, ids, names, covers, numbers);
    }

    public void ShowGuides(PlayerId to, string[] guides) => rpc.SendGuidesSeen(to, guides);

    public void GroupPieces(PlayerId to, long group, IReadOnlyList<GroupPiece> pieces) =>
        rpc.SendGroupPieces(to, group, [.. pieces.Select(piece => piece.Key)], PieceWire.Write([.. pieces.Select(piece => piece.Spot)]));

    public void ShowAccess(PlayerId to, long island, string access, bool arrival, string[] barred, string[] names, bool coBuildersAlone) =>
        rpc.SendIslandAccess(to, island, access, arrival, barred, names, coBuildersAlone);

    public void ShowPeople(PlayerId to, long island, long[] players, string[] names, long[] roles) => rpc.SendIslandPeople(to, island, players, names, roles);

    public void ShowRole(PlayerId to, long island, string owner, IslandRole role, bool mayBuild) => rpc.SendRoleOnIsland(to, island, owner, (int)role, mayBuild);

    public void ShowCoBuilders(PlayerId to, long island, string[] accounts, string[] names, long[] online) =>
        rpc.SendIslandCoBuilders(to, island, accounts, names, online);

    public void ShowIslands(PlayerId to, IReadOnlyList<IslandCard> cards)
    {
        VisitWire.Write(cards, out var owners, out var names, out var weathers, out var locations, out var numbers);
        rpc.SendIslandList(to, owners, names, weathers, locations, numbers);
    }

    public void ShowPlayers(PlayerId to, long[] players, string[] names) => rpc.SendOnlinePlayers(to, players, names);

    public void Invited(PlayerId to, string owner, string name) => rpc.SendInvited(to, owner, name);

    public bool TryFindPlayer(long number, out PlayerId player, out Guid account)
    {
        foreach (var visitor in _visitors.Values)
        {
            if ((long)visitor.Id.RawValue == number)
            {
                player = visitor.Id;
                account = visitor.Account;
                return true;
            }
        }

        player = default;
        account = Guid.Empty;
        return false;
    }

    public bool IsOnline(Guid account) => _ofAccount.ContainsKey(account);

    public string NicknameOf(PlayerId player) => _visitors.TryGetValue(player, out var visitor) ? visitor.Nickname : "";

    // The nickname of a connected player of this account, empty for none.
    private string NicknameOfAccount(Guid account) => _ofAccount.TryGetValue(account, out var player) ? NicknameOf(player) : "";

    // Every connected player, for the list of islands and whom to invite.
    private IReadOnlyCollection<OnlinePlayer> Online() => [.. _visitors.Values.Select(visitor => new OnlinePlayer(visitor.Id, visitor.Account, visitor.Nickname))];

    public void SendHome(PlayerId guest, string owner, HomeReason reason)
    {
        if (_visitors.TryGetValue(guest, out var visitor))
            Gate.SendHome(visitor, owner, reason);
    }

    public void WeatherSet(IslandSession session)
    {
        var island = session.Island;
        skies.Apply(session);
        foreach (var each in session.Visitors)
            rpc.SendIslandWeather(each, island.Id, island.Weather);

        if (island.Weather == IslandWeathers.TheGames)
            logger.LogInformation("[CyrodiilCreative] Island #{Island} is in the game's own weather again.", island.Id);
        else
            logger.LogInformation("[CyrodiilCreative] Island #{Island} is held in the weather {Weather}.", island.Id, island.Weather);
    }

    public void GroundSet(IslandSession session)
    {
        var island = session.Island;
        foreach (var each in session.Visitors)
            rpc.SendIslandGround(each, island.Id, island.Ground);
    }

    public void HourSet(IslandSession session)
    {
        var island = session.Island;
        foreach (var each in session.Visitors)
            rpc.SendIslandHour(each, island.Id, island.HourShift);

        if (island.HourShift == IslandHours.NoShift)
            logger.LogInformation("[CyrodiilCreative] Island #{Island} goes by the world's time again.", island.Id);
        else
            logger.LogInformation("[CyrodiilCreative] Island #{Island}'s sky is {Shift:0.##} hours ahead of the world's clock.", island.Id, island.HourShift);
    }

    public void SizeSet(IslandSession session)
    {
        var island = session.Island;
        var frame = SiteOf(island).Frame;
        foreach (var each in session.Visitors)
            rpc.SendIslandSized(each, island.Id, island.Size, frame.Write());

        Access.Resized(session);
        logger.LogInformation("[CyrodiilCreative] Island #{Island} is {Side:0} m wide.", island.Id, frame.Shape.Side / 100f);
    }

    // The hour of the day the world's clock says, which is one for the whole server.
    private float WorldHour() => (float)entities.World.As<GameTime>().TimeOfDay.TotalHours;

    // Where arrivals on an island stand, in its own measures, and the way they look: null for as they came.
    private readonly record struct ArrivalPlace(Vector3 Position, float? Yaw);
}
