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

    public static float[] Write(IReadOnlyList<PieceSpot> spots)
    {
        var numbers = new float[spots.Count * NumbersPerPiece];
        for (var index = 0; index < spots.Count; index++)
        {
            var spot = spots[index];
            var at = index * NumbersPerPiece;
            numbers[at] = spot.Position.X;
            numbers[at + 1] = spot.Position.Y;
            numbers[at + 2] = spot.Position.Z;
            numbers[at + 3] = spot.Rotation.X;
            numbers[at + 4] = spot.Rotation.Y;
            numbers[at + 5] = spot.Rotation.Z;
            numbers[at + 6] = spot.Scale;
            numbers[at + 7] = spot.Collides ? 1f : 0f;
        }

        return numbers;
    }

    // False unless the numbers are eight for each of the count. The platform reads an array sent empty as none at all.
    public static bool TryRead(float[]? numbers, int count, out PieceSpot[] spots)
    {
        spots = [];
        if (count < 0 || (numbers?.Length ?? 0) != (long)count * NumbersPerPiece)
            return false;

        spots = new PieceSpot[count];
        for (var index = 0; index < count; index++)
        {
            var at = index * NumbersPerPiece;
            spots[index] = new PieceSpot(new Vector3(numbers![at], numbers[at + 1], numbers[at + 2]),
                new Vector3(numbers[at + 3], numbers[at + 4], numbers[at + 5]), numbers[at + 6], numbers[at + 7] != 0f);
        }

        return true;
    }
}
