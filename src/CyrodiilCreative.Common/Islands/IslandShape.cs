using System.Numerics;

namespace CyrodiilCreative.Common.Islands;

// An island's size, in centimetres. Everything on an island is measured from the island's own origin, the middle of the
// top of its slab, so an island stands the same wherever in the world the server puts it.
public readonly record struct IslandShape(float Side, float Height, float Depth)
{
    // The engine's own cube, which every Unreal game ships: 100 cm a side, around its middle.
    public const string SlabAsset = "/Engine/BasicShapes/Cube.Cube";

    private const float CubeSide = 100f;

    // How far past the slab's edge a piece's origin may stand, so a balcony or a pier can reach over the water.
    public const float Overhang = 1600f;

    public float HalfSide => Side / 2f;

    // The slab is one cube scaled to the island's side: its top is the ground, at height 0.
    public float SlabScale => Side / CubeSide;

    public Vector3 SlabCenter => new(0f, 0f, -HalfSide);

    // Whether a piece's origin may stand here, from the island's origin.
    public bool Contains(Vector3 local)
    {
        var reach = HalfSide + Overhang;
        return MathF.Abs(local.X) <= reach && MathF.Abs(local.Y) <= reach && local.Z >= -Depth && local.Z <= Height;
    }

    // How far past the reach of its pieces one is before they count as off the island: a builder who steps back for a
    // look, or flies round it, is not.
    public const float OffBeyond = 3_000f;

    // Whether a character here is off the island, at any height: gone somewhere by the game's own map, or flown away.
    public bool IsOff(Vector3 local)
    {
        var reach = HalfSide + Overhang + OffBeyond;
        return MathF.Abs(local.X) > reach || MathF.Abs(local.Y) > reach;
    }

    // Whether a point is over the slab itself, at any height.
    public bool IsOverSlab(Vector3 local) => MathF.Abs(local.X) <= HalfSide && MathF.Abs(local.Y) <= HalfSide;

    // Whether a character may arrive here: over the slab, from its top up to the building room's height. Not in the
    // slab, where it would stand in stone, and not past its edge, where it would stand over the water. An island with
    // no slab (IslandLocations) stands on land that lies lower in places: there, from the room's depth up.
    public bool IsArrivalSpot(Vector3 local, bool onSlab = true) => IsOverSlab(local) && local.Z >= (onSlab ? 0f : -Depth) && local.Z <= Height;
}
