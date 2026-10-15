using Taklifnoma.Domain.Common;

namespace Taklifnoma.Domain.Entities;

public class Invitation : ISoftDeletable, IHasCreatedAt, IHasUpdatedAt
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid OwnerId { get; set; }

    /// <summary>Public URL slug. Stored as citext, so comparisons are case-insensitive.</summary>
    public string Slug { get; set; } = string.Empty;

    public SlugKind SlugKind { get; set; } = SlugKind.Random;

    public string Title { get; set; } = string.Empty;

    /// <summary>Event kind, for example "wedding". Mirrors the document's kind field.</summary>
    public string Kind { get; set; } = string.Empty;

    public DateOnly? EventDate { get; set; }

    public InvitationStatus Status { get; set; } = InvitationStatus.Draft;

    /// <summary>The working copy of the invitation document, as JSON text (jsonb column).</summary>
    public string DraftDoc { get; set; } = "{}";

    public int DraftRevision { get; set; } = 1;

    public Guid? PublishedVersionId { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}
