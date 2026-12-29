using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data;

public sealed class Agenda : IEntity
{
    [Required]
    public string Name { get; set; } = null!;

    [EnumDataType(typeof(AgendaType), ErrorMessage = "The type must be Law or Directive")]
    public AgendaType Type { get; set; }

    /// <summary>
    /// What is voted for
    /// </summary>
    [EnumDataType(typeof(AgendaChoice), ErrorMessage = "There is no such thing to vote for")]
    public AgendaChoice Choice { get; set; }

    /// <summary>
    /// What happens whatever the outcome is, or to what is elected
    /// </summary>
    [StringLength(2000, ErrorMessage = "The description must be no longer than 2000 characters")]
    public string? Description { get; set; }

    /// <summary>
    /// Only for those that are voted for or against
    /// </summary>
    [StringLength(2000, ErrorMessage = "The effect of voting for must be no longer than 2000 characters")]
    public string? ForEffect { get; set; }

    /// <summary>
    /// Only for those that are voted for or against
    /// </summary>
    [StringLength(2000, ErrorMessage = "The effect of voting against must be no longer than 2000 characters")]
    public string? AgainstEffect { get; set; }

    /// <summary>
    /// The expansion that the agenda comes with. Agendas from the base game have none.
    /// </summary>
    public Guid? ExpansionIdentifier { get; set; }

    /// <summary>
    /// The expansions that take the agenda out of the deck
    /// </summary>
    public ICollection<Guid> RemovedByIdentifiers { get; set; } = [];

    /// <summary>
    /// Whose points it changes, and when
    /// </summary>
    public ICollection<AgendaPoints> Points { get; set; } = [];

    public Guid Identifier { get; set; }
}
