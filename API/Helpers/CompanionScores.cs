using Hesketh.MecatolArchives.API.Mapping;

namespace Hesketh.MecatolArchives.API.Helpers;

public static class CompanionScores
{
    /// <summary>
    /// Copies the points of each player to the game, which is where they are kept once it is finished
    /// </summary>
    /// <remarks>Everything about the companion must have been loaded</remarks>
    public static void ApplyToPlay(this DBM.Companion companion)
    {
        var state = companion.ToTransfer().Replay();
        foreach (var player in companion.Play.Players)
        {
            var result = state.Find(player.Person.Identifier);
            player.Points = (uint)result.Points;
            player.Eliminated = result.Eliminated;
        }
    }
}
