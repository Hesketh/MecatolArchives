using System.Text;

namespace Hesketh.MecatolArchives.API.Data;

public sealed class Person : IEntity
{
    /// <summary>
    /// The built-in person for when it is not known who played
    /// </summary>
    public static readonly Guid UnknownIdentifier = Guid.Parse("6ba265b8-9db8-435d-8605-de260d417355");

    public string Name { get; set; } = null!;
    public Colour? DefaultColour { get; set; } = null;
    public Guid Identifier { get; set; }
    public bool HideFromStatistics { get; set; } = false;
    
    public string Initials
    {
        get
        {
            if (string.IsNullOrEmpty(Name))
                return string.Empty;
            
            var sb = new StringBuilder();
            var split = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var item in split)
            {
                var firstCharacter = item[0];
                sb.Append(firstCharacter);
            }

            return sb.ToString();
        }
    }
}