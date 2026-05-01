using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Bookstore.Domain;

public class BookstoreDbContextFactory : IDesignTimeDbContextFactory<BookstoreDbContext>
{
    public BookstoreDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<BookstoreDbContext>();
        var connectionString = "Server=localhost,1433;Database=BookstoreDb;User Id=sa;Password=StrongPassword123!;Encrypt=True;TrustServerCertificate=True;Connection Timeout=30;";
        optionsBuilder.UseSqlServer(connectionString);
        return new BookstoreDbContext(optionsBuilder.Options);
    }
}
