namespace CyrodiilCreative.Tests.Fakes;

// A folder of a test's own, gone with it.
internal sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("cyrodiil-creative-tests-").FullName;

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // A file still held by a store that a failed test did not close: the system's own cleanup takes it.
        }
    }
}
