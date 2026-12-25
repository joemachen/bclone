using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ Joe's oak look (<c>alternate-ui.md</c>, A573–A577; his words of 2026-12-20: <i>"i also want to queue up an alternate UI,
/// based on the attached inspiration … i want to be able to switch between them, maybe in the dev control panel?"</i>) — the
/// same parchment, ink and faces as <see cref="ParchmentLook"/>, dressed in walnut: a framed window with bronze caps and a dark
/// head band, a slimmer frame for a card, plaques for buttons, tabs, dark squares, a wax badge, tinted chips, a walnut
/// scrollbar grabber. Worn by <see cref="LookLoader"/> when <c>user://look.cfg</c> says so; switched in the Dev panel.
/// </summary>
/// <remarks>
/// <para>
/// <b>The build's step 1</b> (<c>alternate-ui.md §7</c>): rows 1–6, 9, 11 and 14 of §2. The top boards and dial, the build
/// bar's tiles, the alert and the portraits are steps 2–5; until they are built, those keep the parchment's dress here. ⭐ Built:
/// the top boards and dial (step 2, A579; the next pass, A581), the build bar's tray and tiles (step 3, A583).
/// </para>
/// <para>
/// ⭐ <b>Every part is painted</b> (A561): <c>D:\Projects\brushes\altui\altui.jsx</c> in Photoshop, its 2 × masters copied to
/// <c>textures/ui/oak/</c>. The nine-slice margins are <c>mock.py</c>'s kinds, in master pixels; the scale is the mock's
/// 0.74 screen px a master px on Joe's 2560 × 1440 at the dial's 100 % (1.35 screen px a logical px): <b>0.55</b>.
/// </para>
/// <para>
/// ⚠️ The words are the parchment's inks on the same paper (A113–A117's contrast holds, <c>ui-art.md §1</c>): only the
/// head band and the dark squares carry words on wood, in cream.
/// </para>
/// </remarks>
internal static class OakLook
{
    private const string Oak = "res://textures/ui/oak/";

    /// <summary>Logical px a master px for the frames — the mock's 0.74 on Joe's screen, over its 1.35 a logical px.</summary>
    internal const float FrameScale = 0.55f;

    /// <summary>The cream the words on the wood are set in (the mock's), and the paler cream of the grip.</summary>
    internal static readonly Color Cream = new("#f4e7cc");

    internal static readonly Color CreamDim = new("#d9c49c");

    /// <summary>
    /// The window frame's room, logical px: its wood is 18 master px (≈ 10), its rim's shadow on the paper painted light enough that
    /// every ink reads 4.5 : 1 from there in (the probe's <c>oak look:</c>) — within the parchment window's own room (15, 15, 20, 18),
    /// so no window is narrower inside or the tech tree short of room. Its top is the head row's, on the band.
    /// </summary>
    internal static readonly Vector4 WindowRoom = new(16, 14, 18, 18);

    /// <summary>A card's room: the bead of a selected card is 25–30 master px in (≈ 14–17; 29–34 at its foot, over the shadow), so the words sit clear of it and of the rim shadow (4.5 : 1, the probe).</summary>
    internal static readonly Vector4 CardRoom = new(18, 18, 18, 19);

    /// <summary>The pause screen's room inside its frame, logical px (A596): the window's room and ten more, the parchment sheet's 24 or so.</summary>
    internal static readonly Vector4 PauseRoom = new(26, 24, 28, 26);

    /// <summary>A window title under the pointer on the dark band (A596): the lapis lit to read there, as the held word on the wood was (A583).</summary>
    internal static readonly Color LapisOnBand = new("#b9c8ee");

    /// <summary>The wood of a window's frame, master px (<c>altui.jsx</c>'s <c>window_plain</c>: 6 of shadow, 18 of wood).</summary>
    internal const float WindowWood = 24f;

