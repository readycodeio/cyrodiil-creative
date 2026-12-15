using System.Collections.Concurrent;
using System.Globalization;
using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Data;
using CyrodiilCreative.Server.Accounts;
using CyrodiilCreative.Server.Backups;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Visiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CyrodiilCreative.Server.Storage;

// The islands, their backups, bars and co-builders, what each stands without of the game's world, the accounts' piece lists, saved groups, guides seen and last
// nicknames on disk, in one SQLite file through EF Core (IslandsDb, whose migrations this applies as it opens the file).
// Everything goes through one thread of the store's own, in the order it was asked, so a read sees every write asked
// before it: a write is handed over and the update thread goes on, the read of an island (with its access, bars and
// co-builders) waits for its answer, the read of its backups, of an account's lists, groups or guides or of the islands
// to visit does not. A job another read may wait behind is kept short: the list of islands reads the islands' rows, not
// their pieces. The server never stops its mods in an orderly way, so a change is written as it happens.
internal sealed class IslandStore : IDisposable
{
    // How long the update thread waits for a read before it gives up. While a read it gave up on is still out, the
    // next one is not waited for at all: a stuck disk costs the server this long once, not at every ask.
    private static readonly TimeSpan ReadPatience = TimeSpan.FromSeconds(3);

    private readonly BlockingCollection<Action<IslandsDb>> _jobs = [];
    private readonly Thread _worker;
    private readonly ILogger _logger;
    private readonly string _path;

    private long _highestPieceId;

    private long _highestGroupId;

    // A read the update thread gave up waiting for, until the store has answered it.
    private Task? _unanswered;

    public IslandStore(string path, ILogger logger)
    {
        _path = Path.GetFullPath(path);
        _logger = logger;
        if (Path.GetDirectoryName(_path) is { Length: > 0 } folder)
            Directory.CreateDirectory(folder);

        // Opened here, so a file that cannot be opened fails the mod's start and not the first join. One connection for
        // good, which every job's context works on.
        var connection = Open();
        var options = new DbContextOptionsBuilder<IslandsDb>().UseSqlite(connection).Options;
        using (var db = new IslandsDb(options))
        {
            // A backup keeps the ids of pieces since removed, and bringing it back stands them again as themselves: a
            // new piece given one of them would be taken for the old one, or fail the bringing back on the pieces' key.
            _highestPieceId = Math.Max(db.Pieces.Max(piece => (long?)piece.Id) ?? 0, db.BackupPieces.Max(piece => (long?)piece.Id) ?? 0);

            // A group deleted is gone with its id: a game may still hold its pieces under it, so no later group gets it.
            // The highest id ever written is SQLite's to keep (the table is AUTOINCREMENT), deleted or not.
            _highestGroupId = Math.Max(db.SavedGroups.Max(group => (long?)group.Id) ?? 0,
                db.Database.SqlQuery<long>($"SELECT seq AS Value FROM sqlite_sequence WHERE name = 'saved_groups'").AsEnumerable().FirstOrDefault());

            // EF makes a query the first time it runs, which would be at the first join, with the update thread waiting
            // for the island: the island's queries are made now, as the mod starts. So are the list of islands to visit's
            // and the guides', which an island's read could wait behind on the store's thread.
            FindIsland(db, "");
            ReadPieces(db, 0);
            ReadCleared(db, 0);
            ReadBars(db, 0);
            ReadCoBuilders(db, 0);
            ReadNickname(db, "");
            ReadListed(db, 0);
            ReadGuides(db, "");
        }

        _worker = new Thread(() => Work(connection, options)) { IsBackground = true, Name = "CyrodiilCreative.IslandStore" };
        _worker.Start();
    }

    public string FilePath => _path;

    // The next id for a new piece: above every id the store held as it was opened, on any island and in any backup, and
    // every id given since. Update thread only.
    public long TakeNextPieceId() => ++_highestPieceId;

    // The next id for a saved group: above every id a group was ever written under. Update thread only.
    public long TakeNextGroupId() => ++_highestGroupId;

    // The owner's island with its pieces, who may come onto it and where they arrive, made now if the owner has none, on
    // the new island's ground. Waits for the store. A key of access this build does not know reads as private, and one
    // of a location as from scratch.
    public Island LoadOrCreate(Guid owner) => Ask(db =>
    {
        var ownerText = Format(owner);
        var row = FindIsland(db, ownerText);
        if (row is null)
        {
            row = new IslandRow { Owner = ownerText, CreatedAt = DateTimeOffset.UtcNow, Ground = IslandGrounds.NewIsland };
            db.Islands.Add(row);
            db.SaveChanges();
        }

        return ReadIsland(db, row, owner, admits: null, out _);
    });

