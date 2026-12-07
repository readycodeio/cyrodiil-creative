using System.Numerics;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Common.Building;
using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The building grid drawn in the world round the piece in hand (GridPatch), under its foot, while the grid is on and
// its lines are wanted (L). The lines are the platform's (ILocalProps.PlaceLine): placed once and moved after, since a
// line made anew costs the game an actor and a line in its log. So while the hand shows no piece for a moment (a
// window is open, the aim is in the sky) the lines wait out of sight under the island, and they are taken away only
// as building ends, the grid goes off or the lines are switched off.
//
// With no order of its own this runs after the tool has looked (BuildTool), so it draws round the piece as it hangs
// this frame.
[Service]
internal sealed partial class GridLines(ILocalProps props, BuildTool tool, IslandWorld island, PawnWatch pawn)
{
    private const float Thickness = 2f;

    // Where the lines wait unseen, in centimetres under the island's ground.
    private const float ParkedDepth = 50_000f;

    // A line's colour by its ring: the two through the piece in the page's gold, the rest in its ink, fainter outward.
    private static readonly (byte Red, byte Green, byte Blue)[] Colours =
    [
        (220, 180, 98),
        (239, 228, 200),
        (150, 143, 126),
        (88, 84, 74),
    ];

    private readonly List<LocalPropHandle> _lines = [];

    // The patch as it is drawn: round which point of the grid, at which step. Null with no lines, or with them parked.
    private (Vector3 At, float Step)? _drawn;

    private void Update()
    {
        if (!tool.IsOn || !tool.ShowsGridLines || tool.StepsPerTile <= 0 || !pawn.InWorld || island.Model.Frame is not { } frame)
        {
            Clear();
            return;
        }

        // A piece held to a surface (J) stands off the grid, as the surface has it: a level patch would say otherwise.
        if (tool.GhostAt is not { } foot || tool.GhostOnSurface)
        {
            Park(frame.ToWorld(new Vector3(0f, 0f, -ParkedDepth)));
            return;
        }

        // The height to a centimetre: the aim shifts it by a hair every frame, which is no reason to move 26 lines.
        var step = BuildGrid.TileCentimetres / tool.StepsPerTile;
        var at = new Vector3(BuildGrid.SnapTo(foot.X, step), BuildGrid.SnapTo(foot.Y, step), MathF.Round(foot.Z));
        if (_drawn == (at, step))
            return;

        var patch = GridPatch.Around(at, step);
        if (_lines.Count == patch.Length)
        {
            for (var line = 0; line < patch.Length; line++)
                props.MoveLine(_lines[line], frame.ToWorld(patch[line].From), frame.ToWorld(patch[line].To));
        }
        else
        {
            Clear();
            foreach (var line in patch)
            {
                var colour = Colours[line.Ring];
                _lines.Add(props.PlaceLine(new PropLine(frame.ToWorld(line.From), frame.ToWorld(line.To),
                    colour.Red, colour.Green, colour.Blue, Thickness)));
            }
        }

        _drawn = (at, step);
    }

    private void Park(Vector3 at)
    {
        if (_drawn is null)
            return;

        foreach (var line in _lines)
            props.MoveLine(line, at, at + Vector3.UnitX);

        _drawn = null;
    }

    private void Clear()
    {
        foreach (var line in _lines)
            props.Remove(line);

        _lines.Clear();
        _drawn = null;
    }

    private void Stop() => Clear();
}
