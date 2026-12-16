namespace Hesketh.MecatolArchives.API.Data;

public class Statistics
{
    public Statistic Overall { get; set; } = new("Overall", null);
    public List<Statistic> Stats { get; set; } = new();

    public void AddStatistic(Statistic statistic)
    {
        Stats.Add(statistic);
        AddToOverall(statistic);
    }

    /// <summary>
    /// Includes a statistic in the totals without listing it
    /// </summary>
    public void AddToOverall(Statistic statistic)
    {
        Overall.Plays += statistic.Plays;
        Overall.Wins += statistic.Wins;
        Overall.ScoredPlays += statistic.ScoredPlays;
        Overall.PointPercentSum += statistic.PointPercentSum;
    }
}
