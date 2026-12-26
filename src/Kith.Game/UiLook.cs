using Kith.Sim.Logging;
using Godot;

namespace Kith.Game;

/// <summary>
/// The look's one door (<c>ui-art.md §4</c>, §9.3 step 1, A110): every skin and colour the interface draws with — the
/// panels, the cards, the pills and bars, the text's roles, the states' colours, the log's — <b>asked for here by
/// name</b>, and answered from the theme's <see cref="Type"/> entries (<see cref="OakLook"/>).
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>A name the look does not have is a fault said out loud</b>, never a quiet stand-in: it is kept in <see cref="Missing"/>, written
/// to the game's errors once, and drawn in magenta. The probe's <c>ui theme:</c> asks for every one.
/// </para>
/// <para>
/// <b>Text is tinted through <see cref="Tint"/></b>, never by setting <c>Modulate</c> at the site: the words are ink, and a multiply
/// cannot lighten ink or turn it amber. <see cref="TintOf"/> reads it back for the two sites that keep a state in the colour.
/// </para>
/// <para>
/// Skins are made once a theme and kept (CLAUDE.md's rule — a card is re-skinned every refresh). <see cref="Use"/>
/// changes the theme, and the kept ones are let go with it.
/// </para>
/// </remarks>
internal static class UiLook
{
    /// <summary>The theme type every entry is looked up under.</summary>
    internal const string Type = "KithLook";

    private static Theme? _worn;
    private static Theme? _lent;
    private static readonly Dictionary<string, StyleBox> Kept = new();
    private static readonly HashSet<string> Unnamed = new(StringComparer.Ordinal);

    /// <summary>The room <see cref="FrameWidth"/> reckons a window's or a card's words had before the painted frames, logical px a side (A113).</summary>
    private const int PlainInside = 6;

    /// <summary>What a name the look does not have is drawn in: a colour nobody painted.</summary>
    internal static readonly Color Unpainted = Colors.Magenta;

    /// <summary>The theme the look reads: the one <see cref="Wear"/> put on at start, unless <see cref="Use"/> lends another for a while.</summary>
    private static Theme Theme =>
        _lent ?? _worn ?? throw new InvalidOperationException("The look was asked before it was put on: LookLoader, the autoload, puts it on before any window.");

    /// <summary>Put the look on — once, at start, before any window is built.</summary>
    internal static void Wear(Theme theme)
    {
        _worn = theme;
        PutBack();
    }

    /// <summary>Read from this theme for a while — the probe's; <see cref="PutBack"/> ends it.</summary>
    internal static void Use(Theme theme)
    {
        _lent = theme;
        Kept.Clear();
        Unnamed.Clear();
    }

    /// <summary>The look the game wears again.</summary>
    internal static void PutBack()
    {
        _lent = null;
        Kept.Clear();
        Unnamed.Clear();
    }

    /// <summary>Every name asked for that the look does not have, since the look was put on (or lent) — for the probe.</summary>
    internal static IReadOnlyCollection<string> Missing => Unnamed;

    /// <summary>Say once that the look has no <paramref name="name"/>.</summary>
    private static void Miss(string name)
    {
        if (Unnamed.Add(name) && _lent is null)
        {
            GD.PushError($"[Kith] the look has no \"{name}\"");
        }
    }

    private static Color Named(string name)
    {
        if (Theme.HasColor(name, Type))
        {
            return Theme.GetColor(name, Type);
        }

        Miss(name);
        return Unpainted;
    }

    /// <summary>A painted skin by its role — a window's sheet, a board of the strip (<c>board</c>, <c>sign_body</c>), an alert's frame.</summary>
    internal static StyleBox Skin(string name)
    {
        if (Theme.HasStylebox(name, Type))
        {
            return Theme.GetStylebox(name, Type);
        }

        Miss(name);
        return new StyleBoxFlat { BgColor = Unpainted };
    }

    /// <summary>A painted mark by its role — a card's pin, normal, under the pointer and pinned (<c>hud.md §8.3</c>, A217), a seal, the dial.</summary>
    internal static Texture2D Mark(string name)
    {
        if (Theme.HasIcon(name, Type))
        {
            return Theme.GetIcon(name, Type);
        }

        Miss(name);
        return new PlaceholderTexture2D { Size = new Vector2(16, 16) };
    }

