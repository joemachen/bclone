using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The oak look's build bar (<c>alternate-ui.md §2</c> row 10): watercolour paper in a walnut frame, its ends square with iron filigree
/// on them and the village's sign's crest, in that iron, on its top (A622); each category and tool its painted icon straight on the paper and its word under it in ink
/// capitals, in the heading face; held, a faint wash, a lapis silk ribbon hung beside the icon (A622) and the word in lapis; new, the word
/// in the rubric with the new mark's stroke. ⭐ <b>Joe's, pass 6 (A590–A591):</b> <i>"change the build bar's background from the dark wood to
/// watercolor paper like in this example- which means you'll have to update the button designs too"</i>, and the ends <i>"square, not
/// angled"</i> in iron <i>"created by a smith"</i> — the first draft's plates and spear he turned down as <i>"weapons instead of nice
/// flourishes"</i>; mocked with filigree, he answered <i>"looks good! proceed"</i>. It replaces step 3's walnut tray of cream tiles (A583).
/// The tray, the crest, the hollow and the rules between the bar's groups are the theme's parts; <c>Main.OakTray.cs</c> puts them on the bar.
/// </summary>
/// <remarks>
/// Every part is painted in Photoshop (A561): <c>D:\Projects\brushes\altui\altui.jsx</c> (<c>tray_square_paper</c>, <c>paper_rule</c>,
/// <c>paper_held</c>; <c>crest</c> and <c>bar_ribbon</c>, A622), its 2 × masters in <c>textures/ui/oak/</c>.
/// ⚠️ <b>The tray stands at its painted height, 110</b> — the parchment's bar's own (<c>bar height:</c>), so the flyouts, the info card,
/// the tool options and every window placed above the bar stand where they did — and at that height its iron ends are never stretched:
/// 200 master px at <see cref="TrayScale"/>.
/// </remarks>
internal static class OakTray
{
    /// <summary>Logical px a master px for the tray: its 200 master px at the bar's 110 — the ends drawn as painted, never stretched.</summary>
    internal const float TrayScale = 0.55f;

    /// <summary>
    /// The tray's room, logical px: clear of the frame and its iron at the sides (the paper begins 79 master px in, ≈ 43) and of the
    /// frame above and below (31 and 33 master px, ≈ 17 and 18), the icons and words on the paper between.
    /// </summary>
    internal static readonly Vector4 TrayRoom = new(50, 22, 50, 22);

    /// <summary>The row the buttons stand in, logical px: the bar's 110 less the tray's room above and below.</summary>
    internal const float RowHeight = 66f;

    /// <summary>The painted icon on the paper, logical px — the mock's 50 screen px on Joe's 2560 × 1440 over his 1.35 a logical px.</summary>
    internal const float IconSide = 36f;

    /// <summary>The icon's top in the row, logical px.</summary>
    internal const float IconTop = 1f;

    /// <summary>The word's size, logical px: the mock's 15 screen px in Metamorphous capitals, over 1.35.</summary>
    internal const int WordSize = 11;

    /// <summary>From the icon's foot to the word's top, logical px; a word on two lines (<i>Storage &amp; trade</i>) starts higher by its second line's half.</summary>
    internal const float WordGap = 3f;

    /// <summary>The room each side of a button's word or its icon, logical px.</summary>
    internal const float ButtonPad = 6f;

    /// <summary>How far below the word's foot the new mark's stroke is drawn, logical px.</summary>
    internal const float StrokeDrop = 2f;

    /// <summary>The gap between the buttons, logical px.</summary>
    internal const int ButtonGap = 4;

    /// <summary>The most of Joe's window (1,422 at 75 %) the tray may take, every category earned: at 0.61 its right end ran
    /// under his Dev window (A583). The probe's bound, not a layout rule.</summary>
    internal const float MostOfTheWindow = 0.55f;

    /// <summary>The rule's room, logical px: the painted cut in its middle.</summary>
    internal const int RuleRoom = 14;

