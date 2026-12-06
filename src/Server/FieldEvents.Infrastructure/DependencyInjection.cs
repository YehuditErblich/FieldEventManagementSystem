using FieldEvents.Application.Common;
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
                $"Connection string '{ConnectionStringName}' is missing. Set it in the secrets file (FIELDEVENTS_SECRETS_PATH).");

        return services
            .AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString))
            .AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
    }
}
