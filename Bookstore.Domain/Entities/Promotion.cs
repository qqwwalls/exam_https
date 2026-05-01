using System.ComponentModel.DataAnnotations;

namespace Bookstore.Domain.Entities;

public class Promotion
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public decimal DiscountPercent { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }

    public ICollection<BookPromotion> BookPromotions { get; set; } = new List<BookPromotion>();
}
