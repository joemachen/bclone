using Godot;

namespace Kith.Game;

/// <remarks>The probe's <c>oak look:</c> line (<c>alternate-ui.md §3</c>, §7 step 1, A577).</remarks>
public partial class Main
{
    /// <summary>
    /// ⭐ <c>oak look:</c> — Joe's look, the only one since A628: every painted part loads at its master size with mipmaps; the window
    /// wears it, and its roles answer from them; each seam dresses its control; the words read on the paper at every frame's inner
    /// edge, and the cream on the head band; the look's file gives back the heights written in it, from a file that still names the
    /// parchment too, and none from a missing or broken one; and the Dev bar has no look to switch.
    /// </summary>
    private string TheOakLookIsWorn()
    {
        var faults = new List<string>();

        // ---- the parts, at their masters ----
        foreach ((string part, int w, int h) in OakLook.Parts)
        {
            string path = $"res://textures/ui/oak/{part}.png";
            Texture2D? texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            if (texture is null)
            {
                faults.Add($"{part}.png does not load");
            }
            else if (texture.GetWidth() != w || texture.GetHeight() != h)
            {
                faults.Add($"{part}.png is {texture.GetWidth()}x{texture.GetHeight()}, not its master {w}x{h}");
            }
            else if (texture.GetImage() is not { } image || !image.HasMipmaps())
            {
                faults.Add($"{part}.png has no mipmaps");
            }
        }

        // ---- the window wears it, and the look's roles are its parts ----
        static string FileOf(StyleBox? box) => (box as PaintedPatch)?.Texture?.ResourcePath.GetFile() ?? "nothing";
        Theme oak = OakLook.Build();
        string t = UiLook.Type;
        Theme? worn = GetTree().Root.Theme;
        string rootWears = worn is null ? "no theme" : FileOf(worn.GetStylebox("panel", "PanelContainer"));
        if (rootWears != "window_plain.png" || FileOf(UiLook.Panel()) != "window_plain.png")
        {
            faults.Add($"the game's window wears {rootWears} and the look answers {FileOf(UiLook.Panel())}, not the walnut frame");
        }

        foreach ((string role, string want) in new[]
        {
            ("panel", "window_plain.png"), ("card", "card.png"), ("card_selected", "card_selected.png"), ("header_band", "header_band.png"), ("panel_no_head", "window_plain.png"),
        })
        {
            string o = oak.HasStylebox(role, t) ? FileOf(oak.GetStylebox(role, t)) : "nothing";
            if (o != want)
            {
                faults.Add($"{role} is {o} (want {want})");
            }
        }

        if (FileOf(oak.GetStylebox("normal", "Button")) != "plaque.png" || FileOf(oak.GetStylebox("grabber", "VScrollBar")) != "grabber.png")
        {
            faults.Add("a button or the grabber is not the plaque and the walnut");
        }

        // ---- the seams, each dressing its control ----
        (bool Tab, bool Square, bool Chip, bool Mark, bool Head) Seams()
        {
            var tab = new Button { Flat = true };
            var square = new Button { Flat = true };
            var chip = new CheckBox { Flat = true };
            var mark = new Label { Text = "⚠" };
            var head = new HBoxContainer();
            var grip = new Button { Flat = true };
            var title = new Button { Flat = true };
            var close = new Button { Flat = true };
            UiLook.Tab(tab);
            UiLook.Square(square);
            UiLook.Chip(chip, Inks.RubricInk);
            UiLook.WarningMark(mark);
            UiLook.WindowHead(head, grip, title, close);
            (bool, bool, bool, bool, bool) dressed = (
                !tab.Flat && tab.ThemeTypeVariation == OakLook.TabVariation,
                !square.Flat && square.ThemeTypeVariation == OakLook.SquareVariation,
                !chip.Flat && chip.ThemeTypeVariation == OakLook.ChipVariation && chip.HasThemeStyleboxOverride("pressed"),
                mark.HasThemeColorOverride("font_color") && mark.GetThemeColor("font_color").A == 0f,
                UiLook.TintOf(title).IsEqualApprox(OakLook.Cream) && close.ThemeTypeVariation == OakLook.SquareVariation);
            foreach (Node node in new Node[] { tab, square, chip, mark, head, grip, title, close })
            {
                node.Free();
            }

            return dressed;
        }

        var seams = Seams();
        if (seams != (true, true, true, true, true))
        {
            faults.Add($"a seam left its control as it was (tab, square, chip, badge, head: {seams})");
        }

        // ---- the words on the paper at every frame's inner edge, and the cream on the band (Non-Negotiable §1.1) ----
        float headTall = _titled.Max(w => (w.Header?.GetParent() as Control)?.GetCombinedMinimumSize().Y ?? 0f);
        double worst = double.MaxValue;
        string worstWhere = string.Empty;
        foreach (string box in new[] { "panel", "panel_no_head", "pause_sheet", "card", "card_selected" })
        {
            if (oak.GetStylebox(box, t) is not PaintedPatch patch || OakPixels(patch.Texture) is not { } image)
            {
                faults.Add($"no painted {box} to read");
                continue;
            }

            int w = image.GetWidth();
            int h = image.GetHeight();
            float s = 1f / patch.Scale;
            int l = (int)(patch.ContentMarginLeft * s);
            int top = (int)(patch.ContentMarginTop * s);
            int r = w - 1 - (int)(patch.ContentMarginRight * s);
            int b = h - 1 - (int)(patch.ContentMarginBottom * s);
            var spots = new List<(int X, int Y)> { (l, h / 3), (l, h / 2), (l, 2 * h / 3), (r, h / 3), (r, h / 2), (r, 2 * h / 3), (w / 2, b), (2 * w / 3, b) };
            // a window's top is its head band, read below: its words begin a head's height down
            int first = box == "panel" ? (int)((patch.ContentMarginTop + headTall) * s) : top;
            spots.AddRange(new[] { (l, first), (w / 3, first), (w / 2, first), (r, first) });

            foreach ((int x, int y) in spots)
            {
                Color paper = image.GetPixel(Mathf.Clamp(x, 0, w - 1), Mathf.Clamp(y, 0, h - 1)) with { A = 1f };
                foreach ((string role, Color colour) in Inks.Words)
                {
                    double ratio = OakRatio(colour, paper);
                    if (ratio < worst)
                    {
                        worst = ratio;
                        worstWhere = $"{role} at the {box}'s inner edge ({x}, {y})";
                    }
                }
            }
        }

        if (worst < 4.5)
        {
            faults.Add($"{worstWhere} reads at {worst:F2}:1 on the paper");
        }

        double bandWorst = double.MaxValue;
        if (oak.GetStylebox("header_band", t) is PaintedPatch bandPatch && OakPixels(bandPatch.Texture) is { } band)
        {
            for (int x = 24; x < band.GetWidth() - 24; x += 16)
            {
                for (int y = 8; y < 52; y += 8)
                {
                    bandWorst = System.Math.Min(bandWorst, OakRatio(OakLook.Cream, band.GetPixel(x, y) with { A = 1f }));
                }
            }
        }

        if (bandWorst < 4.5)
        {
            faults.Add($"the cream title reads at {bandWorst:F2}:1 on the head band");
        }

        // ---- a text box's hint on its field: read, and never taken for a typed word (A606, A612); the ✕ that clears it
        // read too, at rest and held — as it is drawn, its icon's own strongest pixel in the look's colour; and selected words on the
        // selection's own tan (A614) ----
        double hintReads = 0, typedReads = 0, crossReads = 0, crossHeld = 0, selectedReads = 0;
        Theme godots = ThemeDB.GetDefaultTheme();
        Color Of(string name) => (oak.HasColor(name, "LineEdit") ? oak : godots).GetColor(name, "LineEdit");
        Texture2D cross = (oak.HasIcon("clear", "LineEdit") ? oak : godots).GetIcon("clear", "LineEdit");
        if (oak.GetStylebox("normal", "LineEdit") is not PaintedPatch boxPatch || OakPixels(boxPatch.Texture) is not { } boxed || OakPixels(cross) is not { } drawn)
        {
            faults.Add("a text box has no field, or no ✕, to measure");
        }
        else
        {
            Color field = boxed.GetPixel(boxed.GetWidth() / 2, boxed.GetHeight() / 2) with { A = 1f };
            Color strongest = Enumerable.Range(0, drawn.GetWidth() * drawn.GetHeight()).Select(i => drawn.GetPixel(i % drawn.GetWidth(), i / drawn.GetWidth())).MaxBy(p => p.A);
            double Reads(Color ink) => OakRatio(field.Blend(ink), field);
            hintReads = Reads(Of("font_placeholder_color"));
            typedReads = Reads(Of("font_color"));
            crossReads = Reads(strongest * Of("clear_button_color"));
            crossHeld = Reads(strongest * Of("clear_button_color_pressed"));
            if (hintReads < 4.5 || typedReads < 2 * hintReads)
            {
                faults.Add($"a text box's hint reads at {hintReads:F2}:1 (want 4.5), a typed word at {typedReads:F2}:1 (want twice the hint's)");
            }

            if (crossReads < 4 || crossHeld < 4)
            {
                faults.Add($"a text box's ✕ reads at {crossReads:F2}:1, held at {crossHeld:F2}:1 (want 4)");
            }

            Color tan = field.Blend(Of("selection_color"));
            selectedReads = OakRatio(tan.Blend(Of("font_selected_color")), tan);
            double marked = OakRatio(tan, field);
            if (selectedReads < 7 || marked < 1.2)
            {
                faults.Add($"a text box's selected words read at {selectedReads:F2}:1 on the selection (want 7), the selection at {marked:F2}:1 on the field (want 1.2)");
            }
        }

        // ---- the seven windows that stood in a card's frame until A628: the walnut frame, the dark head, the oak's tabs and squares ----
        string framed = TheSevenWindowsAreFramed(faults);

        // ---- the look's file: the heights written, each kept when the other is; a file an older game left, naming the parchment, gives its
        // heights and keeps its line; a missing file and a broken one give none, and a broken one can be written (a scratch file, never Joe's) ----
        const string scratch = "user://probe-look.cfg";
        string Heights() => $"{LookLoader.ReadPeopleHeight(scratch)?.ToString() ?? "none"}/{LookLoader.ReadHeight(scratch, "log_height")?.ToString() ?? "none"}";
        void Drop() => DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(scratch));
        Drop();
        string missing = Heights();
        string wrote = LookLoader.WritePeopleHeight(scratch, 432) && LookLoader.WriteHeight(scratch, "log_height", 260) ? Heights() : "unwritten";
        Drop();
        System.IO.File.WriteAllText(ProjectSettings.GlobalizePath(scratch), "[look]\n\nworn=\"parchment\"\n\n[oak]\n\npeople_height=410\nlog_height=250\n");
        string older = Heights();
        LookLoader.WriteHeight(scratch, "log_height", 270);
        var after = new ConfigFile();
        after.Load(scratch);
        string olderWritten = $"{Heights()}, {after.GetValue("look", "worn", "nothing").AsString()}";
        Drop();
        System.IO.File.WriteAllBytes(ProjectSettings.GlobalizePath(scratch), new byte[] { 0x5b, 0x00, 0xff, 0x3d, 0x22, 0x0a });
        string broken = Heights();
        string mended = LookLoader.WritePeopleHeight(scratch, 432) ? Heights() : "unwritten";
        Drop();
        string file = $"missing {missing}, written {wrote}, an older game's {older} and written after {olderWritten}, broken {broken} and then {mended}";
        if (file != "missing none/none, written 432/260, an older game's 410/250 and written after 410/270, parchment, broken none/none and then 432/none")
        {
            faults.Add($"the look's file gave People's and the log's heights: {file}");
        }

