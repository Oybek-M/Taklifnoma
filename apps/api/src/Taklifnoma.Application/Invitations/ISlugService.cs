namespace Taklifnoma.Application.Invitations;

public interface ISlugService
{
    /// <summary>
    /// Generates a random 8-character slug from the allowed alphabet, retrying until it is unique and unreserved.
    /// </summary>
    Task<string> GenerateRandomSlugAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a vanity slug format, system reservations, and active or quarantined claims.
    /// </summary>
    Task<SlugValidationResult> ValidateVanitySlugAsync(string slug, Guid? currentInvitationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retires an old slug for an invitation, placing it in quarantine for 90 days.
    /// </summary>
    Task RetireSlugAsync(Guid invitationId, string oldSlug, CancellationToken cancellationToken = default);
}

public sealed record SlugValidationResult(bool IsValid, string? ErrorCode, string? ErrorMessage, string NormalizedSlug);
