namespace Hesketh.MecatolArchives.API.Data;

public sealed record TileImage(byte[] Content, string ContentType)
{
    /// <summary>
    /// The size of a tile on a map, which is the smallest used by https://keeganw.github.io/ti4/.
    /// The hexagon has a flat top. Larger images of much the same shape are scaled down to this.
    /// </summary>
    public const int Width = 364;

    public const int Height = 315;

    /// <remarks>
    /// The shape is allowed to differ a little, as some tiles stick out beyond their hexagon
    /// </remarks>
    public static bool IsSuitableSize(int width, int height)
    {
        return width >= Width && width * 100L >= height * 105L && width * 100L <= height * 117L;
    }
}
