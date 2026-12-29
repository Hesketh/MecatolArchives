using System.Net;
using Hesketh.MecatolArchives.API.Client.Clients;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class FactionReferenceCardTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
    private static readonly byte[] WebP = [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8, 1, 2, 3];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 1, 2, 3];

    [Fact]
    public async Task Reference_cards_can_be_added_and_replaced()
    {
        var faction = await Factions.CreateAsync(new Post.Faction { Name = "New" });
        Assert.Null(await Factions.GetReferenceCardAsync(faction.Identifier, TestContext.Current.CancellationToken));

        foreach (var (content, type) in new[] { (Png, "image/png"), (WebP, "image/webp"), (Jpeg, "image/jpeg") })
        {
            await Factions.UpdateReferenceCardAsync(faction.Identifier, content);

            var card = await Factions.GetReferenceCardAsync(faction.Identifier, TestContext.Current.CancellationToken);
            Assert.Equal(content, card?.Content);
            Assert.Equal(type, card?.ContentType);
        }
    }

    [Fact]
    public async Task Reference_cards_are_kept_when_a_faction_is_changed_and_removed_with_it()
    {
        var faction = await Factions.CreateAsync(new Post.Faction { Name = "Before" });
        await Factions.UpdateReferenceCardAsync(faction.Identifier, Png);

        faction.Name = "After";
        await Factions.UpdateAsync(faction);
        Assert.NotNull(await Factions.GetReferenceCardAsync(faction.Identifier, TestContext.Current.CancellationToken));

        Assert.Contains(faction.Identifier, await Factions.GetReferenceCardsAsync());

        await Factions.DeleteAsync(faction);
        Assert.DoesNotContain(faction.Identifier, await Factions.GetReferenceCardsAsync());
        Assert.Null(await Factions.GetReferenceCardAsync(faction.Identifier, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Unsuitable_reference_cards_are_refused()
    {
        var faction = await Factions.CreateAsync(new Post.Faction { Name = "New" });

        await AssertFails(HttpStatusCode.BadRequest, "The reference card must be a PNG, WebP or JPEG image",
            () => Factions.UpdateReferenceCardAsync(faction.Identifier, "<svg></svg>"u8.ToArray()));
        await AssertFails(HttpStatusCode.BadRequest, "The reference card must be smaller than 5 MB",
            () => Factions.UpdateReferenceCardAsync(faction.Identifier, [.. Png, .. new byte[5 * 1024 * 1024]]));
        await AssertFails(HttpStatusCode.NotFound, null, () => Factions.UpdateReferenceCardAsync(Guid.NewGuid(), Png));
        await AssertFails(HttpStatusCode.Forbidden, null, () => CreateClients(ApiFactory.CreateToken())
            .GetRequiredService<FactionClient>().UpdateReferenceCardAsync(faction.Identifier, Png));

        Assert.Null(await Factions.GetReferenceCardAsync(faction.Identifier, TestContext.Current.CancellationToken));
    }
}
