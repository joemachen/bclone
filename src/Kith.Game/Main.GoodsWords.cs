using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>⭐ The goods' tooltips on the top board (<c>hud.md §6.3</c>, D1383), measured: <see cref="GoodsCell"/> composes them.</remarks>
public partial class Main
{
    /// <summary>
    /// ⭐ <c>goods words:</c> — a pointer put on a cell's icon, its number and its badge gets the good's whole words, in the look worn
    /// (run once in each: <c>KITH_LOOK=oak</c>), and the food's likewise; every row of <c>more ▾</c> says its good's. The pointer lands as
    /// the engine lands it — the topmost control under the point that is not Ignore — and what it lands on is asked up its parents, a
    /// Stop ending it. ⚠️ A synthetic motion through the viewport hovers nothing headless, so the landing is worked out here.
    /// </summary>
    private string TheGoodsSayTheirWords()
    {
        SimWorld world = _loop.World;
        int? was = world.StockLimits.For(Goods.Logs);
        world.SetStockLimit(Goods.Logs, 0); // logs wear the badge
        Refresh();
        var faults = new List<string>();
        string At(Control on)
        {
            Vector2 at = on.GetGlobalRect().GetCenter();
            for (Node? node = Landed(_topStrip, at); node is Control control; node = control.GetParent())
            {
                string says = control is GoodsCell cell ? cell._GetTooltip(Vector2.Zero) : control.TooltipText;
                if (says.Length > 0 || control.MouseFilter == MouseFilterEnum.Stop)
                {
                    return says;
                }
            }

            return string.Empty;
        }

        int asked = 0;
        void Want(Control cell, string name, IReadOnlyList<string> words, params (string Part, Control Control)[] parts)
        {
            string want = GoodsWords.Tooltip(words);
            foreach ((string part, Control control) in parts)
            {
                asked++;
                string got = At(control);
                if (got != want || !want.StartsWith(name + "\n", StringComparison.OrdinalIgnoreCase))
                {
                    faults.Add($"{name}'s {part} says \"{got.Split('\n')[0]}\", not the cell's words");
                }
            }
        }

        // ⚠️ A cell just shown, and a popup just opened, have no places yet: laid out now rather than next frame.
        bool open = _morePopup.Visible;
        _morePopup.Show();
        LayOut(_topStrip);
        LayOut(_morePopup);

        foreach ((Goods goods, Control cell, Label held, Label mark) in _frontCells.Where(c => c.Cell.IsVisibleInTree()))
        {
            var parts = new List<(string, Control)> { ("icon", cell.GetChild<Control>(0)), ("number", held) };
            if (mark.Text.Length > 0)
            {
                parts.Add(("badge", mark));
            }

            Want(cell, world.GoodsCatalog.ShownNameOf(goods), world.SayTheGood(goods), parts.ToArray());
        }

        Want(_foodCell, "Food", TheFoodFigureSays(world), ("icon", _foodCell.GetChild<Control>(0)), ("number", _foodFigure), ("runway", _runwayLabel));
        if (!_frontCells.Exists(c => c.Goods == Goods.Logs && c.Mark.Text.Length > 0 && c.Cell.IsVisibleInTree()))
        {
            faults.Add("no badge to ask: logs at a met limit are not on the front with their ⚠");
        }

        int rows = 0;
        foreach ((Goods goods, Control[] cells) in _goodRows.Where(r => _morePopup.IsAncestorOf(r.Cells[0]) && r.Cells[0].Visible))
        {
            rows++;
            bool answers = cells[0].GetParent() is GoodsTable table && cells.All(c => c.TooltipText.Length == 0 && c.MouseFilter != MouseFilterEnum.Stop)
                && table._GetTooltip(cells[^1].GetRect().GetCenter()) == GoodsWords.Tooltip(world.SayTheGood(goods));
            if (!answers)
            {
                faults.Add($"{world.GoodsCatalog.NameOf(goods)} under more ▾ does not say its words");
            }
        }

        _morePopup.Visible = open;
        world.SetStockLimit(Goods.Logs, was);
        Refresh();
        string look = UiLook.TopBoards ? "oak" : "parchment";
        return faults.Count == 0 && asked >= 7 && rows > 0
            ? $"[widths] goods words ({look}): ✅ the pointer on {asked} icons, numbers and badges gets its good's whole words, the food's too; {rows} rows under more ▾ say theirs"
            : $"[widths] goods words ({look}): ⛔ {asked} asked, {rows} rows; {string.Join("; ", faults.Take(8))}";

        static Control? Landed(Control under, Vector2 at)
        {
            if (!under.Visible)
            {
                return null;
            }

            for (int i = under.GetChildCount() - 1; i >= 0; i--)
            {
                if (under.GetChild(i) is Control child && Landed(child, at) is Control on)
                {
                    return on;
                }
            }

            return under.MouseFilter != MouseFilterEnum.Ignore && under.GetGlobalRect().HasPoint(at) ? under : null;
        }

        static void LayOut(Node node)
        {
            if (node is Container box)
            {
                box.Notification((int)Container.NotificationSortChildren);
            }

            foreach (Node child in node.GetChildren())
            {
                LayOut(child);
            }
        }
    }
}
