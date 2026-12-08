using Duende.IdentityModel;
using Duende.IdentityServer;
using Duende.IdentityServer.Models;

namespace Sleeptrack_SaaS.Security;

// In-memory configuration for the first-party Sleeptrack API and clients.
// User accounts remain in the existing ASP.NET Identity database.
public static class IdentityServerConfiguration
{
    public const string ApiScope = "sleeptrack.api";
    public const string ApiResource = "sleeptrack-api";
    public const string ReactClientId = "sleeptrack-react";
    public const string SwaggerClientId = "sleeptrack-swagger";
    public const string MobileClientId = "sleeptrack-mobile";

    public static IEnumerable<IdentityResource> IdentityResources =>
    [
        new Duende.IdentityServer.Models.IdentityResources.OpenId(),
        new Duende.IdentityServer.Models.IdentityResources.Profile(),
        new Duende.IdentityServer.Models.IdentityResources.Email()
    ];

    public static IEnumerable<ApiScope> ApiScopes =>
    [
        new ApiScope(ApiScope, "Sleeptrack API", [JwtClaimTypes.Role])
    ];

    public static IEnumerable<ApiResource> ApiResources =>
    [
        new ApiResource(ApiResource, "Sleeptrack API", [JwtClaimTypes.Role])
        {
            Scopes = [ApiScope]
        }
    ];

    public static IEnumerable<Client> GetClients(string authority) =>
    [
        new Client
        {
            ClientId = MobileClientId,
            ClientName = "Sleeptrack Mobile",
            AllowedGrantTypes = GrantTypes.Code,
            RequireClientSecret = false,
            RequirePkce = true,
            RequireConsent = false,
            AllowOfflineAccess = false,
            AccessTokenLifetime = 600,
            RedirectUris = ["com.sleeptrack.mobile://auth"],
            AllowedScopes = [IdentityServerConstants.StandardScopes.OpenId, ApiScope]
        },
        new Client
        {
            ClientId = ReactClientId,
            ClientName = "Sleeptrack React",
            AllowedGrantTypes = GrantTypes.Code,
            RequireClientSecret = false,
            RequirePkce = true,
            RequireConsent = false,
            AllowOfflineAccess = false,
            AccessTokenLifetime = 600,
            RedirectUris = [$"{authority}/oidc-callback.html"],
            PostLogoutRedirectUris = [$"{authority}/"],
            AllowedCorsOrigins = [authority],
            AllowedScopes =
            [
                IdentityServerConstants.StandardScopes.OpenId,
                IdentityServerConstants.StandardScopes.Profile,
                IdentityServerConstants.StandardScopes.Email,
                ApiScope
            ]
        },
        new Client
        {
            ClientId = MobileClientId,
            ClientName = "Sleeptrack Mobile",
            AllowedGrantTypes = GrantTypes.Code,
            RequireClientSecret = false,
            RequirePkce = true,
            RequireConsent = false,
            AccessTokenLifetime = 600,
            RedirectUris = ["com.sleeptrack.mobile://auth"],
            AllowedScopes = [IdentityServerConstants.StandardScopes.OpenId, ApiScope]
        },
        new Client
        {
            ClientId = SwaggerClientId,
            ClientName = "Sleeptrack Swagger UI",
            AllowedGrantTypes = GrantTypes.Code,
            RequireClientSecret = false,
            RequirePkce = true,
            RequireConsent = false,
            AllowOfflineAccess = false,
            AccessTokenLifetime = 600,
            RedirectUris = [$"{authority}/swagger/oauth2-redirect.html"],
            AllowedCorsOrigins = [authority],
            AllowedScopes =
            [
                IdentityServerConstants.StandardScopes.OpenId,
                IdentityServerConstants.StandardScopes.Profile,
                IdentityServerConstants.StandardScopes.Email,
                ApiScope
            ]
        }
    ];
}
