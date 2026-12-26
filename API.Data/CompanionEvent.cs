using System.Text.Json.Serialization;

namespace Hesketh.MecatolArchives.API.Data;

/// <remarks>Kept in the database by number, so new ones go at the end</remarks>
[JsonConverter(typeof(JsonStringEnumConverter<CompanionEventKind>))]
public enum CompanionEventKind
{
    /// <summary>Takes the strategy card in the value</summary>
    PickCard,

    /// <summary>Is first in the initiative order for the rest of the round</summary>
    GoFirst,

    TacticalAction,

    /// <summary>Uses the strategy card in the value</summary>
    StrategicAction,

    ComponentAction,
    EndTurn,
    Pass,

    /// <summary>Is given the speaker token</summary>
    BecomeSpeaker,

    /// <summary>Is out of the game</summary>
    Eliminate
}

/// <summary>
/// Something that happened in a game
/// </summary>
/// <param name="Number">The first of the game is 1</param>
/// <param name="PersonIdentifier">Who did it, or who it happened to</param>
/// <param name="UtcTime">Set by the API</param>
public sealed record CompanionEvent(int Number, CompanionEventKind Kind, Guid? PersonIdentifier = null, int Value = 0,
    string? Text = null, DateTime UtcTime = default)
{
    public const int MaxTextLength = 100;
}
