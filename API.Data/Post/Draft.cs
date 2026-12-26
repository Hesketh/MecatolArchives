using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data.Post;

public sealed class Draft
{
    [Required]
    [StringLength(Data.Draft.MaxNameLength, ErrorMessage = "The name must be no longer than 100 characters")]
    public string Name { get; set; } = null!;

    public DraftKind Kind { get; set; }

    /// <summary>
    /// The saved map to use, for a premade draft
    /// </summary>
    public Guid? MapIdentifier { get; set; }

    /// <summary>
    /// The tiles of each slice, as made by <see cref="SliceGenerator"/>, for a Milty draft
    /// </summary>
    public ICollection<ICollection<string>> Slices { get; set; } = [];

    /// <summary>
    /// In any order, as the order that they pick in is random
    /// </summary>
    public ICollection<Guid> PersonIdentifiers { get; set; } = [];

    public ICollection<Guid> FactionIdentifiers { get; set; } = [];
    public ICollection<Guid> ExpansionIdentifiers { get; set; } = [];

    // For the game that is made from the draft
    [Range(1d, uint.MaxValue, ErrorMessage = "The point goal must be at least 1")]
    public uint PointGoal { get; set; } = 10;

    public double RulesVersion { get; set; } = 1.0;
    public ICollection<Guid> VariantIdentifiers { get; set; } = [];
    public ICollection<Guid> HouseRuleIdentifiers { get; set; } = [];

    /// <summary>
    /// Each of these must come with one of the chosen expansions
    /// </summary>
    public ICollection<Guid> GalacticEventIdentifiers { get; set; } = [];
}
