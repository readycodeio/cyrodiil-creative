using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Server.Islands;

// A piece on an island: its id, which no other piece of the store has, its catalogue key, and how it stands.
internal readonly record struct StandingPiece(long Id, string Key, PieceSpot Spot);
