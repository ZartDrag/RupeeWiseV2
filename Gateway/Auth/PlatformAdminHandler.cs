using System.Security.Claims;
using Gateway.Entitlements;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Gateway.Auth;

public sealed class PlatformAdminRequirement : IAuthorizationRequirement;

public sealed class PlatformAdminHandler : AuthorizationHandler<PlatformAdminRequirement>
{
    private readonly IIdentityDirectory _directory;
    private readonly PlatformAdminOptions _options;
    private readonly ILogger<PlatformAdminHandler> _logger;

    public PlatformAdminHandler(
        IIdentityDirectory directory,
        IOptions<PlatformAdminOptions> options,
        ILogger<PlatformAdminHandler> logger)
    {
        _directory = directory;
        _options = options.Value;
        _logger = logger;
    }

    public static bool HasRoleClaim(ClaimsPrincipal user, string role)
    {
        return user.IsInRole(role)
            || user.FindAll("roles").Any(claim => string.Equals(claim.Value, role, StringComparison.Ordinal));
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PlatformAdminRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        if (HasRoleClaim(context.User, _options.Role))
        {
            context.Succeed(requirement);
            return;
        }

        if (!Guid.TryParse(context.User.FindFirst("sub")?.Value, out var userId))
        {
            return;
        }

        var cancellation = context.Resource is HttpContext http
            ? http.RequestAborted
            : CancellationToken.None;
        try
        {
            if (await _directory.IsPlatformAdminAsync(userId, cancellation))
            {
                context.Succeed(requirement);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Platform admin lookup failed for user {UserId}", userId);
        }
    }
}
