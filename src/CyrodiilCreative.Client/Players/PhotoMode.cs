using System.Numerics;
using System.Text.Json;
using CyrodiilCreative.Client.Building;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Players;
using OblivionMP.SDK;
using OblivionMpCSharpMod.Input;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Players;

// The photo mode, for a picture of an island: a look over the game (sepia, black and white, a shallow focus) with its
// vignette, grain and focus set by hand (PhotoShot), through the platform's filter (IScreenFilter). The filter is this
// player's picture alone: nothing is sent, and nobody else sees it.
//
// The mode is a panel of the page and the arrows (BuildKeys): the game keeps the mouse and its keys, so the player
// still looks round, walks and flies to frame the picture. Building is set aside meanwhile, not ended: nothing of the
// tool hangs at the crosshair or is drawn round it.
//
// The look is the mode's: as the mode is left the picture is the game's again, since a vignette or a blur forgotten on
// while building reads as a broken game. What was picked is kept for as long as the game runs, and is over the game
// again the next time. A load ends the mode (sent home, the island moved): one arrives with the game's own picture.
[Service]
internal sealed partial class PhotoMode(IScreenFilter filter, IInput input, BuildTool tool, IslandWorld island, PawnWatch pawn)
{
    // The row names as the page knows them, in PhotoRow's order.
    private static readonly string[] RowNames = [.. Enum.GetNames<PhotoRow>().Select(name => name.ToLowerInvariant())];

    // The pawn the mode began with.
    private int _pawn;

    // An arrow to the left or the right held on a setting: it goes on by itself, as a turn does (HeldTurn).
    private HeldTurn _changing;

    public bool IsOn { get; private set; }

    // The row the arrows change, and what is over the game while the mode is on.
    public PhotoRow Row { get; private set; }

    public PhotoShot Shot { get; private set; } = PhotoShot.Of(PhotoLooks.First);

    // Something the player did that is heard: a BuildSound.
    public event Action<string>? Sounded;

    // F10: the mode on, with the look it was left with. BuildKeys says when it may be.
    public void Enter()
    {
        if (IsOn)
            return;

        IsOn = true;
        _pawn = pawn.Number;
        tool.IsSetAside = true;
        filter.Set(Shot.ToFilter());
        Sounded?.Invoke(BuildSound.On);
    }

    // F10 or Esc: the picture as the game draws it, and building as it was.
    public void Leave()
    {
        if (!IsOn)
            return;

        IsOn = false;
        _changing.Release();
        tool.IsSetAside = false;
        filter.Clear();
        Sounded?.Invoke(BuildSound.Off);
    }

    // An arrow up (below 0) or down (above): the row before, or the next.
    public void StepRow(int direction)
    {
        if (!IsOn)
            return;

        _changing.Release();
        Row = Shot.NextRow(Row, direction);
        Sounded?.Invoke(BuildSound.Section);
    }

    // An arrow to the left (below 0) or the right (above) went down: one step of the row picked, and for as long as
    // the key stays down a setting goes on by itself (KeepChanging). The looks go a press at a time.
    public void Change(int direction, float now)
    {
        if (!IsOn || !Show(Shot.Step(Row, direction)))
            return;

        Sounded?.Invoke(BuildSound.Step);
        if (Row != PhotoRow.Look)
            _changing.Press(direction, isFine: false, now);
    }

    // Backspace: the look's own vignette, grain and focus again.
    public void Reset()
    {
        if (IsOn && Show(PhotoShot.Of(PhotoLooks.Find(Shot.Look))))
            Sounded?.Invoke(BuildSound.Undo);
    }

    // Another shot over the game. False for the one that is there already: an arrow at the end of a setting.
    private bool Show(PhotoShot shot)
    {
        if (shot == Shot)
            return false;

        Shot = shot;

        // A look with no focus, or the focus switched off: the aperture's row says nothing now.
        if (!shot.HasFocus && Row == PhotoRow.Aperture)
            Row = PhotoRow.Focus;

        filter.Set(shot.ToFilter());
        return true;
    }

    private void KeepChanging(float now)
    {
        if (_changing.Direction == 0)
            return;

        if (!input.IsKeyDown(_changing.Direction < 0 ? Key.LEFT_ARROW : Key.RIGHT_ARROW))
        {
            _changing.Release();
            return;
        }

        for (var steps = _changing.Advance(now); steps > 0; steps--)
            Show(Shot.Step(Row, _changing.Direction));
    }

    // After the keys (BuildKeys), before the tool looks (BuildTool).
    [UpdateOrder(10)]
    private void Update()
    {
        if (!IsOn)
            return;

        // A load took the pawn (sent home, the island moved, a death), or the island went.
        if (!pawn.InWorld || pawn.Number != _pawn || island.Model.Frame is null)
        {
            Leave();
            return;
        }

        KeepChanging(Time.Elapsed);
    }

    private void Stop() => Leave();

    // For the page: {on}, and while the mode is on {row, look, vignette, grain, focus, aperture, focusAt, apertureAt,
    // changed}. The vignette and the grain are shares of 1, 0 for one left to the game; the focus is centimetres, 0
    // for off; the aperture an f-number. focusAt and apertureAt say how far along its stops each is, from 0 to 1, and
    // changed whether anything differs from the look's own.
    public void Write(Utf8JsonWriter json)
    {
        json.WriteStartObject();
        json.WriteBoolean("on", IsOn);
        if (IsOn)
        {
            json.WriteString("row", RowNames[(int)Row]);
            json.WriteString("look", Shot.Look);
            json.WriteNumber("vignette", Shot.VignetteShare ?? 0f);
            json.WriteNumber("grain", Shot.GrainShare ?? 0f);
            json.WriteNumber("focus", Shot.FocusDistance ?? 0f);
            json.WriteNumber("aperture", Shot.ApertureNumber);
            json.WriteNumber("focusAt", MathF.Round(Shot.Focus / (float)PhotoShot.Distances.Length, 3));
            json.WriteNumber("apertureAt", MathF.Round(Shot.Aperture / (float)(PhotoShot.Apertures.Length - 1), 3));
            json.WriteBoolean("changed", Shot.IsChanged);
        }

        json.WriteEndObject();
    }

    // For the page, once as it loads: every look by its key, with the numbers its picture is drawn from, [{key,
    // saturation, contrast, tint: [red, green, blue], vignette, grain, focus}]. A part the look leaves to the game is
    // said as it is drawn: 1 for the colours, 0 for the rest.
    public static void WriteLooks(Utf8JsonWriter json)
    {
        json.WriteStartArray();
        foreach (var look in PhotoLooks.All)
        {
            var own = PhotoShot.Of(look);
            var tint = look.Tint ?? Vector3.One;
            json.WriteStartObject();
            json.WriteString("key", look.Key);
            json.WriteNumber("saturation", look.Saturation ?? 1f);
            json.WriteNumber("contrast", look.Contrast ?? 1f);
            json.WriteStartArray("tint");
            json.WriteNumberValue(tint.X);
            json.WriteNumberValue(tint.Y);
            json.WriteNumberValue(tint.Z);
            json.WriteEndArray();
            json.WriteNumber("vignette", own.VignetteShare ?? 0f);
            json.WriteNumber("grain", own.GrainShare ?? 0f);
            json.WriteNumber("focus", own.FocusDistance ?? 0f);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }
}
