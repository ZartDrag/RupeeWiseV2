using System.Security.Claims;
using System.Net;
using Xunit;
using RupeeWise.Server.Auth;
using RupeeWise.Server.Tests.Support;

namespace RupeeWise.Server.Tests;

public sealed class ProductRoleTests
{
    [Fact]
    public void Realm_role_user_does_not_grant_product_access()
    {
        var user = Principal(new Claim("roles", "user"));
        Assert.False(RupeeWiseAccess.HasProductRole(user));
    }

    [Theory]
    [InlineData("user")]
    [InlineData("admin")]
    public void Product_claim_grants_access(string role)
    {
        var user = Principal(new Claim(RupeeWiseAccess.ClaimType, role));
        Assert.True(RupeeWiseAccess.HasProductRole(user));
    }

    [Fact]
    public void Json_array_claim_grants_access()
    {
        var user = Principal(new Claim(RupeeWiseAccess.ClaimType, "[\"admin\"]"));
        Assert.True(RupeeWiseAccess.HasProductRole(user));
    }

    private static ClaimsPrincipal Principal(Claim claim)
    {
        return new ClaimsPrincipal(new ClaimsIdentity([claim], "Test"));
    }
}

[Collection("database")]
public sealed class ProductAccessTests
{
    private readonly RupeeWiseApiFactory _factory;

    public ProductAccessTests(RupeeWiseApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Authenticated_without_product_role_is_forbidden()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, TestUsers.A.ToString());
        client.DefaultRequestHeaders.Add(TestAuthHandler.NoProductRoleHeader, "1");
        var response = await client.GetAsync("/api/Expense/GetPaymentMethods");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
