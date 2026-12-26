using System.Text.Json.Serialization;

namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// When a secret objective can be scored
/// </summary>
/// <remarks>Kept in the database by number</remarks>
[JsonConverter(typeof(JsonStringEnumConverter<ObjectivePhase>))]
public enum ObjectivePhase
{
    Status,
    Action,
    Agenda
}
