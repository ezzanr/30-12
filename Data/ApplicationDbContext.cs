using Microsoft.EntityFrameworkCore;
using Inventory_Management.Models;

namespace Inventory_Management.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Admin> Admins { get; set; } = null!;
        public DbSet<Employee> Employees { get; set; } = null!;
        public DbSet<Asset> Assets { get; set; } = null!;
        public DbSet<Assignment> Assignments { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Asset configuration
            modelBuilder.Entity<Asset>()
                .HasIndex(a => a.AssetTag)
                .IsUnique()
                .HasFilter("[AssetTag] IS NOT NULL");

            // Admin configuration
            modelBuilder.Entity<Admin>()
                .HasIndex(a => a.Username)
                .IsUnique();

            // Assignment configuration - Composite primary key
            modelBuilder.Entity<Assignment>()
                .HasKey(a => new { a.AssetID, a.EmployeeID });

            // Assignment - Asset relationship
            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Asset)
                .WithMany(a => a.Assignments)
                .HasForeignKey(a => a.AssetID)
                .OnDelete(DeleteBehavior.Cascade);

            // Assignment - Employee relationship
            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Employee)
                .WithMany(e => e.Assignments)
                .HasForeignKey(a => a.EmployeeID)
                .OnDelete(DeleteBehavior.Cascade);

            // Assignment - Admin relationship
            modelBuilder.Entity<Assignment>()
                .HasOne(a => a.Admin)
                .WithMany(ad => ad.Assignments)
                .HasForeignKey(a => a.AdminID)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}