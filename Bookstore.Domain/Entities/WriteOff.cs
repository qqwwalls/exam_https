using System.ComponentModel.DataAnnotations;

namespace Bookstore.Domain.Entities;

public class WriteOff
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public int Quantity { get; set; }

    [Required, MaxLength(300)]
    public string Reason { get; set; } = string.Empty;

    public DateTime WrittenOffAt { get; set; } = DateTime.UtcNow;
}
