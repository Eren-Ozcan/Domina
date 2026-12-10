namespace Domina.Presentation;

/// <summary>The window sizes the settings offer, for the screen the window is on.</summary>
public static class WindowSizes
{
    private static readonly (int Width, int Height)[] All =
    [
        (1280, 720), (1280, 800), (1366, 768), (1600, 900), (1920, 1080), (1920, 1200),
        (2560, 1080), (2560, 1440), (3440, 1440), (3840, 2160),
    ];

    /// <summary>The ones that fit whole on a screen, smallest first. The smallest is always offered.</summary>
    public static IReadOnlyList<(int Width, int Height)> On(int width, int height)
    {
        List<(int Width, int Height)> fit = [.. All.Where(size => size.Width <= width && size.Height <= height)];
        return fit.Count > 0 ? fit : [All[0]];
    }

    /// <summary>The size after the one the window is at now; past the last it starts over.</summary>
    /// <remarks>
    /// The window can also be dragged to a size that is on nobody's list. The next one is then the first
    /// listed size larger than it, by the ground it covers.
    /// </remarks>
    public static (int Width, int Height) After((int Width, int Height) now, IReadOnlyList<(int Width, int Height)> offered)
    {
        ArgumentNullException.ThrowIfNull(offered);

        for (int i = 0; i < offered.Count; i++)
        {
            if (offered[i] == now)
            {
                return offered[(i + 1) % offered.Count];
            }
        }

        foreach ((int Width, int Height) size in offered)
        {
            if ((long)size.Width * size.Height > (long)now.Width * now.Height)
            {
                return size;
            }
        }

        return offered[0];
    }

    /// <summary>Is a written-down size one a window can be opened at?</summary>
    public static bool Sound(int width, int height, int screenWidth, int screenHeight) =>
        On(screenWidth, screenHeight).Contains((width, height));
}
