using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Shop.Application.Auth;
using Shop.Application.Auth.Login;
using Shop.Application.Auth.Logout;
using Shop.Application.Auth.Refresh;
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

    [HttpPost("login")]
    [AllowAnonymous]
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

    [HttpPost("refresh")]
    [AllowAnonymous]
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

    private static object Body(AuthResponse response) => new
    {
        accessToken = response.AccessToken,
        accessTokenExpiresAt = response.AccessTokenExpiresAt,
        user = new
        {
            id = response.UserId,
            email = response.Email,
            roles = response.Roles,
            permissions = response.Permissions
        }
    };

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
