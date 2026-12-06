using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Common.Building;

// How far one press of a key takes the piece in hand: a turn, a size, a lift. With the grid on the steps are coarse and
// land on the same values every time, so two pieces set alike are alike. With it off they are fine.
public static class BuildSteps
{
    public const float GridTurnDegrees = 15f;

    public const float FreeTurnDegrees = 5f;

    // With Ctrl held a turn is this fine, grid or no grid: for a piece that has to stand exactly so.
    public const float FineTurnDegrees = 1f;

    // A quarter of a tile: the game's kits rise in whole and half tiles.
    public const float GridLiftCentimetres = BuildGrid.TileCentimetres / 4f;

    public const float FreeLiftCentimetres = 10f;

    private const float FreeScaleFactor = 1.05f;

    // The sizes a piece takes with the grid on.
    private static readonly float[] Scales = [0.1f, 0.25f, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f, 2.5f, 3f, 4f, 5f, 7.5f, 10f];

    public static float TurnDegrees(bool onGrid) => onGrid ? GridTurnDegrees : FreeTurnDegrees;

    public static float LiftCentimetres(bool onGrid) => onGrid ? GridLiftCentimetres : FreeLiftCentimetres;

    // The next size up (direction above 0) or down from the scale, within what a piece may have.
    public static float NextScale(float scale, int direction, bool onGrid)
    {
        if (direction == 0)
            return scale;

        if (!onGrid)
        {
            var stepped = direction > 0 ? scale * FreeScaleFactor : scale / FreeScaleFactor;
            return Math.Clamp(stepped, PieceSpot.LeastScale, PieceSpot.MostScale);
        }

        const float Slack = 0.001f;
        if (direction > 0)
        {
            foreach (var each in Scales)
            {
                if (each > scale + Slack)
                    return each;
            }

            return Scales[^1];
        }

        for (var index = Scales.Length - 1; index >= 0; index--)
        {
            if (Scales[index] < scale - Slack)
                return Scales[index];
        }

        return Scales[0];
    }
}