    /// <summary>The sizes the probe holds every part to (master px) — a part repainted at another size is a fault, not a stretch.</summary>
    internal static readonly (string Part, int Width, int Height)[] Parts =
    {
        ("window_plain", 720, 840), ("header_band", 672, 64), ("card", 720, 840), ("card_selected", 720, 840),
        ("plaque", 420, 96), ("plaque_hover", 420, 96), ("plaque_held", 420, 96), ("tab", 280, 80), ("tab_held", 280, 80),
        ("square", 88, 88), ("square_held", 88, 88), ("badge", 60, 60), ("chip", 170, 58), ("chip_off", 170, 58),
        ("grabber", 24, 96), ("grabber_hover", 24, 96), ("grabber_held", 24, 96),
        ("board", 1400, 180), ("sign_body", 800, 212), ("sign_crest", 260, 72), ("sign_ribbon", 560, 110),
        ("dial", 256, 256), ("dial_pointer", 256, 256),
        ("tray", 1400, 200), ("paper_rule", 20, 140), ("paper_held", 120, 150), ("bar_ribbon", 36, 60), ("crest", 260, 72),
        ("alert", 720, 840), ("seal_tidings", 180, 180), ("seal_warning", 180, 180), ("seal_misfortune", 180, 180),
        ("initial", 128, 128), ("divider", 640, 40), ("picture_frame", 480, 240), ("log_rule", 24, 256), ("log_bead", 32, 32),
    };

    /// <summary>A painted part of the oak look.</summary>
    internal static Texture2D Part(string name) => GD.Load<Texture2D>(Oak + name + ".png");

    /// <summary>The theme: the parchment's, with the oak's parts in place of its chrome.</summary>
    internal static Theme Build()
    {
        Theme theme = ParchmentLook.Build();
        string t = UiLook.Type;
        theme.SetConstant("oak", t, 1);

        // ---- row 1, a window: the walnut frame and its bronze caps, the paper running to its top (mock.py WINDOW) ----
        PaintedPatch window = PaintedPatch.Make(Part("window_plain"), FrameScale, new Vector4(78, 78, 80, 82), WindowRoom);
        window.Lengthens = true; // dragged taller, its paper lengthened, never stretched (pass 8, A598)
        theme.SetStylebox("panel", t, window);
        theme.SetStylebox("panel", "PanelContainer", window);
        theme.SetStylebox("panel", "Panel", window);

        // ---- row 3, a window's head: the dark band, met by the frame's wood at its top and sides (UiLook.WindowHead) ----
        PaintedPatch band = PaintedPatch.Make(Part("header_band"), FrameScale, new Vector4(24, 0, 24, 8), Vector4.Zero);
        float wood = WindowWood * FrameScale;
        band.Outset = new Vector4(WindowRoom.X - wood, WindowRoom.Y - wood, WindowRoom.Z - wood, 2);
        theme.SetStylebox("header_band", t, band);
        theme.SetColor("head_text", t, Cream);
        theme.SetColor("head_ghost", t, CreamDim);
        // ⭐ pass 7 (A596), Joe: "when mousing over minimzed window titles, they turn dark, too dark to read. please use a different in-game
        // theme color (blue?)" — the title under the pointer in the lapis lit for the dark band (the held word's on the wood, A583)
        theme.SetColor("head_hover", t, LapisOnBand);

        // ⭐ pass 7 (A596), Joe: "the pause menu needs the oak borders" — its sheet a window's walnut frame, its words as far in as the
        // parchment's sheet kept them
        PaintedPatch pause = PaintedPatch.Make(Part("window_plain"), FrameScale, new Vector4(78, 78, 80, 82), PauseRoom);
        pause.Lengthens = true;
        theme.SetStylebox("pause_sheet", t, pause);

        // ---- row 2, a card: the slimmer frame (12 master px, ≈ 7); selected, a lapis bead inside its lip (hud.md §10) ----
        theme.SetStylebox("card", t, PaintedPatch.Make(Part("card"), FrameScale, new Vector4(60, 60, 62, 64), CardRoom));
        theme.SetStylebox("card_selected", t, PaintedPatch.Make(Part("card_selected"), FrameScale, new Vector4(60, 60, 62, 64), CardRoom));

        Buttons(theme);
        Tabs(theme);
        Squares(theme);
        Steppers(theme);
        Marks(theme);
        Chips(theme);
        TopBoards(theme);
        BuildBar(theme);
        Alerts(theme);

        // ---- row 14: the scrollbar's grabber in walnut; its groove, and every other control, the parchment's ----
        foreach ((string state, string file) in new[] { ("grabber", "grabber"), ("grabber_highlight", "grabber_hover"), ("grabber_pressed", "grabber_held") })
        {
            theme.SetStylebox(state, "VScrollBar", PaintedPatch.Make(Part(file), 0.25f, new Vector4(0, 12, 0, 12), new Vector4(3, 3, 3, 3)));
        }

        return theme;
    }

