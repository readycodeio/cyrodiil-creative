using System.Numerics;

namespace CyrodiilCreative.Client.Building;

// The box an outline is made as: half its size, and whether its colour says what it is round may stand there
// (OutlineColour). The game makes an outline anew only for another: one made each frame costs an actor and a line in
// its log each time.
internal readonly record struct OutlineBox(Vector3 Half, bool Fits);
