using CyrodiilCreative.Server.Islands;

namespace CyrodiilCreative.Server.Building;

// What a change did to one piece: Before is null for a piece newly placed, After for one removed, and a move has both.
internal readonly record struct PieceEdit(StandingPiece? Before, StandingPiece? After)
{
    public PieceEdit Reverse() => new(After, Before);
}
