namespace Taklifnoma.Application.Rsvp;

public interface IRsvpService
{
    Task<SubmitRsvpResult> SubmitPublicRsvpAsync(
        string slug,
        string? groupToken,
        SubmitRsvpRequest request,
        string? clientIp,
        CancellationToken cancellationToken = default);

    Task<UpdateRsvpResult> UpdatePublicRsvpAsync(
        Guid rsvpId,
        string? editToken,
        SubmitRsvpRequest request,
        CancellationToken cancellationToken = default);

    Task<RsvpListResponse?> GetOwnerRsvpsAsync(
        Guid invitationId,
        Guid userId,
        bool isAdmin,
        string? attending,
        string? q,
        CancellationToken cancellationToken = default);

    Task<byte[]?> ExportOwnerRsvpsCsvAsync(
        Guid invitationId,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<bool?> DeleteOwnerRsvpAsync(
        Guid invitationId,
        Guid rsvpId,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
