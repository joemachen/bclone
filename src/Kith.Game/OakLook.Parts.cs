using Godot;
using static Kith.Game.Inks;

namespace Kith.Game;

/// <summary>
/// ⭐ The windows' small parts, painted (A643–, Joe's <i>"A for all"</i>, sheets 19 to 30; <c>specs/awaiting-paint.md §5</c>): sliders, boxes,
/// a list's marks, the pen marks, the share bars, the Records' and Lore's pieces, what a card's building stands on, the red button.
/// </summary>
/// <remarks>Painted in Photoshop, <c>D:\Projects\brushes\window-parts\ps\parts.jsx</c>, at four times their logical size.</remarks>
internal static partial class OakLook
{
    /// <summary>Every painting here that is asked for by its role (<see cref="UiLook.Mark"/>), its file and its master's size — the probe holds each to it.</summary>
    internal static readonly (string Role, string File, int Width, int Height)[] Painted =
    {
        ("mark_x", "controls/mark-x", 56, 56), ("mark_minus", "controls/mark-minus", 56, 56), ("mark_plus", "controls/mark-plus", 56, 56),
        ("mark_grip", "controls/mark-grip", 40, 56), ("mark_quill", "controls/mark-quill", 56, 56), ("mark_tick", "controls/mark-tick", 56, 56),
        ("mark_pause", "controls/mark-pause", 56, 56), ("owed", "controls/owed", 56, 56),
        ("person_villager", "icons/people/villager", 64, 88), ("person_child", "icons/people/child", 64, 88), ("person_elder", "icons/people/elder", 64, 88),
        ("light_working", "controls/light", 32, 32), ("light_stopped", "controls/light-stopped", 32, 32),
        ("ring_ground", "records/ring-ground", 144, 144), ("records_flourish", "records/flourish", 560, 56), ("records_hair", "records/hairline", 512, 16),
        ("soul_man", "records/soul-man", 36, 88), ("soul_woman", "records/soul-woman", 36, 88), ("soul_child", "records/soul-child", 36, 88),
        ("unmet_building", "records/unmet-building", 184, 184), ("unmet_field", "records/unmet-field", 184, 184),
        ("standing_secure", "records/standing-secure", 72, 72), ("standing_exposed", "records/standing-exposed", 72, 72),
        ("standing_lost", "records/standing-lost", 72, 72), ("standing_unknown", "records/standing-unknown", 72, 72),
        ("lore_tick", "lore/tick", 72, 56), ("lore_tick_risk", "lore/tick-risk", 72, 56), ("lore_rings", "lore/rings", 72, 48),
        ("picture_ground", "picture/ground", 1120, 480), ("picture_plot", "picture/plot", 256, 256), ("picture_frame_up", "picture/frame-up", 256, 256),
        ("title_rule", "title/rule", 560, 56), ("valley_paper", "screens/valley-paper", 512, 512),
    };

    /// <summary>A slider's stud and a fold arrow, logical px a side.</summary>
    internal const float StudSide = 20f, FoldSide = 12f;

    /// <summary>The share bars' height, logical px: a person's tool, coat and skills, and Lore's (6 and 5 until A643: a trough needs its lip).</summary>
    internal const float ShareBarTall = 10f, LoreBarTall = 8f;

