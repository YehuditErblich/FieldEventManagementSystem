using FieldEvents.Application.Common;
using FieldEvents.Application.Notifications;
using FieldEvents.Hosting;
using FieldEvents.Infrastructure.Notifications;
using FieldEvents.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FieldEvents.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionStringName = "Default";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing. Set it in the secrets file ({SecretsConfiguration.PathVariable}).");

        return services
            .AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString))
            .AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>())
            .AddSingleton<IPushSender, WebPushSender>()
            .AddSingleton<IPushSubscriptionStore, PushSubscriptionStore>();
    }
}
