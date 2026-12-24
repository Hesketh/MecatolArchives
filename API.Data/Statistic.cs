namespace Hesketh.MecatolArchives.API.Data;

public class Statistic
{
    public Guid? LinkedIdentifier { get; set; }
    public string Name { get; }
    public int Wins { get; set; } = 0;
    public int Plays { get; set; } = 0;
    public int Losses => Plays - Wins;
    public double WinPercentage => Plays > 0 ? (double)Wins / Plays * 100 : 0;

    /// <summary>
    /// The number of plays that had victory points recorded, which are the only ones in the point percentage
    /// </summary>
    public int ScoredPlays { get; set; } = 0;

    // The point percentage is the total percentage of Points earned in each game
    // So if you earned 4/5 points in one game and 10/10 in another. That is 180% total
    // But it is in the range 0...1
    public double PointPercentSum { get; set; }
    public double PointPercentage => ScoredPlays > 0 ? PointPercentSum / ScoredPlays * 100 : 0;

    /// <summary>
    /// The share of the point goal that was earned in one game, in the range 0...1. Points can go past the goal, but
    /// that counts the same as reaching it.
    /// </summary>
    public static double PointFraction(uint points, uint pointGoal) =>
        pointGoal > 0 ? (double)Math.Min(points, pointGoal) / pointGoal : 0;

    public Statistic(string name, Guid? linkedIdentifier)
    {
        Name = name;
        LinkedIdentifier = linkedIdentifier;
    }
}