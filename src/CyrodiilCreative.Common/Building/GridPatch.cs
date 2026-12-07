using System.Numerics;

namespace CyrodiilCreative.Common.Building;

// The lines of the building grid drawn round the piece in hand: a patch of the grid at the piece's own height, so the
// builder sees where the piece will stand, on the ground and on a floor above it alike. Not the whole island's grid:
// that would lie over everything built. The lines keep their order from one patch to the next, so a patch moves by
// moving its lines, and each line keeps the brightness of its ring.
public static class GridPatch
{
    // Lines to each side of the two that cross under the piece.
    public const int LinesEachWay = 6;

    public const int LineCount = (2 * LinesEachWay + 1) * 2;

    // Over the height the piece stands at, in centimetres, so a line does not flicker in the floor it lies on.
    public const float Lift = 2f;

    // A line in the island's own measures. Ring 0 is the two lines through the piece, then 1 to 3 outward, each fainter.
    public readonly record struct Line(Vector3 From, Vector3 To, int Ring);

    public static int RingOf(int linesFromThePiece) => Math.Abs(linesFromThePiece) switch
    {
        0 => 0,
        <= 2 => 1,
        <= 4 => 2,
        _ => 3,
    };

    // The patch round a piece at this place, for a grid of this step in centimetres: its lines lie on the grid's own
    // lines, whatever the piece's place between them.
    public static Line[] Around(Vector3 piece, float step)
    {
        var x = BuildGrid.SnapTo(piece.X, step);
        var y = BuildGrid.SnapTo(piece.Y, step);
        var z = piece.Z + Lift;
        var reach = LinesEachWay * step;
        var lines = new Line[LineCount];
        var at = 0;
        for (var line = -LinesEachWay; line <= LinesEachWay; line++)
        {
            var ring = RingOf(line);
            var off = line * step;
            lines[at++] = new Line(new Vector3(x + off, y - reach, z), new Vector3(x + off, y + reach, z), ring);
            lines[at++] = new Line(new Vector3(x - reach, y + off, z), new Vector3(x + reach, y + off, z), ring);
        }

        return lines;
    }
}
