using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The <c>oak look:</c> line's pass 7 (A596), Joe's play-test at <c>e825cea6</c>: every board on paper but the name's sign; the
/// pause screen in a window's walnut frame; a window's title under the pointer in the band's lapis, never the button's dark ink. Each
/// asked of the parchment too, where none of it may show.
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
        bool anyHover = title.HasThemeColorOverride("font_hover_color");
        foreach (Node node in new Node[] { head, grip, title, close })
        {
            node.Free();
        }

        string pause = FileOf(UiLook.PauseSheet());
        if (!UiLook.TopBoards)
        {
            if (anyHover || pause == "window_plain.png")
            {
                faults.Add($"the parchment wears the oak's pass 7: a title's hover {anyHover}, the pause sheet {pause}");
            }

            return "in the parchment the pause on its sheet, the titles' hover its own";
        }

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

        string speeds = _oakBoards is { } dressed ? FileOf(dressed.Speeds.GetThemeStylebox("panel")) : "no boards";
        if (speeds != "board.png" || !UiLook.TintOf(_speedLabel).IsEqualApprox(UiLook.Stopped))
        {
            faults.Add($"the speeds' board is {speeds}, STOPPED tinted {UiLook.TintOf(_speedLabel).ToHtml()}, not the paper's board and its rubric");
        }

        return $"the speeds on {speeds} with STOPPED in the rubric, the pause framed in {pause}, a title under the pointer in the lapis, {_oakAlerts.Count} alerts' heads indented {OakAlert.HeadIndent}";
    }
}
