using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Taklifnoma.Application.Common;
using Taklifnoma.Application.Invitations;
using Taklifnoma.Application.Security;
using Taklifnoma.Application.Wishes;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;
using Taklifnoma.Infrastructure.Persistence;

namespace Taklifnoma.Infrastructure.Services;

public class WishesService : IWishesService
{
    private readonly AppDbContext _dbContext;
    private readonly IInvitationService _invitationService;
    private readonly IIpHasher _ipHasher;
    private readonly IAuditService _auditService;

    public WishesService(
        AppDbContext dbContext,
        IInvitationService invitationService,
        IIpHasher ipHasher,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _invitationService = invitationService;
        _ipHasher = ipHasher;
        _auditService = auditService;
    }

    public async Task<SubmitWishResult> SubmitPublicWishAsync(
        string slug,
        string? groupToken,
        SubmitWishRequest request,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        var resolved = await _invitationService.ResolvePublicDocAsync(slug, groupToken, cancellationToken);
        if (resolved is not ResolvePublicDocResult.Success s)
        {
            return new SubmitWishResult.NotFound("Invitation not found.");
        }

        var docNode = s.Doc;
        var wishesSection = (docNode["sections"] as JsonArray)?
            .FirstOrDefault(sec => sec?["type"]?.ToString() == "wishes");
        if (wishesSection == null)
        {
            return new SubmitWishResult.NotFound("Wishes section is not available on this invitation.");
        }

        if (!string.IsNullOrEmpty(request.Website))
        {
            return new SubmitWishResult.Honeypot(Guid.CreateVersion7(), "Pending");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (name.Length < 1 || name.Length > 100)
        {
            return new SubmitWishResult.ValidationFailed("WISH_NAME_INVALID", "Name must be between 1 and 100 characters.");
        }

        var message = (request.Message ?? string.Empty).Trim();
        if (message.Length < 1 || message.Length > 1000)
        {
            return new SubmitWishResult.ValidationFailed("WISH_MESSAGE_INVALID", "Message must be between 1 and 1000 characters.");
        }

        var moderation = wishesSection["props"]?["moderation"]?.ToString()?.ToLowerInvariant();
        var status = moderation == "pre" ? WishStatus.Pending : WishStatus.Approved;

        var ipHash = _ipHasher.Hash(clientIp ?? "127.0.0.1", s.Invitation.Id);

        var wish = new Wish
        {
            InvitationId = s.Invitation.Id,
            Name = name,
            Message = message,
            Status = status,
            IsPrivate = request.IsPrivate ?? false,
            IpHash = ipHash
        };

        _dbContext.Wishes.Add(wish);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new SubmitWishResult.Success(wish.Id, wish.Status.ToString());
    }

    public async Task<PublicWishesListResult> GetPublicWishesAsync(
        string slug,
        string? cursor,
        int? limit,
        CancellationToken cancellationToken = default)
    {
        var resolved = await _invitationService.ResolvePublicDocAsync(slug, null, cancellationToken);
        if (resolved is not ResolvePublicDocResult.Success s)
        {
            return new PublicWishesListResult.NotFound();
        }

        var docNode = s.Doc;
        var wishesSection = (docNode["sections"] as JsonArray)?
            .FirstOrDefault(sec => sec?["type"]?.ToString() == "wishes");
        if (wishesSection == null)
        {
            return new PublicWishesListResult.NotFound();
        }

        var pageSize = Math.Clamp(limit ?? 20, 1, 50);

        DateTimeOffset? cursorTime = null;
        Guid? cursorId = null;

        if (!string.IsNullOrWhiteSpace(cursor))
        {
            try
            {
                var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(cursor.Trim()));
                var parts = decoded.Split('|');
                if (parts.Length == 2 && long.TryParse(parts[0], out var ms) && Guid.TryParse(parts[1], out var id))
                {
                    cursorTime = DateTimeOffset.FromUnixTimeMilliseconds(ms);
                    cursorId = id;
                }
            }
            catch
            {
                // Invalid cursor format: ignored, query starts from beginning
            }
        }

        var query = _dbContext.Wishes
            .AsNoTracking()
            .Where(w => w.InvitationId == s.Invitation.Id
                        && w.Status == WishStatus.Approved
                        && !w.IsPrivate
                        && w.DeletedAt == null);

        if (cursorTime.HasValue && cursorId.HasValue)
        {
            query = query.Where(w => w.CreatedAt < cursorTime.Value ||
                                     (w.CreatedAt == cursorTime.Value && w.Id < cursorId.Value));
        }

        var rows = await query
            .OrderByDescending(w => w.CreatedAt)
            .ThenByDescending(w => w.Id)
            .Take(pageSize + 1)
            .Select(w => new PublicWishDto(w.Id, w.Name, w.Message, w.CreatedAt))
            .ToListAsync(cancellationToken);

        string? nextCursor = null;
        if (rows.Count > pageSize)
        {
            var last = rows[pageSize - 1];
            var rawCursor = $"{last.CreatedAt.ToUnixTimeMilliseconds()}|{last.Id}";
            nextCursor = Convert.ToBase64String(Encoding.UTF8.GetBytes(rawCursor));
            rows = rows.Take(pageSize).ToList();
        }

        return new PublicWishesListResult.Success(new PublicWishesListResponse(rows, nextCursor));
    }

