using FieldEvents.Agent.Delivery;
using FieldEvents.Agent.Ingestion;
using FieldEvents.Agent.Outbox;
using FieldEvents.Agent.Sources;
using FieldEvents.Contracts.Events;
using FieldEvents.Hosting;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

const string ConnectionStringName = "Agent";

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddSecretsFile();

var connectionString = builder.Configuration.GetConnectionString(ConnectionStringName)
    ?? throw new InvalidOperationException(
        $"Connection string '{ConnectionStringName}' is missing. Set it in the secrets file ({SecretsConfiguration.PathVariable}).");

builder.Services.AddOptions<SourcesOptions>().BindConfiguration(SourcesOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<DeliveryOptions>().BindConfiguration(DeliveryOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<AgentAuthOptions>().BindConfiguration(AgentAuthOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, SourceKeyAuthenticationHandler>(SourceKeyAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder(SourceKeyAuthenticationHandler.SchemeName).RequireAuthenticatedUser().Build());

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<AgentDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddSingleton<SourceRegistry>();
builder.Services.AddSingleton<IValidator<IngestEventRequest>, IngestEventRequestValidator>();
builder.Services.AddScoped<EventIngestionService>();

builder.Services.AddHttpClient<ServerClient>((provider, client) =>
{
    var delivery = provider.GetRequiredService<IOptions<DeliveryOptions>>().Value;
    client.BaseAddress = delivery.ServerBaseUrl;
    client.Timeout = delivery.RequestTimeout;
    client.DefaultRequestHeaders.Add(IngestionApi.ApiKeyHeader, provider.GetRequiredService<IOptions<AgentAuthOptions>>().Value.ApiKey);
});
builder.Services.AddSingleton<DeliveryWorker>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<DeliveryWorker>());

var app = builder.Build();

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapIngestion();

app.Run();
