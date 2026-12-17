using System.Net;
using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.DB;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class StartupTests(SqliteApiFactory factory) : ApiTest(factory)
{
    [Theory]
    [InlineData("")]
    [InlineData("oracle")]
    public void An_unknown_database_mode_is_explained(string mode)
    {
        using var misconfigured = Factory.WithWebHostBuilder(builder => builder.UseSetting("DatabaseMode", mode));

        var exception = Assert.Throws<InvalidOperationException>(() => misconfigured.CreateClient());
        Assert.Contains("DatabaseMode", exception.Message);
    }

    [Fact]
    public async Task A_new_database_starts_with_the_data_from_the_game()
    {
        Assert.NotEmpty(await Factions.GetAsync());
        Assert.NotEmpty(await Colours.GetAsync());
        Assert.NotEmpty(await Expansions.GetAsync());
        Assert.NotEmpty(await Variants.GetAsync());
        var unknown = Assert.Single(await People.GetAsync());
        Assert.Equal(Person.UnknownIdentifier, unknown.Identifier);
        Assert.True(unknown.HideFromStatistics);
        Assert.Contains(await Factions.GetAsync(), x => x.Identifier == Faction.UnknownIdentifier);
        Assert.Empty(await Plays.GetAsync());
    }

    /// <summary>
    /// The API does not start if the models, or the data that comes with them, change without a migration
    /// </summary>
    [Theory]
    [InlineData("sqlite")]
    [InlineData("mssql")]
    public void Every_model_change_has_a_migration(string mode)
    {
        // Neither of these connects to a database
        var options = new DbContextOptionsBuilder<MecatolArchivesDbContext>();
        if (mode == "sqlite")
            options.UseSqlite("Data Source=unused", x => x.MigrationsAssembly("DB.Migrations.Sqlite"));
        else
            options.UseSqlServer("Server=unused", x => x.MigrationsAssembly("DB.Migrations.Mssql"));

        using var db = new MecatolArchivesDbContext(options.Options);

        Assert.NotEmpty(db.Database.GetMigrations());
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    public async Task Api_documentation_is_only_available_in_development(string environment, HttpStatusCode expected)
    {
        await using var other = Factory.WithWebHostBuilder(builder => builder.UseEnvironment(environment));

        using var response = await other.CreateClient()
            .GetAsync("swagger/v1/swagger.json", TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Requests_are_redirected_when_https_is_turned_on()
    {
        await using var secure = Factory.WithWebHostBuilder(builder => builder
            .UseSetting("Https", "true").UseSetting("HTTPS_PORT", "443"));

        using var response = await secure.CreateClient(new() { AllowAutoRedirect = false })
            .GetAsync("variants", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal("https://localhost/variants", response.Headers.Location?.ToString());
    }
}
