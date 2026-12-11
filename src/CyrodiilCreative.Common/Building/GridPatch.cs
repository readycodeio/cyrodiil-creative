using System.Numerics;
using CyrodiilCreative.Common.Islands;

namespace CyrodiilCreative.Common.Building;

// The building grid drawn round the piece in hand, at its foot's height, so the builder sees where it will stand, on
// the ground and on a floor above it alike. Not the island's whole grid: from a builder's eyes, 1.7 m over the floor,
// a wide grid of thin lines shimmers into a haze further off and lies over everything built.
//
// It is three things:
// - a pad under the piece, its ground plan filled in see-through gold: where it meets the floor, and its edges and
//   corners, which are what a builder lines up;
// - the wide lines, of whole tiles (of the step, at two tiles a step), in a circle round the plan's middle, each as long
//   as the circle is wide where it crosses: the patch thins out at its edge by its shape. A line has one colour, and no
//   colour fades on every ground: lines darker outward, which fade on black, stand out on snow;
// - at a finer step, its own lines across the plan and a step past it, where the builder fits the piece, never over
//   the floor round it. They are a third as thick as the wide ones and of a quieter colour (GridLines), so the two
//   read as one grid with its divisions, as squared paper does, and not as a second grid laid over the first.
// The wide lines are of one colour, light or dark by the island's ground, and the step's own of a duller one of it.
//
// The lines keep their number and their order from one patch to the next, so a patch moves by moving its lines: the
// wide ones, in pairs along Y then along X, then the step's own along Y, then along X. A line the patch has no use for
// is not Shown.
public static class GridPatch
{
    // The circle's radius in tiles, about 4.6 m, or one and a half steps at two tiles a step.
    public const float TilesRound = 2.5f;

    private const float WideStepsRound = 1.5f;

    // How far past the plan the step's own lines go, in steps.
    public const int StepsPast = 1;

    // The wide lines to each side of the one nearest the plan's middle, along each axis: enough for the circle at every
    // size.
    private const int WideEachWay = 3;

    public const int WideLines = 2 * (2 * WideEachWay + 1);

    // The step's own lines along each axis at most: a plan two tiles wide at an eighth of a tile has 18. A wider one has
    // those nearest its edges.
    public const int FineAnAxis = 20;

    public const int LineCount = WideLines + 2 * FineAnAxis;

    public const float WideThickness = 2.2f;

    public const float FineThickness = 0.7f;

    // Over the height the plan stands at, in centimetres: the lines over the pad, and the pad over the floor, so none
    // flickers in another.
    public const float Lift = 2f;

    public const float PadLift = 1.2f;

    private const float PadHalfHeight = 0.25f;

    // A line shorter than this each way from its middle is left out: where it would only touch the circle.
    private const float ShortestHalf = 5f;

    // How close to another line, as a share of the step, a line counts as on it, against a float's rounding.
    private const float OnLine = 0.01f;

    // A line in the island's own measures, wide or one of the step's own. One not Shown has no ends.
    public readonly record struct Line(Vector3 From, Vector3 To, bool Wide, bool Shown = true);

    // The pad's box in the island's own measures: its middle, half its size along its own axes, its yaw in degrees.
    public readonly record struct Pad(Vector3 Center, Vector3 Half, float Yaw);

    public static Pad PadUnder(Footprint plan) =>
        new(plan.Center + new Vector3(0f, 0f, PadLift), new Vector3(plan.Half, PadHalfHeight), plan.Yaw);

    // Whether the lines are dark: on snow and on the plain slab, the light grounds. Light on every other ground, all of
    // middling to dark colours, and on the land of a location.
    public static bool DarkLinesOn(string ground, bool onSlab) => onSlab && ground is IslandGrounds.Plain or "snow";

