using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.DB;
using Hesketh.MecatolArchives.DB.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

/// <summary>
/// Covers the migrations that move existing data
/// </summary>
public sealed class MigrationTests
{
    [Fact]
    public void Migrations_are_up_to_date_for_both_databases()
    {
        // Neither is connected to
        using var sqlite = new MecatolArchivesDbContext(new DbContextOptionsBuilder<MecatolArchivesDbContext>()
            .UseSqlite("Data Source=:memory:", x => x.MigrationsAssembly("DB.Migrations.Sqlite")).Options);
        Assert.False(sqlite.Database.HasPendingModelChanges());

        using var mssql = new MecatolArchivesDbContext(new DbContextOptionsBuilder<MecatolArchivesDbContext>()
            .UseSqlServer("Server=unused", x => x.MigrationsAssembly("DB.Migrations.Mssql")).Options);
        Assert.False(mssql.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Variants_are_split_into_house_rules_draft_plans_and_expansions()
    {
        var cancel = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancel);
        var options = new DbContextOptionsBuilder<MecatolArchivesDbContext>()
            .UseSqlite(connection, x => x.MigrationsAssembly("DB.Migrations.Sqlite")).Options;

        Guid full, plain, custom, none;
        await using (var db = new MecatolArchivesDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync("HouseRulesAndDraftPlans", cancel);

            // Some of the variants that came with the database were renamed, and one became something unrelated
            await db.Variants.Where(x => x.Name == "Standard")
                .ExecuteUpdateAsync(x => x.SetProperty(y => y.Name, "Mode - Standard"), cancel);
            await db.Variants.Where(x => x.Name == "Milty")
                .ExecuteUpdateAsync(x => x.SetProperty(y => y.Name, "4 / 4 / 4"), cancel);

            foreach (var name in new[]
                     {
                         "Build - Milty", "Build - Custom", "Draft - Milty", "Draft - Snake",
                         "HB - Absols Agendas", "HB - Existing", "HR - No Support Swaps",
                         "HR - Public Objectives Visible"
                     })
                db.Variants.Add(new Variant { Name = name });
            var existing = await AddExpansion(db, "Existing");
            await db.SaveChangesAsync(cancel);

            full = await AddPlay(db, "Build - Milty", "Draft - Milty", "HB - Absols Agendas", "HR - No Support Swaps",
                "HR - Public Objectives Visible", "Mode - Standard", "4 / 4 / 4");
            plain = await AddPlay(db, "Competitive", "Alliance");
            custom = await AddPlay(db, "Build - Custom", "Draft - Snake", "HB - Existing");
            db.Plays.Local.Single(x => x.Identifier == custom).Expansions = [existing];
            none = await AddPlay(db);
            await db.SaveChangesAsync(cancel);
        }

        await using (var db = new MecatolArchivesDbContext(options))
        {
            await db.Database.MigrateAsync(cancel);

            await AssertPlay(db, full, "Milty", ["No Support Swaps", "Public Objectives Visible"],
                ["4 / 4 / 4", "Standard"], ["Absols Agendas"]);
            await AssertPlay(db, plain, "Competitive", [], ["Alliance"], []);
            await AssertPlay(db, custom, "Custom", [], [], ["Existing"]);
            await AssertPlay(db, none, null, [], [], []);

            Assert.Equal(["4 / 4 / 4", "Alliance", "Pax Magnifica", "Standard"],
                await db.Variants.Select(x => x.Name).OrderBy(x => x).ToListAsync(cancel));
            Assert.Equal(["No Support Swaps", "Public Objectives Visible"],
                await db.HouseRules.Select(x => x.Name).OrderBy(x => x).ToListAsync(cancel));
            Assert.Equal(1, await db.Expansions.CountAsync(x => x.Name == "Absols Agendas", cancel));
            Assert.Equal(1, await db.Expansions.CountAsync(x => x.Name == "Existing", cancel));
            Assert.Equal(["Competitive", "Cooperative", "Custom", "Milty", "Prebuilt"],
                await db.DraftPlans.Select(x => x.Name).OrderBy(x => x).ToListAsync(cancel));
        }
    }

    [Fact]
    public async Task Unknown_people_added_by_hand_are_replaced_by_the_built_in_one()
    {
        var cancel = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancel);
        var options = new DbContextOptionsBuilder<MecatolArchivesDbContext>()
            .UseSqlite(connection, x => x.MigrationsAssembly("DB.Migrations.Sqlite")).Options;

        await using (var db = new MecatolArchivesDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync("SplitVariants", cancel);

            var unknown = new Person { Name = MecatolArchivesDbContext.UnknownName };
            var known = new Person { Name = "Ada" };
            // Only the identifier is read, as later columns are not there yet
            var faction = new Faction { Identifier = await db.Factions.Select(x => x.Identifier).FirstAsync(cancel) };
            db.Attach(faction);
            var colour = await db.Colours.FirstAsync(cancel);
            (await InsertPlay(db)).Players = new[] { unknown, unknown, known }.Select((person, index) => new Player
                { Person = person, Faction = faction, Colour = colour, Points = (uint)index }).ToList();
            await db.SaveChangesAsync(cancel);
        }

        await using (var db = new MecatolArchivesDbContext(options))
        {
            await db.Database.MigrateAsync(cancel);
            await AssertUnknown(builtIn: true);

            // No results are lost by going back, or by then updating again
            await db.GetService<IMigrator>().MigrateAsync("SplitVariants", cancel);
            await AssertUnknown(builtIn: false);
            await db.Database.MigrateAsync(cancel);
            await AssertUnknown(builtIn: true);
        }

        async Task AssertUnknown(bool builtIn)
        {
            await using var db = new MecatolArchivesDbContext(options);
            var unknown = await db.People.SingleAsync(x => x.Name == MecatolArchivesDbContext.UnknownName, cancel);
            Assert.Equal(builtIn, unknown.Identifier == API.Data.Person.UnknownIdentifier);
            Assert.Equal(["Ada", "_Unknown_", "_Unknown_"],
                await db.Players.OrderByDescending(x => x.Points).Select(x => x.Person.Name).ToListAsync(cancel));
        }
    }

