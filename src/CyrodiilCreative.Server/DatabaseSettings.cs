namespace CyrodiilCreative.Server;

internal sealed class DatabaseSettings
{
    // The SQLite file the islands are kept in. A path that is not absolute counts from the server's own folder. Keep it
    // outside the mod's folder, which a deploy replaces.
    public string Path { get; set; } = "creative/islands.sqlite";

    public string Resolve() => Resolve(Path, FindServerFolder(AppContext.BaseDirectory, Environment.ProcessPath, Directory.GetCurrentDirectory()));

    internal static string Resolve(string path, string serverFolder) => System.IO.Path.GetFullPath(path, serverFolder);

    // The folder the server's program is in. The server's host names no base directory of its own (seen on the Linux
    // server: an empty one), so the program's own path says it, and failing that the folder it was started in.
    internal static string FindServerFolder(string? baseDirectory, string? processPath, string currentDirectory)
    {
        if (System.IO.Path.IsPathFullyQualified(baseDirectory ?? string.Empty))
            return baseDirectory!;

        var beside = System.IO.Path.GetDirectoryName(processPath);
        return System.IO.Path.IsPathFullyQualified(beside ?? string.Empty) ? beside! : currentDirectory;
    }
}
