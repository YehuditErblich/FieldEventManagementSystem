using FieldEvents.Application.Events;
using FieldEvents.Contracts.Events;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FieldEvents.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddValidatorsFromAssemblyContaining<IngestEventRequestValidator>()
            .AddScoped<IEventIngestionService, EventIngestionService>();
}
