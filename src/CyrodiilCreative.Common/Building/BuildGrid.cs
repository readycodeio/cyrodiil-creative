namespace CyrodiilCreative.Common.Building;

// The building grid, in centimetres from the island's origin. A tile is 128 of the game's own units, the measure the
// game's building kits are modelled on (walls, floors and halls are whole tiles, 128, 256 or 512 units), so pieces of
// one kit meet without gaps when they stand on it.
public static class BuildGrid
{
    // Centimetres in one of the game's units.
    public const float CentimetresPerUnit = 100f / 70f;

    private const float UnitsPerTile = 128f;

    public const float TileCentimetres = UnitsPerTile * CentimetresPerUnit;

    // Steps of the grid a tile, the sizes a builder has from the coarsest to the finest: a step of two tiles (half a
    // step a tile), then whole, half, quarter and eighth tiles.
    public static readonly float[] Sizes = [0.5f, 1f, 2f, 4f, 8f];

    // No grid, as a count of steps a tile.
    public const float NoGrid = 0f;

    // The size a builder starts with and comes back to, as a place in Sizes: whole tiles.
    public const int DefaultSize = 1;

    // Every choice there is: the sizes, and no grid.
    public static readonly float[] Steps = [.. Sizes, NoGrid];

    // How close to a step, as a share of the step, a value counts as on it, against a float's rounding.
    private const float OnStep = 0.01f;

    // To the nearest step, a fraction of a tile, or as it is with no grid.
    public static float Snap(float centimetres, float stepsPerTile)
    {
        if (stepsPerTile <= 0)
            return centimetres;

        var step = TileCentimetres / stepsPerTile;
        return MathF.Round(centimetres / step) * step;
    }

    // To the nearest multiple of the step, or as it is with a step of 0 or less.
    public static float SnapTo(float value, float step) => step > 0f ? MathF.Round(value / step) * step : value;

    // The next step from the value in the direction of by, steps the size of by counted from origin: 34 by 25 is 50, then
    // 75, and 34 by -25 is 25, then 0. By 0 leaves the value as it is.
    public static float StepToward(float value, float origin, float by)
    {
        if (by == 0f)
            return value;

        var step = MathF.Abs(by);
        var steps = (value - origin) / step;
        var next = by > 0f ? MathF.Floor(steps + OnStep) + 1f : MathF.Ceiling(steps - OnStep) - 1f;
        return origin + next * step;
    }

    // An angle in degrees brought into 0 up to 360.
    public static float WrapDegrees(float degrees)
    {
        var wrapped = degrees % 360f;
        return wrapped < 0f ? wrapped + 360f : wrapped;
    }

    // An angle a step on: to the next whole step of the size of by, the way by points.
    public static float TurnBy(float degrees, float by) => WrapDegrees(StepToward(degrees, 0f, by));

    // How long a step of the grid is, in centimetres, at this many steps to a tile. With the grid off (0), the length
    // given.
    public static float StepCentimetres(float stepsPerTile, float whenOff) => stepsPerTile > 0 ? TileCentimetres / stepsPerTile : whenOff;
}
