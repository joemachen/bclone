using Godot;

namespace Kith.Game;

/// <remarks>The probe's <c>oak look:</c> line (<c>alternate-ui.md §3</c>, §7 step 1, A577).</remarks>
public partial class Main
{
    /// <summary>
    /// ⭐ <c>oak look:</c> — Joe's second look, its step 1 (the theme and the switch): every painted part loads at its master
    /// size with mipmaps; the oak theme answers the roles from them, and the parchment's answers are its own (the probe wears
    /// the parchment, whatever the file says); each seam dresses its control in the oak and leaves it as it was in the
    /// parchment; the words read on the oak's paper at every frame's inner edge, and the cream on the head band; the look's
    /// file reads back what was written, and parchment when it is missing or names no look; the Dev bar holds the two plaques,
    /// the worn one held.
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

        // ---- the probe wears the parchment, and the parchment's answers are its own ----
        if (LookLoader.Worn != LookLoader.Parchment || UiLook.IsOak)
        {
            faults.Add($"the probe wears {LookLoader.Worn} (oak {UiLook.IsOak}), not the parchment");
        }

        static string FileOf(StyleBox? box) => (box as PaintedPatch)?.Texture?.ResourcePath.GetFile() ?? "nothing";
        Theme parchment = ParchmentLook.Build();
        Theme oak = OakLook.Build();
        string t = UiLook.Type;
        foreach ((string role, string inParchment, string inOak) in new[]
        {
            ("panel", "sheet.png", "window_plain.png"), ("card", "sheet.png", "card.png"), ("card_selected", "sheet-selected.png", "card_selected.png"),
            ("header_band", "nothing", "header_band.png"), ("strip", "band.png", "band.png"),
        })
        {
            string p = parchment.HasStylebox(role, t) ? FileOf(parchment.GetStylebox(role, t)) : "nothing";
            string o = oak.HasStylebox(role, t) ? FileOf(oak.GetStylebox(role, t)) : "nothing";
            if (p != inParchment || o != inOak)
            {
                faults.Add($"{role} is {p} in the parchment and {o} in the oak (want {inParchment}, {inOak})");
            }
        }

        if (FileOf(oak.GetStylebox("normal", "Button")) != "plaque.png" || FileOf(oak.GetStylebox("grabber", "VScrollBar")) != "grabber.png"
            || parchment.GetStylebox("normal", "Button") is not StyleBoxEmpty || FileOf(parchment.GetStylebox("grabber", "VScrollBar")) != "scroll-grabber.png")
        {
            faults.Add("a button or the grabber is not the plaque and the walnut in the oak, the parchment's own in the parchment");
        }

        // ---- the seams: dressed in the oak, as they were in the parchment ----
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
            UiLook.Chip(chip, ParchmentLook.RubricInk);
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

        var inParchmentSeams = Seams();
        if (inParchmentSeams != (false, false, false, false, false))
        {
            faults.Add($"in the parchment a seam dressed its control (tab, square, chip, badge, head: {inParchmentSeams})");
        }

        UiLook.Use(oak);
        try
        {
            var inOakSeams = Seams();
            if (inOakSeams != (true, true, true, true, true) || !UiLook.IsOak)
            {
                faults.Add($"in the oak a seam left its control as it was (tab, square, chip, badge, head: {inOakSeams}; oak {UiLook.IsOak})");
            }
        }
        finally
        {
            UiLook.PutBack();
        }

        // ---- the words on the oak's paper at every frame's inner edge, and the cream on the band (Non-Negotiable §1.1) ----
        double worst = double.MaxValue;
        string worstWhere = string.Empty;
        foreach (string box in new[] { "panel", "card", "card_selected" })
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
            if (box != "panel")
            {
                spots.AddRange(new[] { (w / 3, top), (w / 2, top) }); // a window's top is its head band, read below
            }