    [Fact]
    public async Task Galactic_events_keep_their_expansion()
    {
        var cancel = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancel);
        var options = new DbContextOptionsBuilder<MecatolArchivesDbContext>()
            .UseSqlite(connection, x => x.MigrationsAssembly("DB.Migrations.Sqlite")).Options;

        await using (var db = new MecatolArchivesDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync("GalacticEventDescription", cancel);

            var expansion = await AddExpansion(db, "Existing");
            await db.SaveChangesAsync(cancel);
            await db.Database.ExecuteSqlAsync(
                $"INSERT INTO GalacticEvents (Identifier, Name, ExpansionIdentifier) VALUES ({Guid.NewGuid()}, 'Event', {expansion.Identifier})",
                cancel);
        }

        await using (var db = new MecatolArchivesDbContext(options))
        {
            await db.Database.MigrateAsync(cancel);
            await AssertLinked();

            // The expansion is kept by going back, and by then updating again
            await db.GetService<IMigrator>().MigrateAsync("GalacticEventDescription", cancel);
            await db.Database.MigrateAsync(cancel);
            await AssertLinked();
        }

        async Task AssertLinked()
        {
            await using var db = new MecatolArchivesDbContext(options);
            var galacticEvent = await db.GalacticEvents.SingleAsync(cancel);
            Assert.Equal("Existing", Assert.Single(galacticEvent.Expansions).Name);
        }
    }

    [Fact]
    public async Task Factions_from_expansions_are_linked_to_them()
    {
        var cancel = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancel);
        var options = new DbContextOptionsBuilder<MecatolArchivesDbContext>()
            .UseSqlite(connection, x => x.MigrationsAssembly("DB.Migrations.Sqlite")).Options;

        Guid game;
        await using (var db = new MecatolArchivesDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync("PlayImages", cancel);

            // One faction was deleted, and the new expansion had already been added by hand
            await db.Database.ExecuteSqlRawAsync("DELETE FROM Factions WHERE Name = 'The Nomad'", cancel);
            var added = await AddExpansion(db, "Thunders Edge");
            var play = await InsertPlay(db);
            play.Expansions = [added];
            await db.SaveChangesAsync(cancel);
            game = play.Identifier;
        }

        await using (var db = new MecatolArchivesDbContext(options))
        {
            await db.Database.MigrateAsync(cancel);
            await AssertLinked();

            // The game keeps its expansion by going back, and by then updating again
            await db.GetService<IMigrator>().MigrateAsync("PlayImages", cancel);
            await db.Database.MigrateAsync(cancel);
            await AssertLinked();
        }

        async Task AssertLinked()
        {
            await using var db = new MecatolArchivesDbContext(options);
            var factions = await db.Factions.ToListAsync(cancel);
            Assert.Equal(["Codex III: Vigil", "Thunder's Edge"],
                Names("The Council Keleres (The Mentak Coalition)"));
            Assert.Equal(["Prophecy of Kings"], Names("The Argent Flight"));
            Assert.Empty(Names("The Arborec"));
            Assert.Equal(9 + 3, factions.Sum(x => x.Expansions.Count));

            var play = await db.Plays.Include(x => x.Expansions).SingleAsync(x => x.Identifier == game, cancel);
            Assert.Equal("Thunder's Edge", Assert.Single(play.Expansions).Name);
            Assert.Equal(1, await db.Expansions.CountAsync(x => x.Name.StartsWith("Thunder"), cancel));

            IEnumerable<string> Names(string faction) =>
                factions.Single(x => x.Name == faction).Expansions.Select(x => x.Name).Order();
        }
    }

    [Fact]
    public async Task Hyperlanes_already_added_are_given_their_connections()
    {
        var cancel = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancel);
        var options = new DbContextOptionsBuilder<MecatolArchivesDbContext>()
            .UseSqlite(connection, x => x.MigrationsAssembly("DB.Migrations.Sqlite")).Options;
        await using var db = new MecatolArchivesDbContext(options);
        await db.GetService<IMigrator>().MigrateAsync("Drafts", cancel);

        var numbers = Enumerable.Range(83, 9).SelectMany(x => new[] { $"{x}A", $"{x}B" }).Append("19").ToList();
        foreach (var number in numbers)
            await db.Database.ExecuteSqlAsync(
                $"INSERT INTO Tiles (Number, ContentType, Content) VALUES ({number}, 'image/png', x'00')", cancel);

        await db.Database.MigrateAsync(cancel);

        // The same as a tile that is added from now on
        var tiles = await db.Tiles.ToDictionaryAsync(x => x.Number, cancel);
        Assert.All(numbers, x => Assert.Equal(
            TileQueries.WriteHyperlanes(API.Data.Hyperlanes.OfficialConnections(x)), tiles[x].Hyperlanes));
        Assert.All(numbers, x => Assert.Equal(x != "19", tiles[x].HasDetails));
    }

    [Fact]
    public async Task Drafts_that_were_already_there_are_given_the_usual_settings()
    {
        var cancel = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancel);
        var options = new DbContextOptionsBuilder<MecatolArchivesDbContext>()
            .UseSqlite(connection, x => x.MigrationsAssembly("DB.Migrations.Sqlite")).Options;
        await using var db = new MecatolArchivesDbContext(options);
        await db.GetService<IMigrator>().MigrateAsync("Companions", cancel);
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO Drafts (Identifier, Name, UtcCreated, Kind, Revision) VALUES ({Guid.NewGuid()}, 'Draft', {DateTime.UtcNow}, 0, 0)",
            cancel);

        await db.Database.MigrateAsync(cancel);

        var draft = await db.Drafts.SingleAsync(cancel);
        Assert.Equal((10u, 1.0), (draft.PointGoal, draft.RulesVersion));
    }

    [Fact]
    public async Task Companions_that_were_already_there_each_get_a_control_link()
    {
        var cancel = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancel);
        var options = new DbContextOptionsBuilder<MecatolArchivesDbContext>()
            .UseSqlite(connection, x => x.MigrationsAssembly("DB.Migrations.Sqlite")).Options;
        await using var db = new MecatolArchivesDbContext(options);
        await db.GetService<IMigrator>().MigrateAsync("MapTags", cancel);
        for (var i = 0; i < 2; i++)
        {
            var play = Guid.NewGuid();
            await db.Database.ExecuteSqlAsync(
                $"INSERT INTO Plays (Identifier, UtcDate, RulesVersion, PointGoal, Status) VALUES ({play}, {DateTime.UtcNow}, 1.0, 10, 1)", cancel);
            await db.Database.ExecuteSqlAsync(
                $"INSERT INTO Companions (PlayIdentifier, Link, ShownOnDraft, Revision) VALUES ({play}, {Guid.NewGuid()}, 1, 0)", cancel);
        }

        await db.Database.MigrateAsync(cancel);

        var links = await db.Companions.Select(x => x.ControlLink).ToListAsync(cancel);
        Assert.Equal(2, links.Distinct().Count());
        Assert.DoesNotContain(Guid.Empty, links);
        // Kept in the way that they are looked up by
        foreach (var link in links) Assert.True(await db.Companions.AnyAsync(x => x.ControlLink == link, cancel));
    }

    /// <summary>
    /// Adds an expansion with SQL, as later columns are not there yet
    /// </summary>
    private static async Task<Expansion> AddExpansion(MecatolArchivesDbContext db, string name)
    {
        var expansion = new Expansion { Identifier = Guid.NewGuid(), Name = name };
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO Expansions (Identifier, Name) VALUES ({expansion.Identifier}, {name})",
            TestContext.Current.CancellationToken);
        db.Attach(expansion);
        return expansion;
    }

    /// <summary>
    /// Adds a game with SQL, as later columns are not there yet
    /// </summary>
    private static async Task<Play> InsertPlay(MecatolArchivesDbContext db)
    {
        var play = new Play { Identifier = Guid.NewGuid() };
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO Plays (Identifier, UtcDate, RulesVersion, PointGoal) VALUES ({play.Identifier}, {play.UtcDate}, 1.0, 10)",
            TestContext.Current.CancellationToken);
        db.Attach(play);
        return play;
    }

    private static async Task<Guid> AddPlay(MecatolArchivesDbContext db, params string[] variants)
    {
        var play = await InsertPlay(db);
        play.Variants = await db.Variants.Where(x => variants.Contains(x.Name)).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(variants.Length, play.Variants.Count);
        return play.Identifier;
    }

    private static async Task AssertPlay(MecatolArchivesDbContext db, Guid identifier, string? draftPlan,
        string[] houseRules, string[] variants, string[] expansions)
    {
        var play = await db.Plays.Include(x => x.DraftPlan).Include(x => x.HouseRules).Include(x => x.Variants)
            .Include(x => x.Expansions)
            .SingleAsync(x => x.Identifier == identifier, TestContext.Current.CancellationToken);
        // Every game was over by the time that it was recorded
        Assert.Equal((int)API.Data.PlayStatus.Finished, play.Status);
        Assert.Equal(draftPlan, play.DraftPlan?.Name);
        Assert.Equal(houseRules, play.HouseRules.Select(x => x.Name).Order());
        Assert.Equal(variants, play.Variants.Select(x => x.Name).Order());
        Assert.Equal(expansions, play.Expansions.Select(x => x.Name).Order());
    }
}