    private static void SmallParts(Theme theme)
    {
        string t = UiLook.Type;
        foreach ((string role, string file, int _, int _) in Painted)
        {
            theme.SetIcon(role, t, Tex(file + ".png"));
        }

        theme.SetIcon("portrait_ring", t, GD.Load<Texture2D>(VisitorPortrait.PenWork)); // the penwork every portrait wears
        theme.SetIcon("fold_open", t, SizedTexture.Of(Tex("controls/fold-open.png"), FoldSide, FoldSide));
        theme.SetIcon("fold_shut", t, SizedTexture.Of(Tex("controls/fold-shut.png"), FoldSide, FoldSide));

        PaintedPatch Patch(string file, Vector4 fixedEnds, Vector4 room) => PaintedPatch.Make(Tex(file + ".png"), 0.25f, fixedEnds, room);

        // ---- the sliders: a groove carved in oak, gold where it is set, a bronze stud; held, the stud's face goes lapis (UiLook.Slider) ----
        var ends = new Vector4(16, 0, 16, 0);
        var groove = new Vector4(0, 4, 0, 4);
        theme.SetStylebox("slider", "HSlider", Patch("controls/slider-groove", ends, groove));
        theme.SetStylebox("grabber_area", "HSlider", Patch("controls/slider-set", ends, groove));
        theme.SetStylebox("grabber_area_highlight", "HSlider", Patch("controls/slider-set", ends, groove));
        foreach ((string icon, string type, string file) in new[]
        {
            ("grabber", "HSlider", "slider-stud"), ("grabber_highlight", "HSlider", "slider-stud-hover"),
            ("grabber_disabled", "HSlider", "slider-stud-off"), ("slider_held", t, "slider-stud-held"),
        })
        {
            theme.SetIcon(icon, type, SizedTexture.Of(Tex("controls/" + file + ".png"), StudSide, StudSide));
        }

        // ---- text and drop-down boxes: an inked box on paler paper, lapis while it is written in or open ----
        StyleBox Field(string state) => Patch("controls/field" + state, new Vector4(24, 20, 24, 20), new Vector4(5, 4, 5, 4));
        foreach ((string state, string type, string file) in new[]
        {
            ("normal", "LineEdit", ""), ("focus", "LineEdit", "-held"), ("read_only", "LineEdit", "-off"),
            ("normal", "OptionButton", ""), ("hover", "OptionButton", "-hover"), ("pressed", "OptionButton", "-held"),
            ("hover_pressed", "OptionButton", "-held"), ("disabled", "OptionButton", "-off"),
        })
        {
            theme.SetStylebox(state, type, Field(file));
        }

        theme.SetColor("font_uneditable_color", "LineEdit", InkDim with { A = 0.6f });

        // ---- the chosen one in a drop-down list: the checkbox's ring and lapis seal ----
        foreach (string kind in new[] { "", "radio_" })
        {
            foreach ((string state, string file) in new[] { ("checked", "checkbox-ticked-lapis"), ("unchecked", "checkbox") })
            {
                theme.SetIcon(kind + state, "PopupMenu", SizedTexture.Of(Tex("controls/" + file + ".png"), 14, 14));
                theme.SetIcon(kind + state + "_disabled", "PopupMenu", SizedTexture.Of(Tex("controls/" + file + "-disabled.png"), 14, 14));
            }
        }

        // ---- the arrows beside a number: one white painting each, inked by its state (Godot's own were white on the pale paper) ----
        foreach (string way in new[] { "up", "down" })
        {
            Texture2D arrow = SizedTexture.Of(Tex("controls/number-" + way + ".png"), 12, 8);
            foreach ((string state, Color ink) in NumberInks)
            {
                theme.SetIcon(way + state, "SpinBox", arrow);
                theme.SetColor(way + state + "_icon_modulate", "SpinBox", ink);
            }

            // Its ink says it is pointed at or held; Godot laid a grey slab behind it as well.
            foreach (string state in new[] { "", "_hovered", "_pressed", "_disabled" })
            {
                theme.SetStylebox(way + "_background" + state, "SpinBox", new StyleBoxEmpty());
            }
        }

        // ---- the share bars: a trough inked in the paper, green paint in it ----
        foreach ((string role, string native, string file) in new[] { ("bar_track", "background", "bar-trough"), ("bar_fill", "fill", "bar-paint") })
        {
            StyleBox bar = Patch("controls/" + file, ends, Vector4.Zero);
            theme.SetStylebox(role, t, bar);
            theme.SetStylebox(native, "ProgressBar", bar);
        }

        // ---- the Records' plate; Lore's bracket and the ring round the chosen box ----
        theme.SetStylebox("records_plate", t, Patch("records/plate", new Vector4(24, 24, 24, 24), Vector4.Zero));
        theme.SetStylebox("lore_bracket", t, Patch("lore/bracket", ends, Vector4.Zero));
        theme.SetStylebox("lore_chosen", t, Patch("lore/chosen", new Vector4(24, 24, 24, 24), Vector4.Zero));

        // ---- Found: the red button painted; its focus stays the pen line over it ----
        foreach ((string state, string file, float alpha) in new[]
        {
            ("normal", "", 1f), ("hover", "-hover", 1f), ("pressed", "-held", 1f), ("hover_pressed", "-held", 1f), ("disabled", "", 0.5f),
        })
        {
            PaintedPatch found = Patch("controls/found" + file, new Vector4(40, 40, 40, 40), new Vector4(18, 9, 18, 9));
            found.Modulate = Colors.White with { A = alpha };
            theme.SetStylebox(state, UiLook.PrimaryButton, found);
        }
    }

    /// <summary>A number's arrow in each of its states, on the paper: a stepper's inks.</summary>
    internal static readonly (string State, Color Ink)[] NumberInks =
        { ("", Ink), ("_hover", RubricInk), ("_pressed", Lapis), ("_disabled", InkDim with { A = 0.45f }) };
}
