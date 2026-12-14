using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using MyApp.Api.Configuration;
using MyApp.Application.Auth;

namespace MyApp.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAuthService authService,
    IOptions<RefreshCookieSettings> cookieSettings) : ControllerBase
{
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        SetNoStoreHeaders();
        var result = await authService.LoginAsync(request, cancellationToken);
        SetRefreshCookie(result);
        return Ok(new AuthResponse(result.AccessToken, result.ExpiresIn, result.TokenType));
    }

    [HttpPost("refresh")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        SetNoStoreHeaders();
        Request.Cookies.TryGetValue(cookieSettings.Value.Name, out var refreshToken);
        var result = await authService.RefreshAsync(refreshToken, cancellationToken);
        SetRefreshCookie(result);
        return Ok(new AuthResponse(result.AccessToken, result.ExpiresIn, result.TokenType));
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        SetNoStoreHeaders();
        Request.Cookies.TryGetValue(cookieSettings.Value.Name, out var refreshToken);
        await authService.LogoutAsync(refreshToken, cancellationToken);
        Response.Cookies.Delete(cookieSettings.Value.Name, CreateCookieOptions(DateTimeOffset.UnixEpoch));
        return NoContent();
    }

    private void SetRefreshCookie(AuthTokenResult result)
    {
        Response.Cookies.Append(
            cookieSettings.Value.Name,
            result.RefreshToken,
            CreateCookieOptions(result.RefreshTokenExpiresAtUtc));
    }

    private void SetNoStoreHeaders()
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
    }

    private CookieOptions CreateCookieOptions(DateTimeOffset expiresAtUtc)
    {
        var cookie = cookieSettings.Value;
        return new CookieOptions
        {
            HttpOnly = cookie.HttpOnly,
            Secure = cookie.Secure,
            SameSite = cookie.SameSite,
            Path = cookie.Path,
            Expires = expiresAtUtc,
            MaxAge = expiresAtUtc - DateTimeOffset.UtcNow,
            IsEssential = true
        };
    }
}

public sealed record AuthResponse(string AccessToken, int ExpiresIn, string TokenType);