            foreach ((int x, int y) in spots)
            {
                Color paper = image.GetPixel(Mathf.Clamp(x, 0, w - 1), Mathf.Clamp(y, 0, h - 1)) with { A = 1f };
                foreach ((string role, Color colour) in ParchmentLook.Words)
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
            faults.Add($"{worstWhere} reads at {worst:F2}:1 on the oak's paper");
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

        // ---- a text box's hint on its field, in both looks: read, and never taken for a typed word (A606, A612); the ✕ that clears it
        // read too, at rest and held — as it is drawn, its icon's own strongest pixel in the look's colour; and selected words on the
        // selection's own tan (A614) ----
        double hintReads = double.MaxValue, typedReads = double.MaxValue, crossReads = double.MaxValue, crossHeld = double.MaxValue, selectedReads = double.MaxValue;
        Theme godots = ThemeDB.GetDefaultTheme();
        foreach ((string look, Theme worn) in new[] { ("parchment", parchment), ("oak", oak) })
        {
            Color Of(string name) => (worn.HasColor(name, "LineEdit") ? worn : godots).GetColor(name, "LineEdit");
            Texture2D cross = (worn.HasIcon("clear", "LineEdit") ? worn : godots).GetIcon("clear", "LineEdit");
            if (worn.GetStylebox("normal", "LineEdit") is not StyleBoxFlat field || OakPixels(cross) is not { } drawn)
            {
                faults.Add($"the {look}'s text box has no field, or no ✕, to measure");
                continue;
            }

            Color strongest = Enumerable.Range(0, drawn.GetWidth() * drawn.GetHeight()).Select(i => drawn.GetPixel(i % drawn.GetWidth(), i / drawn.GetWidth())).MaxBy(p => p.A);
            double Reads(Color ink) => OakRatio(field.BgColor.Blend(ink), field.BgColor);
            double hint = Reads(Of("font_placeholder_color")), typed = Reads(Of("font_color"));
            double atRest = Reads(strongest * Of("clear_button_color")), held = Reads(strongest * Of("clear_button_color_pressed"));
            if (hint < 4.5 || typed < 2 * hint)
            {
                faults.Add($"the {look}'s text box: its hint reads at {hint:F2}:1 (want 4.5), a typed word at {typed:F2}:1 (want twice the hint's)");
            }

            if (atRest < 4 || held < 4)
            {
                faults.Add($"the {look}'s text box: its ✕ reads at {atRest:F2}:1, held at {held:F2}:1 (want 4)");
            }

            Color tan = field.BgColor.Blend(Of("selection_color"));
            double selected = OakRatio(tan.Blend(Of("font_selected_color")), tan), marked = OakRatio(tan, field.BgColor);
            if (selected < 7 || marked < 1.2)
            {
                faults.Add($"the {look}'s text box: selected words read at {selected:F2}:1 on the selection (want 7), the selection at {marked:F2}:1 on the field (want 1.2)");
            }

            selectedReads = System.Math.Min(selectedReads, selected);
            hintReads = System.Math.Min(hintReads, hint);
            typedReads = System.Math.Min(typedReads, typed);
            crossReads = System.Math.Min(crossReads, atRest);
            crossHeld = System.Math.Min(crossHeld, held);
        }

        // ---- the look's file: written and read back; missing or naming no look, parchment (a scratch file, never Joe's) ----
        const string scratch = "user://probe-look.cfg";
        string wroteOak = LookLoader.Write(scratch, LookLoader.Oak) ? LookLoader.Read(scratch) : "unwritten";
        // the oak's People height beside the look (A591): written, kept when the look is written after it, read back
        int? tallBack = LookLoader.WritePeopleHeight(scratch, 432) ? LookLoader.ReadPeopleHeight(scratch) : null;
        // and a window's own (A596): written beside the People height, each kept when the other and the look are written
        int? logBack = LookLoader.WriteHeight(scratch, "log_height", 260) ? LookLoader.ReadHeight(scratch, "log_height") : null;
        string wroteParchment = LookLoader.Write(scratch, LookLoader.Parchment) ? LookLoader.Read(scratch) : "unwritten";
        int? tallKept = LookLoader.ReadPeopleHeight(scratch);
        int? logKept = LookLoader.ReadHeight(scratch, "log_height");
        var stranger = new ConfigFile();
        stranger.SetValue("look", "worn", "slate");
        stranger.Save(scratch);
        string strange = LookLoader.Read(scratch);
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(scratch));
        string missing = LookLoader.Read(scratch);
        int? tallMissing = LookLoader.ReadPeopleHeight(scratch);
        if (tallBack != 432 || tallKept != 432 || tallMissing is not null)
        {
            faults.Add($"the People height read back as {tallBack}, after the look was written as {tallKept}, from a missing file as {tallMissing}");
        }

