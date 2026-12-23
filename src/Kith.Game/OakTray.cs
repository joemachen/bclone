using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The oak look's build bar (<c>alternate-ui.md §2</c> row 10, the build's step 3; Joe's call 7, A576: <i>"All as recommended"</i> —
/// today's painted icons, in tiles): a dark walnut tray pointed at its ends, iron straps and curls on them, a carved crest on its
/// top; each category and tool a cream tile with its painted icon inside and its word under it in cream on the wood; held, the
/// tile's lapis bead and the word in a pale lapis. The tray, the crest, the tiles and the grooves between the bar's groups are the
/// theme's parts; <c>Main.OakTray.cs</c> puts them on the bar.
/// </summary>
/// <remarks>
/// Every part is painted in Photoshop (A561): <c>D:\Projects\brushes\altui\altui.jsx</c>, its 2 × masters in <c>textures/ui/oak/</c> —
/// the tray, crest and tiles as mocked (A575), the groove new for the build (the mock drew its two lines).
/// ⚠️ <b>The tray stands at its painted height, 110</b> — the parchment's bar's own (<c>bar height:</c>), so the flyouts, the info card,
/// the tool options and every window placed above the bar stand where they did — and at that height its pointed ends are never
/// stretched: 200 master px at <see cref="TrayScale"/>.
/// </remarks>
internal static class OakTray
{
    /// <summary>Logical px a master px for the tray: its 200 master px at the bar's 110 — the ends drawn as painted, never stretched.</summary>
    internal const float TrayScale = 0.55f;

    /// <summary>
    /// The tray's room, logical px: clear of its pointed ends and their iron at the sides (the floor's flat run begins 113 master px in,
    /// ≈ 62) and of its rim above and below (29 and 31 master px, ≈ 16 and 17), the tiles and words on the floor between.
    /// </summary>
    internal static readonly Vector4 TrayRoom = new(66, 22, 66, 22);

    /// <summary>The row the tiles stand in, logical px: the bar's 110 less the tray's room above and below.</summary>
    internal const float RowHeight = 66f;

    /// <summary>A tile, logical px — the mock's 64 screen px on Joe's 2560 × 1440 over his 1.35 a logical px; its shadow included.</summary>
    internal const float TileSide = 46f;

    /// <summary>The painted icon inside a tile, logical px (the icons' masters are 80; the strip draws them at 20).</summary>
    internal const float IconSide = 30f;

    /// <summary>Where the tile's paper is centred, as a part of its side — its shadow falls right and below.</summary>
    internal static readonly Vector2 PaperCentre = new(0.48f, 0.477f);

    /// <summary>The gap from a tile's foot to its word's top, logical px.</summary>
    internal const float WordGap = 1f;

    /// <summary>
    /// The room each side of a tile's word or its tile, logical px — the mock's. (14 at first: the tray stood 870 wide at Joe's size, past
    /// the parchment's bar, its right end under his Dev window.)
    /// </summary>
    internal const float TilePad = 5f;

    /// <summary>How far below the word's row the new mark's stroke is drawn, logical px — clear of the word's foot, on the floor.</summary>
    internal const float StrokeDrop = 3f;

    /// <summary>The gap between the tiles, logical px.</summary>
    internal const int TileGap = 6;

    /// <summary>The most of Joe's window (1,422 at 75 %) the tray may take, every category earned: at 0.61 its right end ran
    /// under his Dev window (A583). The probe's bound, not a layout rule.</summary>
    internal const float MostOfTheWindow = 0.55f;

    /// <summary>The divider's room, logical px: the painted groove in its middle.</summary>
    internal const int GrooveRoom = 14;

    /// <summary>Logical px a master px for the crest: the mock's 156 screen px for its 260 master px, over 1.35 (≈ 0.44), a touch larger.</summary>
    internal const float CrestScale = 0.5f;

    /// <summary>How far the crest stands over the tray's top, logical px — the rest of it laid on the rim.</summary>
    internal const float CrestRise = 26f;

    /// <summary>The theme type variation of a tile's button: no skin of its own — the tile is drawn by its <see cref="OakTileFace"/>.</summary>
    internal const string TileVariation = "OakTile";

    /// <summary>Menu's mark in its tile (the mock's): Menu has no picture of its own (D1000).</summary>
    internal const string MenuMark = "≡";
}

