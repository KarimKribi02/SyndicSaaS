using Microsoft.EntityFrameworkCore;
using SyndicSaaS.Api.Models;

namespace SyndicSaaS.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Residence> Residences => Set<Residence>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Apartment> Apartments => Set<Apartment>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Residence>().Property(x => x.DefaultMonthlyFee).HasPrecision(18, 2);
        b.Entity<Payment>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<Expense>().Property(x => x.Amount).HasPrecision(18, 2);

        b.Entity<User>().HasIndex(x => x.Email).IsUnique();
        b.Entity<User>().HasOne(x => x.Residence).WithMany().HasForeignKey(x => x.ResidenceId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Apartment>().HasOne(x => x.Resident).WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<Payment>().HasIndex(x => new { x.ApartmentId, x.Month, x.Year }).IsUnique();
        b.Entity<Payment>().HasOne(x => x.Apartment).WithMany().HasForeignKey(x => x.ApartmentId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Ticket>().HasOne(x => x.Apartment).WithMany().HasForeignKey(x => x.ApartmentId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Apartment>().HasIndex(x => x.ResidenceId);
        b.Entity<Payment>().HasIndex(x => x.ResidenceId);
        b.Entity<Expense>().HasIndex(x => x.ResidenceId);
        b.Entity<Ticket>().HasIndex(x => x.ResidenceId);
    }
}

