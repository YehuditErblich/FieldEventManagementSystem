using System.Security.Claims;
using System.Threading.RateLimiting;
using FieldEvents.Api;
using FieldEvents.Api.Authentication;
using FieldEvents.Api.Realtime;
using FieldEvents.Application;
using FieldEvents.Application.Notifications;
using FieldEvents.Application.Users;
using FieldEvents.Domain.Users;
using FieldEvents.Hosting;
using FieldEvents.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

const string ClientCorsPolicy = "client";

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddSecretsFile();

builder.Services.AddOptions<AgentAuthOptions>().BindConfiguration(AgentAuthOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<ClientOptions>().BindConfiguration(ClientOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<BootstrapDispatcherOptions>().BindConfiguration(BootstrapDispatcherOptions.SectionName);

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, AgentKeyAuthenticationHandler>(AgentKeyAuthenticationHandler.SchemeName, null)
    .AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = JwtTokenIssuer.SigningKey(jwt),
            NameClaimType = JwtRegisteredClaimNames.Name,
            RoleClaimType = ClaimTypes.Role,
        };

        // Browsers cannot send headers on a WebSocket, so the hub - and only the hub - accepts the token in the query string.
        bearer.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.HttpContext.Request.Path.StartsWithSegments(HubMessages.Route))
                {
                    context.Token = context.Request.Query["access_token"];
                }

                return Task.CompletedTask;
            },
        };
    });

builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder(Policies.UserScheme).RequireAuthenticatedUser().Build())
    .AddPolicy(Policies.Dispatcher, policy => policy.RequireRole(nameof(UserRole.Dispatcher)))
    .AddPolicy(Policies.Technician, policy => policy.RequireRole(nameof(UserRole.Technician)));

builder.Services.AddRateLimiter(limiter =>
{
    limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    limiter.AddPolicy(RateLimits.Login, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
        _ => new FixedWindowRateLimiterOptions { PermitLimit = RateLimits.LoginPermitsPerMinute, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddCors(cors => cors.AddPolicy(ClientCorsPolicy, policy => policy
    .WithOrigins(builder.Configuration[$"{ClientOptions.SectionName}:{nameof(ClientOptions.Origin)}"] ?? string.Empty)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, SubjectUserIdProvider>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
builder.Services.AddSingleton<ConnectionTracker>();
builder.Services.AddSingleton<IConnectionTracker>(provider => provider.GetRequiredService<ConnectionTracker>());
builder.Services.AddSingleton<IRealtimeNotifier, SignalRNotifier>();
builder.Services.AddHostedService<BootstrapDispatcher>();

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
app.UseCors(ClientCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapHub<EventsHub>(HubMessages.Route);

app.Run();
