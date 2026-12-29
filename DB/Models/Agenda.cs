using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Hesketh.MecatolArchives.DB.Models;

public class Agenda : IEntity, INamed
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Identifier { get; set; }

    public string Name { get; set; } = null!;

    /// <summary>
    /// The number of an AgendaType
    /// </summary>
    public int Type { get; set; }

    /// <summary>
    /// The number of an AgendaChoice, which is what is voted for
    /// </summary>
    public int Choice { get; set; }

    /// <summary>
    /// What happens whatever the outcome is, or to what is elected
    /// </summary>
    public string? Description { get; set; }

    public string? ForEffect { get; set; }
    public string? AgainstEffect { get; set; }

    /// <summary>
    /// The expansion that the agenda comes with. Agendas from the base game have none.
    /// </summary>
    public Guid? ExpansionIdentifier { get; set; }
    public virtual Expansion? Expansion { get; set; }

    /// <summary>
    /// The expansions that take the agenda out of the deck
    /// </summary>
    public virtual ICollection<Expansion> RemovedBy { get; set; } = null!;

    /// <summary>
    /// Whose points it changes, and when
    /// </summary>
    public virtual ICollection<AgendaPoints> Points { get; set; } = [];
}
