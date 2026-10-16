using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taklifnoma.Application.Rsvp;
using Taklifnoma.Domain;

namespace Taklifnoma.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/invitations/{id:guid}")]
public class InvitationRsvpsController : ControllerBase
{
    private readonly IRsvpService _rsvpService;

    public InvitationRsvpsController(IRsvpService rsvpService)
    {
        _rsvpService = rsvpService;
    }

    [HttpGet("rsvps")]
    public async Task<IActionResult> GetRsvps(
        Guid id,
        [FromQuery] string? attending = null,
        [FromQuery] string? q = null,
        CancellationToken cancellationToken = default)
    {
        var (userId, isAdmin) = GetCallerInfo();
        var result = await _rsvpService.GetOwnerRsvpsAsync(id, userId, isAdmin, attending, q, cancellationToken);
        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpGet("rsvps.csv")]
    public async Task<IActionResult> ExportRsvpsCsv(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var (userId, isAdmin) = GetCallerInfo();
        var csvBytes = await _rsvpService.ExportOwnerRsvpsCsvAsync(id, userId, isAdmin, cancellationToken);
        if (csvBytes == null)
        {
            return NotFound();
        }

        return File(csvBytes, "text/csv; charset=utf-8", "rsvps.csv");
    }

    [HttpDelete("rsvps/{rsvpId:guid}")]
    public async Task<IActionResult> DeleteRsvp(
        Guid id,
        Guid rsvpId,
        CancellationToken cancellationToken = default)
    {
        var (userId, isAdmin) = GetCallerInfo();
        var deleted = await _rsvpService.DeleteOwnerRsvpAsync(id, rsvpId, userId, isAdmin, cancellationToken);
        if (deleted == null)
        {
            return NotFound();
        }

        return NoContent();
    }

    private (Guid UserId, bool IsAdmin) GetCallerInfo()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userId = Guid.TryParse(idStr, out var parsedId) ? parsedId : Guid.Empty;
        var isAdmin = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.SuperAdmin);
        return (userId, isAdmin);
    }
}
