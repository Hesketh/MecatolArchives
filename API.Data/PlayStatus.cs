using System.Text.Json.Serialization;

namespace Hesketh.MecatolArchives.API.Data;

/// <remarks>Kept in the database by number, with games that were recorded before this existed being finished</remarks>
[JsonConverter(typeof(JsonStringEnumConverter<PlayStatus>))]
public enum PlayStatus
{
    Finished,
    InProgress,

    /// <summary>Stopped without a result, so it does not count towards anything</summary>
    Abandoned
}
