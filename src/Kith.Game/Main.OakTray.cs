using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE OAK'S BUILD BAR (<c>alternate-ui.md §2</c> row 10). Step 3 (A583) built it as a walnut tray of cream tiles; Joe's pass 6 put it
/// on watercolour paper (A591, his <i>"looks good! proceed"</i> to the mock): the paper in a walnut frame, its ends square with iron
/// filigree, the crest on its top; each category and tool its painted icon on the paper and its word under it in ink capitals; held, a
/// faint wash, the lapis ribbon beside the icon and the word in lapis; new, the rubric word and its stroke; the two dividers rules carved in it.
/// ⚠️ <b>The same buttons, dressed, never rebuilt:</b> every button the bar's code makes, lights, marks new and opens a flyout from is
/// the one it was, drawn unseen under its <see cref="OakBarFace"/> — so nothing in <c>Main.ToolBar.cs</c>, <c>RelightTheStrip</c> or
/// <c>Main.NewMarks.cs</c> knows the look. The tray stands at the parchment's 110, so every flyout opens where it did.
/// </remarks>
public partial class Main
{
    /// <summary>The bar's faces as dressed — empty in the parchment, for the probe.</summary>
    private readonly List<OakBarFace> _oakBarFaces = new();

    /// <summary>
    /// The oak's paper tray on the build bar — nothing in a look without <c>bar_tiles</c>. Called once, after the bar is built
    /// (<c>BuildControlPanel</c>).
    /// </summary>
    private void DressTheBuildBar()
    {
        if (!UiLook.BarTiles || UiLook.BoardPart("tray") is not { } tray || UiLook.BoardPart("paper_rule") is not { } rule
            || UiLook.NamedIcon("crest") is not { } crest || UiLook.NamedIcon("paper_held") is not { } hollow
            || UiLook.NamedIcon("bar_ribbon") is not { } ribbon)
        {
            return;
        }

        _toolBarPanel.AddThemeStyleboxOverride("panel", tray);
        _toolBarRow.AddThemeConstantOverride("separation", OakTray.ButtonGap);
        _toolBarRow.CustomMinimumSize = new Vector2(0f, OakTray.RowHeight);

        // The crest — the sign's design in the bar's iron (A622) — on the tray's top, at its middle, standing over it (the panel's own draw, after its skin: no node to lay out).
        PanelContainer panel = _toolBarPanel;
        panel.Draw += () =>
        {
            Vector2 size = crest.GetSize() * OakTray.CrestScale;
            panel.DrawTextureRect(crest, new Rect2((panel.Size.X - size.X) / 2f, -OakTray.CrestRise, size), false);
        };

        Font face = _toolBarPanel.GetThemeFont("font", UiLook.HeaderLabel); // the heading face, Metamorphous (A120)
        foreach (Node child in _toolBarRow.GetChildren())
        {
            switch (child)
            {
                case VSeparator divider:
                    divider.AddThemeStyleboxOverride("separator", rule);
                    divider.AddThemeConstantOverride("separation", OakTray.RuleRoom);
                    break;
                case Button button:
                    DressTheBarButton(button, hollow, ribbon, face, UiLook.NewStroke);
                    break;
            }
        }

        panel.QueueRedraw();
    }

