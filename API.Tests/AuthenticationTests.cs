using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Controllers;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class AuthenticationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly string[] Admin = [AuthPolicies.AdminRole];

    public static TheoryData<string, string> RejectedTokens => new()
    {
        { "signed by another key", ApiFactory.CreateToken(Admin, key: ApiFactory.UntrustedKey) },
        { "meant for another application", ApiFactory.CreateToken(Admin, audience: Guid.NewGuid().ToString()) },
        { "from another tenant", ApiFactory.CreateToken(Admin, tenantId: Guid.NewGuid().ToString()) },
        { "expired", ApiFactory.CreateToken(Admin, expiresInMinutes: -30) },
        { "not a token", "abc" }
    };

    [Theory]
    [InlineData("plays")]
    [InlineData("people")]
    [InlineData("factions")]
    [InlineData("stats/people")]
    public async Task Public_data_does_not_need_a_login(string path)
    {
        var response = await factory.CreateClient().GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Changes_without_a_token_are_rejected()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await CreateVariant(null));
    }

    [Theory]
    [MemberData(nameof(RejectedTokens))]
    public async Task Changes_with_an_invalid_token_are_rejected(string reason, string token)
    {
        var status = await CreateVariant(new AuthenticationHeaderValue("Bearer", token));

        Assert.True(status == HttpStatusCode.Unauthorized, $"A token {reason} gave {status}");
    }

    [Fact]
    public async Task The_old_admin_login_is_rejected()
    {
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes("admin:password123"));

        Assert.Equal(HttpStatusCode.Unauthorized,
            await CreateVariant(new AuthenticationHeaderValue("Basic", credentials)));
    }

    [Theory]
    [InlineData]
    [InlineData("Reader")]
    public async Task Users_who_are_not_admins_are_forbidden(params string[] roles)
    {
        Assert.Equal(HttpStatusCode.Forbidden,
            await CreateVariant(new AuthenticationHeaderValue("Bearer", ApiFactory.CreateToken(roles))));
    }

    [Fact]
    public async Task Admins_can_make_changes()
    {
        Assert.Equal(HttpStatusCode.OK,
            await CreateVariant(new AuthenticationHeaderValue("Bearer", ApiFactory.CreateToken(Admin))));
    }

    [Fact]
    public async Task Applications_with_the_admin_role_can_make_changes()
    {
        // Applications that log in as themselves, rather than as a user, do not have a scope
        Assert.Equal(HttpStatusCode.OK,
            await CreateVariant(new AuthenticationHeaderValue("Bearer", ApiFactory.CreateToken(Admin, scope: null))));
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Reader", HttpStatusCode.Forbidden)]
    [InlineData(AuthPolicies.AdminRole, HttpStatusCode.OK)]
    public async Task Only_admins_are_confirmed(string? role, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "admin");
        if (role != null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ApiFactory.CreateToken([role]));

        using var response = await factory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public void Every_endpoint_that_changes_data_requires_an_admin()
    {
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Where(x => x.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Any(y => y != "GET") == true)
            // Players do not log in, so only need the link and to follow the rules
            .Where(x => x.Metadata.GetMetadata<ControllerActionDescriptor>() is not
                ({ ControllerTypeInfo.Name: nameof(DraftController), ActionName: nameof(DraftController.PostPick) }
                or { ControllerTypeInfo.Name: nameof(CompanionController), ActionName: nameof(CompanionController.PostEvent) }
                or { ControllerTypeInfo.Name: nameof(CompanionController), ActionName: nameof(CompanionController.DeleteEvent) }))
            .ToList();

        Assert.NotEmpty(endpoints);
        Assert.All(endpoints, endpoint =>
        {
            Assert.Null(endpoint.Metadata.GetMetadata<IAllowAnonymous>());
            Assert.Contains(endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
                x => x.Policy == AuthPolicies.Admin);
        });
    }

    [Theory]
    [InlineData("AzureAd:TenantId", "")]
    [InlineData("AzureAd:ClientId", "")]
    [InlineData("AzureAd:TenantId", "common")]
    public void The_api_does_not_start_with_unsafe_settings(string key, string value)
    {
        using var misconfigured = factory.WithWebHostBuilder(builder => builder.UseSetting(key, value));

        var exception = Assert.Throws<InvalidOperationException>(() => misconfigured.CreateClient());
        Assert.Contains(key, exception.Message);
    }

    private async Task<HttpStatusCode> CreateVariant(AuthenticationHeaderValue? authorization)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "variants");
        request.Headers.Authorization = authorization;
        request.Content = JsonContent.Create(new { name = "Test" });

        using var response = await factory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }
}
