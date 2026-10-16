using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Taklifnoma.Application.Common;
using Taklifnoma.Application.Documents;
using Taklifnoma.Application.Invitations;
using Taklifnoma.Application.Media;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;
using Taklifnoma.Infrastructure.Persistence;

namespace Taklifnoma.Infrastructure.Services;

public class InvitationService : IInvitationService
{
    private readonly AppDbContext _dbContext;
    private readonly ISlugService _slugService;
    private readonly IAuditService _auditService;
    private readonly ValidateContext _validateContext;
    private readonly TimeProvider _timeProvider;
    private readonly string _publicBaseUrl;
    private readonly MediaOptions _mediaOptions;

    public InvitationService(
        AppDbContext dbContext,
        ISlugService slugService,
        IAuditService auditService,
        ValidateContext validateContext,
        TimeProvider timeProvider,
        IConfiguration configuration,
        IOptions<MediaOptions> mediaOptions)
    {
        _dbContext = dbContext;
        _slugService = slugService;
        _auditService = auditService;
        _validateContext = validateContext;
        _timeProvider = timeProvider;
        _publicBaseUrl = (configuration["Public:BaseUrl"] ?? "http://localhost:3000").TrimEnd('/');
        _mediaOptions = mediaOptions.Value;
    }

    public async Task<IReadOnlyList<InvitationSummaryDto>> GetInvitationsAsync(
        Guid userId,
        bool isAdmin,
        bool all,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Invitations.AsNoTracking().Where(i => i.DeletedAt == null);

        if (!isAdmin || !all)
        {
            query = query.Where(i => i.OwnerId == userId);
        }

        var list = await query
            .OrderByDescending(i => i.UpdatedAt)
            .Select(i => new InvitationSummaryDto(
                i.Id,
                i.Slug,
                i.Title,
                i.Status,
                i.UpdatedAt,
                i.PublishedVersionId == null ? null : _dbContext.InvitationVersions
                    .Where(v => v.Id == i.PublishedVersionId)
                    .Select(v => (DateTimeOffset?)v.CreatedAt)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return list;
    }

    public async Task<InvitationDetailDto?> GetInvitationByIdAsync(
        Guid id,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var inv = await _dbContext.Invitations
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == id && i.DeletedAt == null, cancellationToken);

        if (inv == null || (!isAdmin && inv.OwnerId != userId))
        {
            return null;
        }

        DateTimeOffset? publishedAt = null;
        if (inv.PublishedVersionId != null)
        {
            publishedAt = await _dbContext.InvitationVersions
                .Where(v => v.Id == inv.PublishedVersionId)
                .Select(v => (DateTimeOffset?)v.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var publicUrl = $"{_publicBaseUrl}/{inv.Slug}";
        var draftDoc = JsonNode.Parse(inv.DraftDoc)!;

        return new InvitationDetailDto(
            inv.Id,
            inv.Slug,
            inv.SlugKind,
            inv.Title,
            inv.Status,
            draftDoc,
            inv.DraftRevision,
            inv.PublishedVersionId,
            publishedAt,
            inv.UpdatedAt,
            publicUrl);
    }

    public async Task<CreateInvitationResult> CreateInvitationAsync(
        CreateInvitationRequest request,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var validation = DocumentValidator.Validate(request.Doc, _validateContext);
        if (!validation.Ok)
        {
            return new CreateInvitationResult.ValidationFailed(validation.Issues);
        }

        string slug;
        SlugKind slugKind;

        if (!string.IsNullOrWhiteSpace(request.Slug))
        {
            if (!isAdmin)
            {
                return new CreateInvitationResult.Forbidden("Only administrators can set custom slugs in this MVP.");
            }

            var vanityResult = await _slugService.ValidateVanitySlugAsync(request.Slug, currentInvitationId: null, cancellationToken);
            if (!vanityResult.IsValid)
            {
                return new CreateInvitationResult.SlugError(vanityResult.ErrorCode!, vanityResult.ErrorMessage!);
            }

            slug = vanityResult.NormalizedSlug;
            slugKind = SlugKind.Vanity;
        }
        else
        {
            slug = await _slugService.GenerateRandomSlugAsync(cancellationToken);
            slugKind = SlugKind.Random;
        }

        var title = DocumentMetadataExtractor.DeriveTitle(request.Doc, request.Title);
        var eventDate = DocumentMetadataExtractor.DeriveEventDate(request.Doc);
        var kind = DocumentMetadataExtractor.DeriveKind(request.Doc);

        var invitation = new Invitation
        {
            Id = Guid.CreateVersion7(),
            OwnerId = userId,
            Slug = slug,
            SlugKind = slugKind,
            Title = title,
            Kind = kind,
            EventDate = eventDate,
            Status = InvitationStatus.Draft,
            DraftDoc = request.Doc.ToJsonString(),
            DraftRevision = 1,
            PublishedVersionId = null,
            ExpiresAt = null,
        };

        _dbContext.Invitations.Add(invitation);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var publicUrl = $"{_publicBaseUrl}/{invitation.Slug}";
        var detail = new InvitationDetailDto(
            invitation.Id,
            invitation.Slug,
            invitation.SlugKind,
            invitation.Title,
            invitation.Status,
            request.Doc,
            invitation.DraftRevision,
            null,
            null,
            invitation.UpdatedAt,
            publicUrl);

        return new CreateInvitationResult.Success(detail);
    }

    public async Task<UpdateDraftResult> UpdateDraftAsync(
        Guid id,
        UpdateDraftRequest request,
        int expectedRevision,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var validation = DocumentValidator.Validate(request.Doc, _validateContext);
        if (!validation.Ok)
        {
            return new UpdateDraftResult.ValidationFailed(validation.Issues);
        }

        var now = _timeProvider.GetUtcNow();
        var docJson = request.Doc.ToJsonString();
        var derivedTitle = DocumentMetadataExtractor.DeriveTitle(request.Doc);
        var derivedEventDate = DocumentMetadataExtractor.DeriveEventDate(request.Doc);

        var query = _dbContext.Invitations.Where(i => i.Id == id && i.DeletedAt == null);
        if (!isAdmin)
        {
            query = query.Where(i => i.OwnerId == userId);
        }

        // Single SQL update for concurrency protection:
        // UPDATE invitations SET draft_doc = @doc, draft_revision = draft_revision + 1, ...
        // WHERE id = @id AND draft_revision = @expected
        var rows = await query
            .Where(i => i.DraftRevision == expectedRevision)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.DraftDoc, docJson)
                .SetProperty(i => i.DraftRevision, i => i.DraftRevision + 1)
                .SetProperty(i => i.Title, derivedTitle)
                .SetProperty(i => i.EventDate, derivedEventDate)
                .SetProperty(i => i.UpdatedAt, now), cancellationToken);

        if (rows == 0)
        {
            var current = await query
                .Select(i => new { i.DraftDoc, i.DraftRevision })
                .FirstOrDefaultAsync(cancellationToken);

            if (current == null)
            {
                return new UpdateDraftResult.NotFound();
            }

            return new UpdateDraftResult.Conflict(new DraftConflictResponse(
                JsonNode.Parse(current.DraftDoc)!,
                current.DraftRevision));
        }

        // Autosave versions management:
        // Insert an InvitationVersion(kind=Autosave) when the newest autosave is older than 5 minutes.
        var newestAutosave = await _dbContext.InvitationVersions
            .Where(v => v.InvitationId == id && v.Kind == VersionKind.Autosave)
            .OrderByDescending(v => v.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (newestAutosave == null || (now - newestAutosave.CreatedAt) > TimeSpan.FromMinutes(5))
        {
            var autosaveVersion = new InvitationVersion
            {
                Id = Guid.CreateVersion7(),
                InvitationId = id,
                Doc = docJson,
                SchemaVersion = 1,
                Kind = VersionKind.Autosave,
                CreatedBy = userId,
                CreatedAt = now
            };
            _dbContext.InvitationVersions.Add(autosaveVersion);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Prune older autosaves: keep only the 20 newest
            var autosavesToPrune = await _dbContext.InvitationVersions
                .Where(v => v.InvitationId == id && v.Kind == VersionKind.Autosave)
                .OrderByDescending(v => v.CreatedAt)
                .Skip(20)
                .ToListAsync(cancellationToken);

            if (autosavesToPrune.Count > 0)
            {
                _dbContext.InvitationVersions.RemoveRange(autosavesToPrune);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        return new UpdateDraftResult.Success(expectedRevision + 1, validation.Issues);
    }

    public async Task<ChangeSlugResult> ChangeSlugAsync(
        Guid id,
        ChangeSlugRequest request,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var inv = await _dbContext.Invitations
            .FirstOrDefaultAsync(i => i.Id == id && i.DeletedAt == null, cancellationToken);

        if (inv == null || (!isAdmin && inv.OwnerId != userId))
        {
            return new ChangeSlugResult.NotFound();
        }

        if (!isAdmin)
        {
            return new ChangeSlugResult.Forbidden("Only administrators can set custom slugs in this MVP.");
        }

        var check = await _slugService.ValidateVanitySlugAsync(request.Slug ?? string.Empty, id, cancellationToken);
        if (!check.IsValid)
        {
            return new ChangeSlugResult.SlugError(check.ErrorCode!, check.ErrorMessage!);
        }

        if (!string.Equals(inv.Slug, check.NormalizedSlug, StringComparison.OrdinalIgnoreCase))
        {
            await _slugService.RetireSlugAsync(id, inv.Slug, cancellationToken);

            inv.Slug = check.NormalizedSlug;
            inv.SlugKind = SlugKind.Vanity;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var detail = await GetInvitationByIdAsync(id, userId, isAdmin, cancellationToken);
        return new ChangeSlugResult.Success(detail!);
    }

    public async Task<PublishResult> PublishAsync(
        Guid id,
        PublishRequest request,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var inv = await _dbContext.Invitations
            .FirstOrDefaultAsync(i => i.Id == id && i.DeletedAt == null, cancellationToken);

        if (inv == null || (!isAdmin && inv.OwnerId != userId))
        {
            return new PublishResult.NotFound();
        }

        if (inv.DraftRevision != request.ExpectedRevision)
        {
            return new PublishResult.Conflict("Draft revision mismatch.");
        }

        var draftNode = JsonNode.Parse(inv.DraftDoc)!;
        var validation = DocumentValidator.Validate(draftNode, _validateContext);
        if (!validation.Ok)
        {
            return new PublishResult.ValidationFailed(validation.Issues);
        }

        // Validate uploaded audio asset if music.source == "upload"
        var musicNode = draftNode["music"];
        if (musicNode != null && string.Equals(musicNode["source"]?.ToString(), "upload", StringComparison.OrdinalIgnoreCase))
        {
            var assetIdStr = musicNode["assetId"]?.ToString();
            if (!Guid.TryParse(assetIdStr, out var assetId))
            {
                return new PublishResult.AssetMissing("Invalid or missing audio asset ID.");
            }

            var assetExists = await _dbContext.MediaAssets
                .AsNoTracking()
                .AnyAsync(m => m.Id == assetId && m.OwnerId == inv.OwnerId && m.DeletedAt == null, cancellationToken);

            if (!assetExists)
            {
                return new PublishResult.AssetMissing("The uploaded audio asset was not found or does not belong to the invitation owner.");
            }
        }

        var now = _timeProvider.GetUtcNow();
        var version = new InvitationVersion
        {
            Id = Guid.CreateVersion7(),
            InvitationId = id,
            Doc = inv.DraftDoc,
            SchemaVersion = 1,
            Kind = VersionKind.Publish,
            CreatedBy = userId,
            CreatedAt = now
        };

        _dbContext.InvitationVersions.Add(version);
        inv.PublishedVersionId = version.Id;
        inv.Status = InvitationStatus.Published;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            action: "invitation.publish",
            resourceType: "invitation",
            resourceId: id.ToString(),
            outcome: "success",
            actorId: userId,
            data: System.Text.Json.JsonSerializer.Serialize(new { versionId = version.Id, slug = inv.Slug }),
            cancellationToken: cancellationToken);

        var publicUrl = $"{_publicBaseUrl}/{inv.Slug}";
        return new PublishResult.Success(version.Id, publicUrl);
    }

    public async Task<bool> UnpublishAsync(
        Guid id,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var inv = await _dbContext.Invitations
            .FirstOrDefaultAsync(i => i.Id == id && i.DeletedAt == null, cancellationToken);

        if (inv == null || (!isAdmin && inv.OwnerId != userId))
        {
            return false;
        }

        inv.Status = InvitationStatus.Unpublished;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            action: "invitation.unpublish",
            resourceType: "invitation",
            resourceId: id.ToString(),
            outcome: "success",
            actorId: userId,
            cancellationToken: cancellationToken);

        return true;
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var inv = await _dbContext.Invitations
            .FirstOrDefaultAsync(i => i.Id == id && i.DeletedAt == null, cancellationToken);

        if (inv == null || (!isAdmin && inv.OwnerId != userId))
        {
            return false;
        }

        var now = _timeProvider.GetUtcNow();
        inv.DeletedAt = now;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _slugService.RetireSlugAsync(id, inv.Slug, cancellationToken);

        await _auditService.RecordAsync(
            action: "invitation.delete",
            resourceType: "invitation",
            resourceId: id.ToString(),
            outcome: "success",
            actorId: userId,
            cancellationToken: cancellationToken);

        return true;
    }

    public async Task<ResolvePublicDocResult> ResolvePublicDocAsync(
        string slug,
        string? groupToken,
        CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var normalizedSlug = slug.Trim().ToLowerInvariant();

        var inv = await _dbContext.Invitations
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Slug == normalizedSlug && i.DeletedAt == null, cancellationToken);

        if (inv == null)
        {
            var history = await _dbContext.SlugHistory
                .AsNoTracking()
                .Where(h => h.Slug == normalizedSlug && h.ReservedUntil > now)
                .OrderByDescending(h => h.RetiredAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (history != null)
            {
                var target = await _dbContext.Invitations
                    .AsNoTracking()
                    .FirstOrDefaultAsync(i => i.Id == history.InvitationId && i.DeletedAt == null, cancellationToken);

                if (target != null)
                {
                    return new ResolvePublicDocResult.RedirectToNewSlug(target.Slug);
                }
            }

            return new ResolvePublicDocResult.NotFound();
        }

        if (inv.Status != InvitationStatus.Published || inv.PublishedVersionId == null)
        {
            return new ResolvePublicDocResult.NotFound();
        }

        if (inv.ExpiresAt.HasValue && inv.ExpiresAt.Value < now)
        {
            return new ResolvePublicDocResult.Expired();
        }

        var version = await _dbContext.InvitationVersions
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == inv.PublishedVersionId.Value, cancellationToken);

        if (version == null)
        {
            return new ResolvePublicDocResult.NotFound();
        }

        InvitationGroup? group = null;
        if (!string.IsNullOrWhiteSpace(groupToken))
        {
            group = await _dbContext.InvitationGroups
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.InvitationId == inv.Id && g.Token == groupToken && g.DeletedAt == null, cancellationToken);
        }

        if (group == null)
        {
            group = await _dbContext.InvitationGroups
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.InvitationId == inv.Id && g.IsDefault && g.DeletedAt == null, cancellationToken);
        }

        var docNode = JsonNode.Parse(version.Doc)!;
        IReadOnlyCollection<string> allowedParts = group?.PartIds ??
            (docNode["event"]?["parts"] as JsonArray)?
                .Select(p => p?["id"]?.ToString())
                .OfType<string>()
                .ToList() ?? [];

        try
        {
            docNode = AudienceFilter.Apply(docNode, allowedParts);
        }
        catch (AudienceEmptyException)
        {
            return new ResolvePublicDocResult.NotFound();
        }

        return new ResolvePublicDocResult.Success(inv, version, docNode, group);
    }

