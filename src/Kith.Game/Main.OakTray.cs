using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE OAK'S BUILD BAR (<c>alternate-ui.md §2</c> row 10, the build's step 3; Joe's call 7, A576: today's painted icons, in tiles;
/// his go, 2026-12-22: <i>"looks good, start step 3"</i>). In the oak look the bar's band is a dark walnut tray, pointed at its ends
/// with iron on them and a carved crest on its top; each category and tool stands as a cream tile, its painted icon inside and its
/// word under it in cream on the wood; held, the tile's lapis bead and a pale lapis word; the two dividers grooves cut in the floor.
/// ⚠️ <b>The same buttons, dressed, never rebuilt:</b> every button the bar's code makes, lights, marks new and opens a flyout from is
/// the one it was, drawn unseen under its <see cref="OakTileFace"/> — so nothing in <c>Main.ToolBar.cs</c>, <c>RelightTheStrip</c> or
/// <c>Main.NewMarks.cs</c> knows the look. The tray stands at the parchment's 110, so every flyout opens where it did.
/// </remarks>
public partial class Main
{
    /// <summary>The bar's tile faces as dressed — empty in the parchment, for the probe.</summary>
    private readonly List<OakTileFace> _oakTiles = new();

    /// <summary>
    /// The oak's tray and tiles on the build bar — nothing in a look without <c>bar_tiles</c>. Called once, after the bar is built
    /// (<c>BuildControlPanel</c>).
    /// </summary>
    private void DressTheBuildBar()
    {
        if (!UiLook.BarTiles || UiLook.BoardPart("tray") is not { } tray || UiLook.BoardPart("tray_groove") is not { } groove
            || UiLook.NamedIcon("crest") is not { } crest || UiLook.NamedIcon("tile") is not { } tile
            || UiLook.NamedIcon("tile_held") is not { } held)
        {
            return;
        }

        _toolBarPanel.AddThemeStyleboxOverride("panel", tray);
        _toolBarRow.AddThemeConstantOverride("separation", OakTray.TileGap);
        _toolBarRow.CustomMinimumSize = new Vector2(0f, OakTray.RowHeight);

        // The crest on the tray's top, at its middle, standing over it (the panel's own draw, after its skin: no node to lay out).
        PanelContainer panel = _toolBarPanel;
        panel.Draw += () =>
        {
            Vector2 size = crest.GetSize() * OakTray.CrestScale;
            panel.DrawTextureRect(crest, new Rect2((panel.Size.X - size.X) / 2f, -OakTray.CrestRise, size), false);
        };

        StyleBox? stroke = LitForTheWood(UiLook.NewStroke, UiLook.BoardColour("tile_new_text", UiLook.New));
        foreach (Node child in _toolBarRow.GetChildren())
        {
            switch (child)
            {
                case VSeparator divider:
                    divider.AddThemeStyleboxOverride("separator", groove);
                    divider.AddThemeConstantOverride("separation", OakTray.GrooveRoom);
                    break;
                case Button button:
                    DressTheTile(button, tile, held, stroke);
                    break;
            }
        }

        panel.QueueRedraw();
    }

    /// <summary>One bar button as a tile: drawn unseen under its face, as wide as its word or its tile, the row's height.</summary>
    private void DressTheTile(Button button, Texture2D tile, Texture2D held, StyleBox? stroke)
    {
        button.ThemeTypeVariation = OakTray.TileVariation;
        button.SelfModulate = Colors.Transparent;
        Font font = button.GetThemeFont("font");
        int size = button.GetThemeFontSize("font_size");
        float word = font.GetStringSize(button.Text, HorizontalAlignment.Left, -1, size).X;
        button.CustomMinimumSize = new Vector2(Mathf.Ceil(Mathf.Max(OakTray.TileSide, word) + (OakTray.TilePad * 2f)), OakTray.RowHeight);

        // Its own words laid out at a pixel: unseen, at their size over its icon they stood the button 70 tall in the row's 66 (and 78
        // with the new mark's stroke) — the bar 114 and 122. Its face sets the word at the size it had.
        button.AddThemeFontSizeOverride("font_size", 1);

        var face = new OakTileFace(button, tile, held, size, stroke, () => button.HasMeta(NewMeta),
            () => UiLook.TintOf(button).IsEqualApprox(UiLook.Held), ReferenceEquals(button, _menuButton) ? OakTray.MenuMark : null);
        button.AddChild(face);
        button.MoveChild(face, 0); // under a drawn glyph, where a category has no painted icon

        // A drawn glyph (no painted icon) sits in the tile's middle, as the icon would.
        foreach (Control glyph in button.GetChildren().OfType<Control>().Where(c => c != face && c is not UiIcon))
        {
            float half = (glyph.OffsetBottom - glyph.OffsetTop) / 2f;
            float middle = OakTray.TileSide * OakTray.PaperCentre.Y;
            glyph.OffsetTop = middle - half;
            glyph.OffsetBottom = middle + half;
        }

        _oakTiles.Add(face);
    }

