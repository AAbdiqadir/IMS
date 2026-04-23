namespace bckend.DTOs;

public record LoginRequest(string UserName, string Password);

public record LoginResponse(string Token, string UserName, string FullName, string Role, DateTime ExpiresAtUtc);
