using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Common.Building;

// A piece as a group is measured from it (GroupStamp.Measure): its spot, and its mesh's box at its size round its
// origin, or none where the game cannot measure it.
public readonly record struct MeasuredPiece(PieceSpot Spot, PieceBox? Box);
