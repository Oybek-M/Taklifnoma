using System.Text.Json.Nodes;
using Taklifnoma.Application.Documents;
using Taklifnoma.Domain.Entities;

namespace Taklifnoma.Application.Invitations;

public interface IInvitationService
{
    Task<IReadOnlyList<InvitationSummaryDto>> GetInvitationsAsync(
        Guid userId,
        bool isAdmin,
        bool all,
        CancellationToken cancellationToken = default);

    Task<InvitationDetailDto?> GetInvitationByIdAsync(
        Guid id,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<CreateInvitationResult> CreateInvitationAsync(
        CreateInvitationRequest request,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<UpdateDraftResult> UpdateDraftAsync(
        Guid id,
        UpdateDraftRequest request,
        int expectedRevision,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ChangeSlugResult> ChangeSlugAsync(
        Guid id,
        ChangeSlugRequest request,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<PublishResult> PublishAsync(
        Guid id,
        PublishRequest request,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<bool> UnpublishAsync(
        Guid id,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid id,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<PublicInvitationResult> GetPublicInvitationAsync(
        string slug,
        string? groupToken,
        string? ifNoneMatch,
        CancellationToken cancellationToken = default);

    Task<ResolvePublicDocResult> ResolvePublicDocAsync(
        string slug,
        string? groupToken,
        CancellationToken cancellationToken = default);
}

public abstract record CreateInvitationResult
{
    public sealed record Success(InvitationDetailDto Detail) : CreateInvitationResult;
    public sealed record Forbidden(string Message) : CreateInvitationResult;
    public sealed record ValidationFailed(IReadOnlyList<Issue> Issues) : CreateInvitationResult;
    public sealed record SlugError(string Code, string Message) : CreateInvitationResult;
}

public abstract record UpdateDraftResult
{
    public sealed record Success(int DraftRevision, IReadOnlyList<Issue> Issues) : UpdateDraftResult;
    public sealed record NotFound : UpdateDraftResult;
    public sealed record Conflict(DraftConflictResponse Current) : UpdateDraftResult;
    public sealed record ValidationFailed(IReadOnlyList<Issue> Issues) : UpdateDraftResult;
}

public abstract record ChangeSlugResult
{
    public sealed record Success(InvitationDetailDto Detail) : ChangeSlugResult;
    public sealed record NotFound : ChangeSlugResult;
    public sealed record Forbidden(string Message) : ChangeSlugResult;
    public sealed record SlugError(string Code, string Message) : ChangeSlugResult;
}

public abstract record PublishResult
{
    public sealed record Success(Guid VersionId, string PublicUrl) : PublishResult;
    public sealed record NotFound : PublishResult;
    public sealed record Conflict(string Message) : PublishResult;
    public sealed record ValidationFailed(IReadOnlyList<Issue> Issues) : PublishResult;
    public sealed record AssetMissing(string Message) : PublishResult;
}

public abstract record PublicInvitationResult
{
    public sealed record Success(PublicInvitationResponse Response, string ETag) : PublicInvitationResult;
    public sealed record NotModified : PublicInvitationResult;
    public sealed record NotFound : PublicInvitationResult;
    public sealed record Expired : PublicInvitationResult;
    public sealed record RedirectToNewSlug(string NewSlug) : PublicInvitationResult;
}

public abstract record ResolvePublicDocResult
{
    public sealed record Success(Invitation Invitation, InvitationVersion Version, JsonNode Doc, InvitationGroup? Group) : ResolvePublicDocResult;
    public sealed record Expired : ResolvePublicDocResult;
    public sealed record RedirectToNewSlug(string NewSlug) : ResolvePublicDocResult;
    public sealed record NotFound : ResolvePublicDocResult;
}
