using System.Numerics;

namespace CyrodiilCreative.Common.Pieces;

// A saved group as the account's list holds it, without its pieces: its id, its name, the key of the piece whose
// picture stands for it, how many pieces it holds, and its size in centimetres along the island's x, y and z.
public readonly record struct GroupHeader(long Id, string Name, string Cover, int Pieces, Vector3 Size);

// Saved groups as the messages carry them, and the rules both halves hold them to. A saved group is pieces of an island
// kept under a name by an account, each where it stands round the group's bottom centre, to be stamped again anywhere
// (GroupStamp).
public static class GroupWire
{
    public const int LeastPieces = 2;

    // What one message carries: a group is stamped as one placing, so one step of undo.
    public const int MostPieces = PieceWire.MostPerMessage;

    // The most groups an account keeps.
    public const int MostGroups = 50;

    public const int LongestName = 40;

    // A header's numbers: its pieces, and its size along x, y and z.
    public const int NumbersPerGroup = 4;

    // A group's shape as the game measures its pieces: its bottom centre on the island, then its size.
    public const int ShapeNumbers = 6;

    // A name as the builder typed it, trimmed. False for none, one too long, or one with a character that is no text,
    // such as a line break: the page sends none of them.
    public static bool TryTidyName(string? name, out string tidy)
    {
        tidy = (name ?? "").Trim();
        return tidy.Length is > 0 and <= LongestName && !tidy.Any(char.IsControl);
    }

    // The groups in their order: an id, a name and a cover each, and NumbersPerGroup numbers each.
    public static void Write(IReadOnlyList<GroupHeader> groups, out long[] ids, out string[] names, out string[] covers, out float[] numbers)
    {
        ids = new long[groups.Count];
        names = new string[groups.Count];
        covers = new string[groups.Count];
        numbers = new float[groups.Count * NumbersPerGroup];
        for (var index = 0; index < groups.Count; index++)
        {
            var group = groups[index];
            var at = index * NumbersPerGroup;
            ids[index] = group.Id;
            names[index] = group.Name;
            covers[index] = group.Cover;
            numbers[at] = group.Pieces;
            numbers[at + 1] = group.Size.X;
            numbers[at + 2] = group.Size.Y;
            numbers[at + 3] = group.Size.Z;
        }
    }

    // False unless there is a name, a cover and the numbers for each id. The platform hands over an array sent empty as
    // none at all: no groups.
    public static bool TryRead(long[]? ids, string[]? names, string[]? covers, float[]? numbers, out GroupHeader[] groups)
    {
        groups = [];
        var count = ids?.Length ?? 0;
        if ((names?.Length ?? 0) != count || (covers?.Length ?? 0) != count || (numbers?.Length ?? 0) != (long)count * NumbersPerGroup)
            return false;

        groups = new GroupHeader[count];
        for (var index = 0; index < count; index++)
        {
            var at = index * NumbersPerGroup;
            groups[index] = new GroupHeader(ids![index], names![index] ?? "", covers![index] ?? "", (int)numbers![at],
                new Vector3(numbers[at + 1], numbers[at + 2], numbers[at + 3]));
        }

        return true;
    }

    public static float[] WriteShape(Vector3 bottom, Vector3 size) => [bottom.X, bottom.Y, bottom.Z, size.X, size.Y, size.Z];

    // False unless the numbers are ShapeNumbers, each a number, and the size none below zero.
    public static bool TryReadShape(float[]? numbers, out Vector3 bottom, out Vector3 size)
    {
        bottom = size = Vector3.Zero;
        if (numbers is not { Length: ShapeNumbers } || numbers.Any(number => !float.IsFinite(number)))
            return false;

        bottom = new Vector3(numbers[0], numbers[1], numbers[2]);
        size = new Vector3(numbers[3], numbers[4], numbers[5]);
        return size.X >= 0f && size.Y >= 0f && size.Z >= 0f;
    }
}
