using System.Buffers.Binary;
using System.Net;
using Hesketh.MecatolArchives.API.Client.Clients;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class TileTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private TileClient Tiles => CreateClients(ApiFactory.CreateToken([Auth.AuthPolicies.AdminRole]))
        .GetRequiredService<TileClient>();

    [Fact]
    public async Task Tiles_can_be_added_replaced_and_removed()
    {
        var cancel = TestContext.Current.CancellationToken;
        await Tiles.UpdateImageAsync("83a", Png(364, 315));
        await Tiles.UpdateImageAsync("83A", WebP(364, 317));

        // Other tests add tiles to the same database
        Assert.Single(await Tiles.GetAsync(), x => x.Equals("83A", StringComparison.OrdinalIgnoreCase));
        var image = await Tiles.GetImageAsync("83A", cancel);
        Assert.Equal(WebP(364, 317), image?.Content);
        Assert.Equal("image/webp", image?.ContentType);

        await Tiles.DeleteImageAsync("83a");
        Assert.DoesNotContain("83A", await Tiles.GetAsync());
        Assert.Null(await Tiles.GetImageAsync("83A", cancel));
    }

    [Theory]
    [InlineData(364, 315)]
    [InlineData(364, 344)]
    [InlineData(699, 616)]
    [InlineData(1393, 1211)]
    public async Task Larger_and_slightly_different_shapes_are_accepted(int width, int height)
    {
        await Tiles.UpdateImageAsync("20", Png(width, height));

        Assert.Contains("20", await Tiles.GetAsync());
    }

    [Fact]
    public async Task Unsuitable_tiles_are_refused()
    {
        foreach (var (width, height) in new[] { (363, 314), (364, 364), (1750, 914) })
            await AssertFails(HttpStatusCode.BadRequest,
                "The tile must be at least 364 pixels wide and shaped like a flat topped hexagon",
                () => Tiles.UpdateImageAsync("19", Png(width, height)));
        await AssertFails(HttpStatusCode.BadRequest, "The tile must be a PNG or WebP image",
            () => Tiles.UpdateImageAsync("19", [0xFF, 0xD8, 0xFF, 1]));
        await AssertFails(HttpStatusCode.BadRequest, "That is not a tile number",
            () => Tiles.UpdateImageAsync("0", Png(364, 315)));
        await AssertFails(HttpStatusCode.Forbidden, null, () => CreateClients(ApiFactory.CreateToken())
            .GetRequiredService<TileClient>().UpdateImageAsync("19", Png(364, 315)));
    }

    /// <summary>
    /// Only the parts of an image that are looked at
    /// </summary>
    internal static byte[] Png(int width, int height)
    {
        byte[] content = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, .. "IHDR"u8, .. new byte[8]];
        BinaryPrimitives.WriteInt32BigEndian(content.AsSpan(16), width);
        BinaryPrimitives.WriteInt32BigEndian(content.AsSpan(20), height);
        return content;
    }

    private static byte[] WebP(int width, int height)
    {
        byte[] content = [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBPVP8X"u8, .. new byte[14]];
        BinaryPrimitives.WriteUInt16LittleEndian(content.AsSpan(24), (ushort)(width - 1));
        BinaryPrimitives.WriteUInt16LittleEndian(content.AsSpan(27), (ushort)(height - 1));
        return content;
    }
}
