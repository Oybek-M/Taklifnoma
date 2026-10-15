namespace Taklifnoma.Domain.Common;

/// <summary>Entity that is hidden instead of removed. The context applies a global query filter on <see cref="DeletedAt"/>.</summary>
public interface ISoftDeletable
{
    DateTimeOffset? DeletedAt { get; set; }
}

/// <summary>Entity whose creation time is stamped by the persistence layer.</summary>
public interface IHasCreatedAt
{
    DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Entity whose last modification time is stamped by the persistence layer.</summary>
public interface IHasUpdatedAt
{
    DateTimeOffset UpdatedAt { get; set; }
}
