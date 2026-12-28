namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// The sound that is played when a strategy card is used
/// </summary>
public sealed record StrategyCardCue(byte[] Content, string ContentType)
{
    public const int MaxBytes = 2 * 1024 * 1024;
}
