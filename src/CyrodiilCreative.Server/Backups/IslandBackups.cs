using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using Microsoft.Extensions.Logging;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Backups;

// What the server tells the games of an island's backups (CreativeContracts), besides the change of pieces and of the
// weather that bringing one back makes, which they hear as any other.
internal interface IBackupAnswers : IBuildAnswers
{
    // The island's backups as they are now, to its owner. Saved: the slot this answers a save of, 0 for none.
    void ShowBackups(PlayerId to, long island, int saved, int pieces, string[] notes, string[] weathers, long[] numbers);

    // The player goes into flight: what they stand on may be taken away.
    void PutInFlight(PlayerId visitor);

    // A backup was brought back on the island, and every change of it has been told.
    void BroughtBack(PlayerId to, long island);
}

// Three saved states of each island, its owner's alone: a save copies the island's pieces and its weather into a slot,
// and bringing a slot back changes only what differs, so a piece the same in both is never touched. That goes to
// everyone on the island as any change does, after they are put in flight, and ends every builder's undo and redo: it
// is no step of anyone's. Update thread only.
internal sealed class IslandBackups(IslandSessions sessions, IslandStore store, IBackupAnswers answers, ILogger logger, Func<DateTimeOffset>? clock = null)
{
    // The least time between two backups brought back on one island.
    public static readonly TimeSpan BringBackWait = TimeSpan.FromSeconds(10);

    // The least time between two saves on one island, a save over too. Each copies up to all the island's pieces on the
    // store's thread, and the read of an island as its first visitor comes waits behind that: a game that asks for save
    // after save would hold up everyone's joins.
    public static readonly TimeSpan SaveWait = TimeSpan.FromSeconds(5);

    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    // Owners who asked for their island's backups before the store had read them, and the island they asked on.
    private readonly Dictionary<PlayerId, IslandSession> _waiting = [];

    // The owner's game asks (with the island, and as its catalogue opens): it is told the backups now, or once they are
    // read. Anyone else is told nothing.
    public void Ask(PlayerId player, Guid account)
    {
        if (!sessions.TryFind(player, out var session) || session.Island.Owner != account)
            return;

        if (IsRead(session))
            Show(player, session, saved: 0);
        else if (session.Backups.State == BackupsRead.Waiting)
            _waiting[player] = session;
    }

    public void Leave(PlayerId player) => _waiting.Remove(player);

    // Takes the reads that have come for owners who wait for them. Every tick.
    public void Update()
    {
        if (_waiting.Count == 0)
            return;

        foreach (var (player, session) in _waiting.ToList())
        {
            var read = IsRead(session);
            if (session.Backups.State == BackupsRead.Waiting)
                continue;

            _waiting.Remove(player);
            if (read && sessions.TryFind(player, out var now) && now == session)
                Show(player, session, saved: 0);
        }
    }

    public void Save(PlayerId owner, Guid account, int slot, string? note)
    {
        if (!TryFindShelf(owner, account, slot, out var session))
            return;

        if (!BackupWire.TryTidyNote(note, out var tidy))
        {
            Refuse(owner, BuildRefusal.Malformed);
            return;
        }

        var island = session.Island;
        if (island.Count == 0)
        {
            Refuse(owner, BuildRefusal.NothingToSave);
            return;
        }

        var shelf = session.Backups;
        var now = _clock();
        if (shelf.LastSavedAt is { } last && now - last < SaveWait)
        {
            Refuse(owner, BuildRefusal.TooSoon);
            return;
        }

        shelf.LastSavedAt = now;
        var backup = new IslandBackup(slot, tidy, island.Weather, now, island.Pieces, island.Ground);
        shelf.Put(backup);
        store.SaveBackup(island.Id, slot, tidy, island.Weather, backup.SavedAt, island.Ground);
        Show(owner, session, saved: slot);
    }

    public void Clear(PlayerId owner, Guid account, int slot)
    {
        if (!TryFindShelf(owner, account, slot, out var session))
            return;

        if (session.Backups.In(slot) is null)
        {
            Refuse(owner, BuildRefusal.NoSuchBackup);
            return;
        }

        session.Backups.Empty(slot);
        store.ClearBackup(session.Island.Id, slot);
        Show(owner, session, saved: 0);
    }

