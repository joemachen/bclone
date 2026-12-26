using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>The windows' small parts (A643), on the probe's <c>oak look:</c>, <c>title:</c> and <c>new game:</c> lines.</remarks>
public partial class Main
{
    /// <summary>
    /// Every small part its painting, at its master's size and mipmapped; every mark in every window and on a card painted over its
    /// typed character, which is unseen; a slider held not the slider pointed at; a share's paint green; a card's light its bead.
    /// </summary>
    private string TheSmallPartsArePainted(Theme oak, List<string> faults)
    {
        string t = UiLook.Type;
        static string FileOf(GodotObject? part)
        {
            Texture2D? texture = part switch { PaintedPatch patch => patch.Texture, SizedTexture sized => sized.Source, Texture2D plain => plain, _ => null };
            return texture?.ResourcePath.Replace("res://textures/ui/", string.Empty).Replace(".png", string.Empty) ?? "nothing";
        }

        // ---- asked for by role ----
        foreach ((string role, string file, int wide, int high) in OakLook.Painted)
        {
            Texture2D? painting = oak.HasIcon(role, t) ? oak.GetIcon(role, t) : null;
            if (FileOf(painting) != file || painting!.GetWidth() != wide || painting.GetHeight() != high || painting.GetImage()?.HasMipmaps() != true)
            {
                faults.Add($"{role} is {FileOf(painting)} {painting?.GetWidth()}x{painting?.GetHeight()}, not {file} {wide}x{high} with mipmaps");
            }
        }

        // ---- worn by Godot's own controls, state by state ----
        (string Type, string Item, string File)[] boxes =
        {
            ("HSlider", "slider", "slider-groove"), ("HSlider", "grabber_area", "slider-set"), ("HSlider", "grabber_area_highlight", "slider-set"),
            ("LineEdit", "normal", "field"), ("LineEdit", "focus", "field-held"), ("LineEdit", "read_only", "field-off"),
            ("OptionButton", "normal", "field"), ("OptionButton", "hover", "field-hover"), ("OptionButton", "pressed", "field-held"), ("OptionButton", "disabled", "field-off"),
            ("ProgressBar", "background", "bar-trough"), ("ProgressBar", "fill", "bar-paint"),
            (UiLook.PrimaryButton, "normal", "found"), (UiLook.PrimaryButton, "hover", "found-hover"), (UiLook.PrimaryButton, "pressed", "found-held"), (UiLook.PrimaryButton, "disabled", "found"),
        };
        foreach ((string type, string item, string file) in boxes)
        {
            string worn = FileOf(oak.HasStylebox(item, type) ? oak.GetStylebox(item, type) : null);
            if (worn != "controls/" + file)
            {
                faults.Add($"a {type}'s {item} is {worn}, not {file}");
            }
        }

        (string Type, string Item, string File)[] icons =
        {
            ("HSlider", "grabber", "slider-stud"), ("HSlider", "grabber_highlight", "slider-stud-hover"), ("HSlider", "grabber_disabled", "slider-stud-off"),
            ("PopupMenu", "radio_checked", "checkbox-ticked-lapis"), ("PopupMenu", "radio_unchecked", "checkbox"), ("PopupMenu", "checked", "checkbox-ticked-lapis"), ("PopupMenu", "unchecked", "checkbox"),
            ("SpinBox", "up", "number-up"), ("SpinBox", "up_hover", "number-up"), ("SpinBox", "down", "number-down"), ("SpinBox", "down_pressed", "number-down"),
        };
        foreach ((string type, string item, string file) in icons)
        {
            string worn = FileOf(oak.HasIcon(item, type) ? oak.GetIcon(item, type) : null);
            if (worn != "controls/" + file)
            {
                faults.Add($"a {type}'s {item} is {worn}, not {file}");
            }
        }

        foreach ((string state, Color ink) in OakLook.NumberInks)
        {
            if (!oak.GetColor("up" + state + "_icon_modulate", "SpinBox").IsEqualApprox(ink) || !oak.GetColor("down" + state + "_icon_modulate", "SpinBox").IsEqualApprox(ink))
            {
                faults.Add($"a number's arrows{state} are not in their ink");
            }
        }

        if (new[] { "up", "down" }.Any(way => oak.GetStylebox(way + "_background_hovered", "SpinBox") is not StyleBoxEmpty || oak.GetStylebox(way + "_background_pressed", "SpinBox") is not StyleBoxEmpty))
        {
            faults.Add("a number's arrow has a slab behind it");
        }

        // ---- a slider: pointed at, held, let go ----
        var slider = new HSlider();
        AddChild(slider);
        UiLook.Slider(slider);
        string over = FileOf(slider.GetThemeIcon("grabber_highlight"));
        slider.EmitSignal(Godot.Slider.SignalName.DragStarted);
        string held = FileOf(slider.GetThemeIcon("grabber_highlight")), heldAway = FileOf(slider.GetThemeIcon("grabber"));
        slider.EmitSignal(Godot.Slider.SignalName.DragEnded, false);
        string after = FileOf(slider.GetThemeIcon("grabber_highlight"));
        slider.Free();
        if ((over, held, heldAway, after) != ("controls/slider-stud-hover", "controls/slider-stud-held", "controls/slider-stud-held", "controls/slider-stud-hover"))
        {
            faults.Add($"a slider pointed at wears {over}, held {held} and {heldAway}, let go {after}");
        }

        // ---- a share's paint is green by its own pixels (it was white, meant to be tinted and never was) ----
        Color middle = OakPixels((UiLook.Bar(fill: true) as PaintedPatch)?.Texture) is { } paint ? paint.GetPixel(paint.GetWidth() / 2, paint.GetHeight() / 2) : Colors.White;
        if (middle.G < middle.R + 0.1f || middle.G < middle.B + 0.1f || middle.A < 0.6f)
        {
            faults.Add("a share bar's paint is not green");
        }

        // ---- every mark in the windows, and on a store's card with its people and its list ----
        int marks = MarksPainted(this, faults, "the windows");
        if (_loop.World.TheCart is StoreBuilding cart)
        {
            OpenCard(new CardSubject(CardKind.Store, cart.Id));
            Card open = _selectedCard!;
            string bead = FileOf(open.Light.Texture);
            if (bead is not ("controls/light" or "controls/light-stopped"))
            {
                faults.Add($"a card's light is {bead}");
            }

            marks += MarksPainted(open.Panel, faults, "a card");
            CloseCard(open);
        }
        else
        {
            faults.Add("no cart to open a card on for its marks");
        }

        return $"{OakLook.Painted.Length + boxes.Length + icons.Length} small parts each its painting, {marks} typed marks painted over, a slider held not one pointed at";
    }

    /// <summary>How many of the buttons and labels under <paramref name="root"/> stand for a mark; each that is not painted, or whose character is seen too, is a fault.</summary>
    private static int MarksPainted(Node root, List<string> faults, string where)
    {
        int seen = 0;
        foreach (Control control in root.FindChildren("*", nameof(Control), true, false).OfType<Control>())
        {
            string? word = control switch { Button button => button.Text, Label label => label.Text, _ => null };
            if (word is null || PenMarks.NameOf(word) is null)
            {
                continue;
            }

            seen++;
            if (!PenMarks.IsWorn(control) || control.GetThemeColor("font_color").A > 0f)
            {
                faults.Add($"in {where}, a {word} is typed, not painted ({control.GetPath()})");
            }
            else if (!MarkFace.IsOver(control))
            {
                faults.Add($"in {where}, a {word} is drawn on its own button, whose plaque it blurs ({control.GetPath()})");
            }
        }

        return seen;
    }
}
