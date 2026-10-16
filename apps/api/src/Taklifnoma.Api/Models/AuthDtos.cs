namespace Taklifnoma.Api.Models;

public record LoginRequest(string Email, string Password, bool Remember = false);

public record MeDto(Guid Id, string Email, string DisplayName, string Locale, IReadOnlyList<string> Roles);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public record SignupRequest(string Email, string Password, string? DisplayName = null, string? Locale = null);