    /// <summary>
    /// The new mark's painted stroke (<c>controls/underline.png</c>, A272) tinted to the red the new word is lit in on the wood — its
    /// rubric is too dark to see there — by the mean of its own painted pixels, as the yard things are tinted (A562). Null where the look
    /// paints no stroke.
    /// </summary>
    private static StyleBox? LitForTheWood(StyleBox? stroke, Color lit)
    {
        if (stroke is not PaintedPatch patch || OakPixels(patch.Texture) is not { } image)
        {
            return stroke;
        }

        double r = 0, g = 0, b = 0;
        int n = 0;
        for (int y = 0; y < image.GetHeight(); y += 2)
        {
            for (int x = 0; x < image.GetWidth(); x += 2)
            {
                Color c = image.GetPixel(x, y);
                if (c.A > 0.5f)
                {
                    r += c.R;
                    g += c.G;
                    b += c.B;
                    n++;
                }
            }
        }

        if (n == 0)
        {
            return stroke;
        }

        var tinted = (PaintedPatch)patch.Duplicate();
        tinted.Modulate = new Color(lit.R / (float)System.Math.Max(r / n, 0.02), lit.G / (float)System.Math.Max(g / n, 0.02), lit.B / (float)System.Math.Max(b / n, 0.02));
        return tinted;
    }

