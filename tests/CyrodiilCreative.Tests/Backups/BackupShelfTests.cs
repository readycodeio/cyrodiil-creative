using CyrodiilCreative.Server.Backups;

namespace CyrodiilCreative.Tests.Backups;

public sealed class BackupShelfTests
{
    private static IslandBackup Backup(int slot) => new(slot, $"Slot {slot}", "", DateTimeOffset.UnixEpoch, []);

    [Fact]
    public void The_slots_are_the_reads_once_it_has_come_and_none_before()
    {
        var reading = new TaskCompletionSource<IReadOnlyList<IslandBackup>>();
        var shelf = new BackupShelf(reading.Task);

        Assert.Equal(BackupsRead.Waiting, shelf.Look());
        Assert.Null(shelf.In(2));

        reading.SetResult([Backup(2), Backup(3)]);

        Assert.Equal(BackupsRead.Read, shelf.Look());
        Assert.Equal("Slot 2", shelf.In(2)?.Note);
        Assert.Null(shelf.In(1));
        Assert.Equal(2, shelf.Saved);
    }

    [Fact]
    public void A_read_that_failed_stays_failed_and_fills_no_slot()
    {
        var reading = new TaskCompletionSource<IReadOnlyList<IslandBackup>>();
        var shelf = new BackupShelf(reading.Task);

        reading.SetException(new InvalidOperationException("no such table"));

        Assert.Equal(BackupsRead.Failed, shelf.Look());
        Assert.Equal(BackupsRead.Failed, shelf.Look());
        Assert.Equal(0, shelf.Saved);
        Assert.NotNull(shelf.Failure);
    }

    // A slot the store would not know: a later build's, say.
    [Fact]
    public void A_backup_of_a_slot_out_of_range_is_left_out()
    {
        var shelf = new BackupShelf(Task.FromResult<IReadOnlyList<IslandBackup>>([Backup(0), Backup(4), Backup(1)]));

        shelf.Look();

        Assert.Equal(1, shelf.Saved);
        Assert.NotNull(shelf.In(1));
    }
}