    // The owner's island as LoadOrCreate reads it, or null for an owner who has none: nothing is made. Waits for the
    // store, as LoadOrCreate does.
    public Island? Load(Guid owner) => Load(owner, _ => true, out _);

    // The same, its pieces read only where admits lets the asker on: it is asked of the island read without them (whose it
    // is, its access, bars and co-builders), on the store's thread, so it reads nothing but the island it is given. One it
    // does not let on comes back without its pieces, admitted false, to say why, and is never to be taken into use. One
    // wait, as Load's.
    public Island? Load(Guid owner, Func<Island, bool> admits, out bool admitted)
    {
        var read = Ask(db =>
        {
            if (FindIsland(db, Format(owner)) is not { } row)
                return new Admission(null, false);

            var island = ReadIsland(db, row, owner, admits, out var each);
            return new Admission(island, each);
        });

        admitted = read.Admitted;
        return read.Island;
    }

    // Writes who may come onto an island. Does not wait.
    public void SaveAccess(long islandId, AccessMode access)
    {
        var key = AccessWire.Write(access);
        _jobs.Add(db => db.Islands.Where(island => island.Id == islandId).ExecuteUpdate(set => set.SetProperty(island => island.Access, key)));
    }

    // Writes whether an island's co-builders build while its owner is away. Does not wait.
    public void SaveCoBuildersAlone(long islandId, bool alone) =>
        _jobs.Add(db => db.Islands.Where(island => island.Id == islandId).ExecuteUpdate(set => set.SetProperty(island => island.CoBuildersAlone, alone)));

    // Writes where arrivals stand on an island, or that they stand over the middle of the slab (null). Does not wait.
    public void SaveArrival(long islandId, ArrivalSpot? spot)
    {
        float? x = spot?.Position.X, y = spot?.Position.Y, z = spot?.Position.Z, yaw = spot?.Yaw;
        _jobs.Add(db => db.Islands.Where(island => island.Id == islandId).ExecuteUpdate(set => set
            .SetProperty(island => island.ArrivalX, x)
            .SetProperty(island => island.ArrivalY, y)
            .SetProperty(island => island.ArrivalZ, z)
            .SetProperty(island => island.ArrivalYaw, yaw)));
    }

    // Writes an account barred from an island, in place of an earlier bar of it, in one transaction: a write that fails
    // leaves the bar before it. Does not wait.
    public void SaveBar(long islandId, IslandBar bar)
    {
        var accountText = Format(bar.Account);
        _jobs.Add(db =>
        {
            using var transaction = db.Database.BeginTransaction();
            db.Bars.Where(row => row.IslandId == islandId && row.Account == accountText).ExecuteDelete();
            db.Bars.Add(new IslandBarRow { IslandId = islandId, Account = accountText, Nickname = bar.Nickname, BarredAt = bar.BarredAt });
            db.SaveChanges();
            transaction.Commit();
        });
    }

    // Takes a bar back. Does not wait.
    public void DeleteBar(long islandId, Guid account)
    {
        var accountText = Format(account);
        _jobs.Add(db => db.Bars.Where(row => row.IslandId == islandId && row.Account == accountText).ExecuteDelete());
    }

    // Writes an account the owner lets build on an island, in place of an earlier row of it, in one transaction. Does
    // not wait.
    public void SaveCoBuilder(long islandId, IslandCoBuilder builder)
    {
        var accountText = Format(builder.Account);
        _jobs.Add(db =>
        {
            using var transaction = db.Database.BeginTransaction();
            db.CoBuilders.Where(row => row.IslandId == islandId && row.Account == accountText).ExecuteDelete();
            db.CoBuilders.Add(new IslandCoBuilderRow { IslandId = islandId, Account = accountText, Nickname = builder.Nickname, AddedAt = builder.AddedAt });
            db.SaveChanges();
            transaction.Commit();
        });
    }

    // An account no longer builds on an island. Does not wait.
    public void DeleteCoBuilder(long islandId, Guid account)
    {
        var accountText = Format(account);
        _jobs.Add(db => db.CoBuilders.Where(row => row.IslandId == islandId && row.Account == accountText).ExecuteDelete());
    }

    // The islands that are not private, the most pieces first and at most this many, each with its owner's last
    // nickname, its location, its co-builders, whether they build alone, and its bars: what the list of islands to visit is made from. Read on the store's
    // thread: the task ends there, and the update thread looks at it without waiting. An island of a key of access this
    // build does not know counts as private, and is left out.
    public Task<IReadOnlyList<ListedIsland>> LoadListed(int most) => Enqueue<IReadOnlyList<ListedIsland>>(db => ReadListed(db, most));

