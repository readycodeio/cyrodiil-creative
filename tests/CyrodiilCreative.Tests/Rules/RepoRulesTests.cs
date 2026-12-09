using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CyrodiilCreative.Tests.Rules;

// The repository's own rules, checked on every file a person writes: lines end with LF, and no em-dash anywhere. And in
// the C#, no tuple and no anonymous type: a named record or class says what the values are.
public sealed class RepoRulesTests
{
    private const string Solution = "CyrodiilCreative.slnx";
    // Written as its number, so this file does not hold one itself.
    private const char EmDash = (char)0x2014;

    private static readonly string[] SkippedFolders = ["bin", "obj", "out", "dist", "node_modules", "test-results", ".git", ".sdk", ".vs", ".idea"];

    // The C# no person writes: EF Core makes the migrations, whose columns are anonymous types by its own API. And the
    // copies of the repository other checkouts keep under .claude.
    private static readonly string[] SkippedCode = ["src/CyrodiilCreative.Data/Migrations/", ".claude/"];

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
    public void No_code_holds_a_tuple_or_an_anonymous_type()
    {
        var root = FindRoot();
        var options = new CSharpParseOptions(LanguageVersion.Preview);
        var offenders = new List<string>();
        foreach (var file in ListTextFiles(root).Where(file => Path.GetExtension(file) == ".cs"))
        {
            var path = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (SkippedCode.Any(skipped => path.StartsWith(skipped, StringComparison.Ordinal)))
                continue;

            var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file), options, path);
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                var kind = node switch
                {
                    TupleTypeSyntax => "a tuple type",
                    TupleExpressionSyntax => "a tuple",
                    AnonymousObjectCreationExpressionSyntax => "an anonymous type",
                    _ => null,
                };
                if (kind is not null)
                    offenders.Add($"{path}:{node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {kind}, {node.ToString().Split('\n')[0]}");
            }
        }

        // Each on a line of its own, whole: a list in Assert.Empty's message is cut short.
        if (offenders.Count > 0)
            Assert.Fail($"Name a record or a class in place of each:\n{string.Join('\n', offenders)}");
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
