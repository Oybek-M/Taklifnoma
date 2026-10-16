using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Taklifnoma.Application.Invitations;
using Taklifnoma.Domain.Entities;
using Taklifnoma.Infrastructure.Persistence;

namespace Taklifnoma.Infrastructure.Services;

public partial class SlugService : ISlugService
{
    public const string Alphabet = "23456789abcdefghjkmnpqrstuvwxyz";
    public const int RandomSlugLength = 8;
    private const int MaxRandomRetries = 20;

    [GeneratedRegex(@"^[a-z0-9](?:[a-z0-9-]{1,30}[a-z0-9])$")]
    private static partial Regex VanityRegex();

    private readonly AppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public SlugService(AppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<string> GenerateRandomSlugAsync(CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();

        for (var attempt = 0; attempt < MaxRandomRetries; attempt++)
        {
            var slug = RandomNumberGenerator.GetString(Alphabet, RandomSlugLength);

            var isReserved = await _dbContext.ReservedSlugs.AnyAsync(s => s.Slug == slug, cancellationToken);
            if (isReserved)
            {
                continue;
            }

            var isUsedInInvitations = await _dbContext.Invitations
                .IgnoreQueryFilters()
                .AnyAsync(i => i.Slug == slug && i.DeletedAt == null, cancellationToken);
            if (isUsedInInvitations)
            {
                continue;
            }

            var isQuarantined = await _dbContext.SlugHistory
                .AnyAsync(h => h.Slug == slug && h.ReservedUntil > now, cancellationToken);
            if (isQuarantined)
            {
                continue;
            }

            return slug;
        }

        throw new InvalidOperationException("Failed to generate a unique random slug after 20 attempts.");
    }

    public async Task<SlugValidationResult> ValidateVanitySlugAsync(
        string slug,
        Guid? currentInvitationId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return new SlugValidationResult(false, "SLUG_EMPTY", "Slug cannot be empty.", string.Empty);
        }

        var normalized = slug.Trim().ToLowerInvariant();

        if (normalized.Length < 3 || normalized.Length > 32 || normalized.Contains("--") || !VanityRegex().IsMatch(normalized))
        {
            return new SlugValidationResult(
                false,
                "SLUG_INVALID_FORMAT",
                "Vanity slug must be 3-32 characters consisting of lowercase letters, digits, and single hyphens without double hyphens.",
                normalized);
        }

        var isReserved = await _dbContext.ReservedSlugs.AnyAsync(s => s.Slug == normalized, cancellationToken);
        if (isReserved)
        {
            return new SlugValidationResult(
                false,
                "SLUG_RESERVED",
                "The requested slug is reserved by the system.",
                normalized);
        }

        var isUsed = await _dbContext.Invitations
            .IgnoreQueryFilters()
            .AnyAsync(i => i.Slug == normalized && i.DeletedAt == null && (currentInvitationId == null || i.Id != currentInvitationId), cancellationToken);
        if (isUsed)
        {
            return new SlugValidationResult(
                false,
                "SLUG_TAKEN",
                "The requested slug is already in use by another invitation.",
                normalized);
        }

        var now = _timeProvider.GetUtcNow();
        var isQuarantined = await _dbContext.SlugHistory
            .AnyAsync(h => h.Slug == normalized && h.ReservedUntil > now && (currentInvitationId == null || h.InvitationId != currentInvitationId), cancellationToken);
        if (isQuarantined)
        {
            return new SlugValidationResult(
                false,
                "SLUG_QUARANTINED",
                "The requested slug is in quarantine from a previously retired invitation.",
                normalized);
        }

        return new SlugValidationResult(true, null, null, normalized);
    }

    public async Task RetireSlugAsync(Guid invitationId, string oldSlug, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(oldSlug))
        {
            return;
        }

        var normalized = oldSlug.Trim().ToLowerInvariant();
        var now = _timeProvider.GetUtcNow();

        var entry = new SlugHistory
        {
            Id = Guid.CreateVersion7(),
            InvitationId = invitationId,
            Slug = normalized,
            RetiredAt = now,
            ReservedUntil = now.AddDays(90)
        };

        _dbContext.SlugHistory.Add(entry);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
