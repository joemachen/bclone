using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The <c>oak look:</c> line's pass 7 (A596), Joe's play-test at <c>e825cea6</c>: every board on paper but the name's sign; the
/// pause screen in a window's walnut frame; a window's title under the pointer in the band's lapis, never the button's dark ink.
/// </summary>
public partial class Main
{
    private string TheOakPassSevenStands(System.Collections.Generic.List<string> faults)
    {
        static string FileOf(StyleBox? box) => (box as PaintedPatch)?.Texture?.ResourcePath.GetFile() ?? "nothing";

        // the title under the pointer: a head dressed as every window's is, its title's hover colour read back
        var head = new HBoxContainer();
        var grip = new Button { Flat = true };
        var title = new Button { Flat = true };
        var close = new Button { Flat = true };
        UiLook.WindowHead(head, grip, title, close);
        bool lapis = title.HasThemeColorOverride("font_hover_color") && title.GetThemeColor("font_hover_color").IsEqualApprox(OakLook.LapisOnBand)
            && title.GetThemeColor("font_hover_pressed_color").IsEqualApprox(OakLook.LapisOnBand);
        foreach (Node node in new Node[] { head, grip, title, close })
        {
            node.Free();
        }

        string pause = FileOf(UiLook.PauseSheet());
        if (!lapis)
        {
            faults.Add("a window's title under the pointer is not the band's lapis");
        }

        if (pause != "window_plain.png")
        {
            faults.Add($"the pause screen is framed in {pause}, not the window's walnut");
        }

        // the alert's head row indented as built, not only as the paper's pixels allow: its margin read off the live alerts
        foreach (OakAlertDress dress in _oakAlerts)
        {
            if (dress.Initial.GetParent()?.GetParent() is not MarginContainer indent || indent.GetThemeConstant("margin_left") != (int)OakAlert.HeadIndent)
            {
                faults.Add($"an alert's head row is not indented {OakAlert.HeadIndent} from the corner's vine");
            }
        }

        // ---- the countdown (A597): the step's table, the line's spans, each alert's own wired to its first answer, the tick ----
        bool steps = OakAlert.CountDown(1f, 7, true, false, false) == 0.5f && OakAlert.CountDown(0.5f, 7, true, true, false) == 0.5f
            && OakAlert.CountDown(0.3f, 1, false, false, false) == 1f && OakAlert.CountDown(0.1f, OakAlert.CountdownSeconds, true, false, false) == 0f
            && OakAlert.CountDown(0.3f, 1, true, false, true) == 1f;
        if (!steps)
        {
            faults.Add("the countdown does not step as Joe answered (half in 7 s; held while paused; full with the tick cleared or the pointer on it; nothing at its end)");
        }

        string Shown(float left) => string.Join(" ", OakAlert.Spans(left, 640f).Select(s => $"{s.From:F0}-{s.To:F0}"));
        string spans = $"{Shown(1f)}, {Shown(0.5f)}, {Shown(0f)}";
        if (spans != "0-640, 160-480, 292-350")
        {
            faults.Add($"the countdown's line stands {spans}, not 0-640, 160-480 and the sprig 292-350");
        }

        foreach (OakAlertDress dress in _oakAlerts)
        {
            Button first = dress.Panel == _passingPanel ? _passingGood
                : dress.Panel.FindChildren("*", nameof(Button), true, false).OfType<Button>().First(b => b != _seeTheTree && b.GetParent()?.Name != "OakAlertHead");
            if (dress.Countdown.GetParent() != dress.Panel || dress.Countdown.Answer != first)
            {
                faults.Add($"an alert's countdown answers it with {dress.Countdown.Answer.Text}, not its first answer {first.Text}");
            }
        }

        // live: the banner's countdown holds its fade off; a step to the line's end presses the first answer, once, and fills the line again
        if (_oakAlerts.Find(d => d.Panel == _passingPanel) is { } banner)
        {
            ulong untilWas = _passingUntilMsec;
            _passingUntilMsec = 0;
            bool holds = banner.Countdown.HoldTheFade() && _passingUntilMsec > Time.GetTicksMsec();
            _passingUntilMsec = untilWas;
            int pressed = 0;
            void Count() => pressed++;
            banner.Countdown.Answer.Pressed += Count;
            bool half = !banner.Countdown.Step(7, false, true, false) && Mathf.IsEqualApprox(banner.Divider.Left, 0.5f);

            // the pointer on the alert (D1393): half gone, it fills and stays full however long, and starts from full when the pointer leaves
            bool filled = !banner.Countdown.Step(60, false, true, true) && banner.Divider.Left == 1f && pressed == 0;
            bool again = !banner.Countdown.Step(7, false, true, false) && Mathf.IsEqualApprox(banner.Divider.Left, 0.5f);
            bool end = banner.Countdown.Step(7, false, true, false) && pressed == 1 && banner.Divider.Left == 1f;
            banner.Countdown.Answer.Pressed -= Count;
            banner.Countdown.Restart();
            if (!holds || !half || !filled || !again || !end)
            {
                faults.Add($"the banner's countdown: holds its fade {holds}, half its line in 7 s {half}, full under the pointer {filled}, from full when it leaves {again}, answered once at its end {end} ({pressed})");
            }
        }

        faults.AddRange(ThePointerFillsEachLine());

        CheckBox? closes = _viewToggles.Find(v => v.Key == AlertsCloseToggle).Box;
        if (closes is null || !TickRow(AlertsCloseToggle).Default || !closes.Visible || _oakAlerts.Count == 0)
        {
            faults.Add($"the alerts-close tick is {(closes is null ? "missing" : $"shown {closes.Visible}")}, on by default {TickRow(AlertsCloseToggle).Default}");
        }

        string speeds = _oakBoards is { } dressed ? FileOf(dressed.Speeds.GetThemeStylebox("panel")) : "no boards";
        if (speeds != "board.png" || !UiLook.TintOf(_speedLabel).IsEqualApprox(UiLook.Stopped))
        {
            faults.Add($"the speeds' board is {speeds}, STOPPED tinted {UiLook.TintOf(_speedLabel).ToHtml()}, not the paper's board and its rubric");
        }

        return $"the speeds on {speeds} with STOPPED in the rubric, the pause framed in {pause}, a title under the pointer in the lapis, {_oakAlerts.Count} alerts' heads indented {OakAlert.HeadIndent}, each its line a {OakAlert.CountdownSeconds:F0} s countdown to its first answer ({spans}), full under the pointer, the tick on";
    }