    // The islands' rows alone, by the count each keeps (Save): a read that may wait in front of an island's read the
    // update thread waits for counts no piece. The owner's nickname is the accounts table's, by its key.
    private static List<ListedIsland> ReadListed(IslandsDb db, int most)
    {
        var rows = db.Islands.AsNoTracking()
            .Where(island => island.Access != AccessWire.Private)
            .OrderByDescending(island => island.PieceCount)
            .ThenBy(island => island.Id)
            .Take(most)
            .Select(island => new ListedRow(
                island.Id,
                island.Owner,
                island.Access,
                island.Weather,
                island.Location,
                island.CoBuildersAlone,
                island.PieceCount,
                db.Accounts.Where(account => account.Account == island.Owner).Select(account => account.Nickname).FirstOrDefault()))
            .ToList();

        var ids = rows.Select(row => row.Id).ToList();
        var builders = db.CoBuilders.AsNoTracking().Where(row => ids.Contains(row.IslandId)).Select(row => new AccountOfIsland(row.IslandId, row.Account)).ToList()
            .ToLookup(row => row.IslandId, row => row.Account);
        var bars = db.Bars.AsNoTracking().Where(row => ids.Contains(row.IslandId)).Select(row => new AccountOfIsland(row.IslandId, row.Account)).ToList()
            .ToLookup(row => row.IslandId, row => row.Account);

        var listed = new List<ListedIsland>(rows.Count);
        foreach (var row in rows)
        {
            if (!Guid.TryParse(row.Owner, out var owner) || !AccessWire.TryRead(row.Access, out var access) || access == AccessMode.Private)
                continue;

            listed.Add(new ListedIsland(row.Id, owner, Nicknames.Clean(row.Name), access, row.Weather, row.Pieces,
                Accounts(builders[row.Id]), Accounts(bars[row.Id]), row.CoBuildersAlone,
                IslandLocations.IsKnown(row.Location) ? row.Location : IslandLocations.Scratch));
        }

        return listed;
    }

    // The nickname an account was last seen with, null for one never named (its row is made as it first connects, a
    // moment before its game says a name), read on the store's thread: the task ends
    // there, and the update thread looks at it without waiting.
    public Task<string?> LoadNickname(Guid account)
    {
        var accountText = Format(account);
        return Enqueue(db => db.Accounts.AsNoTracking().Where(row => row.Account == accountText).Select(row => row.Nickname).SingleOrDefault() is { Length: > 0 } nickname
            ? nickname
            : null);
    }

    // Writes the nickname an account goes by now, and that it was seen now. Does not wait.
    public void SaveNickname(Guid account, string nickname, DateTimeOffset seenAt)
    {
        var accountText = Format(account);
        _jobs.Add(db =>
        {
            var row = FindOrAddAccount(db, accountText, seenAt);
            row.Nickname = nickname;
            row.LastSeen = seenAt;
            db.SaveChanges();
        });
    }

    // Writes that an account connected now: one more time, and its first if the server never saw it. Does not wait.
    public void SaveJoin(Guid account, DateTimeOffset at)
    {
        var accountText = Format(account);
        _jobs.Add(db =>
        {
            var row = FindOrAddAccount(db, accountText, at);
            row.Joins++;
            row.LastSeen = at;
            db.SaveChanges();
        });
    }

    // Adds what an account did since it was last written (AccountStats) to what it did before. Does not wait.
    public void AddStats(Guid account, AccountTally tally, DateTimeOffset at)
    {
        var accountText = Format(account);
        _jobs.Add(db =>
        {
            var row = FindOrAddAccount(db, accountText, at);
            row.SecondsAtHome += tally.SecondsAtHome;
            row.SecondsAway += tally.SecondsAway;
            row.PiecesPlaced += tally.Placed;
            row.PiecesRemoved += tally.Removed;
            row.Visits += tally.Visits;
            row.LastSeen = at;
            db.SaveChanges();
        });
    }

    // What the server has kept of an account, null for one it never saw, read on the store's thread.
    public Task<AccountRecord?> LoadStats(Guid account)
    {
        var accountText = Format(account);
        return Enqueue(db => db.Accounts.AsNoTracking().Where(row => row.Account == accountText).AsEnumerable()
            .Select(row => new AccountRecord(row.Nickname, row.FirstSeen, row.LastSeen, row.Joins, row.SecondsAtHome, row.SecondsAway, row.PiecesPlaced, row.PiecesRemoved, row.Visits))
            .SingleOrDefault());
    }