    public async Task<PublicInvitationResult> GetPublicInvitationAsync(
        string slug,
        string? groupToken,
        string? ifNoneMatch,
        CancellationToken cancellationToken = default)
    {
        var resolved = await ResolvePublicDocAsync(slug, groupToken, cancellationToken);
        if (resolved is ResolvePublicDocResult.RedirectToNewSlug r)
        {
            return new PublicInvitationResult.RedirectToNewSlug(r.NewSlug);
        }

        if (resolved is ResolvePublicDocResult.Expired)
        {
            return new PublicInvitationResult.Expired();
        }

        if (resolved is not ResolvePublicDocResult.Success s)
        {
            return new PublicInvitationResult.NotFound();
        }

        var groupTag = s.Group != null ? s.Group.Token : "all";
        var eTag = $"\"{s.Version.Id}-{groupTag}\"";

        if (!string.IsNullOrWhiteSpace(ifNoneMatch))
        {
            var cleanReq = ifNoneMatch.Trim();
            if (string.Equals(cleanReq, eTag, StringComparison.Ordinal) ||
                string.Equals(cleanReq.Trim('\"'), $"{s.Version.Id}-{groupTag}", StringComparison.Ordinal))
            {
                return new PublicInvitationResult.NotModified();
            }
        }

        JsonNode? greetingNode = null;
        if (!string.IsNullOrEmpty(s.Group?.Greeting))
        {
            try
            {
                greetingNode = JsonNode.Parse(s.Group.Greeting);
            }
            catch
            {
                greetingNode = null;
            }
        }

        var audience = new PublicAudienceDto(greetingNode, s.Group?.MaxParty);

        Dictionary<string, PublicAssetDto>? assets = null;
        var music = s.Doc["music"];
        if (music != null && string.Equals(music["source"]?.ToString(), "upload", StringComparison.OrdinalIgnoreCase))
        {
            var assetIdStr = music["assetId"]?.ToString();
            if (Guid.TryParse(assetIdStr, out var assetId))
            {
                var asset = await _dbContext.MediaAssets
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.Id == assetId && m.OwnerId == s.Invitation.OwnerId && m.DeletedAt == null, cancellationToken);

                if (asset != null)
                {
                    var publicBaseUrl = _mediaOptions.PublicBaseUrl.TrimEnd('/');
                    assets = new Dictionary<string, PublicAssetDto>
                    {
                        [assetId.ToString()] = new PublicAssetDto(
                            $"{publicBaseUrl}/{asset.StoragePath}",
                            asset.Mime)
                    };
                }
            }
        }

        var response = new PublicInvitationResponse(
            s.Invitation.Slug,
            s.Version.Id,
            s.Doc,
            audience,
            assets ?? new Dictionary<string, PublicAssetDto>());

        return new PublicInvitationResult.Success(response, eTag);
    }
}