    /// <summary>
    /// Rows 7–8, the build's step 2: the strip as four boards, each capped in bronze — the name's signboard and its date's plate,
    /// the dial and the speeds (on dark wood until A596, on paper since), the goods, the people — and the year's dial. ⭐ The oak's next pass (A581): the date on a
    /// ribbon tucked into the sign (its plate gone), the dial a medallion in a bronze ring. <c>top_boards</c> is the layout's one
    /// switch (<c>alternate-ui.md §3.4</c>), read where the strip is built; the parchment has none, so its strip is today's.
    /// </summary>
    private static void TopBoards(Theme theme)
    {
        string t = UiLook.Type;
        theme.SetConstant("top_boards", t, 1);

        // mock.py's BOARD: margins 62, 62, 65, 67 of its 1400 × 180
        theme.SetStylebox("board", t, PaintedPatch.Make(Part("board"), OakBoards.BoardScale, new Vector4(62, 62, 65, 67), OakBoards.BoardRoom));

        // the sign's body (A593, altui.jsx's banner_board): its points and their openwork fixed (230 master px each), its plain middle
        // stretched to the name's length
        theme.SetStylebox("sign_body", t, PaintedPatch.Make(Part("sign_body"), OakBoards.SignScale, new Vector4(230, 60, 230, 60), Vector4.Zero));
        // the date's ribbon (banner_ribbon): its tails and the band's ends fixed (130 master px each), its band stretched to the date;
        // never taller than painted
        theme.SetStylebox("sign_ribbon", t, PaintedPatch.Make(Part("sign_ribbon"), OakBoards.RibbonScale, new Vector4(130, 40, 130, 40), RibbonRoom));
        theme.SetIcon("sign_crest", t, Part("sign_crest"));
        theme.SetIcon("dial", t, Part("dial"));
        theme.SetIcon("dial_pointer", t, Part("dial_pointer"));
        theme.SetColor("sign_text", t, Gilt);
        theme.SetColor("sign_edge", t, GiltEdge);
    }

    /// <summary>
    /// Row 10: the build bar as watercolour paper in a walnut frame, its ends square with iron filigree (its crest the sign's design in that iron, A622);
    /// each category and tool its painted icon on the paper, its word under it in ink capitals; held, a faint wash, the lapis
    /// ribbon beside the icon (A622) and the word in lapis; new, the rubric (pass 6, A591, replacing step 3's tray of tiles, A583; <c>alternate-ui.md §4.7</c>).
    /// <c>bar_tiles</c> is the layout's one switch (§3.4), read where the bar is dressed; the parchment has none, so its bar is today's band.
    /// </summary>
    private static void BuildBar(Theme theme)
    {
        string t = UiLook.Type;
        theme.SetConstant("bar_tiles", t, 1);

        // altui.jsx's tray_square_paper: its square, ironed ends fixed (160 master px a side: the filigree reaches 116 in along the
        // frame), the paper stretched to the buttons' length; drawn at its painted height, so its top and foot are never stretched either
        theme.SetStylebox("tray", t, PaintedPatch.Make(Part("tray"), OakTray.TrayScale, new Vector4(160, 44, 160, 46), OakTray.TrayRoom));
        // the rule between the bar's groups, carved in the paper: its faded ends fixed, its cut stretched to the row; its room its own width
        float rule = 20f * OakTray.TrayScale / 2f;
        theme.SetStylebox("paper_rule", t, PaintedPatch.Make(Part("paper_rule"), OakTray.TrayScale, new Vector4(0, 24, 0, 24), new Vector4(rule, 0, rule, 0)));
        foreach (string part in new[] { "paper_held", "bar_ribbon", "crest" })
        {
            theme.SetIcon(part, t, Part(part));
        }

        // the words on the paper, the parchment's inks: ink; held, lapis; new, the rubric
        theme.SetColor("bar_text", t, ParchmentLook.Ink);
        theme.SetColor("bar_held_text", t, ParchmentLook.Lapis);
        theme.SetColor("bar_new_text", t, ParchmentLook.RubricInk);

        // a bar button has no skin of its own: its face draws the icon, the word and, held, the wash and the ribbon
        theme.SetTypeVariation(OakTray.ButtonVariation, "Button");
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
        {
            theme.SetStylebox(state, OakTray.ButtonVariation, new StyleBoxEmpty());
        }
    }

