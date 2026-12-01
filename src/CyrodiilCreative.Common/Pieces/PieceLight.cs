namespace CyrodiilCreative.Common.Pieces;

// A light a piece brings with it, for a piece the game gives none: its colour, and how far it reaches in centimetres.
public readonly record struct PieceLight(byte Red, byte Green, byte Blue, float Reach);
