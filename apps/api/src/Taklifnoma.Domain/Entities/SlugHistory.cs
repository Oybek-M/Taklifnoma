namespace Taklifnoma.Domain.Entities;

/// <summary>A slug an invitation used to have. Kept for redirects and the quarantine period.</summary>
public class SlugHistory
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public string Slug { get; set; } = string.Empty;

    public Guid InvitationId { get; set; }

    public DateTimeOffset RetiredAt { get; set; }

    public DateTimeOffset ReservedUntil { get; set; }
}
