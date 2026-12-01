using CyrodiilCreative.Server;
using CyrodiilCreative.Tests.Fakes;

namespace CyrodiilCreative.Tests.Storage;

public sealed class DatabaseSettingsTests
{
    [Fact]
    public void A_path_that_is_not_absolute_counts_from_the_servers_folder()
    {
        using var folder = new TempFolder();

        var resolved = DatabaseSettings.Resolve("creative/islands.sqlite", folder.Path);

        Assert.Equal(Path.Combine(folder.Path, "creative", "islands.sqlite"), resolved);
    }

    [Fact]
    public void An_absolute_path_is_taken_as_it_is()
    {
        using var folder = new TempFolder();
        var absolute = Path.Combine(folder.Path, "elsewhere.sqlite");

        Assert.Equal(absolute, DatabaseSettings.Resolve(absolute, Path.GetTempPath()));
    }

    // The server's host gives an empty base directory, which no path can be counted from.
    [Fact]
    public void Without_a_base_directory_the_servers_folder_is_where_its_program_is()
    {
        using var folder = new TempFolder();
        var program = Path.Combine(folder.Path, "server");

        Assert.Equal(folder.Path, DatabaseSettings.FindServerFolder(string.Empty, program, Path.GetTempPath()));
        Assert.Equal(folder.Path, DatabaseSettings.FindServerFolder(null, program, Path.GetTempPath()));
    }

    [Fact]
    public void Without_a_base_directory_or_a_program_path_it_is_the_folder_the_server_was_started_in()
    {
        using var folder = new TempFolder();

        Assert.Equal(folder.Path, DatabaseSettings.FindServerFolder(string.Empty, null, folder.Path));
    }

    [Fact]
    public void A_base_directory_that_is_whole_is_used()
    {
        using var folder = new TempFolder();

        Assert.Equal(folder.Path, DatabaseSettings.FindServerFolder(folder.Path, null, Path.GetTempPath()));
    }
}
