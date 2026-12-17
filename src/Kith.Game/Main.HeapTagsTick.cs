using Godot;
using Kith.Sim.Config;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>heap tags tick:</c> line (A518, <c>specs/heap-tags.md §6</c>; Joe: <i>"it's a settings toggle on/off for all of the
/// 'resources on the ground' alerts. yes, lets do that."</i>). Both states, through the tick's own <c>Toggled</c>, never the map's
/// switch: on by default and built on; ticked, a posed pile under the leaves is given its tag; cleared, none; a settings file that
/// says off is read as off, and the founding's own comes back on.
/// </remarks>
public partial class Main
{
    private string TheHeapTagsAreThePlayers()
    {
        var faults = new List<string>();
        if (!TickRow(HeapTagsToggle).Default)
        {
            faults.Add("its row is off by default (want on, so a full store's overflow can be found)");
        }

        if (_viewToggles.Find(t => t.Key == HeapTagsToggle) is not (_, _, CheckBox box, _))
        {
            return "[widths] heap tags tick: ⛔ no tick in Settings";
        }

        bool was = box.ButtonPressed;
        if (!was || !_map.HeapTagsShown)
        {
            faults.Add($"at a founding the tick is {(was ? "on" : "off")} and the map {(_map.HeapTagsShown ? "draws" : "hides")} the tags (want both on)");
        }

        var piles = new List<(GroundStack, Rect2)>
        {
            (new GroundStack { Position = new GridPos(3, 0), Goods = Goods.Roots, Amount = 741 }, new Rect2(100, 100, 20, 14)),
        };
        int Tags() => _map.HeapTagsToDraw(piles, _ => true).Count;
        try
        {
            box.ButtonPressed = true;
            int on = Tags();
            box.ButtonPressed = false;
            int off = Tags();
            bool mapOff = !_map.HeapTagsShown;
            box.ButtonPressed = true;
            int onAgain = Tags();
            if (on != 1 || onAgain != 1)
            {
                faults.Add($"ticked, {on} tags and {onAgain} ticked again for one hidden pile (want 1)");
            }

            if (off != 0 || !mapOff)
            {
                faults.Add($"cleared, {off} tags and the map {(mapOff ? "hides" : "draws")} them (want none)");
            }

            PlayerSettings now = CaptureSettings();
            if (!now.Toggles.TryGetValue(HeapTagsToggle, out bool captured) || !captured)
            {
                faults.Add("the settings file is not written with the tick");
            }

            var toggles = new Dictionary<string, bool>(now.Toggles, StringComparer.Ordinal) { [HeapTagsToggle] = false };
            ApplySettings(now with { Toggles = toggles });
            bool readOff = !box.ButtonPressed && !_map.HeapTagsShown && Tags() == 0;
            ApplySettings(now);
            if (!readOff || !box.ButtonPressed || !_map.HeapTagsShown)
            {
                faults.Add("a settings file that says off is not read as off, or the way back is not on");
            }
        }
        finally
        {
            box.ButtonPressed = was;
        }

        return faults.Count == 0
            ? "[widths] heap tags tick: ✅ on by default and built on; ticked a pile under the leaves has its tag, cleared it has none and the map draws none; written to the settings file, a file that says off read as off, and back on"
            : $"[widths] heap tags tick: ⛔ {string.Join("; ", faults)}";
    }
}
