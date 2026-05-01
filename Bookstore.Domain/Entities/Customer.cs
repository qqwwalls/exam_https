using System.ComponentModel.DataAnnotations;

namespace Bookstore.Domain.Entities;

public class Customer
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(40)]
    public string? Phone { get; set; }

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
