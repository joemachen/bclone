using Godot;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The goods in their groups, on every list that shows them (D1272, Joe's Ravenscar: <i>"the granary window needs an all on/off toggle
/// and logical category grouping with its own on/off toggle for each category. same with market and warehouse and stores (the same
/// category grouping, that is), trading post, etc, and the 'more' dropdown menu"</i>). The groups are the data file's (<c>goods_groups</c>
/// and each good's <c>group</c>), so a modder's good lands under a heading without a line here: a store's card, with an <i>All</i> and
/// a toggle a group; the Stores window; the trading post's Keep and Buy in; and <i>more ▾</i>.
/// </summary>
public partial class Main
{
    /// <summary>The goods in their groups, in the data file's order — built where a list is built, never per frame.</summary>
    private static IReadOnlyList<(string Group, IReadOnlyList<Goods> Goods)> GoodsInGroups(SimWorld world) =>
        world.GoodsCatalog.InGroups(world.Config.GoodsGroups);

    /// <summary>
    /// A good's row shows on a store's card (D502, D1256): the village knows it and the store keeps it — or the store holds some,
    /// whatever it is: what is in a store is always shown.
    /// </summary>
    private bool StorageRowShows(StoreBuilding store, Goods goods) =>
        store.Store[goods] > 0 || (store.CanEverHold(goods) && GoodKnown(goods));

    /// <summary>What a heading's toggle reads and answers for: the group's goods shown on the card that the store can keep.</summary>
    private List<Goods> TheGroupsKept(StoreBuilding store, IReadOnlyList<Goods> goods) =>
        goods.Where(g => store.CanEverHold(g) && StorageRowShows(store, g)).ToList();

    /// <summary>A store card's heading: the group's name and its toggle, over the goods it takes or refuses together.</summary>
    private void AddAStorageHead(Card card, CardControls c, string group, IReadOnlyList<Goods> goods)
    {
        var row = new HBoxContainer { Visible = false };
        row.AddThemeConstantOverride("separation", 6);
        Label name = Muted(group == "All" ? "All" : group.ToUpperInvariant());
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        name.ClipText = true;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        row.AddChild(name);
        var take = new Button { Text = "✓", CustomMinimumSize = new Vector2(30, 0) };
        PenMarks.On(take, wood: false);
        take.Pressed += () => Act(card, () => ToggleSelectedGroup(goods));
        row.AddChild(take);
        card.Storage.AddChild(row);
        c.StorageGroups.Add((row, take, goods));
    }

    /// <summary>A store card's good: chip · name · amount · take/refuse (D393) — a row under its group's heading.</summary>
    private void AddAStorageRow(SimWorld world, Card card, CardControls c, Goods goods)
    {
        var row = new HBoxContainer { Visible = false };
        row.AddThemeConstantOverride("separation", 6);
        row.AddChild(UiIcons.Or("goods", world.GoodsCatalog.NameOf(goods), () => Chip(ChipColour(goods))));
        Label name = Body(GoodsName(world, goods));
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        name.ClipText = true;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        row.AddChild(name);
        Label amount = Amount();
        amount.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        row.AddChild(amount);
        var take = new Button { Text = "✓", ToggleMode = true, CustomMinimumSize = new Vector2(30, 0) };
        PenMarks.On(take, wood: false);
        take.Pressed += () => Act(card, () => ToggleSelectedAccepts(goods));
        row.AddChild(take);
        card.Storage.AddChild(row);
        c.Storage.Add((goods, row, name, amount, take));
    }

    /// <summary>
    /// The headings after the rows are written: a heading shows while any good under it shows; its toggle reads ✓ when the store takes
    /// every good of the group it shows and keeps, ✕ when none, – when some — and a click takes the lot unless all are taken.
    /// </summary>
    private void ShowTheStorageHeads(SimWorld world, StoreBuilding store, CardControls c)
    {
        foreach ((HBoxContainer row, Button take, IReadOnlyList<Goods> goods) in c.StorageGroups)
        {
            List<Goods> kept = TheGroupsKept(store, goods);
            row.Visible = goods.Any(g => StorageRowShows(store, g));
            int taken = kept.Count(store.PlayerAllows);
            take.Disabled = kept.Count == 0;
            take.Text = kept.Count == 0 ? "·" : taken == kept.Count ? "✓" : taken == 0 ? "✕" : "–";
            string what = goods.Count == 1 ? GoodsName(world, goods[0]) : "these";
            take.TooltipText = kept.Count == 0 ? "nothing here is kept in this store"
                : taken == kept.Count ? $"takes all of {what} — click to refuse them all"
                : $"takes {taken} of {kept.Count} — click to take them all";
        }
    }

    /// <summary>
    /// A group's heading in a goods grid of several columns (the trading post's Keep and Buy in): a row of its own — the name, then empty
    /// cells — and after the group's rows, cells that fill out its last row, so the next heading starts a row whatever is shown.
    /// </summary>
    private sealed class GridGroup
    {
        public required Control[] Head { get; init; }
        public required Control[] Pads { get; init; }
        public List<Control> Rows { get; } = new();
    }

    private static GridGroup StartAGridGroup(GridContainer grid, string group)
    {
        var head = new Control[grid.Columns];
        for (int i = 0; i < head.Length; i++)
        {
            head[i] = i == 0 ? Muted(group.ToUpperInvariant()) : new Control();
            head[i].Visible = false;
            grid.AddChild(head[i]);
        }

        if (head[0] is Label name)
        {
            name.VerticalAlignment = VerticalAlignment.Bottom;
        }

        return new GridGroup { Head = head, Pads = new Control[grid.Columns - 1] };
    }

    private static void EndAGridGroup(GridContainer grid, GridGroup group)
    {
        for (int i = 0; i < group.Pads.Length; i++)
        {
            group.Pads[i] = new Control { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
            grid.AddChild(group.Pads[i]);
        }
    }

    /// <summary>
    /// After the rows are shown or hidden: a heading while any row under it shows, as tall as <paramref name="goodsRow"/> (so a list's
    /// rows stay whole, D1091); and as many pads as fill its last row.
    /// </summary>
    private static void ShowGridGroups(List<GridGroup> groups, Control? goodsRow)
    {
        float tall = goodsRow?.GetCombinedMinimumSize().Y ?? 0f;
        foreach (GridGroup group in groups)
        {
            int shown = group.Rows.Count(r => r.Visible);
            foreach (Control cell in group.Head)
            {
                cell.Visible = shown > 0;
            }

            group.Head[0].CustomMinimumSize = new Vector2(0f, tall);
            int pads = shown == 0 ? 0 : (group.Head.Length - (shown % group.Head.Length)) % group.Head.Length;
            for (int i = 0; i < group.Pads.Length; i++)
            {
                group.Pads[i].Visible = i < pads;
            }
        }
    }

    /// <summary>A heading's toggle on the selected store (D1272): all of the group refused if all are taken, else all taken.</summary>
    private void ToggleSelectedGroup(IReadOnlyList<Goods> goods)
    {
        if (SelectedStore() is not StoreBuilding store)
        {
            return;
        }

        List<Goods> kept = TheGroupsKept(store, goods);
        bool allTaken = kept.Count > 0 && kept.All(store.PlayerAllows);
        Warn(_loop.World.SetStoreAccepts(store, goods.Where(store.CanEverHold).ToList(), accepted: !allTaken));
        RefreshInspector(_loop.World);
    }

    /// <summary>
    /// <c>groups:</c> (D1272) — the founders' first store's card: <i>All</i> first, every shown good under its own group's heading in the
    /// data file's order; the first group's toggle refuses the lot (✕, and <i>All</i> reads –) and leaves the others, and takes it back
    /// (✓). And the post's Keep list with goods hidden here and there: every shown heading still starts a row of the grid. Everything
    /// posed is put back.
    /// </summary>
    private string TheGoodsAreInGroups()
    {
        SimWorld world = _loop.World;
        // The founders' own store — the cart at a founding (D1256), which keeps goods of most groups; a granary or warehouse first.
        StoreBuilding? warehouse = world.StoreBuildings.OrderBy(s => s.Kind is StoreKind.Granary or StoreKind.Warehouse ? 0 : 1).FirstOrDefault();
        if (warehouse is null)
        {
            return "[widths] groups: ⛔ no store to open";
        }

        var faults = new List<string>();
        long maskBefore = warehouse.AllowedGoods;
        try
        {
            OpenCard(new CardSubject(CardKind.Store, warehouse.Id));
            Card card = _selectedCard!;
            CardControls c = card.Controls;
            (HBoxContainer allRow, Button all, _) = c.StorageGroups[0];
            if (!allRow.Visible || all.Text != "✓")
            {
                faults.Add($"the card's All {(allRow.Visible ? $"reads {all.Text}" : "is hidden")} at the founding, not ✓");
            }

            // Each shown row under its own group's heading, the headings in the list's order.
            var heads = c.StorageGroups.Skip(1).ToDictionary(g => (Control)g.Row, g => world.GoodsCatalog.GroupOf(g.Goods[0]));
            var rows = c.Storage.ToDictionary(r => (Control)r.Row, r => r.Goods);
            string? under = null;
            var order = new List<string>();
            foreach (Control child in card.Storage.GetChildren().OfType<Control>().Where(ch => ch.Visible))
            {
                if (heads.TryGetValue(child, out string? group))
                {
                    under = group;
                    order.Add(group);
                }
                else if (rows.TryGetValue(child, out Goods goods) && world.GoodsCatalog.GroupOf(goods) != under)
                {
                    faults.Add($"{world.GoodsCatalog.NameOf(goods)} shows under {under ?? "no heading"}, not {world.GoodsCatalog.GroupOf(goods)}");
                }
            }

            List<string> listed = world.Config.GoodsGroups.Where(order.Contains).ToList();
            if (!order.SequenceEqual(listed))
            {
                faults.Add($"the headings read {string.Join(", ", order)}, not in the data file's order");
            }

            // The first shown group the store keeps, and a good it keeps in another — the toggle's and the one it must leave.
            int first = c.StorageGroups.FindIndex(1, g => g.Row.Visible && TheGroupsKept(warehouse, g.Goods).Count > 0);
            Goods? other = first < 1 ? null
                : c.StorageGroups.Skip(first + 1).Where(g => g.Row.Visible).SelectMany(g => TheGroupsKept(warehouse, g.Goods)).Cast<Goods?>().FirstOrDefault();
            if (first < 1 || other is not Goods left)
            {
                faults.Add($"{warehouse.Name}'s card shows no two groups it keeps");
            }
            else
            {
                IReadOnlyList<Goods> goods = c.StorageGroups[first].Goods;
                string name = world.GoodsCatalog.GroupOf(goods[0]);
                c.StorageGroups[first].Take.EmitSignal(BaseButton.SignalName.Pressed);
                string refused = $"{c.StorageGroups[first].Take.Text} {c.StorageGroups[0].Take.Text}";
                bool anyTaken = goods.Any(g => warehouse.CanEverHold(g) && warehouse.PlayerAllows(g));
                bool otherTaken = warehouse.PlayerAllows(left);
                c.StorageGroups[first].Take.EmitSignal(BaseButton.SignalName.Pressed);
                string taken = $"{c.StorageGroups[first].Take.Text} {c.StorageGroups[0].Take.Text}";
                bool allTaken = goods.Where(warehouse.CanEverHold).All(warehouse.PlayerAllows);
                if (refused != "✕ –" || anyTaken || !otherTaken)
                {
                    faults.Add($"{name}'s toggle refused {(anyTaken ? "not all of the group" : "the group")}{(otherTaken ? string.Empty : $" and {world.GoodsCatalog.NameOf(left)} with it")}, reading {refused}, not ✕ –");
                }

                if (taken != "✓ ✓" || !allTaken)
                {
                    faults.Add($"{name}'s pressed again reads {taken}{(allTaken ? string.Empty : ", the group not all taken back")}, not ✓ ✓");
                }
            }

            CloseCard(card);
        }
        finally
        {
            warehouse.AllowedGoods = maskBefore;
        }

        // The post's Keep grid, every third good hidden: every shown heading starts a row.
        PostWindow w = EnsureThePostsWindow();
        var wereShown = w.Keep.ConvertAll(l => l.Row.Visible);
        for (int i = 0; i < w.Keep.Count; i++)
        {
            w.Keep[i].Row.Visible = i % 3 != 1;
        }

        ShowGridGroups(w.KeepGroups, w.Keep[0].Row);
        List<Control> cells = w.KeepGrid.GetChildren().OfType<Control>().Where(ch => ch.Visible).ToList();
        int columns = w.KeepGrid.Columns;
        foreach (GridGroup group in w.KeepGroups.Where(g => g.Head[0].Visible))
        {
            int at = cells.IndexOf(group.Head[0]);
            if (at % columns != 0)
            {
                faults.Add($"the post's {((Label)group.Head[0]).Text} heading stands in column {(at % columns) + 1}, not the first");
            }
        }

        for (int i = 0; i < w.Keep.Count; i++)
        {
            w.Keep[i].Row.Visible = wereShown[i];
        }

        ShowGridGroups(w.KeepGroups, w.Keep.Find(l => l.Row.Visible)?.Row);

        // more ▾ with every good and heading shown: below the strip, it fits the smallest screen at the dial's largest (D1262).
        var popupShown = _goodRows.ConvertAll(r => r.Cells[0].Visible);
        var popupHeads = _goodHeads.ConvertAll(h => h.Head[0].Visible);
        foreach (Control cell in _goodRows.SelectMany(r => r.Cells).Concat(_goodHeads.SelectMany(h => h.Head)))
        {
            cell.Visible = true;
        }

        float popupTall = _morePopup.GetContentsMinimumSize().Y;
        float scale = DrawnScale(PlayerSettings.LargestUiScalePercent);
        float screen = (int)ProjectSettings.GetSetting("display/window/size/viewport_height");
        float room = screen - (Edge + (_topBar.GetCombinedMinimumSize().Y * scale) + 2f) - Edge;
        if (popupTall * scale > room + 1f)
        {
            faults.Add($"more ▾ stands {popupTall * scale:F0} tall at {PlayerSettings.LargestUiScalePercent}% below the strip, in a room of {room:F0} on an {screen:F0}-high screen");
        }

        for (int i = 0; i < _goodRows.Count; i++)
        {
            foreach (Control cell in _goodRows[i].Cells)
            {
                cell.Visible = popupShown[i];
            }
        }

        for (int i = 0; i < _goodHeads.Count; i++)
        {
            foreach (Control cell in _goodHeads[i].Head)
            {
                cell.Visible = popupHeads[i];
            }
        }

        return faults.Count == 0
            ? $"[widths] groups: ✅ {warehouse.Name}'s card in the data file's groups under an All, each good under its own; a group's toggle refuses the lot and leaves the rest, and takes it back; the post's headings start their rows; more ▾ {popupTall * scale:F0} tall in {room:F0} at {PlayerSettings.LargestUiScalePercent}%"
            : $"[widths] groups: ⛔ {string.Join("; ", faults)}";
    }
}
