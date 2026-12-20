using Microsoft.AspNetCore.Authentication.JwtBearer;
using Xunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RupeeWise.Server.Tests.Support;
using System.Net;
using System.Net.Http.Headers;

namespace RupeeWise.Server.Tests
{
    public sealed class JwtAuthenticationTests : IClassFixture<JwtPipelineFactory>
    {
        private readonly JwtPipelineFactory _factory;

        public JwtAuthenticationTests(JwtPipelineFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Missing_bearer_is_unauthorized()
        {
            var response = await _factory.CreateClient().GetAsync("/api/Expense/GetPaymentMethods");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Malformed_bearer_is_unauthorized()
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-token");
            var response = await client.GetAsync("/api/Expense/GetPaymentMethods");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Swagger_stays_anonymous()
        {
            var response = await _factory.CreateClient().GetAsync("/swagger/index.html");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public void Jwt_options_target_realm1_and_gateway_api()
        {
            var options = _factory.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
                .Get(JwtBearerDefaults.AuthenticationScheme);
            Assert.Equal("http://localhost:8080/realms/Realm1", options.Authority);
            Assert.Equal("gateway-api", options.Audience);
            Assert.False(options.RequireHttpsMetadata);
            Assert.False(options.MapInboundClaims);
            Assert.True(options.TokenValidationParameters.ValidateAudience);
            Assert.True(options.TokenValidationParameters.ValidateIssuer);
            Assert.True(options.TokenValidationParameters.ValidateLifetime);
        }
    }
}
