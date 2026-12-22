using Duende.AccessTokenManagement;
using Duende.AccessTokenManagement.OpenIdConnect;
using Gateway;
using Gateway.Auth;
using Gateway.Endpoints;
using Gateway.Entitlements;
using Gateway.Middlewares;
using Gateway.Observability;
using Gateway.Yarp;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.FileProviders;
using Serilog;
using Yarp.ReverseProxy.Transforms.Builder;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, logger) =>
{
    logger.ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Service", context.Configuration["Observability:ServiceName"] ?? "Gateway")
        .Enrich.With(new SecretRedactingEnricher());
    if (services.GetService<InMemoryLogSink>() is { } sink)
    {
        logger.WriteTo.Sink(sink);
    }
    else if (InMemoryLogSink.Capture is { } capture)
    {
        logger.WriteTo.Sink(capture);
    }
});

var gatewayConnection = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(gatewayConnection))
{
    gatewayConnection = "Host=127.0.0.1;Port=1;Database=unconfigured;Username=unconfigured;Password=unconfigured";
}

builder.Services.AddDbContext<GatewayDbContext>(options =>
    options.UseNpgsql(gatewayConnection));

builder.Services.AddSingleton<PostgresTicketStore>();
builder.Services.AddSingleton<ITicketStore>(sp => sp.GetRequiredService<PostgresTicketStore>());
builder.Services.AddSingleton<IPostConfigureOptions<CookieAuthenticationOptions>, CookieTicketStoreConfigurator>();
builder.Services.Configure<KeycloakProvisionerOptions>(builder.Configuration.GetSection(KeycloakProvisionerOptions.SectionName));
builder.Services.Configure<PlatformAdminOptions>(builder.Configuration.GetSection(PlatformAdminOptions.SectionName));
builder.Services.AddSingleton<GatewayMetrics>();
builder.Services.AddHostedService<ActiveSessionCollector>();
builder.Services.AddTransient<TokenEndpointMetricsHandler>();
builder.Services.AddHttpClient("keycloak")
    .AddHttpMessageHandler<TokenEndpointMetricsHandler>();
