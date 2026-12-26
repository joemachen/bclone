using Godot;
using static Kith.Game.Inks;

namespace Kith.Game;

/// <summary>
/// ⭐ The windows' small marks in pen strokes (A643, Joe's <i>"A for all"</i>, sheet 24): the ✕, the − and the +, a window's grip, its fold
/// arrow, the quill that renames, a store list's tick. Each is one white painting (<c>textures/ui/controls/mark-*.png</c>) tinted by where
/// it stands — ink on paper, cream on wood — and by its state.
/// </summary>
/// <remarks>
/// The site still writes the character: it is the button's word, which the probes and the keyboard read, and what the button is measured
/// by, so no row grew by a pixel. It is never seen (<see cref="UiLook.WarningMark"/>'s way). ⚠️ A button whose word is not one of these
/// (a store list's · and –) has its word written in the same ink.
/// </remarks>
internal static class PenMarks
{
    private const string Worn = "pen_mark", OnWood = "pen_wood", Over = "pen_over";

    /// <summary>Every colour a button writes its word in.</summary>
    private static readonly string[] WordInks =
        { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color", "font_hover_pressed_color", "font_disabled_color" };

    /// <summary>The painting a typed mark stands for, or null for a word.</summary>
    internal static string? NameOf(string word) => word switch
    {
        "✕" => "mark_x",
        "−" => "mark_minus",
        "+" => "mark_plus",
        "⠿" or "⋮⋮" => "mark_grip",
        "✎" => "mark_quill",
        "✓" => "mark_tick",
        _ => null,
    };

    /// <summary>A mark's inks: at rest, under the pointer, held, and when it cannot be pressed.</summary>
    internal static (Color Plain, Color Over, Color Held, Color Off) InksOn(bool wood) => wood
        ? (OakLook.Cream, Colors.White, OakLook.LapisOnBand, OakLook.CreamDim with { A = 0.5f })
        : (Ink, RubricInk, Lapis, InkDim with { A = 0.5f });

    /// <summary>A grip is quieter than what can be pressed.</summary>
    private const float GripAlpha = 0.7f;

    /// <summary>Whether this button or grip has its painting.</summary>
    internal static bool IsWorn(Control control) => control.HasMeta(Worn);

    /// <summary>Paint a button's mark over its typed one, on paper or on wood. Asked twice, the ground is the later one's.</summary>
    internal static void On(Button button, bool wood)
    {
        button.SetMeta(OnWood, wood);
        foreach (string ink in WordInks)
        {
            button.AddThemeColorOverride(ink, Colors.Transparent);
        }

        if (!IsWorn(button))
        {
            button.SetMeta(Worn, true);
            MarkFace.Over(button, face => Draw(button, face));
        }
    }

    /// <summary>Paint a grip that is a label.</summary>
    internal static void On(Label grip, bool wood)
    {
        grip.SetMeta(OnWood, wood);
        grip.AddThemeColorOverride("font_color", Colors.Transparent);
        if (IsWorn(grip))
        {
            return;
        }

        grip.SetMeta(Worn, true);
        grip.MouseEntered += () => PointedAt(true);
        grip.MouseExited += () => PointedAt(false);
        MarkFace.Over(grip, face =>
        {
            (Color rest, Color over, _, _) = InksOn((bool)grip.GetMeta(OnWood));
            Put(face, "mark_grip", (bool)grip.GetMeta(Over, false) ? over : rest with { A = GripAlpha }, 0f);
        });

        void PointedAt(bool now)
        {
            grip.SetMeta(Over, now);
            grip.QueueRedraw();
        }
    }

    private static void Draw(Button button, MarkFace face)
    {
        // A held square's face is cream paper (OakLook.Squares), so its mark takes the paper's held ink.
        bool wood = (bool)button.GetMeta(OnWood), pressed = button.GetDrawMode() is BaseButton.DrawMode.Pressed or BaseButton.DrawMode.HoverPressed;
        bool square = button.ThemeTypeVariation == OakLook.SquareVariation || button.ThemeTypeVariation == OakLook.SpeedVariation;
        (Color rest, Color over, Color held, Color off) = InksOn(wood && !(square && pressed));
        string? name = NameOf(button.Text);
        Color ink = button.Disabled ? off
            : pressed ? held
            : button.IsHovered() ? over
            : name == "mark_grip" ? rest with { A = GripAlpha } : rest;

        // The speeds' words stand 2 px over their square's middle and a stepper's mark 1 (A622): theirs do too.
        float up = button.ThemeTypeVariation == OakLook.SpeedVariation ? 2f : button.ThemeTypeVariation == OakLook.StepperVariation ? 1f : 0f;
        if (name is not null)
        {
            Put(face, name, ink, up);
            return;
        }

        Font font = button.GetThemeFont("font");
        int size = button.GetThemeFontSize("font_size");
        Vector2 word = font.GetStringSize(button.Text, HorizontalAlignment.Left, -1, size);
        face.DrawString(font, new Vector2((button.Size.X - word.X) / 2f, ((button.Size.Y - word.Y) / 2f) + font.GetAscent(size)), button.Text, HorizontalAlignment.Left, -1, size, ink);
    }

    /// <summary>A mark's size, logical px.</summary>
    internal static Vector2 SizeOf(string name) => name == "mark_grip" ? new Vector2(10f, 14f) : new Vector2(13f, 13f);

    private static void Put(Control on, string name, Color ink, float up)
    {
        Vector2 size = SizeOf(name);
        UiLook.DrawMark(on, name, new Rect2(((on.Size - size) / 2f) - new Vector2(0f, up), size), ink);
    }

    /// <summary>
    /// A heading that folds what is under it: its arrow painted before its words, down when open, right when folded. ⭐ The button's own
    /// icon, so Godot tints it by the state.
    /// </summary>
    internal static void Fold(Button heading, string words, bool open, bool wood)
    {
        heading.Text = words;
        heading.Icon = UiLook.Mark(open ? "fold_open" : "fold_shut");
        (Color rest, Color over, _, _) = InksOn(wood);
        foreach (string state in new[] { "icon_normal_color", "icon_pressed_color", "icon_focus_color" })
        {
            heading.AddThemeColorOverride(state, rest);
        }

        foreach (string state in new[] { "icon_hover_color", "icon_hover_pressed_color" })
        {
            heading.AddThemeColorOverride(state, over);
        }
    }
}

/// <summary>
/// A sheet over a control that its painted mark is drawn on, redrawn whenever the control is (<see cref="BuildCardFace"/>'s way).
/// </summary>
/// <remarks>
/// ⚠️ NEVER ON THE CONTROL ITSELF. A texture filter belongs to a whole canvas item, whatever order it is asked in: a mark asking for
/// its mipmaps on the button turned them back on for the button's own plaque, which <see cref="PaintedPatch"/> reads without them when
/// it is squashed (A119), and a pale band ran down the middle of every small − and + (A643, seen only in the photographs).
/// </remarks>
internal sealed partial class MarkFace : Control
{
    /// <summary>Whether a control's mark has its own sheet.</summary>
    internal static bool IsOver(Control control) => control.GetChildren(true).OfType<MarkFace>().Any();

    internal static void Over(Control control, Action<MarkFace> paint)
    {
        var face = new MarkFace { MouseFilter = MouseFilterEnum.Ignore };
        face.SetAnchorsPreset(LayoutPreset.FullRect);
        control.AddChild(face, false, InternalMode.Back);
        control.Draw += face.QueueRedraw;
        face.Draw += () => paint(face);
    }
}
