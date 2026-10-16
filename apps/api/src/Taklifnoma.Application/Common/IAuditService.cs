namespace Taklifnoma.Application.Common;

public interface IAuditService
{
    Task RecordAsync(
        string action,
        string resourceType,
        string? resourceId,
        string outcome,
        Guid? actorId = null,
        string? data = null,
        CancellationToken cancellationToken = default);
}
