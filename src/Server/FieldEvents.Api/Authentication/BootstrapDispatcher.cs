using FieldEvents.Application.Users;
using FieldEvents.Domain.Users;
using Microsoft.Extensions.Options;

namespace FieldEvents.Api.Authentication;

/// <summary>Creates the bootstrap dispatcher at startup if it does not exist yet.</summary>
public sealed class BootstrapDispatcher(IServiceScopeFactory scopeFactory, IOptions<BootstrapDispatcherOptions> options)
    : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var dispatcher = options.Value;
        if (string.IsNullOrWhiteSpace(dispatcher.UserName) || string.IsNullOrWhiteSpace(dispatcher.Password))
        {
            return;
        }

        using var scope = scopeFactory.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
        await auth.EnsureUserAsync(dispatcher.UserName, dispatcher.Password, UserRole.Dispatcher, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