    /// <summary>Logical px a master px for the crest — ⭐ the village's sign's acanthus since A622 (Joe: <i>"make it exactly the same
    /// design as in the village name ornament"</i>), in the bar's own iron (<i>"it should still be wrought iron color"</i>), a little larger than on the sign (0.39), as the bar is the longer.</summary>
    internal const float CrestScale = 0.5f;

    /// <summary>How far the crest stands over the tray's top, logical px: its foot, 60 of its 72 master px down, on the tray's top rail (the
    /// wood starts 8 px down), as it stands on the sign's moulding.</summary>
    internal const float CrestRise = 20.5f;

    /// <summary>The held mark as drawn, logical px: its 120 × 150 master at the mock's (≈ 63 × 75), never narrower than its word.</summary>
    internal static readonly Vector2 HollowSize = new(63f, 75f);

    /// <summary>The held mark's top over the row's, logical px: the tray's rim, at the paper's edge, where the ribbon hangs from (A598).</summary>
    internal const float HollowRise = 9f;

    /// <summary>The held wash's fixed ends, master px: rounded, never stretched.</summary>
    internal const int HollowEnd = 30;

    /// <summary>Logical px a master px for the ribbon — ⭐ Joe's C (A622: <i>"blue ribbon, go with C"</i>): hung beside the icon, where no icon
    /// covers it (until then it was painted in the wash, behind the icon).</summary>
    internal const float RibbonScale = 0.5f;

    /// <summary>The ribbon's silk in its painting, master px from its left: 22 wide; the rest is its shadow.</summary>
    internal const int SilkFrom = 6, SilkWide = 22;

    /// <summary>From the icon's room to the silk, logical px: close, so it is this button's and not the next one's.</summary>
    internal const float RibbonGap = 2f;

    /// <summary>The narrowest a bar button may be, logical px: the ribbon inside its own room (and 1 px over), as far on the other side, so no
    /// ribbon reaches the next button or a divider — <i>Food</i>, <i>Civic</i> and <i>Move</i> were narrower.</summary>
    internal static readonly float NarrowestButton = IconSide + (2f * (RibbonGap + (SilkWide * RibbonScale) + 1f));

    /// <summary>Under the pointer the held mark's wash shows faintly, without the ribbon: it is lapis, and lapis says held.</summary>
    internal const float HoverHollow = 0.4f;

    /// <summary>The theme type variation of a bar button: no skin of its own — it is drawn by its <see cref="OakBarFace"/>.</summary>
    internal const string ButtonVariation = "OakBarButton";

    /// <summary>Menu's mark (the mock's): Menu has no picture of its own (D1000) — the glyph, set in ink (text, not a drawing: A561).</summary>
    internal const string MenuMark = "≡";

    /// <summary>
    /// The mark a flyout's word carries (<c>Remove ▴</c>): set after the capitals in the button's own face — the heading face has no
    /// ▴ — so it stays text, as every mark on the bar is (A561).
    /// </summary>
    internal const string MoreMark = " ▴";

    /// <summary>A bar word in the face's capitals and its lines: <i>Storage &amp; trade</i> breaks before its ampersand; the flyout's mark is apart.</summary>
    internal static (string[] Lines, bool More) WordOf(string text)
    {
        bool more = text.EndsWith(MoreMark, System.StringComparison.Ordinal);
        string word = (more ? text[..^MoreMark.Length] : text).ToUpperInvariant();
        int amp = word.IndexOf(" & ", System.StringComparison.Ordinal);
        return (amp > 0 ? new[] { word[..amp], word[(amp + 1)..] } : new[] { word }, more);
    }
}

/// <summary>
/// A bar button's face in the oak: its painted icon straight on the paper, its word under it in ink capitals; held, a faint wash under both, the
/// lapis ribbon beside the icon and the word in lapis; new, the word in the rubric and the new mark's stroke. ⚠️ <b>The button itself is unchanged</b> — its text,
/// icon, tooltip, toggle and tints are the ones the bar's code sets and the probe reads — and drawn unseen (<c>SelfModulate</c> clear), so
/// no state the bar's code puts on it can draw over the paper twice. The face reads that state each time the button redraws.
/// </summary>
internal sealed partial class OakBarFace : Control
{
    private readonly Button _button;
    private readonly Texture2D _hollow;
    private readonly Texture2D _ribbon;
    private readonly Font _face;
    private readonly Font _markFace;
    private readonly StyleBox? _stroke;
    private readonly System.Func<bool> _isNew;
    private readonly System.Func<bool> _inHand;
    private readonly string? _mark;

