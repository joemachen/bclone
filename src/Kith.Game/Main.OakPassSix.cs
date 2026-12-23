using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ JOE'S SIXTH PASS ON THE OAK, FROM HIS PLAY ON ASHBOURNE AT YEAR 75 (A590, <c>alternate-ui.md §7</c>) — the probe's line for the
/// pieces built in code: the log's chips hugging their words, the season clock clear of the pause and the speeds one width, the alert
/// dragged by its head, People and Professions one height with their bottom corners to drag, and the build queue as wide as the log.
/// The repaints (the build bar's ends, the town's sign) wait on his mocks (A561).
/// </remarks>
public partial class Main
{
    /// <summary>Every log filter in the log's window, by a walk of its nodes.</summary>
    private List<CheckBox> TheLogsChips()
    {
        var chips = new List<CheckBox>();
        var waiting = new Stack<Node>();
        waiting.Push(_villageLogPanel);
        while (waiting.Count > 0)
        {
            Node node = waiting.Pop();
            if (node is CheckBox chip)
            {
                chips.Add(chip);
            }

            foreach (Node child in node.GetChildren())
            {
                waiting.Push(child);
            }
        }

        return chips;
    }

    /// <summary>
    /// ⭐ The <c>oak look:</c> line's sixth pass. In the parchment: the chips flat, the queue its 540, no tabs to size, the alert's head
    /// not a grip — as they were. Worn in the oak: every chip as wide as its word and its even room (a CheckBox keeps room for the widest of its eight icons: all are blanked); the clock's
    /// ring ending in its slot, the row's air before the pause, the five squares one width; each alert's head a grip, its letter B's and level with its words; the two windows
    /// one height, a corner's drag moving both and stopping at four rows, the corners found and the middle not; the queue as wide as the
    /// log and wanting no more. Put back as it was.
    /// </summary>
    private string TheOakPassSixStands(List<string> faults)
    {
        List<CheckBox> chips = TheLogsChips();
        if (!UiLook.TopBoards)
        {
            if (chips.Count == 0 || chips.Any(c => !c.Flat) || _oakTabs.Count != 0 || _oakAlerts.Count != 0)
            {
                faults.Add($"in the parchment the sixth pass touched something: {chips.Count} chips, {chips.Count(c => !c.Flat)} dressed; {_oakTabs.Count} tab rows; {_oakAlerts.Count} alerts dressed");
            }

            return "the sixth pass the oak's alone";
        }

        var said = new List<string>();

        // ---- the chips: each its word and its even room, the word from its left ----
        int loose = 0;
        foreach (CheckBox chip in chips)
        {
            float word = chip.GetThemeFont("font").GetStringSize(chip.Text, HorizontalAlignment.Left, -1, chip.GetThemeFontSize("font_size")).X;
            float wants = chip.GetCombinedMinimumSize().X;
            if (Mathf.Abs(wants - (word + OakLook.ChipRoom.X + OakLook.ChipRoom.Z)) > 1f)
            {
                loose++;
                faults.Add($"the log's \"{chip.Text}\" chip wants {wants:F0} for a {word:F0} word (its room {OakLook.ChipRoom.X:F0} + {OakLook.ChipRoom.Z:F0})");
            }
        }

        // even room at both ends, as Joe asked ("with appropriate margins"), and the theme's chip wearing it
        StyleBox? skin = chips.FirstOrDefault()?.GetThemeStylebox("normal");
        if (OakLook.ChipRoom.X != OakLook.ChipRoom.Z || skin is null
            || Mathf.Abs(skin.GetContentMargin(Side.Left) - OakLook.ChipRoom.X) > 0.5f || Mathf.Abs(skin.GetContentMargin(Side.Right) - OakLook.ChipRoom.Z) > 0.5f)
        {
            faults.Add($"the chips' room is {OakLook.ChipRoom.X:F0} before the word and {OakLook.ChipRoom.Z:F0} after; the chip wears {skin?.GetContentMargin(Side.Left):F0} and {skin?.GetContentMargin(Side.Right):F0}");
        }

        said.Add($"{chips.Count} chips each its word and {OakLook.ChipRoom.X:F0} each side");

        // ---- the clock clear of the pause, the speeds one width ----
        if (_oakBoards is { } boards)
        {
            Button pause = _speedButtons[0].Button;
            Button[] squares = _speedButtons.Select(s => s.Button).Where(s => s.GetParent() == pause.GetParent()).ToArray();
            float ring = boards.Dial.Middle.X + (OakBoards.DialSide / 2f);
            float air = (((Control)pause.GetParent()).Position.X + pause.Position.X) - (boards.Dial.Position.X + ring);
            float[] wide = squares.Select(s => s.Size.X).Distinct().ToArray();
            if (ring > boards.Dial.Size.X + 0.5f || air < 6f - 0.5f || wide.Length != 1 || squares.Length != 5
                || squares.Any(s => s.ThemeTypeVariation != OakLook.SpeedVariation))
            {
                faults.Add($"the clock's ring ends at {ring:F0} in its {boards.Dial.Size.X:F0} slot, {air:F1} before the pause; the {squares.Length} speeds {string.Join("/", wide.Select(w => w.ToString("F0")))} wide");
            }

            said.Add($"the clock {air:F0} clear of the pause, the {squares.Length} speeds {wide.FirstOrDefault():F0} each");
        }
        else
        {
            faults.Add("worn in the oak, no boards to read the clock on");
        }

        // ---- each alert's head a grip ----
        int grips = _oakAlerts.Count(d => d.Initial.GetParent() is HBoxContainer head && head.MouseFilter == MouseFilterEnum.Stop
            && head.MouseDefaultCursorShape == CursorShape.Move && head.GetSignalConnectionList(Control.SignalName.GuiInput).Count > 0);
        if (grips != _oakAlerts.Count || grips == 0)
        {
            faults.Add($"{grips} of {_oakAlerts.Count} alerts' heads take a drag");
        }

        said.Add($"{grips} alerts dragged by their heads");

        // ---- the initial B, its letter and the words on one line (A591, Joe: "so it is all level") ----
        int level = 0;
        foreach (OakAlertDress dress in _oakAlerts)
        {
            float letterLine = (dress.Initial.GetGlobalTransform() * new Vector2(0f, dress.Initial.LetterBaseline)).Y;
            float wordsLine = (dress.TitleFace.GetGlobalTransform() * new Vector2(0f, dress.TitleFace.Baseline)).Y;
            if (Mathf.Abs(letterLine - wordsLine) <= 0.5f && dress.Initial.CustomMinimumSize.X == OakAlert.InitialSide && OakAlert.InitialSide == 46f)
            {
                level++;
            }
            else
            {
                faults.Add($"an alert's letter stands on {letterLine:F1} and its words on {wordsLine:F1}; its square {dress.Initial.CustomMinimumSize.X:F0} (B is 46)");
            }
        }

        said.Add($"{level} alerts' letters level with their words");

        // ---- People and Professions one height; a corner's drag moves both, stopping at four rows ----
        if (_professionsScroll is not null && _oakTabs.Count == 2)
        {
            float? heldWas = _oakPeopleHeight;
            (float, float) Heights()
            {
                return (_rosterPanel.GetCombinedMinimumSize().Y, _professionsPanel.GetCombinedMinimumSize().Y);
            }

            HoldThePeopleHeight(null);
            (float people, float work) = Heights();
            float atFirst = _oakPeopleHeight ?? 0f;
            HoldThePeopleHeight(atFirst + 40f);
            (float peopleTaller, float workTaller) = Heights();
            HoldThePeopleHeight(0f);
            (float peopleShort, float workShort) = Heights();
            float rows = _professionsScroll.GetCombinedMinimumSize().Y;
            HoldThePeopleHeight(heldWas);
            var size = new Vector2(300f, 400f);
            bool corners = OnABottomCorner(new Vector2(4f, 396f), size) && OnABottomCorner(new Vector2(296f, 396f), size)
                && !OnABottomCorner(new Vector2(150f, 396f), size) && !OnABottomCorner(new Vector2(4f, 200f), size)
                && !OnABottomCorner(new Vector2(4f, 404f), size);
            int sizers = new[] { _rosterPanel, _professionsPanel }.Count(w => w.GetSignalConnectionList(Control.SignalName.GuiInput).Count > 0);
            if (Mathf.Abs(people - work) > 0.5f || Mathf.Abs(peopleTaller - workTaller) > 0.5f || Mathf.Abs(peopleTaller - people - 40f) > 0.5f
                || Mathf.Abs(peopleShort - workShort) > 0.5f || Mathf.Abs(rows - OakListFloor) > 0.5f || !corners || sizers != 2)
            {
                faults.Add($"People and Professions stand {people:F0} and {work:F0}; dragged 40 down {peopleTaller:F0} and {workTaller:F0}; dragged up past "
                    + $"the floor {peopleShort:F0} and {workShort:F0}, the trades' list {rows:F0} (floor {OakListFloor:F0}); corners found {corners}; {sizers} windows take a corner's drag");
            }

            said.Add($"People and Professions one height, {people:F0}, a corner's drag moving both and stopping at {OakListFloor:F0} of list");
        }
        else
        {
            faults.Add("worn in the oak, People and Professions have no tabs to size");
        }

        // ---- the build queue as wide as the log, and wanting no more ----
        float queue = _buildQueuePanel.Size.X, queueWants = _buildQueuePanel.GetCombinedMinimumSize().X, log = _villageLogPanel.Size.X;
        if (Mathf.Abs(queue - log) > 0.5f || queueWants > log + 0.5f || _buildQueueGrid.Columns != 4)
        {
            faults.Add($"the build queue is {queue:F0} wide and wants {queueWants:F0}, the log {log:F0}; its grid {_buildQueueGrid.Columns} columns");
        }

        said.Add($"the build queue {queue:F0}, as the log, on two lines a site");
        return string.Join(", ", said);
    }
}
