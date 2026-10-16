using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taklifnoma.Application.Wishes;
using Taklifnoma.Domain;

namespace Taklifnoma.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/invitations/{id:guid}/wishes")]
public class InvitationWishesController : ControllerBase
{
    private readonly IWishesService _wishesService;

    public InvitationWishesController(IWishesService wishesService)
    {
        _wishesService = wishesService;
    }

    [HttpGet]
    public async Task<IActionResult> GetWishes(
        Guid id,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var (userId, isAdmin) = GetCallerInfo();
        var result = await _wishesService.GetOwnerWishesAsync(id, userId, isAdmin, status, cancellationToken);
        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPatch("{wishId:guid}")]
    public async Task<IActionResult> UpdateWishStatus(
        Guid id,
        Guid wishId,
        [FromBody] UpdateWishStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request?.Status))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = "Status is required."
            });
        }

        var normalizedStatus = request.Status.Trim();
        if (!string.Equals(normalizedStatus, "Approved", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(normalizedStatus, "Hidden", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = "Status must be Approved or Hidden."
            });
        }

        var (userId, isAdmin) = GetCallerInfo();
        var updated = await _wishesService.UpdateWishStatusAsync(id, wishId, userId, isAdmin, normalizedStatus, cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        return Ok(updated);
    }

    [HttpDelete("{wishId:guid}")]
    public async Task<IActionResult> DeleteWish(
        Guid id,
        Guid wishId,
        CancellationToken cancellationToken = default)
    {
        var (userId, isAdmin) = GetCallerInfo();
        var deleted = await _wishesService.DeleteOwnerWishAsync(id, wishId, userId, isAdmin, cancellationToken);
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
