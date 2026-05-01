using Microsoft.EntityFrameworkCore;
using Bookstore.Domain.Entities;
using System.Security.Cryptography;
using System.Text;

namespace Bookstore.Domain;

public class BookstoreDbContext : DbContext
{
    public BookstoreDbContext(DbContextOptions<BookstoreDbContext> options) : base(options)
    {
    }

    public DbSet<Book> Books => Set<Book>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<WriteOff> WriteOffs => Set<WriteOff>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<BookPromotion> BookPromotions => Set<BookPromotion>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Book>(entity =>
        {
            entity.Property(x => x.CostPrice).HasPrecision(18, 2);
            entity.Property(x => x.SalePrice).HasPrecision(18, 2);

            entity.HasOne(x => x.PreviousBook)
                .WithMany(x => x.NextBooks)
                .HasForeignKey(x => x.PreviousBookId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Sale>(entity =>
        {
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.TotalPrice).HasPrecision(18, 2);
            entity.HasOne(x => x.Customer)
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Promotion>(entity =>
        {
            entity.Property(x => x.DiscountPercent).HasPrecision(5, 2);
        });

        modelBuilder.Entity<BookPromotion>()
            .HasKey(x => new { x.BookId, x.PromotionId });

        modelBuilder.Entity<AppUser>()
            .HasIndex(x => x.Login)
            .IsUnique();

        modelBuilder.Entity<AppUser>().HasData(new AppUser
        {
            Id = 1,
            Login = "admin",
            PasswordHash = ComputeSha256("admin123"),
            DisplayName = "Administrator"
        });

        base.OnModelCreating(modelBuilder);
    }

    private static string ComputeSha256(string value)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }
}
