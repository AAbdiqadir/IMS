namespace bckend.DTOs;

public record CreateUserRequest(string UserName, string FullName, string Email, string Role, string Password);

public record UpdateUserStatusRequest(bool IsActive);
