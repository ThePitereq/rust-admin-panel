using RustAdminPanel.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace RustAdminPanel.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Player> Players => Set<Player>();
    public DbSet<PlayerEvent> PlayerEvents => Set<PlayerEvent>();
    public DbSet<InventorySnapshot> InventorySnapshots => Set<InventorySnapshot>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<Account> Accounts => Set<Account>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Player>(e =>
        {
            e.HasIndex(p => p.SteamId).IsUnique();
            e.Property(p => p.DisplayName).HasMaxLength(64).IsRequired();
        });
        b.Entity<PlayerEvent>(e =>
        {
            e.Property(x => x.Data).HasColumnType("jsonb");
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(32);
            e.HasOne(x => x.Player).WithMany(p => p.Events).HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.PlayerId, x.OccurredAt });
            e.HasIndex(x => x.OccurredAt);
            e.HasIndex(x => new { x.WipeId, x.OccurredAt }); 
        });
        b.Entity<InventorySnapshot>(e =>
        {
            e.HasOne(x => x.Player).WithMany(p => p.InventorySnapshots).HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.PlayerId, x.CapturedAt });
            e.HasIndex(x => new { x.PlayerId, x.WipeId, x.CapturedAt }); 
        });
        b.Entity<InventoryItem>(e =>
        {
            e.Property(x => x.ItemShortname).HasMaxLength(64).IsRequired();
            e.HasOne(x => x.Snapshot).WithMany(s => s.Items).HasForeignKey(x => x.SnapshotId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Account>(e =>
        {
            e.HasIndex(x => x.SteamId).IsUnique();
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(16);
        });
    }
}