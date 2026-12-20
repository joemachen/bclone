using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The villagers' portraits as the windows show them (A548, <c>specs/villager-portraits.md</c>; Joe: <i>"Build as recommended"</i>): on a
/// person's card, at the head of the page of their life, and over the names in that page's family tree. <see cref="PortraitPainter"/>
/// puts each together the first time it is asked for; here it is kept.
/// </summary>
/// <remarks>
/// ⛔ <b>Never per frame.</b> A window asks when what it shows changes (<see cref="PortraitKey"/>), and a key asked for again is the
/// picture already made. A key says everything the picture depends on, so nothing here can go stale, not even in another village; the
/// oldest are let go past a bound, and a window still showing one keeps it.
/// </remarks>
internal static class VillagerPortraits
{
    /// <summary>Where the painted parts are, two paintings to a file where a part is tinted.</summary>
    private const string PartsAt = "res://textures/people/portrait/";

    /// <summary>A portrait's size on a card and at the head of a page, and the gap to the words beside it; a face's over a name.</summary>
    internal const float OnACard = 92f, OnAPage = 132f, Gap = 10f, OnTheTree = 60f;

    /// <summary>How many are kept: portraits, at 384 square, and faces, at 192.</summary>
    internal const int PortraitsKept = 32, FacesKept = 160;

    private static readonly PortraitPainter Painter = new(ReadPart);
    private static readonly Dictionary<PortraitKey, (Texture2D Picture, long Asked)> Made = new();
    private static long _asked;

    /// <summary>For the probe: how many have been put together, how many are kept, and the parts asked for that are not there.</summary>
    internal static int Painted { get; private set; }

    internal static int Kept => Made.Count;

    internal static int KeptWhole => Made.Count(m => !m.Key.Close);

    internal static IReadOnlyCollection<string> Missing => Painter.Missing;

    /// <summary>The portrait of this key, made the first time it is asked for.</summary>
    internal static Texture2D Of(PortraitKey key)
    {
        _asked++;
        if (Made.TryGetValue(key, out (Texture2D Picture, long Asked) had))
        {
            Made[key] = had with { Asked = _asked };
            return had.Picture;
        }

        LetTheOldestGo(key.Close);
        PartPixels painted = Painter.Paint(key);
        using Image image = Image.CreateFromData(painted.Width, painted.Height, false, Image.Format.Rgba8, painted.Rgba);
        image.GenerateMipmaps();
        Texture2D picture = ImageTexture.CreateFromImage(image);
        Made[key] = (picture, _asked);
        Painted++;
        return picture;
    }

    /// <summary>A place for one, <paramref name="high"/> square, taking no click and no hover; hidden until somebody is in it.</summary>
    internal static TextureRect Slot(float high) => new()
    {
        Visible = false,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(high, high),
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    private static void LetTheOldestGo(bool close)
    {
        if (Made.Count(m => m.Key.Close == close) >= (close ? FacesKept : PortraitsKept))
        {
            Made.Remove(Made.Where(m => m.Key.Close == close).MinBy(m => m.Value.Asked).Key);
        }
    }

    /// <summary>One part's pixels. ⚠️ The parts are imported as images, not textures: they are read here and never drawn, so none goes to the graphics card.</summary>
    internal static PartPixels? ReadPart(string name)
    {
        string at = $"{PartsAt}{name}.png";
        if (!ResourceLoader.Exists(at) || ResourceLoader.Load<Image>(at, null, ResourceLoader.CacheMode.Ignore) is not Image image)
        {
            GD.PushWarning($"[Kith] a villager's portrait wants {at}, which is not there; it is drawn without.");
            return null;
        }

        using (image)
        {
            if (image.GetFormat() != Image.Format.Rgba8)
            {
                image.Convert(Image.Format.Rgba8);
            }

            return new PartPixels(image.GetWidth(), image.GetHeight(), image.GetData());
        }
    }
}
