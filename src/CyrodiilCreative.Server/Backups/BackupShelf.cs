using CyrodiilCreative.Common.Islands;

namespace CyrodiilCreative.Server.Backups;

internal enum BackupsRead
{
    // The store has not answered yet.
    Waiting,

    Read,

    // The read failed: the backups stay as they are on disk while the island is in use.
    Failed,
}

// An island's backups while it is in use, a slot each (BackupWire.Slots). They are read from the store as the island
// comes into use, without the update thread waiting, and until the read has come nothing changes them: a slot written
// then would be written over by what the read brings. Update thread only.
internal sealed class BackupShelf(Task<IReadOnlyList<IslandBackup>> reading)
{
    private readonly IslandBackup?[] _slots = new IslandBackup?[BackupWire.Slots];

    public BackupsRead State { get; private set; }

    public Exception? Failure => reading.Exception;

    // When a backup was last brought back on the island, and when a slot was last saved.
    public DateTimeOffset? BroughtBackAt { get; set; }

    public DateTimeOffset? LastSavedAt { get; set; }

    public int Saved => _slots.Count(backup => backup is not null);

    // Takes the read once it has come.
    public BackupsRead Look()
    {
        if (State != BackupsRead.Waiting || !reading.IsCompleted)
            return State;

        if (!reading.IsCompletedSuccessfully)
            return State = BackupsRead.Failed;

        foreach (var backup in reading.Result)
        {
            if (BackupWire.IsSlot(backup.Slot))
                _slots[backup.Slot - 1] = backup;
        }

        return State = BackupsRead.Read;
    }

    public IslandBackup? In(int slot) => _slots[slot - 1];

    public void Put(IslandBackup backup) => _slots[backup.Slot - 1] = backup;

    public void Empty(int slot) => _slots[slot - 1] = null;
}
