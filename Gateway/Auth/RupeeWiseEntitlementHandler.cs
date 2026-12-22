using Duende.AccessTokenManagement.OpenIdConnect;
using Gateway.Entitlements;
using Gateway.Yarp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Gateway.Auth;

public sealed class RupeeWiseEntitlementRequirement : IAuthorizationRequirement;

public sealed class RupeeWiseEntitlementHandler : AuthorizationHandler<RupeeWiseEntitlementRequirement>
{
    public const string TokenUnavailableKey = "Gateway.TokenUnavailable";

    private readonly GatewayDbContext _database;
    private readonly ILogger<RupeeWiseEntitlementHandler> _logger;

    public RupeeWiseEntitlementHandler(GatewayDbContext database, ILogger<RupeeWiseEntitlementHandler> logger)
    {
        _database = database;
        _logger = logger;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RupeeWiseEntitlementRequirement requirement)
    {
        if (context.Resource is not HttpContext http || context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var subject = context.User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(subject, out var userId))
        {
            http.Items[TokenUnavailableKey] = true;
            return;
        }

        var parameters = UserToken();
        var result = await http.GetUserAccessTokenAsync(parameters, http.RequestAborted);
        if (!result.Succeeded || result.Token is null)
        {
            http.Items[TokenUnavailableKey] = true;
            return;
        }

        var accessToken = result.Token.AccessToken.ToString();
        var tokenRoles = ProductRoleClaim.ReadAccessToken(accessToken);
        var dbRole = await ActiveRoleAsync(userId, http.RequestAborted);
        if (!Agrees(dbRole, tokenRoles))
        {
            var renewed = await http.GetUserAccessTokenAsync(
                UserToken(force: true),
                http.RequestAborted);
            if (!renewed.Succeeded || renewed.Token is null)
            {
                _logger.LogWarning("Product token renewal failed for user {UserId}", userId);
            }
            else
            {
                accessToken = renewed.Token.AccessToken.ToString();
                tokenRoles = ProductRoleClaim.ReadAccessToken(accessToken);
            }
        }

        if (!Allows(dbRole, tokenRoles))
        {
            if (!Agrees(dbRole, tokenRoles))
            {
                _logger.LogWarning("Product access still disagrees with the entitlement row for user {UserId}", userId);
            }

            return;
        }

        http.Items[UserAccessTokenTransformProvider.ItemKey] = accessToken;
        context.Succeed(requirement);
    }

    private async Task<string?> ActiveRoleAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _database.UserProductEntitlements
            .Where(entitlement => entitlement.UserId == userId
                && entitlement.RevokedAt == null
                && entitlement.Product.Code == Product.RupeeWiseCode
                && entitlement.Product.IsActive)
            .Select(entitlement => entitlement.Role)
            .SingleOrDefaultAsync(cancellationToken);
    }

    private static UserTokenRequestParameters UserToken(bool force = false)
    {
        return new UserTokenRequestParameters
        {
            ChallengeScheme = Duende.AccessTokenManagement.Scheme.Parse(AuthSchemes.UserOidc),
            ForceTokenRenewal = force
        };
    }

    private static bool Agrees(string? dbRole, IReadOnlySet<string> tokenRoles)
    {
        var dbAllows = dbRole is "user" or "admin";
        if (dbAllows != ProductRoleClaim.Allows(tokenRoles))
        {
            return false;
        }

        return !dbAllows || tokenRoles.Contains(dbRole!);
    }

    private static bool Allows(string? dbRole, IReadOnlySet<string> tokenRoles)
    {
        return dbRole is "user" or "admin" && tokenRoles.Contains(dbRole);
    }
}
