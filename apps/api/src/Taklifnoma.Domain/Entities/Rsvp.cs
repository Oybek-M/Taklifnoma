using Taklifnoma.Domain.Common;

namespace Taklifnoma.Domain.Entities;

public class Rsvp : IHasCreatedAt, IHasUpdatedAt
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid InvitationId { get; set; }

    public Guid? GroupId { get; set; }

    public string Name { get; set; } = string.Empty;

    public RsvpAnswer Attending { get; set; }

    public int PartySize { get; set; } = 1;

    /// <summary>Per-part answers, as JSON text (jsonb column).</summary>
    public string? Parts { get; set; }

    public string? Phone { get; set; }

    public string? Note { get; set; }

    public string IpHash { get; set; } = string.Empty;

    public string? EditTokenHash { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
