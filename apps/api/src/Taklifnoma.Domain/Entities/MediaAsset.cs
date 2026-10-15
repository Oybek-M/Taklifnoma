using Taklifnoma.Domain.Common;

namespace Taklifnoma.Domain.Entities;

public class MediaAsset : ISoftDeletable, IHasCreatedAt
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid OwnerId { get; set; }

    public MediaKind Kind { get; set; }

    public string Mime { get; set; } = string.Empty;

    public long Bytes { get; set; }

    /// <summary>Lowercase hex SHA-256 of the stored file.</summary>
    public string Sha256 { get; set; } = string.Empty;

    public int? Width { get; set; }

    public int? Height { get; set; }

    public int? DurationMs { get; set; }

    public string StoragePath { get; set; } = string.Empty;

    public string? OriginalName { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}
