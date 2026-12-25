using Godot;
using static Kith.Game.Inks;

namespace Kith.Game;

/// <summary>
/// What the oak is laid over (<c>ui-art.md §9.3</c> step 3, A113): the roles the code asks for in their inks, the two faces, the painted
/// controls in <c>textures/ui/</c>, and the new-valley and title screens' own parts. The walnut itself is <c>OakLook.cs</c>.
/// </summary>
/// <remarks>
/// <b>Two halves, as <c>ui-art.md §4</c> found.</b> The <see cref="UiLook.Type"/> entries answer the roles the game's
/// own code asks for (a pill, the stopped colour); the default control types (CheckBox, PopupMenu, the scrollbars, the
/// roster's Tree, the log's RichTextLabel) restyle what the game never touched. Until A628 this was a look of its own, the parchment
/// (A101–A120), and the oak the second beside it; Joe: <i>"let's remove the parchment UI option from the game and we'll use the oak UI
/// as the only UI."</i>
/// </remarks>
internal static partial class OakLook
{
    private const string Ui = "res://textures/ui/";

    private static Texture2D Tex(string path) => GD.Load<Texture2D>(Ui + path);

    /// <summary>The theme before its walnut: roles, faces, controls.</summary>
    private static Theme Base()
    {
        var theme = new Theme();
        string t = UiLook.Type;

        // ---- the roles the game's code asks for ----
        foreach ((string role, Color colour) in Words)
        {
            theme.SetColor(role, t, colour);
        }

        theme.SetColor("text_ghost", t, InkDim with { A = 0.7f });
        // ⭐ Red for warnings, lapis for selected, held and on (hud.md §10, A207): red means something is wrong.
        theme.SetColor("selected_edge", t, LapisFill);

        // ⭐ New, until clicked (hud.md §8.3, D880): the word in the rubric's red and the title menu's red stroke under it (A272,
        // `new-mark-red.md`). Joe, of the gold seal (A257): "Gold badge on new items doesnt read … or use the red underline that is
        // used on main menu"; shown both, "2". The gold was a brown beside the ink's brown, the seal a tan spot on tan paper.
        // ⚠️ Red here is not a warning: it is the title menu's "this one" (A242), his pick by eye over A207's rule.
        theme.SetColor("new", t, RubricInk);
        theme.SetStylebox("new_stroke", t, NewStroke());
        theme.SetColor("tree_edge", t, Ink with { A = 0.35f });
        theme.SetColor("empty", t, Ink with { A = 0.12f });
        theme.SetColor("founding_mark", t, Rubric);
        theme.SetColor("pause_shade", t, new Color(0.10f, 0.07f, 0.04f, 0.45f));
        theme.SetColor("fade", t, new Color(1f, 1f, 1f, 0.5f));

        // A long torn sheet (A114): the build bar's flyouts, the tool's options and the loading words (the bar itself is the oak's tray).
        theme.SetStylebox("strip", t, PaintedPatch.Make(Tex("chrome/band.png"), 0.5f, new Vector4(32, 20, 34, 26), new Vector4(15, 12, 20, 20)));

        // The new-valley screen's strip and its veil's words: a long torn slip, 6 px inside; the paper reaches a few px past the box
        // instead (A116), so the outermost words never sit on the ink line. The small slip is for popups, menus and tooltips.
        PaintedPatch topBox = PaintedPatch.Make(Tex("chrome/slip-long.png"), 0.5f, new Vector4(20, 16, 20, 16), new Vector4(6, 6, 6, 6));
        topBox.Outset = new Vector4(4, 4, 7, 7);
        theme.SetStylebox("top_box", t, topBox);

        theme.SetStylebox("pill_met", t, PaintedPatch.Make(Tex("controls/pill.png"), 0.25f, new Vector4(28, 0, 28, 0), new Vector4(8, 1, 8, 1)));
        theme.SetStylebox("pill_unmet", t, PaintedPatch.Make(Tex("controls/pill-unmet.png"), 0.25f, new Vector4(28, 0, 28, 0), new Vector4(8, 1, 8, 1)));

        // ⭐ A314 (`sickbed-art.md §4`, Joe's pill 2): the unmet label in amber — a warning that does nothing yet (W6's Plain diet).
        theme.SetStylebox("pill_warn", t, PaintedPatch.Make(Tex("controls/pill-warn.png"), 0.25f, new Vector4(28, 0, 28, 0), new Vector4(8, 1, 8, 1)));
        theme.SetStylebox("bar_track", t, PaintedPatch.Make(Tex("controls/bar-track.png"), 0.25f, new Vector4(8, 0, 8, 0), Vector4.Zero));
        theme.SetStylebox("bar_fill", t, PaintedPatch.Make(Tex("controls/bar-fill.png"), 0.25f, new Vector4(8, 0, 8, 0), Vector4.Zero));

        // The tech tree's cards (ui-assets.md §5): known in a colour wash, in sight inked only, fogged a grey silhouette.
        foreach ((string state, string file) in new[] { ("known", "known"), ("insight", "locked"), ("fogged", "fogged") })
        {
            theme.SetStylebox("tech_" + state, t, PaintedPatch.Make(Tex("screens/tech-card-" + file + ".png"), 0.5f, new Vector4(24, 24, 24, 24), new Vector4(8, 3, 8, 3)));
        }

        // Joe's pair (A120): Grenze Gotisch for every word, Metamorphous for the headers — window titles, card titles, a
        // card's section heads (UiLook.Header marks them). Both SIL OFL, their licences beside them in fonts/.
        // (A119's Archivo Narrow stays in fonts/ArchivoNarrow/, unused.)
        theme.DefaultFont = GD.Load<FontFile>("res://fonts/GrenzeGotisch/GrenzeGotisch-VariableFont_wght.ttf");
        Font header = GD.Load<FontFile>("res://fonts/Metamorphous/Metamorphous-Regular.ttf");
        foreach ((string variation, string type) in new[] { (UiLook.HeaderLabel, "Label"), (UiLook.HeaderButton, "Button") })
        {
            theme.SetTypeVariation(variation, type);
            theme.SetFont("font", variation, header);
        }

        // The roster's column titles (Name, Age, Trade) are headers too (A121, Joe: "Yes, headers").
        theme.SetFont("title_button_font", "Tree", header);

        NewValley(theme);
        Title(theme, header);
        DefaultTypes(theme);
        return theme;
    }

