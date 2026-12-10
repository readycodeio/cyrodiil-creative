using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Players;
using CyrodiilCreative.Common.Building;
using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The names of what is heard while building: the tools say them (BuildTool.Sounded, PreciseTool.Sounded), and so does
// the page, for what is done on it (a tile under the mouse, a tab, a chip). A name the table of BuildSounds does not
// have plays nothing.
internal static class BuildSound
{
    // A piece stood, or put down somewhere else.
    public const string Place = "place";

    // A saved group stood whole.
    public const string Stamp = "stamp";

    // A piece taken off the island.
    public const string Remove = "remove";

    // Something into the hand: the like of a piece, a piece to move, a saved group.
    public const string Take = "take";

    // What the hand carried let go: a moved piece back where it stood, a group away.
    public const string Back = "back";

    // A slot of the bar picked.
    public const string Slot = "slot";

    // One step of a setting: a turn, a size, a height, the grid, the axis.
    public const string Step = "step";

    // The server or the tool refused what was asked.
    public const string Refuse = "refuse";

    public const string Undo = "undo";

    public const string Redo = "redo";

    // Building on and off, flying and walking.
    public const string On = "on";

    public const string Off = "off";

    public const string Fly = "fly";

    public const string Land = "land";

    // The page's own: its window opened and closed, a tab, a section or pack, a chip set and cleared, a tile under the
    // mouse (and the grid's sizes coming up over the bar, BuildTool.FollowGridKey), a button pressed, a star given and
    // taken back.
    public const string Open = "open";

    public const string Close = "close";

    public const string Tab = "tab";

    public const string Section = "section";

    public const string ChipOn = "chip-on";

    public const string ChipOff = "chip-off";

    public const string Hover = "hover";

    public const string Press = "press";

    public const string StarOn = "star-on";

    public const string StarOff = "star-off";
}

// What the builder hears: every sound is one of the game's own interface sounds (its Wwise events, as the asset catalog
// lists them under Interface), so the mode sounds as the game's menus do and follows the player's volume settings.
// Posted where the view is. A sound just played is not played again for a moment, so the wheel spun through the bar or
// the mouse run over a row of tiles ticks and does not rattle.
[Service]
internal sealed partial class BuildSounds(
    ISounds sounds,
    ILocalProps props,
    BuildTool tool,
    PreciseTool precise,
    Overview overview,
    PhotoMode photo,
    IslandWorld island,
    Flight flight,
    PawnWatch pawn)
{
    private const string Global = "/Game/WwiseAudio/Interface/Global/Redesign/";
    private const string Item = "/Game/WwiseAudio/Interface/Item/Redesign/Item/";
    private const string Menu = "/Game/WwiseAudio/Interface/Menu/Redesign/";

    // The least time between two plays of one sound, in seconds.
    public const float LeastGapSeconds = 0.05f;

    private static readonly Dictionary<string, string> Events = new()
    {
        [BuildSound.Place] = Event(Item, "ui_item_generic_drop"),
        [BuildSound.Stamp] = Event(Item, "ui_item_drop_all"),
        [BuildSound.Remove] = Event(Item, "ui_item_generic_take"),
        [BuildSound.Take] = Event(Global, "ui_glb_select"),
        [BuildSound.Back] = Event(Global, "ui_glb_toggle_close"),
        [BuildSound.Slot] = Event(Global, "ui_glb_value"),
        [BuildSound.Step] = Event(Global, "ui_glb_value"),
        [BuildSound.Refuse] = Event(Global, "ui_glb_popup_no"),
        [BuildSound.Undo] = Event(Global, "ui_glb_reset"),
        [BuildSound.Redo] = Event(Global, "ui_glb_sort"),
        [BuildSound.On] = Event(Global, "ui_glb_toggle_open"),
        [BuildSound.Off] = Event(Global, "ui_glb_toggle_close"),
        [BuildSound.Fly] = Event(Global, "ui_glb_detail_show"),
        [BuildSound.Land] = Event(Global, "ui_glb_detail_hide"),
        [BuildSound.Open] = Event(Menu, "ui_container_open"),
        [BuildSound.Close] = Event(Menu, "ui_container_close"),
        [BuildSound.Tab] = Event(Global, "ui_glb_tab"),
        [BuildSound.Section] = Event(Global, "ui_glb_subtab"),
        [BuildSound.ChipOn] = Event(Global, "ui_glb_filter_select"),
        [BuildSound.ChipOff] = Event(Global, "ui_glb_filter_unselect"),
        [BuildSound.Hover] = Event(Global, "ui_glb_hover"),
        [BuildSound.Press] = Event(Global, "ui_glb_select"),
        [BuildSound.StarOn] = Event(Global, "ui_glb_toggle_open"),
        [BuildSound.StarOff] = Event(Global, "ui_glb_toggle_close"),
    };

    private readonly SoundGaps _gaps = new(LeastGapSeconds);

    private bool _wasFlying;

    private int _pawnSeen;

    // The event a name plays, for a test of the table: null for a name it does not have.
    public static string? FindEvent(string name) => Events.GetValueOrDefault(name);

    public static IReadOnlyCollection<string> Names => Events.Keys;

    private static string Event(string folder, string name) => $"{folder}{name}.{name}";

    private void Start()
    {
        tool.Sounded += Play;
        tool.Refused += OnRefused;
        precise.Sounded += Play;
        precise.Refused += OnRefused;
        overview.Sounded += Play;
        photo.Sounded += Play;
        island.Refused += OnRefused;
    }

    private void Stop()
    {
        tool.Sounded -= Play;
        tool.Refused -= OnRefused;
        precise.Sounded -= Play;
        precise.Refused -= OnRefused;
        overview.Sounded -= Play;
        photo.Sounded -= Play;
        island.Refused -= OnRefused;
    }

    private void OnRefused(BuildRefusal refusal) => Play(BuildSound.Refuse);

    // Flying and walking are the server's to say, so they are heard as they come about, however they did: Space twice,
    // Ctrl held down onto the ground. Not for a new pawn's first state: an arrival is no choice of the player's. After
    // the flight's own update, which forgets the flight of the pawn before in the frame the new one comes.
    [UpdateOrder(110)]
    private void Update()
    {
        var flying = flight.IsAloft;
        if (pawn.Number != _pawnSeen)
        {
            _pawnSeen = pawn.Number;
            _wasFlying = flying;
            return;
        }

        if (flying == _wasFlying)
            return;

        _wasFlying = flying;
        Play(flying ? BuildSound.Fly : BuildSound.Land);
    }

    // A sound by its name, where the view is. Nothing for a name the table does not have, in a game with no view yet,
    // or for a sound played a moment ago.
    public void Play(string name)
    {
        if (!Events.TryGetValue(name, out var path) || !_gaps.TryPlay(name, Time.Elapsed))
            return;

        if (props.TryTraceScreen(Aim.ScreenMiddle, Aim.ScreenMiddle, 1f, out var view))
            sounds.PlayAt(path, view.Origin);
    }
}

// Which sounds were played when, so one is not played twice within the gap.
internal sealed class SoundGaps(float gapSeconds)
{
    private readonly Dictionary<string, float> _playedAt = [];

    // A play of the sound at this time, by a clock that goes forward. False within the gap after its last play.
    public bool TryPlay(string name, float now)
    {
        if (_playedAt.TryGetValue(name, out var last) && now >= last && now - last < gapSeconds)
            return false;

        _playedAt[name] = now;
        return true;
    }
}
