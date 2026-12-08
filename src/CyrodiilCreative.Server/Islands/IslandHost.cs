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
// world as they connect, if its access lets them on it (IslandGate). Their game asks for the island each time it has
// a new pawn (a join, the end of a load): the server sends the island whole, brings the character to it (Arrival),
// where the island's arrivals stand, and has it fly, since the ground stands in a game only some seconds after a load.
// What a builder asks to change goes to IslandBuilds, whose answers go out from here. The island's weather is its
// owner's to set, and IslandSkies holds its world's sky in it. Each account's piece lists are AccountLists', read as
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
    CreativeConfig config,
    ILogger logger) : IBackupAnswers, IAccountAnswers, IGroupAnswers, IGuideAnswers, IAccessAnswers, IPeopleAnswers, IDirectoryAnswers
{
    // How often the platform is asked for the nickname of a player whose game has not said it yet.
    private const float NicknameAskSeconds = 1f;

    private readonly Dictionary<PlayerId, Visitor> _visitors = [];

    // The connected player of each account: the platform gives an account one.
    private readonly Dictionary<Guid, PlayerId> _ofAccount = [];

    private AreaId _area;

    // Where every island stands: each in a world of its own, so all in the one place.
    private IslandFrame _frame;

    private IslandBuilds? _builds;

    // A player put on another island's world builds nothing until their game asks for that island with a new pawn: it
    // shows the island they left until its load.
    private IslandBuilds Builds => _builds ??= new IslandBuilds(ledger.Sessions, ledger.Desk, ledger.Store.Save, ledger.Store.SaveWeather, this,
        id => _visitors.TryGetValue(id, out var visitor) && visitor.ChangedIsland, Stats.Built, ledger.Store.SaveGround);

    private AccountStats? _stats;

    private AccountStats Stats => _stats ??= new AccountStats(ledger.Store);

    private AccountLists? _accounts;

    private AccountLists Accounts => _accounts ??= new AccountLists(ledger.Store, ledger.Catalogue, this, logger);

    private IslandBackups? _backups;

    private IslandBackups Backups => _backups ??= new IslandBackups(ledger.Sessions, ledger.Store, this, logger);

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
        rpc.WeatherAsked += (id, weather) => Change(id, IslandBuilds.NoTag, visitor => Builds.SetWeather(id, visitor.Account, weather));
        rpc.GroundAsked += (id, ground) => Change(id, IslandBuilds.NoTag, visitor => Builds.SetGround(id, visitor.Account, ground));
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
                return;
            case WorldEntry.Refused:
                // In the world they are in, the player would stand at the one origin with everyone else refused.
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
            changedIsland = visitor.ChangedIsland;
            visitor.ChangedIsland = false;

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

        visitor.Arrival = new Arrival(moveFirst: changedIsland);
        Arrive(visitor);
    }

    // The island whole, with what the player is on it, so their game knows it from the start: RoleOnIsland follows with
    // the owner's nickname.
    private void Send(PlayerId id, IslandSession session, IslandRole role, bool mayBuild)
    {
        var island = session.Island;
        rpc.SendIslandBegin(id, island.Id, _frame.Write(), ledger.Desk.MostPieces, (int)role, mayBuild);
        foreach (var part in island.Pieces.Chunk(PieceWire.MostPerMessage))
        {
            PieceBatch.Write(part, out var ids, out var keys, out var numbers);
            rpc.SendIslandPieces(id, island.Id, ids, keys, numbers);
        }

        rpc.SendIslandEnd(id, island.Id);
        rpc.SendIslandWeather(id, island.Id, island.Weather);
        rpc.SendIslandGround(id, island.Id, island.Ground);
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
                // Where the owner set, looking the way they looked, else over the middle of the slab. A spot the
                // island's shape does not take now (the config changed it) is passed over.
                var spot = ledger.Sessions.TryFind(visitor.Id, out var session) ? session.Island.Arrival : null;
                if (spot is { } kept && !_frame.Shape.IsArrivalSpot(kept.Position))
                    spot = null;

                main.Position = _frame.ToWorld(spot?.Position ?? new Vector3(0f, 0f, config.Island.ArrivalHeight));
                if (spot is { } set)
                    main.Rotation = set.Yaw;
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

    // Where the player's character stands, in the island's own measures: null where the server cannot see it, or it
    // stands in another area than the islands'.
    private Vector3? StandsAt(Visitor visitor)
    {
        if (!entities.TryLookup(visitor.Id, out MainCharacter main) || !entities.TryGetScope(main, out Area scope) || scope.FullAreaId.Area != _area)
            return null;

        return _frame.ToLocal(main.Position);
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
        VisitWire.Write(cards, out var owners, out var names, out var weathers, out var numbers);
        rpc.SendIslandList(to, owners, names, weathers, numbers);
    }

    public void ShowPlayers(PlayerId to, long[] players, string[] names) => rpc.SendOnlinePlayers(to, players, names);

    public void Invited(PlayerId to, string owner, string name) => rpc.SendInvited(to, owner, name);

    public bool TryFindPlayer(long number, out PlayerId player, out Guid account)
    {
        foreach (var visitor in _visitors.Values)
        {
            if ((long)visitor.Id.RawValue == number)
            {
                (player, account) = (visitor.Id, visitor.Account);
                return true;
            }
        }

        (player, account) = (default, Guid.Empty);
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
}
