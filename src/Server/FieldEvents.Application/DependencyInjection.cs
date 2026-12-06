using FieldEvents.Application.Assignments;
using FieldEvents.Application.Events;
using FieldEvents.Application.Notifications;
using FieldEvents.Application.Technicians;
using FieldEvents.Application.Users;
using FieldEvents.Contracts.Events;
using FieldEvents.Domain.Users;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace FieldEvents.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddValidatorsFromAssemblyContaining<IngestEventRequestValidator>()
            .AddValidatorsFromAssemblyContaining<LoginRequestValidator>()
            .AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>()
            .AddScoped<IEventIngestionService, EventIngestionService>()
            .AddScoped<EventQueryService>()
            .AddScoped<ManualReportService>()
            .AddScoped<AuthService>()
            .AddScoped<INotificationService, NotificationService>()
            .AddScoped<PushSubscriptionService>()
            .AddScoped<IAssignmentService, AssignmentService>()
            .AddScoped<IEventUpdateService, EventUpdateService>()
            .AddScoped<ITechnicianBoard, TechnicianBoard>();
}