    private static Font Face(string name)
    {
        if (Theme.HasFont(name, Type))
        {
            return Theme.GetFont(name, Type);
        }

        Miss(name);
        return ThemeDB.FallbackFont;
    }

    /// <summary>A colour of a painted part by its role: <c>sign_text</c>, <c>sign_edge</c>, <c>initial_ink</c>, <c>bar_text</c>.</summary>
    internal static Color Ink(string role) => Named(role);

    // ---------------------------------------------------------------
    //  The text's roles
    // ---------------------------------------------------------------

    /// <summary>The theme type variations a look gives its header face (A120): a label's, a button's.</summary>
    internal const string HeaderLabel = "HeaderLabel";

    internal const string HeaderButton = "HeaderButton";

    /// <summary>The theme type variation of a screen's one primary button — the new valley's <i>Found</i> (A147).</summary>
    internal const string PrimaryButton = "PrimaryButton";

    /// <summary>The title screen's items (A180): the heading face, the rubric under the pointer and the keyboard.</summary>
    internal const string TitleItem = "TitleItem";

    /// <summary>The title screen's one primary item (A180; A242: <see cref="TitleItem"/> larger and always in red).</summary>
    internal const string TitlePrimary = "TitlePrimary";

    /// <summary>The face words are read in on the new-valley screen (A147, Joe's Cardo).</summary>
    internal static Font ReadingFace => Face("reading_font");

    /// <summary>The blackletter for the new-valley screen's title and headings, and the title's name (A147).</summary>
    internal static Font Blackletter => Face("blackletter");

    /// <summary>
    /// ⭐ An amount in lining figures (<c>hud.md §12</c>, D881; call 7): set in the reading face, Cardo, whose 0 is a 0 —
    /// Grenze Gotisch's old-style 0 reads as <i>o</i>. For amounts on their own (the strip, <c>more ▾</c>, the stock
    /// limits, the professions' numbers, the build queue's columns, the dev bar); figures inside a sentence stay in the
    /// body face.
    /// </summary>
    internal static void Figures(Control control) => control.AddThemeFontOverride("font", ReadingFace);

    /// <summary>
    /// Mark this label or button as a header — a window's title, a card's, a card's section head — set in the header
    /// face (A120, Joe's Metamorphous).
    /// </summary>
    internal static void Header(Control control) =>
        control.ThemeTypeVariation = control is Button ? HeaderButton : HeaderLabel;

    /// <summary>Text as it is — the untinted state a tint goes back to.</summary>
    internal static Color Text => Named("text");

    /// <summary>Quiet text: a label, a unit, a hint.</summary>
    internal static Color Faint => Named("text_faint");

    /// <summary>A secondary line that still has to be read: a tool's uses, a coat, wear.</summary>
    internal static Color Soft => Named("text_soft");

    /// <summary>A screen's under-line: the new game's notes, the pause screen's where.</summary>
    internal static Color Hint => Named("text_hint");

    /// <summary>What is there but not for now: a log filter off, the frame counter, a tech card not reached.</summary>
    internal static Color Dim => Named("text_dim");

    /// <summary>A handle's dots.</summary>
    internal static Color Ghost => Named("text_ghost");

    /// <summary>The tech tree's names.</summary>
    internal static Color Strong => Named("text_strong");

    // ---------------------------------------------------------------
    //  The states
    // ---------------------------------------------------------------

    /// <summary>Working, met, fine — the card's light and the bars' fill.</summary>
    internal static Color Working => Named("working");

    /// <summary>Stopped, unmet, wanting — the amber that says something needs a look.</summary>
    internal static Color Stopped => Named("stopped");

    /// <summary>A warning, not yet a harm — W6's <i>Plain diet</i> (A314, `sickbed-art.md §4`): ochre, between working and stopped.</summary>
    internal static Color Warned => Named("warned");

    /// <summary>The edge of the card being worked with.</summary>
    internal static Color SelectedEdge => Named("selected_edge");

    /// <summary>A gift owed — the free library, smithy or town hall, and an untried building, in the bar.</summary>
    internal static Color Owed => Named("owed");

    /// <summary>The bar's tab that is held open.</summary>
    internal static Color Held => Named("held");

    /// <summary>New, until clicked (hud.md §8.3, D880): the word in red (A272).</summary>
    internal static Color New => Named("new");

    /// <summary>The red stroke under a new thing (A272).</summary>
    internal static StyleBox NewStroke => Skin("new_stroke");