    public void BringBack(PlayerId owner, Guid account, int slot)
    {
        if (!TryFindShelf(owner, account, slot, out var session))
            return;

        var shelf = session.Backups;
        if (shelf.In(slot) is not { } backup)
        {
            Refuse(owner, BuildRefusal.NoSuchBackup);
            return;
        }

        var now = _clock();
        if (shelf.BroughtBackAt is { } last && now - last < BringBackWait)
        {
            Refuse(owner, BuildRefusal.TooSoon);
            return;
        }

        shelf.BroughtBackAt = now;
        foreach (var visitor in session.Visitors)
            answers.PutInFlight(visitor);

        var island = session.Island;
        var change = backup.ChangeFrom(island);
        foreach (var edit in change.Edits)
        {
            if (edit.After is { } stood)
                island.Stand(stood);
            else
                island.Remove(edit.Before!.Value.Id);
        }

        store.Save(island.Id, change);
        session.ForgetHistories();
        Tell(session, change);
        if (island.Weather != backup.Weather)
        {
            island.Weather = backup.Weather;
            store.SaveWeather(island.Id, backup.Weather);
            answers.WeatherSet(session);
        }

        if (island.Ground != backup.Ground)
        {
            island.Ground = backup.Ground;
            store.SaveGround(island.Id, backup.Ground);
            answers.GroundSet(session);
        }

        foreach (var visitor in session.Visitors)
            answers.BroughtBack(visitor, island.Id);

        Show(owner, session, saved: 0);
        logger.LogInformation("[CyrodiilCreative] Island #{Island} was brought back to its backup {Slot}: {Removed} pieces taken away, {Placed} stood again, {Moved} moved.",
            island.Id, slot, change.Removed.Count(), change.Placed.Count(), change.Moved.Count());
    }

    // The owner on their own island, a slot of it, and its backups read.
    private bool TryFindShelf(PlayerId owner, Guid account, int slot, out IslandSession session)
    {
        if (!sessions.TryFind(owner, out var found) || found.Island.Owner != account)
        {
            session = null!;
            Refuse(owner, BuildRefusal.NotYours);
            return false;
        }

        session = found;
        if (!BackupWire.IsSlot(slot))
        {
            Refuse(owner, BuildRefusal.Malformed);
            return false;
        }

        if (!IsRead(session))
        {
            Refuse(owner, BuildRefusal.BackupsUnread);
            return false;
        }

        return true;
    }

    private bool IsRead(IslandSession session)
    {
        var shelf = session.Backups;
        var before = shelf.State;
        var state = shelf.Look();
        if (state == BackupsRead.Failed && before == BackupsRead.Waiting)
            logger.LogError(shelf.Failure, "[CyrodiilCreative] The backups of island #{Island} could not be read: they stay as they are on disk.", session.Island.Id);

        return state == BackupsRead.Read;
    }

    // The change to everyone on the island under no tag, in parts a message carries: what goes first, then what stands
    // again, then what moves.
    private void Tell(IslandSession session, BuildChange change)
    {
        var island = session.Island.Id;
        var removed = change.Removed.Chunk(PieceWire.MostPerMessage).ToList();
        var placed = change.Placed.Chunk(PieceWire.MostPerMessage).Select(Write).ToList();
        var moved = change.Moved.Chunk(PieceWire.MostPerMessage).Select(Write).ToList();
        foreach (var visitor in session.Visitors)
        {
            foreach (var part in removed)
                answers.Removed(visitor, island, IslandBuilds.NoTag, part);

            foreach (var (ids, keys, numbers) in placed)
                answers.Placed(visitor, island, IslandBuilds.NoTag, ids, keys, numbers);

            foreach (var (ids, _, numbers) in moved)
                answers.Moved(visitor, island, IslandBuilds.NoTag, ids, numbers);
        }
    }

    private static Batch Write(StandingPiece[] pieces)
    {
        PieceBatch.Write(pieces, out var ids, out var keys, out var numbers);
        return new Batch(ids, keys, numbers);
    }

    // Each slot as it is, and how bringing it back would change the island as it is now.
    private void Show(PlayerId to, IslandSession session, int saved)
    {
        var island = session.Island;
        var now = _clock();
        var slots = new BackupSlot[BackupWire.Slots];
        for (var slot = 1; slot <= BackupWire.Slots; slot++)
        {
            slots[slot - 1] = session.Backups.In(slot) is { } backup
                ? new BackupSlot(slot, true, backup.Note, backup.Weather, (long)Math.Max(0, (now - backup.SavedAt).TotalSeconds), backup.Count,
                    backup.ChangeFrom(island).Edits.Count)
                : BackupSlot.Empty(slot);
        }

        BackupWire.Write(slots, out var notes, out var weathers, out var numbers);
        answers.ShowBackups(to, island.Id, saved, island.Count, notes, weathers, numbers);
    }

    private void Refuse(PlayerId player, BuildRefusal refusal) => answers.Refused(player, IslandBuilds.NoTag, refusal);

    // Pieces as a message carries them (PieceBatch): their ids, keys, and spots as numbers.
    private readonly record struct Batch(long[] Ids, string[] Keys, float[] Numbers);
}
