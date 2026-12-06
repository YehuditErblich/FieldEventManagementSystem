using FieldEvents.Api.Authentication;
using FieldEvents.Api.Errors;
using FieldEvents.Application;
using FieldEvents.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

const string SecretsPathVariable = "FIELDEVENTS_SECRETS_PATH";

var builder = WebApplication.CreateBuilder(args);

var secretsPath = Environment.GetEnvironmentVariable(SecretsPathVariable);
if (!string.IsNullOrWhiteSpace(secretsPath))
{
    builder.Configuration.AddJsonFile(secretsPath, optional: false, reloadOnChange: false);
}

builder.Services.AddOptions<AgentAuthOptions>()
    .BindConfiguration(AgentAuthOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, AgentKeyAuthenticationHandler>(AgentKeyAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddControllers();

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

/// <summary>Entry point marker for integration tests (<c>WebApplicationFactory&lt;Program&gt;</c>).</summary>
public partial class Program;
