using System.Text.Json.Serialization;

namespace Hesketh.MecatolArchives.API.Data;

/// <remarks>Kept in the database by number, so new ones go at the end</remarks>
[JsonConverter(typeof(JsonStringEnumConverter<AgendaType>))]
public enum AgendaType
{
    /// <summary>Stays in play once it has passed</summary>
    Law,

    /// <summary>Happens once and is then discarded</summary>
    Directive
}
