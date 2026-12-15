using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Identity.Web;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Hesketh.MecatolArchives.API.Tests;

/// <summary>
/// Runs the API with its real authentication set up. The only difference is that it trusts a signing
/// key and tenant made for the tests, instead of looking them up from Microsoft.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string TenantId = "11111111-1111-1111-1111-111111111111";
    public const string ClientId = "22222222-2222-2222-2222-222222222222";
    public const string Issuer = $"https://login.microsoftonline.com/{TenantId}/v2.0";

    private const string IssuerClientName = "issuer-metadata";

    private static readonly SecurityKey TrustedKey = CreateKey("trusted");
    public static readonly SecurityKey UntrustedKey = CreateKey("untrusted");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        UseDatabase(builder);
        builder.UseSetting("AzureAd:TenantId", TenantId);
        builder.UseSetting("AzureAd:ClientId", ClientId);

        builder.ConfigureLogging(logging => logging.ClearProviders());

        builder.ConfigureTestServices(services =>
        {
            // The issuer check looks up the tenant separately to the signing keys
            services.Configure<AadIssuerValidatorOptions>(options => options.HttpClientName = IssuerClientName);
            services.AddHttpClient(IssuerClientName)
                .ConfigurePrimaryHttpMessageHandler(() => new TenantMetadataHandler());

            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                configuration.SigningKeys.Add(TrustedKey);
                options.ConfigurationManager =
                    new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            });
        });
    }

    protected virtual void UseDatabase(IWebHostBuilder builder)
    {
        builder.UseSetting("DatabaseMode", "memory");
    }

    public static string CreateToken(string[]? roles = null, string? scope = "access_as_user",
        string audience = ClientId, string tenantId = TenantId, SecurityKey? key = null, int expiresInMinutes = 30)
    {
        var claims = new List<Claim>
        {
            new("tid", tenantId),
            new("oid", "33333333-3333-3333-3333-333333333333"),
            new("sub", "test-user"),
            new("ver", "2.0")
        };
        if (scope != null)
            claims.Add(new Claim("scp", scope));
        claims.AddRange((roles ?? []).Select(role => new Claim("roles", role)));

        var expires = DateTime.UtcNow.AddMinutes(expiresInMinutes);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = $"https://login.microsoftonline.com/{tenantId}/v2.0",
            Audience = audience,
            Subject = new ClaimsIdentity(claims),
            NotBefore = expires.AddHours(-1),
            IssuedAt = expires.AddHours(-1),
            Expires = expires,
            SigningCredentials = new SigningCredentials(key ?? TrustedKey, SecurityAlgorithms.RsaSha256)
        });
    }

    private static RsaSecurityKey CreateKey(string id)
    {
        return new RsaSecurityKey(RSA.Create(2048)) { KeyId = id };
    }

    private sealed class TenantMetadataHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage { Content = JsonContent.Create(new { issuer = Issuer }) });
        }
    }
}
