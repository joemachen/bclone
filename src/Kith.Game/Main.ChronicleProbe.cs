using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class Main
{
    /// <summary>
    /// <c>chronicle:</c> (`chronicle.md §3.5`, piece 4, D1150) — the column's <i>Chronicle</i> opens the window; People lays every villager
    /// once, the gone among them, a family a box, laid again only when somebody has come or gone; a name to find someone leaves only the names that hold it; a name opens their page; The valley holds a row a
    /// line of the valley's history; the window keeps its width inside the game; a founder's card in Records opens their page; and the
    /// empty valley's banner link opens the Chronicle on The valley.
    /// </summary>
    private string TheChronicleOpens()
    {
        SimWorld world = _loop.World;
        ChronicleWindow w = EnsureTheChronicle();
        PersonPage page = EnsureThePersonPage();
        bool wasOpen = w.Panel.Visible, pageWasOpen = page.Panel.Visible;
        int pageWasShowing = page.Showing;
        var faults = new List<string>();

        // One of the gone, posed for this line alone (the probe's young village has buried nobody yet) and taken out after.
        Villager? anyone = world.Villagers.FirstOrDefault();
        var gone = new Villager
        {
            Id = world.Villagers.Max(v => v.Id) + 1000, Name = "Probedead", LifespanYears = 70, AgeYears = 63, Alive = false,
            HouseholdId = anyone?.HouseholdId ?? 0, Carried = new Stockpile(1),
        };
        world.Villagers.Add(gone);
        try
        {
            w.Panel.Visible = false;
            w.PeopleTab.ButtonPressed = true;
            w.Find.Text = string.Empty;
            w.PeopleWrittenFor = (-1, -1);
            if (_columnWords.FirstOrDefault(c => c.Word == "Chronicle").Button is not Button word)
            {
                faults.Add("no Chronicle on the windows column");
            }
            else
            {
                word.EmitSignal(BaseButton.SignalName.Pressed);
                if (!w.Panel.Visible || !w.PeoplePage.Visible)
                {
                    faults.Add("the column's Chronicle did not open it on People");
                }
            }

            // People: every villager once, a box a family.
            List<FamilyLine> families = world.TheFamilies();
            int names = w.Shown.Sum(f => f.Names.Count);
            if (w.Shown.Count != families.Count || names != world.Villagers.Count)
            {
                faults.Add($"People laid {w.Shown.Count} families and {names} names (want {families.Count} and {world.Villagers.Count})");
            }

            if (!w.Shown.SelectMany(f => f.Names).Any(n => n.Matches == gone.FullName && n.Name.Text == "Probedead † 63"))
            {
                faults.Add("the gone are not on People, faded with their age at the end");
            }

            // Written again when somebody has come or gone — a roster count it was not written for — and not otherwise.
            w.Shown.Clear();
            RefreshTheChronicle(world);
            if (w.Shown.Count != 0)
            {
                faults.Add("People was laid again with nobody come or gone");
            }

            w.PeopleWrittenFor = (world.Villagers.Count - 1, world.Population);
            RefreshTheChronicle(world);
            if (w.Shown.Count != families.Count)
            {
                faults.Add("People was not laid again when the roster changed");
            }

            // A name to find someone.
            if (world.Villagers.FirstOrDefault(v => v.Alive) is Villager someone)
            {
                w.Find.Text = someone.FullName;
                w.Find.EmitSignal(LineEdit.SignalName.TextChanged, someone.FullName);
                var left = w.Shown.SelectMany(f => f.Names).Where(n => n.Name.Visible).Select(n => n.Matches).ToList();
                int boxes = w.Shown.Count(f => f.Box.Visible);
                if (!left.Contains(someone.FullName) || left.Exists(m => !m.Contains(someone.FullName, StringComparison.OrdinalIgnoreCase)) || boxes != 1)
                {
                    faults.Add($"finding {someone.FullName} left {left.Count} names in {boxes} families");
                }

                w.Find.Text = string.Empty;
                w.Find.EmitSignal(LineEdit.SignalName.TextChanged, string.Empty);
                if (w.Shown.Sum(f => f.Names.Count(n => n.Name.Visible)) != world.Villagers.Count)
                {
                    faults.Add("clearing the search did not bring everyone back");
                }

                // A name opens their page.
                LinkButton? link = w.Shown.SelectMany(f => f.Names).FirstOrDefault(n => n.Matches == someone.FullName).Name;
                link?.EmitSignal(BaseButton.SignalName.Pressed);
                if (link is null || !page.Panel.Visible || page.Showing != someone.Id)
                {
                    faults.Add($"{someone.FullName}'s name did not open their page");
                }
            }
            else
            {
                faults.Add("nobody alive to find");
            }

            // The valley: a row a line.
            w.ValleyTab.ButtonPressed = true;
            int lines = world.TheValleysHistory().Count;
            if (!w.ValleyPage.Visible || w.PeoplePage.Visible || w.ValleyLines != lines || w.Years.GetChildCount() != Mathf.Max(1, lines))
            {
                faults.Add($"The valley wrote {w.ValleyLines} lines in {w.Years.GetChildCount()} rows for the history's {lines}");
            }

            float wide = w.Panel.GetCombinedMinimumSize().X;
            if (wide > ChronicleWidth + 1f || wide + (2f * Edge) > Size.X)
            {
                faults.Add($"the window is {wide:F0} wide (of {ChronicleWidth:F0}, in a {Size.X:F0} game)");
            }

            // A founder's card opens their page.
            if (world.Villagers.FirstOrDefault(v => v.Alive) is Villager founder)
            {
                var card = new FounderCard(founder.FullName, "woodcutter", "Year 1 to now", "still living", "a woodcutter", null, "living", true, "A life.", founder.Id);
                var facts = new RecordsFacts("Hall", new[] { card }, "One founder.", 1, 0, Array.Empty<RecordShelf>(), Array.Empty<TechniqueLine>(),
                    Array.Empty<MasterLine>(), Array.Empty<PeopleSample>(), Array.Empty<PeopleYear>(), Array.Empty<FoodSample>(), 0, string.Empty, 0, 0, 0, 480, 10);
                VBoxContainer cards = Down(4);
                int opened = 0;
                WriteTheFounders(cards, facts, id => opened = id);
                PanelContainer? plate = cards.FindChildren("*", nameof(PanelContainer), true, false).OfType<PanelContainer>()
                    .FirstOrDefault(p => p.TooltipText.Contains("their page", StringComparison.Ordinal));
                plate?.EmitSignal(Control.SignalName.GuiInput, new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
                if (opened != founder.Id)
                {
                    faults.Add($"a founder's card {(plate is null ? "offers no page" : "did not open their page")}");
                }

                cards.QueueFree();
            }

            // The empty valley's link: the Chronicle on The valley.
            w.PeopleTab.ButtonPressed = true;
            w.Panel.Visible = false;
            _passingHistory!.EmitSignal(BaseButton.SignalName.Pressed);
            if (!w.Panel.Visible || !w.ValleyPage.Visible)
            {
                faults.Add("Read the valley's history did not open the Chronicle on The valley");
            }

            return faults.Count > 0
                ? $"[widths] chronicle: ❌ {string.Join("; ", faults)}"
                : $"[widths] chronicle: ✅ the column opens it; People lays {families.Count} families, {world.Villagers.Count} names, the gone among them; a search finds one; a name opens their page; The valley {lines} lines; {wide:F0} wide; a founder's card and the empty valley's link open their pages";
        }
        finally
        {
            world.Villagers.Remove(gone);
            w.PeopleWrittenFor = (-1, -1);
            w.Find.Text = string.Empty;
            w.PeopleTab.ButtonPressed = true;
            w.Panel.Visible = wasOpen;
            page.Showing = pageWasShowing;
            page.Panel.Visible = pageWasOpen;
            page.WrittenOnDay = ulong.MaxValue;
        }
    }
}
