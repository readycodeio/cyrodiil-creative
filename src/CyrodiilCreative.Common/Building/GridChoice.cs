namespace CyrodiilCreative.Common.Building;

// The grid a builder has chosen: one of BuildGrid.Sizes by its place there, or none, while the size chosen last waits
// for the grid to come back.
public readonly record struct GridChoice(int Size, bool IsOff)
{
    public static GridChoice Default => new(BuildGrid.DefaultSize, IsOff: false);

    public float StepsPerTile => IsOff ? BuildGrid.NoGrid : BuildGrid.Sizes[Size];

    // The grid on, or off: off is no grid, and on again is the size it had.
    public GridChoice Toggle() => this with { IsOff = !IsOff };

    // A size finer (above 0) or coarser (below it), no farther than the finest and the coarsest. From none, the grid
    // comes back at the size it had.
    public GridChoice Step(int direction)
    {
        if (direction == 0)
            return this;

        return IsOff
            ? this with { IsOff = false }
            : this with { Size = Math.Clamp(Size + Math.Sign(direction), 0, BuildGrid.Sizes.Length - 1) };
    }
}