        // ---- one look, no switch: the Dev bar (a debug build's) has no plaque naming one ----
        var plaques = _devBar?.FindChildren("*", nameof(Button), true, false).OfType<Button>().Select(b => b.Text).ToList();
        if (plaques is null ? OS.IsDebugBuild() : plaques.Count == 0 || plaques.Any(p => p is "Parchment" or "Oak"))
        {
            faults.Add($"the Dev bar's buttons are {(plaques is null ? "missing" : string.Join(" · ", plaques))}: none may name a look");
        }

        // ---- step 2: the top boards and the year's dial (rows 7–8) ----
        string boards = TheOakBoardsStand(oak, faults);

        // ---- the oak's next pass: People and Professions one window with tabs (A581) ----
        string tabs = TheOakTabsStand(faults);

        // ---- step 3: the build bar's tray and tiles (row 10, A583) ----
        string tray = TheOakTrayStands(oak, faults);

        // ---- step 4: the alerts and the log's lines (rows 12–13, A585) ----
        string alerts = TheOakAlertStands(oak, faults);
        string faces = TheRosterFacesStand(faults);
        string six = TheOakPassSixStands(faults);
        string heights = TheListsSize(faults);
        string seven = TheOakPassSevenStands(faults);
        string eight = TheOakPassEightStands(oak, faults);
        string nine = TheOakPassNineStands(oak, faults);
        string small = TheSmallPartsArePainted(oak, faults);

