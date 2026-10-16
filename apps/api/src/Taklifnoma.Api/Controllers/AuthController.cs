using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Taklifnoma.Api.Models;
using Taklifnoma.Application.Common;
using Taklifnoma.Domain;
using Taklifnoma.Infrastructure.Services;

namespace Taklifnoma.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    IAuditService auditService,
    IConfiguration configuration) : ControllerBase
{
    private const string WrongCredentialsMessage = "Invalid email or password.";
    private static readonly PasswordHasher<AppUser> DummyHasher = new();
    private static readonly AppUser DummyUser = new();
    private static readonly string DummyHash = DummyHasher.HashPassword(DummyUser, "DummyTimingBalancePass123!");

    [HttpPost("login")]
    [EnableRateLimiting("auth-login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = WrongCredentialsMessage
            });
        }

        var user = await userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            // Timing attack mitigation: run dummy verification so unknown emails take the same time
            DummyHasher.VerifyHashedPassword(DummyUser, DummyHash, request.Password);

            await auditService.RecordAsync(
                action: "auth.login.failure",
                resourceType: "user",
                resourceId: null,
                outcome: "failure",
                data: AuditService.CreateLoginAttemptData(request.Email),
                cancellationToken: cancellationToken);

            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = WrongCredentialsMessage
            });
        }

        if (user.Status == UserStatus.Banned)
        {
            // Timing attack mitigation: run dummy verification so banned accounts take the same time
            DummyHasher.VerifyHashedPassword(DummyUser, DummyHash, request.Password);

            await auditService.RecordAsync(
                action: "auth.login.failure",
                resourceType: "user",
                resourceId: user.Id.ToString(),
                outcome: "banned",
                data: AuditService.CreateLoginAttemptData(request.Email),
                cancellationToken: cancellationToken);

            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = WrongCredentialsMessage
            });
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            var lockoutEnd = await userManager.GetLockoutEndDateAsync(user);
            var retryAfter = lockoutEnd.HasValue
                ? Math.Max(1, (int)(lockoutEnd.Value - DateTimeOffset.UtcNow).TotalSeconds)
                : 900;
            Response.Headers.RetryAfter = retryAfter.ToString(CultureInfo.InvariantCulture);

            await auditService.RecordAsync(
                action: "auth.login.failure",
                resourceType: "user",
                resourceId: user.Id.ToString(),
                outcome: "locked",
                data: AuditService.CreateLoginAttemptData(request.Email),
                cancellationToken: cancellationToken);

            return StatusCode(StatusCodes.Status423Locked, new ProblemDetails
            {
                Status = StatusCodes.Status423Locked,
                Title = "Locked",
                Detail = "Account is locked out due to too many failed attempts. Please try again later."
            });
        }

        var signInResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            var lockoutEnd = await userManager.GetLockoutEndDateAsync(user);
            var retryAfter = lockoutEnd.HasValue
                ? Math.Max(1, (int)(lockoutEnd.Value - DateTimeOffset.UtcNow).TotalSeconds)
                : 900;
            Response.Headers.RetryAfter = retryAfter.ToString(CultureInfo.InvariantCulture);

            await auditService.RecordAsync(
                action: "auth.login.failure",
                resourceType: "user",
                resourceId: user.Id.ToString(),
                outcome: "locked",
                data: AuditService.CreateLoginAttemptData(request.Email),
                cancellationToken: cancellationToken);

            return StatusCode(StatusCodes.Status423Locked, new ProblemDetails
            {
                Status = StatusCodes.Status423Locked,
                Title = "Locked",
                Detail = "Account is locked out due to too many failed attempts. Please try again later."
            });
        }

        if (!signInResult.Succeeded)
        {
            await auditService.RecordAsync(
                action: "auth.login.failure",
                resourceType: "user",
                resourceId: user.Id.ToString(),
                outcome: "failure",
                data: AuditService.CreateLoginAttemptData(request.Email),
                cancellationToken: cancellationToken);

            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = WrongCredentialsMessage
            });
        }

        await signInManager.SignInAsync(user, isPersistent: request.Remember);
        user.LastLoginAt = DateTimeOffset.UtcNow;
        await userManager.UpdateAsync(user);

        await auditService.RecordAsync(
            action: "auth.login.success",
            resourceType: "user",
            resourceId: user.Id.ToString(),
            outcome: "success",
            actorId: user.Id,
            cancellationToken: cancellationToken);

        var roles = await userManager.GetRolesAsync(user);
        return Ok(new MeDto(user.Id, user.Email!, user.DisplayName, user.Locale, roles.ToArray()));
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        Guid? actorId = Guid.TryParse(userId, out var guid) ? guid : null;

        await signInManager.SignOutAsync();

        await auditService.RecordAsync(
            action: "auth.logout",
            resourceType: "user",
            resourceId: userId,
            outcome: "success",
            actorId: actorId,
            cancellationToken: cancellationToken);

        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = "User not found."
            });
        }

        var roles = await userManager.GetRolesAsync(user);
        return Ok(new MeDto(user.Id, user.Email!, user.DisplayName, user.Locale, roles.ToArray()));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = "User not found."
            });
        }

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = "Password change failed.",
                Extensions = { ["errors"] = result.Errors.Select(e => e.Description).ToArray() }
            });
        }

        await signInManager.RefreshSignInAsync(user);

        await auditService.RecordAsync(
            action: "auth.password.change",
            resourceType: "user",
            resourceId: user.Id.ToString(),
            outcome: "success",
            actorId: user.Id,
            cancellationToken: cancellationToken);

        return NoContent();
    }

    [HttpPost("signup")]
    [EnableRateLimiting("auth-signup")]
    public async Task<IActionResult> Signup([FromBody] SignupRequest request, CancellationToken cancellationToken)
    {
        var allowSignup = configuration.GetValue<bool>("Auth:AllowSignup");
        if (!allowSignup)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not Found",
                Detail = "Registration is currently invite-only."
            });
        }

        var user = new AppUser
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? request.Email : request.DisplayName.Trim(),
            Locale = string.IsNullOrWhiteSpace(request.Locale) ? AppUser.DefaultLocale : request.Locale.Trim(),
            EmailConfirmed = false,
            Status = UserStatus.Active
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = "Failed to create user.",
                Extensions = { ["errors"] = result.Errors.Select(e => e.Description).ToArray() }
            });
        }

        await userManager.AddToRoleAsync(user, AppRoles.User);
        await signInManager.SignInAsync(user, isPersistent: false);
        user.LastLoginAt = DateTimeOffset.UtcNow;
        await userManager.UpdateAsync(user);

        await auditService.RecordAsync(
            action: "auth.signup",
            resourceType: "user",
            resourceId: user.Id.ToString(),
            outcome: "success",
            actorId: user.Id,
            cancellationToken: cancellationToken);

        var roles = await userManager.GetRolesAsync(user);
        return Ok(new MeDto(user.Id, user.Email!, user.DisplayName, user.Locale, roles.ToArray()));
    }
}