    /// <summary>A refusal or a failure said in words: a save that failed, a valley that will not found.</summary>
    internal static Color Refused => Named("refused");

    /// <summary>A save that worked.</summary>
    internal static Color Saved => Named("saved");

    /// <summary>A tech the village knows.</summary>
    internal static Color Known => Named("known");

    /// <summary>The tech tree's lines between cards.</summary>
    internal static Color TreeEdge => Named("tree_edge");

    /// <summary>An empty cell or a bar's unfilled track.</summary>
    internal static Color Empty => Named("empty");

    /// <summary>The log's day stamp.</summary>
    internal static Color Stamp => Named("stamp");

    /// <summary>The new-game preview's mark where the village will be founded.</summary>
    internal static Color FoundingMark => Named("founding_mark");

    /// <summary>The screen behind the pause sheet.</summary>
    internal static Color PauseShade => Named("pause_shade");

    /// <summary>What a log category reads as (Joe: <i>"deaths, important events in colors, general info in white"</i>).</summary>
    internal static Color Log(LogCategory category) => category switch
    {
        LogCategory.Death => Named("log_death"),
        LogCategory.Life => Named("log_life"),
        LogCategory.Discovery => Named("log_discovery"),
        LogCategory.Warning => Named("log_warning"),
        LogCategory.Building => Named("log_building"),
        LogCategory.Season => Named("log_season"),
        _ => Named("log_ordinary"),
    };

    // ---------------------------------------------------------------
    //  Tinting text
    // ---------------------------------------------------------------

    /// <summary>
    /// Give this text (or control) a role's colour — the one way a site tints: a label's or a button's font colour, since a multiply
    /// cannot lighten ink or turn it amber; anything else, a multiply.
    /// </summary>
    internal static void Tint(CanvasItem item, Color colour)
    {
        switch (item)
        {
            case Label label:
                label.AddThemeColorOverride("font_color", colour);
                break;
            case Button button:
                button.AddThemeColorOverride("font_color", colour);
                button.AddThemeColorOverride("font_pressed_color", colour);
                button.AddThemeColorOverride("font_hover_pressed_color", colour);
                button.AddThemeColorOverride("font_focus_color", colour);
                break;
            case RichTextLabel text:
                text.AddThemeColorOverride("default_color", colour);
                break;
            default:
                item.Modulate = colour;
                break;
        }
    }

    /// <summary>The colour <see cref="Tint"/> last gave it.</summary>
    internal static Color TintOf(CanvasItem item) => item switch
    {
        Label or Button => ((Control)item).GetThemeColor("font_color"),
        RichTextLabel text => text.GetThemeColor("default_color"),
        _ => item.Modulate,
    };

    /// <summary>A whole thing faded, not tinted: the tech tree's card not yet seen.</summary>
    internal static Color Fade => Named("fade");

    // ---------------------------------------------------------------
    //  The skins
    // ---------------------------------------------------------------

    /// <summary>A window's sheet: the walnut frame.</summary>
    internal static StyleBox Panel() => Skin("panel");

    /// <summary>
    /// ⭐ The small boxes on the map (Joe, asked what they should sit on: <i>"Oak card frame"</i>, A632): the build bar's flyouts, a tool's
    /// options, the loading words, the new valley's strip and its veil's words — a card's own slim frame. A tooltip and a pop-up list keep the paper slip.
    /// </summary>
    internal static StyleBox SmallBox() => Card(false);

    /// <summary>The walnut frame round words with no dark head over them — the build bar's info card: room at the top as at the foot (A632).</summary>
    internal static StyleBox PanelWithNoHead() => Skin("panel_no_head");

    /// <summary>
    /// How much wider a window (<paramref name="card"/> false) or a card is than its words' room and a plain 6 px a side, so the words
    /// keep their room inside the painted frame (Joe, A113: <i>"A, frames add width"</i>); a card's title face wants
    /// <see cref="OakLook.CardTitleRoom"/> besides.
    /// </summary>
    internal static float FrameWidth(bool card)
    {
        StyleBox skin = card ? Card(false) : Panel();
        return Mathf.Max(0f, skin.ContentMarginLeft + skin.ContentMarginRight - (2 * PlainInside)) + (card ? OakLook.CardTitleRoom : 0f);
    }

    /// <summary>A tech tree card in its state — <c>known</c>, <c>insight</c>, <c>fogged</c>.</summary>
    internal static StyleBox TechCard(string state) => Skin("tech_" + state);

