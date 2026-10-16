using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Taklifnoma.Application.Common;
using Taklifnoma.Domain.Entities;
using Taklifnoma.Infrastructure.Persistence;

namespace Taklifnoma.Infrastructure.Services;

public class AuditService(AppDbContext dbContext, IHttpContextAccessor httpContextAccessor) : IAuditService
{
    private const int MaxUserAgentLength = 500;

    public async Task RecordAsync(
        string action,
        string resourceType,
        string? resourceId,
        string outcome,
        Guid? actorId = null,
        string? data = null,
        CancellationToken cancellationToken = default)
    {
        var httpContext = httpContextAccessor.HttpContext;
        string? ip = null;
        string? userAgent = null;

        if (httpContext != null)
        {
            ip = httpContext.Connection.RemoteIpAddress?.ToString();
            var rawUserAgent = httpContext.Request.Headers.UserAgent.ToString();
            if (!string.IsNullOrEmpty(rawUserAgent))
            {
                userAgent = rawUserAgent.Length > MaxUserAgentLength
                    ? rawUserAgent[..MaxUserAgentLength]
                    : rawUserAgent;
            }

            if (actorId == null && httpContext.User.Identity?.IsAuthenticated == true)
            {
                var nameId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (Guid.TryParse(nameId, out var parsed))
                {
                    actorId = parsed;
                }
            }
        }

        var auditEvent = new AuditEvent
        {
            Action = action,
            ResourceType = resourceType,
            ResourceId = resourceId,
            Outcome = outcome,
            ActorId = actorId,
            Ip = ip,
            UserAgent = userAgent,
            Data = data
        };

        dbContext.AuditEvents.Add(auditEvent);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public static string HashEmail(string email)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static string CreateLoginAttemptData(string email)
    {
        return JsonSerializer.Serialize(new { emailHash = HashEmail(email) });
    }
}