    /// <summary>One bar button on the paper: drawn unseen under its face, as wide as its word or its icon and ribbon, the row's height.</summary>
    private void DressTheBarButton(Button button, Texture2D hollow, Texture2D ribbon, Font face, StyleBox? stroke)
    {
        button.ThemeTypeVariation = OakTray.ButtonVariation;
        button.SelfModulate = Colors.Transparent;
        float word = OakBarFace.WordWidth(face, button.Text);
        button.CustomMinimumSize = new Vector2(Mathf.Ceil(Mathf.Max(OakTray.NarrowestButton, word + (OakTray.ButtonPad * 2f))), OakTray.RowHeight);

        // Its own words laid out at a pixel: unseen, at their size over its icon they stood the button taller than the row (70 in its
        // 66, 78 with the new mark's stroke: the bar 114 and 122, A583). Its face sets the word.
        button.AddThemeFontSizeOverride("font_size", 1);

        var barFace = new OakBarFace(button, hollow, ribbon, face, stroke, () => button.HasMeta(NewMeta),
            () => UiLook.TintOf(button).IsEqualApprox(UiLook.Held), ReferenceEquals(button, _menuButton) ? OakTray.MenuMark : null);
        button.AddChild(barFace);
        button.MoveChild(barFace, 0); // under a drawn glyph, where a category has no painted icon

        // A drawn glyph (no painted icon) sits where the icon would.
        foreach (Control glyph in button.GetChildren().OfType<Control>().Where(c => c != barFace && c is not UiIcon))
        {
            float half = (glyph.OffsetBottom - glyph.OffsetTop) / 2f;
            float middle = OakTray.IconTop + (OakTray.IconSide / 2f);
            glyph.OffsetTop = middle - half;
            glyph.OffsetBottom = middle + half;
        }

        _oakBarFaces.Add(barFace);
    }

    /// <summary>
    /// ⭐ The <c>oak look:</c> line's build bar (row 10; step 3, A583; on paper, A591): the tray's parts are the oak's and the parchment
    /// has none, so its bar is today's; the tray stands at its painted height, the parchment's 110, its ends never stretched; the ink, the
    /// held lapis and the new rubric read on the paper where the words stand, the lapis in the held hollow too. Then the bar as it stands:
    /// in the parchment no face; worn in the oak (<c>KITH_LOOK=oak</c>), every button on the paper — drawn unseen under its face, its word
    /// and picture its own, its word in the heading face — the dividers rules, each flyout's button held and its word lapis while it is
    /// open, a new mark in the rubric, the hand's tool held; and every flyout opening on the tray's top, inside the window, at 1,280 and
    /// at Joe's 1,422.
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

        foreach (string role in new[] { "tray", "paper_rule" })
        {
            string o = oak.HasStylebox(role, t) ? FileOf(oak.GetStylebox(role, t)) : "nothing";
            if (parchment.HasStylebox(role, t) || o != role + ".png")
            {
                faults.Add($"{role} is {o} in the oak and {(parchment.HasStylebox(role, t) ? "something" : "nothing")} in the parchment");
            }
        }

        foreach (string icon in new[] { "crest", "paper_held", "bar_ribbon" })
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

        // ---- the words on the paper, where they stand (Non-Negotiable §1.1); the held lapis in the hollow too ----
        double ink = double.MaxValue, lapis = double.MaxValue, red = double.MaxValue, hollowed = double.MaxValue;
        Image? hollow = oak.HasIcon("paper_held", t) ? OakPixels(oak.GetIcon("paper_held", t)) : null;
        if (oak.GetStylebox("tray", t) is PaintedPatch floorPatch && OakPixels(floorPatch.Texture) is { } floor)
        {
            float s = 1f / floorPatch.Scale;
            // where the words stand: from a two-line word's top (a line's half over the icon's foot) to the row's foot less the paper's
            // shaded rim, and in from the room by a button's pad — the frame's shadow on the paper's edge is under no word
            int top = (int)((floorPatch.ContentMarginTop + OakTray.IconTop + OakTray.IconSide - 2f) * s);
            int foot = (int)((floorPatch.ContentMarginTop + OakTray.RowHeight - 6f) * s);
            int left = (int)((floorPatch.ContentMarginLeft + OakTray.ButtonPad) * s);
            int right = floor.GetWidth() - 1 - (int)((floorPatch.ContentMarginRight + OakTray.ButtonPad) * s);
            for (int x = left; x <= right; x += 12)
            {
                for (int y = top; y <= foot; y += 4)
                {
                    Color paper = floor.GetPixel(x, y) with { A = 1f };
                    ink = System.Math.Min(ink, OakRatio(oak.GetColor("bar_text", t), paper));
                    lapis = System.Math.Min(lapis, OakRatio(oak.GetColor("bar_held_text", t), paper));
                    red = System.Math.Min(red, OakRatio(oak.GetColor("bar_new_text", t), paper));
                    if (hollow is not null)
                    {
                        // the hollow over this paper, where its word stands: its middle, the words' rows (the drawn hollow is 75 px tall)
                        float k = hollow.GetHeight() / OakTray.HollowSize.Y;
                        for (float wy = OakTray.HollowRise + OakTray.IconTop + OakTray.IconSide; wy < OakTray.HollowRise + OakTray.RowHeight - 8f; wy += 3f)
                        {
                            Color over = hollow.GetPixel(hollow.GetWidth() / 2 - 20, (int)(wy * k));
                            hollowed = System.Math.Min(hollowed, OakRatio(oak.GetColor("bar_held_text", t), paper.Lerp(over with { A = 1f }, over.A) with { A = 1f }));
                        }
                    }
                }
            }
        }

