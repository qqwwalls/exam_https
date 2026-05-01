using System.ComponentModel.DataAnnotations;

namespace Bookstore.Domain.Entities;

public class AppUser
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Login { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string DisplayName { get; set; } = string.Empty;
}
