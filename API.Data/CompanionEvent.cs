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
    Eliminate,

    /// <summary>Gains as many points as the value, or loses them if it is negative</summary>
    Score,

    /// <summary>Has scored all that they can in the status phase</summary>
    EndScoring,

    /// <summary>Everybody has done the steps of the status phase up to the one in the value</summary>
    CompleteStep,

    /// <summary>
    /// An agenda is read out, with its name as the text and what is voted for as the value. Another one replaces it if
    /// nobody has voted yet.
    /// </summary>
    RevealAgenda,

    /// <summary>Casts as many votes as the value for the outcome in the text, or abstains with neither</summary>
    Vote,

    /// <summary>The outcome in the text is the result of the agenda</summary>
    ResolveAgenda,

    /// <summary>A public objective, worth as many points as the value, can be scored from now on</summary>
    RevealObjective,

    /// <summary>The table has been set up, so time counts from now on</summary>
    StartGame,

    /// <summary>Time stops counting, and nothing else can happen until the game is resumed</summary>
    PauseGame,

    ResumeGame,

    /// <summary>Has done the primary ability of Imperial, so that the others can do the secondary one</summary>
    CompletePrimary,

    /// <summary>The law that was revealed by the event with the number in the value is no longer in play</summary>
    DiscardLaw,

    /// <summary>
    /// The law with its name as the text is put into play without a vote, with what would have been voted for as the
    /// value
    /// </summary>
    EnactLaw,

    /// <summary>
    /// Somebody or something else is now elected by the law that was revealed by the event with the number in the value
    /// </summary>
    ChangeLaw,

    /// <summary>Is given the strategy card in the value, whoever had it before</summary>
    GiveCard,

    /// <summary>
    /// The two strategy cards in the value change places, with one as its tens and the other as its units
    /// </summary>
    SwapCards,

    /// <summary>The strategy cards are as they should be, so the action phase starts</summary>
    ConfirmCards,

    /// <summary>
    /// Has done all that they want to with the strategy card in the value, which was popped by them or somebody else. The
    /// turn ends once everybody has.
    /// </summary>
    FinishFollowing
}

/// <summary>
/// What players can vote for
/// </summary>
/// <remarks>Kept in the database by number, so new ones go at the end</remarks>
[JsonConverter(typeof(JsonStringEnumConverter<AgendaChoice>))]
public enum AgendaChoice
{
    ForOrAgainst,
    Player,

    /// <summary>Anything that is not listed here</summary>
    Other,

    Planet,
    CulturalPlanet,
    HazardousPlanet,
    IndustrialPlanet,

    /// <summary>A planet other than Mecatol Rex that is not in a home system</summary>
    NonHomePlanet,

    Law,
    StrategyCard,
    ScoredSecretObjective,

    /// <summary>Whatever the next agenda of the deck is voted on for, as with Covert Legislation</summary>
    NextAgenda
}

/// <summary>
/// What points were for
/// </summary>
/// <remarks>Kept in the database by number, so new ones go at the end</remarks>
[JsonConverter(typeof(JsonStringEnumConverter<PointSource>))]
public enum PointSource
{
    PublicObjective,
    SecretObjective,
    Custodians,
    Imperial,
    SupportForTheThrone,
    Agenda,
    Other
}

/// <summary>
/// Something that happened in a game
/// </summary>
/// <param name="Number">The first of the game is 1</param>
/// <param name="PersonIdentifier">Who did it, or who it happened to, unless it was everybody</param>
/// <param name="Source">Only for points</param>
/// <param name="ObjectiveIdentifier">
/// The public objective that was revealed, or the public or secret one that was scored. The API sets the text to its
/// name, so that it is still known if the objective is deleted.
/// </param>
/// <param name="UtcTime">Set by the API</param>
/// <param name="AgendaIdentifier">
/// The agenda that was revealed or enacted, unless it is not a known one. The API sets the text, value and type to those of it, so
/// that they are still known if the agenda is deleted. Also the one that points are for, of which only the text is set.
/// </param>
/// <param name="AgendaType">Only for an agenda that is revealed or enacted, and null if nobody said</param>
/// <param name="Elected">Only for a law that is enacted or changed, and null if it does not elect anything</param>
/// <param name="SupporterIdentifier">
/// Only for Support for the Throne: whose it is. Null in games from before that was recorded.
/// </param>
/// <param name="Awards">
/// Whose points change because an agenda is resolved, or a law is enacted, changed or discarded. Null if nobody's do.
/// </param>
public sealed record CompanionEvent(int Number, CompanionEventKind Kind, Guid? PersonIdentifier = null, int Value = 0,
    string? Text = null, PointSource? Source = null, Guid? ObjectiveIdentifier = null,
    DateTime UtcTime = default, Guid? AgendaIdentifier = null, AgendaType? AgendaType = null,
    string? Elected = null, Guid? SupporterIdentifier = null, IReadOnlyList<PointAward>? Awards = null)
{
    public const int MaxTextLength = 100;

    /// <summary>How many points an agenda can give or take from a player at a time</summary>
    public const int MaxAgendaPoints = 3;

    /// <summary>
    /// Whether it only stops or continues the clock, without changing anything else about the game
    /// </summary>
    [JsonIgnore]
    public bool IsPause => Kind is CompanionEventKind.PauseGame or CompanionEventKind.ResumeGame;

    /// <summary>
    /// Whether it can only be the start of the action phase, or anything that is done in a turn of it
    /// </summary>
    [JsonIgnore]
    public bool IsInActionPhase => Kind is CompanionEventKind.GoFirst or CompanionEventKind.TacticalAction
        or CompanionEventKind.StrategicAction or CompanionEventKind.ComponentAction or CompanionEventKind.Pass;
}
