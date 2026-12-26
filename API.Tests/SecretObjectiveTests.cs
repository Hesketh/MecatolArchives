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

        created.Name = "Changed";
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
