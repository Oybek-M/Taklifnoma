using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Taklifnoma.Application.Wishes;

namespace Taklifnoma.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/public/invitations/{slug}/wishes")]
[EnableRateLimiting("public-wishes")]
public class PublicWishesController : ControllerBase
{
    private readonly IWishesService _wishesService;

    public PublicWishesController(IWishesService wishesService)
    {
        _wishesService = wishesService;
    }

    [HttpPost]
    [Consumes("application/json")]
    public async Task<IActionResult> SubmitWish(
        string slug,
        [FromQuery] string? g,
        [FromBody] SubmitWishRequest request,
        CancellationToken cancellationToken)
    {
        var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _wishesService.SubmitPublicWishAsync(slug, g, request, clientIp, cancellationToken);

        return result switch
        {
            SubmitWishResult.Success s =>
                StatusCode(StatusCodes.Status201Created, new { id = s.Id, status = s.Status }),

            SubmitWishResult.Honeypot h =>
                StatusCode(StatusCodes.Status202Accepted, new { id = h.Id, status = h.Status }),

            SubmitWishResult.ValidationFailed v =>
                UnprocessableEntity(new ProblemDetails
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Unprocessable Entity",
                    Detail = v.Message,
                    Extensions = { ["code"] = v.Code }
                }),

            SubmitWishResult.NotFound n =>
                NotFound(new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Not Found",
                    Detail = n.Message
                }),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpGet]
    public async Task<IActionResult> GetPublicWishes(
        string slug,
        [FromQuery] string? cursor = null,
        [FromQuery] int? limit = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _wishesService.GetPublicWishesAsync(slug, cursor, limit, cancellationToken);

        return result switch
        {
            PublicWishesListResult.Success s => OkWithCache(s.Response),
            PublicWishesListResult.NotFound => NotFound(),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    private IActionResult OkWithCache<T>(T value)
    {
        Response.Headers.CacheControl = "public, max-age=30";
        return Ok(value);
    }
}