        if (logBack != 260 || logKept != 260)
        {
            faults.Add($"the log's height read back as {logBack}, after the look was written as {logKept}");
        }

        if ((wroteOak, wroteParchment, strange, missing) != (LookLoader.Oak, LookLoader.Parchment, LookLoader.Parchment, LookLoader.Parchment))
        {
            faults.Add($"the file read back oak as {wroteOak}, parchment as {wroteParchment}, a stranger as {strange}, a missing file as {missing}");
        }

        // ---- the switch: two plaques on the Dev bar, the worn one held (a release build has no Dev bar, and no switch) ----
        string plaques = string.Join(" · ", _lookPlaques.Select(p => $"{p.Plaque.Text}{(p.Plaque.ButtonPressed ? " (held)" : string.Empty)}"));
        bool switchStands = !OS.IsDebugBuild()
            || (_lookPlaques.Count == 2 && _devBar is { } bar && _lookPlaques.TrueForAll(p => bar.IsAncestorOf(p.Plaque))
                && _lookPlaques.Count(p => p.Plaque.ButtonPressed) == 1 && _lookPlaques.First(p => p.Plaque.ButtonPressed).Look == LookLoader.Worn);
        if (!switchStands)
        {
            faults.Add($"the Dev bar's switch is {(plaques.Length == 0 ? "missing" : plaques)}");
        }

        // ---- step 2: the top boards and the year's dial (rows 7–8) ----
        string boards = TheOakBoardsStand(parchment, oak, faults);

        // ---- the oak's next pass: People and Professions one window with tabs (A581) ----
        string tabs = TheOakTabsStand(faults);

        // ---- step 3: the build bar's tray and tiles (row 10, A583) ----
        string tray = TheOakTrayStands(parchment, oak, faults);

        // ---- step 4: the alerts and the log's lines (rows 12–13, A585) ----
        string alerts = TheOakAlertStands(parchment, oak, faults);
        string faces = TheRosterFacesStand(faults);
        string six = TheOakPassSixStands(faults);
        string heights = TheListsSize(faults);
        string seven = TheOakPassSevenStands(faults);
        string eight = TheOakPassEightStands(oak, faults);
        string nine = TheOakPassNineStands(parchment, oak, faults);

        return faults.Count == 0
            ? $"[widths] oak look: ✅ {boards}; {tabs}; {tray}; {alerts}; {faces}; {six}; {heights}; {seven}; {eight}; {nine}; {OakLook.Parts.Length} painted parts at their masters, mipmapped; the probe wears the parchment and its "
              + $"answers are its own; the oak's window, card, band, plaque and grabber are its parts; the five seams dress their controls in "
              + $"the oak and leave them in the parchment; the words read at {worst:F2}:1 at the oak's paper edges, the cream at "
              + $"{bandWorst:F2}:1 on the band, a text box's hint in both looks at {hintReads:F2}:1, its typed word at {typedReads:F2}:1, its ✕ at {crossReads:F2}:1 and held at {crossHeld:F2}:1, its selected words at {selectedReads:F2}:1; the file reads back oak and parchment, a stranger or no file as parchment; Dev: {plaques}"
            : $"[widths] oak look: ⛔ {string.Join("; ", faults)}{(UiLook.IsOak ? $" — worn in the oak for a capture: {boards}; {tabs}; {tray}; {alerts}; {faces}; {six}; {heights}; {seven}; {eight}; {nine}" : string.Empty)}";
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
