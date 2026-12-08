namespace CyrodiilCreative.Common.Pieces;

// A piece of the catalogue. Key: what a saved island names it by. Asset: what the game stands it as, a mesh, a form or
// an effect. Collides: whether a new one blocks the way (a plant does not). Light: the light a new one brings, for an
// effect the game gives none, null otherwise. Hittable: whether the game's line through the screen can hit its mesh,
// false for a mesh with no simple collision in the game itself (a shrub, a cobweb, the body of some doors), whatever
// Collides says. Effect: the asset is an effect with no mesh, which the game plays where the piece stands.
public sealed record PieceEntry(string Key, string Asset, bool Collides = true, PieceLight? Light = null, bool Hittable = true, bool Effect = false)
{
    // A fire: an effect with no mesh, which the catalogue gives its light.
    public bool IsFlame => Light is not null;

    // An effect, a fire or another: it has no mesh to measure, hit or outline, and a box of its own stands for it
    // (FlameShape).
    public bool IsEffect => Effect || IsFlame;
}
