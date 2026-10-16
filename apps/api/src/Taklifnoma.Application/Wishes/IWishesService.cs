namespace Taklifnoma.Application.Wishes;

public interface IWishesService
{
    Task<SubmitWishResult> SubmitPublicWishAsync(
        string slug,
        string? groupToken,
        SubmitWishRequest request,
        string? clientIp,
        CancellationToken cancellationToken = default);

    Task<PublicWishesListResult> GetPublicWishesAsync(
        string slug,
        string? cursor,
        int? limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OwnerWishDto>?> GetOwnerWishesAsync(
        Guid invitationId,
        Guid userId,
        bool isAdmin,
        string? status,
        CancellationToken cancellationToken = default);

    Task<OwnerWishDto?> UpdateWishStatusAsync(
        Guid invitationId,
        Guid wishId,
        Guid userId,
        bool isAdmin,
        string newStatus,
        CancellationToken cancellationToken = default);

    Task<bool?> DeleteOwnerWishAsync(
        Guid invitationId,
        Guid wishId,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