    /// <summary>
    /// A card's frame, selected or not; <paramref name="margin"/> above zero gives it that much room inside (a
    /// person's, D432). Kept: a card is re-skinned on every refresh.
    /// </summary>
    internal static StyleBox Card(bool selected, int margin = 0)
    {
        string key = $"card:{selected}:{margin}";
        if (Kept.TryGetValue(key, out StyleBox? kept))
        {
            return kept;
        }

        StyleBox skin = Skin(selected ? "card_selected" : "card");
        if (margin > PlainInside)
        {
            // A painted card's room is its chrome's (clear of the frame and the bead); a person's gets what it asks over a plain
            // card's 6 on top of that, not in place of it.
            float extra = margin - PlainInside;
            var roomier = (StyleBox)skin.Duplicate();
            roomier.ContentMarginLeft = skin.ContentMarginLeft + extra;
            roomier.ContentMarginRight = skin.ContentMarginRight + extra;
            roomier.ContentMarginTop = skin.ContentMarginTop + extra;
            roomier.ContentMarginBottom = skin.ContentMarginBottom + extra;
            skin = roomier;
        }

        Kept[key] = skin;
        return skin;
    }

    /// <summary>A need's pill — <i>Fed</i>, <i>Warm</i>, <i>Housed</i> — met or not.</summary>
    internal static StyleBox Pill(bool met) => Skin(met ? "pill_met" : "pill_unmet");

    /// <summary>
    /// ⭐ A need's pill in its third look (A314, Joe's pill 2): a warning that does nothing yet — W6's <i>Plain diet</i>, the year's
    /// heads-up before <i>Run down</i> (which wears <see cref="Pill"/>'s unmet look). Its words take <see cref="Warned"/>.
    /// </summary>
    internal static StyleBox PillWarned() => Skin("pill_warn");

    /// <summary>A painted mark drawn here, in an ink where it is a white one (<see cref="PenMarks"/>), through its mipmaps.</summary>
    internal static void DrawMark(CanvasItem on, string name, Rect2 at, Color? ink = null)
    {
        RenderingServer.CanvasItemSetDefaultTextureFilter(on.GetCanvasItem(), RenderingServer.CanvasItemTextureFilter.LinearWithMipmaps);
        on.DrawTextureRect(Mark(name), at, false, ink ?? Colors.White);
    }