    /// <summary>
    /// ⭐ The new-valley screen's own parts (A147, `new-game-screen.md §12`): the paper under the map, the faces, and the
    /// one filled button.
    /// </summary>
    private static void Title(Theme theme, Font header)
    {
        // ⭐ The title's items (A180, `title-screen-art.md §2`): the heading face at 22, ink; under the pointer a faint rubric
        // wash and rubric words; with the keyboard on it a painted rubric stroke under the word (A242 — A180's was a straight
        // 2 px line across the box) and rubric words; pressed, the theme's swash.
        theme.SetTypeVariation(UiLook.TitleItem, "Button");
        theme.SetFont("font", UiLook.TitleItem, header);
        theme.SetFontSize("font_size", UiLook.TitleItem, 22);
        StyleBoxFlat Box(Color fill, Color edge, int bottom)
        {
            var box = new StyleBoxFlat { BgColor = fill, BorderColor = edge, BorderWidthBottom = bottom, DrawCenter = fill.A > 0f };
            box.SetCornerRadiusAll(3);
            box.ContentMarginLeft = 12;
            box.ContentMarginRight = 12;
            box.ContentMarginTop = 6;
            box.ContentMarginBottom = 6;
            return box;
        }

        theme.SetStylebox("normal", UiLook.TitleItem, Box(Colors.Transparent, Colors.Transparent, 0));
        theme.SetStylebox("disabled", UiLook.TitleItem, Box(Colors.Transparent, Colors.Transparent, 0));
        theme.SetStylebox("hover", UiLook.TitleItem, Box(Rubric with { A = 0.10f }, Colors.Transparent, 0));
        theme.SetStylebox("focus", UiLook.TitleItem, TitleStroke(5f));
        foreach (string colour in new[] { "font_hover_color", "font_focus_color", "font_hover_pressed_color", "font_pressed_color" })
        {
            theme.SetColor(colour, UiLook.TitleItem, RubricInk);
        }

        theme.SetColor("font_color", UiLook.TitleItem, Ink);

        // ⭐ The primary (A242, `logo.md §9`; Joe, of the wax: "i kind of hate the button after sitting with it for a while",
        // then "A, red words"): an item written larger and always in red, as a scribe marks the line that matters; the stroke
        // under it thicker. The seal above stays the page's only wax.
        theme.SetTypeVariation(UiLook.TitlePrimary, UiLook.TitleItem);
        theme.SetFontSize("font_size", UiLook.TitlePrimary, 28);
        theme.SetColor("font_color", UiLook.TitlePrimary, RubricInk);
        theme.SetStylebox("focus", UiLook.TitlePrimary, TitleStroke(9f));
    }

