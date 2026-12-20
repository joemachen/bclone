using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class Main
{
    /// <summary>
    /// <c>person page:</c> (`chronicle.md §3.1`–§3.3, piece 3, D1146) — the tree posed at its fullest: every name the longest a name may
    /// be, both sides' parents, four grandparents, eight children with grandchildren. It lays every ribbon, knot and bough; it scrolls
    /// inside the page, which keeps its width and stands inside the game; a couple with neither side's parents kept is laid short, its
    /// notes just above them; and a villager's card's <i>Their life</i> opens their page.
    /// </summary>
    private string ThePersonPageOpens()
    {
        SimWorld world = _loop.World;
        PersonPage page = EnsureThePersonPage();
        bool wasOpen = page.Panel.Visible;
        int wasShowing = page.Showing;
        var faults = new List<string>();
        try
        {
            int id = -1000;
            string longName = new('W', SimWorld.NameLengthLimit);
            Villager Posed(bool alive = true) => new()
            {
                Id = --id, Name = longName, LifespanYears = 70, AgeYears = 58, Alive = alive, Carried = new Stockpile(1),
            };

            Texture2D Face(Villager who) => VillagerPortraits.Of(_map.PortraitKeyOf(world, who, close: true));
            Villager person = Posed(), partner = Posed(alive: false);
            var family = new FamilyOnThePage(
                person, partner, new[] { Posed(), Posed(alive: false) }, new[] { Posed(false), Posed(false) },
                new[] { Posed(false), Posed(false), Posed(false), Posed(false) },
                Enumerable.Range(0, 8).Select(i => new ChildOnThePage(Posed(i % 3 != 0), i)).ToList(),
                new[] { Posed() }, new[] { Posed(false), Posed(false) });
            page.Panel.Visible = true;
            page.Tree.Lay(family, world, Face, _ => { });
            if (page.Tree.RibbonCount != 14 || page.Tree.KnotCount != 3 || page.Tree.BoughCount != 20)
            {
                faults.Add($"laid {page.Tree.RibbonCount} ribbons, {page.Tree.KnotCount} knots, {page.Tree.BoughCount} boughs (want 14, 3, 20)");
            }

            float treeHigh = page.Tree.CustomMinimumSize.Y, treeWide = page.Tree.CustomMinimumSize.X;
            if (treeHigh + 160f > PersonPageTallest)
            {
                faults.Add($"the tree is {treeHigh:F0} high, leaving no room for the life on a {PersonPageTallest:F0} page");
            }

            // A couple from outside, no children: no bough and no grandparent to make room for — the notes sit just above them.
            page.Tree.Lay(new FamilyOnThePage(Posed(), Posed(), Array.Empty<Villager>(), Array.Empty<Villager>(), Array.Empty<Villager>(),
                Array.Empty<ChildOnThePage>(), Array.Empty<Villager>(), Array.Empty<Villager>()), world, Face, _ => { });
            float loneHigh = page.Tree.CustomMinimumSize.Y;
            if (loneHigh > 180f)
            {
                faults.Add($"a couple with no parents kept stands {loneHigh:F0} high (want under 180 — their notes just above their faces, no empty row)");
            }

            page.Tree.Lay(family, world, Face, _ => { });
            float wide = page.Panel.GetCombinedMinimumSize().X;
            if (wide > PersonPageWidth + 1f)
            {
                faults.Add($"the page grew to {wide:F0} (of {PersonPageWidth:F0}) — the tree must scroll inside it");
            }

            if (wide + Edge > Size.X || PersonPageTallest + 60f + Edge > Size.Y)
            {
                faults.Add($"the page ({wide:F0} × {PersonPageTallest + 60f:F0}) does not stand inside the game ({Size.X:F0} × {Size.Y:F0})");
            }

            // A villager's card's Their life opens their page (by now the probe's village may have lost its founders).
            page.Panel.Visible = false;
            if (world.Villagers.FirstOrDefault(v => v.Alive) is not Villager someone)
            {
                faults.Add("nobody alive to open a card for");
            }
            else
            {
                OpenCard(new CardSubject(CardKind.Villager, someone.Id));
                Card card = _selectedCard!;
                card.Person.Life.EmitSignal(BaseButton.SignalName.Pressed);
                if (!page.Panel.Visible || page.Showing != someone.Id || page.Title.Text != world.LifeHeading(someone))
                {
                    faults.Add($"Their life did not open {someone.FullName}'s page");
                }

                CloseCard(card);
            }

            return faults.Count > 0
                ? $"[widths] person page: ❌ {string.Join("; ", faults)}"
                : $"[widths] person page: ✅ the fullest tree laid (14 ribbons, 3 knots, 20 boughs), {treeWide:F0} × {treeHigh:F0}, scrolling inside a page {wide:F0} wide; a couple with no parents kept {loneHigh:F0} high; Their life opens a villager's page";
        }
        finally
        {
            page.Showing = wasShowing;
            page.Panel.Visible = wasOpen;
            page.WrittenOnDay = ulong.MaxValue;
        }
    }
}
