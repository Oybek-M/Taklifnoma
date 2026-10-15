using Taklifnoma.Domain.Common;

namespace Taklifnoma.Domain.Entities;

public class InvitationVersion : IHasCreatedAt
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid InvitationId { get; set; }

    /// <summary>The document snapshot, as JSON text (jsonb column).</summary>
    public string Doc { get; set; } = "{}";

    public int SchemaVersion { get; set; } = 1;

    public VersionKind Kind { get; set; }

    public Guid CreatedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
