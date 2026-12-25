using Kith.Sim.Logging;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>The probe's <c>ui theme:</c> line (<c>ui-art.md §9.3</c> step 1, A110).</remarks>
public partial class Main
{
    /// <summary>
    /// ⭐ THE ONE DOOR (<c>ui-art.md §4</c>; the oak the only look since A628): every role and skin the code asks for is named by the look,
    /// each role the ink written below by hand and each skin its own painting; nothing asked for since the start was missing; a tint is
    /// the words' ink, not a multiply; a card on the screen wears the look's own kept skin; and a theme lent for a while is obeyed where
    /// it names an entry, and where it does not the name is told and drawn in the unpainted magenta. The look is put back after.
    /// </summary>
    private string TheLookIsOneDoor()
    {
        var faults = new List<string>();
        void Same(string what, Color got, Color want)
        {
            if (!got.IsEqualApprox(want))
            {
                faults.Add($"{what} is {got.ToHtml()} not {want.ToHtml()}");
            }
        }

        // ---- nothing the game has asked for while it built itself was missing ----
        if (UiLook.Missing.Count > 0)
        {
            faults.Add($"the look has no {string.Join(", ", UiLook.Missing)}");
        }

        // ---- a tint is the label's font colour, not a multiply (A113) ----
        var inked = new Label();
        UiLook.Tint(inked, UiLook.Stopped);
        if (!inked.GetThemeColor("font_color").IsEqualApprox(UiLook.Stopped) || inked.Modulate != Colors.White || !UiLook.TintOf(inked).IsEqualApprox(UiLook.Stopped))
        {
            faults.Add("a tint is not the label's ink, or does not read back");
        }

        inked.Free();

        // ---- every role, by hand ----
        (string Role, Color Got, Color Want)[] roles =
        {
            ("text", UiLook.Text, new Color("#2a2018")), ("faint", UiLook.Faint, new Color("#503f2c")), ("soft", UiLook.Soft, new Color("#4a3a2a")),
            ("hint", UiLook.Hint, new Color("#503f2c")), ("dim", UiLook.Dim, new Color("#503f30")), ("ghost", UiLook.Ghost, new Color("#503f30") with { A = 0.7f }),
            ("strong", UiLook.Strong, new Color("#2a2018")), ("working", UiLook.Working, new Color("#264a21")), ("stopped", UiLook.Stopped, new Color("#7b2318")),
            ("warned", UiLook.Warned, new Color("#62370c")), ("selected edge", UiLook.SelectedEdge, new Color("#30488c")), ("owed", UiLook.Owed, new Color("#553e0c")),
            ("held", UiLook.Held, new Color("#2a3f7b")), ("new", UiLook.New, new Color("#7b2318")), ("refused", UiLook.Refused, new Color("#7b2318")),
            ("saved", UiLook.Saved, new Color("#264a21")), ("known", UiLook.Known, new Color("#264a21")), ("tree edge", UiLook.TreeEdge, new Color("#2a2018") with { A = 0.35f }),
            ("empty", UiLook.Empty, new Color("#2a2018") with { A = 0.12f }), ("stamp", UiLook.Stamp, new Color("#503f30")), ("founding mark", UiLook.FoundingMark, new Color("#9b2d1f")),
            ("pause shade", UiLook.PauseShade, new Color(0.10f, 0.07f, 0.04f, 0.45f)), ("fade", UiLook.Fade, new Color(1f, 1f, 1f, 0.5f)),
            ("log death", UiLook.Log(LogCategory.Death), new Color("#7b2318")), ("log life", UiLook.Log(LogCategory.Life), new Color("#264a21")),
            ("log discovery", UiLook.Log(LogCategory.Discovery), new Color("#553e0c")), ("log warning", UiLook.Log(LogCategory.Warning), new Color("#62370c")),
            ("log building", UiLook.Log(LogCategory.Building), new Color("#2a3f7b")), ("log season", UiLook.Log(LogCategory.Season), new Color("#503f2c")),
            ("log ordinary", UiLook.Log(LogCategory.Ordinary), new Color("#2a2018")),
        };
        foreach ((string role, Color got, Color want) in roles)
        {
            Same(role, got, want);
        }

        // ---- every skin its painting, a person's card with six more each side than a building's ----
        static string FileOf(StyleBox box) => (box as PaintedPatch)?.Texture?.ResourcePath.GetFile() ?? "nothing";
        (string Skin, StyleBox Got, string Want)[] skins =
        {
            ("a window", UiLook.Panel(), "window_plain.png"), ("the pause screen", UiLook.PauseSheet(), "window_plain.png"),
            ("a card", UiLook.Card(false), "card.png"), ("a selected card", UiLook.Card(true), "card_selected.png"), ("a selected person's card", UiLook.Card(true, PersonCardMargin), "card_selected.png"),
            // ⭐ the small boxes on the map as they stand, in a card's frame (Joe: "Oak card frame", A632); the new valley's strip and its
            // veil's words answer on `new game:`, where they are built. A tooltip and a pop-up list keep the slip.
            ("the build bar's flyout", _flyout.GetThemeStylebox("panel"), "card.png"), ("the tool's options", _toolOptions.GetThemeStylebox("panel"), "card.png"),
            ("the loading words", TheLoadingSlipsSkin(), "card.png"), ("a tooltip", GetTree().Root.Theme.GetStylebox("panel", "TooltipPanel"), "slip.png"),
            ("a pop-up list", GetTree().Root.Theme.GetStylebox("panel", "PopupMenu"), "slip.png"), ("the info card", _infoCard.GetThemeStylebox("panel"), "window_plain.png"),
            ("a met pill", UiLook.Pill(true), "pill.png"),
            ("an unmet pill", UiLook.Pill(false), "pill-unmet.png"), ("a warned pill", UiLook.PillWarned(), "pill-warn.png"), ("a bar's fill", UiLook.Bar(true), "bar-fill.png"),
            ("a bar's track", UiLook.Bar(false), "bar-track.png"), ("a known tech", UiLook.TechCard("known"), "tech-card-known.png"),
            ("a tech in sight", UiLook.TechCard("insight"), "tech-card-locked.png"), ("a fogged tech", UiLook.TechCard("fogged"), "tech-card-fogged.png"),
        };
        foreach ((string skin, StyleBox got, string want) in skins)
        {
            if (FileOf(got) != want)
            {
                faults.Add($"{skin} is {FileOf(got)}, not {want}");
            }
        }

        // ⭐ words with no dark head over them stand clear of the frame's wood (A632: the info card's title sat against it)
        float clear = _infoCard.GetThemeStylebox("panel").ContentMarginTop - (OakLook.WindowWood * OakLook.FrameScale);
        if (clear < 6f)
        {
            faults.Add($"the info card's title stands {clear:F1} px under its frame's wood, not 6");
        }

        static StyleBox TheLoadingSlipsSkin()
        {
            PanelContainer slip = TitleScreen.TheLoadingSlip(0.8f, null);
            StyleBox skin = slip.GetThemeStylebox("panel");
            slip.Free();
            return skin;
        }

        StyleBox plain = UiLook.Card(true), roomier = UiLook.Card(true, PersonCardMargin);
        if (!Mathf.IsEqualApprox(roomier.ContentMarginLeft, plain.ContentMarginLeft + 6f) || !Mathf.IsEqualApprox(roomier.ContentMarginBottom, plain.ContentMarginBottom + 6f)
            || !ReferenceEquals(roomier, UiLook.Card(true, PersonCardMargin)))
        {
            faults.Add("a person's card has not six more each side than a building's, or is made again at every ask");
        }

        // ---- a card on the screen wears the look's own skin ----
        if (_loop.World.TheCart is StoreBuilding cart)
        {
            OpenCard(new CardSubject(CardKind.Store, cart.Id));
            Card open = _selectedCard!;
            if (!ReferenceEquals(open.Panel.GetThemeStylebox("panel"), UiLook.Card(true)))
            {
                faults.Add("the open card wears a skin the look did not make");
            }

            CloseCard(open);
        }
        else
        {
            faults.Add("no cart to open a card on");
        }

        // ---- a theme that names an entry is obeyed; what it does not name is told, and drawn in nobody's colour ----
        try
        {
            var theme = new Theme();
            var odd = new Color(0.9f, 0.1f, 0.8f);
            var box = new StyleBoxFlat { BgColor = odd, ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4 };
            theme.SetColor("stopped", UiLook.Type, odd);
            theme.SetStylebox("card", UiLook.Type, box);
            UiLook.Use(theme);
            Same("a lent theme's stopped", UiLook.Stopped, odd);
            if (!ReferenceEquals(UiLook.Card(false), box))
            {
                faults.Add("a lent theme's card is not used");
            }

            if (UiLook.Card(false, 12) is not { } roomy || ReferenceEquals(roomy, box) || !Mathf.IsEqualApprox(roomy.ContentMarginLeft, 10f))
            {
                faults.Add("a lent theme's card is not given a person's extra room on top of its own (4 + 6)");
            }

            int before = UiLook.Missing.Count;
            Same("working, which the lent theme does not name", UiLook.Working, UiLook.Unpainted);
            _ = UiLook.Card(true);
            _ = UiLook.Mark("pin");
            _ = UiLook.ReadingFace;
            string told = string.Join(", ", UiLook.Missing);
            if (before != 0 || told != "working, card_selected, pin, reading_font")
            {
                faults.Add($"{before} names told before any was missing; then \"{told}\", not working, card_selected, pin and reading_font");
            }
        }
        finally
        {
            UiLook.PutBack();
            RefreshCards(_loop.World);
        }

        return faults.Count == 0
            ? $"[widths] ui theme: ✅ {roles.Length} roles in their inks and {skins.Length} skins their own paintings, none asked for and missing; a tint is the words' ink and "
              + "reads back; an open card wears the look's kept skin; a lent theme's names are obeyed, and a name it lacks is told"
            : $"[widths] ui theme: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ RED FOR WARNINGS, LAPIS FOR SELECTED, HELD AND ON (<c>hud.md §10</c>, step 1; A207): the art lane's controls
    /// (A216–A217) load at their master size with mipmaps; no pressed, held, selected or ticked style in the look is rubric —
    /// each is lapis; every warning role still is rubric; and a card on the screen wears the painted pin, lapis when pinned.
    /// </summary>
    private string TheRubricMeansWrongAndLapisMeansOn()
    {
        var faults = new List<string>();
        const string controls = "res://textures/ui/controls/";
        foreach ((string file, int w, int h) in new[]
        {
            ("underline", 256, 12), ("checkbox-ticked-lapis", 56, 56),
            ("checkbox-ticked-lapis-disabled", 56, 56), ("pin-pinned-lapis", 56, 56), ("pill-warn", 96, 64),
        })
        {
            Texture2D? texture = ResourceLoader.Exists(controls + file + ".png") ? GD.Load<Texture2D>(controls + file + ".png") : null;
            if (texture is null)
            {
                faults.Add($"{file}.png does not load");
            }
            else if (texture.GetWidth() != w || texture.GetHeight() != h)
            {
                faults.Add($"{file}.png is {texture.GetWidth()}x{texture.GetHeight()}, not its master {w}x{h}");
            }
            else if (texture.GetImage() is not { } image || !image.HasMipmaps())
            {
                faults.Add($"{file}.png has no mipmaps");
            }
        }

        static string FileOf(Texture2D? texture) =>
            (texture is SizedTexture sized ? sized.Source : texture)?.ResourcePath.GetFile() ?? "nothing";

        static bool Red(Color c) => c.IsEqualApprox(Inks.RubricInk) || c.IsEqualApprox(Inks.Rubric);

        Theme look = OakLook.Build();
        string t = UiLook.Type;

        // ⭐ A314 (`sickbed-art.md §4`): the health pill's third look — the amber label, its own painting, its words in ochre; and W6's
        // three faces (§7) at their 128 master with mipmaps, waiting for piece 1 to wear them.
        string warnFile = look.HasStylebox("pill_warn", t) && look.GetStylebox("pill_warn", t) is PaintedPatch warn ? FileOf(warn.Texture) : "nothing";
        if (warnFile != "pill-warn.png" || !look.GetColor("warned", t).IsEqualApprox(Inks.OchreInk))
        {
            faults.Add($"the warned pill wears {warnFile} with words {look.GetColor("warned", t).ToHtml(false)} (want pill-warn.png, ochre)");
        }

        // A317: and the two warnings' faces (W6's MomentMark.PlainDiet and .RunDown), at the moments' 104 master.
        foreach ((string dir, string face, int size) in new[]
        {
            ("health", "plain-diet", 128), ("health", "run-down", 128), ("health", "sick", 128), ("moments", "plain-diet", 104), ("moments", "run-down", 104),
        })
        {
            string path = $"res://textures/ui/icons/{dir}/{face}.png";
            Texture2D? texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            if (texture is null || texture.GetWidth() != size || texture.GetHeight() != size || texture.GetImage() is not { } img || !img.HasMipmaps())
            {
                faults.Add($"the {dir} {face} face is {(texture is null ? "missing" : $"{texture.GetWidth()}x{texture.GetHeight()} or unmipmapped")} (want {size}x{size}, mipmapped)");
            }
        }
        foreach ((string role, Color want) in new[] { ("held", Inks.Lapis), ("selected_edge", Inks.LapisFill) })
        {
            if (!look.GetColor(role, t).IsEqualApprox(want))
            {
                faults.Add($"{role} is {look.GetColor(role, t).ToHtml(false)}, not lapis");
            }
        }

        foreach (string type in new[] { "Button", "CheckBox", "CheckButton", "OptionButton", "MenuButton" })
        {
            foreach (string colour in new[] { "font_pressed_color", "font_hover_pressed_color" })
            {
                if (!look.GetColor(colour, type).IsEqualApprox(Inks.Lapis))
                {
                    faults.Add($"a pressed {type}'s {colour} is {look.GetColor(colour, type).ToHtml(false)}, not lapis");
                }
            }
        }

        foreach (string state in new[] { "pressed", "hover_pressed" })
        {
            string plaque = look.GetStylebox(state, "Button") is PaintedPatch held ? FileOf(held.Texture) : "no painted plaque";
            if (plaque != "plaque_held.png")
            {
                faults.Add($"a {state} button's plaque is {plaque}");
            }
        }

        // Selected is lapis in the paintings too, as the swash under a held word was until A628: a held square's ring is, a square's at
        // rest has none, and a held plaque's paper is plainly the darker of the two (its words are the lapis, above).
        Image Painted(string part) => OakPixels(OakLook.Part(part))!;
        int LapisIn(Image image) => Enumerable.Range(0, image.GetWidth() * image.GetHeight())
            .Count(i => image.GetPixel(i % image.GetWidth(), i / image.GetWidth()) is { A: > 0.8f } c && c.B > c.R + 0.15f);
        int heldLapis = LapisIn(Painted("square_held")), restLapis = LapisIn(Painted("square"));
        if (heldLapis < 200 || restLapis != 0)
        {
            faults.Add($"a held square's painting has {heldLapis} lapis pixels (want 200 or more), one at rest {restLapis} (want none)");
        }

        float Middle(string part)
        {
            Image image = Painted(part);
            return Enumerable.Range(0, image.GetWidth() / 2).Average(x => image.GetPixel((image.GetWidth() / 4) + x, image.GetHeight() / 2).Luminance);
        }

        float restPaper = Middle("plaque"), heldPaper = Middle("plaque_held");
        if (heldPaper > restPaper - 0.05f)
        {
            faults.Add($"a held plaque's paper is {heldPaper:F2} light and one at rest {restPaper:F2}: not 0.05 darker");
        }

        foreach (string type in new[] { "CheckBox", "CheckButton" })
        {
            foreach ((string icon, string want) in new[] { ("checked", "checkbox-ticked-lapis.png"), ("checked_disabled", "checkbox-ticked-lapis-disabled.png") })
            {
                if (FileOf(look.GetIcon(icon, type)) != want)
                {
                    faults.Add($"a {type}'s {icon} seal is {FileOf(look.GetIcon(icon, type))}");
                }
            }
        }

        if (look.GetIcon("grabber_highlight", "HSlider")?.GetImage() is not { } grip || Red(grip.GetPixel(9, 9) with { A = 1f }))
        {
            faults.Add("a held slider's grip is rubric");
        }

        foreach (string role in new[] { "stopped", "refused", "log_death" })
        {
            if (!look.GetColor(role, t).IsEqualApprox(Inks.RubricInk))
            {
                faults.Add($"the warning {role} is not rubric");
            }
        }

        // ---- a card on the screen wears the painted pin, its head lapis when pinned ----
        if (_loop.World.TheCart is not StoreBuilding cart)
        {
            faults.Add("no cart to open a card on");
        }
        else
        {
            OpenCard(new CardSubject(CardKind.Store, cart.Id));
            Card open = _selectedCard!;
            string rest = FileOf(open.Pin.Icon);
            open.Pin.ButtonPressed = true;
            string pinned = FileOf(open.Pin.Icon);
            open.Pin.ButtonPressed = false;
            string after = FileOf(open.Pin.Icon);
            if (rest != "pin.png" || pinned != "pin-pinned-lapis.png" || after != "pin.png" || open.Pin.Text.Length != 0)
            {
                faults.Add($"a card's pin wears {rest}, pinned {pinned}, unpinned again {after}, text '{open.Pin.Text}' (want pin.png, pin-pinned-lapis.png, pin.png, none)");
            }

            CloseCard(open);
        }

        return faults.Count == 0
            ? "[widths] ui colours: ✅ the lapis and rubric controls and the amber pill load at their masters with mipmaps; the warned "
              + "pill wears its own painting, its words ochre; W6's three faces at 128 and the warnings' two at 104, mipmapped; held, selected, every "
              + "pressed font, the held square's ring and the ticked seal are lapis, a held plaque's paper the darker; stopped, refused and deaths stay rubric; a card's pin is painted, lapis when pinned"
            : $"[widths] ui colours: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ EVERY WORD READS ON ITS PAPER (Non-Negotiable §1.1, <c>ui-assets.md §1.3</c>): each text role's
    /// ink against the sheet and against its darkest mottle (−10 a channel), 4.5 : 1 at least (WCAG's sum, sRGB); and at the inner edge of every sheet the oak's own line (<c>oak look:</c>, the
    /// windows, the pause screen and the cards) does not read: the flyouts', the new valley's strip and the slip of tooltips and menus.
    /// </summary>
    private static string TheWordsReadOnThePaper()
    {
        static double Lum(Color c)
        {
            static double Linear(double v) => v <= 0.03928 ? v / 12.92 : System.Math.Pow((v + 0.055) / 1.055, 2.4);
            return (0.2126 * Linear(c.R)) + (0.7152 * Linear(c.G)) + (0.0722 * Linear(c.B));
        }

        static double Ratio(Color a, Color b)
        {
            double la = Lum(a);
            double lb = Lum(b);
            return (System.Math.Max(la, lb) + 0.05) / (System.Math.Min(la, lb) + 0.05);
        }

        Color sheet = Inks.Sheet;
        Color mottle = new(sheet.R - (10f / 255f), sheet.G - (10f / 255f), sheet.B - (10f / 255f));
        var faults = new List<string>();
        double worst = double.MaxValue;
        string worstRole = string.Empty;
        foreach ((string role, Color colour) in Inks.Words)
        {
            double ratio = System.Math.Min(Ratio(colour, sheet), Ratio(colour, mottle));
            if (ratio < worst)
            {
                worst = ratio;
                worstRole = role;
            }

            if (ratio < 4.5)
            {
                faults.Add($"{role} reads at {ratio:F2}:1");
            }
        }

        // ---- and on the paper as painted where the words begin: each frame's inner edge, read off its master (A116) ----
        // ⚠️ The flat colour above cannot see an edge vignette; A116's first inked sheets greyed the paper under the outermost
        // words to 3.2 : 1, and this line was green.
        Theme look = OakLook.Build();
        double edgeWorst = double.MaxValue;
        string edgeWhere = string.Empty;
        foreach ((string box, string of) in new[] { ("panel", "TooltipPanel"), ("panel", "PopupPanel"), ("panel", "PopupMenu") })
        {
            if (look.GetStylebox(box, of) is not PaintedPatch patch || patch.Texture?.GetImage() is not { } image)
            {
                faults.Add($"no painted {box} of {of} to read");
                continue;
            }

            if (image.IsCompressed())
            {
                image.Decompress();
            }

            int w = image.GetWidth();
            int h = image.GetHeight();
            float s = 1f / patch.Scale;
            int l = (int)((patch.ContentMarginLeft + patch.Outset.X) * s);
            int t = (int)((patch.ContentMarginTop + patch.Outset.Y) * s);
            int r = w - 1 - (int)((patch.ContentMarginRight + patch.Outset.Z) * s);
            int b = h - 1 - (int)((patch.ContentMarginBottom + patch.Outset.W) * s);
            foreach ((int x, int y) in new[] { (l, h / 3), (l, h / 2), (l, 2 * h / 3), (r, h / 3), (r, h / 2), (r, 2 * h / 3), (w / 3, t), (w / 2, t), (w / 2, b), (2 * w / 3, b) })
            {
                Color paper = image.GetPixel(Mathf.Clamp(x, 0, w - 1), Mathf.Clamp(y, 0, h - 1));
                foreach ((string role, Color colour) in Inks.Words)
                {
                    double ratio = Ratio(colour, paper with { A = 1f });
                    if (ratio < edgeWorst)
                    {
                        edgeWorst = ratio;
                        edgeWhere = $"{role} at the {of} {box}'s inner edge ({x}, {y})";
                    }
                }
            }
        }

        if (edgeWorst < 4.5)
        {
            faults.Add($"{edgeWhere} reads at {edgeWorst:F2}:1 on the paper as painted");
        }

        return faults.Count == 0
            ? $"[widths] ui contrast: ✅ {Inks.Words.Length} text roles on the paper and its darkest mottle, the faintest {worstRole} at {worst:F2}:1; "
              + $"on the paper as painted at every frame's inner edge, the faintest {edgeWorst:F2}:1 (4.5 wanted)"
            : $"[widths] ui contrast: ⛔ {string.Join("; ", faults)}";
    }
}
