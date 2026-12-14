using DotNetApp.Api.Configuration;
using DotNetApp.Application.Services;
using Microsoft.Extensions.Options;

namespace DotNetApp.Api;

public sealed class BootstrapAdminHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<BootstrapAdminOptions> options,
    ILogger<BootstrapAdminHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var bootstrap = options.Value;
        if (string.IsNullOrWhiteSpace(bootstrap.Email) && string.IsNullOrWhiteSpace(bootstrap.Password))
        {
            return;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var authService = scope.ServiceProvider.GetRequiredService<AuthService>();
        await authService.EnsureBootstrapAdminAsync(
            bootstrap.Email,
            bootstrap.DisplayName,
            bootstrap.Password,
            cancellationToken);
        logger.LogInformation("Configured bootstrap administrator has been ensured.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
