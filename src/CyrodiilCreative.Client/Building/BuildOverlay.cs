using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Client.Players;
using CyrodiilCreative.Common.Building;
using Microsoft.Extensions.Logging;
using ReadyM.Cef;
using ReadyM.Cef.Rpc;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The mode's page, over the whole screen. While the player builds it is a picture the mouse passes through: the dot at
// the crosshair, the bar of nine pieces, how full the island is and what the keys do. Tab opens its catalogue, and only
// then does the page hold the mouse and keys. The page keeps the bar's pieces and says them when it loads.
//
// In the precise tool (PreciseTool) the page holds the mouse and keys too, except while the builder looks round: it
// draws the gizmo and the panel, and says every click, drag and key as one message, PreciseDo, an action and its
// numbers.
[Service]
internal sealed partial class BuildOverlay(
    CefHost cef,
    BuildTool tool,
    PreciseTool precise,
    PiecePictures pictures,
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

    // The game rebuilds the overlay CEF draws on after every load, and a page shown before it is there never comes up,
    // without a word. So the page is shown again this long after each new pawn.
    private const float OverlaySettleSeconds = 1f;

    // The game takes the input back on its own, without a word, as a save loads or its pause menu closes.
    private const float HoldAgainSeconds = 1f;

    private const float PiecesEverySeconds = 0.5f;

    private const float GroundEverySeconds = 0.5f;

    // A point of the screen is said to the page to this many places: a ten-thousandth of the screen is under a pixel,
    // and a view that sways by less than that sends nothing.
    private const int ScreenPlaces = 4;

    private ViewportHandle _viewport;
    private BrowserHandle _browser;
    private bool _created;
    private bool _ready;
    private bool _catalogueOpen;
    private bool _hidden;

    // The page has the mouse and keys: its catalogue is open, or the precise tool is on and the builder is not looking
    // round.
    private bool _holding;

    private string _lastPrecise = string.Empty;

    // Whether the island's ground stands in this game, as last asked, and when: asking is a call into the engine, and
    // the page is written every frame.
    private bool _groundStands;
    private float _groundAskedAt = float.NegativeInfinity;

    // The island's pieces changed since the page was last sent them, and when it was.
    private bool _piecesChanged = true;
    private float _piecesSentAt;
    private int? _shownFor;
    private float _lastHeld;
    private string _lastHud = string.Empty;

    // Only in Start: CEF freezes its configuration once the mods have started.
    private void Start()
    {
        var directory = Path.GetDirectoryName(typeof(BuildOverlay).Assembly.Location)!;
        cef.RegisterFolder(Host, Path.Combine(directory, "web"));
        tool.Refused += Toast;
        tool.Changed += OnToolChanged;
        island.Refused += Toast;
        island.OutOfReach += OnOutOfReach;
        precise.Refused += Toast;
        island.Model.Changed += OnIslandChanged;
        pictures.Drawn += OnPictureDrawn;
    }

    private void Stop()
    {
        tool.Refused -= Toast;
        tool.Changed -= OnToolChanged;
        island.Refused -= Toast;
        island.OutOfReach -= OnOutOfReach;
        precise.Refused -= Toast;
        island.Model.Changed -= OnIslandChanged;
        pictures.Drawn -= OnPictureDrawn;
        CloseCatalogue();
    }

    private void OnPictureDrawn(string key, string picture)
    {
        if (_ready)
            SendPicture(_browser, key, picture);
    }

    private void OnIslandChanged() => _piecesChanged = true;

    // Tab while building.
    public void OpenCatalogue()
    {
        if (_catalogueOpen || !_ready || !tool.IsOn || precise.IsOn)
            return;

        _catalogueOpen = true;
        ApplyHold();
        SendCatalogue(_browser, true);
    }

    // Everything of the page away, for a look at the island alone or a picture of it, and back.
    public void ToggleHidden() => _hidden = !_hidden;

    public void CloseCatalogue()
    {
        if (!_catalogueOpen)
            return;

        _catalogueOpen = false;
        ApplyHold();
        if (_ready)
            SendCatalogue(_browser, false);
    }

    // The page takes the mouse and keys, or gives them back to the game, as its catalogue and the precise tool say.
    private void ApplyHold()
    {
        var wanted = _created && (_catalogueOpen || (precise.IsOn && !precise.IsLooking));
        if (wanted == _holding)
            return;

        _holding = wanted;
        menus.IsPageHolding = wanted;
        if (wanted)
        {
            cef.SetInputMode(_viewport, CefInputMode.Exclusive);
            Hold();
            return;
        }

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
        // is made in: the order Cyrodiil Roleplay's pages keep, which has never left one out. Made in the world's first
        // frame and shown a second later, this page twice stayed 1 by 1 and never came up (the game's log then never
        // says "Viewport 1 page shown: wants" the screen's size).
        if (!_created)
        {
            if (!pawn.HasSettled(OverlaySettleSeconds))
                return;

            Create();
            _shownFor = pawn.Number;
            cef.SetVisible(_viewport, true);
        }

        if (_shownFor != pawn.Number && pawn.HasSettled(OverlaySettleSeconds))
        {
            _shownFor = pawn.Number;
            cef.SetVisible(_viewport, true);
        }

        // The precise tool is worked on the page, which then shows whatever L hid.
        if (precise.IsOn)
            _hidden = false;

        ApplyHold();
        if (!_ready)
            return;

        if (_holding && Time.Elapsed - _lastHeld >= HoldAgainSeconds)
            Hold();

        var hud = WriteHud();
        if (hud != _lastHud)
        {
            _lastHud = hud;
            SendHud(_browser, hud);
        }

        var state = WritePrecise();
        if (state != _lastPrecise)
        {
            _lastPrecise = state;
            SendPrecise(_browser, state);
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

    // Building ended with the catalogue open (B is heard under it too): the page lets the mouse and keys go.
    private void OnToolChanged()
    {
        if (!tool.IsOn)
            CloseCatalogue();
    }

    private void OnOutOfReach() => Toast(BuildNotice.OutOfReach);

    private void Toast(BuildRefusal refusal) => Toast(refusal.ToString());

    private void Toast(string code)
    {
        if (_ready)
            SendToast(_browser, code);
    }

    // What the page shows of the tool and the island, as JSON.
    private string WriteHud()
    {
        var model = island.Model;
        if (Time.Elapsed - _groundAskedAt >= GroundEverySeconds)
        {
            _groundAskedAt = Time.Elapsed;
            _groundStands = model.GroundStands;
        }

        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteBoolean("building", tool.IsOn);
            json.WriteBoolean("onIsland", model.Frame is not null);
            json.WriteBoolean("mayBuild", model.MayBuild);
            json.WriteBoolean("flying", flight.IsFlying);
            json.WriteBoolean("groundStands", _groundStands);
            json.WriteNumber("slot", tool.Slot);
            json.WriteString("held", tool.Held);
            json.WriteNumber("count", model.Count);
            json.WriteNumber("most", model.MostPieces);
            json.WriteNumber("waiting", model.WaitingToStand);
            json.WriteNumber("grid", tool.StepsPerTile);
            json.WriteString("axis", tool.Axis.ToString());
            json.WriteNumber("scale", MathF.Round(tool.Scale, 2));
            json.WriteNumber("lift", MathF.Round(tool.Lift));
            json.WriteBoolean("locked", tool.IsHeightLocked);
            json.WriteBoolean("fits", tool.Fits);
            json.WriteBoolean("moving", tool.IsMoving);
            json.WriteBoolean("hidden", _hidden && tool.IsOn);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    // What the page shows of the precise tool, as JSON: what is picked, how the tool is set, and where the gizmo is on
    // the screen.
    private string WritePrecise()
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteBoolean("on", precise.IsOn);
            if (precise.IsOn)
            {
                json.WriteBoolean("looking", precise.IsLooking);
                json.WriteBoolean("dragging", precise.IsDragging);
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
                if (precise.TryDescribeGizmo(out var shape))
                {
                    json.WriteStartObject("shape");
                    WritePoint(json, "c", shape.Center);
                    WritePoint(json, "x", shape.X);
                    WritePoint(json, "y", shape.Y);
                    WritePoint(json, "z", shape.Z);
                    json.WriteStartArray("ring");
                    foreach (var point in shape.Ring)
                        WritePoint(json, null, point);
                    json.WriteEndArray();
                    json.WriteEndObject();
                }
            }

            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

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
        _lastHud = string.Empty;
        _lastPrecise = string.Empty;
        _piecesChanged = true;
        SendCatalogue(browser, _catalogueOpen);
    }

    // A tile of the page shows a piece the catalog has no picture of: the game draws one.
    [ReceiveFromCef]
    private void OnCreativePicture(BrowserHandle browser, string key) => pictures.Ask(key);

    // Something the builder did in the precise tool: an action by name and its numbers, a comma between them.
    [ReceiveFromCef]
    private void OnPreciseDo(BrowserHandle browser, string action, string numbers)
    {
        var parts = numbers.Length == 0 ? [] : numbers.Split(',');
        float Number(int at) => at < parts.Length && float.TryParse(parts[at], NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : 0f;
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

    // The bar's nine pieces as the page keeps them, by key, an empty one for an empty slot.
    [ReceiveFromCef]
    private void OnCreativeBar(BrowserHandle browser, string keys) => tool.SetBar(keys.Split(BarSeparator));

    // A piece of the catalogue into the hand.
    [ReceiveFromCef]
    private void OnCreativeHold(BrowserHandle browser, string key) => tool.Hold(key);

    // A slot of the bar picked on the page, or -1 for the empty hand.
    [ReceiveFromCef]
    private void OnCreativeSlot(BrowserHandle browser, int slot) => tool.SelectSlot(slot);

    // Tab, Esc or a pick on the page.
    [ReceiveFromCef]
    private void OnCreativeCloseCatalogue(BrowserHandle browser) => CloseCatalogue();

    // The game's mouse cursor came or went: one of the game's own menus opened or closed.
    [ReceiveFromCef]
    private void OnCreativeCursor(BrowserHandle browser, bool shown) => menus.ReportCursor(shown);

    [SendToCef]
    private partial void SendHud(BrowserHandle browser, string json);

    [SendToCef]
    private partial void SendCatalogue(BrowserHandle browser, bool open);

    [SendToCef]
    private partial void SendPrecise(BrowserHandle browser, string json);

    [SendToCef]
    private partial void SendPrecisePieces(BrowserHandle browser, string json);

    // A piece's picture as the game drew it: a PNG as a data URL.
    [SendToCef]
    private partial void SendPicture(BrowserHandle browser, string key, string picture);

    // A short line for the builder, by a code the page has the words for: a BuildRefusal by name, or a BuildNotice.
    [SendToCef]
    private partial void SendToast(BrowserHandle browser, string code);
}
