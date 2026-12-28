using System.Net;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class StrategyCardCueTests : ApiTest
{
    private static readonly byte[] Wav = [.. "RIFF"u8, 0, 0, 0, 0, .. "WAVE"u8, 1, 2, 3];

    private readonly StrategyCardClient _cards;

    public StrategyCardCueTests(SqliteApiFactory factory) : base(factory)
    {
        _cards = CreateClients(ApiFactory.CreateToken([AuthPolicies.AdminRole])).GetRequiredService<StrategyCardClient>();
    }

    [Fact]
    public async Task Cues_can_be_added_replaced_and_deleted()
    {
        var cancel = TestContext.Current.CancellationToken;
        Assert.Null(await _cards.GetCueAsync(StrategyCard.Politics, cancel));

        foreach (var (content, type) in new (byte[], string)[]
                 {
                     (Wav, "audio/wav"), ([.. "OggS"u8, 1], "audio/ogg"), ([.. "ID3"u8, 4], "audio/mpeg"),
                     ([0xFF, 0xFB, 0x90], "audio/mpeg"), ([0, 0, 0, 32, .. "ftypM4A "u8, 1], "audio/mp4")
                 })
        {
            await _cards.UpdateCueAsync(StrategyCard.Politics, content);

            var cue = await _cards.GetCueAsync(StrategyCard.Politics, cancel);
            Assert.Equal(content, cue?.Content);
            Assert.Equal(type, cue?.ContentType);
        }

        Assert.Equal([StrategyCard.Politics], await _cards.GetCuesAsync());

        await _cards.DeleteCueAsync(StrategyCard.Politics);
        Assert.Null(await _cards.GetCueAsync(StrategyCard.Politics, cancel));
        await AssertFails(HttpStatusCode.NotFound, null, () => _cards.DeleteCueAsync(StrategyCard.Politics));
    }

    [Fact]
    public async Task Unsuitable_cues_are_refused()
    {
        const string wrongType = "The audio cue must be a WAV, MP3, Ogg or M4A file";
        await AssertFails(HttpStatusCode.BadRequest, wrongType, () => _cards.UpdateCueAsync(1, "<svg></svg>"u8.ToArray()));
        // A picture, and text with a byte order mark, which both start like an MP3 can
        await AssertFails(HttpStatusCode.BadRequest, wrongType, () => _cards.UpdateCueAsync(1, [0xFF, 0xD8, 0xFF]));
        await AssertFails(HttpStatusCode.BadRequest, wrongType, () => _cards.UpdateCueAsync(1, [0xFF, 0xFE, 0x41, 0]));
        await AssertFails(HttpStatusCode.BadRequest, "The audio cue must be no larger than 2 MB",
            () => _cards.UpdateCueAsync(1, [.. Wav, .. new byte[StrategyCardCue.MaxBytes]]));
        await AssertFails(HttpStatusCode.NotFound, "There is no such strategy card", () => _cards.UpdateCueAsync(9, Wav));

        var player = CreateClients(ApiFactory.CreateToken()).GetRequiredService<StrategyCardClient>();
        await AssertFails(HttpStatusCode.Forbidden, null, () => player.UpdateCueAsync(1, Wav));
        await AssertFails(HttpStatusCode.Forbidden, null, () => player.DeleteCueAsync(1));

        Assert.Null(await _cards.GetCueAsync(1, TestContext.Current.CancellationToken));
    }
}
