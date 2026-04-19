namespace TimeFlow.Api.Models;

public record LoginRequest(string Email, string Password);

public record RefreshRequest(string RefreshToken);

public record LoginResponse(
    string Token,
    string RefreshToken,
    DateTime ExpiresAt,
    string Email,
    string FullName,
    IList<string> Roles
);
