using System.Text.Json.Nodes;
using Taklifnoma.Application.Documents;
using Taklifnoma.Domain;

namespace Taklifnoma.Application.Invitations;

public sealed record CreateInvitationRequest(
    string? Title,
    string? Slug,
    JsonNode Doc);

public sealed record UpdateDraftRequest(
    JsonNode Doc);

public sealed record ChangeSlugRequest(
    string? Slug);

public sealed record PublishRequest(
    int ExpectedRevision);

public sealed record InvitationSummaryDto(
    Guid Id,
    string Slug,
    string Title,
    InvitationStatus Status,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? PublishedAt);

public sealed record InvitationDetailDto(
    Guid Id,
    string Slug,
    SlugKind SlugKind,
    string Title,
    InvitationStatus Status,
    JsonNode DraftDoc,
    int DraftRevision,
    Guid? PublishedVersionId,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt,
    string PublicUrl);

public sealed record UpdateDraftResponse(
    int DraftRevision,
    IReadOnlyList<Issue> Issues);

public sealed record DraftConflictResponse(
    JsonNode DraftDoc,
    int DraftRevision);

public sealed record PublishResponse(
    Guid VersionId,
    string PublicUrl);

public sealed record PublicInvitationResponse(
    string Slug,
    Guid VersionId,
    JsonNode Doc,
    PublicAudienceDto Audience,
    IReadOnlyDictionary<string, PublicAssetDto>? Assets = null);

public sealed record PublicAssetDto(
    string Url,
    string Mime);

public sealed record PublicAudienceDto(
    JsonNode? Greeting,
    int? MaxParty);

