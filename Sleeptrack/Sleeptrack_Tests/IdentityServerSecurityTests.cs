using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sleeptrack_SaaS.Areas.Public.Controllers;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Security;
using Xunit;

namespace Sleeptrack.Tests;

public sealed class IdentityServerSecurityTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly WebApplicationFactory<AccountController> _factory;
    private readonly HttpClient _client;

    public IdentityServerSecurityTests()
    {
        _factory = new WebApplicationFactory<AccountController>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("IntegrationTests");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["IdentityServer:Authority"] = "https://localhost",
                    ["Swagger:Enabled"] = "true"
                }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<AppDbContext>();
                services.AddScoped<AppDbContext>(_ => _database.CreateContext());
            });
        });

        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public void React_Swagger_et_le_mobile_sont_des_clients_publics_avec_PKCE()
    {
        var clients = IdentityServerConfiguration.GetClients("https://localhost").ToDictionary(client => client.ClientId);

        foreach (var clientId in new[]
        {
            IdentityServerConfiguration.ReactClientId,
            IdentityServerConfiguration.SwaggerClientId,
            IdentityServerConfiguration.MobileClientId
        })
        {
            var client = Assert.Contains(clientId, clients);
            Assert.Contains("authorization_code", client.AllowedGrantTypes);
            Assert.True(client.RequirePkce);
            Assert.False(client.RequireClientSecret);
            Assert.Contains(IdentityServerConfiguration.ApiScope, client.AllowedScopes);
        }

        Assert.Contains("https://localhost/oidc-callback.html",
            clients[IdentityServerConfiguration.ReactClientId].RedirectUris);
        Assert.Contains("https://localhost/swagger/oauth2-redirect.html",
            clients[IdentityServerConfiguration.SwaggerClientId].RedirectUris);
        Assert.Equal("com.sleeptrack.mobile://auth",
            Assert.Single(clients[IdentityServerConfiguration.MobileClientId].RedirectUris));
    }

    [Fact]
    public async Task Les_endpoints_API_refusent_les_appels_sans_jeton()
    {
        foreach (var path in new[] { "/api/dashboard", "/api/sleep", "/api/habits", "/api/scores" })
        {
            using var response = await _client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Fact]
    public async Task IdentityServer_publie_la_decouverte_OIDC()
    {
        using var response = await _client.GetAsync("/.well-known/openid-configuration");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.Content.ReadAsStringAsync();
        Assert.Contains("authorization_endpoint", document, StringComparison.Ordinal);
        Assert.Contains("token_endpoint", document, StringComparison.Ordinal);
        Assert.Contains("jwks_uri", document, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        _database.Dispose();
    }
}
