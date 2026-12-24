using TheApp.Database.Models;

namespace TheApp.Services;

public interface IJwtService
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(User user);
}