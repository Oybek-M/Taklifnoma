using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Taklifnoma.Application.Common;
using Taklifnoma.Application.Documents;
using Taklifnoma.Application.Invitations;
using Taklifnoma.Application.Rsvp;
using Taklifnoma.Application.Security;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;
using Taklifnoma.Infrastructure.Persistence;

namespace Taklifnoma.Infrastructure.Services;

public class RsvpService : IRsvpService
{
    private static readonly TimeZoneInfo TashkentTz = ResolveTashkentTimeZone();

    private readonly AppDbContext _dbContext;
    private readonly IInvitationService _invitationService;
    private readonly IIpHasher _ipHasher;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    public RsvpService(
        AppDbContext dbContext,
        IInvitationService invitationService,
        IIpHasher ipHasher,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _invitationService = invitationService;
        _ipHasher = ipHasher;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    public async Task<SubmitRsvpResult> SubmitPublicRsvpAsync(
        string slug,
        string? groupToken,
        SubmitRsvpRequest request,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        var resolved = await _invitationService.ResolvePublicDocAsync(slug, groupToken, cancellationToken);
        if (resolved is not ResolvePublicDocResult.Success s)
        {
            if (resolved is ResolvePublicDocResult.Expired)
            {
                return new SubmitRsvpResult.Closed("This invitation has expired.");
            }

            return new SubmitRsvpResult.NotFound("Invitation not found.");
        }

        var docNode = s.Doc;
        var rsvpSection = (docNode["sections"] as JsonArray)?
            .FirstOrDefault(sec => sec?["type"]?.ToString() == "rsvp");
        if (rsvpSection == null)
        {
            return new SubmitRsvpResult.NotFound("RSVP section is not available on this invitation.");
        }

        var rsvpConfig = docNode["event"]?["rsvp"];
        if (rsvpConfig?["enabled"]?.GetValue<bool>() == false)
        {
            return new SubmitRsvpResult.NotFound("RSVP is disabled for this event.");
        }

        if (!string.IsNullOrEmpty(request.Website))
        {
            var dummyBytes = RandomNumberGenerator.GetBytes(32);
            var dummyToken = Convert.ToBase64String(dummyBytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
            return new SubmitRsvpResult.Honeypot(new RsvpSubmitResponse(Guid.CreateVersion7(), dummyToken));
        }

        if (IsPastDeadline(rsvpConfig))
        {
            return new SubmitRsvpResult.Closed("RSVP deadline has passed.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (name.Length < 1 || name.Length > 100)
        {
            return new SubmitRsvpResult.ValidationFailed("RSVP_NAME_INVALID", "Name must be between 1 and 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.Attending) || !Enum.TryParse<RsvpAnswer>(request.Attending.Trim(), true, out var answer))
        {
            return new SubmitRsvpResult.ValidationFailed("RSVP_ATTENDING_INVALID", "Attending must be yes, no, or maybe.");
        }

        var sectionMaxParty = rsvpConfig?["maxParty"]?.GetValue<int>() ?? 10;
        var maxParty = s.Group?.MaxParty ?? sectionMaxParty;
        if (request.PartySize < 1 || request.PartySize > maxParty)
        {
            return new SubmitRsvpResult.ValidationFailed("RSVP_PARTY_TOO_LARGE", $"Party size must be between 1 and {maxParty}.");
        }

        var visibleParts = (docNode["event"]?["parts"] as JsonArray)?
            .Select(p => p?["id"]?.ToString())
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal) ?? [];

        if (request.Parts is { Count: > 0 } && request.Parts.Any(p => !visibleParts.Contains(p)))
        {
            return new SubmitRsvpResult.ValidationFailed("RSVP_PARTS_INVALID", "One or more selected parts are not valid for this audience.");
        }

        var askPhone = rsvpConfig?["askPhone"]?.GetValue<bool>() ?? false;
        var phone = askPhone && !string.IsNullOrWhiteSpace(request.Phone)
            ? request.Phone.Trim()
            : null;

        var note = !string.IsNullOrWhiteSpace(request.Note) ? request.Note.Trim() : null;
        if (note != null && note.Length > 1000)
        {
            return new SubmitRsvpResult.ValidationFailed("RSVP_NOTE_TOO_LONG", "Note cannot exceed 1000 characters.");
        }

        var tokenBytes = RandomNumberGenerator.GetBytes(32);
        var editToken = Convert.ToBase64String(tokenBytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        var editTokenHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(editToken)));

        var ipHash = _ipHasher.Hash(clientIp ?? "127.0.0.1", s.Invitation.Id);

        var rsvp = new Rsvp
        {
            InvitationId = s.Invitation.Id,
            GroupId = s.Group?.Id,
            Name = name,
            Attending = answer,
            PartySize = request.PartySize,
            Parts = request.Parts is { Count: > 0 } ? JsonSerializer.Serialize(request.Parts) : null,
            Phone = phone,
            Note = note,
            IpHash = ipHash,
            EditTokenHash = editTokenHash
        };

        _dbContext.Rsvps.Add(rsvp);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new SubmitRsvpResult.Success(new RsvpSubmitResponse(rsvp.Id, editToken));
    }

    public async Task<UpdateRsvpResult> UpdatePublicRsvpAsync(
        Guid rsvpId,
        string? editToken,
        SubmitRsvpRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(editToken))
        {
            return new UpdateRsvpResult.NotFound();
        }

        var tokenHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(editToken.Trim())));

        var rsvp = await _dbContext.Rsvps
            .FirstOrDefaultAsync(r => r.Id == rsvpId && r.EditTokenHash == tokenHash, cancellationToken);

        if (rsvp == null)
        {
            return new UpdateRsvpResult.NotFound();
        }

        var inv = await _dbContext.Invitations
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == rsvp.InvitationId && i.DeletedAt == null, cancellationToken);

        if (inv == null || inv.Status != InvitationStatus.Published || inv.PublishedVersionId == null)
        {
            return new UpdateRsvpResult.NotFound();
        }

        var version = await _dbContext.InvitationVersions
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == inv.PublishedVersionId.Value, cancellationToken);

