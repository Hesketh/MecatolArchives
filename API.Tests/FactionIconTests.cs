using System.Net;
using Hesketh.MecatolArchives.API.Client.Clients;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class FactionIconTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
    private static readonly byte[] WebP = [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8, 1, 2, 3];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 1, 2, 3];

    [Fact]
    public async Task Icons_can_be_added_and_replaced()
    {
        var faction = await Factions.CreateAsync(new Post.Faction { Name = "New" });
        Assert.Null(await Factions.GetIconAsync(faction.Identifier, TestContext.Current.CancellationToken));

        foreach (var (content, type) in new[] { (Png, "image/png"), (WebP, "image/webp"), (Jpeg, "image/jpeg") })
        {
            await Factions.UpdateIconAsync(faction.Identifier, content);

            var icon = await Factions.GetIconAsync(faction.Identifier, TestContext.Current.CancellationToken);
            Assert.Equal(content, icon?.Content);
            Assert.Equal(type, icon?.ContentType);
        }
    }

    [Fact]
    public async Task Icons_are_kept_when_a_faction_is_changed_and_removed_with_it()
    {
        var faction = await Factions.CreateAsync(new Post.Faction { Name = "Before" });
        await Factions.UpdateIconAsync(faction.Identifier, Png);

        faction.Name = "After";
        await Factions.UpdateAsync(faction);
        Assert.NotNull(await Factions.GetIconAsync(faction.Identifier, TestContext.Current.CancellationToken));

        await Factions.DeleteAsync(faction);
        Assert.Null(await Factions.GetIconAsync(faction.Identifier, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Unsuitable_icons_are_refused()
    {
        var faction = await Factions.CreateAsync(new Post.Faction { Name = "New" });

        await AssertFails(HttpStatusCode.BadRequest, "The icon must be a PNG, WebP or JPEG image",
            () => Factions.UpdateIconAsync(faction.Identifier, "<svg></svg>"u8.ToArray()));
        await AssertFails(HttpStatusCode.BadRequest, "The icon must be smaller than 1 MB",
            () => Factions.UpdateIconAsync(faction.Identifier, [.. Png, .. new byte[1024 * 1024]]));
        await AssertFails(HttpStatusCode.NotFound, null, () => Factions.UpdateIconAsync(Guid.NewGuid(), Png));
        await AssertFails(HttpStatusCode.Forbidden, null, () => CreateClients(ApiFactory.CreateToken())
            .GetRequiredService<FactionClient>().UpdateIconAsync(faction.Identifier, Png));

        Assert.Null(await Factions.GetIconAsync(faction.Identifier, TestContext.Current.CancellationToken));
    }
}
