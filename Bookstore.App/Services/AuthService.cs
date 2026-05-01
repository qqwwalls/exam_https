using Bookstore.Domain;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace Bookstore.App.Services;

public class AuthService
{
    private readonly BookstoreDbContext _db;

    public AuthService(BookstoreDbContext db)
    {
        _db = db;
    }

    public async Task<bool> LoginAsync(string login, string password)
    {
        var passwordHash = ComputeSha256(password);
        return await _db.AppUsers.AnyAsync(x => x.Login == login && x.PasswordHash == passwordHash);
    }

    private static string ComputeSha256(string value)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }
}