    public async Task<IReadOnlyList<OwnerWishDto>?> GetOwnerWishesAsync(
        Guid invitationId,
        Guid userId,
        bool isAdmin,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var inv = await _dbContext.Invitations
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == invitationId && i.DeletedAt == null, cancellationToken);

        if (inv == null || (!isAdmin && inv.OwnerId != userId))
        {
            return null;
        }

        var query = _dbContext.Wishes
            .AsNoTracking()
            .Where(w => w.InvitationId == invitationId && w.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<WishStatus>(status.Trim(), true, out var statusFilter))
        {
            query = query.Where(w => w.Status == statusFilter);
        }

        var items = await query
            .OrderByDescending(w => w.CreatedAt)
            .Select(w => new OwnerWishDto(
                w.Id,
                w.Name,
                w.Message,
                w.Status.ToString(),
                w.IsPrivate,
                w.CreatedAt,
                w.UpdatedAt))
            .ToListAsync(cancellationToken);

        return items;
    }

    public async Task<OwnerWishDto?> UpdateWishStatusAsync(
        Guid invitationId,
        Guid wishId,
        Guid userId,
        bool isAdmin,
        string newStatus,
        CancellationToken cancellationToken = default)
    {
        var inv = await _dbContext.Invitations
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == invitationId && i.DeletedAt == null, cancellationToken);

        if (inv == null || (!isAdmin && inv.OwnerId != userId))
        {
            return null;
        }

        if (!Enum.TryParse<WishStatus>(newStatus.Trim(), true, out var targetStatus))
        {
            return null;
        }

        var wish = await _dbContext.Wishes
            .FirstOrDefaultAsync(w => w.Id == wishId && w.InvitationId == invitationId && w.DeletedAt == null, cancellationToken);

        if (wish == null)
        {
            return null;
        }

        var before = wish.Status.ToString();
        wish.Status = targetStatus;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            action: "wish.update_status",
            resourceType: "wish",
            resourceId: wishId.ToString(),
            outcome: "success",
            actorId: userId,
            data: JsonSerializer.Serialize(new { before, after = wish.Status.ToString() }),
            cancellationToken: cancellationToken);

        return new OwnerWishDto(
            wish.Id,
            wish.Name,
            wish.Message,
            wish.Status.ToString(),
            wish.IsPrivate,
            wish.CreatedAt,
            wish.UpdatedAt);
    }

    public async Task<bool?> DeleteOwnerWishAsync(
        Guid invitationId,
        Guid wishId,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var inv = await _dbContext.Invitations
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == invitationId && i.DeletedAt == null, cancellationToken);

        if (inv == null || (!isAdmin && inv.OwnerId != userId))
        {
            return null;
        }

        var wish = await _dbContext.Wishes
            .FirstOrDefaultAsync(w => w.Id == wishId && w.InvitationId == invitationId && w.DeletedAt == null, cancellationToken);

        if (wish == null)
        {
            return null;
        }

        _dbContext.Wishes.Remove(wish);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            action: "wish.delete",
            resourceType: "wish",
            resourceId: wishId.ToString(),
            outcome: "success",
            actorId: userId,
            cancellationToken: cancellationToken);

        return true;
    }
}
