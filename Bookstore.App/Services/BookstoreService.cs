using Bookstore.Domain;
using Bookstore.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookstore.App.Services;

public class BookstoreService
{
    private readonly BookstoreDbContext _db;

    public BookstoreService(BookstoreDbContext db)
    {
        _db = db;
    }

    public async Task<Book> AddBookAsync(Book book)
    {
        _db.Books.Add(book);
        await _db.SaveChangesAsync();
        return book;
    }

    public async Task<bool> DeleteBookAsync(int bookId)
    {
        var book = await _db.Books.FindAsync(bookId);
        if (book is null) return false;

        _db.Books.Remove(book);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateBookAsync(Book updated)
    {
        var book = await _db.Books.FindAsync(updated.Id);
        if (book is null) return false;

        book.Title = updated.Title;
        book.AuthorFullName = updated.AuthorFullName;
        book.PublisherName = updated.PublisherName;
        book.PageCount = updated.PageCount;
        book.Genre = updated.Genre;
        book.PublicationYear = updated.PublicationYear;
        book.CostPrice = updated.CostPrice;
        book.SalePrice = updated.SalePrice;
        book.StockQuantity = updated.StockQuantity;
        book.PreviousBookId = updated.PreviousBookId;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<Book>> GetAllBooksAsync()
    {
        return await _db.Books.AsNoTracking().OrderBy(x => x.Title).ToListAsync();
    }

    public async Task<List<Book>> SearchBooksAsync(string? title, string? author, string? genre)
    {
        var query = _db.Books.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(title)) query = query.Where(x => x.Title.Contains(title));
        if (!string.IsNullOrWhiteSpace(author)) query = query.Where(x => x.AuthorFullName.Contains(author));
        if (!string.IsNullOrWhiteSpace(genre)) query = query.Where(x => x.Genre.Contains(genre));

        return await query.OrderBy(x => x.Title).ToListAsync();
    }

    public async Task<bool> SellBookAsync(int bookId, int quantity)
    {
        var book = await _db.Books.FirstOrDefaultAsync(x => x.Id == bookId);
        if (book is null || quantity <= 0 || book.StockQuantity < quantity) return false;

        var now = DateTime.UtcNow;
        var discount = await _db.BookPromotions
            .Where(bp => bp.BookId == bookId && bp.Promotion.StartsAt <= now && bp.Promotion.EndsAt >= now)
            .Select(bp => bp.Promotion.DiscountPercent)
            .DefaultIfEmpty(0m)
            .MaxAsync();

        var unitPrice = decimal.Round(Math.Max(0, book.SalePrice * (1 - discount / 100m)), 2);
        book.StockQuantity -= quantity;

        _db.Sales.Add(new Sale
        {
            BookId = book.Id,
            Quantity = quantity,
            UnitPrice = unitPrice,
            TotalPrice = decimal.Round(unitPrice * quantity, 2),
            SoldAt = now
        });

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> WriteOffBookAsync(int bookId, int quantity, string reason)
    {
        var book = await _db.Books.FirstOrDefaultAsync(x => x.Id == bookId);
        if (book is null || quantity <= 0 || book.StockQuantity < quantity) return false;

        book.StockQuantity -= quantity;
        _db.WriteOffs.Add(new WriteOff { BookId = book.Id, Quantity = quantity, Reason = reason, WrittenOffAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AddPromotionToBookAsync(int bookId, string promotionName, decimal discountPercent, DateTime startsAt, DateTime endsAt)
    {
        var bookExists = await _db.Books.AnyAsync(x => x.Id == bookId);
        if (!bookExists || discountPercent <= 0 || discountPercent > 100 || endsAt <= startsAt) return false;

        var promotion = new Promotion { Name = promotionName, DiscountPercent = discountPercent, StartsAt = startsAt, EndsAt = endsAt };
        _db.Promotions.Add(promotion);
        await _db.SaveChangesAsync();

        _db.BookPromotions.Add(new BookPromotion { BookId = bookId, PromotionId = promotion.Id });
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ReserveBookAsync(int bookId, string customerName, string? phone, int quantity, DateTime? expiresAt)
    {
        var book = await _db.Books.FirstOrDefaultAsync(x => x.Id == bookId);
        if (book is null || quantity <= 0 || book.StockQuantity < quantity) return false;

        var customer = await _db.Customers.FirstOrDefaultAsync(x => x.FullName == customerName);
        if (customer is null)
        {
            customer = new Customer { FullName = customerName, Phone = phone };
            _db.Customers.Add(customer);
            await _db.SaveChangesAsync();
        }

        book.StockQuantity -= quantity;
        _db.Reservations.Add(new Reservation
        {
            BookId = bookId,
            CustomerId = customer.Id,
            Quantity = quantity,
            ReservedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt
        });

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<Book>> GetNewArrivalsAsync(int take = 10)
    {
        return await _db.Books.AsNoTracking()
            .OrderByDescending(x => x.PublicationYear)
            .ThenByDescending(x => x.CreatedAt)
            .Take(take)
            .ToListAsync();
    }

    public async Task<List<(string Name, int Quantity)>> GetPopularBooksAsync(PeriodType period, int take = 10)
    {
        var fromDate = ResolveFromDate(period);
        var raw = await _db.Sales.AsNoTracking()
            .Where(x => x.SoldAt >= fromDate)
            .GroupBy(x => x.Book.Title)
            .Select(g => new { Name = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.Quantity)
            .Take(take)
            .ToListAsync();
        return raw.Select(x => (x.Name, x.Quantity)).ToList();
    }

    public async Task<List<(string Name, int Quantity)>> GetPopularAuthorsAsync(PeriodType period, int take = 10)
    {
        var fromDate = ResolveFromDate(period);
        var raw = await _db.Sales.AsNoTracking()
            .Where(x => x.SoldAt >= fromDate)
            .GroupBy(x => x.Book.AuthorFullName)
            .Select(g => new { Name = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.Quantity)
            .Take(take)
            .ToListAsync();
        return raw.Select(x => (x.Name, x.Quantity)).ToList();
    }

    public async Task<List<(string Name, int Quantity)>> GetPopularGenresAsync(PeriodType period, int take = 10)
    {
        var fromDate = ResolveFromDate(period);
        var raw = await _db.Sales.AsNoTracking()
            .Where(x => x.SoldAt >= fromDate)
            .GroupBy(x => x.Book.Genre)
            .Select(g => new { Name = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.Quantity)
            .Take(take)
            .ToListAsync();
        return raw.Select(x => (x.Name, x.Quantity)).ToList();
    }

    private static DateTime ResolveFromDate(PeriodType period)
    {
        var now = DateTime.UtcNow;
        return period switch
        {
            PeriodType.Day => now.AddDays(-1),
            PeriodType.Week => now.AddDays(-7),
            PeriodType.Month => now.AddMonths(-1),
            PeriodType.Year => now.AddYears(-1),
            _ => now.AddDays(-1)
        };
    }
}
