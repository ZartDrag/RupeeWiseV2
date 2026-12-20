using System.Diagnostics;
using Gateway.Middlewares;
using Gateway.Observability;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RupeeWise.Server;
using RupeeWise.Server.Auth;
using RupeeWise.Server.Commands;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Middlewares;
using RupeeWise.Server.Queries;
using RupeeWise.Server.Repository;
using Serilog;
using Serilog.Context;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, logger) =>
{
    logger.ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Service", context.Configuration["Observability:ServiceName"] ?? "RupeeWise.Server")
        .Enrich.With(new SecretRedactingEnricher());
    if (services.GetService<InMemoryLogSink>() is { } sink)
    {
        logger.WriteTo.Sink(sink);
    }
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

var serverConnection = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(serverConnection))
{
    serverConnection = "Host=127.0.0.1;Port=1;Database=unconfigured;Username=unconfigured;Password=unconfigured";
}

builder.Services.AddDbContext<RupeeWiseDbContext>(options =>
    options.UseNpgsql(serverConnection));

var jwtSection = builder.Configuration.GetSection("Authentication:JwtBearer");
var authority = jwtSection["Authority"]
    ?? throw new InvalidOperationException("Authentication:JwtBearer:Authority is required.");
var audience = jwtSection["Audience"]
    ?? throw new InvalidOperationException("Authentication:JwtBearer:Audience is required.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authority;
        options.Audience = audience;
        options.RequireHttpsMetadata = authority.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            NameClaimType = "preferred_username",
            RoleClaimType = "roles"
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(RupeeWiseAccess.Policy, policy =>
        policy.RequireAuthenticatedUser()
            .RequireAssertion(context => RupeeWiseAccess.HasProductRole(context.User)));
});
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProductWriteRateLimiting(builder.Configuration);
builder.Services.AddRupeeWiseTelemetry(builder.Configuration, "RupeeWise.Server");

builder.Services.AddHealthChecks()
    .AddNpgSql(serverConnection, name: "rupeewisedb", tags: ["ready"], timeout: TimeSpan.FromSeconds(2));

builder.Services.AddScoped<ICardCommands, CardCommands>();
builder.Services.AddScoped<ICardQueries, CardQueries>();
builder.Services.AddScoped<IBankCommands, BankCommands>();
builder.Services.AddScoped<IBankQueries, BankQueries>();
builder.Services.AddScoped<IExpenseGroupCommands, ExpenseGroupCommands>();
builder.Services.AddScoped<IExpenseGroupQueries, ExpenseGroupQueries>();
builder.Services.AddScoped<ICashCommands, CashCommands>();
builder.Services.AddScoped<ICashQueries, CashQueries>();
builder.Services.AddScoped<IExpenseCommands, ExpenseCommands>();
builder.Services.AddScoped<IExpenseQueries, ExpenseQueries>();
builder.Services.AddScoped<IBootstrapCommands, BootstrapCommands>();
builder.Services.AddScoped<IRepository, Repository>();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.Use(async (context, next) =>
{
    var userId = context.User.FindFirst("sub")?.Value;
    using (string.IsNullOrEmpty(userId) ? null : LogContext.PushProperty("UserId", userId))
    {
        var start = Stopwatch.GetTimestamp();
        await next();
        if (RequestLogMiddleware.IsQuiet(context.Request.Path))
        {
            return;
        }

        var elapsed = (int)Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        app.Logger.LogInformation(
            "Request {Method} {Path} completed {StatusCode} in {ElapsedMs} ms",
            context.Request.Method,
            context.Request.Path.Value,
            context.Response.StatusCode,
            elapsed);
    }
});
app.UseRateLimiter();
app.UseAuthorization();

app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();
app.MapRupeeWiseMetrics();
app.MapControllers().RequireRateLimiting(RateLimitPolicies.ProductWrites);

app.MapFallbackToFile("/index.html");

app.Run();

public partial class Program { }