        if (ink < 4.5 || lapis < 4.5 || red < 4.5 || hollowed < 4.5)
        {
            faults.Add($"on the paper the ink reads {ink:F2}:1, the held lapis {lapis:F2}:1 (in its hollow {hollowed:F2}:1), the new rubric {red:F2}:1");
        }

        string inks = $"the tray {trayTall:F0} tall as painted; on its paper the ink {ink:F2}:1, the held lapis {lapis:F2}:1 (in its hollow {hollowed:F2}:1), the new rubric {red:F2}:1";

        // ---- the bar as it stands: no face in the parchment ----
        var buttons = _toolBarRow.GetChildren().OfType<Button>().ToList();
        if (!UiLook.IsOak)
        {
            if (_oakBarFaces.Count != 0 || _toolBarPanel.FindChildren("OakBarFace", nameof(Control), true, false).Count != 0
                || buttons.Any(b => b.SelfModulate.A < 1f || b.ThemeTypeVariation == OakTray.ButtonVariation)
                || FileOf(_toolBarPanel.GetThemeStylebox("panel")) != "band.png")
            {
                faults.Add($"in the parchment the bar is dressed ({_oakBarFaces.Count} faces, its skin {FileOf(_toolBarPanel.GetThemeStylebox("panel"))})");
            }

            return $"{inks}; no face on the parchment's bar";
        }

        // ---- worn in the oak: every button on the paper, its word in the heading face; the dividers rules ----
        Font heading = oak.GetFont("font", UiLook.HeaderLabel);
        foreach (Button button in buttons)
        {
            var faces = button.GetChildren().OfType<OakBarFace>().ToList();
            if (faces.Count != 1 || button.SelfModulate.A != 0f || button.ThemeTypeVariation != OakTray.ButtonVariation || faces[0].Face != heading)
            {
                faults.Add($"{button.Text} has {faces.Count} faces, its own drawing {(button.SelfModulate.A == 0f ? "unseen" : "seen")}");
                continue;
            }

            string want = ReferenceEquals(button, _menuButton) ? OakTray.MenuMark : button.Icon is { } icon ? icon.ResourcePath.GetFile() : "its glyph";
            if (faces[0].Shows != want || faces[0].Shows == "nothing" || button.GetChild(0) != faces[0])
            {
                faults.Add($"{button.Text}'s face shows {faces[0].Shows}, not {want}, or lies over its glyph");
            }
        }

        var grooves = _toolBarRow.GetChildren().OfType<VSeparator>().ToList();
        if (grooves.Count != 2 || grooves.Any(g => FileOf(g.GetThemeStylebox("separator")) != "paper_rule.png")
            || FileOf(_toolBarPanel.GetThemeStylebox("panel")) != "tray.png" || !Mathf.IsEqualApprox(_toolBarPanel.GetCombinedMinimumSize().Y, ToolBarHeight))
        {
            faults.Add($"the bar's skin is {FileOf(_toolBarPanel.GetThemeStylebox("panel"))}, {grooves.Count} dividers, {_toolBarPanel.GetCombinedMinimumSize().Y:F0} tall");
        }

