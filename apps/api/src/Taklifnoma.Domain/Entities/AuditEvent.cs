using Taklifnoma.Domain.Common;

namespace Taklifnoma.Domain.Entities;

/// <summary>An append-only record of a security-relevant action. Never updated or deleted.</summary>
public class AuditEvent : IHasCreatedAt
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid? ActorId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string ResourceType { get; set; } = string.Empty;

    public string? ResourceId { get; set; }

    public string Outcome { get; set; } = string.Empty;

    public string? Ip { get; set; }

    public string? UserAgent { get; set; }

    /// <summary>Extra details, as JSON text (jsonb column).</summary>
    public string? Data { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
