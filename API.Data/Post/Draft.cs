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
}
