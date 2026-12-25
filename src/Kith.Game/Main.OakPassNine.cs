using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The <c>oak look:</c> line's pass 9 (A622), Joe's notes from Hollowmere (2026-12-24): the professions' − and + on the bare paper, as much to
/// click as the squares were; the name lower and the date higher on the sign; the speeds' words, the pause's bars and the goods' <i>+</i> raised
/// on their squares and in one line; the build bar's centrepiece the village's sign's own; the log's filters moved in to its line of beads.
/// </summary>
public partial class Main
{
    /// <summary>The middle of a label's capitals or figures, from the top of a line <paramref name="tall"/> high, logical px: 0.34 of its size over the baseline.</summary>
    private static float InkMiddle(Label words, float tall)
    {
        Font face = words.GetThemeFont("font");
        int size = words.GetThemeFontSize("font_size");
        return ((tall - (face.GetAscent(size) + face.GetDescent(size))) / 2f) + face.GetAscent(size) - (0.34f * size);
    }

    private string TheOakPassNineStands(Theme parchment, Theme oak, System.Collections.Generic.List<string> faults)
    {
        string t = UiLook.Type;

        // ---- the − and +: no skin, the square's room in all, every state's ink read on the window's paper; none in the parchment ----
        StyleBox Of(string state, string variation) => oak.GetStylebox(state, variation);
        static Vector2 Room(StyleBox b) => new(b.GetMargin(Side.Left) + b.GetMargin(Side.Right), b.GetMargin(Side.Top) + b.GetMargin(Side.Bottom));
        string[] states = { "normal", "hover", "pressed", "hover_pressed", "disabled" };
        if (parchment.HasStylebox("normal", OakLook.StepperVariation)
            || states.Any(s => Of(s, OakLook.StepperVariation) is not StyleBoxEmpty || !Room(Of(s, OakLook.StepperVariation)).IsEqualApprox(Room(Of(s, OakLook.SquareVariation)))))
        {
            faults.Add("a − or + has a skin, or not the square's room to click, or the parchment has one");
        }

        double read = double.MaxValue, off = double.MaxValue;
        if (oak.GetStylebox("panel", t) is PaintedPatch window && OakPixels(window.Texture) is { } sheet)
        {
            Color paper = sheet.GetPixel(sheet.GetWidth() / 2, sheet.GetHeight() / 2) with { A = 1f };
            foreach ((string state, Color ink) in OakLook.StepperInks)
            {
                double ratio = OakRatio(paper.Lerp(ink with { A = 1f }, ink.A), paper);
                if (state == "font_disabled_color")
                {
                    off = ratio;
                }
                else
                {
                    read = System.Math.Min(read, ratio);
                }

                if (!oak.GetColor(state, OakLook.StepperVariation).IsEqualApprox(ink))
                {
                    faults.Add($"a stepper's {state} is not its ink");
                }
            }
        }

        bool told = OakLook.StepperInks.Where(i => i.State is "font_color" or "font_hover_color" or "font_pressed_color" or "font_disabled_color").Select(i => i.Ink).Distinct().Count() == 4;
        if (read < 4.5 || off < 2.0 || off > read || !told)
        {
            faults.Add($"a stepper's marks read {read:F2}:1 and {off:F2}:1 when off, told apart {told}");
        }

        // ---- the speeds' words raised, their squares no taller; the crest the sign's, its foot on the tray's rail ----
        StyleBox speed = Of("normal", OakLook.SpeedVariation), square = Of("normal", OakLook.SquareVariation);
        float raised = (speed.GetMargin(Side.Bottom) - speed.GetMargin(Side.Top)) / 2f;
        if (!Mathf.IsEqualApprox(raised, 3f) || !Mathf.IsEqualApprox(Room(speed).Y, Room(square).Y))
        {
            faults.Add($"a speed's word is raised {raised:F1} px in {Room(speed).Y:F0} of room (want 3 in the square's {Room(square).Y:F0})");
        }

        float foot = (60f * OakTray.CrestScale) - OakTray.CrestRise; // the acanthus's foot is 60 of its 72 master px down
        (float alike, float warm, float light) = CrestAgainstTheSign(oak);
        if (foot < 8f || foot > 12f || alike < 0.88f || warm > 0.08f || light is < 0.15f or > 0.45f)
        {
            faults.Add($"the build bar's crest is {alike:P0} the sign's shape, {warm:F2} warmer than grey, {light:F2} light, its foot {foot:F1} px down on the tray (want its shape, in iron: under 0.08 and 0.15 to 0.45; 8 to 12, the top rail)");
        }

        if (!UiLook.IsOak)
        {
            return $"the − and + on the paper {read:F1}:1, {off:F1}:1 off; the speeds' words 3 px up; the bar's crest {alike:P0} the sign's shape, in iron";
        }

        // ---- worn: the steppers, every one ----
        var steppers = _professionsPanel.FindChildren("*", nameof(Button), true, false).OfType<Button>().Where(b => b.Text is "−" or "+").ToList();
        if (steppers.Count < 2 || steppers.Any(b => b.ThemeTypeVariation != OakLook.StepperVariation || b.HasThemeColorOverride("font_color")))
        {
            faults.Add($"of the professions' {steppers.Count} − and +, {steppers.Count(b => b.ThemeTypeVariation != OakLook.StepperVariation)} are not on the bare paper");
        }

        // ---- worn: the sign ----
        string sign = "no sign";
        if (_oakBoards is { } boards)
        {
            // In the sign's own px, by the ink: a capital's middle and the date's figures', not their lines' (which hold the room under them).
            Label name = boards.Sign.TheName;
            PanelContainer ribbon = boards.Sign.Ribbon;
            float band = ribbon.Position.Y + (OakSign.BandFrom * OakBoards.RibbonScale), bandFoot = band + (OakSign.BandTall * OakBoards.RibbonScale);
            float nameInk = name.Position.Y + InkMiddle(name, name.Size.Y), dateInk = ribbon.Position.Y + boards.Sign.DateFace.Position.Y + InkMiddle(boards.Sign.TheDate, boards.Sign.DateFace.Size.Y);
            float nameOff = nameInk - ((OakSign.WoodTop + band) / 2f), dateOff = dateInk - ((band + bandFoot) / 2f);
            sign = $"the name {nameOff:+0.0;-0.0;0} px off the middle of its wood, the date {dateOff:+0.0;-0.0;0} off its band's";
            if (Mathf.Abs(nameOff) > 1.5f || dateOff is > -0.5f or < -2f)
            {
                faults.Add($"on the sign, {sign} (want the name within 1.5, the date 0.5 to 2 over)");
            }

            // ---- worn: one line for the speeds' words, the pause's bars and the goods' + ----
            static float Across(Control c, float y) => (c.GetGlobalTransform() * new Vector2(0f, y)).Y / c.GetGlobalTransform().Scale.Y;
            static float WordMiddle(Button b)
            {
                StyleBox s = b.GetThemeStylebox("normal");
                return Across(b, (s.GetMargin(Side.Top) + b.Size.Y - s.GetMargin(Side.Bottom)) / 2f);
            }

            Button more = boards.Goods.FindChildren("*", nameof(Button), true, false).OfType<Button>().First(b => b.Text == "+");
            Button pause = _speedButtons[0].Button;
            float words = WordMiddle(_speedButtons[1].Button), plus = WordMiddle(more), bars = Across(pause, PauseMiddle(pause).Y);
            if (Mathf.Abs(plus - words) > 1.01f || Mathf.Abs(bars - words) > 1.51f || _speedButtons.Skip(1).Any(s => s.Button.GetParent() == pause.GetParent() && Mathf.Abs(WordMiddle(s.Button) - words) > 0.51f))
            {
                faults.Add($"the speeds' words stand at {words:F1}, the pause's bars at {bars:F1}, the goods' + at {plus:F1} (want one line)");
            }
        }

        // ---- worn: the log's filters from the line of beads, and inside the log whatever its width ----
        var chips = _villageLogPanel.FindChildren("*", nameof(CheckBox), true, false).OfType<CheckBox>().ToList();
        Rect2 log = _villageLog.GetGlobalRect();
        float scale = _villageLog.GetGlobalTransform().Scale.X;
        float line = log.Position.X + (OakAlert.RuleX * scale), left = chips.Min(c => c.GetGlobalRect().Position.X), right = chips.Max(c => c.GetGlobalRect().End.X);
        float widest = chips.Max(c => c.GetCombinedMinimumSize().X) + OakAlert.RuleX;
        if (Mathf.Abs(left - line) > 1.01f || right > log.End.X + 0.5f || widest > DefaultPanelWidth * 0.5f)
        {
            faults.Add($"the log's filters start at {left:F0} and end at {right:F0}, the beads' line at {line:F0}, the log to {log.End.X:F0}; the widest with its indent {widest:F0}");
        }

        return $"{steppers.Count} − and + on the bare paper {read:F1}:1, {off:F1}:1 off; {sign}; the speeds, the pause and the goods' + in one line; the bar's crest the sign's; the filters from the beads' line";
    }

