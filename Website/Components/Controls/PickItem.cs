namespace Hesketh.MecatolArchives.Website.Components.Controls;

/// <param name="Note">Shown along with the name, such as what it is worth</param>
/// <param name="Text">Shown once it has been chosen</param>
public sealed record PickItem(string Name, string? Note = null, string? Text = null, Guid Identifier = default);
