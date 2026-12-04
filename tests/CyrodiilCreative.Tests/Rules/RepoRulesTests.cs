namespace CyrodiilCreative.Tests.Rules;

// The repository's own rules, checked on every file a person writes: lines end with LF, and no em-dash anywhere.
public sealed class RepoRulesTests
{
    private const string Solution = "CyrodiilCreative.slnx";
    // Written as its number, so this file does not hold one itself.
    private const char EmDash = (char)0x2014;

    private static readonly string[] SkippedFolders = ["bin", "obj", "out", "dist", "node_modules", "test-results", ".git", ".sdk", ".vs", ".idea"];

    private static readonly string[] TextExtensions =
        [".cs", ".csproj", ".props", ".slnx", ".json", ".md", ".js", ".mjs", ".vue", ".css", ".html", ".ps1", ".tsv", ".config", ".editorconfig", ".gitignore", ".gitattributes"];

    internal static string FindRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, Solution)))
                return folder.FullName;
        }

        throw new InvalidOperationException($"No {Solution} above {AppContext.BaseDirectory}.");
    }

    private static IEnumerable<string> ListTextFiles(string root)
    {
        var pending = new Stack<string>([root]);
        while (pending.TryPop(out var folder))
        {
            foreach (var sub in Directory.EnumerateDirectories(folder))
            {
                if (!SkippedFolders.Contains(Path.GetFileName(sub)))
                    pending.Push(sub);
            }

            foreach (var file in Directory.EnumerateFiles(folder))
            {
                var name = Path.GetFileName(file);
                if (TextExtensions.Contains(Path.GetExtension(name)) || TextExtensions.Contains(name))
                    yield return file;
            }
        }
    }

    [Fact]
    public void Every_text_file_ends_its_lines_with_LF()
    {
        var root = FindRoot();

        var offenders = ListTextFiles(root).Where(file => File.ReadAllText(file).Contains('\r')).Select(file => Path.GetRelativePath(root, file)).ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void No_file_holds_an_em_dash()
    {
        var root = FindRoot();

        var offenders = ListTextFiles(root).Where(file => File.ReadAllText(file).Contains(EmDash)).Select(file => Path.GetRelativePath(root, file)).ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void The_rules_look_at_the_repository_itself()
    {
        var files = ListTextFiles(FindRoot()).Select(Path.GetFileName).ToList();

        Assert.Contains(Solution, files);
        Assert.Contains("pack.ps1", files);
        Assert.Contains("App.vue", files);
    }
}