builder.Services.AddHttpClient("keycloak-health", client => client.Timeout = TimeSpan.FromSeconds(2));
var upstreamHealth = builder.Services.AddHttpClient("rupeewise-health", client => client.Timeout = TimeSpan.FromSeconds(2));
if (builder.Environment.IsDevelopment())
{
    upstreamHealth.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    });
}
builder.Services.AddSingleton<KeycloakAdminTokenCache>();
builder.Services.AddScoped<IIdentityDirectory, KeycloakIdentityDirectory>();
builder.Services.AddScoped<SessionTokenRefresher>();
builder.Services.AddScoped<IEntitlementService, EntitlementService>();
builder.Services.AddScoped<IAuthorizationHandler, RupeeWiseEntitlementHandler>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var oidcSection = builder.Configuration.GetSection("Authentication:OpenIdConnect");
var adminOidcSection = builder.Configuration.GetSection("Authentication:AdminOpenIdConnect");
var platformAdminRole = builder.Configuration["PlatformAdmin:Role"] ?? "platform-admin";
var absoluteSessionLifetime = TimeSpan.FromHours(10);

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = AuthSchemes.UserCookie;
    options.DefaultAuthenticateScheme = AuthSchemes.UserCookie;
    options.DefaultChallengeScheme = AuthSchemes.UserOidc;
    options.DefaultSignInScheme = AuthSchemes.UserCookie;
    options.DefaultSignOutScheme = AuthSchemes.UserCookie;
})
.AddCookie(AuthSchemes.UserCookie, options =>
{
    options.Cookie.Name = "__Host-rw.session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.LoginPath = "/bff/login";
    options.Events.OnValidatePrincipal = context =>
    {
        if (context.Properties.IssuedUtc is { } issued
            && DateTimeOffset.UtcNow - issued > absoluteSessionLifetime)
        {
            context.RejectPrincipal();
        }

        return Task.CompletedTask;
    };
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
    options.Events.OnSigningOut = async context =>
    {
        try
        {
            await context.HttpContext.RevokeRefreshTokenAsync();
        }
        catch (Exception exception)
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("Gateway.Auth");
            logger.LogWarning(exception, "Refresh token revocation failed during sign-out");
        }
    };
})
.AddOpenIdConnect(AuthSchemes.UserOidc, options =>
{
    options.Authority = oidcSection["Authority"];
    options.ClientId = oidcSection["ClientId"];
    options.ClientSecret = oidcSection["ClientSecret"];
    options.CallbackPath = oidcSection["CallbackPath"] ?? "/signin-oidc";
    options.SignedOutCallbackPath = oidcSection["SignedOutCallbackPath"] ?? "/signout-callback-oidc";
    options.ResponseType = OpenIdConnectResponseType.Code;
    options.ResponseMode = OpenIdConnectResponseMode.Query;
    options.UsePkce = true;
    options.SaveTokens = true;
    options.GetClaimsFromUserInfoEndpoint = true;
    options.MapInboundClaims = false;
    options.RequireHttpsMetadata = RequiresHttpsMetadata(oidcSection["Authority"]);
    options.SignInScheme = AuthSchemes.UserCookie;
    options.SignOutScheme = AuthSchemes.UserCookie;
    options.Scope.Clear();
    foreach (var scope in oidcSection.GetSection("Scopes").Get<string[]>() ?? ["openid", "profile", "email"])
    {
        options.Scope.Add(scope);
    }

    options.TokenValidationParameters = new TokenValidationParameters
    {
        NameClaimType = "preferred_username",
        RoleClaimType = "roles"
    };

    options.Events.OnTokenValidated = context =>
    {
        var refreshTokenPresent = !string.IsNullOrEmpty(context.TokenEndpointResponse?.RefreshToken);
        var logger = context.HttpContext.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Gateway.Auth");
        logger.LogInformation("refreshTokenPresent={RefreshTokenPresent}", refreshTokenPresent);
        return Task.CompletedTask;
    };

    // Keycloak is a different site from this host. A SameSite=Strict session cookie
    // set on the callback is not sent on that cross-site redirect, so land on a
    // same-site page and continue from there.
    options.Events.OnTicketReceived = context =>
    {
        context.ReturnUri = LocalReturnUrl.SignedInRedirect(context.ReturnUri);
        return Task.CompletedTask;
    };
})
.AddCookie(AuthSchemes.AdminCookie, options =>
{
    options.Cookie.Name = "__Host-rw.admin";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.LoginPath = "/admin/login";
    options.Events.OnValidatePrincipal = context =>
    {
        if (context.Properties.IssuedUtc is { } issued
            && DateTimeOffset.UtcNow - issued > absoluteSessionLifetime)
        {
            context.RejectPrincipal();
        }

        return Task.CompletedTask;
    };
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        var returnUrl = Uri.EscapeDataString(context.Request.Path + context.Request.QueryString);
        context.Response.Redirect("/admin/login?returnUrl=" + returnUrl);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.ContentType = "text/html";
            return context.Response.WriteAsync("This account does not have platform admin access.");
        }

        return Task.CompletedTask;
    };
})
.AddOpenIdConnect(AuthSchemes.AdminOidc, options =>
{
    options.Authority = adminOidcSection["Authority"];
    options.ClientId = adminOidcSection["ClientId"];
    options.ClientSecret = adminOidcSection["ClientSecret"];
    options.CallbackPath = adminOidcSection["CallbackPath"] ?? "/admin/signin-oidc";
    options.SignedOutCallbackPath = adminOidcSection["SignedOutCallbackPath"] ?? "/admin/signout-callback-oidc";
    options.ResponseType = OpenIdConnectResponseType.Code;
    options.ResponseMode = OpenIdConnectResponseMode.Query;
    options.UsePkce = true;
    options.SaveTokens = true;
    options.GetClaimsFromUserInfoEndpoint = true;
    options.MapInboundClaims = false;
    options.RequireHttpsMetadata = RequiresHttpsMetadata(adminOidcSection["Authority"]);
    options.SignInScheme = AuthSchemes.AdminCookie;
    options.SignOutScheme = AuthSchemes.AdminCookie;
    options.Scope.Clear();
    foreach (var scope in adminOidcSection.GetSection("Scopes").Get<string[]>() ?? ["openid", "profile", "email"])
    {
        options.Scope.Add(scope);
    }

    options.TokenValidationParameters = new TokenValidationParameters
    {
        NameClaimType = "preferred_username",
        RoleClaimType = "roles"
    };
    options.Events.OnTicketReceived = context =>
    {
        context.ReturnUri = LocalReturnUrl.AdminSignedInRedirect(context.ReturnUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddOptions<OpenIdConnectOptions>(AuthSchemes.UserOidc)
    .PostConfigure<GatewayMetrics>(AttachTokenMetrics);
builder.Services.AddOptions<OpenIdConnectOptions>(AuthSchemes.AdminOidc)
    .PostConfigure<GatewayMetrics>(AttachTokenMetrics);

builder.Services.AddOpenIdConnectAccessTokenManagement(options =>
{
    options.ChallengeScheme = Scheme.Parse(AuthSchemes.UserOidc);
    options.UseChallengeSchemeScopedTokens = true;
});

builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, StatusCodeAuthorizationResultHandler>();
builder.Services.AddAuthorization(options =>
{
    var userCookie = new AuthorizationPolicyBuilder(AuthSchemes.UserCookie)
        .RequireAuthenticatedUser()
        .Build();
    options.DefaultPolicy = userCookie;
    options.AddPolicy("RequireAuth", policy =>
        policy.AddAuthenticationSchemes(AuthSchemes.UserCookie)
            .RequireAuthenticatedUser());
    options.AddPolicy("RequiresRupeeWise", policy =>
        policy.AddAuthenticationSchemes(AuthSchemes.UserCookie)
            .RequireAuthenticatedUser()
            .AddRequirements(new RupeeWiseEntitlementRequirement()));
    options.AddPolicy("RequirePlatformAdmin", policy =>
        policy.AddAuthenticationSchemes(AuthSchemes.AdminCookie)
            .RequireAuthenticatedUser()
            .RequireAssertion(context =>
                context.User.IsInRole(platformAdminRole)
                || context.User.FindAll("roles").Any(claim => claim.Value == platformAdminRole)));
});

builder.Services.AddHealthChecks()
    .AddNpgSql(gatewayConnection, name: "gatewaydb", tags: ["ready"], timeout: TimeSpan.FromSeconds(2))
    .AddCheck<KeycloakDiscoveryHealthCheck>("keycloak", tags: ["ready"], timeout: TimeSpan.FromSeconds(2))
    .AddCheck<RupeeWiseUpstreamHealthCheck>("rupeewise", tags: ["ready"], timeout: TimeSpan.FromSeconds(2));
builder.Services.AddGatewayRateLimiting(builder.Configuration);
builder.Services.AddRupeeWiseTelemetry(builder.Configuration, "Gateway", GatewayMetrics.MeterName);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.AddSingleton<ITransformProvider, UserAccessTokenTransformProvider>();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddHttpForwarder();
    builder.Services.AddSingleton<ShellDevForwarderClient>();
}

var app = builder.Build();

if (string.IsNullOrWhiteSpace(oidcSection["ClientSecret"]))
{
    app.Logger.LogWarning("Authentication:OpenIdConnect:ClientSecret is empty. Set it with dotnet user-secrets before signing in.");
}

if (string.IsNullOrWhiteSpace(adminOidcSection["ClientSecret"]))
{
    app.Logger.LogWarning("Authentication:AdminOpenIdConnect:ClientSecret is empty. Set it with dotnet user-secrets before opening /admin.");
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
if (!app.Environment.IsDevelopment())
{
    var shellDist = ShellDevProxy.ShellDist(app.Environment);
    if (Directory.Exists(shellDist))
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(shellDist)
        });
    }

    var remoteDist = ShellDevProxy.RemoteDist(app.Environment);
    if (Directory.Exists(remoteDist))
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(remoteDist),
            RequestPath = "/remotes/rupeewise"
        });
    }
}