    /// <summary>
    /// The title's focus: the painted swash in a band this tall, every band's top 9 px above the item's foot, so a thin one is
    /// no lower under its word than the thick — the title fits it to each word (<c>TitleScreen.StrokeUnder</c>).
    /// </summary>
    private static PaintedPatch TitleStroke(float band)
    {
        // Whole, no fixed ends, so the scale only picks the filter: at 4 it reads no mipmaps (PaintedPatch, A119) and stays sharp —
        // at 0.25 the GPU took a half-size copy for the length and the stroke went soft (A242's first capture).
        PaintedPatch stroke = PaintedPatch.Make(Tex("controls/underline.png"), 4f, Vector4.Zero, new Vector4(12, 6, 12, 6));
        stroke.Band = band;
        stroke.Outset = new Vector4(0, 9f - band, 0, band - 9f);
        return stroke;
    }

    /// <summary>
    /// A new thing's mark (A272): the title's red swash across the button's foot.
    /// </summary>
    private static PaintedPatch NewStroke()
    {
        PaintedPatch stroke = PaintedPatch.Make(Tex("controls/underline.png"), 0.25f, new Vector4(24, 0, 24, 0), new Vector4(6, 4, 6, 4));
        stroke.Band = NewStrokeBand;
        return stroke;
    }

    /// <summary>The new mark's band, logical px.</summary>
    internal const float NewStrokeBand = 4f;

    private static PenFrame Framed(StyleBoxFlat? box, Color line, int width) => new()
    {
        Box = box, Line = line, LineWidth = width, ContentMarginLeft = 18, ContentMarginRight = 18, ContentMarginTop = 9, ContentMarginBottom = 9,
    };

