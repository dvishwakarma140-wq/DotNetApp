using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;
using MyApp.Api.Configuration;
using MyApp.Api.Controllers;
using MyApp.Application.Auth;

namespace MyApp.Application.Tests;

public sealed class AuthControllerTests
{
    [Fact]
    public async Task Login_ReturnsAccessTokenAndSetsSecureRefreshCookie()
    {
        var refreshExpiresAt = DateTimeOffset.UtcNow.AddDays(14);
        var authService = new Mock<IAuthService>(MockBehavior.Strict);
        authService
            .Setup(service => service.LoginAsync(
                It.IsAny<LoginRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthTokenResult(
                "access-token",
                "opaque-refresh-token",
                300,
                "Bearer",
                refreshExpiresAt));
        var (controller, context) = CreateController(authService);

        var response = await controller.Login(
            new LoginRequest { Email = "person@example.com", Password = "Password@123" },
            CancellationToken.None);

        var body = Assert.IsType<AuthResponse>(Assert.IsType<OkObjectResult>(response.Result).Value);
        Assert.Equal("access-token", body.AccessToken);
        Assert.Equal(300, body.ExpiresIn);
        Assert.Equal("Bearer", body.TokenType);
        Assert.DoesNotContain("opaque-refresh-token", System.Text.Json.JsonSerializer.Serialize(body));
        Assert.Equal("no-store", context.Response.Headers.CacheControl);
        var cookie = GetSetCookie(context);
        Assert.Contains("refreshToken=opaque-refresh-token", cookie);
        Assert.Contains("path=/api/auth", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Refresh_ReadsCookieAndReplacesIt()
    {
        const string currentRefreshToken = "current-cookie-token";
        const string replacementRefreshToken = "replacement-cookie-token";
        var authService = new Mock<IAuthService>(MockBehavior.Strict);
        authService
            .Setup(service => service.RefreshAsync(currentRefreshToken, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthTokenResult(
                "new-access-token",
                replacementRefreshToken,
                300,
                "Bearer",
                DateTimeOffset.UtcNow.AddDays(14)));
        var (controller, context) = CreateController(authService);
        context.Request.Headers.Cookie = $"refreshToken={currentRefreshToken}";

        var response = await controller.Refresh(CancellationToken.None);

        Assert.Equal(
            "new-access-token",
            Assert.IsType<AuthResponse>(Assert.IsType<OkObjectResult>(response.Result).Value).AccessToken);
        Assert.Equal("no-store", context.Response.Headers.CacheControl);
        Assert.Contains(
            "refreshToken=replacement-cookie-token",
            GetSetCookie(context));
        authService.Verify(
            service => service.RefreshAsync(currentRefreshToken, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Logout_RevokesCookieSessionAndClearsCookie()
    {
        const string currentRefreshToken = "current-cookie-token";
        var authService = new Mock<IAuthService>(MockBehavior.Strict);
        authService
            .Setup(service => service.LogoutAsync(currentRefreshToken, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var (controller, context) = CreateController(authService);
        context.Request.Headers.Cookie = $"refreshToken={currentRefreshToken}";

        var response = await controller.Logout(CancellationToken.None);

        Assert.IsType<NoContentResult>(response);
        var clearedCookie = GetSetCookie(context);
        Assert.Contains("refreshToken=", clearedCookie);
        Assert.Contains("path=/api/auth", clearedCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expires=", clearedCookie, StringComparison.OrdinalIgnoreCase);
        authService.Verify(
            service => service.LogoutAsync(currentRefreshToken, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static (AuthController Controller, DefaultHttpContext Context) CreateController(
        Mock<IAuthService> authService)
    {
        var context = new DefaultHttpContext();
        var controller = new AuthController(
            authService.Object,
            Options.Create(new RefreshCookieSettings()))
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };

        return (controller, context);
    }

    private static string GetSetCookie(DefaultHttpContext context)
    {
        var value = context.Response.Headers["Set-Cookie"].ToString();
        Assert.NotEmpty(value);
        return value;
    }
}