app.UseStaticFiles();
var rateLimits = app.Services.GetRequiredService<RateLimitSettings>();
if (rateLimits.TrustForwardedHeaders)
{
    var forwarded = new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
    };
    forwarded.KnownNetworks.Clear();
    forwarded.KnownProxies.Clear();
    app.UseForwardedHeaders(forwarded);
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<CsrfHeaderMiddleware>();
app.UseAuthentication();
app.UseMiddleware<AdminPrincipalMiddleware>();
app.UseMiddleware<RequestLogMiddleware>();
app.UseRateLimiter();
app.UseAuthorization();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => false
}).AllowAnonymous();

app.MapHealthChecks("/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
}).AllowAnonymous();

app.MapRupeeWiseMetrics();
app.MapAdmin();
app.MapBff();
app.MapReverseProxy(pipeline => pipeline.UseUserAccessToken()).RequireRateLimiting(RateLimitPolicies.ProductWrites);
app.MapControllers();
app.MapShell();
TestingSignIn.Map(app);

app.Run();

static bool RequiresHttpsMetadata(string? authority)
{
    return authority?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true;
}

static void AttachTokenMetrics(OpenIdConnectOptions options, GatewayMetrics metrics)
{
    options.BackchannelHttpHandler = new TokenEndpointMetricsHandler(metrics)
    {
        InnerHandler = new HttpClientHandler()
    };
}

namespace Gateway
{
    public sealed class GatewayApp
    {
    }
}
