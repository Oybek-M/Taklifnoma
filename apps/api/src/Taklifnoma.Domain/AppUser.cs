using Microsoft.AspNetCore.Identity;
using Taklifnoma.Domain.Common;

namespace Taklifnoma.Domain;

public class AppUser : IdentityUser<Guid>, IHasCreatedAt
{
    public const int DisplayNameMaxLength = 100;
    public const string DefaultLocale = "uz-Latn";

    public AppUser()
    {
        Id = Guid.CreateVersion7();
    }

    public string DisplayName { get; set; } = string.Empty;

    public string Locale { get; set; } = DefaultLocale;

    public UserStatus Status { get; set; } = UserStatus.Active;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? LastLoginAt { get; set; }
}
