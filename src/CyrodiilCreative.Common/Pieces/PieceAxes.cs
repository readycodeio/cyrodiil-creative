using System.Numerics;

namespace CyrodiilCreative.Common.Pieces;

// The three axes of a mesh turned by a rotation, as the game's rotators turn one (PieceBox.AxesOf): its own x, y and z,
// each of length 1.
public readonly record struct PieceAxes(Vector3 X, Vector3 Y, Vector3 Z);
