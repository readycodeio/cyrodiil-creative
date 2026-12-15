using System.Text;
using Microsoft.EntityFrameworkCore;

namespace CyrodiilCreative.Data;

// The islands, their backups, bars and co-builders, what each stands without of the game's own world, the accounts (their last nicknames and what each did here in all),
// their piece lists, saved groups and guides seen in one SQLite file, as tables of snake_case names. The schema is the migrations' (Migrations/): a change of
// a row is a new migration, made with
//   dotnet ef migrations add <Name> --project src/CyrodiilCreative.Data --output-dir Migrations
// its files then turned to LF, as the repository's rules ask, and applied by the server's store as it opens the file.
public sealed class IslandsDb(DbContextOptions<IslandsDb> options) : DbContext(options)
{
    public DbSet<IslandRow> Islands => Set<IslandRow>();

    public DbSet<PieceRow> Pieces => Set<PieceRow>();

    public DbSet<FavouriteRow> Favourites => Set<FavouriteRow>();

    public DbSet<RecentRow> Recent => Set<RecentRow>();

    public DbSet<BackupRow> Backups => Set<BackupRow>();

    public DbSet<BackupPieceRow> BackupPieces => Set<BackupPieceRow>();

    public DbSet<SavedGroupRow> SavedGroups => Set<SavedGroupRow>();

    public DbSet<SavedGroupPieceRow> SavedGroupPieces => Set<SavedGroupPieceRow>();

    public DbSet<IslandBarRow> Bars => Set<IslandBarRow>();

    public DbSet<AccountRow> Accounts => Set<AccountRow>();

    public DbSet<IslandCoBuilderRow> CoBuilders => Set<IslandCoBuilderRow>();

    public DbSet<AccountGuideRow> Guides => Set<AccountGuideRow>();

    public DbSet<IslandClearedRow> Cleared => Set<IslandClearedRow>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<IslandRow>(island =>
        {
            island.ToTable("islands");
            island.HasIndex(row => row.Owner).IsUnique();
            island.Property(row => row.Weather).HasDefaultValue("");
            // An island made before grounds were stands on the plain slab.
            island.Property(row => row.Ground).HasDefaultValue("");
            // An island made before times of day were goes by the world's own time.
            island.Property(row => row.HourShift).HasDefaultValue(0f);
            // An island made before sizes were is as big as every island was.
            island.Property(row => row.Size).HasDefaultValue("");
            // An island made before locations were stands from scratch, on its slab over the sea.
            island.Property(row => row.Location).HasDefaultValue("");
            // An island made before access was is private, as a new one is.
            island.Property(row => row.Access).HasDefaultValue("private");
        });

        model.Entity<IslandBarRow>(bar =>
        {
            bar.ToTable("island_bars");
            bar.HasKey(nameof(IslandBarRow.IslandId), nameof(IslandBarRow.Account));
            bar.HasOne<IslandRow>().WithMany().HasForeignKey(row => row.IslandId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<IslandCoBuilderRow>(builder =>
        {
            builder.ToTable("island_builders");
            builder.HasKey(nameof(IslandCoBuilderRow.IslandId), nameof(IslandCoBuilderRow.Account));
            builder.HasOne<IslandRow>().WithMany().HasForeignKey(row => row.IslandId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<IslandClearedRow>(cleared =>
        {
            cleared.ToTable("island_cleared");
            cleared.HasKey(nameof(IslandClearedRow.IslandId), nameof(IslandClearedRow.Location), nameof(IslandClearedRow.RefId));
            cleared.HasOne<IslandRow>().WithMany().HasForeignKey(row => row.IslandId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<AccountRow>(account =>
        {
            account.ToTable("accounts");
            account.HasKey(row => row.Account);
        });

        model.Entity<PieceRow>(piece =>
        {
            piece.ToTable("pieces");
            // The store gives a piece its id (IslandStore.TakeNextPieceId), so the builder's game hears it at once.
            piece.Property(row => row.Id).ValueGeneratedNever();
            piece.HasOne<IslandRow>().WithMany().HasForeignKey(row => row.IslandId).OnDelete(DeleteBehavior.Cascade);
            piece.HasIndex(row => row.IslandId).HasDatabaseName("ix_pieces_island");
        });

        model.Entity<BackupRow>(backup =>
        {
            backup.ToTable("island_backups");
            backup.HasKey(nameof(BackupRow.IslandId), nameof(BackupRow.Slot));
            backup.HasOne<IslandRow>().WithMany().HasForeignKey(row => row.IslandId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<BackupPieceRow>(piece =>
        {
            piece.ToTable("island_backup_pieces");
            // A piece keeps its id in a backup: bringing the backup back stands it again as itself.
            piece.HasKey(nameof(BackupPieceRow.IslandId), nameof(BackupPieceRow.Slot), nameof(BackupPieceRow.Id));
            piece.HasOne<BackupRow>().WithMany().HasForeignKey(nameof(BackupPieceRow.IslandId), nameof(BackupPieceRow.Slot)).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<FavouriteRow>(favourite =>
        {
            favourite.ToTable("account_favourites");
            favourite.HasKey(nameof(FavouriteRow.Account), nameof(FavouriteRow.Position));
        });

        model.Entity<RecentRow>(recent =>
        {
            recent.ToTable("account_recent");
            recent.HasKey(nameof(RecentRow.Account), nameof(RecentRow.Position));
        });

        model.Entity<AccountGuideRow>(guide =>
        {
            guide.ToTable("account_guides");
            guide.HasKey(nameof(AccountGuideRow.Account), nameof(AccountGuideRow.Guide));
        });

        model.Entity<SavedGroupRow>(group =>
        {
            group.ToTable("saved_groups");
            // The store gives a group its id, so the builder's list shows it at once. AUTOINCREMENT all the same: SQLite
            // then keeps the highest id ever written (sqlite_sequence), so the store never gives a deleted group's id
            // again, after a restart either.
            group.Property(row => row.Id).UseAutoincrement();
            group.HasIndex(row => row.Account).HasDatabaseName("ix_saved_groups_account");
        });

        model.Entity<SavedGroupPieceRow>(piece =>
        {
            piece.ToTable("saved_group_pieces");
            piece.HasKey(nameof(SavedGroupPieceRow.GroupId), nameof(SavedGroupPieceRow.Position));
            piece.HasOne<SavedGroupRow>().WithMany().HasForeignKey(row => row.GroupId).OnDelete(DeleteBehavior.Cascade);
        });

        foreach (var entity in model.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
                property.SetColumnName(ToSnakeCase(property.Name));
        }
    }

    private static string ToSnakeCase(string name)
    {
        var snake = new StringBuilder(name.Length + 4);
        for (var index = 0; index < name.Length; index++)
        {
            if (index > 0 && char.IsUpper(name[index]))
                snake.Append('_');

            snake.Append(char.ToLowerInvariant(name[index]));
        }

        return snake.ToString();
    }
}
