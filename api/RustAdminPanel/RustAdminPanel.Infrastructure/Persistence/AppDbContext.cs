using RustAdminPanel.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace RustAdminPanel.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Player> Players => Set<Player>();
    public DbSet<PlayerEvent> PlayerEvents => Set<PlayerEvent>();
    public DbSet<InventorySnapshot> InventorySnapshots => Set<InventorySnapshot>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<SkinInfo> SkinInfos => Set<SkinInfo>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<StatusSnapshot> StatusSnapshots => Set<StatusSnapshot>();
    public DbSet<Wipe> Wipes => Set<Wipe>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<MapMarker> MapMarkers => Set<MapMarker>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Player>(e =>
        {
            e.Property(x => x.AvatarHash).HasMaxLength(64);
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
        b.Entity<SkinInfo>(e =>
        {
            e.HasKey(x => x.SkinId);
            e.Property(x => x.SkinId).ValueGeneratedNever();
            e.Property(x => x.Title).HasMaxLength(256);
            e.Property(x => x.PreviewUrl).HasMaxLength(512);
        });
        b.Entity<Account>(e =>
        {
            e.HasIndex(x => x.SteamId).IsUnique();
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(16);
        });
        b.Entity<StatusSnapshot>(e =>
        {
            e.HasIndex(x => x.CapturedAt);
            e.HasIndex(x => new { x.WipeId, x.CapturedAt }); 
        });
        b.Entity<Wipe>(e =>
        {
            e.HasKey(x => x.WipeId);
            e.Property(x => x.WipeId).ValueGeneratedNever();
            e.Property(x => x.MapUrl).HasMaxLength(256);
        });
        b.Entity<ChatMessage>(e =>
        {
            e.HasIndex(x => new { x.WipeId, x.SentAt });
            e.HasIndex(x => x.SteamId);
            e.Property(x => x.Name).HasMaxLength(64);
            e.Property(x => x.Text).HasMaxLength(256);
        });
        b.Entity<MapMarker>(e =>
        {
            e.HasKey(x => new { x.Type, x.Key });
            e.HasIndex(x => x.WipeId);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.Key).HasMaxLength(64);
            e.Property(x => x.Label).HasMaxLength(64);
            e.Property(x => x.Details).HasColumnType("jsonb");
        });
    }
}