using System.Numerics;

namespace CyrodiilCreative.Common.Pieces;

// Where a fire's flames burn round its origin, at its own size. A fire has no mesh, nor has another effect: this box is
// what the crosshair finds one by and what an outline is drawn round.
public static class FlameShape
{
    public static readonly PieceBox Box = new(new Vector3(-35f, -35f, 0f), new Vector3(35f, 35f, 80f));
}
