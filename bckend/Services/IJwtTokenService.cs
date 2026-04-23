using bckend.Models;

namespace bckend.Services;

public interface IJwtTokenService
{
    (string token, DateTime expiresAtUtc) Generate(AppUser user, string role);
}
