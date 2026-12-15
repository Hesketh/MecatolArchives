using Hesketh.MecatolArchives.API.Data;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

/// <summary>
/// The point goal is 10 in every game, so 5 points is 50%
/// </summary>
public sealed class StatisticsTests(SqliteApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Results_are_added_up_for_each_person_and_faction()
    {
        var ada = await CreatePlayer(points: 10, winner: true);
        var grace = await CreatePlayer(points: 5);
        await CreatePlay([ada, grace]);
        await CreatePlay([With(ada, 4, false), With(grace, 10, true)]);
        await CreatePlay([With(ada, 10, true), With(grace, 0, false)]);

        var people = await Statistics.GetPeopleStatistics();
        AssertStatistic(people, ada.PersonIdentifier, plays: 3, wins: 2, points: 80);
        AssertStatistic(people, grace.PersonIdentifier, plays: 3, wins: 1, points: 50);

        var factions = await Statistics.GetFactionStatistics();
        AssertStatistic(factions, ada.FactionIdentifier, plays: 3, wins: 2, points: 80);
        AssertStatistic(factions, grace.FactionIdentifier, plays: 3, wins: 1, points: 50);
    }

    [Fact]
    public async Task A_persons_results_are_split_by_faction()
    {
        var ada = await CreatePlayer(points: 10, winner: true);
        var other = await CreatePlayer(points: 5);
        await CreatePlay([ada, other]);
        var swapped = With(ada, 6, false);
        swapped.FactionIdentifier = other.FactionIdentifier;
        await CreatePlay([swapped, await CreatePlayer(points: 10, winner: true)]);

        var statistics = await Statistics.GetPersonFactionStatistics(ada.PersonIdentifier);

        AssertStatistic(statistics, ada.FactionIdentifier, plays: 1, wins: 1, points: 100);
        AssertStatistic(statistics, other.FactionIdentifier, plays: 1, wins: 0, points: 60);
        Assert.Equal((2, 1), (statistics.Overall.Plays, statistics.Overall.Wins));
        Assert.Equal(80, statistics.Overall.PointPercentage, 6);

        // Factions they have not played are included, so that the number remaining can be shown
        Assert.Equal((await Factions.GetAsync()).Count(x => !x.HideFromStatistics), statistics.Stats.Count);
        Assert.Equal(2, statistics.Stats.Count(x => x.Plays > 0));
    }

    [Fact]
    public async Task A_factions_results_are_split_by_person()
    {
        var ada = await CreatePlayer(points: 10, winner: true);
        var grace = await CreatePlayer(points: 5);
        await CreatePlay([ada, grace]);
        grace.FactionIdentifier = ada.FactionIdentifier;
        await CreatePlay([With(grace, 8, true)]);

        var statistics = await Statistics.GetFactionPeopleStatistics(ada.FactionIdentifier);

        Assert.Equal(2, statistics.Stats.Count);
        AssertStatistic(statistics, ada.PersonIdentifier, plays: 1, wins: 1, points: 100);
        AssertStatistic(statistics, grace.PersonIdentifier, plays: 1, wins: 1, points: 80);
        Assert.Equal(90, statistics.Overall.PointPercentage, 6);
    }

    [Fact]
    public async Task Games_without_a_winner_are_not_counted()
    {
        var player = await CreatePlayer(points: 9);
        await CreatePlay([player]);

        Assert.Null(Find(await Statistics.GetPeopleStatistics(), player.PersonIdentifier));
        Assert.Empty((await Statistics.GetFactionPeopleStatistics(player.FactionIdentifier)).Stats);
        Assert.Equal(0, Find(await Statistics.GetFactionStatistics(), player.FactionIdentifier)!.Plays);
        Assert.Equal(0, (await Statistics.GetPersonFactionStatistics(player.PersonIdentifier)).Overall.Plays);
    }

    [Fact]
    public async Task Hidden_people_and_factions_are_not_listed()
    {
        var player = await CreatePlayer(points: 10, winner: true, hidePerson: true, hideFaction: true);
        await CreatePlay([player]);

        Assert.Null(Find(await Statistics.GetPeopleStatistics(), player.PersonIdentifier));
        Assert.Null(Find(await Statistics.GetFactionStatistics(), player.FactionIdentifier));
        Assert.Null(Find(await Statistics.GetPersonFactionStatistics(player.PersonIdentifier),
            player.FactionIdentifier));
    }

    private static Post.Player With(Post.Player player, uint points, bool winner)
    {
        return new Post.Player
        {
            PersonIdentifier = player.PersonIdentifier,
            FactionIdentifier = player.FactionIdentifier,
            ColourIdentifier = player.ColourIdentifier,
            Points = points,
            Winner = winner
        };
    }

    private static Statistic? Find(Statistics statistics, Guid identifier)
    {
        return statistics.Stats.SingleOrDefault(x => x.LinkedIdentifier == identifier);
    }

    private static void AssertStatistic(Statistics statistics, Guid identifier, int plays, int wins, double points)
    {
        var statistic = Find(statistics, identifier);
        Assert.NotNull(statistic);
        Assert.Equal((plays, wins, plays - wins), (statistic.Plays, statistic.Wins, statistic.Losses));
        Assert.Equal(100.0 * wins / plays, statistic.WinPercentage, 6);
        Assert.Equal(points, statistic.PointPercentage, 6);
    }
}
