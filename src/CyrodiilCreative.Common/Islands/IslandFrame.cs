using System.Numerics;

namespace CyrodiilCreative.Common.Islands;

// Where an island stands in the world now and how big it is: what a game needs to turn the island's own measures into
// the world's. Sent as six numbers: the origin's x, y and z, then the side, the height and the depth.
public readonly record struct IslandFrame(Vector3 Origin, IslandShape Shape)
{
    public const int Numbers = 6;

    public Vector3 ToWorld(Vector3 local) => Origin + local;

    public Vector3 ToLocal(Vector3 world) => world - Origin;

    public float[] Write() => [Origin.X, Origin.Y, Origin.Z, Shape.Side, Shape.Height, Shape.Depth];

    public static bool TryRead(float[] numbers, out IslandFrame frame)
    {
        frame = default;
        if (numbers.Length != Numbers || numbers.Any(number => !float.IsFinite(number)) || numbers[3] <= 0f)
            return false;

        frame = new IslandFrame(new Vector3(numbers[0], numbers[1], numbers[2]), new IslandShape(numbers[3], numbers[4], numbers[5]));
        return true;
    }
}