    // An account's row, made as the server first sees it.
    private static AccountRow FindOrAddAccount(IslandsDb db, string account, DateTimeOffset at)
    {
        var row = db.Accounts.SingleOrDefault(each => each.Account == account);
        if (row is not null)
            return row;

        row = new AccountRow { Account = account, FirstSeen = at, LastSeen = at };
        db.Accounts.Add(row);
        return row;
    }

    // Writes a change of an island: its pieces, with its count of them (islands.piece_count), and the references of the
    // game's world it cleared or brought back, in one transaction. Does not wait.
    public void Save(long islandId, BuildChange change)
    {
        if (change.IsEmpty)
            return;

        _jobs.Add(db =>
        {
            var touched = change.Edits.Select(edit => (edit.After ?? edit.Before)!.Value.Id).ToHashSet();
            var rows = db.Pieces.Where(piece => piece.IslandId == islandId && touched.Contains(piece.Id)).ToDictionary(piece => piece.Id);
            var added = 0;
            foreach (var edit in change.Edits)
            {
                if (edit.After is { } piece)
                {
                    if (!rows.TryGetValue(piece.Id, out var row))
                    {
                        row = new PieceRow { Id = piece.Id, IslandId = islandId };
                        db.Pieces.Add(row);
                        rows[piece.Id] = row;
                        added++;
                    }

                    Write(piece, row);
                }
                else if (edit.Before is { } gone && rows.Remove(gone.Id, out var removed))
                {
                    db.Pieces.Remove(removed);
                    added--;
                }
            }

            db.Cleared.AddRange(change.Clears.Where(clear => clear.Cleared)
                .Select(clear => new IslandClearedRow { IslandId = islandId, Location = clear.Location, RefId = clear.RefId }));

            using var transaction = db.Database.BeginTransaction();
            db.SaveChanges();
            if (added != 0)
                db.Islands.Where(island => island.Id == islandId).ExecuteUpdate(set => set.SetProperty(island => island.PieceCount, island => island.PieceCount + added));

            foreach (var place in change.Clears.Where(clear => !clear.Cleared).GroupBy(clear => clear.Location, clear => (long)clear.RefId))
            {
                var restored = place.ToList();
                db.Cleared.Where(row => row.IslandId == islandId && row.Location == place.Key && restored.Contains(row.RefId)).ExecuteDelete();
            }

            transaction.Commit();
        });
    }

    // An account's piece lists, read on the store's thread: the task ends there, and the update thread looks at it
    // without waiting.
    public Task<PieceLists> LoadAccount(Guid account) => Enqueue(db =>
    {
        var accountText = Format(account);
        var favourites = db.Favourites.AsNoTracking().Where(row => row.Account == accountText).OrderBy(row => row.Position).Select(row => row.Key).ToList();
        var recent = db.Recent.AsNoTracking().Where(row => row.Account == accountText).OrderBy(row => row.Position).Select(row => row.Key).ToList();
        return new PieceLists(favourites, recent);
    });

    // Writes an account's favourites, or its recent pieces, whole. Does not wait.
    public void SaveFavourites(Guid account, IReadOnlyList<string> keys)
    {
        var accountText = Format(account);
        string[] written = [.. keys];
        _jobs.Add(db =>
        {
            db.Favourites.RemoveRange(db.Favourites.Where(row => row.Account == accountText));
            db.Favourites.AddRange(written.Select((key, position) => new FavouriteRow { Account = accountText, Position = position, Key = key }));
            db.SaveChanges();
        });
    }

    public void SaveRecent(Guid account, IReadOnlyList<string> keys)
    {
        var accountText = Format(account);
        string[] written = [.. keys];
        _jobs.Add(db =>
        {
            db.Recent.RemoveRange(db.Recent.Where(row => row.Account == accountText));
            db.Recent.AddRange(written.Select((key, position) => new RecentRow { Account = accountText, Position = position, Key = key }));
            db.SaveChanges();
        });
    }

    // The guides an account has seen, by their names, read on the store's thread: the task ends there, and the update
    // thread looks at it without waiting.
    public Task<IReadOnlyList<string>> LoadGuides(Guid account)
    {
        var accountText = Format(account);
        return Enqueue<IReadOnlyList<string>>(db => ReadGuides(db, accountText));
    }

    // Writes that an account has seen a guide. One seen already keeps the moment it was first seen. Does not wait.
    public void SaveGuide(Guid account, string guide, DateTimeOffset seenAt)
    {
        var accountText = Format(account);
        _jobs.Add(db =>
        {
            if (db.Guides.Any(row => row.Account == accountText && row.Guide == guide))
                return;

            db.Guides.Add(new AccountGuideRow { Account = accountText, Guide = guide, SeenAt = seenAt });
            db.SaveChanges();
        });
    }

