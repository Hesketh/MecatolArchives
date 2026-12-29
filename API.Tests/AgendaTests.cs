using System.Net;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class AgendaTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private AgendaClient Agendas => CreateClients(ApiFactory.CreateToken([AuthPolicies.AdminRole]))
        .GetRequiredService<AgendaClient>();

    private async Task<Guid> CreateExpansion(string name)
    {
        return (await Expansions.CreateAsync(new Post.Expansion { Name = name })).Identifier;
    }

    [Fact]
    public async Task Agendas_can_be_managed()
    {
        Guid own = await CreateExpansion("Own"), first = await CreateExpansion("First"), second = await CreateExpansion("Second");
        var created = await Agendas.CreateAsync(new Post.Agenda
        {
            Name = "New Constitution", Type = AgendaType.Directive, Choice = AgendaChoice.ForOrAgainst,
            Description = "When revealed", ForEffect = "Discard laws", AgainstEffect = "No effect",
            ExpansionIdentifier = own, RemovedByIdentifiers = [first, second]
        });
        Assert.Equal(("New Constitution", AgendaType.Directive, AgendaChoice.ForOrAgainst, own),
            (created.Name, created.Type, created.Choice, created.ExpansionIdentifier));
        Assert.Equal(("When revealed", "Discard laws", "No effect"),
            (created.Description, created.ForEffect, created.AgainstEffect));
        Assert.Equal(new[] { first, second }.Order(), created.RemovedByIdentifiers.Order());
        Assert.Equivalent(created, await Agendas.GetAsync(created.Identifier), strict: true);

        created.Name = "Changed";
        created.Type = AgendaType.Law;
        created.Choice = AgendaChoice.IndustrialPlanet;
        created.Description = "Attach";
        created.ForEffect = created.AgainstEffect = null;
        created.ExpansionIdentifier = null;
        created.RemovedByIdentifiers = [own];
        await Agendas.UpdateAsync(created);
        Assert.Equivalent(created, await Agendas.GetAsync(created.Identifier), strict: true);
        Assert.Equivalent(created, (await Agendas.GetAsync()).Single(x => x.Identifier == created.Identifier), strict: true);

        await Agendas.DeleteAsync(created.Identifier);
        await AssertFails(HttpStatusCode.NotFound, null, () => Agendas.GetAsync(created.Identifier));
        // It only removed the agenda, so it is left
        await Expansions.GetAsync(own);
    }

    [Fact]
    public async Task Agendas_can_change_points()
    {
        var created = await Agendas.CreateAsync(new Post.Agenda
        {
            Name = "Political Censure", Type = AgendaType.Law, Choice = AgendaChoice.Player,
            Points = [Change(AgendaMoment.Gained, 1), Change(AgendaMoment.Lost, -1)]
        });
        Assert.Equal([(AgendaMoment.Gained, 1), (AgendaMoment.Lost, -1)], created.Points.Select(x => (x.When, x.Points)));

        // One is kept, one is removed and one is added
        created.Points = [Change(AgendaMoment.Gained, 2), Change(AgendaMoment.Repealed, -1)];
        await Agendas.UpdateAsync(created);
        Assert.Equivalent(created, await Agendas.GetAsync(created.Identifier), strict: true);

        await Check("An agenda cannot change points by nothing", Change(AgendaMoment.Gained, 0));
        await Check(null, Change(AgendaMoment.Gained, 4));
        await Check(null, Change((AgendaMoment)9, 1));
        await Check("An agenda can only change the points of the same players once at a time",
            Change(AgendaMoment.Gained, 1), Change(AgendaMoment.Gained, 2));
        await Check("Only an agenda that is voted for or against can change points for each of them",
            Change(AgendaMoment.For, 1, AgendaTarget.VotedFor));
        await Check("Only the points of its owner can change then", Change(AgendaMoment.Gained, 1, AgendaTarget.MostPoints));
        Assert.Equivalent(created, await Agendas.GetAsync(created.Identifier), strict: true);

        created.Type = AgendaType.Directive;
        await Check("Only a law can be lost or repealed", Change(AgendaMoment.Lost, -1));
        created.Choice = AgendaChoice.ForOrAgainst;
        await Check("An agenda that is voted for or against has no owner", Change(AgendaMoment.Gained, 1));
        await Check("An agenda that is voted for or against has no owner", Change(AgendaMoment.For, 1));

        await Agendas.DeleteAsync(created.Identifier);

        Task Check(string? message, params AgendaPoints[] points) => AssertFails(HttpStatusCode.BadRequest, message,
            () => Agendas.UpdateAsync(new Agenda
            {
                Identifier = created.Identifier, Name = created.Name, Type = created.Type, Choice = created.Choice, Points = points
            }));

        static AgendaPoints Change(AgendaMoment when, int points, AgendaTarget target = AgendaTarget.Owner) =>
            new() { When = when, Target = target, Points = points };
    }

    [Fact]
    public async Task An_expansion_with_agendas_cannot_be_deleted()
    {
        var expansion = await CreateExpansion("Expansion");
        var agenda = await Agendas.CreateAsync(new Post.Agenda { Name = "Agenda", ExpansionIdentifier = expansion });

        await AssertFails(HttpStatusCode.Conflict, "It has agendas", () => Expansions.DeleteAsync(expansion));

        await Agendas.DeleteAsync(agenda.Identifier);
        await Expansions.DeleteAsync(expansion);
    }

    [Fact]
    public async Task Deleting_an_expansion_puts_back_the_agendas_that_it_removed()
    {
        var expansion = await CreateExpansion("Expansion");
        var agenda = await Agendas.CreateAsync(new Post.Agenda { Name = "Agenda", RemovedByIdentifiers = [expansion] });

        await Expansions.DeleteAsync(expansion);
        Assert.Empty((await Agendas.GetAsync(agenda.Identifier)).RemovedByIdentifiers);
    }

    [Fact]
    public async Task An_agenda_that_makes_no_sense_is_refused()
    {
        var expansion = await CreateExpansion("Expansion");
        var saved = await Agendas.CreateAsync(new Post.Agenda { Name = "Agenda" });

        await Check(HttpStatusCode.NotFound, "Expansion could not be located", expansionIdentifier: Guid.NewGuid());
        await Check(HttpStatusCode.NotFound, "Expansions that remove it could not be located", removedBy: [Guid.NewGuid()]);
        await Check(HttpStatusCode.Conflict, "An agenda cannot be removed by the expansion that it comes with",
            expansionIdentifier: expansion, removedBy: [expansion]);

        const string effects = "Only an agenda that is voted for or against can have effects for each of them";
        await Check(HttpStatusCode.BadRequest, effects, AgendaChoice.Player, forEffect: "Effect");
        await Check(HttpStatusCode.BadRequest, effects, AgendaChoice.Player, againstEffect: "Effect");

        await Check(HttpStatusCode.BadRequest, null, (AgendaChoice)99);
        await Check(HttpStatusCode.BadRequest, null, type: (AgendaType)2);
        var tooLong = new string('a', 2001);
        await Check(HttpStatusCode.BadRequest, null, description: tooLong);
        await Check(HttpStatusCode.BadRequest, null, forEffect: tooLong);
        await Check(HttpStatusCode.BadRequest, null, againstEffect: tooLong);

        // None of the refused changes were kept
        Assert.Equivalent(saved, await Agendas.GetAsync(saved.Identifier), strict: true);

        async Task Check(HttpStatusCode status, string? message, AgendaChoice choice = AgendaChoice.ForOrAgainst,
            AgendaType type = AgendaType.Law, string? description = null, string? forEffect = null,
            string? againstEffect = null, Guid? expansionIdentifier = null, Guid[]? removedBy = null)
        {
            await AssertFails(status, message, () => Agendas.CreateAsync(new Post.Agenda
            {
                Name = "Agenda", Type = type, Choice = choice, Description = description, ForEffect = forEffect,
                AgainstEffect = againstEffect, ExpansionIdentifier = expansionIdentifier, RemovedByIdentifiers = removedBy ?? []
            }));
            await AssertFails(status, message, () => Agendas.UpdateAsync(new Agenda
            {
                Identifier = saved.Identifier,
                Name = "Agenda", Type = type, Choice = choice, Description = description, ForEffect = forEffect,
                AgainstEffect = againstEffect, ExpansionIdentifier = expansionIdentifier, RemovedByIdentifiers = removedBy ?? []
            }));
        }
    }

    [Fact]
    public void Agendas_are_available_unless_a_chosen_expansion_removes_them()
    {
        Guid kings = Guid.NewGuid(), homebrew = Guid.NewGuid(), unrelated = Guid.NewGuid();
        List<Agenda> all =
        [
            new() { Name = "Mutiny", RemovedByIdentifiers = [homebrew] },
            new() { Name = "Core Mining", RemovedByIdentifiers = [kings, homebrew] },
            new() { Name = "Search Warrant", ExpansionIdentifier = kings },
            new() { Name = "Homebrew", ExpansionIdentifier = homebrew }
        ];
        string[] Names(params Guid[] chosen) => ExpansionRules.FindAvailable(all, chosen).Select(x => x.Name).ToArray();

        Assert.Equal(["Mutiny", "Core Mining"], Names());
        Assert.Equal(["Mutiny", "Core Mining"], Names(unrelated));
        Assert.Equal(["Mutiny", "Search Warrant"], Names(kings));
        Assert.Equal(["Homebrew"], Names(homebrew));
        Assert.Equal(["Search Warrant", "Homebrew"], Names(kings, homebrew));
    }
}
