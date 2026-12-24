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
    public async Task Results_can_be_filtered_by_the_number_of_players()
    {
        var ada = await CreatePlayer();
        Post.Player[] others =
        [
            await CreatePlayer(), await CreatePlayer(), await CreatePlayer(), await CreatePlayer(hidePerson: true)
        ];
        // Ada wins with three players, then loses with four and five
        await CreatePlay([With(ada, 10, true), ..others[..2]]);
        await CreatePlay([With(ada, 5, false), With(others[0], 10, true), ..others[1..3]]);
        await CreatePlay([With(ada, 0, false), With(others[0], 10, true), ..others[1..]]);

        await AssertAda([], plays: 3, wins: 1, points: 50);
        await AssertAda([3], plays: 1, wins: 1, points: 100);
        await AssertAda([3, 5], plays: 2, wins: 1, points: 50);
        // Hidden people still count as players
        await AssertAda([5], plays: 1, wins: 0, points: 0);

        Assert.Null(Find(await Statistics.GetPeopleStatistics(new PlayFilter { PlayerCounts = [3] }), others[2].PersonIdentifier));
        Assert.Empty((await Statistics.GetPeopleStatistics(new PlayFilter { PlayerCounts = [8] })).Stats);
        // Factions are listed even if they have not been played
        Assert.Equal(0, Find(await Statistics.GetFactionStatistics(new PlayFilter { PlayerCounts = [3] }), others[2].FactionIdentifier)!.Plays);
        Assert.Equal(0, (await Statistics.GetFactionStatistics(new PlayFilter { PlayerCounts = [8] })).Overall.Plays);

        async Task AssertAda(int[] playerCounts, int plays, int wins, double points)
        {
            var filter = new PlayFilter { PlayerCounts = playerCounts };
            AssertStatistic(await Statistics.GetPeopleStatistics(filter), ada.PersonIdentifier, plays, wins,
                points);
            AssertStatistic(await Statistics.GetFactionStatistics(filter), ada.FactionIdentifier, plays, wins,
                points);
        }
    }

    [Fact]
    public async Task Player_counts_are_only_listed_if_there_is_a_finished_game()
    {
        // Other tests share the database, so these are numbers of players that they do not use
        await CreateGame(10, winner: true);
        await CreateGame(9, winner: true);
        await CreateGame(9, winner: true);
        await CreateGame(11, winner: false);

        Assert.Equal([9, 10], (await Statistics.GetPlayerCounts()).Where(x => x > 8));

        async Task CreateGame(int playerCount, bool winner)
        {
            var players = new List<Post.Player> { await CreatePlayer(winner: winner) };
            while (players.Count < playerCount)
                players.Add(await CreatePlayer());
            await CreatePlay(players.ToArray());
        }
    }

    [Fact]
    public async Task Results_can_be_filtered_by_expansion()
    {
        var first = await Expansions.CreateAsync(new Post.Expansion { Name = "First" });
        var second = await Expansions.CreateAsync(new Post.Expansion { Name = "Second" });
        var ada = await CreatePlayer(points: 10, winner: true);
        var grace = await CreatePlayer();
        // One game each with no expansions, the first, the second and both. The last has another player.
        await CreateGame([], ada);
        await CreateGame([first], ada);
        await CreateGame([second], ada);
        await CreateGame([first, second], ada, grace);

        await AssertPlays(4, new PlayFilter());
        await AssertPlays(2, new PlayFilter { WithExpansions = [first.Identifier] });
        await AssertPlays(2, new PlayFilter { WithoutExpansions = [first.Identifier] });
        await AssertPlays(1, new PlayFilter { WithExpansions = [first.Identifier, second.Identifier] });
        await AssertPlays(1, new PlayFilter { WithoutExpansions = [first.Identifier, second.Identifier] });
        await AssertPlays(1, new PlayFilter
            { WithExpansions = [first.Identifier], WithoutExpansions = [second.Identifier] });
        await AssertPlays(1, new PlayFilter { PlayerCounts = [2], WithExpansions = [first.Identifier] });
        await AssertPlays(0, new PlayFilter { PlayerCounts = [2], WithoutExpansions = [first.Identifier] });

        Task CreateGame(Expansion[] expansions, params Post.Player[] players)
        {
            return Plays.CreateAsync(new Post.Play
            {
                Players = players,
                ExpansionIdentifiers = expansions.Select(x => x.Identifier).ToArray()
            });
        }

        async Task AssertPlays(int plays, PlayFilter filter)
        {
            Assert.Equal(plays, Find(await Statistics.GetPeopleStatistics(filter), ada.PersonIdentifier)?.Plays ?? 0);
            Assert.Equal(plays, Find(await Statistics.GetFactionStatistics(filter), ada.FactionIdentifier)!.Plays);
        }
    }

    [Fact]
    public async Task Results_can_be_filtered_by_the_people_in_the_game()
    {
        var ada = await CreatePlayer(points: 10, winner: true);
        var grace = await CreatePlayer();
        var joan = await CreatePlayer();
        var hidden = await CreatePlayer(hidePerson: true);
        await CreatePlay([ada, grace]);
        await CreatePlay([ada, joan, hidden]);
        await CreatePlay([ada, grace, joan]);
        await CreatePlay([With(grace, 10, true), joan]);

        await AssertPlays(adas: 3, graces: 3, joans: 3);
        await AssertPlays(adas: 3, graces: 2, joans: 2, ada);
        await AssertPlays(adas: 2, graces: 3, joans: 2, grace);
        // Everybody chosen has to have been in the game
        await AssertPlays(adas: 2, graces: 2, joans: 1, ada, grace);
        await AssertPlays(adas: 1, graces: 1, joans: 1, joan, grace, ada);
        // Hidden people can be chosen, although they are still not listed
        await AssertPlays(adas: 1, graces: 0, joans: 1, hidden);

        await AssertWithout(adas: 1, graces: 1, joans: 0, [], [joan]);
        // Nobody left out can have been in the game
        await AssertWithout(adas: 1, graces: 0, joans: 1, [], [grace]);
        await AssertWithout(adas: 0, graces: 0, joans: 0, [], [grace, joan]);
        await AssertWithout(adas: 2, graces: 3, joans: 2, [], [hidden]);
        await AssertWithout(adas: 0, graces: 1, joans: 1, [grace, joan], [ada]);
        await AssertWithout(adas: 0, graces: 0, joans: 0, [ada], [ada]);

        var both = new PlayFilter { PlayerCounts = [2], WithPeople = [grace.PersonIdentifier] };
        Assert.Equal(1, Find(await Statistics.GetPeopleStatistics(both), ada.PersonIdentifier)!.Plays);

        Task AssertPlays(int adas, int graces, int joans, params Post.Player[] with)
        {
            return AssertWithout(adas, graces, joans, with, []);
        }

        async Task AssertWithout(int adas, int graces, int joans, Post.Player[] with, Post.Player[] without)
        {
            var filter = new PlayFilter
            {
                WithPeople = with.Select(x => x.PersonIdentifier).ToArray(),
                WithoutPeople = without.Select(x => x.PersonIdentifier).ToArray()
            };
            var people = await Statistics.GetPeopleStatistics(filter);
            var factions = await Statistics.GetFactionStatistics(filter);
            foreach (var (player, plays) in new[] { (ada, adas), (grace, graces), (joan, joans) })
            {
                Assert.Equal(plays, Find(people, player.PersonIdentifier)?.Plays ?? 0);
                Assert.Equal(plays, Find(factions, player.FactionIdentifier)!.Plays);
            }
        }
    }

    [Fact]
    public async Task Results_can_be_filtered_by_the_factions_in_the_game()
    {
        var ada = await CreatePlayer(points: 10, winner: true);
        var grace = await CreatePlayer();
        var joan = await CreatePlayer();
        await CreatePlay([ada, grace]);
        await CreatePlay([ada, joan]);
        await CreatePlay([ada, grace, joan]);

        await AssertPlays(3, new PlayFilter { WithFactions = [ada.FactionIdentifier] });
        await AssertPlays(1, new PlayFilter { WithFactions = [grace.FactionIdentifier, joan.FactionIdentifier] });
        await AssertPlays(1, new PlayFilter { WithoutFactions = [grace.FactionIdentifier] });
        await AssertPlays(1, new PlayFilter
            { WithFactions = [grace.FactionIdentifier], WithoutFactions = [joan.FactionIdentifier] });

        // Ada was in every game, so has as many plays as there are matching games
        async Task AssertPlays(int plays, PlayFilter filter)
        {
            Assert.Equal(plays, Find(await Statistics.GetPeopleStatistics(filter), ada.PersonIdentifier)!.Plays);
            Assert.Equal(plays, Find(await Statistics.GetFactionStatistics(filter), ada.FactionIdentifier)!.Plays);
        }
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
    public async Task Games_without_points_only_count_towards_wins()
    {
        var ada = await CreatePlayer();
        var grace = await CreatePlayer();
        await CreatePlay([With(ada, 10, true), With(grace, 0, false)]);
        await CreatePlay([With(ada, 0, true), With(grace, 0, false)]);
        await CreatePlay([With(ada, 6, false), With(grace, 10, true)]);

        Statistics[] all =
        [
            await Statistics.GetPeopleStatistics(),
            await Statistics.GetFactionPeopleStatistics(ada.FactionIdentifier),
            await Statistics.GetFactionStatistics(),
            await Statistics.GetPersonFactionStatistics(ada.PersonIdentifier)
        ];
        AssertStatistic(all[0], ada.PersonIdentifier, plays: 3, wins: 2, points: 80);
        AssertStatistic(all[1], ada.PersonIdentifier, plays: 3, wins: 2, points: 80);
        AssertStatistic(all[2], ada.FactionIdentifier, plays: 3, wins: 2, points: 80);
        AssertStatistic(all[3], ada.FactionIdentifier, plays: 3, wins: 2, points: 80);
        Assert.Equal(80, all[1].Overall.PointPercentage, 6);
        Assert.Equal(80, all[3].Overall.PointPercentage, 6);

        // Zero points still counts when somebody else scored
        AssertStatistic(all[0], grace.PersonIdentifier, plays: 3, wins: 1, points: 50);
    }

    [Fact]
    public async Task Points_past_the_goal_count_as_reaching_it()
    {
        var ada = await CreatePlayer();
        var grace = await CreatePlayer();
        var play = await CreatePlay([With(ada, 11, true), With(grace, 5, false)]);
        await CreatePlay([With(ada, 5, false), With(grace, 10, true)]);

        // Each game is capped before averaging, so the extra point does not make up for the other game
        var people = await Statistics.GetPeopleStatistics();
        AssertStatistic(people, ada.PersonIdentifier, plays: 2, wins: 1, points: 75);
        AssertStatistic(await Statistics.GetFactionStatistics(), ada.FactionIdentifier, plays: 2, wins: 1,
            points: 75);
        AssertStatistic(await Statistics.GetPersonFactionStatistics(ada.PersonIdentifier), ada.FactionIdentifier,
            plays: 2, wins: 1, points: 75);
        AssertStatistic(await Statistics.GetFactionPeopleStatistics(ada.FactionIdentifier), ada.PersonIdentifier,
            plays: 2, wins: 1, points: 75);

        // The points that were scored are still recorded
        Assert.Contains((await Plays.GetAsync(play.Identifier)).Players, x => x.Points == 11);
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