    private static List<string> ReadGuides(IslandsDb db, string account) =>
        db.Guides.AsNoTracking().Where(row => row.Account == account).OrderBy(row => row.Guide).Select(row => row.Guide).ToList();

    // An account's saved groups without their pieces, the newest first, read on the store's thread: the task ends there,
    // and the update thread looks at it without waiting.
    public Task<IReadOnlyList<GroupHeader>> LoadGroups(Guid account)
    {
        var accountText = Format(account);
        return Enqueue<IReadOnlyList<GroupHeader>>(db => db.SavedGroups.AsNoTracking()
            .Where(row => row.Account == accountText)
            .OrderByDescending(row => row.Id)
            .AsEnumerable()
            .Select(row => new GroupHeader(row.Id, row.Name, row.CoverKey, row.PieceCount, new Vector3(row.SizeX, row.SizeY, row.SizeZ)))
            .ToList());
    }

    // A saved group's pieces in their order, read on the store's thread as LoadGroups is. Null for a group the account
    // does not have.
    public Task<IReadOnlyList<GroupPiece>?> LoadGroupPieces(Guid account, long group)
    {
        var accountText = Format(account);
        return Enqueue<IReadOnlyList<GroupPiece>?>(db =>
        {
            if (!db.SavedGroups.Any(row => row.Id == group && row.Account == accountText))
                return null;

            return db.SavedGroupPieces.AsNoTracking()
                .Where(row => row.GroupId == group)
                .OrderBy(row => row.Position)
                .AsEnumerable()
                .Select(row => new GroupPiece(row.Key, ToSpot(row.X, row.Y, row.Z, row.Pitch, row.Yaw, row.Roll, row.Scale, row.Collides)))
                .ToList();
        });
    }

    // Writes a group an account saved, with its pieces in their order, in one transaction. Does not wait.
    public void SaveGroup(Guid account, GroupHeader group, IReadOnlyList<GroupPiece> pieces, DateTimeOffset savedAt)
    {
        var accountText = Format(account);
        GroupPiece[] written = [.. pieces];
        _jobs.Add(db =>
        {
            db.SavedGroups.Add(new SavedGroupRow
            {
                Id = group.Id,
                Account = accountText,
                Name = group.Name,
                PieceCount = written.Length,
                SizeX = group.Size.X,
                SizeY = group.Size.Y,
                SizeZ = group.Size.Z,
                CoverKey = group.Cover,
                SavedAt = savedAt,
            });
            db.SavedGroupPieces.AddRange(written.Select((piece, position) =>
            {
                var spot = piece.Spot;
                return new SavedGroupPieceRow
                {
                    GroupId = group.Id,
                    Position = position,
                    Key = piece.Key,
                    X = spot.Position.X,
                    Y = spot.Position.Y,
                    Z = spot.Position.Z,
                    Pitch = spot.Rotation.X,
                    Yaw = spot.Rotation.Y,
                    Roll = spot.Rotation.Z,
                    Scale = spot.Scale,
                    Collides = spot.Collides,
                };
            }));
            db.SaveChanges();
        });
    }

    // Renames a group of the account's. Does not wait.
    public void RenameGroup(Guid account, long group, string name)
    {
        var accountText = Format(account);
        _jobs.Add(db => db.SavedGroups.Where(row => row.Id == group && row.Account == accountText).ExecuteUpdate(set => set.SetProperty(row => row.Name, name)));
    }

    // Deletes a group of the account's, its pieces with it (the key cascades). Does not wait.
    public void DeleteGroup(Guid account, long group)
    {
        var accountText = Format(account);
        _jobs.Add(db => db.SavedGroups.Where(row => row.Id == group && row.Account == accountText).ExecuteDelete());
    }

    // Writes the location an island stands at. Does not wait.
    public void SaveLocation(long islandId, string location) =>
        _jobs.Add(db => db.Islands.Where(island => island.Id == islandId).ExecuteUpdate(set => set.SetProperty(island => island.Location, location)));

    // Writes the ground an island's slab is laid with. Does not wait.
    public void SaveGround(long islandId, string ground) =>
        _jobs.Add(db => db.Islands.Where(island => island.Id == islandId).ExecuteUpdate(set => set.SetProperty(island => island.Ground, ground)));

    // Writes how big an island is. Does not wait.
    public void SaveSize(long islandId, string size) =>
        _jobs.Add(db => db.Islands.Where(island => island.Id == islandId).ExecuteUpdate(set => set.SetProperty(island => island.Size, size)));

