using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class Main
{
    /// <summary>
    /// <c>village tree:</c> (`chronicle.md §3.6`, piece 5) — the Records window's fifth tab. A posed village of four lines, every name the
    /// longest a name may be: a founding couple three generations down (a child alone, a child paired, their child paired with two of
    /// their own, one of them paired — folded, two below its line's heads — and a stub), a band whose child is paired with that stub, a piece whose parents
    /// were not recorded, and a line with nobody left. It lays every ribbon, knot, stub, banner and bud; each generation in its row;
    /// nothing laid over anything; the folded knot opens and folds again; the bud opens its line; <i>Find in the village tree</i>'s
    /// reveal opens the knots above a hidden name. Then on the village itself: a name opens their page, nobody is drawn twice, and a
    /// person's page's <i>Find in the village tree</i> opens the Records on the tab with them outlined.
    /// </summary>
    private string TheVillageTreeIsDrawn()
    {
        RecordsWindow w = EnsureTheRecordsWindow();
        PersonPage page = EnsureThePersonPage();
        bool recordsWas = w.Panel.Visible, pageWas = page.Panel.Visible;
        int pageShowing = page.Showing;
        var faults = new List<string>();
        try
        {
            SimWorld world = _loop.World;
            int id = -5000;
            string longName = new('W', SimWorld.NameLengthLimit);
            Villager Posed(bool alive = true) => new()
            {
                Id = --id, Name = longName, LifespanYears = 70, AgeYears = 40, Alive = alive, Carried = new Stockpile(1),
            };

            static TreePlace One(Villager v, params TreePlace[] children) => new(v, null, null, children);
            static TreePlace Two(Villager v, Villager partner, params TreePlace[] children) => new(v, partner, null, children);

            Villager gg1 = Posed(), gg2 = Posed(), g1 = Posed(), c2 = Posed(), stubbed = Posed(), bandChild = Posed();
            TreePlace grand = Two(g1, Posed(), One(gg1), Two(gg2, Posed()));
            var cart = new TreeLine(TreeLineKind.Cart, $"The {longName} line · with the cart, Year 1", 1,
                new[] { Two(Posed(false), Posed(false), One(Posed()), Two(c2, Posed(), grand), new TreePlace(stubbed, null, bandChild, Array.Empty<TreePlace>())) }, 9, true);
            var band = new TreeLine(TreeLineKind.Band, $"The {longName} line · walked in, Year 9", 1,
                new[] { Two(Posed(), Posed(false), Two(bandChild, stubbed)) }, 4, true);
            var piece = new TreeLine(TreeLineKind.NotRecorded, $"{longName} · parents not recorded", 1, new[] { One(Posed()) }, 1, true);
            var gone = new TreeLine(TreeLineKind.Band, $"The {longName} line · walked in, Year 5", 1, new[] { Two(Posed(false), Posed(false)) }, 2, false);
            VillageTree tree = w.Tree;
            tree.Lay(new List<TreeLine> { cart, band, piece, gone }, world, _ => { });

            // ---- Laid: 12 ribbons (the cart's 7 to two below, the band's 4, the piece's 1), 4 knots that fold, 1 folded, 1 stub, 2 banners, 1 piece, 1 bud.
            string counts = $"{tree.RibbonCount} ribbons, {tree.Knots.Count()} knots that fold ({tree.FoldedCount} folded), {tree.StubCount} stub, {tree.BannerCount} banners, {tree.PieceCount} piece, {tree.BudCount} bud";
            if (tree.RibbonCount != 12 || tree.Knots.Count() != 4 || tree.FoldedCount != 1 || tree.StubCount != 1 || tree.BannerCount != 2 || tree.PieceCount != 1 || tree.BudCount != 1)
            {
                faults.Add($"laid {counts} (want 12, 4 (1), 1, 2, 1, 1)");
            }

            if (!tree.FoldNotes.Contains("+3 below") || !tree.BudWords.Any(b => b.EndsWith("+2, nobody left", StringComparison.Ordinal)))
            {
                faults.Add($"the fold reads [{string.Join(", ", tree.FoldNotes)}] and the bud [{string.Join(", ", tree.BudWords)}] — not +3 below and +2, nobody left");
            }

            // ---- Each generation in its row; nothing laid over anything.
            Rect2 Where(Villager v) => tree.Ribbons.Where(r => r.Who == v).Select(r => r.At).FirstOrDefault();
            if (!Mathf.IsEqualApprox(Where(g1).Position.Y, VillageTree.RowOf(3)) || !Mathf.IsEqualApprox(Where(c2).Position.Y, VillageTree.RowOf(2))
                || !Mathf.IsEqualApprox(Where(bandChild).Position.Y, VillageTree.RowOf(2)))
            {
                faults.Add($"rows: a grandchild at {Where(g1).Position.Y:F0}, a child at {Where(c2).Position.Y:F0} (want {VillageTree.RowOf(3):F0}, {VillageTree.RowOf(2):F0})");
            }

            var laid = tree.Ribbons.Select(r => r.At).Concat(tree.Stubs).Concat(tree.Banners).Concat(tree.BudsAt).ToList();
            int over = 0;
            for (int i = 0; i < laid.Count; i++)
            {
                for (int j = i + 1; j < laid.Count; j++)
                {
                    over += laid[i].Grow(-1f).Intersects(laid[j].Grow(-1f)) ? 1 : 0;
                }
            }

            if (over > 0)
            {
                faults.Add($"{over} pairs laid over each other");
            }

            // ---- The folded knot opens (two more ribbons) and folds again; the bud opens its line.
            // The knot is found again from its couple each time: opening it widens the line, and the knot moves with it.
            Vector2 KnotOf(Villager v) => tree.Knots.Select(k => k.At).Where(k => Mathf.Abs(k.Y - Where(v).GetCenter().Y) < 4f && k.X > Where(v).End.X && k.X < Where(v).End.X + 30f).FirstOrDefault();
            bool wasFolded = tree.Knots.Any(k => k.Folded && k.At == KnotOf(g1));
            tree.ClickAt(KnotOf(g1));
            int opened = tree.RibbonCount;
            tree.ClickAt(KnotOf(g1));
            if (!wasFolded || opened != 15 || tree.RibbonCount != 12)
            {
                faults.Add($"the folded knot opened to {opened} ribbons and folded to {tree.RibbonCount} (want 15, 12)");
            }

            tree.ClickAt(tree.BudsAt.FirstOrDefault().GetCenter());
            if (tree.BudCount != 0 || tree.BannerCount != 3)
            {
                faults.Add($"the bud's click left {tree.BudCount} buds and {tree.BannerCount} banners (want 0, 3)");
            }

            // ---- The reveal opens the knots above a hidden name.
            tree.Lay(new List<TreeLine> { cart, band, piece, gone }, world, _ => { });
            if (tree.Reveal(gg2.Id) is null || !tree.Ribbons.Any(r => r.Who == gg2))
            {
                faults.Add("Find in the village tree did not open the knots above a folded name");
            }

            // ---- The village itself: nobody twice; a name opens their page; a page's Find opens the tab on them.
            List<TreeLine> lines = world.TheVillageTree();
            tree.Lay(lines, world, who => OpenThePersonPage(who));

            // The probe's valley may have emptied by now (every line a bud): each bud opened, as a player would.
            for (int b = 0; b < lines.Count && tree.BudCount > 0; b++)
            {
                tree.ClickAt(tree.BudsAt.First().GetCenter());
            }

            List<int> ids = tree.Ribbons.Select(r => r.Who.Id).ToList();
            if (ids.Count == 0 || ids.Count != ids.Distinct().Count())
            {
                faults.Add($"the village laid {ids.Count} ribbons, {ids.Count - ids.Distinct().Count()} twice ({lines.Count} lines, {lines.Count(l => l.AnyoneAlive)} living, {world.Villagers.Count} villagers, {world.Villagers.Count(v => v.Alive)} alive, {tree.BudCount} buds)");
            }

            Villager? founder = world.Villagers.FirstOrDefault(v => v.Founder);
            (Villager Who, Rect2 At) first = tree.Ribbons.FirstOrDefault(r => r.Who == founder);
            page.Panel.Visible = false;
            if (founder is null || !tree.ClickAt(first.At.GetCenter()) || !page.Panel.Visible || page.Showing != founder.Id)
            {
                faults.Add("a founder's name on the tree did not open their page");
            }

            if (w.Tabs.Count != 5 || w.Tabs[FamilyTreeTab].Text != "Family tree")
            {
                faults.Add($"the Records window has {w.Tabs.Count} tabs, the fifth {(w.Tabs.Count > FamilyTreeTab ? w.Tabs[FamilyTreeTab].Text : "missing")}");
            }

            if (founder is not null)
            {
                w.Panel.Visible = false;
                FindInTheVillageTree(founder.Id);
                if (!w.Panel.Visible || !w.Pages[FamilyTreeTab].Visible || !w.Tabs[FamilyTreeTab].ButtonPressed || !w.Tree.Ribbons.Any(r => r.Who == founder))
                {
                    faults.Add("Find in the village tree did not open the Records on the Family tree with them on it");
                }
            }

            return faults.Count > 0
                ? $"[widths] village tree: ❌ {string.Join("; ", faults)}"
                : $"[widths] village tree: ✅ a posed village laid ({counts}), +3 below and +2, nobody left; a row a generation; nothing over anything; the knot opens and folds, the bud opens its line, a hidden name revealed; the village {ids.Count} names, none twice; a name opens their page; Find opens the fifth tab on them";
        }
        catch (Exception e)
        {
            return $"[widths] village tree: ❌ threw {e.GetType().Name}: {e.Message}";
        }
        finally
        {
            ShowTheRecordsTab(w, FoundersTab);
            w.Panel.Visible = recordsWas;
            page.Panel.Visible = pageWas;
            page.Showing = pageShowing;
        }
    }
}