    /// <summary>
    /// Rows 12–13, the build's step 4: an alert's broader frame (the mocks' <c>panel</c>), capped in bronze, a double rule and leaves
    /// inked in its corners; the wax seals by the answer (call 6, <c>alternate-ui.md §4.3</c>); the gilt initial, its letter in rubric; the
    /// divider; the picture's frame (call 5); the log's rule and its bead. <c>alert_picture</c> and <c>log_rule</c> are the layout's two
    /// switches (§3.4), read where the alerts and the log are dressed; the parchment has neither, so its alerts and log are today's.
    /// </summary>
    private static void Alerts(Theme theme)
    {
        string t = UiLook.Type;
        theme.SetConstant("alert_picture", t, 1);
        theme.SetStylebox("alert", t, PaintedPatch.Make(Part("alert"), OakAlert.FrameScale, OakAlert.FrameCorners, OakAlert.Room));
        foreach (string seal in new[] { "seal_tidings", "seal_warning", "seal_misfortune" })
        {
            theme.SetIcon(seal, t, Part(seal));
        }

        theme.SetIcon("initial", t, Part("initial"));
        theme.SetIcon("divider", t, Part("divider"));
        theme.SetColor("initial_ink", t, RubricOnGilt);
        theme.SetStylebox("picture_frame", t, PaintedPatch.Make(Part("picture_frame"), OakAlert.PictureFrameScale, OakAlert.PictureFrameEdges, Vector4.Zero));

        // the log's rule: straight, so it stretches down any length; its 24 master px at the rule's 8
        theme.SetConstant("log_rule", t, 1);
        theme.SetStylebox("log_rule", t, PaintedPatch.Make(Part("log_rule"), OakAlert.RuleWidth / 24f, Vector4.Zero, Vector4.Zero));
        theme.SetIcon("log_bead", t, Part("log_bead"));
    }

    /// <summary>
    /// The initial's letter: the rubric deepened for the gilt — the parchment's rubric ink read 3.89 : 1 on the painted gold where the
    /// letter stands, this 5.07 (the probe's <c>oak look:</c>).
    /// </summary>
    internal static readonly Color RubricOnGilt = new("#5e170f");

    /// <summary>
    /// The date's room on its ribbon, logical px: inside the band (master y 16–68) clear of its inked edges (y 22–62), the date's middle
    /// at y 43 as the mock set it, 40 master px in from each of its ends at x 76 and 484 — the second mock's, so the ribbon is the date's
    /// length (A593); every ink reads 4.5 : 1 there (the probe's <c>oak look:</c>; 16–68 read the inked edge, 1.00 : 1).
    /// </summary>
    internal static readonly Vector4 RibbonRoom = new(58, 9, 58, 25);

    /// <summary>The name's gilt on the sign (A593): the middle of the mock's gold, lit at its top and deeper at its foot.</summary>
    internal static readonly Color Gilt = new("#ecd7a2");

    /// <summary>The gilt letters' dark edge and the shadow under them (the mock's, the concept's carved capitals).</summary>
    internal static readonly Color GiltEdge = new("#341e0c");

    /// <summary>Row 5: a button is a plaque — normal, under the pointer, held; a flat one keeps its words alone, as today.</summary>
    private static void Buttons(Theme theme)
    {
        // mock.py's plaque: margins 34, 16, 38, 22 of its 420 × 96, laid at a quarter (≈ 105 × 24)
        PaintedPatch Plaque(string file, float alpha = 1f)
        {
            PaintedPatch plaque = PaintedPatch.Make(Part(file), 0.25f, new Vector4(34, 16, 38, 22), ButtonRoom);
            plaque.Modulate = Colors.White with { A = alpha };
            return plaque;
        }

        theme.SetStylebox("normal", "Button", Plaque("plaque"));
        theme.SetStylebox("hover", "Button", Plaque("plaque_hover"));
        theme.SetStylebox("pressed", "Button", Plaque("plaque_held"));
        theme.SetStylebox("hover_pressed", "Button", Plaque("plaque_held"));
        theme.SetStylebox("disabled", "Button", Plaque("plaque", 0.55f));
    }

