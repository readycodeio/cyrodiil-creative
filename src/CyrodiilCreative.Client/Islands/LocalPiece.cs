using CyrodiilCreative.Common.Pieces;
using OblivionMP.SDK;

namespace CyrodiilCreative.Client.Islands;

// A piece of the island as this game shows it. Id: the server's, or below zero for one this game stood ahead of the
// server's answer. Handle: the mesh this game stands for it, null while the builder carries the piece and for a key
// this game's catalogue does not hold. Light: the light the catalogue gives it (a fire), while it stands.
internal sealed record LocalPiece(long Id, string Key, PieceSpot Spot, LocalPropHandle? Handle, LocalPropHandle? Light = null);
