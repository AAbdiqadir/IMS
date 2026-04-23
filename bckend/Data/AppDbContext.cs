using bckend.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace bckend.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<ReorderRecord> ReorderRecords => Set<ReorderRecord>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<InventoryItem>(entity =>
        {
            entity.Property(i => i.Name).HasMaxLength(120);
            entity.Property(i => i.Category).HasMaxLength(80);
            entity.Property(i => i.Unit).HasMaxLength(20);
            entity.Property(i => i.SupplierName).HasMaxLength(120);
            entity.Property(i => i.StorageZone).HasMaxLength(80);
        });

        builder.Entity<InventoryTransaction>(entity =>
        {
            entity.HasOne(t => t.InventoryItem)
                .WithMany()
                .HasForeignKey(t => t.InventoryItemId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(t => t.PerformedByUser)
                .WithMany()
                .HasForeignKey(t => t.PerformedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ReorderRecord>(entity =>
        {
            entity.HasOne(r => r.InventoryItem)
                .WithMany()
                .HasForeignKey(r => r.InventoryItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
