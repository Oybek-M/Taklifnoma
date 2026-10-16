using Microsoft.AspNetCore.Identity;
using Taklifnoma.Domain;

namespace Taklifnoma.Infrastructure.Identity;

/// <summary>
/// Validates that a password contains at least one letter.
/// Combined with Identity's built-in RequireDigit = true, this satisfies the password policy:
/// minimum 10 characters, at least 1 letter and 1 digit, without requiring uppercase or special characters.
/// </summary>
public class RequireLetterPasswordValidator : IPasswordValidator<AppUser>
{
    public const string ErrorCode = "PasswordRequiresLetter";

    public Task<IdentityResult> ValidateAsync(UserManager<AppUser> manager, AppUser user, string? password)
    {
        if (string.IsNullOrEmpty(password) || !password.Any(char.IsLetter))
        {
            return Task.FromResult(IdentityResult.Failed(new IdentityError
            {
                Code = ErrorCode,
                Description = "Passwords must contain at least one letter."
            }));
        }

        return Task.FromResult(IdentityResult.Success);
    }
}
