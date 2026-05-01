using System.ComponentModel.DataAnnotations;

namespace Bookstore.Domain.Entities;

public class Book
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string AuthorFullName { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string PublisherName { get; set; } = string.Empty;

    [Range(1, 10000)]
    public int PageCount { get; set; }

    [Required, MaxLength(100)]
    public string Genre { get; set; } = string.Empty;

    [Range(1400, 3000)]
    public int PublicationYear { get; set; }

    public decimal CostPrice { get; set; }
    public decimal SalePrice { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    public int? PreviousBookId { get; set; }
    public Book? PreviousBook { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Book> NextBooks { get; set; } = new List<Book>();
    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
    public ICollection<WriteOff> WriteOffs { get; set; } = new List<WriteOff>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<BookPromotion> BookPromotions { get; set; } = new List<BookPromotion>();
}