    /// <summary>The bar's crest against the sign's (Joe: <i>"just the same design"</i>, <i>"wrought iron color"</i>): the share of their paint
    /// that is on both, how much warmer than grey its metal is, and how light.</summary>
    private static (float Alike, float Warm, float Light) CrestAgainstTheSign(Theme oak)
    {
        if (OakPixels(oak.GetIcon("crest", UiLook.Type)) is not { } bar || OakPixels(oak.GetIcon("sign_crest", UiLook.Type)) is not { } sign || bar.GetSize() != sign.GetSize())
        {
            return (0f, 1f, 0f);
        }

        int both = 0, either = 0, metal = 0;
        float warm = 0f, light = 0f;
        for (int y = 0; y < bar.GetHeight(); y++)
        {
            for (int x = 0; x < bar.GetWidth(); x++)
            {
                Color a = bar.GetPixel(x, y), b = sign.GetPixel(x, y);
                both += a.A > 0.5f && b.A > 0.5f ? 1 : 0;
                either += a.A > 0.5f || b.A > 0.5f ? 1 : 0;
                if (a.A > 0.9f)
                {
                    metal++;
                    warm += a.R - a.B;
                    light += a.Luminance;
                }
            }
        }

        return (both / (float)System.Math.Max(1, either), warm / System.Math.Max(1, metal), light / System.Math.Max(1, metal));
    }
}
