namespace CyrodiilCreative.Common.Pieces;

// A piece of the catalogue. Key: what a saved island names it by. Asset: what the game stands it as, a mesh, a form or
// an effect. Collides: whether a new one blocks the way (a plant does not). Light: the light a new one brings, for an
// effect the game gives none, null otherwise. Hittable: whether the game's line through the screen can hit its mesh,
// false for a mesh with no simple collision in the game itself (a shrub, a cobweb, the body of some doors), whatever
// Collides says.
public sealed record PieceEntry(string Key, string Asset, bool Collides = true, PieceLight? Light = null, bool Hittable = true)
{
    // A fire: an effect with no mesh, which the catalogue gives its light.
    public bool IsFlame => Light is not null;
}