    /// <summary>A painting by its role, standing at a size in a row.</summary>
    internal static TextureRect Picture(string name, float wide, float tall, TextureRect.StretchModeEnum fit = TextureRect.StretchModeEnum.KeepAspectCentered) => new()
    {
        Texture = Mark(name),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = fit,
        CustomMinimumSize = new Vector2(wide, tall),
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>
    /// ⭐ A slider whose stud looks different held than pointed at (A643): Godot draws one icon for both, so the held one is put on
    /// while it is dragged.
    /// </summary>
    internal static void Slider(Slider slider)
    {
        string[] both = { "grabber", "grabber_highlight" }; // the pointer may leave the groove with the stud still in hand
        slider.DragStarted += () =>
        {
            foreach (string icon in both)
            {
                slider.AddThemeIconOverride(icon, Mark("slider_held"));
            }
        };
        slider.DragEnded += _ =>
        {
            foreach (string icon in both)
            {
                slider.RemoveThemeIconOverride(icon);
            }
        };
    }

    /// <summary>A thin bar's track (<paramref name="fill"/> false) or its fill, in the working green.</summary>
    internal static StyleBox Bar(bool fill) => Skin(fill ? "bar_fill" : "bar_track");

    // ---------------------------------------------------------------
    //  The parts put on by hand (alternate-ui.md §3, A577)
    // ---------------------------------------------------------------
    //  ⭐ A flat button draws no skin, and a tint cannot turn a title cream on a band without turning every faint word on the
    //  paper cream: so the parts that are not a role the code already asks are put on here, each at its one site.

    /// <summary>
    /// Row 3, a window's head: the dark band drawn behind the row (<paramref name="head"/>) — its height the row's, whatever the
    /// face — the title and its fold arrow in cream, the grip a paler cream, the ✕ a dark square (row 6).
    /// </summary>
    internal static void WindowHead(Control head, Control grip, Control title, Button close)
    {
        StyleBox band = Skin("header_band");
        head.Draw += () => head.DrawStyleBox(band, new Rect2(Vector2.Zero, head.Size));
        head.QueueRedraw();
        OnTheBand(title, faint: false);
        OnTheBand(grip, faint: true);
        if (title is Button)
        {
            // the title under the pointer (A596): the look's own colour, not the button's dark ink, which the band swallows
            Color hover = Named("head_hover");
            title.AddThemeColorOverride("font_hover_color", hover);
            title.AddThemeColorOverride("font_hover_pressed_color", hover);
        }

        Square(close);
        switch (grip)
        {
            case Button button:
                PenMarks.On(button, wood: true);
                break;
            case Label dots:
                PenMarks.On(dots, wood: true);
                break;
        }
    }

    /// <summary>Words on a head's dark band: the title's cream, or the grip's paler one.</summary>
    internal static void OnTheBand(Control words, bool faint) => Tint(words, Named(faint ? "head_ghost" : "head_text"));

    /// <summary>Row 4: a window's tab, painted, held or not.</summary>
    internal static void Tab(Button tab)
    {
        tab.Flat = false;
        tab.ThemeTypeVariation = OakLook.TabVariation;
    }

    /// <summary>Row 6: a small button — a speed, a − or +, a window's ✕ — a dark square.</summary>
    internal static void Square(Button button)
    {
        button.Flat = false;
        button.ThemeTypeVariation = OakLook.SquareVariation;
        button.RemoveThemeColorOverride("font_color"); // its mark is the square's cream, not the paper's ink
        if (PenMarks.NameOf(button.Text) is not null)
        {
            PenMarks.On(button, wood: true);
        }
    }

    /// <summary>A − or a + beside a number in a list: the mark alone on the paper (A622).</summary>
    internal static void Stepper(Button button)
    {
        button.Flat = false;
        button.ThemeTypeVariation = OakLook.StepperVariation;
        PenMarks.On(button, wood: false);
    }

    /// <summary>
    /// Row 9: a good's warning — the ⚠ the site writes stays the label's text (the probe and the tooltip read it), drawn as the
    /// wax badge with its <i>!</i>.
    /// </summary>
    internal static void WarningMark(Label mark)
    {
        Texture2D badge = Mark("badge");
        Color bang = Named("badge_mark");
        mark.AddThemeColorOverride("font_color", Colors.Transparent);
        mark.Draw += () =>
        {
            if (mark.Text.Length == 0)
            {
                return;
            }

            float side = Mathf.Min(mark.Size.X, mark.Size.Y) - 2f;
            var at = new Rect2((mark.Size.X - side) / 2f, (mark.Size.Y - side) / 2f, side, side);
            mark.DrawTextureRect(badge, at, false);
            Font font = mark.GetThemeFont("font");
            int size = Mathf.RoundToInt(side * 0.7f);
            float wide = font.GetStringSize("!", HorizontalAlignment.Left, -1, size).X;
            mark.DrawString(font, new Vector2(at.GetCenter().X - (wide / 2f), at.GetCenter().Y + (size * 0.34f)), "!", HorizontalAlignment.Left, -1, size, bang);
        };
    }

    /// <summary>
    /// Row 11: a log filter as a chip — tinted by its category (<paramref name="colour"/>, washed toward the paper) when on, its
    /// outline when off; the words ink when on, faint when off.
    /// </summary>
    internal static void Chip(CheckBox filter, Color colour)
    {
        filter.Flat = false;
        filter.ThemeTypeVariation = OakLook.ChipVariation;
        var on = (PaintedPatch)Theme.GetStylebox("pressed", OakLook.ChipVariation).Duplicate();
        on.Modulate = colour.Lerp(Inks.Paper, 0.6f);
        filter.AddThemeStyleboxOverride("pressed", on);
        filter.AddThemeStyleboxOverride("hover_pressed", on);
        foreach (string state in new[] { "font_pressed_color", "font_hover_pressed_color" })
        {
            filter.AddThemeColorOverride(state, Text);
        }

        foreach (string state in new[] { "font_color", "font_hover_color" })
        {
            filter.AddThemeColorOverride(state, Faint);
        }
    }

    /// <summary>The floor behind the title screen and the new-game screen: the paper's own colour.</summary>
    internal static StyleBoxFlat Backdrop() => (StyleBoxFlat)Skin("backdrop");

    /// <summary>The pause screen's sheet.</summary>
    internal static StyleBox PauseSheet() => Skin("pause_sheet");
}
