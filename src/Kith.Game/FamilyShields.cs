using System.Globalization;
using System.Text;
using Godot;
using Kith.Sim.Config;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The families' shields (<c>specs/family-sigils.md</c>, D1318): each surname's, made from its row (<c>family_sigils</c>) — the
/// colours and the way they part drawn here, the picture painted over — and the family's colour for the ribbons and the banner.
/// </summary>
/// <remarks>
/// ⛔ <b>In the windows only</b> (Joe: <i>"sigils on the map are too much visual clutter. let's keep it to a flavour accent in
/// menus/windows only"</i>): nothing of it is drawn on the map. A shield is made once, the first time it is asked for, and kept. A
/// surname with no row — a modder's — has a plain shield in a colour hashed from its letters, and no picture.
/// </remarks>
internal static class FamilyShields
{
    private const string PicturesAt = "res://textures/sigils/";

    /// <summary>The shield's size in pixels as it is made; a window draws it smaller, through its mipmaps.</summary>
    internal const int Wide = 160, High = 192;

    /// <summary>The outline, in a box 100 × 120, and its ink.</summary>
    private const string Outline = "M7,7 H93 V58 C93,88 72,106 50,115 C28,106 7,88 7,58 Z", Ink = "#1e140c";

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
        var shield = new Image();
        shield.LoadSvgFromString(FieldSvg(PaintOf(surname), row?.Second is string second ? Colours[second].Paint : null, row?.Parting ?? SigilParting.Plain), Wide / 100f);
        shield.Convert(Image.Format.Rgba8);
        string picture = PicturesAt + row?.Picture + ".png";
        if (row is not null && ResourceLoader.Exists(picture))
        {
            using Image charge = GD.Load<Texture2D>(picture).GetImage();
            charge.Decompress();
            charge.ClearMipmaps();
            charge.Convert(Image.Format.Rgba8);
            if (charge.GetWidth() != Wide || charge.GetHeight() != High)
            {
                charge.Resize(Wide, High, Image.Interpolation.Lanczos);
            }

            shield.BlendRect(charge, new Rect2I(0, 0, Wide, High), Vector2I.Zero);
        }

        Image made = gone ? Faded(shield) : shield;
        made.GenerateMipmaps();
        return made;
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

    /// <summary>The shield without its picture: the field, the second colour as it is parted, a few pen strokes of shade, the inked outline. Pure.</summary>
    internal static string FieldSvg(string field, string? second, SigilParting parting)
    {
        string inner = parting switch
        {
            SigilParting.Halved => $"<rect x='50' width='50' height='120' fill='{second}'/>{Line("M50,0 V120")}",
            SigilParting.Slanted => $"<path d='M0,0 L100,104 V120 H0 Z' fill='{second}'/>{Line("M0,0 L100,104")}",
            SigilParting.Band => $"<rect width='100' height='30' fill='{second}'/>{Line("M0,30 H100")}",
            SigilParting.Foot => $"<rect y='74' width='100' height='46' fill='{second}'/>{Line("M0,74 H100")}",
            SigilParting.Border => $"<path d='{Outline}' fill='none' stroke='{second}' stroke-width='26'/>"
                + $"<path d='{Outline}' fill='none' stroke='{Ink}' stroke-width='2.5' transform='translate(50 57) scale(0.74) translate(-50 -57)'/>",
            _ => string.Empty,
        };
        var shade = new StringBuilder();
        for (int i = 0; i < 9; i++)
        {
            shade.Append(CultureInfo.InvariantCulture, $"M{96 - (i * 5)},120 L100,{114 - (i * 7)} ");
        }

        return "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 120' width='100' height='120'>"
            + $"<defs><clipPath id='c'><path d='{Outline}'/></clipPath></defs>"
            + $"<g clip-path='url(#c)'><rect width='100' height='120' fill='{field}'/>{inner}"
            + $"<path d='{shade}' stroke='{Ink}' stroke-opacity='0.38' stroke-width='1.8' fill='none'/></g>"
            + $"<path d='{Outline}' fill='none' stroke='{Ink}' stroke-width='7' stroke-linejoin='round'/></svg>";

        static string Line(string d) => $"<path d='{d}' fill='none' stroke='{Ink}' stroke-width='2.5'/>";
    }
}
