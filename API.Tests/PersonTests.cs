using System.Net;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;
using Put = Hesketh.MecatolArchives.API.Data.Put;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class PersonTests(SqliteApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task People_are_listed_by_name_with_their_default_colour()
    {
        var colour = await CreateColour();
        var second = await People.CreateAsync(new Post.Person { Name = "List B", DefaultColourId = colour.Identifier });
        var first = await People.CreateAsync(new Post.Person { Name = "List A", HideFromStatistics = true });

        var people = (await People.GetAsync()).Where(x => x.Name.StartsWith("List ")).ToList();

        Assert.Equal([first.Identifier, second.Identifier], people.Select(x => x.Identifier));
        Assert.Equal([true, false], people.Select(x => x.HideFromStatistics));
        Assert.Equal([null, colour.Identifier], people.Select(x => x.DefaultColour?.Identifier));
    }

    [Fact]
    public async Task People_can_be_changed()
    {
        var colour = await CreateColour();
        var person = await People.CreateAsync(new Post.Person { Name = "Before" });

        await People.UpdateAsync(new Put.Person(person)
            { Name = "After", HideFromStatistics = true, DefaultColourId = colour.Identifier });

        var saved = await People.GetAsync(person.Identifier);
        Assert.Equal("After", saved.Name);
        Assert.True(saved.HideFromStatistics);
        Assert.Equal(colour.Identifier, saved.DefaultColour?.Identifier);

        // The colour is kept unless it is removed
        await People.UpdateAsync(new Put.Person(saved) { Name = "Again" });
        Assert.Equal(colour.Identifier, (await People.GetAsync(person.Identifier)).DefaultColour?.Identifier);

        await People.UpdateAsync(new Put.Person(saved) { DefaultColourId = null });
        Assert.Null((await People.GetAsync(person.Identifier)).DefaultColour);
    }

    [Fact]
    public async Task An_unknown_default_colour_is_rejected()
    {
        const string message = "The colour could not be found";
        var person = await People.CreateAsync(new Post.Person { Name = "Colourless" });

        await AssertFails(HttpStatusCode.NotFound, message, () => People.CreateAsync(
            new Post.Person { Name = "Not created", DefaultColourId = Guid.NewGuid() }));
        await AssertFails(HttpStatusCode.NotFound, message, () => People.UpdateAsync(
            new Put.Person(person) { Name = "Not changed", DefaultColourId = Guid.NewGuid() }));

        var names = (await People.GetAsync()).Select(x => x.Name).ToList();
        Assert.Contains("Colourless", names);
        Assert.DoesNotContain("Not created", names);
        Assert.DoesNotContain("Not changed", names);
    }

    [Fact]
    public async Task Missing_people_are_not_found()
    {
        var missing = Guid.NewGuid();

        await AssertFails(HttpStatusCode.NotFound, null, () => People.GetAsync(missing));
        await AssertFails(HttpStatusCode.NotFound, null, () => People.DeleteAsync(missing));
        await AssertFails(HttpStatusCode.NotFound, null, () => People.UpdateAsync(
            new Put.Person { Identifier = missing, Name = "Missing" }));
    }

    [Fact]
    public async Task People_without_games_can_be_deleted()
    {
        var person = await People.CreateAsync(new Post.Person { Name = "Ada" });

        await People.DeleteAsync(person);

        await AssertFails(HttpStatusCode.NotFound, null, () => People.GetAsync(person.Identifier));
    }
}