    /// <summary>
    /// A plaque's and a square's room: the parchment button's own (6, 4, 6, 4), so a look never moves a window, the strip or the tool
    /// bar — the first oak run's plaques at 10, 4, 11, 6 widened two windows and the villager card's head and stood the bar at 112.
    /// </summary>
    private static readonly Vector4 ButtonRoom = new(6, 4, 6, 4);

    /// <summary>The theme type variation of a tab (row 4) — <see cref="UiLook.Tab"/> puts it on.</summary>
    internal const string TabVariation = "OakTab";

    /// <summary>The theme type variation of a small square button (row 6) — <see cref="UiLook.Square"/> puts it on.</summary>
    internal const string SquareVariation = "OakSquare";

    /// <summary>
    /// The theme type variation of a speed's square: the square's, with 3 each side of its word, not 6 — so the five, made as wide as the
    /// widest (pass 6, A590), still fit a busy village's boards at Joe's 1,422.
    /// </summary>
    internal const string SpeedVariation = "OakSpeed";

    /// <summary>A speed's room each side of its word, logical px.</summary>
    internal const float SpeedRoom = 3f;

    /// <summary>
    /// A speed's room over and under its word, logical px (A622, Joe: <i>"move the button text up a few pixels within the oak buttons"</i>):
    /// 4 and 4 until then, and the square's shadow at its foot stood the words 2.5 px under the wood's middle. The same 8 in all, so no
    /// button is taller. The goods' <i>+</i> has it too (Joe: <i>"in line with the new time button text positions"</i>).
    /// </summary>
    internal const float SpeedOver = 1f, SpeedUnder = 7f;

    /// <summary>The theme type variation of a − or a + on the paper (A622) — <see cref="UiLook.Stepper"/> puts it on.</summary>
    internal const string StepperVariation = "OakStepper";

    /// <summary>The theme type variation of a log filter's chip (row 11) — <see cref="UiLook.Chip"/> puts it on.</summary>
    internal const string ChipVariation = "OakChip";

    /// <summary>A chip's room about its word, logical px (left, top, right, bottom): even at its ends, so the chip hugs the word (A590).</summary>
    internal static readonly Vector4 ChipRoom = new(9, 1, 9, 2);

    /// <summary>Every icon a CheckBox keeps room for — the chip blanks them all (A590).</summary>
    internal static readonly string[] ChipIcons =
    {
        "checked", "unchecked", "checked_disabled", "unchecked_disabled",
        "radio_checked", "radio_unchecked", "radio_checked_disabled", "radio_unchecked_disabled",
    };

    /// <summary>Row 4: a tab — the paper running into it when held, a shade darker and set back when not.</summary>
    private static void Tabs(Theme theme)
    {
        theme.SetTypeVariation(TabVariation, "Button");
        PaintedPatch Tab(string file) => PaintedPatch.Make(Part(file), 0.25f, new Vector4(28, 24, 28, 6), new Vector4(12, 5, 12, 4));
        PaintedPatch hover = Tab("tab");
        hover.Modulate = new Color(1.08f, 1.06f, 1.02f);
        theme.SetStylebox("normal", TabVariation, Tab("tab"));
        theme.SetStylebox("hover", TabVariation, hover);
        theme.SetStylebox("pressed", TabVariation, Tab("tab_held"));
        theme.SetStylebox("hover_pressed", TabVariation, Tab("tab_held"));
        theme.SetStylebox("disabled", TabVariation, Tab("tab"));
        theme.SetColor("font_pressed_color", TabVariation, ParchmentLook.Ink);
        theme.SetColor("font_hover_pressed_color", TabVariation, ParchmentLook.Ink);
    }

    /// <summary>
    /// Row 6: the speeds, the − and +, a window's ✕ — a square of dark walnut, its mark in cream; held, a cream face and a lapis
    /// bead, the mark lapis (hud.md §10).
    /// </summary>
    private static void Squares(Theme theme)
    {
        foreach ((string variation, Vector4 room) in new[] { (SquareVariation, ButtonRoom), (SpeedVariation, new Vector4(SpeedRoom, SpeedOver, SpeedRoom, SpeedUnder)) })
        {
            PaintedPatch Square(string file) => PaintedPatch.Make(Part(file), 0.25f, new Vector4(20, 20, 24, 24), room);
            PaintedPatch hover = Square("square");
            hover.Modulate = new Color(1.25f, 1.2f, 1.15f);
            theme.SetTypeVariation(variation, "Button");
            theme.SetStylebox("normal", variation, Square("square"));
            theme.SetStylebox("hover", variation, hover);
            theme.SetStylebox("pressed", variation, Square("square_held"));
            theme.SetStylebox("hover_pressed", variation, Square("square_held"));
            theme.SetStylebox("disabled", variation, Square("square"));
            theme.SetColor("font_color", variation, Cream);
            theme.SetColor("font_hover_color", variation, Cream);
            theme.SetColor("font_focus_color", variation, Cream);
            theme.SetColor("font_pressed_color", variation, ParchmentLook.Lapis);
            theme.SetColor("font_hover_pressed_color", variation, ParchmentLook.Lapis);
            theme.SetColor("font_disabled_color", variation, CreamDim with { A = 0.6f });
        }
    }

