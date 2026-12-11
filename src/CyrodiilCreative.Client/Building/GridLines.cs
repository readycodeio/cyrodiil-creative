using System.Numerics;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The building grid drawn in the world round the piece in hand (GridPatch): the pad under it, and with the grid on its
// lines, while they are wanted (L). The lines are the platform's (ILocalProps.PlaceLine) and the pad a see-through box
// (PlaceFill): placed once and moved after, since one made anew costs the game an actor and a line in its log. So while
// the hand shows no piece for a moment (a window is open, the aim is in the sky) they wait out of sight under the
// island, and they are taken away only as building ends or they are switched off. A line the patch has no use for at
// this size or place waits there too, and a line is moved only when its ends change. The lines are placed anew only in
// another colour, for another ground, and the pad for another size.
//
// With no order of its own this runs after the tool has looked (BuildTool), so it draws round the piece as it hangs
// this frame.
[Service]
internal sealed partial class GridLines(ILocalProps props, BuildTool tool, IslandWorld island, PawnWatch pawn)
{
    // Where the lines and the pad wait unseen, in centimetres under the island's ground.
    private const float ParkedDepth = 50_000f;

    private const float PadOpacity = 0.28f;

    // The lines' colours, light on darker grounds and dark on lighter (GridPatch.DarkLinesOn), and the pad's gold. The
    // step's own lines are of the same colour taken half way to a middling grey: plainly the lesser lines on any ground.
    private static readonly Colour Light = new(234, 228, 211);
    private static readonly Colour Dark = new(43, 40, 35);
    private static readonly Colour FineLight = new(162, 158, 147);
    private static readonly Colour FineDark = new(88, 84, 77);
    private static readonly Colour PadColour = new(232, 184, 75);

    private readonly List<LocalPropHandle> _lines = [];

    // Where each line is in the world now.
    private readonly List<Ends> _ends = [];

    // Whether the lines placed are the dark ones.
    private bool _dark;

    private LocalPropHandle? _pad;

    // The size the pad was placed at.
    private Vector3 _padHalf;

    // What is drawn now: round which plan, at which step (0 with the grid off), in which colour. Null with nothing
    // drawn, or with it all parked.
    private Drawn? _drawn;

    private void Update()
    {
        if (!tool.IsOn || !tool.ShowsGridLines || !pawn.InWorld || island.Model.Frame is not { } frame)
        {
            Clear();
            return;
        }

        var parked = frame.ToWorld(new Vector3(0f, 0f, -ParkedDepth));

        // A piece held to a surface (J) stands off the grid, as the surface has it: a level patch would say otherwise.
        if (tool.GhostFootprint is not { } footprint || tool.GhostOnSurface)
        {
            Park(parked);
            return;
        }

        // The height to a centimetre: the aim shifts it by a hair every frame, which is no reason to move the lines.
        var plan = footprint with { Center = footprint.Center with { Z = MathF.Round(footprint.Center.Z) } };
        var step = tool.StepsPerTile > 0 ? BuildGrid.TileCentimetres / tool.StepsPerTile : 0f;
        var drawn = new Drawn(plan, step, GridPatch.DarkLinesOn(island.Model.Ground, island.Model.HasSlab));
        if (_drawn == drawn)
            return;

        ShowPad(plan, frame, parked);
        if (step > 0f)
            ShowLines(GridPatch.Around(plan, step), drawn.Dark, frame, parked);
        else
            ParkLines(parked);

        _drawn = drawn;
    }

    private void ShowPad(Footprint plan, IslandFrame frame, Vector3 parked)
    {
        // A piece with no measured mesh has no plan to fill.
        if (plan.Half.X <= 0f || plan.Half.Y <= 0f)
        {
            if (_pad is { } unused)
                props.Move(unused, parked, Vector3.Zero);

            return;
        }

        var pad = GridPatch.PadUnder(plan);
        var center = frame.ToWorld(pad.Center);
        if (_pad is { } placed && pad.Half == _padHalf)
        {
            props.Move(placed, center, new Vector3(0f, pad.Yaw, 0f));
            return;
        }

        RemovePad();
        _pad = props.PlaceFill(new BoxFill(center, pad.Half, pad.Yaw, PadColour.Red, PadColour.Green, PadColour.Blue, PadOpacity));
        _padHalf = pad.Half;
    }

    private void ShowLines(GridPatch.Line[] patch, bool dark, IslandFrame frame, Vector3 parked)
    {
        if (_lines.Count == patch.Length && _dark == dark)
        {
            for (var line = 0; line < patch.Length; line++)
                Lay(line, EndsOf(patch[line], frame, parked));

            return;
        }

        RemoveLines();
        foreach (var line in patch)
        {
            var ends = EndsOf(line, frame, parked);
            var thickness = line.Wide ? GridPatch.WideThickness : GridPatch.FineThickness;
            var colour = line.Wide ? (dark ? Dark : Light) : dark ? FineDark : FineLight;
            _lines.Add(props.PlaceLine(new PropLine(ends.From, ends.To, colour.Red, colour.Green, colour.Blue, thickness)));
            _ends.Add(ends);
        }

        _dark = dark;
    }

    // A line's ends in the world: where the patch has it, or out of sight for one it does not show.
    private static Ends EndsOf(GridPatch.Line line, IslandFrame frame, Vector3 parked) =>
        line.Shown ? new Ends(frame.ToWorld(line.From), frame.ToWorld(line.To)) : new Ends(parked, parked + Vector3.UnitX);

    private void Lay(int line, Ends ends)
    {
        if (_ends[line] == ends)
            return;

        props.MoveLine(_lines[line], ends.From, ends.To);
        _ends[line] = ends;
    }

    private void ParkLines(Vector3 at)
    {
        for (var line = 0; line < _lines.Count; line++)
            Lay(line, new Ends(at, at + Vector3.UnitX));
    }

    private void Park(Vector3 at)
    {
        if (_drawn is null)
            return;

        ParkLines(at);
        if (_pad is { } pad)
            props.Move(pad, at, Vector3.Zero);

        _drawn = null;
    }

    private void RemoveLines()
    {
        foreach (var line in _lines)
            props.Remove(line);

        _lines.Clear();
        _ends.Clear();
    }

    private void RemovePad()
    {
        if (_pad is { } pad)
            props.Remove(pad);

        _pad = null;
    }

    private void Clear()
    {
        RemoveLines();
        RemovePad();
        _drawn = null;
    }

    private void Stop() => Clear();

    private readonly record struct Colour(byte Red, byte Green, byte Blue);

    // A line's two ends in the world.
    private readonly record struct Ends(Vector3 From, Vector3 To);

    private readonly record struct Drawn(Footprint Plan, float Step, bool Dark);
}
