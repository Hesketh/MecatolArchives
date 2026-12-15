using System.Net;
using Hesketh.MecatolArchives.API.Data;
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
    public async Task All_achievements_are_listed_with_the_date_they_were_earned()
    {
        var person = await People.CreateAsync(new Post.Person { Name = "Ada" });
        var other = await People.CreateAsync(new Post.Person { Name = "Grace" });
        var achievement = await CreateAchievement();

        await People.GrantAchievementAsync(person.Identifier, achievement.Identifier);

        var achievements = await People.GetAchievements(person.Identifier);
        Assert.Equal((await Achievements.GetAsync()).Count(), achievements.Count);
        Assert.Equal(achievements.Select(x => x.Achievement.Name).Order(), achievements.Select(x => x.Achievement.Name));
        var earned = Assert.Single(achievements, x => x.DateAccomplished != null);
        Assert.Equivalent(achievement, earned.Achievement, strict: true);
        Assert.Equal(DateTime.UtcNow, earned.DateAccomplished!.Value, TimeSpan.FromMinutes(1));
        Assert.All(await People.GetAchievements(other.Identifier), x => Assert.Null(x.DateAccomplished));
    }

    [Fact]
    public async Task Earning_an_achievement_again_keeps_the_first_date()
    {
        var person = await People.CreateAsync(new Post.Person { Name = "Ada" });
        var achievement = await CreateAchievement();

        await People.GrantAchievementAsync(person.Identifier, achievement.Identifier);
        var first = await GetDateEarned(person, achievement);
        await People.GrantAchievementAsync(person.Identifier, achievement.Identifier);

        Assert.NotNull(first);
        Assert.Equal(first, await GetDateEarned(person, achievement));
    }

    [Fact]
    public async Task Achievements_can_be_revoked()
    {
        var person = await People.CreateAsync(new Post.Person { Name = "Ada" });
        var other = await People.CreateAsync(new Post.Person { Name = "Grace" });
        var achievement = await CreateAchievement();
        await People.GrantAchievementAsync(person.Identifier, achievement.Identifier);
        await People.GrantAchievementAsync(other.Identifier, achievement.Identifier);

        await People.RevokeAchievementAsync(person.Identifier, achievement.Identifier);
        // Nothing happens when it has not been earned
        await People.RevokeAchievementAsync(person.Identifier, achievement.Identifier);

        Assert.Null(await GetDateEarned(person, achievement));
        Assert.NotNull(await GetDateEarned(other, achievement));
    }

    [Fact]
    public async Task Achievements_need_an_existing_person_and_achievement()
    {
        var missing = Guid.NewGuid();
        var person = (await People.CreateAsync(new Post.Person { Name = "Ada" })).Identifier;
        var achievement = (await CreateAchievement()).Identifier;

        await AssertFails(HttpStatusCode.NotFound, null, () => People.GetAchievements(missing));
        await AssertFails(HttpStatusCode.NotFound, null, () => People.GrantAchievementAsync(missing, achievement));
        await AssertFails(HttpStatusCode.NotFound, null, () => People.GrantAchievementAsync(person, missing));
        await AssertFails(HttpStatusCode.NotFound, null, () => People.RevokeAchievementAsync(missing, achievement));
        await AssertFails(HttpStatusCode.NotFound, null, () => People.RevokeAchievementAsync(person, missing));
    }

    [Fact]
    public async Task Deleting_a_person_also_removes_their_achievements()
    {
        var person = await People.CreateAsync(new Post.Person { Name = "Ada" });
        var achievement = await CreateAchievement();
        await People.GrantAchievementAsync(person.Identifier, achievement.Identifier);

        await People.DeleteAsync(person);

        // It could not be deleted if it was still earned by somebody
        await Achievements.DeleteAsync(achievement);
    }

    private Task<Achievement> CreateAchievement()
    {
        return Achievements.CreateAsync(new Post.Achievement { Name = "Test", Condition = "Win" });
    }

    private async Task<DateTime?> GetDateEarned(Person person, Achievement achievement)
    {
        return (await People.GetAchievements(person.Identifier))
            .Single(x => x.Achievement.Identifier == achievement.Identifier).DateAccomplished;
    }
}
