using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CyrodiilCreative.Data;

// For dotnet ef alone, which makes migrations from the model and needs no file of the server's.
public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<IslandsDb>
{
    public IslandsDb CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<IslandsDb>().UseSqlite("Data Source=design.sqlite").Options);
}