    /// <summary>
    /// The pointer over each alert (D1393): its line half gone, a pointer at its middle or just inside a corner fills it at the next step, one
    /// a pixel past any corner lets it run. ⚠️ A headless run has no mouse to move, so the place is handed to the countdown.
    /// </summary>
    private System.Collections.Generic.List<string> ThePointerFillsEachLine()
    {
        var faults = new System.Collections.Generic.List<string>();
        bool tickWas = _oakAlertsClose;
        _oakAlertsClose = true;
        foreach (OakAlertDress dress in _oakAlerts)
        {
            float leftWas = dress.Divider.Left;
            System.Func<Vector2> pointerWas = dress.Countdown.PointerAt;
            Vector2 size = dress.Panel.Size;
            float After(Vector2 at)
            {
                dress.Countdown.PointerAt = () => at;
                dress.Divider.Left = 0.5f;
                dress.Countdown.Step(0.0);
                return dress.Divider.Left;
            }

            int filled = new[] { size / 2f, Vector2.One, size - Vector2.One }.Count(at => After(at) == 1f);
            int left = new[] { -Vector2.One, size + Vector2.One, new Vector2(size.X / 2f, size.Y + 1f) }.Count(at => After(at) == 0.5f);
            dress.Countdown.PointerAt = pointerWas;
            dress.Divider.Left = leftWas;
            if (size.X < 10f || filled != 3 || left != 3)
            {
                faults.Add($"an alert {size.X:F0} × {size.Y:F0} fills its line at {filled} of 3 places on it and leaves it at {left} of 3 off it");
            }
        }

        _oakAlertsClose = tickWas;
        return faults;
    }
}