    internal OakBarFace(Button button, Texture2D hollow, Texture2D ribbon, Font face, StyleBox? stroke, System.Func<bool> isNew, System.Func<bool> inHand, string? mark)
    {
        Name = "OakBarFace";
        _button = button;
        _hollow = hollow;
        _ribbon = ribbon;
        _face = face;
        _markFace = button.GetThemeFont("font");
        _stroke = stroke;
        _isNew = isNew;
        _inHand = inHand;
        _mark = mark;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        button.Draw += QueueRedraw;
    }

    /// <summary>The button this is the face of.</summary>
    internal Button Button => _button;

    /// <summary>The face its word is set in: the heading face, Metamorphous.</summary>
    internal Font Face => _face;

    /// <summary>Held: its flyout open, or the hand holding one of its tools or buildings — the wash, the ribbon and the lapis word.</summary>
    internal bool Held => _button.ButtonPressed || _inHand();

    /// <summary>New until clicked (D880): the rubric word and the stroke.</summary>
    internal bool IsNew => _isNew();

    /// <summary>The picture on the paper: the button's own painted icon, or its mark where it has none (Menu).</summary>
    internal string Shows => _mark ?? (_button.Icon?.ResourcePath.GetFile() is { Length: > 0 } file ? file
        : _button.Icon is not null ? "a picture"
        : _button.GetChildren().OfType<Control>().Any(c => c is not OakBarFace and not UiIcon) ? "its glyph" : "nothing");

    /// <summary>The word's colour: new, held or as it rests — the paper's inks.</summary>
    internal Color WordColour => IsNew ? UiLook.BoardColour("bar_new_text", UiLook.New)
        : Held ? UiLook.BoardColour("bar_held_text", UiLook.Held) : UiLook.BoardColour("bar_text", UiLook.Text);

    /// <summary>The new mark's stroke this face draws under a new word.</summary>
    internal StyleBox? Stroke => _stroke;

    /// <summary>Room for a flyout's mark after its word, logical px.</summary>
    internal const float MoreRoom = 12f;

    /// <summary>The word's widest line, logical px, its flyout's mark included.</summary>
    internal static float WordWidth(Font face, string text)
    {
        (string[] lines, bool more) = OakTray.WordOf(text);
        return lines.Max(l => face.GetStringSize(l, HorizontalAlignment.Left, -1, OakTray.WordSize).X) + (more ? MoreRoom : 0f);
    }

    /// <summary>The hollow as drawn, in the face's own px: under the icon and the word, up to the paper's top, as wide as the word.</summary>
    internal Rect2 HollowRect
    {
        get
        {
            float wide = Mathf.Max(OakTray.HollowSize.X, WordWidth(_face, _button.Text) + 12f);
            return new Rect2((Size.X - wide) / 2f, -OakTray.HollowRise, wide, OakTray.HollowSize.Y);
        }
    }

    /// <summary>The ribbon as drawn, in the face's own px: its silk just right of the icon's room, hung from the tray's rim.</summary>
    internal Rect2 RibbonRect => new(
        new Vector2((Size.X / 2f) + (OakTray.IconSide / 2f) + OakTray.RibbonGap - (OakTray.SilkFrom * OakTray.RibbonScale), -OakTray.HollowRise),
        _ribbon.GetSize() * OakTray.RibbonScale);

    /// <summary>The ribbon's silk as drawn, in the face's own px, without its shadow.</summary>
    internal Rect2 SilkRect => new(RibbonRect.Position + new Vector2(OakTray.SilkFrom * OakTray.RibbonScale, 0f),
        new Vector2(OakTray.SilkWide * OakTray.RibbonScale, RibbonRect.Size.Y));

