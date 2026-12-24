using System.Net;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class PlayImageTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 1];

    private PlayImageClient Images => CreateClients(ApiFactory.CreateToken([AuthPolicies.AdminRole]))
        .GetRequiredService<PlayImageClient>();

    [Fact]
    public async Task Images_can_be_added_and_removed()
    {
        var cancel = TestContext.Current.CancellationToken;
        var play = await CreatePlay([await CreatePlayer()]);

        await Images.AddAsync(play.Identifier, Jpeg);
        var image = Assert.Single(await Images.GetAsync(play.Identifier));
        var (content, contentType) = await Images.GetContentAsync(play.Identifier, image.Identifier, cancel);
        Assert.Equal(Jpeg, content);
        Assert.Equal("image/jpeg", contentType);

        await Images.DeleteImageAsync(play.Identifier, image.Identifier);
        Assert.Empty(await Images.GetAsync(play.Identifier));
    }

    [Fact]
    public async Task Only_admins_can_see_or_change_images()
    {
        var cancel = TestContext.Current.CancellationToken;
        var play = await CreatePlay([await CreatePlayer()]);
        await Images.AddAsync(play.Identifier, Jpeg);
        var image = Assert.Single(await Images.GetAsync(play.Identifier));
        var path = $"plays/{play.Identifier}/images";

        Assert.Equal(HttpStatusCode.Unauthorized, (await Http.GetAsync(path, cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await Http.GetAsync($"{path}/{image.Identifier}", cancel)).StatusCode);

        var other = CreateClients(ApiFactory.CreateToken()).GetRequiredService<PlayImageClient>();
        await AssertFails(HttpStatusCode.Forbidden, null, () => other.GetAsync(play.Identifier));
        await AssertFails(HttpStatusCode.Forbidden, null,
            () => other.GetContentAsync(play.Identifier, image.Identifier, cancel));
        await AssertFails(HttpStatusCode.Forbidden, null, () => other.AddAsync(play.Identifier, Jpeg));
        await AssertFails(HttpStatusCode.Forbidden, null,
            () => other.DeleteImageAsync(play.Identifier, image.Identifier));
    }

    [Fact]
    public async Task Unsuitable_images_are_refused()
    {
        var play = await CreatePlay([await CreatePlayer()]);

        await AssertFails(HttpStatusCode.BadRequest, "The image must be a PNG, WebP or JPEG image",
            () => Images.AddAsync(play.Identifier, "<svg/>"u8.ToArray()));
        await AssertFails(HttpStatusCode.BadRequest, "The image must be smaller than 10 MB",
            () => Images.AddAsync(play.Identifier, [.. Jpeg, .. new byte[10 * 1024 * 1024]]));
        await AssertFails(HttpStatusCode.NotFound, null, () => Images.AddAsync(Guid.NewGuid(), Jpeg));
    }

    [Fact]
    public async Task Images_are_kept_when_a_game_is_edited_and_removed_with_it()
    {
        var cancel = TestContext.Current.CancellationToken;
        var player = await CreatePlayer();
        var play = await CreatePlay([player]);
        await Images.AddAsync(play.Identifier, Jpeg);
        var image = Assert.Single(await Images.GetAsync(play.Identifier));

        await Plays.UpdateAsync(new Data.Put.Play
        {
            Identifier = play.Identifier, UtcDate = play.UtcDate, Players = [player],
            VariantIdentifiers = [], ExpansionIdentifiers = []
        });
        Assert.Single(await Images.GetAsync(play.Identifier));

        await Plays.DeleteAsync(play.Identifier);
        await AssertFails(HttpStatusCode.NotFound, null,
            () => Images.GetContentAsync(play.Identifier, image.Identifier, cancel));
    }
}
