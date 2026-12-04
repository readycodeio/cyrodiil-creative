using Microsoft.Data.Sqlite;

namespace CyrodiilCreative.Tests.Fakes;

// Another writer holding the store's file until disposed, as a stuck disk would: the store cannot write a new island,
// gives up waiting for its read (IslandStore.LoadOrCreate), and while that read is out does not wait for the next one.
internal sealed class HeldFile : IDisposable
{
    private readonly SqliteConnection _writer;

    private readonly SqliteTransaction _hold;

    public HeldFile(string path)
    {
        _writer = new SqliteConnection($"Data Source={path};Pooling=False");
        _writer.Open();
        _hold = _writer.BeginTransaction(deferred: false);
    }

    public void Dispose()
    {
        _hold.Dispose();
        _writer.Dispose();
    }
}
