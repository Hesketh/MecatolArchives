using System.Net;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class SecretObjectiveTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private SecretObjectiveClient Objectives => CreateClients(ApiFactory.CreateToken([AuthPolicies.AdminRole]))
        .GetRequiredService<SecretObjectiveClient>();

    [Fact]
    public async Task Objectives_can_be_managed()
    {
        var expansion = await Expansions.CreateAsync(new Post.Expansion { Name = "Expansion" });
        var created = await Objectives.CreateAsync(new Post.SecretObjective
            { Name = "Objective", Description = "What to do", ExpansionIdentifier = expansion.Identifier });
        Assert.Equal(("Objective", "What to do", expansion.Identifier),
            (created.Name, created.Description, created.ExpansionIdentifier));
        Assert.Equivalent(created, await Objectives.GetAsync(created.Identifier), strict: true);

        Assert.Equal((ObjectivePhase.Status, null), (created.Phase, created.SucceededByIdentifier));

        var successor = await Objectives.CreateAsync(new Post.SecretObjective { Name = "Successor", Phase = ObjectivePhase.Agenda });
        Assert.Equal(ObjectivePhase.Agenda, successor.Phase);

        created.Name = "Changed";
        created.Phase = ObjectivePhase.Action;
        created.SucceededByIdentifier = successor.Identifier;
        created.Description = null;
        created.ExpansionIdentifier = null;
        await Objectives.UpdateAsync(created);
        Assert.Equivalent(created, await Objectives.GetAsync(created.Identifier), strict: true);
        Assert.Equivalent(created, (await Objectives.GetAsync()).Single(x => x.Identifier == created.Identifier), strict: true);

        await Objectives.DeleteAsync(created.Identifier);
        await AssertFails(HttpStatusCode.NotFound, null, () => Objectives.GetAsync(created.Identifier));
    }

    [Fact]
    public async Task An_expansion_with_objectives_cannot_be_deleted()
    {
        var expansion = await Expansions.CreateAsync(new Post.Expansion { Name = "Expansion" });
        var objective = await Objectives.CreateAsync(new Post.SecretObjective
            { Name = "Objective", ExpansionIdentifier = expansion.Identifier });

        await AssertFails(HttpStatusCode.Conflict, "It has secret objectives",
            () => Expansions.DeleteAsync(expansion.Identifier));

        await Objectives.DeleteAsync(objective.Identifier);
        await Expansions.DeleteAsync(expansion.Identifier);
    }

    [Fact]
    public async Task The_expansion_must_exist()
    {
        await AssertFails(HttpStatusCode.NotFound, "Expansion could not be located",
            () => Objectives.CreateAsync(new Post.SecretObjective { Name = "Objective", ExpansionIdentifier = Guid.NewGuid() }));

        var created = await Objectives.CreateAsync(new Post.SecretObjective { Name = "Objective" });
        created.ExpansionIdentifier = Guid.NewGuid();
        await AssertFails(HttpStatusCode.NotFound, "Expansion could not be located", () => Objectives.UpdateAsync(created));
    }

    [Fact]
    public async Task The_phase_must_exist()
    {
        await AssertFails(HttpStatusCode.BadRequest, null, () => Objectives.CreateAsync(
            new Post.SecretObjective { Name = "Objective", Phase = (ObjectivePhase)3 }));
    }

    [Fact]
    public async Task Objectives_cannot_succeed_each_other_in_a_circle()
    {
        const string circle = "An objective cannot be succeeded by itself or by one that it succeeds";
        await AssertFails(HttpStatusCode.NotFound, "The objective that succeeds it could not be located",
            () => Objectives.CreateAsync(new Post.SecretObjective { Name = "Objective", SucceededByIdentifier = Guid.NewGuid() }));

        var third = await Objectives.CreateAsync(new Post.SecretObjective { Name = "Third" });
        var second = await Objectives.CreateAsync(new Post.SecretObjective { Name = "Second", SucceededByIdentifier = third.Identifier });
        var first = await Objectives.CreateAsync(new Post.SecretObjective { Name = "First", SucceededByIdentifier = second.Identifier });

        foreach (var successor in new[] { first, second, third })
        {
            third.SucceededByIdentifier = successor.Identifier;
            await AssertFails(HttpStatusCode.Conflict, circle, () => Objectives.UpdateAsync(third));
        }
    }

    [Fact]
    public async Task An_objective_that_succeeds_another_cannot_be_deleted()
    {
        var later = await Objectives.CreateAsync(new Post.SecretObjective { Name = "Later" });
        var earlier = await Objectives.CreateAsync(new Post.SecretObjective { Name = "Earlier", SucceededByIdentifier = later.Identifier });

        await AssertFails(HttpStatusCode.Conflict, "It has succeeded another secret objective",
            () => Objectives.DeleteAsync(later.Identifier));

        await Objectives.DeleteAsync(earlier.Identifier);
        await Objectives.DeleteAsync(later.Identifier);
    }

    [Fact]
    public void Only_the_latest_version_in_the_chosen_expansions_is_available()
    {
        Guid codex = Guid.NewGuid(), later = Guid.NewGuid(), unrelated = Guid.NewGuid();
        SecretObjective Create(string name, Guid? expansion, SecretObjective? successor = null) => new()
        {
            Identifier = Guid.NewGuid(), Name = name, ExpansionIdentifier = expansion, SucceededByIdentifier = successor?.Identifier
        };
        var third = Create("Third", later);
        var second = Create("Second", codex, third);
        var first = Create("First", null, second);
        List<SecretObjective> all = [first, second, third, Create("Other", null)];
        string[] Names(params Guid[] chosen) => ExpansionRules.FindAvailable(all, chosen).Select(x => x.Name).ToArray();

        Assert.Equal(["First", "Other"], Names());
        Assert.Equal(["First", "Other"], Names(unrelated));
        Assert.Equal(["Second", "Other"], Names(codex));
        Assert.Equal(["Third", "Other"], Names(codex, later));
        // Even though the version in between is not in use
        Assert.Equal(["Third", "Other"], Names(later));
    }

    [Fact]
    public async Task A_long_description_is_refused()
    {
        var description = new string('a', 2001);
        await AssertFails(HttpStatusCode.BadRequest, null, () => Objectives.CreateAsync(
            new Post.SecretObjective { Name = "Objective", Description = description }));

        var created = await Objectives.CreateAsync(new Post.SecretObjective { Name = "Objective" });
        created.Description = description;
        await AssertFails(HttpStatusCode.BadRequest, null, () => Objectives.UpdateAsync(created));
    }
}