    /// <summary>
    /// ⭐ The professions' − and + on the bare paper (A622, Joe: <i>"remove the oak style from the + and - buttons. just have the + and - on
    /// the parchment"</i>): no skin, but the square's own room in all, so there is as much to click as there was. The mark in ink; the rubric
    /// under the pointer, lapis while it is pressed, faint when it cannot be.
    /// </summary>
    private static void Steppers(Theme theme)
    {
        theme.SetTypeVariation(StepperVariation, "Button");
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
        {
            theme.SetStylebox(state, StepperVariation, new StyleBoxEmpty
            {
                ContentMarginLeft = StepperRoom.X, ContentMarginTop = StepperRoom.Y, ContentMarginRight = StepperRoom.Z, ContentMarginBottom = StepperRoom.W,
            });
        }

        foreach ((string state, Color ink) in StepperInks)
        {
            theme.SetColor(state, StepperVariation, ink);
        }
    }

    /// <summary>A stepper's room, logical px: the square's (6, 4, 6, 4) with its mark 2 px higher, level with the number between the two.</summary>
    internal static readonly Vector4 StepperRoom = new(6, 2, 6, 6);

    /// <summary>A stepper's mark in each of its states, on the paper.</summary>
    internal static readonly (string State, Color Ink)[] StepperInks =
    {
        ("font_color", ParchmentLook.Ink), ("font_focus_color", ParchmentLook.Ink), ("font_hover_color", ParchmentLook.RubricInk),
        ("font_pressed_color", ParchmentLook.Lapis), ("font_hover_pressed_color", ParchmentLook.Lapis), ("font_disabled_color", ParchmentLook.InkDim with { A = 0.6f }),
    };

    /// <summary>Row 9: a good's warning, a small red wax badge with its <i>!</i> — red is the game's one warning colour (hud.md §10).</summary>
    private static void Marks(Theme theme)
    {
        theme.SetIcon("badge", UiLook.Type, Part("badge"));
        theme.SetColor("badge_mark", UiLook.Type, new Color("#fbeee0"));
    }

    /// <summary>
    /// Row 11: the log's filters as chips — tinted by their category when on, the chip's own outline when off, so on and off
    /// are told apart by more than colour (<c>alternate-ui.md §4.6</c>). The words in ink on, faint off.
    /// </summary>
    private static void Chips(Theme theme)
    {
        theme.SetTypeVariation(ChipVariation, "CheckBox");
        PaintedPatch Chip(string file) => PaintedPatch.Make(Part(file), 0.25f, new Vector4(22, 0, 22, 0), ChipRoom);
        theme.SetStylebox("normal", ChipVariation, Chip("chip_off"));
        theme.SetStylebox("hover", ChipVariation, Chip("chip_off"));
        theme.SetStylebox("pressed", ChipVariation, Chip("chip"));
        theme.SetStylebox("hover_pressed", ChipVariation, Chip("chip"));

        // No box beside the word: the chip is the switch. ⚠️ ALL EIGHT, THE RADIO'S TOO (pass 6, A590): a CheckBox keeps room for the
        // widest of its eight icons, a radio's among them, so blanking the four a check draws left the parchment's radio standing as
        // a gap before every word — Joe: "left-align the village log button text and make the button size fit".
        var none = ImageTexture.CreateFromImage(Image.CreateEmpty(1, 1, false, Image.Format.Rgba8));
        foreach (string icon in ChipIcons)
        {
            theme.SetIcon(icon, ChipVariation, none);
        }

        theme.SetConstant("h_separation", ChipVariation, 0);
    }
}
