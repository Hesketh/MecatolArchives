using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Hesketh.MecatolArchives.DB.Models;

public class Play : IEntity, INamed
{
    public DateTime UtcDate { get; set; } = DateTime.UtcNow;
    public double RulesVersion { get; set; } = 1.0;
    public uint PointGoal { get; set; } = 10;
    public string? Map { get; set; } = null;

    /// <remarks>As named by the API, with zero being finished</remarks>
    public int Status { get; set; }

    public virtual ICollection<Player> Players { get; set; } = null!;
    public virtual ICollection<Expansion> Expansions { get; set; } = null!;
    public virtual ICollection<Variant> Variants { get; set; } = null!;
    public virtual ICollection<HouseRule> HouseRules { get; set; } = null!;
    public virtual ICollection<GalacticEvent> GalacticEvents { get; set; } = null!;
    public virtual DraftPlan? DraftPlan { get; set; }

    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Identifier { get; set; }

    [NotMapped] public string Name => UtcDate.ToString("yyyy-MM-dd");
}