        if (version == null)
        {
            return new UpdateRsvpResult.NotFound();
        }

        InvitationGroup? group = null;
        if (rsvp.GroupId.HasValue)
        {
            group = await _dbContext.InvitationGroups
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == rsvp.GroupId.Value && g.DeletedAt == null, cancellationToken);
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
            return new UpdateRsvpResult.NotFound();
        }

        var rsvpConfig = docNode["event"]?["rsvp"];
        if (IsPastDeadline(rsvpConfig))
        {
            return new UpdateRsvpResult.Closed("RSVP deadline has passed.");
        }

        if (!string.IsNullOrEmpty(request.Website))
        {
            return new UpdateRsvpResult.Honeypot(rsvp.Id);
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (name.Length < 1 || name.Length > 100)
        {
            return new UpdateRsvpResult.ValidationFailed("RSVP_NAME_INVALID", "Name must be between 1 and 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.Attending) || !Enum.TryParse<RsvpAnswer>(request.Attending.Trim(), true, out var answer))
        {
            return new UpdateRsvpResult.ValidationFailed("RSVP_ATTENDING_INVALID", "Attending must be yes, no, or maybe.");
        }

        var sectionMaxParty = rsvpConfig?["maxParty"]?.GetValue<int>() ?? 10;
        var maxParty = group?.MaxParty ?? sectionMaxParty;
        if (request.PartySize < 1 || request.PartySize > maxParty)
        {
            return new UpdateRsvpResult.ValidationFailed("RSVP_PARTY_TOO_LARGE", $"Party size must be between 1 and {maxParty}.");
        }

        var visibleParts = (docNode["event"]?["parts"] as JsonArray)?
            .Select(p => p?["id"]?.ToString())
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal) ?? [];

        if (request.Parts is { Count: > 0 } && request.Parts.Any(p => !visibleParts.Contains(p)))
        {
            return new UpdateRsvpResult.ValidationFailed("RSVP_PARTS_INVALID", "One or more selected parts are not valid for this audience.");
        }

        var askPhone = rsvpConfig?["askPhone"]?.GetValue<bool>() ?? false;
        var phone = askPhone && !string.IsNullOrWhiteSpace(request.Phone)
            ? request.Phone.Trim()
            : null;

        var note = !string.IsNullOrWhiteSpace(request.Note) ? request.Note.Trim() : null;
        if (note != null && note.Length > 1000)
        {
            return new UpdateRsvpResult.ValidationFailed("RSVP_NOTE_TOO_LONG", "Note cannot exceed 1000 characters.");
        }

        rsvp.Name = name;
        rsvp.Attending = answer;
        rsvp.PartySize = request.PartySize;
        rsvp.Parts = request.Parts is { Count: > 0 } ? JsonSerializer.Serialize(request.Parts) : null;
        rsvp.Phone = phone;
        rsvp.Note = note;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateRsvpResult.Success(rsvp.Id);
    }

    public async Task<RsvpListResponse?> GetOwnerRsvpsAsync(
        Guid invitationId,
        Guid userId,
        bool isAdmin,
        string? attending,
        string? q,
        CancellationToken cancellationToken = default)
    {
        var inv = await _dbContext.Invitations
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == invitationId && i.DeletedAt == null, cancellationToken);

        if (inv == null || (!isAdmin && inv.OwnerId != userId))
        {
            return null;
        }

        var all = await _dbContext.Rsvps
            .AsNoTracking()
            .Where(r => r.InvitationId == invitationId)
            .ToListAsync(cancellationToken);

        var yes = all.Count(r => r.Attending == RsvpAnswer.Yes);
        var no = all.Count(r => r.Attending == RsvpAnswer.No);
        var maybe = all.Count(r => r.Attending == RsvpAnswer.Maybe);
        var guests = all.Where(r => r.Attending == RsvpAnswer.Yes).Sum(r => r.PartySize);
        var totals = new RsvpTotalsDto(yes, no, maybe, guests);

        IEnumerable<Rsvp> filtered = all;
        if (!string.IsNullOrWhiteSpace(attending) && Enum.TryParse<RsvpAnswer>(attending.Trim(), true, out var answerFilter))
        {
            filtered = filtered.Where(r => r.Attending == answerFilter);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var query = q.Trim().ToLowerInvariant();
            filtered = filtered.Where(r =>
                r.Name.ToLowerInvariant().Contains(query) ||
                (r.Phone != null && r.Phone.ToLowerInvariant().Contains(query)) ||
                (r.Note != null && r.Note.ToLowerInvariant().Contains(query)));
        }

        var items = filtered
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new RsvpDto(
                r.Id,
                r.Name,
                r.Attending.ToString().ToLowerInvariant(),
                r.PartySize,
                string.IsNullOrEmpty(r.Parts) ? null : JsonSerializer.Deserialize<IReadOnlyList<string>>(r.Parts),
                r.Phone,
                r.Note,
                r.CreatedAt,
                r.UpdatedAt))
            .ToList();

        return new RsvpListResponse(items, totals);
    }

    public async Task<byte[]?> ExportOwnerRsvpsCsvAsync(
        Guid invitationId,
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

        var rsvps = await _dbContext.Rsvps
            .AsNoTracking()
            .Where(r => r.InvitationId == invitationId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("name;attending;partySize;parts;phone;note;createdAt");

        foreach (var r in rsvps)
        {
            var partsStr = "";
            if (!string.IsNullOrEmpty(r.Parts))
            {
                try
                {
                    var list = JsonSerializer.Deserialize<List<string>>(r.Parts);
                    if (list != null) partsStr = string.Join(", ", list);
                }
                catch
                {
                    partsStr = r.Parts;
                }
            }

            var tashkentTime = TimeZoneInfo.ConvertTime(r.CreatedAt, TashkentTz);
            var createdAtStr = tashkentTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

            sb.Append(EscapeCsv(r.Name)).Append(';')
              .Append(EscapeCsv(r.Attending.ToString().ToLowerInvariant())).Append(';')
              .Append(r.PartySize).Append(';')
              .Append(EscapeCsv(partsStr)).Append(';')
              .Append(EscapeCsv(r.Phone ?? "")).Append(';')
              .Append(EscapeCsv(r.Note ?? "")).Append(';')
              .Append(EscapeCsv(createdAtStr))
              .AppendLine();
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var csvBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var result = new byte[preamble.Length + csvBytes.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(csvBytes, 0, result, preamble.Length, csvBytes.Length);

        return result;
    }

    public async Task<bool?> DeleteOwnerRsvpAsync(
        Guid invitationId,
        Guid rsvpId,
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

        var rsvp = await _dbContext.Rsvps
            .FirstOrDefaultAsync(r => r.Id == rsvpId && r.InvitationId == invitationId, cancellationToken);

        if (rsvp == null)
        {
            return null;
        }

        _dbContext.Rsvps.Remove(rsvp);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            action: "rsvp.delete",
            resourceType: "rsvp",
            resourceId: rsvpId.ToString(),
            outcome: "success",
            actorId: userId,
            cancellationToken: cancellationToken);

        return true;
    }

    private bool IsPastDeadline(JsonNode? rsvpConfig)
    {
        var deadlineStr = rsvpConfig?["deadline"]?.ToString();
        if (string.IsNullOrWhiteSpace(deadlineStr) || !DateOnly.TryParse(deadlineStr, out var deadlineDate))
        {
            return false;
        }

        var nextDayLocal = deadlineDate.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var offset = TashkentTz.GetUtcOffset(nextDayLocal);
        var cutoffUtc = new DateTimeOffset(nextDayLocal, offset).ToUniversalTime();

        return _timeProvider.GetUtcNow() >= cutoffUtc;
    }

    private static readonly Regex PhoneNumberRegex = new(@"^\+\d{7,15}$", RegexOptions.Compiled);

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var sanitized = value;
        var firstChar = sanitized[0];
        var isFormulaChar = firstChar is '=' or '+' or '-' or '@' or '\t' or '\r';

        if (isFormulaChar)
        {
            if (firstChar == '+' && PhoneNumberRegex.IsMatch(sanitized))
            {
                // Phone numbers starting with '+' matching ^\+\d{7,15}$ are preserved unescaped per OWASP / T-024 spec
            }
            else
            {
                sanitized = "'" + sanitized;
            }
        }

        if (sanitized.Contains(';') || sanitized.Contains('\"') || sanitized.Contains('\n') || sanitized.Contains('\r') || sanitized.Contains('\t'))
        {
            return "\"" + sanitized.Replace("\"", "\"\"") + "\"";
        }

        return sanitized;
    }

    private static TimeZoneInfo ResolveTashkentTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Tashkent");
        }
        catch
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Central Asia Standard Time");
            }
            catch
            {
                return TimeZoneInfo.CreateCustomTimeZone(
                    "Asia/Tashkent",
                    TimeSpan.FromHours(5),
                    "Tashkent Standard Time",
                    "Tashkent Standard Time");
            }
        }
    }
}