        // ---- held, new and in hand, each said in the oak's words ----
        float trayShare = 0f;
        using (PoseEveryCategoryEarned())
        {
            // ⭐ The ribbon beside its icon (A622, Joe's C), every category earned: inside its own button's room, off its icon, and nearer
            // its own icon than the next button's or a divider. Laid out here as the row lays them, each at its least width.
            var row = _toolBarRow.GetChildren().OfType<Control>().Where(c => c.Visible).Select(c => (Control: c, Wide: c.GetCombinedMinimumSize().X)).ToList();
            for (int i = 0; i < row.Count; i++)
            {
                if (_oakBarFaces.FirstOrDefault(f => f.Button == row[i].Control) is not { } worn)
                {
                    continue;
                }

                float half = row[i].Wide / 2f, from = worn.SilkRect.Position.X - (worn.Size.X / 2f), to = worn.SilkRect.End.X - (worn.Size.X / 2f), off = from - (OakTray.IconSide / 2f);
                float next = i + 1 == row.Count ? float.MaxValue
                    : half - to + OakTray.ButtonGap + (row[i + 1].Control is Button ? (row[i + 1].Wide - OakTray.IconSide) / 2f : row[i + 1].Wide / 2f);
                if (off < 0f || to > half || to - from < 10f || next < 3f * off)
                {
                    faults.Add($"{worn.Button.Text}'s ribbon, {to - from:F0} wide, hangs {off:F1} px off its icon, {half - to:F1} inside its button and {next:F1} from the next thing on the bar (want clear of the icon, inside the button, the next thing at least three times as far)");
                }
            }

            Color plainInk = oak.GetColor("bar_text", t), lapisInk = oak.GetColor("bar_held_text", t), newInk = oak.GetColor("bar_new_text", t);
            var targets = _categoryButtons.Select(c => (BuildTab.Build, (BuildCategory?)c.Category, c.Button)).ToList();
            targets.Add((BuildTab.Removal, null, _removeButton));
            targets.Add((BuildTab.Harvest, null, _harvestButton));
            foreach ((BuildTab tab, BuildCategory? category, Button button) in targets)
            {
                ToggleTheFlyout(tab, category);
                PlaceTheToolBar();
                OakBarFace face = _oakBarFaces.First(f => f.Button == button);
                var others = _oakBarFaces.Where(f => f != face && f.Held).Select(f => f.Button.Text).ToList();
                if (!face.Held || !face.WordColour.IsEqualApprox(face.IsNew ? newInk : lapisInk) || others.Count != 0)
                {
                    faults.Add($"{button.Text}'s flyout open: held {face.Held}, its word {face.WordColour.ToHtml(false)}; held besides: {string.Join(", ", others)}");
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
            OakBarFace worksFace = _oakBarFaces.First(f => f.Button == works);
            bool wasNew = works.HasMeta(NewMeta);
            WearNew(works, true);
            bool lit = worksFace.IsNew && worksFace.WordColour.IsEqualApprox(newInk) && !worksFace.Held
                && worksFace.Stroke is PaintedPatch { Texture: { } swash } && swash.ResourcePath.GetFile() == "underline.png";
            WearNew(works, false);
            bool plain = !worksFace.IsNew && worksFace.WordColour.IsEqualApprox(plainInk);
            WearNew(works, wasNew);
            UiLook.Tint(works, UiLook.Held);
            bool inHand = worksFace.Held && worksFace.WordColour.IsEqualApprox(lapisInk);
            RelightTheStrip();
            if (!lit || !plain || !inHand)
            {
                faults.Add($"Works marked new reads in the rubric {lit}, unmarked in ink {plain}, its building in hand held {inHand}");
            }
        }

        return $"{inks}; worn: {buttons.Count} buttons and 2 rules on the paper, each flyout's button held while open and its flyout on the tray at {Size.X:F0} and {JoesWidth:F0}, new in the rubric, the hand's held; the tray {trayShare:P0} of Joe's window";
    }
}