/// <summary>
/// A bar button's face in the oak: its tile — held or not, warmer under the pointer — its painted icon inside, its word under it on the
/// wood. ⚠️ <b>The button itself is unchanged</b> — its text, icon, tooltip, toggle and tints are the ones the bar's code sets and the
/// probe reads — and drawn unseen (<c>SelfModulate</c> clear), so no state the bar's code puts on it (the hand's tint, the new mark's
/// red and stroke) can turn ink on the dark wood. The face reads that state each time the button redraws and says it in the oak's
/// words: cream; held, a pale lapis and the held tile; new, the lit red and the new mark's stroke.
/// </summary>
internal sealed partial class OakTileFace : Control
{
    private readonly Button _button;
    private readonly Texture2D _tile;
    private readonly Texture2D _tileHeld;
    private readonly int _wordSize;
    private readonly StyleBox? _stroke;
    private readonly System.Func<bool> _isNew;
    private readonly System.Func<bool> _inHand;
    private readonly string? _mark;

    internal OakTileFace(Button button, Texture2D tile, Texture2D tileHeld, int wordSize, StyleBox? stroke, System.Func<bool> isNew, System.Func<bool> inHand, string? mark)
    {
        Name = "OakTileFace";
        _button = button;
        _tile = tile;
        _tileHeld = tileHeld;
        _wordSize = wordSize;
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

    /// <summary>Held: its flyout open, or the hand holding one of its tools or buildings — the lapis tile.</summary>
    internal bool Held => _button.ButtonPressed || _inHand();

    /// <summary>New until clicked (D880): the lit red word and the stroke.</summary>
    internal bool IsNew => _isNew();

    /// <summary>The picture in its tile: the button's own painted icon, or its mark where it has none (Menu).</summary>
    internal string Shows => _mark ?? (_button.Icon?.ResourcePath.GetFile() is { Length: > 0 } file ? file
        : _button.Icon is not null ? "a picture"
        : _button.GetChildren().OfType<Control>().Any(c => c is not OakTileFace and not UiIcon) ? "its glyph" : "nothing");

    /// <summary>The word's colour: new, held or as it rests — the oak's colours for words on its wood.</summary>
    internal Color WordColour => IsNew ? UiLook.BoardColour("tile_new_text", UiLook.New)
        : Held ? UiLook.BoardColour("tile_held_text", UiLook.Held) : UiLook.BoardColour("tile_text", UiLook.Text);

    /// <summary>The new mark's stroke this face draws under a new word — the parchment's, lit for the wood.</summary>
    internal StyleBox? Stroke => _stroke;

    /// <summary>The tile as drawn, in the face's own px: its top centred over the word.</summary>
    internal Rect2 TileRect => new((Size.X - OakTray.TileSide) / 2f, 0f, OakTray.TileSide, OakTray.TileSide);

    public override void _Draw()
    {
        Rect2 tile = TileRect;
        Color warm = !Held && _button.IsHovered() ? new Color(1.08f, 1.06f, 1.02f) : Colors.White;
        DrawTextureRect(Held ? _tileHeld : _tile, tile, false, warm);

        Vector2 paper = tile.Position + (tile.Size * OakTray.PaperCentre);
        if (_mark is not null)
        {
            Font face = UiLook.ReadingFace ?? _button.GetThemeFont("font");
            const int markSize = 26;
            Vector2 wide = face.GetStringSize(_mark, HorizontalAlignment.Left, -1, markSize);
            DrawString(face, new Vector2(paper.X - (wide.X / 2f), paper.Y + (face.GetAscent(markSize) - (wide.Y / 2f))), _mark,
                HorizontalAlignment.Left, -1, markSize, ParchmentLook.Ink);
        }
        else if (_button.Icon is { } icon && icon.GetWidth() > 0 && icon.GetHeight() > 0)
        {
            float fit = OakTray.IconSide / Mathf.Max(icon.GetWidth(), icon.GetHeight());
            Vector2 drawn = new Vector2(icon.GetWidth(), icon.GetHeight()) * fit;
            DrawTextureRect(icon, new Rect2(paper - (drawn / 2f), drawn), false);
        }

        Font font = _button.GetThemeFont("font");
        int size = _wordSize; // the button's own is a pixel, so it never stands taller than the row
        float width = font.GetStringSize(_button.Text, HorizontalAlignment.Left, -1, size).X;
        float x = (Size.X - width) / 2f;
        float top = OakTray.TileSide + OakTray.WordGap;
        if (IsNew && _stroke is not null)
        {
            // The new mark's stroke under the word, as the parchment's bar wears it (A272), drawn here so it never takes the tile's place.
            DrawStyleBox(_stroke, new Rect2(x - 4f, 0f, width + 8f, Size.Y + OakTray.StrokeDrop));
        }

        DrawString(font, new Vector2(x, top + font.GetAscent(size)), _button.Text, HorizontalAlignment.Left, -1, size, WordColour);
    }
}
