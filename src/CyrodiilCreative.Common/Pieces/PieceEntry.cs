namespace CyrodiilCreative.Common.Pieces;

// A piece of the catalogue. Key: what a saved island names it by. Asset: what the game stands it as, a mesh, a form or
// an effect. Collides: whether a new one blocks the way (a plant does not). Light: the light a new one brings, for an
// effect the game gives none, null otherwise.
public sealed record PieceEntry(string Key, string Asset, bool Collides = true, PieceLight? Light = null)
{
    // A fire: an effect with no mesh, which the catalogue gives its light.
    public bool IsFlame => Light is not null;
}
