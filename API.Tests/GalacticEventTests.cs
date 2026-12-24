using System.Net;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class GalacticEventTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private GalacticEventClient Events => CreateClients(ApiFactory.CreateToken([AuthPolicies.AdminRole]))
        .GetRequiredService<GalacticEventClient>();

    private async Task<(Expansion, GalacticEvent)> CreateEvent()
    {
        var expansion = await Expansions.CreateAsync(new Post.Expansion { Name = "Expansion" });
        var galacticEvent = await Events.CreateAsync(new Post.GalacticEvent
            { Name = "Event", ExpansionIdentifiers = [expansion.Identifier] });
        return (expansion, galacticEvent);
    }

    [Fact]
    public async Task Events_can_be_managed()
    {
        var (_, created) = await CreateEvent();
        var other = await Expansions.CreateAsync(new Post.Expansion { Name = "Other" });

        Assert.Null(created.Description);
        created.Name = "Changed";
        created.Description = "What it does";
        created.ExpansionIdentifiers = [other.Identifier];
        await Events.UpdateAsync(created);
        Assert.Equivalent(created, await Events.GetAsync(created.Identifier), strict: true);

        await Events.DeleteAsync(created.Identifier);
        await AssertFails(HttpStatusCode.NotFound, null, () => Events.GetAsync(created.Identifier));
    }

    [Fact]
    public async Task An_event_can_come_with_more_than_one_expansion()
    {
        var (expansion, created) = await CreateEvent();
        var other = await Expansions.CreateAsync(new Post.Expansion { Name = "Other" });

        created.ExpansionIdentifiers = [expansion.Identifier, other.Identifier];
        await Events.UpdateAsync(created);
        Assert.Equivalent(created, await Events.GetAsync(created.Identifier), strict: true);

        await AssertFails(HttpStatusCode.Conflict, "It has galactic events",
            () => Expansions.DeleteAsync(other.Identifier));
    }

    [Fact]
    public async Task A_long_description_is_refused()
    {
        var (_, created) = await CreateEvent();
        created.Description = new string('a', 2001);

        await AssertFails(HttpStatusCode.BadRequest, null, () => Events.UpdateAsync(created));
    }

    [Fact]
    public async Task An_event_needs_an_expansion()
    {
        await AssertFails(HttpStatusCode.NotFound, "Expansion could not be located",
            () => Events.CreateAsync(new Post.GalacticEvent { Name = "Event" }));
    }

    [Fact]
    public async Task Events_are_recorded_against_games()
    {
        var (expansion, galacticEvent) = await CreateEvent();
        var play = await Plays.CreateAsync(new Post.Play
        {
            Players = [await CreatePlayer()],
            GalacticEventIdentifiers = [galacticEvent.Identifier]
        });
        Assert.Equal("Event", Assert.Single((await Plays.GetAsync(play.Identifier)).GalacticEvents).Name);
        Assert.Single((await Plays.GetAsync()).Single(x => x.Identifier == play.Identifier).GalacticEvents);

        // Neither can be deleted while in use
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 game",
            () => Events.DeleteAsync(galacticEvent.Identifier));
        await AssertFails(HttpStatusCode.Conflict, "It has galactic events",
            () => Expansions.DeleteAsync(expansion.Identifier));

        var change = new API.Data.Put.Play(play);
        Assert.Equal([galacticEvent.Identifier], change.GalacticEventIdentifiers);
        change.GalacticEventIdentifiers = [];
        Assert.Empty((await Plays.UpdateAsync(change)).GalacticEvents);

        await Events.DeleteAsync(galacticEvent.Identifier);
        await Expansions.DeleteAsync(expansion.Identifier);
    }

    [Fact]
    public async Task A_game_cannot_have_events_that_do_not_exist()
    {
        var player = await CreatePlayer();

        await AssertFails(HttpStatusCode.NotFound, "Galactic events could not be located",
            () => Plays.CreateAsync(new Post.Play { Players = [player], GalacticEventIdentifiers = [Guid.NewGuid()] }));
    }
}
