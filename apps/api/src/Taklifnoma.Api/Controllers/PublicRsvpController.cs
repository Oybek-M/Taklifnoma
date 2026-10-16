using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Taklifnoma.Application.Rsvp;

namespace Taklifnoma.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/public")]
public class PublicRsvpController : ControllerBase
{
    private readonly IRsvpService _rsvpService;

    public PublicRsvpController(IRsvpService rsvpService)
    {
        _rsvpService = rsvpService;
    }

    [HttpPost("invitations/{slug}/rsvp")]
    [Consumes("application/json")]
    [EnableRateLimiting("public-rsvp")]
    public async Task<IActionResult> SubmitRsvp(
        string slug,
        [FromQuery] string? g,
        [FromBody] SubmitRsvpRequest request,
        CancellationToken cancellationToken)
    {
        var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _rsvpService.SubmitPublicRsvpAsync(slug, g, request, clientIp, cancellationToken);

        return result switch
        {
            SubmitRsvpResult.Success s =>
                StatusCode(StatusCodes.Status201Created, s.Response),

            SubmitRsvpResult.Honeypot h =>
                StatusCode(StatusCodes.Status202Accepted, h.Response),

            SubmitRsvpResult.Closed c =>
                StatusCode(StatusCodes.Status410Gone, new ProblemDetails
                {
                    Status = StatusCodes.Status410Gone,
                    Title = "Gone",
                    Detail = c.Message,
                    Extensions = { ["code"] = "RSVP_CLOSED" }
                }),

            SubmitRsvpResult.ValidationFailed v =>
                UnprocessableEntity(new ProblemDetails
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Unprocessable Entity",
                    Detail = v.Message,
                    Extensions = { ["code"] = v.Code }
                }),

            SubmitRsvpResult.NotFound n =>
                NotFound(new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Not Found",
                    Detail = n.Message
                }),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpPut("rsvp/{id:guid}")]
    [Consumes("application/json")]
    public async Task<IActionResult> UpdateRsvp(
        Guid id,
        [FromHeader(Name = "X-Rsvp-Token")] string? editToken,
        [FromBody] SubmitRsvpRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(editToken))
        {
            return NotFound();
        }

        var result = await _rsvpService.UpdatePublicRsvpAsync(id, editToken, request, cancellationToken);

        return result switch
        {
            UpdateRsvpResult.Success s =>
                Ok(new { id = s.Id }),

            UpdateRsvpResult.Honeypot h =>
                Ok(new { id = h.Id }),

            UpdateRsvpResult.Closed c =>
                StatusCode(StatusCodes.Status410Gone, new ProblemDetails
                {
                    Status = StatusCodes.Status410Gone,
                    Title = "Gone",
                    Detail = c.Message,
                    Extensions = { ["code"] = "RSVP_CLOSED" }
                }),

            UpdateRsvpResult.ValidationFailed v =>
                UnprocessableEntity(new ProblemDetails
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Unprocessable Entity",
                    Detail = v.Message,
                    Extensions = { ["code"] = v.Code }
                }),

            UpdateRsvpResult.NotFound =>
                NotFound(),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}
