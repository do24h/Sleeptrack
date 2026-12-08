using Duende.IdentityServer;
using Duende.IdentityServer.Models;

namespace Sleeptrack_SaaS.Identity;

public static class SleeptrackIdentityConfiguration
{
    public const string ApiResourceName = "sleeptrack-api";
    private const string SpaClientId = "sleeptrack-spa";

    public static IReadOnlyCollection<IdentityResource> IdentityResources =>
    [
        new IdentityResources.OpenId(),
        new IdentityResources.Profile(),
        new IdentityResource("roles", "User roles", ["role"])
    ];

    public static IReadOnlyCollection<ApiScope> ApiScopes =>
    [
        new ApiScope(ApiResourceName, "Sleeptrack API") { UserClaims = { "role" } }
    ];

    public static IReadOnlyCollection<ApiResource> ApiResources =>
    [
        new ApiResource(ApiResourceName, "Sleeptrack API")
        {
            Scopes = { ApiResourceName },
            UserClaims = { "role", "name", "email" }
        }
    ];

    public static IReadOnlyCollection<Client> CreateClients(string spaOrigin, string authority)
    {
        if (!Uri.TryCreate(spaOrigin, UriKind.Absolute, out var origin)
            || origin.Scheme is not ("https" or "http")
            || !string.IsNullOrEmpty(origin.UserInfo)
            || origin.AbsolutePath != "/"
            || !string.IsNullOrEmpty(origin.Query)
            || !string.IsNullOrEmpty(origin.Fragment))
        {
            throw new InvalidOperationException("IdentityServer:SpaOrigin doit être une origine HTTP(S), sans chemin ni identifiants.");
        }

        if (!Uri.TryCreate(authority, UriKind.Absolute, out var authorityUri)
            || authorityUri.Scheme is not ("https" or "http")
            || !string.IsNullOrEmpty(authorityUri.UserInfo)
            || !string.IsNullOrEmpty(authorityUri.Query)
            || !string.IsNullOrEmpty(authorityUri.Fragment))
        {
            throw new InvalidOperationException("IdentityServer:Authority doit être une adresse HTTP(S) valide.");
        }

        var normalizedOrigin = origin.GetLeftPart(UriPartial.Authority);
        var identityServerOrigin = authorityUri.GetLeftPart(UriPartial.Authority);
        return
        [
            new Client
            {
                ClientId = SpaClientId,
                ClientName = "Sleeptrack React",
                AllowedGrantTypes = GrantTypes.Code,
                RequireClientSecret = false,
                RequirePkce = true,
                RedirectUris = { $"{normalizedOrigin}/callback" },
                PostLogoutRedirectUris = { normalizedOrigin },
                AllowedCorsOrigins = { normalizedOrigin },
                AllowedScopes =
                {
                    IdentityServerConstants.StandardScopes.OpenId,
                    IdentityServerConstants.StandardScopes.Profile,
                    "roles",
                    ApiResourceName
                },
                AllowOfflineAccess = false,
                AccessTokenType = AccessTokenType.Jwt,
                AccessTokenLifetime = 900
            },
            new Client
            {
                ClientId = "sleeptrack-swagger",
                ClientName = "Sleeptrack Swagger UI",
                AllowedGrantTypes = GrantTypes.Code,
                RequireClientSecret = false,
                RequirePkce = true,
                RedirectUris = { $"{identityServerOrigin}/swagger/oauth2-redirect.html" },
                AllowedCorsOrigins = { identityServerOrigin },
                AllowedScopes =
                {
                    IdentityServerConstants.StandardScopes.OpenId,
                    IdentityServerConstants.StandardScopes.Profile,
                    "roles",
                    ApiResourceName
                },
                AllowOfflineAccess = false,
                AccessTokenType = AccessTokenType.Jwt,
                AccessTokenLifetime = 900
            }
        ];
    }
}