    // How far the wide lines reach from the plan's middle at this step, in centimetres.
    public static float RadiusAt(float step)
    {
        var wide = MathF.Max(step, BuildGrid.TileCentimetres);
        return MathF.Max(TilesRound * BuildGrid.TileCentimetres, WideStepsRound * wide);
    }

    // The lines round a piece of this plan, for a grid of this step in centimetres: each lies on a line of the grid,
    // wherever the piece is.
    public static Line[] Around(Footprint plan, float step)
    {
        var wide = MathF.Max(step, BuildGrid.TileCentimetres);
        var radius = RadiusAt(step);
        var middle = new Vector2(plan.Center.X, plan.Center.Y);
        var reach = plan.Reach + new Vector2(StepsPast * step);
        var z = plan.Center.Z + Lift;
        var lines = new Line[LineCount];
        var at = 0;

        var nearest = new Vector2(BuildGrid.SnapTo(middle.X, wide), BuildGrid.SnapTo(middle.Y, wide));
        for (var line = -WideEachWay; line <= WideEachWay; line++)
        {
            var across = nearest + new Vector2(line * wide);
            var alongY = Chord(across.X - middle.X);
            var alongX = Chord(across.Y - middle.Y);
            lines[at++] = AlongY(across.X, middle.Y - alongY, middle.Y + alongY, wide: true);
            lines[at++] = AlongX(across.Y, middle.X - alongX, middle.X + alongX, wide: true);
        }

        foreach (var x in FineAcross(middle.X, plan.Reach.X))
        {
            var chord = Chord(x - middle.X);
            lines[at++] = AlongY(x, MathF.Max(middle.Y - reach.Y, middle.Y - chord), MathF.Min(middle.Y + reach.Y, middle.Y + chord), wide: false);
        }

        while (at < WideLines + FineAnAxis)
            lines[at++] = new Line(default, default, Wide: false, Shown: false);

        foreach (var y in FineAcross(middle.Y, plan.Reach.Y))
        {
            var chord = Chord(y - middle.Y);
            lines[at++] = AlongX(y, MathF.Max(middle.X - reach.X, middle.X - chord), MathF.Min(middle.X + reach.X, middle.X + chord), wide: false);
        }

        while (at < LineCount)
            lines[at++] = new Line(default, default, Wide: false, Shown: false);

        return lines;

        // Half the circle's width at this far from its middle.
        float Chord(float off) => off * off < radius * radius ? MathF.Sqrt(radius * radius - off * off) : 0f;

        Line AlongY(float x, float from, float to, bool wide) => to - from >= 2f * ShortestHalf
            ? new Line(new Vector3(x, from, z), new Vector3(x, to, z), wide)
            : new Line(default, default, wide, Shown: false);

        Line AlongX(float y, float from, float to, bool wide) => to - from >= 2f * ShortestHalf
            ? new Line(new Vector3(from, y, z), new Vector3(to, y, z), wide)
            : new Line(default, default, wide, Shown: false);

        // The places of the step's own lines along one axis: across the plan and StepsPast past it, off the wide lines,
        // in order, at most FineAnAxis of them, those nearest the plan's edges when there are more. None at whole tiles
        // and over, where every line of the step is a wide one.
        IEnumerable<float> FineAcross(float centre, float half)
        {
            if (step >= wide * (1f - OnLine))
                return [];

            var low = centre - half;
            var high = centre + half;
            var first = (int)MathF.Ceiling((low - StepsPast * step) / step - OnLine);
            var last = (int)MathF.Floor((high + StepsPast * step) / step + OnLine);
            var places = new List<float>();
            for (var line = first; line <= last; line++)
            {
                var place = line * step;
                if (MathF.Abs(place - MathF.Round(place / wide) * wide) >= OnLine * step)
                    places.Add(place);
            }

            return places.Count <= FineAnAxis
                ? places
                : places.OrderBy(place => MathF.Min(MathF.Abs(place - low), MathF.Abs(place - high))).Take(FineAnAxis).Order();
        }
    }
}
