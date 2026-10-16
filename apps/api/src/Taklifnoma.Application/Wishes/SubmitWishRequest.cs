namespace Taklifnoma.Application.Wishes;

public record SubmitWishRequest(
    string? Name,
    string? Message,
    bool? IsPrivate = null,
    string? Website = null
);
