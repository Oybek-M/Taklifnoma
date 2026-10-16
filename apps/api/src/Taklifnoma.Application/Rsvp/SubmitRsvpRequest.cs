namespace Taklifnoma.Application.Rsvp;

public record SubmitRsvpRequest(
    string? Name,
    string? Attending,
    int PartySize = 1,
    IReadOnlyList<string>? Parts = null,
    string? Phone = null,
    string? Note = null,
    string? Website = null
);
