using System.Net;
using Hesketh.MecatolArchives.API.Client.Clients;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class ClientTests(SqliteApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Only_admins_are_confirmed()
    {
        Assert.True(await Admin.Confirm());
        Assert.False(await CreateClients(ApiFactory.CreateToken()).GetRequiredService<AdminClient>().Confirm());
        Assert.False(await CreateClients("invalid").GetRequiredService<AdminClient>().Confirm());
    }

    [Fact]
    public async Task Refused_logins_are_explained()
    {
        var expired = CreateClients(ApiFactory.CreateToken(expiresInMinutes: -30)).GetRequiredService<VariantClient>();
        var notAdmin = CreateClients(ApiFactory.CreateToken()).GetRequiredService<VariantClient>();
        var variant = new Post.Variant { Name = "Test" };

        await AssertFails(HttpStatusCode.Unauthorized, "Your login has expired, please log in again",
            () => expired.CreateAsync(variant));
        await AssertFails(HttpStatusCode.Forbidden, "Your account does not have admin access",
            () => notAdmin.CreateAsync(variant));
    }
}