    // Writes how many hours an island's sky is ahead of the world's clock. Does not wait.
    public void SaveHourShift(long islandId, float shift) =>
        _jobs.Add(db => db.Islands.Where(island => island.Id == islandId).ExecuteUpdate(set => set.SetProperty(island => island.HourShift, shift)));

    // Writes the weather an island is held in. Does not wait.
    public void SaveWeather(long islandId, string weather) =>
        _jobs.Add(db => db.Islands.Where(island => island.Id == islandId).ExecuteUpdate(set => set.SetProperty(island => island.Weather, weather)));

    // An island's backups with their pieces, read on the store's thread: the task ends there, and the update thread
    // looks at it without waiting.
    public Task<IReadOnlyList<IslandBackup>> LoadBackups(long islandId) => Enqueue<IReadOnlyList<IslandBackup>>(db =>
    {
        var pieces = db.BackupPieces.AsNoTracking()
            .Where(row => row.IslandId == islandId)
            .AsEnumerable()
            .GroupBy(row => row.Slot)
            .ToDictionary(slot => slot.Key, slot => slot.Select(row => ToPiece(row.Id, row.Key, row.X, row.Y, row.Z, row.Pitch, row.Yaw, row.Roll, row.Scale, row.Collides)).ToList());

        return db.Backups.AsNoTracking()
            .Where(row => row.IslandId == islandId)
            .OrderBy(row => row.Slot)
            .AsEnumerable()
            .Select(row => new IslandBackup(row.Slot, row.Note, row.Weather, row.SavedAt, pieces.GetValueOrDefault(row.Slot) ?? [], row.Ground))
            .ToList();
    });

    // Copies the island's pieces into a slot, in place of what it held, with the note, the weather and the ground: in one
    // transaction, after every change asked before it, so the copy is the island as the update thread holds it. Does not
    // wait.
    public void SaveBackup(long islandId, int slot, string note, string weather, DateTimeOffset savedAt, string ground = IslandGrounds.Plain) => _jobs.Add(db =>
    {
        using var transaction = db.Database.BeginTransaction();
        DeleteBackup(db, islandId, slot);
        db.Backups.Add(new BackupRow
        {
            IslandId = islandId,
            Slot = slot,
            Note = note,
            Weather = weather,
            Ground = ground,
            SavedAt = savedAt,
        });
        db.SaveChanges();
        db.Database.ExecuteSql($"""
            INSERT INTO island_backup_pieces (island_id, slot, id, key, x, y, z, pitch, yaw, roll, scale, collides)
            SELECT island_id, {slot}, id, key, x, y, z, pitch, yaw, roll, scale, collides FROM pieces WHERE island_id = {islandId}
            """);
        transaction.Commit();
    });

    // Empties a slot. Does not wait.
    public void ClearBackup(long islandId, int slot) => _jobs.Add(db =>
    {
        using var transaction = db.Database.BeginTransaction();
        DeleteBackup(db, islandId, slot);
        transaction.Commit();
    });

    private static void DeleteBackup(IslandsDb db, long islandId, int slot)
    {
        db.BackupPieces.Where(row => row.IslandId == islandId && row.Slot == slot).ExecuteDelete();
        db.Backups.Where(row => row.IslandId == islandId && row.Slot == slot).ExecuteDelete();
    }

    // Waits until every write asked so far is on disk.
    public void Flush() => Ask(_ => true);

    public void Dispose()
    {
        _jobs.CompleteAdding();
        // A worker that has not ended still reads the queue.
        if (_worker.Join(ReadPatience))
            _jobs.Dispose();
    }

    private static IslandRow? FindIsland(IslandsDb db, string owner) => db.Islands.AsNoTracking().SingleOrDefault(row => row.Owner == owner);

    // The island without its pieces first, and its pieces only where admits (null: always) lets the asker on it.
    private static Island ReadIsland(IslandsDb db, IslandRow row, Guid owner, Func<Island, bool>? admits, out bool admitted)
    {
        var island = new Island(row.Id, owner, [], row.Weather)
        {
            Access = AccessWire.TryRead(row.Access, out var access) ? access : AccessMode.Private,
            CoBuildersAlone = row.CoBuildersAlone,
            Ground = IslandGrounds.IsKnown(row.Ground) ? row.Ground : IslandGrounds.Plain,
            HourShift = IslandHours.IsShift(row.HourShift) ? row.HourShift : IslandHours.NoShift,
            Location = IslandLocations.IsKnown(row.Location) ? row.Location : IslandLocations.Scratch,
            Size = IslandSizes.IsKnown(row.Size) ? row.Size : IslandSizes.Usual,
            OwnerName = ReadNickname(db, row.Owner),
        };

        if (row is { ArrivalX: { } x, ArrivalY: { } y, ArrivalZ: { } z, ArrivalYaw: { } yaw })
            island.Arrival = new ArrivalSpot(new Vector3(x, y, z), yaw);

        foreach (var bar in ReadBars(db, row.Id))
            island.Bars[bar.Account] = bar;

        foreach (var builder in ReadCoBuilders(db, row.Id))
            island.CoBuilders[builder.Account] = builder;

        admitted = admits is null || admits(island);
        if (admitted)
        {
            foreach (var piece in ReadPieces(db, row.Id))
                island.Stand(piece);

            foreach (var cleared in ReadCleared(db, row.Id))
                island.Clear(cleared.Location, cleared.RefId);
        }

        return island;
    }