        return faults.Count == 0
            ? $"[widths] oak look: ✅ {framed}; {boards}; {tabs}; {tray}; {alerts}; {faces}; {six}; {heights}; {seven}; {eight}; {nine}; {small}; {OakLook.Parts.Length} painted parts at their masters, mipmapped; the game's window wears it, "
              + $"the window, card, band, plaque and grabber its parts; the five seams dress their controls; the words read at {worst:F2}:1 at the paper's edges, the cream at "
              + $"{bandWorst:F2}:1 on the band, a text box's hint at {hintReads:F2}:1, its typed word at {typedReads:F2}:1, its ✕ at {crossReads:F2}:1 and held at {crossHeld:F2}:1, its selected words at {selectedReads:F2}:1; "
              + $"the heights' file: {file}; the Dev bar names no look"
            : $"[widths] oak look: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// The seven windows Joe's table names (<c>alternate-ui.md §2</c> rows 1–4): each in the walnut frame, its title cream on the dark
    /// band, its ✕ and its head's small buttons dark squares, its tabs the oak's.
    /// </summary>
    private string TheSevenWindowsAreFramed(List<string> faults)
    {
        ChronicleWindow chronicle = EnsureTheChronicle();
        PostWindow post = EnsureThePostsWindow();
        (string Name, PanelContainer Panel, int Tabs)[] windows =
        {
            ("the Chronicle", chronicle.Panel, 3), ("the records", EnsureTheRecordsWindow().Panel, 5), ("a person's page", EnsureThePersonPage().Panel, 0),
            ("the trading post", post.Panel, 4), ("the region", EnsureTheRegionWindow().Panel, 0), ("the carter", EnsureTheCartersWindow().Panel, 0),
            ("the minstrel", EnsureTheMinstrelsWindow().Panel, 0),
        };
        foreach ((string name, PanelContainer panel, int tabs) in windows)
        {
            string frame = (panel.GetThemeStylebox("panel") as PaintedPatch)?.Texture?.ResourcePath.GetFile() ?? "nothing";
            Button close = panel.FindChildren("*", nameof(Button), true, false).OfType<Button>().First(b => b.Text == "✕");
            var head = (Control)close.GetParent();
            var marks = head.GetChildren().OfType<Button>().Where(b => b.Text.Length == 1).ToList();
            int creams = head.GetChildren().OfType<Label>().Count(l => UiLook.TintOf(l).IsEqualApprox(OakLook.Cream));
            int tabbed = panel.FindChildren("*", nameof(Button), true, false).OfType<Button>().Count(b => b.ThemeTypeVariation == OakLook.TabVariation);
            string? unsquare = marks.Find(b => b.ThemeTypeVariation != OakLook.SquareVariation)?.Text;
            if (frame != "window_plain.png" || creams == 0 || unsquare is not null || tabbed != tabs)
            {
                faults.Add($"{name}: framed {frame}, {creams} cream words on its band, {(unsquare is null ? "every mark a square" : $"{unsquare} no square")}, {tabbed} of {tabs} tabs the oak's");
            }
        }

        return $"{windows.Length} windows in the walnut frame, not a card's";
    }

    /// <summary>A colour's relative luminance (WCAG).</summary>
    private static double OakLuminance(Color c)
    {
        static double Linear(double v) => v <= 0.03928 ? v / 12.92 : System.Math.Pow((v + 0.055) / 1.055, 2.4);
        return (0.2126 * Linear(c.R)) + (0.7152 * Linear(c.G)) + (0.0722 * Linear(c.B));
    }

    /// <summary>The contrast of two colours, as WCAG reckons it.</summary>
    private static double OakRatio(Color a, Color b) =>
        (System.Math.Max(OakLuminance(a), OakLuminance(b)) + 0.05) / (System.Math.Min(OakLuminance(a), OakLuminance(b)) + 0.05);

    /// <summary>A painted part's pixels, decompressed to read.</summary>
    private static Image? OakPixels(Texture2D? texture)
    {
        if (texture?.GetImage() is not { } image)
        {
            return null;
        }

        if (image.IsCompressed())
        {
            image.Decompress();
        }

        return image;
    }
}
