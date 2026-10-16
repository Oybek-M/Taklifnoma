using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Taklifnoma.Application.Invitations;

namespace Taklifnoma.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/public/invitations")]
[EnableRateLimiting("public-invitations")]
public class PublicInvitationsController : ControllerBase
{
    private readonly IInvitationService _invitationService;

    public PublicInvitationsController(IInvitationService invitationService)
    {
        _invitationService = invitationService;
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> GetPublicInvitation(
        string slug,
        [FromQuery] string? g = null,
        CancellationToken cancellationToken = default)
    {
        var ifNoneMatch = Request.Headers.IfNoneMatch.ToString();

        var result = await _invitationService.GetPublicInvitationAsync(slug, g, ifNoneMatch, cancellationToken);

        return result switch
        {
            PublicInvitationResult.Success s => OkWithCache(s.Response, s.ETag),
            PublicInvitationResult.NotModified => StatusCode(StatusCodes.Status304NotModified),
            PublicInvitationResult.RedirectToNewSlug r => RedirectToNewSlug(r.NewSlug, g),
            PublicInvitationResult.Expired => StatusCode(StatusCodes.Status410Gone, new ProblemDetails
            {
                Status = StatusCodes.Status410Gone,
                Title = "Gone",
                Detail = "This invitation has expired."
            }),
            PublicInvitationResult.NotFound => NotFound(),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    private IActionResult OkWithCache<T>(T value, string eTag)
    {
        Response.Headers.ETag = eTag;
        Response.Headers.CacheControl = "public, max-age=60, stale-while-revalidate=600";
        return Ok(value);
    }

    private IActionResult RedirectToNewSlug(string newSlug, string? groupToken)
    {
        var path = $"/api/public/invitations/{newSlug}";
        if (!string.IsNullOrWhiteSpace(groupToken))
        {
            path += $"?g={Uri.EscapeDataString(groupToken)}";
        }

        return RedirectPermanent(path);
    }
}