    private static void NewValley(Theme theme)
    {
        string t = UiLook.Type;

        // The floor where the window shows past the valley's edge: the sheets' paper base (A124), never black.
        theme.SetStylebox("backdrop", t, new StyleBoxFlat { BgColor = Paper });

        // Joe's pick (A147, "All as recommended"): the words in Cardo, a book face that reads at 16 px — plain capitals,
        // lining figures; Grenze Gotisch, the game's body face, on the title and the three headings only. This screen
        // only: the game's windows keep A120's pair. SIL OFL, its licence in fonts/Cardo/.
        theme.SetFont("reading_font", t, GD.Load<FontFile>("res://fonts/Cardo/Cardo-Regular.ttf"));
        theme.SetFont("blackletter", t, theme.DefaultFont);

        // ⭐ The one primary button, the new valley's Found (A242, `logo.md §9`; Joe: "Yes, build both"): filled rubric with a
        // thin pen line inside its edge; paper words (6.4 : 1 on the rubric, 8.5 held). Focus is the pen line at full strength,
        // drawn over the state. (The wax, A224, is gone: it copied the seal and was the loudest thing on the page.)
        theme.SetTypeVariation(UiLook.PrimaryButton, "Button");
        foreach ((string state, Color fill, float edge, float line) in new[]
        {
            ("normal", Rubric, 1f, 0.55f), ("hover", Rubric.Lightened(0.08f), 1f, 0.55f), ("pressed", RubricInk, 1f, 0.55f),
            ("hover_pressed", RubricInk, 1f, 0.55f), ("disabled", Rubric with { A = 0.45f }, 0.45f, 0.25f),
        })
        {
            var box = new StyleBoxFlat { BgColor = fill, BorderColor = RubricInk with { A = edge } };
            box.SetBorderWidthAll(2);
            box.SetCornerRadiusAll(2);
            theme.SetStylebox(state, UiLook.PrimaryButton, Framed(box, PaperWords with { A = line }, 1));
        }

        theme.SetStylebox("focus", UiLook.PrimaryButton, Framed(null, PaperWords, 2));

        foreach (string colour in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
        {
            theme.SetColor(colour, UiLook.PrimaryButton, PaperWords);
        }

        theme.SetColor("font_disabled_color", UiLook.PrimaryButton, PaperWords with { A = 0.7f });
        theme.SetFontSize("font_size", UiLook.PrimaryButton, 20);

        // ---- the sliders (today Godot's grey): a thin ink groove, darker where it is set, an ink disc to hold ----
        // (The bar's painted groove was tried first and read as nothing on the sheet at 1280.) ⚠️ Reaches the only other
        // sliders, the grass lab's (§12.2).
        theme.SetStylebox("slider", "HSlider", Groove(Ink with { A = 0.28f }));
        theme.SetStylebox("grabber_area", "HSlider", Groove(Ink with { A = 0.7f }));
        theme.SetStylebox("grabber_area_highlight", "HSlider", Groove(Ink with { A = 0.7f }));
        theme.SetIcon("grabber", "HSlider", InkDisc(Ink));
        theme.SetIcon("grabber_highlight", "HSlider", InkDisc(Lapis));
    }

    private static StyleBoxFlat Groove(Color ink)
    {
        var groove = new StyleBoxFlat { BgColor = ink, ContentMarginTop = 1.5f, ContentMarginBottom = 1.5f };
        groove.SetCornerRadiusAll(2);
        return groove;
    }

    /// <summary>A slider's grip: a 14 px disc of ink, its edge softened over a pixel, a paper glint off-centre.</summary>
    private static ImageTexture InkDisc(Color ink)
    {
        const int size = 14;
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        var centre = new Vector2((size - 1) / 2f, (size - 1) / 2f);
        float radius = (size / 2f) - 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x, y).DistanceTo(centre);
                float a = Mathf.Clamp(radius - d + 0.5f, 0f, 1f);
                Color c = new Vector2(x, y).DistanceTo(centre - new Vector2(2f, 2f)) < 1.6f ? ink.Lerp(Paper, 0.35f) : ink;
                image.SetPixel(x, y, c with { A = a });
            }
        }

        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>What a theme alone restyles: the controls the game makes and never skins itself.</summary>
    private static void DefaultTypes(Theme theme)
    {
        PaintedPatch slip = PaintedPatch.Make(Tex("chrome/slip.png"), 0.5f, new Vector4(20, 16, 20, 16), new Vector4(10, 8, 10, 8));

        foreach (string type in new[] { "Label", "LineEdit", "SpinBox", "TooltipLabel" })
        {
            theme.SetColor("font_color", type, Ink);
        }

        theme.SetColor("default_color", "RichTextLabel", Ink);
        theme.SetStylebox("panel", "PopupPanel", slip);
        theme.SetStylebox("panel", "PopupMenu", slip);
        theme.SetStylebox("panel", "TooltipPanel", slip);

        // ---- buttons: ink words, lapis when held (hud.md §10); a faint wash under the pointer — a Button's own skins are the oak's plaques ----
        var flat = new StyleBoxEmpty { ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 4, ContentMarginBottom = 4 };
        var hover = new StyleBoxFlat { BgColor = Ink with { A = 0.07f }, ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 4, ContentMarginBottom = 4 };
        hover.SetCornerRadiusAll(3);
        foreach (string type in new[] { "Button", "CheckBox", "CheckButton", "OptionButton", "MenuButton" })
        {
            if (type != "Button")
            {
                theme.SetStylebox("normal", type, flat);
                theme.SetStylebox("hover", type, hover);
                theme.SetStylebox("pressed", type, flat);
                theme.SetStylebox("hover_pressed", type, hover);
                theme.SetStylebox("disabled", type, flat);
            }

            theme.SetStylebox("focus", type, new StyleBoxEmpty());
            theme.SetColor("font_color", type, Ink);
            theme.SetColor("font_hover_color", type, Ink);
            theme.SetColor("font_pressed_color", type, Lapis);
            theme.SetColor("font_hover_pressed_color", type, Lapis);
            theme.SetColor("font_focus_color", type, Ink);
            theme.SetColor("font_disabled_color", type, InkMuted with { A = 0.6f });
            theme.SetColor("icon_normal_color", type, Colors.White);
        }

        // A name that is a link (the person's page, D1146): in lapis — a word that goes somewhere — and ink under the pointer.
        theme.SetColor("font_color", "LinkButton", Lapis);
        theme.SetColor("font_hover_color", "LinkButton", Ink);
        theme.SetColor("font_pressed_color", "LinkButton", Ink);
        theme.SetColor("font_focus_color", "LinkButton", Lapis);

        // ---- the checkbox: an inked ring; a lapis wax seal when ticked (A102; lapis since hud.md §10, A216) ----
        Texture2D Box(string name) => SizedTexture.Of(Tex("controls/" + name + ".png"), 14, 14);
        foreach (string type in new[] { "CheckBox", "CheckButton" })
        {
            theme.SetIcon("unchecked", type, Box("checkbox"));
            theme.SetIcon("checked", type, Box("checkbox-ticked-lapis"));
            theme.SetIcon("unchecked_disabled", type, Box("checkbox-disabled"));
            theme.SetIcon("checked_disabled", type, Box("checkbox-ticked-lapis-disabled"));
        }

        // ---- a card's pin (hud.md §8.3): the painted pushpin, its head lapis when pinned (A217) ----
        theme.SetIcon("pin", UiLook.Type, Box("pin"));
        theme.SetIcon("pin_hover", UiLook.Type, Box("pin-hover"));
        theme.SetIcon("pin_pinned", UiLook.Type, Box("pin-pinned-lapis"));

        theme.SetIcon("arrow", "OptionButton", SizedTexture.Of(Tex("controls/dropdown-arrow.png"), 10, 6));
        var field = new StyleBoxFlat { BgColor = new Color("#f3e6c8"), BorderColor = Ink with { A = 0.4f } };
        field.SetBorderWidthAll(1);
        field.SetCornerRadiusAll(2);
        field.SetContentMarginAll(4);
        theme.SetStylebox("normal", "OptionButton", field);
        theme.SetStylebox("normal", "LineEdit", field);
        var fieldFocus = (StyleBoxFlat)field.Duplicate();
        fieldFocus.BorderColor = Ink with { A = 0.75f };
        theme.SetStylebox("focus", "LineEdit", fieldFocus);
        theme.SetColor("font_placeholder_color", "LineEdit", FieldHint);
        // The ✕ that clears a box (A612): inked, and lapis held, as a button's word is; Godot has no colour of its own for the pointer
        // over it. Unset, it was near-white on the cream: 1.06 and 1.17 : 1.
        theme.SetColor("clear_button_color", "LineEdit", Ink);
        theme.SetColor("clear_button_color_pressed", "LineEdit", Lapis);
        theme.SetColor("caret_color", "LineEdit", Ink);
        theme.SetColor("selection_color", "LineEdit", Ink with { A = 0.2f });
        theme.SetColor("font_selected_color", "LineEdit", Ink); // Godot's white read at 1.83 : 1 on the selection's tan (A614)

        // ---- menus ----
        theme.SetColor("font_color", "PopupMenu", Ink);
        theme.SetColor("font_hover_color", "PopupMenu", Ink);
        theme.SetColor("font_disabled_color", "PopupMenu", InkMuted with { A = 0.6f });
        theme.SetStylebox("hover", "PopupMenu", hover);

        // ---- the scrollbars: a faint inked groove (the grabber is the oak's walnut) ----
        theme.SetStylebox("scroll", "VScrollBar", PaintedPatch.Make(Tex("controls/scroll-track.png"), 0.25f, new Vector4(0, 12, 0, 12), new Vector4(3, 3, 3, 3)));

        // ---- the rules ----
        theme.SetStylebox("separator", "HSeparator", PaintedPatch.Make(Tex("controls/rule-h.png"), 0.25f, new Vector4(16, 0, 16, 0), new Vector4(0, 1, 0, 1)));
        theme.SetStylebox("separator", "VSeparator", PaintedPatch.Make(Tex("controls/rule-v.png"), 0.25f, new Vector4(0, 16, 0, 16), new Vector4(1, 0, 1, 0)));

        // ---- the roster ----
        theme.SetStylebox("panel", "Tree", new StyleBoxEmpty());
        theme.SetColor("font_color", "Tree", Ink);
        theme.SetColor("font_selected_color", "Tree", Ink);
        theme.SetColor("title_button_color", "Tree", InkMuted);
        theme.SetColor("guide_color", "Tree", Ink with { A = 0.15f });
        var picked = new StyleBoxFlat { BgColor = Ink with { A = 0.10f } };
        theme.SetStylebox("selected", "Tree", picked);
        theme.SetStylebox("selected_focus", "Tree", picked);
        theme.SetStylebox("cursor", "Tree", new StyleBoxEmpty());
        theme.SetStylebox("cursor_unfocused", "Tree", new StyleBoxEmpty());
        theme.SetStylebox("title_button_normal", "Tree", new StyleBoxEmpty());
        theme.SetStylebox("title_button_hover", "Tree", hover);
        theme.SetStylebox("title_button_pressed", "Tree", new StyleBoxEmpty());
    }
}
