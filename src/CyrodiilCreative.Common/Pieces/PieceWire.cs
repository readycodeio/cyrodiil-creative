using System.Numerics;

namespace CyrodiilCreative.Common.Pieces;

// Pieces as a message carries them: eight numbers a piece, its x, y and z, its pitch, yaw and roll, its scale, and 1 when
// it blocks the way or 0 when it is walked through.
public static class PieceWire
{
    public const int NumbersPerPiece = 8;

    // The most pieces one message carries: an island is sent in parts, and a change of more is refused.
    public const int MostPerMessage = 250;

    // The longest key a piece is named by, in characters.
    public const int LongestKey = 96;

    public static void Write(List<float> numbers, PieceSpot spot) =>
        numbers.AddRange([spot.Position.X, spot.Position.Y, spot.Position.Z, spot.Rotation.X, spot.Rotation.Y, spot.Rotation.Z, spot.Scale,
            spot.Collides ? 1f : 0f]);

    public static float[] Write(IReadOnlyCollection<PieceSpot> spots)
    {
        var numbers = new List<float>(spots.Count * NumbersPerPiece);
        foreach (var spot in spots)
            Write(numbers, spot);
        return numbers.ToArray();
    }

    // False unless the numbers are eight for each of the count.
    public static bool TryRead(float[] numbers, int count, out PieceSpot[] spots)
    {
        spots = [];
        if (count < 0 || numbers.Length != (long)count * NumbersPerPiece)
            return false;

        spots = new PieceSpot[count];
        for (var index = 0; index < count; index++)
        {
            var at = index * NumbersPerPiece;
            spots[index] = new PieceSpot(new Vector3(numbers[at], numbers[at + 1], numbers[at + 2]),
                new Vector3(numbers[at + 3], numbers[at + 4], numbers[at + 5]), numbers[at + 6], numbers[at + 7] != 0f);
        }

        return true;
    }
}
