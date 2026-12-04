namespace CyrodiilCreative.Common.Islands;

// What the owner is told of one slot of the island's backups. Saved is false for a slot with nothing in it, which has
// no note, weather or pieces. Age: how many seconds ago it was saved. Changes: how many pieces bringing it back would
// take away, stand again or move, as the island is now; none, and it holds the island's pieces as they stand.
public readonly record struct BackupSlot(int Slot, bool Saved, string Note, string Weather, long Age, int Pieces, int Changes)
{
    public static BackupSlot Empty(int slot) => new(slot, false, "", "", 0, 0, 0);
}

// An island's backups as a message carries them (IslandBackups): its slots in order, a note and a weather each, and
// three numbers each: the age in seconds (NothingSaved for an empty slot), the pieces, the changes.
public static class BackupWire
{
    // The slots an island has, numbered from 1.
    public const int Slots = 3;

    // The longest note a backup is saved under, in characters.
    public const int LongestNote = 32;

    public const int NumbersPerSlot = 3;

    private const long NothingSaved = -1;

    public static bool IsSlot(int slot) => slot is >= 1 and <= Slots;

    // A note as the owner typed it, trimmed. False for one too long or with a character that is no text, such as a line
    // break: the page sends neither.
    public static bool TryTidyNote(string? note, out string tidy)
    {
        tidy = (note ?? "").Trim();
        return tidy.Length <= LongestNote && !tidy.Any(char.IsControl);
    }

    // The slots, each at its place: slot 1 first.
    public static void Write(IReadOnlyList<BackupSlot> slots, out string[] notes, out string[] weathers, out long[] numbers)
    {
        notes = new string[Slots];
        weathers = new string[Slots];
        numbers = new long[Slots * NumbersPerSlot];
        for (var index = 0; index < Slots; index++)
        {
            var slot = slots.FirstOrDefault(each => each.Slot == index + 1);
            var at = index * NumbersPerSlot;
            notes[index] = slot.Saved ? slot.Note : "";
            weathers[index] = slot.Saved ? slot.Weather : "";
            numbers[at] = slot.Saved ? Math.Max(0, slot.Age) : NothingSaved;
            numbers[at + 1] = slot.Saved ? slot.Pieces : 0;
            numbers[at + 2] = slot.Saved ? slot.Changes : 0;
        }
    }

    // False unless there is a note, a weather and three numbers for each slot. The platform may hand over an empty text
    // as none at all.
    public static bool TryRead(string[]? notes, string[]? weathers, long[]? numbers, out BackupSlot[] slots)
    {
        slots = [];
        if (notes?.Length != Slots || weathers?.Length != Slots || numbers?.Length != Slots * NumbersPerSlot)
            return false;

        slots = new BackupSlot[Slots];
        for (var index = 0; index < Slots; index++)
        {
            var at = index * NumbersPerSlot;
            slots[index] = numbers[at] < 0
                ? BackupSlot.Empty(index + 1)
                : new BackupSlot(index + 1, true, notes[index] ?? "", weathers[index] ?? "", numbers[at], (int)numbers[at + 1], (int)numbers[at + 2]);
        }

        return true;
    }
}
