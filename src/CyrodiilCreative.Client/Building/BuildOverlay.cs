using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Network;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Client.Players;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using Microsoft.Extensions.Logging;
using ReadyM.Cef;
using ReadyM.Cef.Rpc;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The mode's page, over the whole screen. While the player builds it is a picture the mouse passes through: the dot at
// the crosshair, the bar of nine pieces, how full the island is and what the keys do. The page holds the mouse and keys
// while its Pieces window (Tab) or the island's panel (O) is open, and in the precise tool (PreciseTool) except while
// the builder looks round: there
// it draws the gizmo and the panel, and says every click, drag and key as one message, PreciseDo, an action and its
// numbers. The page keeps the bar's pieces and says them when it loads, and is sent the account's piece lists
// (AccountPieces), its saved groups (OwnGroups), the island's backups (OwnBackups) and its access (OwnAccess), and the
// islands the player may visit (OwnVisits) and the guides the account has seen (OwnGuides) as they change.
//
// In the view from above (Overview) the page holds the mouse and keys as well, and says each thing the builder does
// with them as one message, OverviewDo: the tool then acts where the cursor is.
//
// The page has two surfaces of its own, one open at a time, and the game says which as it opens one: Tab the Pieces
// window, and O the island's panel, on any island, building or not (B does the same on an island the player may not
// build on). The panel is docked at an edge of the screen and leaves the game in sight beside it, but the page holds
// the mouse and keys for it as for the window: the tool does nothing under either. The page goes from one to the
// other by itself, and closes either (CreativeCloseCatalogue): Tab or Esc the window, O or Esc the panel. The page
// decides when a guide's card rises, and holds the mouse and keys while one is up, as it does for its surfaces.
//
// In the photo mode (PhotoMode) the page is a picture again, with the mode's panel in place of the HUD: the keys are
// heard by the game half (BuildKeys), and the page is sent what the panel shows, and once as it loads the looks there
// are, with the numbers their pictures are drawn from. No window opens over the mode.
//
// The HUD, the precise tool's state and the photo mode's, written every frame, are each written by themselves: one
// that throws is said in the log once (SayFailed) and left out, and the rest still goes. An exception that left Update would stop every
// later service of the tick, each frame, and the page with the mouse held would answer nothing.
[Service]
internal sealed partial class BuildOverlay(
    CefHost cef,
    BuildTool tool,
    PreciseTool precise,
    Overview overview,
    PhotoMode photo,
    PiecePictures pictures,
    AccountPieces account,
    OwnBackups backups,
    OwnGroups groups,
    OwnAccess access,
    OwnVisits visits,
    OwnGuides guides,
    BuildSounds sounds,
    IslandWorld island,
    Flight flight,
    GameMenus menus,
    PawnWatch pawn,
    RpcHandlers rpc,
    ILogger logger)
{
    private const string Host = "creative";
    private const string Url = $"readym://{Host}/index.html";
    private const int Layer = 5;
    private const char BarSeparator = '|';

    // The page's two surfaces, by the names the page knows them by: the Pieces window and the island's panel.
    private const string PiecesTab = "pieces";
    private const string IslandTab = "island";

    // The game rebuilds the overlay CEF draws on after every load, and a page shown before it is there never comes up,
    // without a word. So the page is shown again this long after each new pawn.
    private const float OverlaySettleSeconds = 1f;

    // The game takes the input back on its own, without a word, as a save loads or its pause menu closes.
    private const float HoldAgainSeconds = 1f;

    private const float PiecesEverySeconds = 0.5f;

    // A point of the screen is said to the page to this many places: a ten-thousandth of the screen is under a pixel,
    // and a view that sways by less than that sends nothing.
    private const int ScreenPlaces = 4;

    private ViewportHandle _viewport;
    private BrowserHandle _browser;
    private bool _created;
    private bool _ready;
    private bool _catalogueOpen;
    private bool _hidden;

    // Whether the photo mode was on the frame before: the page shows again as the mode comes and as it goes.
    private bool _photoWasOn;

    // A guide's card is up on the page.
    private bool _cardOpen;

    // The island's panel was opened while not building (O on foot, or B on an island the player may not build on): it
    // stays open without building.
    private bool _islandsOnly;

    // The surface last opened, which a page loaded anew is told again.
    private string _tab = PiecesTab;

    // The page has the mouse and keys: one of its surfaces or a guide's card is open, the precise tool is on and the builder
    // is not looking round, or the view from above is on.
    private bool _holding;

    // The parts of Update that threw, each said in the log once.
    private readonly HashSet<string> _failed = [];

    // What the page shows of the tool and the island, of the precise tool, and of the photo mode.
    private readonly PageJson _hud = new();
    private readonly PageJson _precise = new();
    private readonly PageJson _photo = new();

    // The island's pieces changed since the page was last sent them, and when it was.
    private bool _piecesChanged = true;
    private float _piecesSentAt;
    private int? _shownFor;
    private float _lastHeld;

    // The version of the account's lists the page was last sent, -1 for none.
    private int _accountSent = -1;

    // The version of the backups the page was last sent, and for which island: -1 for none.
    private SentCopy _backupsSent = SentCopy.None;

    // The version of the saved groups the page was last sent, -1 for none.
    private int _groupsSent = -1;

    // The version of the island's access the page was last sent, and for which island: -1 for none.
    private SentCopy _accessSent = SentCopy.None;

    // The version of the islands to visit the page was last sent, -1 for none.
    private int _visitsSent = -1;

    // The version of the guides seen the page was last sent, -1 for none.
    private int _guidesSent = -1;

    // Only in Start: CEF freezes its configuration once the mods have started.
    private void Start()
    {
        var directory = Path.GetDirectoryName(typeof(BuildOverlay).Assembly.Location)!;
        cef.RegisterFolder(Host, Path.Combine(directory, "web"));
        tool.Refused += Toast;
        tool.Noticed += Toast;
        island.Refused += Toast;
        island.OutOfReach += OnOutOfReach;
        island.BroughtBack += OnBroughtBack;
        precise.Refused += Toast;
        precise.Noticed += Toast;
        groups.Noticed += Toast;
        island.Model.Changed += OnIslandChanged;
        pictures.Drawn += OnPictureDrawn;
    }

    private void Stop()
    {
        tool.Refused -= Toast;
        tool.Noticed -= Toast;
        island.Refused -= Toast;
        island.OutOfReach -= OnOutOfReach;
        island.BroughtBack -= OnBroughtBack;
        precise.Refused -= Toast;
        precise.Noticed -= Toast;
        groups.Noticed -= Toast;
        island.Model.Changed -= OnIslandChanged;
        pictures.Drawn -= OnPictureDrawn;
        _catalogueOpen = false;
        _cardOpen = false;
        if (_holding)
        {
            // Whatever the tools say as the mod stops: the game has its mouse and keys back.
            _holding = false;
            menus.IsPageHolding = false;
            menus.IsPageBuilding = false;
            LetGo();
        }
    }

    private void OnPictureDrawn(string key, string picture)
    {
        if (_ready)
            SendPicture(_browser, key, picture);
    }

    private void OnIslandChanged() => _piecesChanged = true;

    // The island card says so once (the page's Hud).
    private void OnBroughtBack()
    {
        if (_ready)
            SendBroughtBack(_browser);
    }

    // Tab while building: the Pieces window. A group in hand is let go: the pieces give the hand something else.
    public void OpenCatalogue()
    {
        if (_catalogueOpen || !_ready || !tool.IsOn || precise.IsOn || photo.IsOn)
            return;

        tool.LetGoOfGroup();
        Open(PiecesTab);
    }

    // O, on any island, building or not, and B on an island the player may not build on: the island's panel, its
    // owner's sections or, away from home, the way home and who is on the island, with the islands to visit in both.
    public void OpenIslands()
    {
        if (_catalogueOpen || !_ready || precise.IsOn || photo.IsOn)
            return;

        Open(IslandTab);
    }

    // The owner's backups are asked for anew, so their card says how each differs from the island as it is now.
    private void Open(string tab)
    {
        _catalogueOpen = true;
        _islandsOnly = !tool.IsOn;
        _tab = tab;
        ApplyHold();
        SendCatalogue(_browser, true, tab);
        sounds.Play(BuildSound.Open);
        if (island.Model.Role == IslandRole.Owner)
            backups.Ask();
    }

    // F1, building or not, as in Minecraft: everything of the page away, for a look at the island alone or a picture of
    // it, and back. A load brings it back too: whoever comes onto an island sees where they are.
    public void ToggleHidden() => _hidden = !_hidden;

    public bool IsHidden => _hidden;

    // One of the page's two surfaces is open: the page has the keys, and hears the island's key itself (BuildKeys).
    public bool IsWindowOpen => _catalogueOpen;

    // H: the card of all keys, up or away. The page knows which, and which keys are true of what the player does now.
    public void ToggleKeys()
    {
        if (_ready && pawn.InWorld)
            SendToggleKeys(_browser);
    }

    public void CloseCatalogue()
    {
        if (!_catalogueOpen)
            return;

        _catalogueOpen = false;
        _islandsOnly = false;
        ApplyHold();
        sounds.Play(BuildSound.Close);
        if (_ready)
            SendCatalogue(_browser, false, _tab);
    }

    // The page takes the mouse and keys, or gives them back to the game, as its two surfaces, a guide's card, the precise
    // tool and the view from above say. For a surface of its own nothing of the tool acts under it; for the view from
    // above the tool acts, through the page.
    private void ApplyHold()
    {
        var window = _created && (_catalogueOpen || _cardOpen || (precise.IsOn && !precise.IsLooking));
        var wanted = window || (_created && overview.IsOn);
        menus.IsPageHolding = window;
        menus.IsPageBuilding = wanted && !window;
        if (wanted == _holding)
            return;

        _holding = wanted;
        if (wanted)
        {
            cef.SetInputMode(_viewport, CefInputMode.Exclusive);
            Hold();
            return;
        }

        LetGo();
    }

    private void LetGo()
    {
        cef.SetInputMode(_viewport, CefInputMode.DisplayOnly);
        cef.SetFocused(_viewport, false);
        cef.SetCursorVisible(false);
        cef.SetUiInputMode(false);
    }

    [UpdateOrder(30)]
    private void Update()
    {
        if (!pawn.InWorld)
            return;

        // The page is made once the pawn has settled, not in the frame the world came up in, and shown in the frame it
        // is made in. A page made in the world's first frame and shown later can stay 1 by 1 and never come up: the
        // game's log then never says "Viewport 1 page shown: wants" the screen's size.
        if (!_created)
        {
            if (!pawn.HasSettled(OverlaySettleSeconds))
                return;

            Create();
        }

        if (_shownFor != pawn.Number && pawn.HasSettled(OverlaySettleSeconds))
        {
            _shownFor = pawn.Number;
            _hidden = false;
            cef.SetVisible(_viewport, true);
        }

        // The precise tool and the view from above are worked on the page, which then shows whatever F1 hid.
        if (precise.IsOn || overview.IsOn || photo.IsOn != _photoWasOn)
            _hidden = false;

        _photoWasOn = photo.IsOn;

        // Building ended with a surface open (B is heard under it too): the page lets the mouse and keys go. The
        // island's panel opened while not building was never building.
        if (!tool.IsOn && !_islandsOnly)
            CloseCatalogue();

        ApplyHold();
        if (!_ready)
            return;

        if (_holding && Time.Elapsed - _lastHeld >= HoldAgainSeconds)
            Hold();

        try
        {
            WriteHud(_hud.Begin());
            if (_hud.TryEnd(out var hud))
                SendHud(_browser, hud);
        }
        catch (Exception exception)
        {
            SayFailed("the HUD", exception);
        }

        if (account.Version != _accountSent)
        {
            _accountSent = account.Version;
            SendAccount(_browser, WriteAccount());
        }

        if (new SentCopy(backups.Version, island.Model.IslandId) != _backupsSent)
        {
            _backupsSent = new SentCopy(backups.Version, island.Model.IslandId);
            SendBackups(_browser, WriteBackups());
        }

        if (groups.Version != _groupsSent)
        {
            _groupsSent = groups.Version;
            SendGroups(_browser, Write(groups.Write));
        }

        if (new SentCopy(access.Version, island.Model.IslandId) != _accessSent)
        {
            _accessSent = new SentCopy(access.Version, island.Model.IslandId);
            SendAccess(_browser, Write(access.Write));
        }

        if (visits.Version != _visitsSent)
        {
            _visitsSent = visits.Version;
            SendIslands(_browser, Write(visits.Write));
        }

        if (guides.Version != _guidesSent)
        {
            _guidesSent = guides.Version;
            SendGuides(_browser, Write(guides.Write));
        }

        // Why the player was sent home, once the page shows over their own island; who invited them; and as a co-builder
        // whether they may build now: once the page shows over the island they are on.
        if (_shownFor == pawn.Number)
        {
            if (access.TryTakeSentHome(out var code, out var owner))
                SendToast(_browser, code, owner);

            if (visits.TryTakeNotice(out var notice, out var by))
                SendToast(_browser, notice, by);

            if (visits.TryTakeInvitation(out var invitedBy))
                SendInvited(_browser, invitedBy);
        }

        try
        {
            WritePrecise(_precise.Begin());
            if (_precise.TryEnd(out var state))
                SendPrecise(_browser, state);
        }
        catch (Exception exception)
        {
            SayFailed("the precise tool", exception);
        }

        try
        {
            photo.Write(_photo.Begin());
            if (_photo.TryEnd(out var shot))
                SendPhoto(_browser, shot);
        }
        catch (Exception exception)
        {
            SayFailed("the photo mode", exception);
        }

        // The island's pieces for the page's list, while the precise tool shows it: again when they change, not more
        // often than this.
        if (precise.IsOn && _piecesChanged && Time.Elapsed - _piecesSentAt >= PiecesEverySeconds)
        {
            _piecesChanged = false;
            _piecesSentAt = Time.Elapsed;
            SendPrecisePieces(_browser, WritePieces());
        }
    }

    // A part of what the page is sent threw: said once, and the part is tried again next frame.
    private void SayFailed(string part, Exception exception)
    {
        if (_failed.Add(part))
            logger.LogError(exception, "[CyrodiilCreative] The page was not sent {Part}. Said once.", part);
    }

    // Full screen, so the page scales with the window. Clicks pass through it until its catalogue opens.
    private void Create()
    {
        _created = true;
        _viewport = cef.CreateViewport(zOrder: Layer);
        cef.SetPlacement(_viewport, ViewportPlacement.FullScreen);
        cef.SetInputMode(_viewport, CefInputMode.DisplayOnly);

        var browser = cef.CreateBrowser();
        browser.Navigate(Url);
        _browser = browser.Handle;
        cef.Assign(_viewport, _browser);
        logger.LogInformation("[CyrodiilCreative] Page {Url} created.", Url);
    }

    private void Hold()
    {
        _lastHeld = Time.Elapsed;
        cef.SetUiInputMode(true);
        cef.SetCursorVisible(true);
        cef.SetFocused(_viewport, true);
        cef.SetPageFocused(_browser, true);
    }

    private void OnOutOfReach() => Toast(BuildNotice.OutOfReach);

    // A short line for the builder: a refusal, or a BuildNotice.
    public void Toast(BuildRefusal refusal) => Toast(refusal.ToString());

    private void Toast(string code)
    {
        if (_ready)
            SendToast(_browser, code, "");
    }

    // What the page shows of the tool and the island.
    private void WriteHud(Utf8JsonWriter json)
    {
        var model = island.Model;
        json.WriteStartObject();
        json.WriteBoolean("building", tool.IsOn);
        json.WriteBoolean("onIsland", model.Frame is not null);
        json.WriteBoolean("mayBuild", model.MayBuild);
        json.WriteString("role", AccessCopy.RoleName(model.Role));
        json.WriteString("owner", model.OwnerName);
        json.WriteString("weather", model.Weather);
        json.WriteString("ground", model.Ground);
        json.WriteNumber("hourShift", model.HourShift);
        json.WriteString("location", model.Location);

        // How big the island is, and each size it can have: its side in metres, and how many pieces would stand outside.
        json.WriteString("size", model.Size);
        json.WriteStartArray("sizes");
        foreach (var size in model.Sizes)
        {
            json.WriteStartObject();
            json.WriteString("key", size.Key);
            json.WriteNumber("side", MathF.Round(size.Side / 100f));
            json.WriteNumber("outside", size.Outside);
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteBoolean("overview", overview.IsOn);
        json.WriteBoolean("flying", flight.IsAloft);
        json.WriteBoolean("arriving", flight.IsArriving);
        json.WriteBoolean("off", island.IsOff);
        json.WriteNumber("pace", flight.Pace);
        json.WriteNumber("slot", tool.Slot);
        json.WriteString("held", tool.Held);
        json.WriteNumber("count", model.Count);
        json.WriteNumber("standing", model.Standing);
        json.WriteBoolean("rising", model.IsRising && model.Frame is not null);
        json.WriteNumber("most", model.MostPieces);
        json.WriteNumber("grid", tool.StepsPerTile);
        json.WriteBoolean("gridLines", tool.ShowsGridLines);
        json.WriteBoolean("gridPicker", tool.IsPickingGrid);
        json.WriteString("axis", AxisNames[(int)tool.Axis]);

        // How the piece holds to the surface the aim is on: "Off", "StandOn" or "BackTo".
        json.WriteString("surface", SurfaceNames[(int)tool.Surface]);
        json.WriteNumber("scale", MathF.Round(tool.Scale, 2));
        json.WriteNumber("lift", MathF.Round(tool.Lift));
        json.WriteBoolean("locked", tool.IsHeightLocked);

        // The height the piece is held at (Alt), over the island's ground, in whole centimetres.
        json.WriteNumber("level", MathF.Round(tool.LockedLevel));

        // Whether the piece in hand leans (the page lights its Tilt chip), and the piece of the island the aim is on,
        // by its key, empty for none: the page names it under the crosshair with what the buttons do to it.
        json.WriteBoolean("tipped", tool.IsTipped);
        json.WriteString("aimed", tool.AimedKey);
        json.WriteBoolean("fits", tool.Fits);
        json.WriteBoolean("moving", tool.IsMoving);

        // The right button is held on a piece: how long the hold takes, in seconds, for the page's ring, 0 for none.
        // And how many holds began: the ring starts anew for each piece the button is held on.
        json.WriteNumber("removing", tool.IsRemoving ? RemoveHold.Seconds : 0f);
        json.WriteNumber("holds", tool.RemoveHolds);

        // Ctrl and Delete are held: how long until every piece of the island goes, in seconds, 0 while they are not.
        json.WriteNumber("clearingIsland", tool.IsClearingIsland ? BuildTool.ClearIslandSeconds : 0f);

        // The game's own world (WorldRefs): whether the empty hand's aim is on a reference of it that the right button,
        // held, would clear, or the button is held on one now (the game outlines no such thing: the page says it at
        // the aim), whether the hold that runs is such a one (its ring has another colour), and how many the island
        // stands without at its location, of how many at most.
        json.WriteBoolean("world", tool.AimsAtWorld || tool.IsClearing);
        json.WriteBoolean("clearing", tool.IsClearing);
        json.WriteNumber("cleared", model.Cleared);
        json.WriteNumber("mostCleared", WorldRefs.MostCleared);
        json.WriteString("group", tool.Group?.Name ?? string.Empty);
        json.WriteNumber("groupPieces", tool.Group?.Keys.Length ?? 0);
        json.WriteBoolean("hidden", _hidden);

        // For the guides: whether a menu of the game's own or the chat's line is up (a card waits for it), and how many
        // times the builder placed and turned since the game started (the checklist).
        json.WriteBoolean("menu", menus.IsGameMenuOpen);
        json.WriteBoolean("gameMenu", menus.IsOwnMenuOpen);
        json.WriteNumber("placings", model.Placings);
        json.WriteNumber("turns", tool.Turns + precise.Turns);
        json.WriteEndObject();
    }

    // What the page shows of the precise tool: what is picked, how the tool is set, and where the gizmo is on the
    // screen.
    private void WritePrecise(Utf8JsonWriter json)
    {
        json.WriteStartObject();
        json.WriteBoolean("on", precise.IsOn);
        if (precise.IsOn)
        {
            json.WriteBoolean("looking", precise.IsLooking);
            json.WriteNumber("most", precise.MostPicked);
            json.WriteStartArray("picked");
            foreach (var id in precise.Picked)
                json.WriteNumberValue(id);
            json.WriteEndArray();
            json.WriteString("primary", precise.Primary?.Key ?? string.Empty);
            json.WriteBoolean("collides", precise.AllCollide);
            json.WriteString("gizmo", precise.Gizmo == PreciseGizmo.Turn ? "turn" : "move");
            json.WriteBoolean("along", precise.AlongPiece);
            json.WriteNumber("grid", precise.StepsPerTile);
            json.WriteNumber("turn", precise.TurnStep);
            json.WriteNumber("lift", precise.LiftStep);

            // How big what is picked is, for a group saved of it: in whole centimetres, so a view that sways sends
            // nothing. None for a pick no group could hold.
            if (precise.PickedSize is { } size)
            {
                json.WriteStartArray("size");
                json.WriteNumberValue(MathF.Round(size.X));
                json.WriteNumberValue(MathF.Round(size.Y));
                json.WriteNumberValue(MathF.Round(size.Z));
                json.WriteEndArray();
            }

            if (precise.TryDescribeGizmo(out var shape))
            {
                json.WriteStartObject("shape");
                WritePoint(json, "c", shape.Center);
                WritePoint(json, "x", shape.X);
                WritePoint(json, "y", shape.Y);
                WritePoint(json, "z", shape.Z);
                json.WriteStartArray("ring");
                foreach (var point in shape.Ring.Span)
                    WritePoint(json, null, point);
                json.WriteEndArray();
                json.WriteEndObject();
            }
        }

        json.WriteEndObject();
    }

    // The axes by the names the page knows them by, in BuildAxis's order.
    private static readonly string[] AxisNames = Enum.GetNames<BuildAxis>();

    // The holds to a surface by the names the page knows them by, in SurfaceHold's order.
    private static readonly string[] SurfaceNames = Enum.GetNames<SurfaceHold>();

    private static void WritePoint(Utf8JsonWriter json, string? name, Vector2? point)
    {
        if (point is not { } at)
        {
            if (name is not null)
                json.WriteNull(name);
            return;
        }

        if (name is null)
            json.WriteStartArray();
        else
            json.WriteStartArray(name);

        json.WriteNumberValue(MathF.Round(at.X, ScreenPlaces));
        json.WriteNumberValue(MathF.Round(at.Y, ScreenPlaces));
        json.WriteEndArray();
    }

    // The account's piece lists, and whether the server has sent them: until then the page offers no star.
    private string WriteAccount()
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteBoolean("ready", account.HasArrived);
            WriteKeys(json, "favourites", account.Lists.Favourites);
            WriteKeys(json, "recent", account.Lists.Recent);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    private string WriteBackups() => Write(backups.Write);

    private static string Write(Action<Utf8JsonWriter> write)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
            write(json);

        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    private static void WriteKeys(Utf8JsonWriter json, string name, IReadOnlyList<string> keys)
    {
        json.WriteStartArray(name);
        foreach (var key in keys)
            json.WriteStringValue(key);

        json.WriteEndArray();
    }

    // The island's pieces for the page's list: an id and a key each.
    private string WritePieces()
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartArray();
            foreach (var piece in island.Model.Pieces.OrderBy(piece => piece.Key, StringComparer.OrdinalIgnoreCase).ThenBy(piece => piece.Id))
            {
                json.WriteStartArray();
                json.WriteNumberValue(piece.Id);
                json.WriteStringValue(piece.Key);
                json.WriteEndArray();
            }

            json.WriteEndArray();
        }

        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    // The page has loaded, again after every reload: it gets the state anew.
    [ReceiveFromCef]
    private void OnCreativeReady(BrowserHandle browser)
    {
        _ready = true;
        _hud.Forget();
        _precise.Forget();
        _photo.Forget();
        _piecesChanged = true;
        _accountSent = -1;
        _backupsSent = SentCopy.None;
        _groupsSent = -1;
        _accessSent = SentCopy.None;
        _visitsSent = -1;
        _guidesSent = -1;

        // A page loaded anew has no card up.
        _cardOpen = false;
        ApplyHold();
        SendCatalogue(browser, _catalogueOpen, _tab);
        SendPhotoLooks(browser, Write(PhotoMode.WriteLooks));
    }

    // A tile of the page shows a piece the catalog has no picture of: the game draws one.
    [ReceiveFromCef]
    private void OnCreativePicture(BrowserHandle browser, string key) => pictures.Ask(key);

    // A number the page said, 0 for none and for what is no number: "NaN" and "Infinity" parse as floats, and one of
    // them given to the camera would have it throw every frame.
    private static float PageNumber(string[] parts, int at) =>
        at < parts.Length && float.TryParse(parts[at], NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && float.IsFinite(number) ? number : 0f;

    // Something the builder did in the precise tool: an action by name and its numbers, a comma between them.
    [ReceiveFromCef]
    private void OnPreciseDo(BrowserHandle browser, string action, string numbers)
    {
        var parts = numbers.Length == 0 ? [] : numbers.Split(',');
        float Number(int at) => PageNumber(parts, at);
        int Whole(int at) => (int)MathF.Round(Number(at));
        bool Flag(int at) => Number(at) != 0f;

        switch (action)
        {
            case "point":
                precise.Point(Number(0), Number(1), Flag(2));
                break;
            case "box":
                precise.Box(Number(0), Number(1), Number(2), Number(3), Flag(4));
                break;
            case "pick" when parts.Length > 0 && long.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var id):
                precise.Pick(id, Flag(1));
                break;
            case "all":
                precise.PickAll();
                break;
            case "none":
                precise.LetGo();
                break;
            case "nudge":
                precise.Nudge(Whole(0), Whole(1));
                break;
            case "raise":
                precise.Raise(Whole(0));
                break;
            case "turn":
                precise.Turn(Whole(0));
                break;
            case "tip":
                precise.Tip(Whole(0));
                break;
            case "lean":
                precise.Lean(Whole(0));
                break;
            case "size":
                precise.Resize(Whole(0));
                break;
            case "straighten":
                precise.Straighten();
                break;
            case "collide":
                precise.ToggleCollision();
                break;
            case "delete":
                precise.Delete();
                break;
            case "duplicate":
                precise.Duplicate();
                break;
            case "floor":
                precise.DropToFloor();
                break;
            case "drag-begin" when Whole(0) is >= 0 and <= (int)PreciseHandle.Ring:
                precise.BeginDrag((PreciseHandle)Whole(0), Number(1), Number(2), Number(3));
                break;
            case "drag-move":
                precise.MoveDrag(Number(0), Number(1));
                break;
            case "drag-end":
                precise.EndDrag(Number(0), Number(1), Flag(2));
                break;
            case "drag-cancel":
                precise.CancelDrag();
                break;
            case "set" when parts.Length == 2:
                precise.Set(parts[0], Number(1));
                break;
            case "look":
                precise.Look(looking: true, held: Flag(0));
                break;
            case "undo":
                precise.CancelDrag();
                rpc.SendUndo();
                break;
            case "redo":
                precise.CancelDrag();
                rpc.SendRedo();
                break;
            case "leave":
                precise.Leave();
                break;
        }
    }

    // Something the builder did in the view from above: an action by name and its numbers, a comma between them. What
    // the tool does at its aim it does where the cursor was last said to be.
    [ReceiveFromCef]
    private void OnOverviewDo(BrowserHandle browser, string action, string numbers)
    {
        if (!overview.IsOn)
            return;

        var parts = numbers.Length == 0 ? [] : numbers.Split(',');
        float Number(int at) => PageNumber(parts, at);
        int Whole(int at) => (int)MathF.Round(Number(at));

        switch (action)
        {
            case "aim":
                overview.AimAt(Number(0), Number(1));
                break;
            case "push":
                overview.Push(Number(0), Number(1), Number(2) != 0f);
                break;
            case "orbit":
                overview.Orbit(Number(0), Number(1));
                break;
            case "zoom":
                // The wheel, which is the view's but while the grid's sizes show (G held): then it goes through them.
                if (tool.IsPickingGrid)
                    tool.StepGrid(Whole(0));
                else
                    overview.Zoom(Whole(0));
                break;
            case "place":
                tool.Place();
                break;
            case "remove-begin":
                tool.BeginRemove(Time.Elapsed);
                break;
            case "remove-end":
                tool.EndRemove();
                break;
            case "copy":
                tool.PickAimed();
                break;
            case "grab":
                tool.Grab();
                break;
            case "let-go":
                tool.LetGo();
                break;
            case "turn":
                tool.BeginTurn(Whole(0), fine: Number(1) != 0f, Time.Elapsed);
                break;
            case "turn-once":
                tool.TurnOnce(Whole(0));
                break;
            case "axis":
                tool.NextAxis();
                break;
            case "straighten":
                tool.Straighten();
                break;
            case "size":
                tool.Resize(Whole(0));
                break;
            case "raise":
                tool.Raise(Whole(0));
                break;
            case "grid":
                tool.PressGridKey(Time.Elapsed);
                break;
            case "grid-lines":
                tool.ToggleGridLines();
                break;
            case "surface":
                tool.NextSurface();
                break;
            case "row":
                tool.PlaceNext();
                break;
            case "undo":
                sounds.Play(BuildSound.Undo);
                rpc.SendUndo();
                break;
            case "redo":
                sounds.Play(BuildSound.Redo);
                rpc.SendRedo();
                break;
            case "pieces":
                OpenCatalogue();
                break;
            case "island":
                OpenIslands();
                break;
            case "leave":
                overview.Leave();
                break;
            case "spin":
                overview.Spin(Number(0), Number(1));
                break;
        }
    }

    // The bar's nine pieces as the page keeps them, by key, an empty one for an empty slot.
    [ReceiveFromCef]
    private void OnCreativeBar(BrowserHandle browser, string keys) => tool.SetBar(keys.Split(BarSeparator));

    // How fast the player flies, as the page kept it from an earlier session, in percent (FlightPace).
    [ReceiveFromCef]
    private void OnCreativePace(BrowserHandle browser, int pace) => flight.SetPace(pace);

    // A slot of the bar picked on the page, or -1 for the empty hand.
    [ReceiveFromCef]
    private void OnCreativeSlot(BrowserHandle browser, int slot) => tool.SelectSlot(slot);

    // The owner picked a weather for the island in the island's panel: a key, empty for the game's own.
    [ReceiveFromCef]
    private void OnCreativeWeather(BrowserHandle browser, string weather)
    {
        if (island.Model.Role == IslandRole.Owner)
            island.SetWeather(weather);
    }

    // The owner picked a ground for the island's slab in the island's panel: a key, empty for the plain slab.
    [ReceiveFromCef]
    private void OnCreativeGround(BrowserHandle browser, string ground)
    {
        if (island.Model.Role == IslandRole.Owner)
            island.SetGround(ground);
    }

    // The owner picked a time of day for the island in the island's panel: a key, empty for the world's own time.
    [ReceiveFromCef]
    private void OnCreativeHour(BrowserHandle browser, string hour)
    {
        if (island.Model.Role == IslandRole.Owner)
            island.SetHour(hour);
    }

    // The owner picked a size for the island in the island's panel: a key, empty for the usual one.
    [ReceiveFromCef]
    private void OnCreativeSize(BrowserHandle browser, string size)
    {
        if (island.Model.Role == IslandRole.Owner)
            island.SetSize(size);
    }

    // The owner picked a location for the island, in the island's panel or as they first arrived: a key, empty for
    // from scratch. The server has everyone on the island load there. Building ends as it is asked, as for a visit:
    // until the load, the island the game shows stands where it stood.
    [ReceiveFromCef]
    private void OnCreativeLocation(BrowserHandle browser, string location)
    {
        if (island.Model.Role != IslandRole.Owner || location == island.Model.Location)
            return;

        tool.End();
        island.SetLocation(location);
    }

    // The owner brings back everything of the game's own world that was cleared at the island's location ("bring-back"),
    // from the island's settings, where the page asks only once the button was held long enough. The server refuses
    // anyone but the owner.
    [ReceiveFromCef]
    private void OnCreativeSurroundings(BrowserHandle browser, string action)
    {
        if (action == "bring-back" && island.Model.Role == IslandRole.Owner)
            island.RestoreReferences();
    }

    // The owner takes every piece off the island, from the island's panel, where the page asks only once the button was
    // held long enough. The server refuses anyone but the owner.
    [ReceiveFromCef]
    private void OnCreativeClearIsland(BrowserHandle browser) => tool.ClearIsland(Time.Elapsed);

    // A piece starred on the page, or not. The page offers no star past the most favourites; were it to, the star is
    // refused here.
    [ReceiveFromCef]
    private void OnCreativeFavourite(BrowserHandle browser, string key, bool on)
    {
        if (!account.TrySetFavourite(key, on))
            Toast(BuildRefusal.FavouritesFull);
    }

    // What the owner did on the backups' card: "save" a slot under a note, "clear" one, or "bring-back" one, which
    // the page asks only once the button was held long enough. The server refuses anyone but the owner.
    [ReceiveFromCef]
    private void OnCreativeBackup(BrowserHandle browser, string action, int slot, string note)
    {
        if (island.Model.Role != IslandRole.Owner)
            return;

        switch (action)
        {
            case "save":
                backups.Save(slot, note);
                break;
            case "clear":
                backups.Clear(slot);
                break;
            case "bring-back":
                backups.BringBack(slot);
                break;
        }
    }

    // What the builder did with a saved group: "save" what the precise tool has picked under a name, "rename" or
    // "delete" a group by its id, or "take" one in hand. The server refuses a group the account does not have.
    [ReceiveFromCef]
    private void OnCreativeGroup(BrowserHandle browser, string action, long group, string name)
    {
        switch (action)
        {
            case "save" when island.Model.MayBuild:
                groups.Save(name);
                break;
            case "rename":
                groups.Rename(group, name);
                break;
            case "delete":
                groups.Delete(group);
                break;
            case "take" when island.Model.MayBuild:
                groups.Take(group);
                break;
        }
    }

    // What the owner did on the access card: "access" with an AccessWire key, "send-home" or "bar" a player by their
    // number, "unbar" an account by its text, "invite" a connected player or let one build ("co-builder-on") or no longer
    // ("co-builder-off") by their number, "co-builder-remove" an account by its text, "co-builders-alone" with "on" or
    // "off" (co-builders build while the owner is away, or not), "arrival" where the owner stands now, or
    // "reset-arrival". The server refuses anyone but the owner.
    [ReceiveFromCef]
    private void OnCreativeAccess(BrowserHandle browser, string action, string value)
    {
        if (island.Model.Role != IslandRole.Owner)
            return;

        switch (action)
        {
            case "access":
                access.SetAccess(value);
                break;
            case "send-home" when long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var player):
                access.SendHome(player);
                break;
            case "bar" when long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var player):
                access.Bar(player);
                break;
            case "unbar":
                access.Unbar(value);
                break;
            case "invite" when long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var player):
                visits.Invite(player);
                break;
            case "co-builder-on" when long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var player):
                access.SetCoBuilder(player, on: true);
                break;
            case "co-builder-off" when long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var player):
                access.SetCoBuilder(player, on: false);
                break;
            case "co-builder-remove":
                access.RemoveCoBuilder(value);
                break;
            case "co-builders-alone" when value is "on" or "off":
                access.SetCoBuildersAlone(value == "on");
                break;
            case "arrival":
                access.SetArrival();
                break;
            case "reset-arrival":
                access.ResetArrival();
                break;
        }
    }

    // Going to other islands from the Islands tab: "ask" for the islands to visit (as the tab shows them), "visit" one by
    // its owner's account text, "home", or "return" onto the island one is on, from wherever one went off it. The server
    // says whether it lets the player on. Building ends as a visit or the way home is asked: until the load, the island
    // the game shows stands where the one the player goes to does.
    [ReceiveFromCef]
    private void OnCreativeVisit(BrowserHandle browser, string action, string value)
    {
        switch (action)
        {
            case "ask":
                visits.Ask();
                break;
            case "visit":
                tool.End();
                visits.Visit(value);
                break;
            case "home":
                tool.End();
                visits.GoHome();
                break;
            case "return":
                flight.ReturnToIsland();
                break;
        }
    }

    // A guide's card rose on the page, by the guide's name, or went; again: shown again from a "?". While it is up the
    // page holds the mouse and keys, and it closes the card only once the key that closed it is up again, so nothing of
    // that press reaches the game: not Esc its menu, not Space the flight. One that rose over a menu of the game's own or
    // the chat's line, which the page sees only a frame late, is sent away, and rises again once they are closed.
    [ReceiveFromCef]
    private void OnCreativeCard(BrowserHandle browser, string guide, bool open, bool again)
    {
        if (open && menus.IsGameMenuOpen)
        {
            SendCardAway(browser);
            return;
        }

        _cardOpen = open;
        ApplyHold();
        if (open)
            guides.Rose(guide, again);
    }

    // A guide the player has seen (a Guides name): a card closed the first time, or the checklist done.
    [ReceiveFromCef]
    private void OnCreativeGuide(BrowserHandle browser, string guide) => guides.See(guide);

    // Something done on the page that is heard, by a BuildSound's name: a tile under the mouse, a tab, a chip, a button.
    // The page plays nothing itself, so its sounds are the game's and follow the game's volume.
    [ReceiveFromCef]
    private void OnCreativeSound(BrowserHandle browser, string name) => sounds.Play(name);

    // Tab, O, Esc or a pick on the page.
    [ReceiveFromCef]
    private void OnCreativeCloseCatalogue(BrowserHandle browser) => CloseCatalogue();

    // The game's mouse cursor came or went: one of the game's own menus opened or closed.
    [ReceiveFromCef]
    private void OnCreativeCursor(BrowserHandle browser, bool shown) => menus.ReportCursor(shown);

    [SendToCef]
    private partial void SendHud(BrowserHandle browser, string json);

    // A surface of the page opens or closes, and which opens: "pieces" for the window, "island" for the panel.
    [SendToCef]
    private partial void SendCatalogue(BrowserHandle browser, bool open, string tab);

    [SendToCef]
    private partial void SendPrecise(BrowserHandle browser, string json);

    [SendToCef]
    private partial void SendAccount(BrowserHandle browser, string json);

    [SendToCef]
    private partial void SendBackups(BrowserHandle browser, string json);

    [SendToCef]
    private partial void SendBroughtBack(BrowserHandle browser);

    [SendToCef]
    private partial void SendGroups(BrowserHandle browser, string json);

    [SendToCef]
    private partial void SendAccess(BrowserHandle browser, string json);

    // H was pressed while the game has the keys: the page's card of all keys comes up, or goes.
    [SendToCef]
    private partial void SendToggleKeys(BrowserHandle browser);

    // The islands the player may visit and the players they may invite, as JSON (VisitsCopy.Write).
    [SendToCef]
    private partial void SendIslands(BrowserHandle browser, string json);

    // The player was invited onto another's island, by the owner's nickname ("" when the server did not know it).
    [SendToCef]
    private partial void SendInvited(BrowserHandle browser, string owner);

    // The guides the account has seen, as JSON (GuidesCopy.Write).
    [SendToCef]
    private partial void SendGuides(BrowserHandle browser, string json);

    // The card the page just raised came over a menu of the game's own: it goes, unseen, until the menu is closed.
    [SendToCef]
    private partial void SendCardAway(BrowserHandle browser);

    [SendToCef]
    private partial void SendPrecisePieces(BrowserHandle browser, string json);

    // The photo mode as JSON (PhotoMode.Write): whether it is on, the row picked and what is over the game.
    [SendToCef]
    private partial void SendPhoto(BrowserHandle browser, string json);

    // The photo mode's looks as JSON (PhotoMode.WriteLooks), once as the page loads.
    [SendToCef]
    private partial void SendPhotoLooks(BrowserHandle browser, string json);

    // A piece's picture as the game drew it: a PNG as a data URL.
    [SendToCef]
    private partial void SendPicture(BrowserHandle browser, string key, string picture);

    // A short line for the builder, by a code the page has the words for: a BuildRefusal by name, a BuildNotice, or a
    // HomeReason by name. Name: the player the line names (the owner who sent them home, or who lets them build), empty
    // for none.
    [SendToCef]
    private partial void SendToast(BrowserHandle browser, string code, string name);

    // The version of a copy the page was last sent, and the island it was of.
    private readonly record struct SentCopy(int Version, long Island)
    {
        public static readonly SentCopy None = new(-1, 0);
    }
}
