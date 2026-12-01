using System.Collections.Concurrent;
using System.Globalization;
using System.Numerics;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace CyrodiilCreative.Server.Storage;

// The islands on disk, in one SQLite file. Everything goes through one thread of the store's own, in the order it was
// asked: a write is handed over and the update thread goes on, a read waits for its answer, so it sees every write
// asked before it. The server never stops its mods in an orderly way, so a change is written as it happens.
internal sealed class IslandStore : IDisposable
{
    private const int SchemaVersion = 1;

    // How long the update thread waits for a read before it gives up. While a read it gave up on is still out, the
    // next one is not waited for at all: a stuck disk costs the server this long once, not at every ask.
    private static readonly TimeSpan ReadPatience = TimeSpan.FromSeconds(3);

    private readonly BlockingCollection<Action<SqliteConnection>> _jobs = [];
    private readonly Thread _worker;
    private readonly ILogger _logger;
    private readonly string _path;

    private long _highestPieceId;

    // A read the update thread gave up waiting for, until the store has answered it.
    private Task? _unanswered;

    public IslandStore(string path, ILogger logger)
    {
        _path = Path.GetFullPath(path);
        _logger = logger;
        if (Path.GetDirectoryName(_path) is { Length: > 0 } folder)
            Directory.CreateDirectory(folder);

        // Opened here, so a file that cannot be opened fails the mod's start and not the first join.
        var connection = Open();
        _highestPieceId = ReadHighestPieceId(connection);
        _worker = new Thread(() => Work(connection)) { IsBackground = true, Name = "CyrodiilCreative.IslandStore" };
        _worker.Start();
    }

    public string FilePath => _path;

    // The next id for a new piece: above every id the store held as it was opened and every id given since, on any
    // island. Update thread only.
    public long TakeNextPieceId() => ++_highestPieceId;

    // The owner's island with its pieces, made now if the owner has none. Waits for the store.
    public Island LoadOrCreate(Guid owner) => Ask(connection =>
    {
        var ownerText = Format(owner);
        using (var insert = connection.CreateCommand())
        {
            insert.CommandText = "INSERT OR IGNORE INTO islands (owner, created_at) VALUES ($owner, $now)";
            insert.Parameters.AddWithValue("$owner", ownerText);
            insert.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            insert.ExecuteNonQuery();
        }

        long id;
        using (var find = connection.CreateCommand())
        {
            find.CommandText = "SELECT id FROM islands WHERE owner = $owner";
            find.Parameters.AddWithValue("$owner", ownerText);
            id = (long)find.ExecuteScalar()!;
        }

        var pieces = new List<StandingPiece>();
        using var read = connection.CreateCommand();
        read.CommandText = "SELECT id, key, x, y, z, pitch, yaw, roll, scale, collides FROM pieces WHERE island_id = $island";
        read.Parameters.AddWithValue("$island", id);
        using var rows = read.ExecuteReader();
        while (rows.Read())
        {
            pieces.Add(new StandingPiece(rows.GetInt64(0), rows.GetString(1), new PieceSpot(
                new Vector3(rows.GetFloat(2), rows.GetFloat(3), rows.GetFloat(4)),
                new Vector3(rows.GetFloat(5), rows.GetFloat(6), rows.GetFloat(7)),
                rows.GetFloat(8), rows.GetInt64(9) != 0)));
        }

        return new Island(id, owner, pieces);
    });

