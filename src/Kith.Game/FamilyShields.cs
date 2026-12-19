using Godot;
using Kith.Sim.Config;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The families' shields (<c>specs/family-sigils.md</c>, D1318): each surname's, made from its row (<c>family_sigils</c>) — the
/// painted field and parting in its colours, the painted frame, its picture over them (A533) — and the family's colour for the ribbons and the banner.
/// </summary>
/// <remarks>
/// ⛔ <b>In the windows only</b> (Joe: <i>"sigils on the map are too much visual clutter. let's keep it to a flavour accent in
/// menus/windows only"</i>): nothing of it is drawn on the map. A shield is made once, the first time it is asked for, and kept. A
/// surname with no row — a modder's — has a plain shield in a colour hashed from its letters, and no picture.
/// </remarks>
internal static class FamilyShields
{
    /// <summary>Where the pictures are; the field, the partings and the frame are in <c>shield/</c> beneath it.</summary>
    private const string PicturesAt = "res://textures/sigils/";

    /// <summary>The shield's size in pixels as it is made; a window draws it smaller, through its mipmaps.</summary>
    internal const int Wide = 160, High = 192;

    /// <summary>The pen's ink, in every picture and the frame.</summary>
    internal const string Ink = "#1e140c";

    /// <summary>
    /// How far the shield of the dead goes toward the ribbons' own <see cref="PersonTree.FadeTo"/>. ⛔ Its colours fade and it stays solid:
    /// made see-through, the ribbon's edge and tail showed through it (Joe: <i>"it looks weird to see both layers"</i>, D1321).
    /// </summary>
    internal const float Fading = 0.45f;

    private static readonly Dictionary<string, FamilySigilRow> Rows = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, SigilColourRow> Colours = new(StringComparer.Ordinal);
    private static readonly Dictionary<(string Surname, bool Gone), Texture2D> Made = new();
    private static IReadOnlyList<SigilColourRow> _colours = Array.Empty<SigilColourRow>();

    /// <summary>Take the village's rows — called once, as a village starts.</summary>
    internal static void Use(SimConfig config)
    {
        Rows.Clear();
        Colours.Clear();
        Made.Clear();
        _colours = config.SigilColours;
        foreach (SigilColourRow colour in config.SigilColours)
        {
            Colours[colour.Id] = colour;
        }

        foreach (FamilySigilRow row in config.FamilySigils)
        {
            Rows[row.Name] = row;
        }
    }

    /// <summary>The family's colour: its row's field; with no row, one hashed from the name's letters (never the runtime's string hash, which changes per process).</summary>
    internal static Color ColourOf(string surname) => new(PaintOf(surname));

    private static string PaintOf(string surname)
    {
        if (Rows.TryGetValue(surname, out FamilySigilRow? row))
        {
            return Colours[row.Field].Paint;
        }

        uint h = 2166136261;
        foreach (char c in surname)
        {
            h = (h ^ c) * 16777619;
        }

        return _colours[(int)(h % (uint)_colours.Count)].Paint;
    }

    /// <summary>The family's shield, 160 × 192 with mipmaps — faded for somebody <paramref name="gone"/>, or a family with nobody left.</summary>
    internal static Texture2D Of(string surname, bool gone = false)
    {
        if (!Made.TryGetValue((surname, gone), out Texture2D? made))
        {
            using Image shield = Make(surname, gone);
            made = ImageTexture.CreateFromImage(shield);
            Made[(surname, gone)] = made;
        }

        return made;
    }

    /// <summary>An empty place for a shield in a row of a window, <paramref name="high"/> tall — <see cref="Put"/> fills it.</summary>
    internal static TextureRect Slot(float high) => new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(high * Wide / High, high),
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        Visible = false,
    };

    /// <summary>A family's shield in a slot, faded when they are <paramref name="gone"/>; the slot is hidden for nobody's (null, or no surname).</summary>
    internal static TextureRect Put(TextureRect slot, string? surname, bool gone = false)
    {
        slot.Visible = !string.IsNullOrEmpty(surname);
        slot.Texture = string.IsNullOrEmpty(surname) ? null : Of(surname, gone);
        slot.TooltipText = slot.Visible ? $"The {surname} family's shield" : string.Empty;
        return slot;
    }

    /// <summary>The shield drawn on a tree's canvas at <paramref name="at"/>, <paramref name="high"/> tall. ⚠️ The canvas must filter with mipmaps.</summary>
    internal static void Draw(CanvasItem on, string surname, Vector2 at, float high, bool gone = false) =>
        on.DrawTextureRect(Of(surname, gone), new Rect2(at, new Vector2(high * Wide / High, high)), false);

    private static Image Make(string surname, bool gone)
    {
        Rows.TryGetValue(surname, out FamilySigilRow? row);
        Image shield = Coloured("field", PaintOf(surname));
        if (row?.Second is string second)
        {
            Lay(shield, Coloured(row.Parting.ToString().ToLowerInvariant(), Colours[second].Paint));
        }

        Lay(shield, Painted("shield/frame"));
        if (row is not null && ResourceLoader.Exists(PicturesAt + row.Picture + ".png"))
        {
            Lay(shield, Painted(row.Picture));
        }

        Image made = gone ? Faded(shield) : shield;
        made.GenerateMipmaps();
        return made;
    }

    private static void Lay(Image on, Image over)
    {
        on.BlendRect(over, new Rect2I(0, 0, Wide, High), Vector2I.Zero);
        over.Dispose();
    }

    /// <summary>A painted file as pixels, at the size a shield is made — a modder's may be any size of that shape.</summary>
    private static Image Painted(string file)
    {
        Image painted = GD.Load<Texture2D>(PicturesAt + file + ".png").GetImage();
        painted.Decompress();
        painted.ClearMipmaps();
        painted.Convert(Image.Format.Rgba8);
        if (painted.GetWidth() != Wide || painted.GetHeight() != High)
        {
            painted.Resize(Wide, High, Image.Interpolation.Lanczos);
        }

        return painted;
    }

    /// <summary>A sheet of the shield painted in greys — the field, or a parting with its inked line — in a colour: white is the paint, black the ink.</summary>
    private static Image Coloured(string sheet, string paint)
    {
        using Image grey = Painted("shield/" + sheet);
        byte[] pixels = grey.GetData();
        (Color ink, Color to) = (new Color(Ink), new Color(paint));
        for (int i = 0; i < pixels.Length; i += 4)
        {
            Color at = ink.Lerp(to, pixels[i] / 255f);
            (pixels[i], pixels[i + 1], pixels[i + 2]) = ((byte)at.R8, (byte)at.G8, (byte)at.B8);
        }

        return Image.CreateFromData(Wide, High, false, Image.Format.Rgba8, pixels);
    }

    /// <summary>The same picture with its colours gone <see cref="Fading"/> of the way to the dead ribbons' — every pixel as solid as it was.</summary>
    private static Image Faded(Image shield)
    {
        byte[] pixels = shield.GetData();
        Color to = PersonTree.FadeTo;
        (float r, float g, float b) = (to.R * 255f, to.G * 255f, to.B * 255f);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = (byte)Mathf.Round(Mathf.Lerp(pixels[i], r, Fading));
            pixels[i + 1] = (byte)Mathf.Round(Mathf.Lerp(pixels[i + 1], g, Fading));
            pixels[i + 2] = (byte)Mathf.Round(Mathf.Lerp(pixels[i + 2], b, Fading));
        }

        return Image.CreateFromData(shield.GetWidth(), shield.GetHeight(), false, Image.Format.Rgba8, pixels);
    }
}