    // The references of the game's world an island stands without, at every location it stood at. A row whose id is
    // none of the game's files is passed over: the platform would refuse to hide it.
    private static List<ClearedRef> ReadCleared(IslandsDb db, long islandId) =>
        db.Cleared.AsNoTracking()
            .Where(row => row.IslandId == islandId)
            .AsEnumerable()
            .Where(row => WorldRefs.IsOfTheGamesFiles(row.RefId))
            .Select(row => new ClearedRef(row.Location, (uint)row.RefId))
            .ToList();

    // The nickname an account was last seen with, cleaned, empty for one never named.
    private static string ReadNickname(IslandsDb db, string account) =>
        Nicknames.Clean(db.Accounts.AsNoTracking().Where(row => row.Account == account).Select(row => row.Nickname).FirstOrDefault());

    // An island's co-builders, each by the nickname its account was last seen with (accounts), else the one it had as it
    // was let build, cleaned as ReadBars cleans a bar's. A row whose account does not read is passed over.
    private static List<IslandCoBuilder> ReadCoBuilders(IslandsDb db, long islandId)
    {
        var rows = (from builder in db.CoBuilders.AsNoTracking()
                    where builder.IslandId == islandId
                    join account in db.Accounts.AsNoTracking() on builder.Account equals account.Account into seen
                    from account in seen.DefaultIfEmpty()
                    select new NamedAccount(builder.Account, builder.Nickname, account == null ? null : account.Nickname, builder.AddedAt))
            .ToList();

        var builders = new List<IslandCoBuilder>(rows.Count);
        foreach (var row in rows)
        {
            if (Guid.TryParse(row.Account, out var account))
                builders.Add(new IslandCoBuilder(account, Nicknames.Clean(string.IsNullOrEmpty(row.Seen) ? row.Nickname : row.Seen), row.At));
        }

        // As they were let build, the first first.
        return [.. builders.OrderBy(builder => builder.AddedAt)];
    }

    private static HashSet<Guid> Accounts(IEnumerable<string> texts)
    {
        var accounts = new HashSet<Guid>();
        foreach (var text in texts)
        {
            if (Guid.TryParse(text, out var account))
                accounts.Add(account);
        }

        return accounts;
    }

    private static List<StandingPiece> ReadPieces(IslandsDb db, long islandId) =>
        db.Pieces.AsNoTracking()
            .Where(piece => piece.IslandId == islandId)
            .AsEnumerable()
            .Select(piece => ToPiece(piece.Id, piece.Key, piece.X, piece.Y, piece.Z, piece.Pitch, piece.Yaw, piece.Roll, piece.Scale, piece.Collides))
            .ToList();

    // An island's bars, the newest first, each by the nickname its account was last seen with (accounts), else the one
    // it had as it was barred. A row whose account does not read is passed over. A name is cleaned as the server cleans
    // one it learns (Nicknames.Clean), so one the file kept as a game said it is never sent as it was.
    private static List<IslandBar> ReadBars(IslandsDb db, long islandId)
    {
        var rows = (from bar in db.Bars.AsNoTracking()
                    where bar.IslandId == islandId
                    join account in db.Accounts.AsNoTracking() on bar.Account equals account.Account into seen
                    from account in seen.DefaultIfEmpty()
                    select new NamedAccount(bar.Account, bar.Nickname, account == null ? null : account.Nickname, bar.BarredAt))
            .ToList();

        var bars = new List<IslandBar>(rows.Count);
        foreach (var row in rows)
        {
            if (Guid.TryParse(row.Account, out var account))
                bars.Add(new IslandBar(account, Nicknames.Clean(string.IsNullOrEmpty(row.Seen) ? row.Nickname : row.Seen), row.At));
        }

        // SQLite cannot order by a DateTimeOffset: here, once read.
        return [.. bars.OrderByDescending(bar => bar.BarredAt)];
    }

