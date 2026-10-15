using Taklifnoma.Domain.Common;

namespace Taklifnoma.Domain.Entities;

public class Wish : ISoftDeletable, IHasCreatedAt, IHasUpdatedAt
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid InvitationId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public WishStatus Status { get; set; } = WishStatus.Pending;

    public bool IsPrivate { get; set; }

    public string IpHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}
