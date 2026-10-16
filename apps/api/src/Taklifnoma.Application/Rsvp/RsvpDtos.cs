namespace Taklifnoma.Application.Rsvp;

public record RsvpSubmitResponse(Guid Id, string EditToken);

public record RsvpDto(
    Guid Id,
    string Name,
    string Attending,
    int PartySize,
    IReadOnlyList<string>? Parts,
    string? Phone,
    string? Note,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public record RsvpTotalsDto(int Yes, int No, int Maybe, int Guests);

public record RsvpListResponse(
    IReadOnlyList<RsvpDto> Items,
    RsvpTotalsDto Totals
);

public abstract record SubmitRsvpResult
{
    public sealed record Success(RsvpSubmitResponse Response) : SubmitRsvpResult;
    public sealed record Honeypot(RsvpSubmitResponse Response) : SubmitRsvpResult;
    public sealed record Closed(string Message) : SubmitRsvpResult;
    public sealed record ValidationFailed(string Code, string Message, IReadOnlyList<string>? Issues = null) : SubmitRsvpResult;
    public sealed record NotFound(string Message) : SubmitRsvpResult;
}

public abstract record UpdateRsvpResult
{
    public sealed record Success(Guid Id) : UpdateRsvpResult;
    public sealed record Honeypot(Guid Id) : UpdateRsvpResult;
    public sealed record Closed(string Message) : UpdateRsvpResult;
    public sealed record ValidationFailed(string Code, string Message, IReadOnlyList<string>? Issues = null) : UpdateRsvpResult;
    public sealed record NotFound() : UpdateRsvpResult;
}
