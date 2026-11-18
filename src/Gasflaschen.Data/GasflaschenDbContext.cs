using Gasflaschen.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Gasflaschen.Data;

public sealed class GasflaschenDbContext(DbContextOptions<GasflaschenDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CylinderType> CylinderTypes => Set<CylinderType>();
    public DbSet<Movement> Movements => Set<Movement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(e =>
        {
            e.Property(c => c.Name).IsRequired().HasMaxLength(200).UseCollation("NOCASE");
            e.Property(c => c.CustomerNumber).HasMaxLength(50);
            e.Property(c => c.ContactPerson).HasMaxLength(200);
            e.Property(c => c.Phone).HasMaxLength(50);
            e.HasIndex(c => c.Name).IsUnique();
        });

        modelBuilder.Entity<CylinderType>(e =>
        {
            e.Property(t => t.Name).IsRequired().HasMaxLength(200).UseCollation("NOCASE");
            e.HasIndex(t => t.Name).IsUnique();
        });

        modelBuilder.Entity<Movement>(e =>
        {
            e.Property(m => m.Kind).HasConversion<int>();
            e.Property(m => m.Note).HasMaxLength(1000);
            e.Property(m => m.CancelReason).HasMaxLength(1000);

            // Kunden und Flaschenarten mit Bewegungen dürfen nicht gelöscht werden.
            e.HasOne<Customer>().WithMany().HasForeignKey(m => m.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CylinderType>().WithMany().HasForeignKey(m => m.CylinderTypeId).OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(m => new { m.CustomerId, m.CylinderTypeId, m.Date });
            e.ToTable(t => t.HasCheckConstraint("CK_Movement_Quantity", "\"Quantity\" > 0"));
        });
    }
}
