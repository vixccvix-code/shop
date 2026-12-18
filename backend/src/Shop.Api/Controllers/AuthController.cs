using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Shop.Application.Auth;
using Shop.Application.Auth.Login;
using Shop.Application.Auth.Logout;
using Shop.Application.Auth.Refresh;
using Shop.Application.Auth.Password;
using Shop.Application.Auth.Register;
using Shop.Infrastructure.Identity;

namespace Shop.Api.Controllers;

/// <summary>08-api-contract.md: /auth/login, /auth/refresh, /auth/logout.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
public sealed class AuthController(ISender sender, IOptions<JwtOptions> jwtOptions) : ControllerBase
{
    private const string RefreshCookieName = "shop_refresh";

    private readonly JwtOptions _jwt = jwtOptions.Value;

    public sealed record LoginRequest(string Email, string Password);

    /// <summary>The body /auth/login and /auth/refresh answer with. Declared so the generated client has a response shape.</summary>
    public sealed record AuthUser(string Id, string Email, IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions);

    public sealed record AuthSession(
        string AccessToken,
        DateTimeOffset AccessTokenExpiresAt,
        AuthUser User);

    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AuthSession>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken);

        if (result is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid email or password.",
                extensions: new Dictionary<string, object?> { ["code"] = "auth.invalid_credentials" });
        }

        SetRefreshCookie(result);
        return Ok(Body(result));
    }

    public sealed record RegisterRequest(string Name, string Email, string Password);

    /// <summary>08's POST /auth/register: a customer account, signed in on the way out.</summary>
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType<AuthSession>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RegisterCommand(request.Name, request.Email, request.Password), cancellationToken);

        if (result is null)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The account could not be created.",
                extensions: new Dictionary<string, object?> { ["code"] = "auth.register_failed" });
        }

        SetRefreshCookie(result);
        return Ok(Body(result));
    }

    public sealed record ForgotPasswordRequest(string Email);

    /// <summary>08's /auth/forgot-password: always the same answer, whatever the email.</summary>
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ForgotPasswordCommand(request.Email), cancellationToken);

        return Accepted();
    }

    public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword);

    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var reset = await sender.Send(new ResetPasswordCommand(request.Email, request.Token, request.NewPassword), cancellationToken);

        return reset
            ? NoContent()
            : Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "That reset link is not valid.",
                extensions: new Dictionary<string, object?> { ["code"] = "auth.reset_invalid" });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<AuthSession>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var token = Request.Cookies[RefreshCookieName];

        if (string.IsNullOrWhiteSpace(token))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "No refresh token.",
                extensions: new Dictionary<string, object?> { ["code"] = "auth.refresh_missing" });
        }

        var result = await sender.Send(new RefreshTokenCommand(token), cancellationToken);

        if (result is null)
        {
            DeleteRefreshCookie();
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "The refresh token is invalid or expired.",
                extensions: new Dictionary<string, object?> { ["code"] = "auth.refresh_invalid" });
        }

        SetRefreshCookie(result);
        return Ok(Body(result));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var token = Request.Cookies[RefreshCookieName];

        await sender.Send(new LogoutCommand(token), cancellationToken);

        DeleteRefreshCookie();
        return NoContent();
    }

    private static AuthSession Body(AuthResponse response) => new(
        response.AccessToken,
        response.AccessTokenExpiresAt,
        new AuthUser(
            response.UserId.ToString(),
            response.Email,
            response.Roles,
            response.Permissions));

    private void SetRefreshCookie(AuthResponse response)
    {
        Response.Cookies.Append(RefreshCookieName, response.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = HttpContext.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = response.RefreshTokenExpiresAt
        });
    }

    private void DeleteRefreshCookie() =>
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });
}
