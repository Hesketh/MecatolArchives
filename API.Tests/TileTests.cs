using System.Buffers.Binary;
using System.Net;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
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

    [Fact]
    public async Task What_is_on_a_tile_can_be_recorded_and_changed()
    {
        await Tiles.UpdateImageAsync("71", Png(364, 315));
        Assert.DoesNotContain("71", await Tiles.GetDetailsAsync());

        await Tiles.UpdateDetailsAsync("71", new TileDetails
        {
            Anomalies = Anomalies.Nebula | Anomalies.GravityRift,
            Wormholes = Wormholes.Alpha,
            Planets =
            [
                new Planet
                {
                    Name = " First ", Resources = 3, Influence = 1, Legendary = true,
                    Traits = PlanetTraits.Cultural | PlanetTraits.Hazardous, TechSpecialties = TechSpecialties.Biotic
                },
                new Planet { Name = "Second", SpaceStation = true }
            ]
        });

        var details = (await Tiles.GetDetailsAsync())["71"];
        Assert.Equal(Anomalies.Nebula | Anomalies.GravityRift, details.Anomalies);
        Assert.Equal(Wormholes.Alpha, details.Wormholes);
        Assert.Equal(["First", "Second"], details.Planets.Select(x => x.Name));
        var first = details.Planets.First();
        Assert.Equal((3, 1, true), (first.Resources, first.Influence, first.Legendary));
        Assert.Equal(PlanetTraits.Cultural | PlanetTraits.Hazardous, first.Traits);
        Assert.Equal(TechSpecialties.Biotic, first.TechSpecialties);

        await Tiles.UpdateDetailsAsync("71", new TileDetails { HomeSystem = true, Planets = [new Planet { Name = "Only" }] });
        // Replacing the image leaves what is recorded
        await Tiles.UpdateImageAsync("71", Png(364, 315));

        details = (await Tiles.GetDetailsAsync())["71"];
        Assert.True(details.HomeSystem);
        Assert.Equal(Anomalies.None, details.Anomalies);
        Assert.Equal("Only", Assert.Single(details.Planets).Name);

        await Tiles.DeleteImageAsync("71");
        Assert.DoesNotContain("71", await Tiles.GetDetailsAsync());
    }

    [Fact]
    public async Task What_a_hyperlane_joins_can_be_changed()
    {
        // Those of the game are filled in, and others are not
        await Tiles.UpdateImageAsync("87A", Png(364, 315));
        await Tiles.UpdateImageAsync("500", Png(364, 315));
        var details = await Tiles.GetDetailsAsync();
        Assert.Equal([new(0, 2), new(2, 4), new(2, 5)], details["87A"].Hyperlanes);
        Assert.DoesNotContain("500", details);

        foreach (var number in new[] { "87A", "500" })
            await Tiles.UpdateDetailsAsync(number, new TileDetails { Hyperlanes = [new(5, 1), new(0, 3), new(1, 5)] });
        await Tiles.UpdateImageAsync("87A", Png(364, 315));

        details = await Tiles.GetDetailsAsync();
        Assert.Equal([new(0, 3), new(1, 5)], details["87A"].Hyperlanes);
        Assert.Equal([new(0, 3), new(1, 5)], details["500"].Hyperlanes);
    }

    [Fact]
    public async Task Unsuitable_tile_details_are_refused()
    {
        await Tiles.UpdateImageAsync("72", Png(364, 315));

        await AssertFails(HttpStatusCode.BadRequest, "Each planet needs a name of up to 64 characters",
            () => Tiles.UpdateDetailsAsync("72", new TileDetails { Planets = [new Planet()] }));
        await AssertFails(HttpStatusCode.BadRequest, "Resources and influence must be from 0 to 20",
            () => Tiles.UpdateDetailsAsync("72", new TileDetails { Planets = [new Planet { Name = "A", Influence = -1 }] }));
        foreach (var (from, to) in new[] { (0, 6), (-1, 2), (3, 3) })
            await AssertFails(HttpStatusCode.BadRequest, "A hyperlane joins two different sides, numbered from 0 to 5",
                () => Tiles.UpdateDetailsAsync("72", new TileDetails { Hyperlanes = [new(from, to)] }));
        await AssertFails(HttpStatusCode.BadRequest, "A hyperlane is not a system, so nothing else can be on it",
            () => Tiles.UpdateDetailsAsync("72", new TileDetails { Hyperlanes = [new(0, 3)], Anomalies = Anomalies.Nebula }));
        await AssertFails(HttpStatusCode.NotFound, null, () => Tiles.UpdateDetailsAsync("999", new TileDetails()));
        await AssertFails(HttpStatusCode.Forbidden, null, () => CreateClients(ApiFactory.CreateToken())
            .GetRequiredService<TileClient>().UpdateDetailsAsync("72", new TileDetails()));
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