    /// <summary>
    /// ⭐ The <c>oak look:</c> line's step 3 (row 10): the tray's parts are the oak's and the parchment has none, so its bar is today's;
    /// the tray stands at its painted height, the parchment's 110, its ends never stretched; the cream, the held lapis and the new red
    /// read on the tray's floor where the words stand. Then the bar as it stands: in the parchment no tile; worn in the oak
    /// (<c>KITH_LOOK=oak</c>), every button a tile — drawn unseen under its face, its word and picture its own — the dividers grooves,
    /// each flyout's tile held and its word lapis while it is open, a new mark lit red, the hand's tool held; and every flyout opening
    /// on the tray's top, inside the window, at 1,280 and at Joe's 1,422.
    /// </summary>
    private string TheOakTrayStands(Theme parchment, Theme oak, List<string> faults)
    {
        string t = UiLook.Type;
        static string FileOf(Resource? r) => (r is PaintedPatch p ? p.Texture : r as Texture2D)?.ResourcePath.GetFile() ?? "nothing";

        // ---- the parts: the oak's; none in the parchment ----
        if (parchment.HasConstant("bar_tiles", t) || oak.GetConstant("bar_tiles", t) != 1)
        {
            faults.Add("bar_tiles is not 1 in the oak alone");
        }

        foreach (string role in new[] { "tray", "tray_groove" })
        {
            string o = oak.HasStylebox(role, t) ? FileOf(oak.GetStylebox(role, t)) : "nothing";
            if (parchment.HasStylebox(role, t) || o != role + ".png")
            {
                faults.Add($"{role} is {o} in the oak and {(parchment.HasStylebox(role, t) ? "something" : "nothing")} in the parchment");
            }
        }

        foreach (string icon in new[] { "crest", "tile", "tile_held" })
        {
            string o = oak.HasIcon(icon, t) ? FileOf(oak.GetIcon(icon, t)) : "nothing";
            if (parchment.HasIcon(icon, t) || o != icon + ".png")
            {
                faults.Add($"{icon} is {o} in the oak, or the parchment has one");
            }
        }

        // ---- the tray at its painted height, the parchment's bar's own: its pointed ends never stretched ----
        float trayTall = 0f;
        if (oak.GetStylebox("tray", t) is PaintedPatch trayPatch && trayPatch.Texture is { } trayTexture)
        {
            trayTall = trayTexture.GetHeight() * trayPatch.Scale;
            float rows = trayPatch.ContentMarginTop + OakTray.RowHeight + trayPatch.ContentMarginBottom;
            if (!Mathf.IsEqualApprox(trayTall, ToolBarHeight) || !Mathf.IsEqualApprox(rows, ToolBarHeight))
            {
                faults.Add($"the tray is painted {trayTall:F1} tall and its room and row make {rows:F1}, not the bar's {ToolBarHeight:F0}: its ends would stretch");
            }
        }
        else
        {
            faults.Add("no painted tray to measure");
        }

        // ---- the words on the tray's floor, where they stand (Non-Negotiable §1.1) ----
        double cream = double.MaxValue, lapis = double.MaxValue, red = double.MaxValue;
        if (oak.GetStylebox("tray", t) is PaintedPatch floorPatch && OakPixels(floorPatch.Texture) is { } floor)
        {
            float s = 1f / floorPatch.Scale;
            int top = (int)((floorPatch.ContentMarginTop + OakTray.TileSide + OakTray.WordGap) * s);
            int foot = (int)((ToolBarHeight - floorPatch.ContentMarginBottom) * s); // the words' foot: the row's
            int left = (int)(floorPatch.ContentMarginLeft * s);
            int right = floor.GetWidth() - 1 - (int)(floorPatch.ContentMarginRight * s);
            for (int x = left; x <= right; x += 12)
            {
                for (int y = top; y <= foot; y += 4)
                {
                    Color wood = floor.GetPixel(x, y) with { A = 1f };
                    cream = System.Math.Min(cream, OakRatio(oak.GetColor("tile_text", t), wood));
                    lapis = System.Math.Min(lapis, OakRatio(oak.GetColor("tile_held_text", t), wood));
                    red = System.Math.Min(red, OakRatio(oak.GetColor("tile_new_text", t), wood));
                }
            }
        }

        if (cream < 4.5 || lapis < 4.5 || red < 4.5)
        {
            faults.Add($"on the tray's floor the cream reads {cream:F2}:1, the held lapis {lapis:F2}:1, the new red {red:F2}:1");
        }

        string inks = $"the tray {trayTall:F0} tall as painted; on its floor the cream {cream:F2}:1, the held lapis {lapis:F2}:1, the new red {red:F2}:1";

        // ---- the bar as it stands: no tile in the parchment ----
        var buttons = _toolBarRow.GetChildren().OfType<Button>().ToList();
        if (!UiLook.IsOak)
        {
            if (_oakTiles.Count != 0 || _toolBarPanel.FindChildren("OakTileFace", nameof(Control), true, false).Count != 0
                || buttons.Any(b => b.SelfModulate.A < 1f || b.ThemeTypeVariation == OakTray.TileVariation)
                || FileOf(_toolBarPanel.GetThemeStylebox("panel")) != "band.png")
            {
                faults.Add($"in the parchment the bar is dressed ({_oakTiles.Count} tiles, its skin {FileOf(_toolBarPanel.GetThemeStylebox("panel"))})");
            }

            return $"{inks}; no tile in the parchment";
        }

        // ---- worn in the oak: every button a tile, the dividers grooves ----
        foreach (Button button in buttons)
        {
            var faces = button.GetChildren().OfType<OakTileFace>().ToList();
            if (faces.Count != 1 || button.SelfModulate.A != 0f || button.ThemeTypeVariation != OakTray.TileVariation)
            {
                faults.Add($"{button.Text} has {faces.Count} faces, its own drawing {(button.SelfModulate.A == 0f ? "unseen" : "seen")}");
                continue;
            }

            string want = ReferenceEquals(button, _menuButton) ? OakTray.MenuMark : button.Icon is { } icon ? icon.ResourcePath.GetFile() : "its glyph";
            if (faces[0].Shows != want || faces[0].Shows == "nothing" || button.GetChild(0) != faces[0])
            {
                faults.Add($"{button.Text}'s tile shows {faces[0].Shows}, not {want}, or lies over its glyph");
            }
        }

        var grooves = _toolBarRow.GetChildren().OfType<VSeparator>().ToList();
        if (grooves.Count != 2 || grooves.Any(g => FileOf(g.GetThemeStylebox("separator")) != "tray_groove.png")
            || FileOf(_toolBarPanel.GetThemeStylebox("panel")) != "tray.png" || !Mathf.IsEqualApprox(_toolBarPanel.GetCombinedMinimumSize().Y, ToolBarHeight))
        {
            faults.Add($"the bar's skin is {FileOf(_toolBarPanel.GetThemeStylebox("panel"))}, {grooves.Count} dividers, {_toolBarPanel.GetCombinedMinimumSize().Y:F0} tall");
        }

        // ---- held, new and in hand, each said in the oak's words ----
        float trayShare = 0f;
        using (PoseEveryCategoryEarned())
        {
            Color creamInk = oak.GetColor("tile_text", t), lapisInk = oak.GetColor("tile_held_text", t), newInk = oak.GetColor("tile_new_text", t);
            var targets = _categoryButtons.Select(c => (BuildTab.Build, (BuildCategory?)c.Category, c.Button)).ToList();
            targets.Add((BuildTab.Removal, null, _removeButton));
            targets.Add((BuildTab.Harvest, null, _harvestButton));
            foreach ((BuildTab tab, BuildCategory? category, Button button) in targets)
            {
                ToggleTheFlyout(tab, category);
                PlaceTheToolBar();
                OakTileFace face = _oakTiles.First(f => f.Button == button);
                var others = _oakTiles.Where(f => f != face && f.Held).Select(f => f.Button.Text).ToList();
                if (!face.Held || !face.WordColour.IsEqualApprox(face.IsNew ? newInk : lapisInk) || others.Count != 0)
                {
                    faults.Add($"{button.Text}'s flyout open: its tile held {face.Held}, its word {face.WordColour.ToHtml(false)}; held besides: {string.Join(", ", others)}");
                }

                // ⭐ The flyout on the tray's top, inside the window — at the probe's size and at Joe's (1,422 at 75 %).
                foreach ((float w, float h) in new[] { (Size.X, Size.Y), (JoesWidth, 800f) })
                {
                    LayOutTheFlyoutRow();
                    Rect2 fly = FlyoutRect(w, h, button);
                    Rect2 bar = ToolBarRect(w, h);
                    if (!Mathf.IsEqualApprox(fly.End.Y, bar.Position.Y) || fly.Position.X < Edge - 0.5f || fly.End.X > w - Edge + 0.5f
                        || fly.Position.Y < 0f || bar.Position.X < Edge - 0.5f || bar.End.X > w - Edge + 0.5f)
                    {
                        faults.Add($"at {w:F0}: {button.Text}'s flyout {fly} does not stand on the tray {bar} inside the window");
                    }
                }

                ToggleTheFlyout(tab, category);
            }

            // ⭐ The tray's width at Joe's size, every category earned: its share of his window. 14 px beside each word made it 870 of
            // 1,422 (0.61) and ran its right end under his Dev window (A583); the mock's 5 make it about half.
            trayShare = ToolBarRect(JoesWidth, 800f).Size.X / JoesWidth;
            if (trayShare > OakTray.MostOfTheWindow)
            {
                faults.Add($"the tray takes {trayShare:P0} of Joe's window, more than {OakTray.MostOfTheWindow:P0}: it runs under the windows beside it");
            }

            Button works = _categoryButtons.Find(c => c.Category == BuildCategory.Works).Button;
            OakTileFace worksFace = _oakTiles.First(f => f.Button == works);
            bool wasNew = works.HasMeta(NewMeta);
            WearNew(works, true);
            bool lit = worksFace.IsNew && worksFace.WordColour.IsEqualApprox(newInk) && !worksFace.Held
                && worksFace.Stroke is PaintedPatch { Texture: { } swash } litStroke && swash.ResourcePath.GetFile() == "underline.png"
                && litStroke.Modulate != Colors.White;
            WearNew(works, false);
            bool plain = !worksFace.IsNew && worksFace.WordColour.IsEqualApprox(creamInk);
            WearNew(works, wasNew);
            UiLook.Tint(works, UiLook.Held);
            bool inHand = worksFace.Held && worksFace.WordColour.IsEqualApprox(lapisInk);
            RelightTheStrip();
            if (!lit || !plain || !inHand)
            {
                faults.Add($"Works marked new reads lit red {lit}, unmarked cream {plain}, its building in hand held {inHand}");
            }
        }

        return $"{inks}; worn: {buttons.Count} tiles and 2 grooves on the tray, each flyout's tile held while open and its flyout on the tray at {Size.X:F0} and {JoesWidth:F0}, new lit red, the hand's held; the tray {trayShare:P0} of Joe's window";
    }
}