    // Writes a change of an island, in one transaction. Does not wait.
    public void Save(long islandId, BuildChange change)
    {
        if (change.Edits.Count == 0)
            return;

        _jobs.Add(connection =>
        {
            using var transaction = connection.BeginTransaction();
            using var stand = connection.CreateCommand();
            stand.Transaction = transaction;
            stand.CommandText =
                """
                INSERT INTO pieces (id, island_id, key, x, y, z, pitch, yaw, roll, scale, collides)
                VALUES ($id, $island, $key, $x, $y, $z, $pitch, $yaw, $roll, $scale, $collides)
                ON CONFLICT (id) DO UPDATE SET key = excluded.key, x = excluded.x, y = excluded.y, z = excluded.z,
                    pitch = excluded.pitch, yaw = excluded.yaw, roll = excluded.roll, scale = excluded.scale,
                    collides = excluded.collides
                WHERE pieces.island_id = excluded.island_id
                """;
            var id = stand.Parameters.Add("$id", SqliteType.Integer);
            stand.Parameters.AddWithValue("$island", islandId);
            var key = stand.Parameters.Add("$key", SqliteType.Text);
            var numbers = new[] { "$x", "$y", "$z", "$pitch", "$yaw", "$roll", "$scale" }
                .Select(name => stand.Parameters.Add(name, SqliteType.Real)).ToArray();
            var collides = stand.Parameters.Add("$collides", SqliteType.Integer);

            using var remove = connection.CreateCommand();
            remove.Transaction = transaction;
            remove.CommandText = "DELETE FROM pieces WHERE id = $id AND island_id = $island";
            var removedId = remove.Parameters.Add("$id", SqliteType.Integer);
            remove.Parameters.AddWithValue("$island", islandId);

            foreach (var edit in change.Edits)
            {
                if (edit.After is { } piece)
                {
                    id.Value = piece.Id;
                    key.Value = piece.Key;
                    var spot = piece.Spot;
                    float[] values = [spot.Position.X, spot.Position.Y, spot.Position.Z, spot.Rotation.X, spot.Rotation.Y, spot.Rotation.Z, spot.Scale];
                    for (var index = 0; index < values.Length; index++)
                        numbers[index].Value = (double)values[index];
                    collides.Value = spot.Collides ? 1 : 0;
                    stand.ExecuteNonQuery();
                }
                else if (edit.Before is { } gone)
                {
                    removedId.Value = gone.Id;
                    remove.ExecuteNonQuery();
                }
            }

            transaction.Commit();
        });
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

    private T Ask<T>(Func<SqliteConnection, T> read)
    {
        if (_unanswered is { IsCompleted: false })
            throw new TimeoutException("The island store has not answered an earlier read yet.");

        var answer = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _jobs.Add(connection =>
        {
            try
            {
                answer.SetResult(read(connection));
            }
            catch (Exception exception)
            {
                answer.SetException(exception);
            }
        });

        if (!answer.Task.Wait(ReadPatience))
        {
            _unanswered = answer.Task;
            throw new TimeoutException($"The island store did not answer within {ReadPatience.TotalSeconds:0} s.");
        }

        return answer.Task.GetAwaiter().GetResult();
    }

    private void Work(SqliteConnection connection)
    {
        using (connection)
        {
            foreach (var job in _jobs.GetConsumingEnumerable())
            {
                try
                {
                    job(connection);
                }
                catch (Exception exception)
                {
                    // A read hands its own failure to whoever waits: this is a write that did not reach the disk.
                    _logger.LogError(exception, "[CyrodiilCreative] A change of an island could not be written to {Path}.", _path);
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

        var version = Convert.ToInt32(Scalar(connection, "PRAGMA user_version"), CultureInfo.InvariantCulture);
        if (version == SchemaVersion)
            return;

        // A new file has 0. A store is not carried from one schema to another.
        if (version != 0)
            throw new InvalidOperationException($"{_path} holds schema {version} and this build's is {SchemaVersion}: move the file away, a new one is made.");

        // Whole or not at all: a file left with half of it would be refused at the next start.
        Run(connection,
            $"""
            BEGIN;
            CREATE TABLE islands (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                owner TEXT NOT NULL UNIQUE,
                created_at TEXT NOT NULL
            );
            CREATE TABLE pieces (
                id INTEGER PRIMARY KEY,
                island_id INTEGER NOT NULL REFERENCES islands (id) ON DELETE CASCADE,
                key TEXT NOT NULL,
                x REAL NOT NULL, y REAL NOT NULL, z REAL NOT NULL,
                pitch REAL NOT NULL, yaw REAL NOT NULL, roll REAL NOT NULL,
                scale REAL NOT NULL,
                collides INTEGER NOT NULL
            );
            CREATE INDEX ix_pieces_island ON pieces (island_id);
            PRAGMA user_version = {SchemaVersion};
            COMMIT;
            """);
    }

    private static long ReadHighestPieceId(SqliteConnection connection) =>
        Convert.ToInt64(Scalar(connection, "SELECT COALESCE(MAX(id), 0) FROM pieces"), CultureInfo.InvariantCulture);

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
}
