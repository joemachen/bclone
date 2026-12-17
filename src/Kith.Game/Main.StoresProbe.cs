using Godot;
using Kith.Sim.Config;

namespace Kith.Game;

/// <summary>The probe's <c>stores:</c> line (D1260).</summary>
public partial class Main
{
    /// <summary>
    /// <c>stores:</c> (D1260, Joe: <i>"the stores list is too tall for the window"</i>) — every good's row shown at once, the
    /// window fits the screen above the tool bar and its last row is in the scroll: on the probe's own window at the dial's
    /// setting, and on the smallest screen the game lays out on (the project's 1280 × 800) at the dial's 100 % and its
    /// largest. ⚠️ Joe's 2000 × 1070 is no separate case: the game keeps 800 high and widens (seen in a window, 1495 × 800),
    /// so the smallest screen's height is his.
    /// </summary>
    /// <remarks>
    /// ⛔ The window's height is measured, not taken from <see cref="FitTheStoresScroll(Vector2?)"/>'s own sum: what the
    /// panel wants with the scroll fitted, drawn at the dial's scale, against the screen less the bar and the two edges.
    /// Everything posed is put back — the rows' visibility, the dial, the fit.
    /// </remarks>
    private string TheStoresFitTheScreen()
    {
        if (_stockLimitsScroll is null || _stockLimitsTable is null || _stockLimitsBody is null)
        {
            return "[widths] stores: ⛔ the Stores window has no scroll";
        }

        var faults = new List<string>();

        // Every good's row, as a village that knows them all would have it.
        var wereShown = new List<bool>(_goodRows.Count);
        foreach ((_, Control[] cells) in _goodRows)
        {
            wereShown.Add(cells[0].Visible);
            foreach (Control cell in cells)
            {
                cell.Visible = true;
            }
        }

        // And every group's heading over them (D1272).
        var headsShown = _goodHeads.ConvertAll(h => h.Head[0].Visible);
        foreach ((Control[] head, _) in _goodHeads)
        {
            foreach (Control cell in head)
            {
                cell.Visible = true;
            }
        }

        if (_stockLimitsTable.GetChild(_stockLimitsTable.GetChildCount() - 1) is not Control lastCell
            || !_stockLimitsScroll.IsAncestorOf(lastCell))
        {
            faults.Add("the last row is not inside the scroll");
        }

        float dial = _uiScale;
        float table = _stockLimitsTable.GetCombinedMinimumSize().Y;
        var smallest = new Vector2(
            (int)ProjectSettings.GetSetting("display/window/size/viewport_width"),
            (int)ProjectSettings.GetSetting("display/window/size/viewport_height"));
        var screens = new List<(string Name, Vector2 On, float Scale)>
        {
            ("this window", Size, dial),
            ($"{smallest.X:F0}×{smallest.Y:F0} at {PlayerSettings.DefaultUiScalePercent} %", smallest, DrawnScale(PlayerSettings.DefaultUiScalePercent)),
            ($"{smallest.X:F0}×{smallest.Y:F0} at {PlayerSettings.LargestUiScalePercent} %", smallest, DrawnScale(PlayerSettings.LargestUiScalePercent)),
        };

        var said = new List<string>();
        foreach ((string name, Vector2 on, float scale) in screens)
        {
            _uiScale = scale;
            FitTheStoresScroll(on);
            float wants = _stockLimitsPanel.GetCombinedMinimumSize().Y;
            if (!_stockLimitsBody.Visible)
            {
                wants += _stockLimitsBody.GetCombinedMinimumSize().Y + 4f;
            }

            float drawn = wants * scale;
            float room = on.Y - (_toolBarPanel.Size.Y * scale) - (2f * Edge);
            float shows = _stockLimitsScroll.CustomMinimumSize.Y;
            if (drawn > room + 1f)
            {
                faults.Add($"on {name} the window is {drawn:F0} tall in a room of {room:F0}");
            }

            // The last row is reached: the whole list is shown, or the scroll is there to reach it.
            if (shows + 1f < table && _stockLimitsScroll.VerticalScrollMode == ScrollContainer.ScrollMode.Disabled)
            {
                faults.Add($"on {name} the list shows {shows:F0} of {table:F0} and cannot scroll");
            }

            // And it uses the room it has: a list that scrolls stops at the screen, not short of it (the wrapped caption's
            // 80-tall list fitted every screen and showed two rows).
            if (shows + 1f < table && drawn < room - 40f)
            {
                faults.Add($"on {name} the window is {drawn:F0} tall and scrolls with {room:F0} of room");
            }

            said.Add($"{name} {drawn:F0} of {room:F0}{(shows + 1f < table ? ", scrolls" : string.Empty)}");
        }

        // Put back what was posed.
        _uiScale = dial;
        for (int i = 0; i < _goodRows.Count; i++)
        {
            foreach (Control cell in _goodRows[i].Cells)
            {
                cell.Visible = wereShown[i];
            }
        }

        for (int i = 0; i < _goodHeads.Count; i++)
        {
            foreach (Control cell in _goodHeads[i].Head)
            {
                cell.Visible = headsShown[i];
            }
        }

        FitTheStoresScroll();

        return faults.Count == 0
            ? $"[widths] stores: ✅ {(_stockLimitsTable.GetChildCount() / _stockLimitsTable.Columns) - 1} rows and headings, every good shown, the list {table:F0} tall; the window fits above the tool bar on {string.Join("; ", said)}"
            : $"[widths] stores: ⛔ {string.Join("; ", faults)}";
    }
}