    private static StandingPiece ToPiece(long id, string key, float x, float y, float z, float pitch, float yaw, float roll, float scale, bool collides) =>
        new(id, key, ToSpot(x, y, z, pitch, yaw, roll, scale, collides));

    private static PieceSpot ToSpot(float x, float y, float z, float pitch, float yaw, float roll, float scale, bool collides) =>
        new(new Vector3(x, y, z), new Vector3(pitch, yaw, roll), scale, collides);

    private static void Write(StandingPiece piece, PieceRow row)
    {
        var spot = piece.Spot;
        row.Key = piece.Key;
        row.X = spot.Position.X;
        row.Y = spot.Position.Y;
        row.Z = spot.Position.Z;
        row.Pitch = spot.Rotation.X;
        row.Yaw = spot.Rotation.Y;
        row.Roll = spot.Rotation.Z;
        row.Scale = spot.Scale;
        row.Collides = spot.Collides;
    }

    private T Ask<T>(Func<IslandsDb, T> read)
    {
        if (_unanswered is { IsCompleted: false })
            throw new TimeoutException("The island store has not answered an earlier read yet.");

        var answer = Enqueue(read);
        if (!answer.Wait(ReadPatience))
        {
            _unanswered = answer;
            throw new TimeoutException($"The island store did not answer within {ReadPatience.TotalSeconds:0} s.");
        }

        return answer.GetAwaiter().GetResult();
    }

    private Task<T> Enqueue<T>(Func<IslandsDb, T> read)
    {
        var answer = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _jobs.Add(db =>
        {
            try
            {
                answer.SetResult(read(db));
            }
            catch (Exception exception)
            {
                answer.SetException(exception);
            }
        });

        return answer.Task;
    }

    // A context a job, so none carries what an earlier one tracked; all of them on the one connection.
    private void Work(SqliteConnection connection, DbContextOptions<IslandsDb> options)
    {
        using (connection)
        {
            foreach (var job in _jobs.GetConsumingEnumerable())
            {
                try
                {
                    using var db = new IslandsDb(options);
                    job(db);
                }
                catch (Exception exception)
                {
                    // A read hands its own failure to whoever waits: this is a write that did not reach the disk.
                    _logger.LogError(exception, "[CyrodiilCreative] A change could not be written to {Path}.", _path);
                }
            }
        }
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = _path, Pooling = false }.ToString());
        try
        {
            connection.Open();
            Prepare(connection);
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private void Prepare(SqliteConnection connection)
    {
        Run(connection, "PRAGMA journal_mode = WAL");
        Run(connection, "PRAGMA synchronous = NORMAL");
        Run(connection, "PRAGMA foreign_keys = ON");

        // The builds before EF Core counted their schema here; EF leaves it at 0. Such a file is not carried over.
        var before = Convert.ToInt32(Scalar(connection, "PRAGMA user_version"), CultureInfo.InvariantCulture);
        if (before != 0)
            throw new InvalidOperationException($"{_path} was made by a build before the store's migrations (schema {before}): move the file away, a new one is made.");

        using var db = new IslandsDb(new DbContextOptionsBuilder<IslandsDb>().UseSqlite(connection).Options);

        // A file a later build has migrated further is not read: this build does not know what it holds.
        var unknown = db.Database.GetAppliedMigrations().Except(db.Database.GetMigrations()).ToList();
        if (unknown.Count > 0)
            throw new InvalidOperationException($"{_path} holds migrations this build does not know ({string.Join(", ", unknown)}): move the file away, a new one is made.");

        db.Database.Migrate();
    }

    private static void Run(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static object Scalar(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar()!;
    }

    private static string Format(Guid owner) => owner.ToString("D", CultureInfo.InvariantCulture);

    // An island as Load read it, null for none, and whether the asker is let on it.
    private readonly record struct Admission(Island? Island, bool Admitted);

    // An island's row as the list of islands to visit reads it, with its owner's nickname from the accounts table, null
    // for one never named.
    private sealed record ListedRow(long Id, string Owner, string Access, string Weather, string Location, bool CoBuildersAlone, int Pieces, string? Name);

    // An account on one of an island's lists, by the island's id and the account's GUID's "D" text.
    private sealed record AccountOfIsland(long IslandId, string Account);

    // A bar or a co-builder as the file holds it: the account, the nickname it had as it was put on the list, the one it
    // was last seen with (null for one never seen), and when it was put there.
    private sealed record NamedAccount(string Account, string Nickname, string? Seen, DateTimeOffset At);

    // A reference of the game's world an island stands without, at a location.
    private readonly record struct ClearedRef(string Location, uint RefId);
}
