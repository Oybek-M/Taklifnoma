using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taklifnoma.Application.Invitations;
using Taklifnoma.Domain;

namespace Taklifnoma.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/invitations")]
public class InvitationsController : ControllerBase
{
    private readonly IInvitationService _invitationService;

    public InvitationsController(IInvitationService invitationService)
    {
        _invitationService = invitationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetInvitations([FromQuery] bool all = false, CancellationToken cancellationToken = default)
    {
        var (userId, isAdmin) = GetCallerInfo();
        var list = await _invitationService.GetInvitationsAsync(userId, isAdmin, all, cancellationToken);
        return Ok(list);
    }

    [HttpPost]
    public async Task<IActionResult> CreateInvitation([FromBody] CreateInvitationRequest request, CancellationToken cancellationToken)
    {
        var (userId, isAdmin) = GetCallerInfo();

        var result = await _invitationService.CreateInvitationAsync(request, userId, isAdmin, cancellationToken);

        return result switch
        {
            CreateInvitationResult.Success s =>
                CreatedAtAction(nameof(GetInvitation), new { id = s.Detail.Id }, s.Detail),

            CreateInvitationResult.Forbidden f =>
                Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden", detail: f.Message),

            CreateInvitationResult.ValidationFailed v =>
                UnprocessableEntity(new { issues = v.Issues }),

            CreateInvitationResult.SlugError e =>
                UnprocessableEntity(new ProblemDetails
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Unprocessable Entity",
                    Detail = e.Message,
                    Extensions = { ["code"] = e.Code }
                }),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetInvitation(Guid id, CancellationToken cancellationToken)
    {
        var (userId, isAdmin) = GetCallerInfo();

        var detail = await _invitationService.GetInvitationByIdAsync(id, userId, isAdmin, cancellationToken);
        if (detail == null)
        {
            return NotFound();
        }

        Response.Headers.ETag = $"\"{detail.DraftRevision}\"";
        return Ok(detail);
    }

    [HttpPut("{id:guid}/draft")]
    public async Task<IActionResult> UpdateDraft(
        Guid id,
        [FromBody] UpdateDraftRequest request,
        CancellationToken cancellationToken)
    {
        var (userId, isAdmin) = GetCallerInfo();

        var ifMatch = Request.Headers.IfMatch.ToString();
        if (string.IsNullOrWhiteSpace(ifMatch))
        {
            return StatusCode(StatusCodes.Status428PreconditionRequired, new ProblemDetails
            {
                Status = StatusCodes.Status428PreconditionRequired,
                Title = "Precondition Required",
                Detail = "If-Match header is required for draft updates."
            });
        }

        var cleanRevision = ifMatch.Trim().Trim('\"');
        if (!int.TryParse(cleanRevision, out var expectedRevision))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = "Invalid If-Match revision format."
            });
        }

        var result = await _invitationService.UpdateDraftAsync(id, request, expectedRevision, userId, isAdmin, cancellationToken);

        return result switch
        {
            UpdateDraftResult.Success s => OkWithETag(new UpdateDraftResponse(s.DraftRevision, s.Issues), s.DraftRevision),
            UpdateDraftResult.NotFound => NotFound(),
            UpdateDraftResult.Conflict c => Conflict(c.Current),
            UpdateDraftResult.ValidationFailed v => UnprocessableEntity(new { issues = v.Issues }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> ChangeSlug(
        Guid id,
        [FromBody] ChangeSlugRequest request,
        CancellationToken cancellationToken)
    {
        var (userId, isAdmin) = GetCallerInfo();

        var result = await _invitationService.ChangeSlugAsync(id, request, userId, isAdmin, cancellationToken);

        return result switch
        {
            ChangeSlugResult.Success s => Ok(s.Detail),
            ChangeSlugResult.NotFound => NotFound(),
            ChangeSlugResult.Forbidden f => Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden", detail: f.Message),
            ChangeSlugResult.SlugError e => UnprocessableEntity(new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "Unprocessable Entity",
                Detail = e.Message,
                Extensions = { ["code"] = e.Code }
            }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(
        Guid id,
        [FromBody] PublishRequest request,
        CancellationToken cancellationToken)
    {
        var (userId, isAdmin) = GetCallerInfo();

        var result = await _invitationService.PublishAsync(id, request, userId, isAdmin, cancellationToken);

        return result switch
        {
            PublishResult.Success s => Ok(new PublishResponse(s.VersionId, s.PublicUrl)),
            PublishResult.NotFound => NotFound(),
            PublishResult.Conflict c => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Detail = c.Message
            }),
            PublishResult.AssetMissing m => UnprocessableEntity(new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "Unprocessable Entity",
                Detail = m.Message,
                Extensions = { ["code"] = "DOC_ASSET_MISSING" }
            }),
            PublishResult.ValidationFailed v => UnprocessableEntity(new { issues = v.Issues }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpPost("{id:guid}/unpublish")]
    public async Task<IActionResult> Unpublish(Guid id, CancellationToken cancellationToken)
    {
        var (userId, isAdmin) = GetCallerInfo();

        var success = await _invitationService.UnpublishAsync(id, userId, isAdmin, cancellationToken);
        if (!success)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var (userId, isAdmin) = GetCallerInfo();

        var success = await _invitationService.DeleteAsync(id, userId, isAdmin, cancellationToken);
        if (!success)
        {
            return NotFound();
        }

        return NoContent();
    }

    private (Guid UserId, bool IsAdmin) GetCallerInfo()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub")?.Value;
        _ = Guid.TryParse(idStr, out var userId);
        var isAdmin = User.IsInRole(AppRoles.Admin) ||
                      User.IsInRole(AppRoles.SuperAdmin) ||
                      User.HasClaim(ClaimTypes.Role, AppRoles.Admin) ||
                      User.HasClaim(ClaimTypes.Role, AppRoles.SuperAdmin) ||
                      User.HasClaim("role", AppRoles.Admin) ||
                      User.HasClaim("role", AppRoles.SuperAdmin);
        return (userId, isAdmin);
    }

    private IActionResult OkWithETag<T>(T value, int revision)
    {
        Response.Headers.ETag = $"\"{revision}\"";
        return Ok(value);
    }
}
