namespace Taklifnoma.Application.Wishes;

public record PublicWishDto(
    Guid Id,
    string Name,
    string Message,
    DateTimeOffset CreatedAt
);

public record PublicWishesListResponse(
    IReadOnlyList<PublicWishDto> Items,
    string? NextCursor
);

public abstract record PublicWishesListResult
{
    public sealed record Success(PublicWishesListResponse Response) : PublicWishesListResult;
    public sealed record NotFound() : PublicWishesListResult;
}

public abstract record SubmitWishResult
{
    public sealed record Success(Guid Id, string Status) : SubmitWishResult;
    public sealed record Honeypot(Guid Id, string Status) : SubmitWishResult;
    public sealed record ValidationFailed(string Code, string Message, IReadOnlyList<string>? Issues = null) : SubmitWishResult;
    public sealed record NotFound(string Message) : SubmitWishResult;
}

public record OwnerWishDto(
    Guid Id,
    string Name,
    string Message,
    string Status,
    bool IsPrivate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public record UpdateWishStatusRequest(string Status);
