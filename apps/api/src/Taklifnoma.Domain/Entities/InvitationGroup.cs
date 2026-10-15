using Taklifnoma.Domain.Common;

namespace Taklifnoma.Domain.Entities;

/// <summary>An audience group: a link token that shows only some parts of the event.</summary>
public class InvitationGroup : ISoftDeletable
{
    public const int TokenLength = 8;

    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid InvitationId { get; set; }

    public string Token { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public List<string> PartIds { get; set; } = [];

    /// <summary>Optional localized greeting, as JSON text (jsonb column).</summary>
    public string? Greeting { get; set; }

    public int? MaxParty { get; set; }

    public bool IsDefault { get; set; }

    public int Sort { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}