    /// <summary>The words' line, in the face's own px: under the icon, a line's half higher for a word on two lines.</summary>
    internal float FirstBaseline(int lines) =>
        OakTray.IconTop + OakTray.IconSide + OakTray.WordGap + _face.GetAscent(OakTray.WordSize) - ((lines - 1) * LineStep / 2f) + 1f;

    /// <summary>From one line of a word to the next, logical px.</summary>
    internal float LineStep => _face.GetHeight(OakTray.WordSize) - 2f;

    public override void _Draw()
    {
        bool held = Held;
        if (held || _button.IsHovered())
        {
            DrawHollow(HollowRect, held ? 1f : OakTray.HoverHollow);
        }

        if (held)
        {
            DrawTextureRect(_ribbon, RibbonRect, false);
        }

        float middle = Size.X / 2f;
        if (_mark is not null)
        {
            // Menu's mark where an icon would stand, in ink (as step 3's tile set it)
            Font face = UiLook.ReadingFace ?? _markFace;
            const int markSize = 34;
            Vector2 wide = face.GetStringSize(_mark, HorizontalAlignment.Left, -1, markSize);
            float centre = OakTray.IconTop + (OakTray.IconSide / 2f);
            DrawString(face, new Vector2(middle - (wide.X / 2f), centre + (face.GetAscent(markSize) - (wide.Y / 2f))), _mark,
                HorizontalAlignment.Left, -1, markSize, ParchmentLook.Ink);
        }
        else if (_button.Icon is { } icon && icon.GetWidth() > 0 && icon.GetHeight() > 0)
        {
            float fit = OakTray.IconSide / Mathf.Max(icon.GetWidth(), icon.GetHeight());
            Vector2 drawn = new Vector2(icon.GetWidth(), icon.GetHeight()) * fit;
            DrawTextureRect(icon, new Rect2(new Vector2(middle, OakTray.IconTop + (OakTray.IconSide / 2f)) - (drawn / 2f), drawn), false);
        }

        (string[] lines, bool more) = OakTray.WordOf(_button.Text);
        Color ink = WordColour;
        float y = FirstBaseline(lines.Length);
        float widest = 0f;
        for (int i = 0; i < lines.Length; i++)
        {
            float wide = _face.GetStringSize(lines[i], HorizontalAlignment.Left, -1, OakTray.WordSize).X;
            widest = Mathf.Max(widest, wide);
            float x = middle - ((wide + (more ? MoreRoom : 0f)) / 2f);
            DrawString(_face, new Vector2(x, y + (i * LineStep)), lines[i], HorizontalAlignment.Left, -1, OakTray.WordSize, ink);
            if (more && i == 0)
            {
                // the flyout's mark after the word, in the button's own face
                DrawString(_markFace, new Vector2(x + wide + 3f, y), OakTray.MoreMark.Trim(), HorizontalAlignment.Left, -1, OakTray.WordSize + 2, ink);
            }
        }

        if (IsNew && _stroke is not null)
        {
            // The new mark's stroke under the word, as the parchment's bar wears it (A272)
            float foot = y + ((lines.Length - 1) * LineStep) + OakTray.StrokeDrop;
            DrawStyleBox(_stroke, new Rect2(middle - (widest / 2f) - 3f, foot - 4f, widest + 6f, 8f));
        }
    }

    /// <summary>The held wash, three-sliced: its rounded ends as painted, its middle stretched to the word.</summary>
    private void DrawHollow(Rect2 at, float alpha)
    {
        float w = _hollow.GetWidth(), h = _hollow.GetHeight(), end = OakTray.HollowEnd * at.Size.Y / h;
        var tint = new Color(1f, 1f, 1f, alpha);
        void Slice(float x, float wide, float from, float span) =>
            DrawTextureRectRegion(_hollow, new Rect2(at.Position.X + x, at.Position.Y, wide, at.Size.Y), new Rect2(from, 0f, span, h), tint);
        Slice(0f, end, 0f, OakTray.HollowEnd);
        Slice(end, at.Size.X - (2f * end), OakTray.HollowEnd, w - (2f * OakTray.HollowEnd));
        Slice(at.Size.X - end, end, w - OakTray.HollowEnd, OakTray.HollowEnd);
    }
}
