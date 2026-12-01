using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Common.Building;

// What a piece's stance and an island's count are held to. A game asks these before it asks the server, so that the
// builder hears at once, and the server asks them again, since it is the one that decides: one rule for both.
public static class BuildRules
{
    // Whether a piece may stand so on an island of this shape.
    public static BuildRefusal Judge(IslandShape shape, PieceSpot spot)
    {
        if (!spot.IsSound)
            return BuildRefusal.Malformed;

        return shape.Contains(spot.Position) ? BuildRefusal.None : BuildRefusal.OutsideIsland;
    }

    // Whether an island that holds this many pieces takes this many more.
    public static BuildRefusal JudgeCount(int count, int added, int most) => count + added > most ? BuildRefusal.IslandFull : BuildRefusal.None;

    // Every angle within one turn, so the same stance is kept the same way.
    public static PieceSpot Tidy(PieceSpot spot) =>
        spot with { Rotation = new(BuildGrid.WrapDegrees(spot.Rotation.X), BuildGrid.WrapDegrees(spot.Rotation.Y), BuildGrid.WrapDegrees(spot.Rotation.Z)) };
}
