using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The probe's lines for trade and the herd (D596, commit 6 of `specs/trade.md §11`): <c>herd:</c> and <c>post:</c>.
/// </summary>
/// <remarks>
/// <para>
/// ⚠️ <b>The view cannot raise a barn or a post</b> — <c>SimWorld.Complete</c> and the hall are the sim's, and a probe hook
/// with a side effect is what D160 deleted. So each line poses <b>facts</b> into the same writers the game uses
/// (<c>WriteBarnCard</c>, <c>WriteThePostsWindow</c>, <c>VillageMap.HerdSpots</c>) — the library's and the hall's shape —
/// and drives the post's real controls against the real world, where the order setters and <i>Send the boat on</i> answer.
/// </para>
/// <para>
/// Run last but one (before the error boundary), so the orders it sets and clears can disturb no other line.
/// </para>
/// </remarks>
public partial class Main
{
    /// <summary>
    /// <c>herd:</c> — the barn on the Food strip and the post on Storage, drawn in their trades' colours; a herd grazes
    /// only its own pasture, a circle a head, still on a still clock and moving on a running one; the barn's card reads
    /// the head, the room and the hay in winter days.
    /// </summary>
    private string TheHerdGrazesItsPasture()
    {
        var faults = new List<string>();
        if (CategoryOf(BuildingKind.Barn, true) != BuildCategory.Food)
        {
            faults.Add($"the barn is on {CategoryOf(BuildingKind.Barn, true)}, not Food");
        }

        if (CategoryOf(BuildingKind.TradingPost, true) != BuildCategory.Storage)
        {
            faults.Add($"the post is on {CategoryOf(BuildingKind.TradingPost, true)}, not Storage");
        }

        if (VillageMap.ColourOf(StoreKind.Barn) != TradeGlyph.ColourOf(JobKind.Herdsman)
            || VillageMap.ColourOf(StoreKind.TradingPost) != TradeGlyph.ColourOf(JobKind.Merchant))
        {
            faults.Add("the barn or the post does not draw in its trade's colour");
        }

        // A 4 × 3 pasture at (10, 10), and a herd of five on it.
        var pasture = new List<GridPos>();
        for (int y = 10; y < 13; y++)
        {
            for (int x = 10; x < 14; x++)
            {
                pasture.Add(new GridPos(x, y));
            }
        }

        var owned = new HashSet<GridPos>(pasture);
        List<Vector2> now = VillageMap.HerdSpots(7, 5, i => pasture[i], pasture.Count, owned.Contains, 1000.0);
        List<Vector2> again = VillageMap.HerdSpots(7, 5, i => pasture[i], pasture.Count, owned.Contains, 1000.0);
        List<Vector2> later = VillageMap.HerdSpots(7, 5, i => pasture[i], pasture.Count, owned.Contains, 1400.0);
        int off = now.Concat(later).Count(s => !owned.Contains(new GridPos(Mathf.RoundToInt(s.X), Mathf.RoundToInt(s.Y))));
        int moved = now.Zip(later).Count(p => p.First.DistanceTo(p.Second) > 0.05f);
        if (now.Count != 5)
        {
            faults.Add($"a herd of five drew {now.Count}");
        }

        if (off > 0)
        {
            faults.Add($"{off} beasts stood off their pasture");
        }

        if (!now.SequenceEqual(again))
        {
            faults.Add("the same clock drew the herd in two places");
        }

        if (moved == 0)
        {
            faults.Add("the herd never moved as the clock ran");
        }

        if (VillageMap.HerdSpots(7, 5, i => pasture[i], 0, owned.Contains, 1000.0).Count != 0)
        {
            faults.Add("a barn with no pasture drew beasts");
        }

        // ⭐ D1066: a full pasture's lamb, born to be culled, waits in the barn — the flock drawn is the pasture's, and the rest of it
        // stands where it stood.
        int full = VillageMap.HeadOnThePasture(9, 8), under = VillageMap.HeadOnThePasture(5, 8);
        List<Vector2> eight = VillageMap.HerdSpots(7, 8, i => pasture[i], pasture.Count, owned.Contains, 1000.0);
        List<Vector2> nine = VillageMap.HerdSpots(7, 9, i => pasture[i], pasture.Count, owned.Contains, 1000.0);
        if (full != 8 || under != 5 || VillageMap.HeadOnThePasture(3, 0) != 0)
        {
            faults.Add($"nine on room for eight draw {full}, five draw {under} (want 8 and 5)");
        }

        if (!nine.Take(8).SequenceEqual(eight))
        {
            faults.Add("a ninth head moved the other eight");
        }

        // ⭐ Joe's Larkspur (2026-12-21, "one sheep is on the fence"): a barn's herd stands 0.6 of a tile inside its pasture's edge, at any
        // hour — a rectangle 8 × 6 at (20, 20), forty head, thirty clocks. The edge is the tiles' outer edge, x 19.5 … 27.5, y 19.5 … 25.5.
        var field = new HashSet<GridPos>();
        var fieldList = new List<GridPos>();
        for (int y = 20; y < 26; y++)
        {
            for (int x = 20; x < 28; x++)
            {
                field.Add(new GridPos(x, y));
                fieldList.Add(new GridPos(x, y));
            }
        }

        float nearest = float.MaxValue;
        for (int c = 0; c < 30; c++)
        {
            foreach (Vector2 at in VillageMap.HerdSpots(11, 40, i => fieldList[i], fieldList.Count, field.Contains, 500.0 + (c * 97.0), VillageMap.HerdClearOfTheFence))
            {
                nearest = Mathf.Min(nearest, Mathf.Min(Mathf.Min(at.X - 19.5f, 27.5f - at.X), Mathf.Min(at.Y - 19.5f, 25.5f - at.Y)));
            }
        }

        if (nearest < VillageMap.HerdClearOfTheFence - 0.01f)
        {
            faults.Add($"a barn's beast stood {nearest:F2} of a tile inside its pasture's edge (want at least {VillageMap.HerdClearOfTheFence}: clear of the fence)");
        }

        // The barn's card, posed through its writer on the first workplace's card.
        string sentence = "5 head grazing 40 tiles (room for 8) — hay for 30 winter days of 30; the herder is cutting the pasture.";
        if (WithAPosedCard(card =>
            {
                WriteBarnCard(card, new BarnFacts(sentence, true, 5, 8, 40, 300, 30));
                ForceUpdateTransform();
                return card.Status.Text != sentence ? $"its status reads \"{card.Status.Text}\""
                    : card.Values[1].Text != "5 / 8" ? $"its head reads \"{card.Values[1].Text}\""
                    : card.Keys[2].Text != "hay · 30 winter days" ? $"its hay reads \"{card.Keys[2].Text}\""
                    : card.Panel.GetCombinedMinimumSize().X > CardWidth + 1f ? $"it widens to {card.Panel.GetCombinedMinimumSize().X:F0}"
                    : null;
            }) is string barnFault)
        {
            faults.Add("the barn's card: " + barnFault);
        }

        // ⛔ The barn's button on its own latch (D1160, Joe's Willowdale note 9): the carter's beasts unlock the barn with no hall, so a
        // barn known and a post not must offer the barn and not the post — and the latch, refreshed, says what the sim says.
        (bool hallWas, bool barnWas) = (_hallTradeKnown, _barnKnown);
        (_hallTradeKnown, _barnKnown) = (false, true);
        if (!EarnedYet(BuildingKind.Barn) || EarnedYet(BuildingKind.TradingPost))
        {
            faults.Add($"the barn known and the post not: barn offered {EarnedYet(BuildingKind.Barn)}, post {EarnedYet(BuildingKind.TradingPost)}");
        }

        (_hallTradeKnown, _barnKnown) = (true, false);
        if (EarnedYet(BuildingKind.Barn) || !EarnedYet(BuildingKind.TradingPost))
        {
            faults.Add($"the post known and the barn not: barn offered {EarnedYet(BuildingKind.Barn)}, post {EarnedYet(BuildingKind.TradingPost)}");
        }

        (_hallTradeKnown, _barnKnown) = (hallWas, barnWas);
        Refresh();
        if (_barnKnown != _loop.World.IsUnlocked(BuildingKind.Barn))
        {
            faults.Add($"the barn's latch reads {_barnKnown} while the sim says {_loop.World.IsUnlocked(BuildingKind.Barn)}");
        }

        return faults.Count == 0
            ? $"[widths] herd: ✅ the barn offered on its own unlock, apart from the post's; the barn on Food and the post on Storage in their trades' colours; five head on their own pasture, still on a still clock, {moved} of them moved as it ran; nine on room for eight drawn eight, the cull's lamb in the barn; forty head never nearer the fence than {nearest:F2} of a tile; the barn's card reads 5 / 8 head and 30 winter days of hay, and fits"
            : $"[widths] herd: ❌ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// <c>post:</c> — the post's window (D597; the ledger's four tabs since D1080) posed at its fullest: <b>every good's name
    /// showing in words</b> on Keep and Buy in (Joe: <i>"the colors … dont tell me anything. they need text labels"</i> —
    /// D596's rows clipped every name to nothing, and this line measured only widths, so it passed), <b>each tab</b> inside the
    /// game's width and the 560 Joe accepted, its orders read back, the trade's words; then its real controls against the real
    /// world: the tabs show one page each, Keep's tick sells and unsells and keeps its number (T4), a good bought cannot be
    /// ticked, Buy in's number buys and 0 clears, <i>Trade</i> and <i>Send the boat on</i> with no boat say why, and an order
    /// for beasts with no pasture is refused with the reason.
    /// </summary>
    /// <summary>
    /// The window, this size, opens whole with a margin in this game, in Joe's (2,560 × 1,440 is 1,441 × 810 to the game)
    /// and in 1,280 × 720 — and on a wide screen where it wants to be, beside the card (D1083); null when it does.
    /// </summary>
    private string? TheWindowOpensWhole(Vector2 wants)
    {
        Vector2 wide = new(2560f, 1440f);
        foreach (Vector2 game in new[] { Size, new Vector2(1441f, 810f), new Vector2(1280f, 720f), wide })
        {
            Vector2 at = WhereThePostsWindowOpens(game);
            if (at.X < 0f || at.Y < 0f || at.X + wants.X > game.X - Edge + 0.5f || at.Y + wants.Y > ToolBarRect(game.X, game.Y).Position.Y + 0.5f)
            {
                return $"opens at {at.X:F0}, {at.Y:F0}, {wants.X:F0} × {wants.Y:F0}: past the edge of a {game.X:F0} × {game.Y:F0} game or over its bar";
            }
        }

        Vector2 beside = new(Edge + DefaultPanelWidth + CardWidth + 32f, TopOfTheLeftColumn() + 26f);
        return WhereThePostsWindowOpens(wide).IsEqualApprox(beside) ? null : "does not open beside the card where there is room";
    }

    /// <summary>The posed offer's words (D1363), as <c>SimWorld.SayTheOffer</c> would say a town buried in firewood.</summary>
    private const string OfferSaid = "Ashford is buried in your firewood: 1 each, the least it will give.\nworth 4 × wants it 25% = 1";

    /// <summary>
    /// A list stands <paramref name="rows"/> whole rows of goods tall and its heads, never part of a row (D1091) — null when it
    /// does. Counted from one goods row's height and the list's gap, not from the window's own sum: the window cut Keep and Buy
    /// in at 256 pixels, six rows and half a seventh, sliced through the number boxes (the art lane's photo, Joe's screen).
    /// </summary>
    private static string? PartRow(PostList list, Control goodsRow, int rows)
    {
        var inner = list.Scroll.GetChild<Control>(0);
        float gap = inner is GridContainer ? inner.GetThemeConstant("v_separation") : inner.GetThemeConstant("separation");
        float heads = list.HeadRows > 0 ? inner.GetChild<Control>(0).GetCombinedMinimumSize().Y + gap : 0f;
        float pitch = goodsRow.GetCombinedMinimumSize().Y + gap;
        float tall = list.Scroll.CustomMinimumSize.Y;
        float shown = (tall - heads + gap) / pitch;
        return Mathf.Abs(shown - rows) < 0.01f ? null
            : $"a list stands {tall:F0} tall: {shown:F2} rows of goods {pitch - gap:F0} tall, not {rows} whole ones";
    }

    private string ThePostsWindowWorks()
    {
        SimWorld world = _loop.World;
        PostWindow w = EnsureThePostsWindow();
        bool wasOpen = w.Panel.Visible;
        w.Panel.Visible = true;
        if (w.Title.ThemeTypeVariation != UiLook.HeaderLabel)
        {
            return "[widths] post: ❌ the window's title is not in the heading face (A632)";
        }

        try
        {
            var orders = new OrderFacts[w.Keep.Count];
            for (int i = 0; i < orders.Length; i++)
            {
                Goods goods = w.Keep[i].Goods;
                orders[i] = new OrderFacts(
                    true,
                    123_456,
                    12_345,
                    goods == Goods.Firewood ? 400 : null,
                    goods == Goods.Stone ? 50 : null,
                    goods == Goods.Stone,
                    goods == Goods.Stone ? "No neighbour on the river makes stone, so no boat will bring it." : string.Empty,
                    goods == Goods.Firewood ? "Holding 60 at the post, not 400 — the village needs the rest of its firewood for the winter." : string.Empty);
            }

            PostFacts Posed(bool docked, bool coming) => new(
                new string('P', SimWorld.NameLengthLimit),
                new StaffFacts(1, 2, "Nobody is at the post: no merchant has the job."),
                string.Join(
                    '\n',
                    "Ashbourne, up the river — plenty of logs, stone, iron, stone tools, iron tools, leather and cattle; short of wheat, flour, bread, fish and firewood.",
                    "Millbrook, down the river — plenty of forage, fish, wheat, flour, bread and firewood; short of logs, stone, iron, leather and meat.",
                    "Thornfield, overland, no road yet — plenty of meat, leather, hay, iron tools and cattle; short of firewood, bread, wheat and stone."),
                "The merchant carries each good down until the post holds its number; the next boat takes enough of it to pay for what you asked.",
                "The post holds 1,234 of 2,000.",
                docked ? "The boat from Ashford is tied up at the post for 10 more days. It carries 1,234 stone, 56 leather, 7 iron tools and 3 cattle."
                    : "A boat from Ashford is on the river, coming to the post. It carries 1,234 stone, 56 leather, 7 iron tools and 3 cattle.",
                docked,
                coming,
                "Ashford",
                docked ? new[] { new HandTradeRow(Goods.Logs, 1_200, 200), new HandTradeRow(Goods.Iron, 40, 300) } : System.Array.Empty<HandTradeRow>(),
                docked ? new[] { new HandTradeBeast(0, 3, 1_000) } : System.Array.Empty<HandTradeBeast>(),
                docked ? new[] { new HandTradeRow(Goods.Firewood, 500, 100, OfferSaid) } : System.Array.Empty<HandTradeRow>(),
                orders,
                Enumerable.Range(0, w.Heads.Count).Select(kind => new BeastFacts(4 + kind, 7)).ToArray());
            WriteThePostsWindow(w, Posed(true, false));
            ForceUpdateTransform();

            // ⭐ Every name shows, in words — its text is its good's, and it keeps the width a name needs.
            var nameless = w.Keep.Select(k => (k.Goods, k.Name)).Concat(w.Buy.Select(b => (b.Goods, b.Name)))
                .Where(o => !o.Name.Visible || o.Name.Text != GoodsName(world, o.Goods) || o.Name.GetCombinedMinimumSize().X < PostNameWidth - 1f)
                .Select(o => GoodsName(world, o.Goods))
                .ToList();
            KeepLine fire = w.Keep[(int)Goods.Firewood], stone = w.Keep[(int)Goods.Stone];
            BuyLine stoneBuy = w.Buy[(int)Goods.Stone];
            string? rowsCut = PartRow(w.Lists[0], w.Keep[0].Row, PostListRows) ?? PartRow(w.Lists[3], w.Buy[0].Row, PostListRows)
                // The boat's side stands three rows since D1362: its two goods and the cattle aboard, a beast row as tall as a good's.
                ?? PartRow(w.Lists[1], w.Take.First(l => l.Row.Visible).Row, 3) ?? PartRow(w.Lists[2], w.Give.First(l => l.Row.Visible).Row, 1);
            string? posed = nameless.Count > 0 ? $"{nameless.Count} names do not show ({string.Join(", ", nameless.Take(3))})"
                : w.Keep.Count(k => k.Row.Visible) != orders.Length || w.Buy.Count(b => b.Row.Visible) != orders.Length ? "not every good's row shows"
                : !fire.Sells.ButtonPressed || (int)fire.Keep.Value != 400 ? $"firewood's keep reads {fire.Sells.ButtonPressed} at {fire.Keep.Value}"
                : stone.Sells.ButtonPressed || !stone.Sells.Disabled ? "stone, bought, can be ticked to sell"
                : (int)stoneBuy.UpTo.Value != 50 || !stoneBuy.Waits.Visible || stoneBuy.Waits.TooltipText != orders[(int)Goods.Stone].Waits ? "stone's order does not say no boat brings it (D1079, D1106)"
                : w.Region.Text.Split('\n').Length != 3 ? "the region's three lines are not on Keep (D607)"
                : w.SendOn.Disabled ? "Send the boat on is disabled with a boat docked"
                : w.Wait.Disabled || !w.Wait.TooltipText.StartsWith("Ask the boat to stay", System.StringComparison.Ordinal)
                    ? "Ask it to wait is not offered with a boat docked (D1364)"
                : w.Staffed.Text != "1 of 2" || w.Works.Text != "stands idle" ? $"the head reads \"{w.Staffed.Text}\", \"{w.Works.Text}\""
                : w.Take.Count(l => l.Row.Visible) != 3 || w.Give.Count(l => l.Row.Visible) != 1 ? "the trade's two sides do not list the boat's two goods and three cattle, and the post's one"
                // ⭐ D1362: the beasts aboard are rows of the boat's side, picked like a good.
                : w.Take.SingleOrDefault(l => l.Beast == 0 && l.Row.Visible) is not TradeLine cows || cows.Units.Text != "3" || cows.Worth.Text != "10" || (int)cows.Pick.MaxValue != 3
                    ? "the three cattle aboard are not a row of the boat's side at 10 a head, the posed 1,000 hundredths in Joe's scale (D1362, D1369)"
                // ⭐ D1369: the worth column reads in Joe's scale — the posed logs, 200 hundredths, read 2. Whole since D1371, as every
                // price the sim gives is (a part shown exactly is `SayWorth`'s, guarded in the sim's own tests).
                : w.Take.SingleOrDefault(l => l.Goods == Goods.Logs && l.Row.Visible) is not TradeLine logs || logs.Worth.Text != "2"
                    ? "the logs aboard, posed at 200 hundredths, do not read 2 in the worth column (D1369, D1371)"
                // ⭐ D1361: the winter guard says itself on the good's row.
                : fire.AtPost.TooltipText != orders[(int)Goods.Firewood].Short || !fire.AtPost.TooltipText.EndsWith("for the winter.", System.StringComparison.Ordinal)
                    ? "firewood's row does not say the winter guard holds it back (D1361)"
                // ⭐ D1363: every offer says why it is what it is, on its worth.
                : w.Give.SingleOrDefault(l => l.Goods == Goods.Firewood && l.Row.Visible) is not TradeLine firewoodSold || firewoodSold.Worth.TooltipText != OfferSaid
                    ? "the firewood for sale does not say why its offer is what it is (D1363)"
                : !w.Sides.Visible ? "the trade's tables are hidden with a boat docked"
                : rowsCut is not null ? rowsCut
                : !w.TradeNow.Disabled ? "Trade is lit with nothing picked"
                : w.Heads.Count != world.Config.Animals.Count || w.Heads.Any(h => !h.On.ButtonPressed || h.Kept.Text != "7 head kept")
                    ? "an order for beasts is not shown, one a kind (D1046)"
                // ⭐ A506: each kind's tile shows its own painted beast, found by its name — asked by the plural, the pig, hen and goat
                // were never found and showed the barn.
                : w.Heads.Where((h, k) => h.On.GetParent()?.GetParent()?.GetChild(0) is not UiIcon { Of: var of } || of != world.Config.Animals[k].Name).Any()
                    ? "a kind's tile on the Beasts tab does not show its own painted beast (A506)"
                : null;
            if (posed is not null)
            {
                return $"[widths] post: ❌ {posed}";
            }

            // ⭐ The trade's words: short of the take, red and unlit; covering it, lit, and the neighbour named.
            TradeLine iron = w.Take.First(l => l.Goods == Goods.Iron), wood = w.Give.First(l => l.Goods == Goods.Firewood);
            iron.Pick.Value = 2;
            wood.Pick.Value = 5;
            bool shortLit = !w.TradeNow.Disabled;
            string shortSaid = w.TradeSays.Text;
            wood.Pick.Value = 6;
            string coverSaid = w.TradeSays.Text;
            string? traded = shortLit ? "Trade is lit when the give falls short"
                : !shortSaid.Contains("would not", System.StringComparison.Ordinal) ? $"short, the trade says \"{shortSaid}\""
                : w.TradeNow.Disabled ? "Trade is unlit when the give covers the take"
                : coverSaid != "6 firewood for 2 iron: worth 6 for 6. Ashford would take it." ? $"covering, the trade says \"{coverSaid}\""
                : null;
            iron.Pick.Value = 0;
            TradeLine cattle = w.Take.First(l => l.Beast == 0);
            cattle.Pick.Value = 1;
            wood.Pick.Value = 10;
            string cowSaid = w.TradeSays.Text;
            bool cowLit = !w.TradeNow.Disabled;
            cattle.Pick.Value = 0;
            wood.Pick.Value = 0;
            traded ??= !cowLit || cowSaid != "10 firewood for 1 cattle: worth 10 for 10. Ashford would take it." ? $"a cow picked against firewood, the trade says \"{cowSaid}\" (D1362)" : null;
            if (traded is not null)
            {
                return $"[widths] post: ❌ {traded}";
            }

            // ⭐ Each tab inside the game, and no taller than 560 (D597).
            var sizes = new List<string>();
            for (int t = 0; t < w.Tabs.Count; t++)
            {
                w.Tabs[t].EmitSignal(BaseButton.SignalName.Pressed);
                ForceUpdateTransform();
                Vector2 wants = w.Panel.GetCombinedMinimumSize();
                string? tab = w.Pages.Where((p, i) => p.Visible != (i == t)).Any() ? "does not show its page alone"
                    : wants.X > Size.X - (2f * Edge) ? $"wants {wants.X:F0} of a {Size.X:F0} game"
                    : wants.Y > PostWindowTallest ? $"is {wants.Y:F0} tall, past {PostWindowTallest:F0} ({string.Join(", ", w.Pages[t].GetChildren().OfType<Control>().Select(k => $"{k.GetClass()} {k.GetCombinedMinimumSize().Y:F0}"))})"
                    : TheWindowOpensWhole(wants);
                if (tab is not null)
                {
                    return $"[widths] post: ❌ the {w.Tabs[t].Text} tab {tab}";
                }

                sizes.Add($"{w.Tabs[t].Text} {wants.X:F0} × {wants.Y:F0}");
            }

            // ⭐ The boat on the river, and no boat (D1091): the trade says plainly it waits for one tied up, and the empty tables
            // and their "worth 0" totals are not shown. ⛔ It said "Nothing aboard to trade for." under a line listing the cargo.
            WriteThePostsWindow(w, Posed(false, true));
            string comingSaid = w.TradeSays.Text;
            bool comingTables = w.Sides.Visible, comingLit = !w.TradeNow.Disabled;
            WriteThePostsWindow(w, Posed(false, false));
            string noneSaid = w.TradeSays.Text;
            bool noneTables = w.Sides.Visible;
            WriteThePostsWindow(w, Posed(true, false));
            string? untied = comingSaid != TheBoatIsNotTiedUpYet ? $"with the boat on the river the trade says \"{comingSaid}\""
                : comingTables ? "with the boat on the river the trade's empty tables show"
                : comingLit ? "Trade is lit with the boat on the river"
                : noneSaid != NoBoatIsTiedUp ? $"with no boat the trade says \"{noneSaid}\""
                : noneTables ? "with no boat the trade's empty tables show"
                : !w.Sides.Visible ? "the trade's tables stay hidden once a boat ties up"
                : null;
            if (untied is not null)
            {
                return $"[widths] post: ❌ {untied}";
            }

            w.Tabs[KeepTab].EmitSignal(BaseButton.SignalName.Pressed);

            // ⭐ The real controls against the real world.
            KeepLine liveFire = w.Keep[(int)Goods.Firewood];
            liveFire.Keep.SetValueNoSignal(300);
            liveFire.Sells.EmitSignal(BaseButton.SignalName.Toggled, true);
            bool sold = world.TradeKeep.For(Goods.Firewood) == 300;
            liveFire.Sells.EmitSignal(BaseButton.SignalName.Toggled, false);
            bool unsold = world.TradeKeep.For(Goods.Firewood) is null && (int)liveFire.Keep.Value == 300;
            BuyLine liveBuy = w.Buy[(int)Goods.Firewood];
            liveBuy.UpTo.Value = 200;
            bool bought = world.TradeBuy.For(Goods.Firewood) == 200;
            liveFire.Sells.EmitSignal(BaseButton.SignalName.Toggled, true);
            string bothSaid = w.Verdict.Text;
            bool both = world.TradeKeep.For(Goods.Firewood) is not null;
            liveBuy.UpTo.Value = 0;
            bool cleared = world.TradeBuy.For(Goods.Firewood) is null && world.TradeKeep.For(Goods.Firewood) is null;

            w.TradeNow.EmitSignal(BaseButton.SignalName.Pressed);
            string tradeSaid = w.Verdict.Text;
            w.SendOn.EmitSignal(BaseButton.SignalName.Pressed);
            string sendSaid = w.Verdict.Text;
            w.Verdict.Text = string.Empty; // its own words, not Send's left standing
            w.Wait.EmitSignal(BaseButton.SignalName.Pressed);
            string waitSaid = w.Verdict.Text;
            bool hadNoPasture = world.SetTradeBuyHead(1).Allowed is false;
            world.SetTradeBuyHead(null);
            w.Heads[0].On.EmitSignal(BaseButton.SignalName.Toggled, true);
            string headSaid = w.Verdict.Text;
            if (!hadNoPasture)
            {
                world.SetTradeBuyHead(null);
            }

            // ⭐ The sheep's tile (D1046) acts on the sheep's order, and with no barn picked for sheep says to pick one.
            bool hadNoFold = world.SetTradeBuyHead(1, 1).Allowed is false;
            world.SetTradeBuyHead(null, 1);
            w.Heads[1].On.EmitSignal(BaseButton.SignalName.Toggled, true);
            string sheepSaid = w.Verdict.Text;
            bool sheepOrdered = world.TradeBuyHeadOf(1) is not null;
            world.SetTradeBuyHead(null, 1);

            string? driven = !sold ? "ticking firewood did not set its keep"
                : !unsold ? "unticking firewood did not clear its keep, or lost its number (T4)"
                : !bought ? "Buy in's number did not set the buy"
                : both || !bothSaid.Contains("bought or sold", System.StringComparison.Ordinal) ? $"a good bought was ticked to sell: \"{bothSaid}\""
                : !cleared ? "Buy in's 0 left an order"
                : world.BoatIsDocked || tradeSaid != "No boat is tied up at the post." ? $"Trade with no boat said \"{tradeSaid}\""
                : sendSaid != "No boat is tied up at the post." ? $"Send the boat on with no boat said \"{sendSaid}\""
                : waitSaid != "No boat is tied up at the post." ? $"Ask it to wait with no boat said \"{waitSaid}\" (D1364)"
                : hadNoPasture && !headSaid.Contains("pasture", System.StringComparison.Ordinal) ? $"beasts with no pasture said \"{headSaid}\""
                : hadNoFold && (sheepOrdered || !sheepSaid.Contains("barn's card", System.StringComparison.Ordinal)) ? $"sheep with no sheep barn said \"{sheepSaid}\""
                : !hadNoFold && !sheepOrdered ? "the sheep's tile did not set the sheep's order"
                : null;
            return driven is null
                ? $"[widths] post: ✅ the ledger's four tabs, each its page alone and inside the game ({string.Join(", ", sizes)}; game {Size.X:F0} × {Size.Y:F0}, tallest {PostWindowTallest:F0}), opening whole in it, in 1,441 × 810 and in 1,280 × 720, and beside the card on a wide screen (D1083); {orders.Length} goods named in words on Keep and Buy in; its orders read back; the trade's words short and covering, Trade lit only when the give covers; Keep and Buy in show {PostListRows} whole rows of goods and the trade's lists theirs, never part of one (D1091); with the boat on the river or none, the trade says so and its empty tables are hidden (D1091); Keep's tick sells, unsells and keeps its number; a good bought cannot be ticked; Buy in's 0 clears; Trade and Send the boat on with no boat say why; beasts with no pasture are refused with the reason; the sheep's refused with no sheep barn and the barn's card named"
                : $"[widths] post: ❌ {driven}";
        }
        finally
        {
            w.Tabs[KeepTab].EmitSignal(BaseButton.SignalName.Pressed);
            w.Panel.Visible = wasOpen;
        }
    }

    /// <summary>
    /// <c>region:</c> (D606) — the region's window posed at its fullest (three neighbours with the longest names and every
    /// sentence they can say), each name showing and its words wrapped inside the window; asleep, the one sentence that says
    /// when it wakes; and the post's window's button opens it.
    /// </summary>
    private string TheRegionIsSaid()
    {
        RegionWindow w = EnsureTheRegionWindow();
        bool wasOpen = w.Panel.Visible;
        w.Panel.Visible = true;
        try
        {
            string words = "Up the river. Has plenty of stone, iron, iron tools, leather and cattle. Running low on bread. "
                + "Short of firewood, fish, wheat and flour. Has enough logs. Ashford is short of firewood and has plenty of "
                + "stone: 3 firewood buys 1 stone. Ashford is short of fish and has plenty of iron: 7 fish buys 2 iron.";
            var said = Enumerable.Range(0, 3).Select(n => (new string((char)('A' + n), SimWorld.NameLengthLimit), words)).ToList();
            WriteTheRegionWindow(w, said);
            ForceUpdateTransform();
            Vector2 wants = w.Panel.GetCombinedMinimumSize();
            var nameless = w.Rows.Take(3).Where(r => !r.Name.Visible || r.Name.Text.Length == 0 || r.Name.GetCombinedMinimumSize().X < 10f).Count();
            string? fault = nameless > 0 ? $"{nameless} neighbours show no name"
                : w.Rows.Take(3).Any(r => !r.Words.Visible || r.Words.Text != words) ? "a neighbour's words do not show"
                : w.Asleep.Visible ? "the sleeping sentence shows over a woken region"
                : wants.X > Size.X - (2f * Edge) ? $"the window wants {wants.X:F0} of a {Size.X:F0} game"
                : wants.Y > RegionWindowTallest ? $"the window is {wants.Y:F0} tall with three neighbours, past {RegionWindowTallest:F0}"
                : null;
            if (fault is not null)
            {
                return $"[widths] region: ❌ {fault}";
            }

            WriteTheRegionWindow(w, System.Array.Empty<(string, string)>());
            if (!w.Asleep.Visible || w.Rows.Any(r => r.Name.Visible || r.Words.Visible))
            {
                return "[widths] region: ❌ asleep, the window still shows neighbours or not the sentence that says when it wakes";
            }

            // The post's window's button opens it.
            w.Panel.Visible = false;
            PostWindow post = EnsureThePostsWindow();
            Button? button = post.Panel.FindChildren("*", nameof(Button), true, false).OfType<Button>().FirstOrDefault(b => b.Text == "The region");
            button?.EmitSignal(BaseButton.SignalName.Pressed);
            return button is null ? "[widths] region: ❌ the post's window has no button for the region"
                : !w.Panel.Visible ? "[widths] region: ❌ the post's window's button did not open the region"
                : $"[widths] region: ✅ three neighbours with the longest names, each named and its words wrapped, {wants.X:F0} × {wants.Y:F0}; asleep, the sentence that says when it wakes; the post's window opens it";
        }
        finally
        {
            w.Panel.Visible = wasOpen;
        }
    }

    /// <summary>
    /// <c>fence:</c> (D599, D610) — a posed round pasture's fence drawn <b>round</b>: one open line, no corner sharper than
    /// 45°, every point within half a tile of a wall, every wall reached, and the gap exactly at the gate; a yard's fence
    /// side on its tile's real edge; and the barn card's fence row in each state: <i>Fence the pasture</i> (disabled with
    /// its reason when refused), <i>Cancel the fence</i>, <i>Take the fence down</i>. The view cannot raise a barn (D596),
    /// so both are posed facts.
    /// </summary>
    private string TheFenceIsDrawnAndItsButtonFollowsIt()
    {
        var faults = new List<string>();

        // A disc 3.6 tiles across its radius, as the round brush paints one, with the gate on the east of its middle row.
        var pasture = new List<GridPos>();
        for (int y = 15; y <= 25; y++)
        {
            for (int x = 15; x <= 25; x++)
            {
                if (((x - 20) * (x - 20)) + ((y - 20) * (y - 20)) <= 12.96f)
                {
                    pasture.Add(new GridPos(x, y));
                }
            }
        }

        var gate = new GridPos(24, 20);
        List<(GridPos From, GridPos To)> edges = ZoneMap.FenceEdges(
            pasture, new[] { gate }, System.Array.Empty<GridPos>(), out (GridPos Yard, GridPos Lane)? opening);
        var middle = new Vector2(23.5f, 20f);
        List<Vector2[]> lines = VillageMap.PastureFenceLines(pasture, opening);
        var drawn = lines.Select(l => l.Select(v => VillageMap.InTileSpace(v, SubTile.PerTile)).ToArray()).ToList();

        // The walls in tile space: the side two tiles share, a tile long.
        var walls = edges.Select(e => WallSide(e.From, e.To)).ToList();
        if (opening is not { } g || g.Lane != gate)
        {
            faults.Add("the posed pasture has no gate where it was asked for");
        }

        if (drawn.Count != 1 || drawn[0].Length < 8 || drawn[0][0].DistanceTo(drawn[0][^1]) < 0.9f)
        {
            faults.Add($"the round pasture drew {drawn.Count} line(s), not one open line");
        }
        else
        {
            Vector2[] line = drawn[0];
            float sharpest = 0f;
            for (int k = 1; k < line.Length - 1; k++)
            {
                Vector2 into = line[k] - line[k - 1];
                Vector2 outOf = line[k + 1] - line[k];
                if (into.LengthSquared() > 1e-8f && outOf.LengthSquared() > 1e-8f)
                {
                    sharpest = Mathf.Max(sharpest, Mathf.RadToDeg(Mathf.Abs(into.AngleTo(outOf))));
                }
            }

            if (sharpest >= 45f)
            {
                faults.Add($"a corner turns {sharpest:F0}° — a stair, not a curve");
            }

            float furthest = line.Max(v => walls.Min(w => v.DistanceTo(Geometry2D.GetClosestPointToSegment(v, w.A, w.B))));
            if (furthest > 0.5f)
            {
                faults.Add($"a point stands {furthest:F2} tiles from any wall");
            }

            int unreached = walls.Count(w => line.All(v => v.DistanceTo((w.A + w.B) / 2f) > 0.6f));
            if (unreached > 0)
            {
                faults.Add($"{unreached} of {walls.Count} walls have no fence drawn by them");
            }

            if (line.Any(v => v.DistanceTo(middle) < 0.49f))
            {
                faults.Add("the fence is drawn across its gate");
            }

            if (Mathf.Abs(line[0].DistanceTo(middle) - 0.5f) > 0.01f || Mathf.Abs(line[^1].DistanceTo(middle) - 0.5f) > 0.01f)
            {
                faults.Add($"the line ends {line[0].DistanceTo(middle):F2} and {line[^1].DistanceTo(middle):F2} from the gate's middle, not at its posts");
            }
        }

        // ⛔ And a block with the gate in the middle of a long straight side, where a rounded loop has no points of its own
        // (`livestock.md §0.2`'s 8 × 5 example). The first draft drew this gate shut; the disc above could not see it.
        var block = new List<GridPos>();
        for (int y = 40; y < 45; y++)
        {
            for (int x = 40; x < 48; x++)
            {
                block.Add(new GridPos(x, y));
            }
        }

        ZoneMap.FenceEdges(block, new[] { new GridPos(44, 39) }, System.Array.Empty<GridPos>(), out (GridPos Yard, GridPos Lane)? blockGate);
        List<Vector2[]> blockLines = VillageMap.PastureFenceLines(block, blockGate);
        var blockMiddle = new Vector2(44f, 39.5f);
        if (blockLines.Count != 1
            || blockLines[0].Select(v => VillageMap.InTileSpace(v, SubTile.PerTile)).Any(v => v.DistanceTo(blockMiddle) < 0.49f)
            || Mathf.Abs(VillageMap.InTileSpace(blockLines[0][0], SubTile.PerTile).DistanceTo(blockMiddle) - 0.5f) > 0.01f)
        {
            faults.Add("an 8 × 5 block's gate, in the middle of its long side, is not drawn open at its posts");
        }

        // A yard's fence side on its tile's real edge — the tile at (10, 10) spans 9.5 to 10.5 (D338's eighth, D610).
        (Vector2 from, Vector2 to) = VillageMap.FenceSide(new GridPos(10, 10), 0, -1);
        Vector2 a = VillageMap.InTileSpace(from, SubTile.PerTile);
        Vector2 b = VillageMap.InTileSpace(to, SubTile.PerTile);
        if (a.DistanceTo(new Vector2(9.5f, 9.5f)) > 0.001f || b.DistanceTo(new Vector2(10.5f, 9.5f)) > 0.001f)
        {
            faults.Add($"a yard's north side is drawn from {a} to {b}, not along its tile's edge");
        }

        if (WithAPosedCard(card =>
            {
                CardControls c = card.Controls;
                if (c.FenceRow is null)
                {
                    return "a workplace card has no fence row";
                }

                var said = new List<string>();
                foreach ((PastureFenceState state, bool refused, string expected) in new[]
                {
                    (PastureFenceState.None, false, "Fence the pasture"),
                    (PastureFenceState.None, true, "Fence the pasture"),
                    (PastureFenceState.Site, false, "Cancel the fence"),
                    (PastureFenceState.Standing, false, "Take the fence down"),
                    (PastureFenceState.ComingDown, false, "Keep the fence"),
                })
                {
                    WriteTheFenceRow(c, new FenceFacts(state, "posed", refused));
                    if (c.FenceButton!.Text != expected || c.FenceButton.Disabled != refused)
                    {
                        said.Add($"{state}{(refused ? " refused" : string.Empty)} reads \"{c.FenceButton.Text}\"{(c.FenceButton.Disabled ? " (disabled)" : string.Empty)}");
                    }
                }

                return said.Count == 0 ? null : string.Join("; ", said);
            }) is string rowFault)
        {
            faults.Add("the fence row: " + rowFault);
        }

        return faults.Count == 0
            ? $"[widths] fence: ✅ a round pasture's fence drawn as one curve ({pasture.Count} tiles, {edges.Count} walls; no corner past 45°, within half a tile of its walls, open at the gate's posts) and an 8 × 5 block's open mid-side; a yard's side on its tile's edge; the barn card's button reads Fence the pasture (disabled when refused) / Cancel the fence / Take the fence down / Keep the fence"
            : $"[widths] fence: ❌ {string.Join("; ", faults)}";

        // The side two tiles share, in tile space (a tile's centre is its whole coordinate).
        static (Vector2 A, Vector2 B) WallSide(GridPos from, GridPos to)
        {
            var mid = new Vector2((from.X + to.X) / 2f, (from.Y + to.Y) / 2f);
            var along = from.X == to.X ? new Vector2(0.5f, 0f) : new Vector2(0f, 0.5f);
            return (mid - along, mid + along);
        }
    }

    /// <summary>
    /// <c>market limits:</c> (D612) — a market's <i>Keeps up to</i> rows posed through the game's own writer: the caption says
    /// how much of the room is kept, each box stops at what the others leave and shows what the counter keeps, <i>clear</i>
    /// only on a set limit — and a ceiling dropped under the shown value fires no <c>ValueChanged</c>, which would set a
    /// limit nobody typed. On a real store's card (the view cannot raise a market, D596).
    /// </summary>
    private string TheMarketCardStopsAtTheRoom()
    {
        StoreBuilding? any = _loop.World.StoreBuildings.FirstOrDefault();
        if (any is null)
        {
            return "[widths] market limits: ❌ no store to open a card on";
        }

        OpenCard(new CardSubject(CardKind.Store, any.Id));
        Card? card = _cards.Find(c => c.Subject.Kind == CardKind.Store && c.Subject.Id == any.Id);
        if (card is null)
        {
            return "[widths] market limits: ❌ the store's card did not open";
        }

        var faults = new List<string>();
        try
        {
            CardControls c = card.Controls;
            if (c.Limits.Count == 0 || c.LimitCaption is null)
            {
                return "[widths] market limits: ❌ a store card has no limit rows";
            }

            WriteTheMarketLimits(c, 5000, 8000, 1000, _ => new MarketLimitFacts(true, 1000, 3000, false));
            if (!c.LimitCaption.Text.Contains("5,000 of its 8,000", System.StringComparison.Ordinal))
            {
                faults.Add($"the caption reads \"{c.LimitCaption.Text}\"");
            }

            foreach ((Goods goods, Control cell, SpinBox amount, Button clear) in c.Limits)
            {
                if (!cell.Visible || (int)amount.MaxValue != 3000 || (int)amount.Value != 1000 || !clear.Disabled)
                {
                    faults.Add($"{goods}: max {amount.MaxValue}, shows {amount.Value}, clear {(clear.Disabled ? "off" : "on")}");
                }
            }

            // The trap: a box showing 2,500 whose ceiling drops to 1,000 must not fire a change on the way down.
            WriteTheMarketLimits(c, 8000, 8000, 1000, _ => new MarketLimitFacts(true, 2500, 2500, true));
            int fired = 0;
            void Count(double _) => fired++;
            foreach ((Goods _, Control _, SpinBox amount, Button _) in c.Limits)
            {
                amount.ValueChanged += Count;
            }

            WriteTheMarketLimits(c, 8000, 8000, 1000, _ => new MarketLimitFacts(true, 1000, 1000, false));
            foreach ((Goods _, Control _, SpinBox amount, Button _) in c.Limits)
            {
                amount.ValueChanged -= Count;
            }

            if (fired > 0)
            {
                faults.Add($"a ceiling dropped under the shown value fired {fired} change(s) — a limit nobody typed");
            }

            if (c.Limits.Any(l => (int)l.Amount.Value != 1000 || (int)l.Amount.MaxValue != 1000))
            {
                faults.Add("after the ceiling dropped, a box does not show 1,000 of at most 1,000");
            }
        }
        finally
        {
            CloseCard(card);
        }

        return faults.Count == 0
            ? $"[widths] market limits: ✅ the caption says 5,000 of its 8,000 kept; each box stops at what the others leave and shows what the counter keeps; clear only on a set limit; a ceiling dropped under the shown value fired no change"
            : $"[widths] market limits: ❌ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// <c>quarry claim:</c> (D613) — a posed claimed seam drawn as its palisade: one closed line round it, no corner sharper
    /// than 45°, every point within half a tile of the seam's edge, a post about every tile of it; and the brush offered to
    /// no trade whose ground is claimed (the quarrier and the miner) while every painted trade keeps it. The view cannot raise
    /// a quarry (D596), so the seam is posed.
    /// </summary>
    private string TheClaimedSeamIsStakedRound()
    {
        var faults = new List<string>();
        var seam = new List<GridPos>
        {
            new(30, 30), new(31, 30), new(32, 30), new(30, 31), new(31, 31), new(30, 32), new(29, 33),
        };
        var set = seam.ToHashSet();
        var sides = new List<(Vector2 A, Vector2 B)>();
        foreach (GridPos t in seam)
        {
            foreach ((int dx, int dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0) })
            {
                if (!set.Contains(new GridPos(t.X + dx, t.Y + dy)))
                {
                    var mid = new Vector2(t.X + (dx / 2f), t.Y + (dy / 2f));
                    var along = dx == 0 ? new Vector2(0.5f, 0f) : new Vector2(0f, 0.5f);
                    sides.Add((mid - along, mid + along));
                }
            }
        }

        // ⚠️ (29, 33) touches the rest only at a corner — one seam (D561: eight neighbours), two pieces on the ground — so it
        // is staked as two rings: the palisade goes round what is drawn, and a ring across a corner would stake grass.
        List<Vector2[]> lines = VillageMap.PastureFenceLines(seam, null);
        if (lines.Count != 2 || lines.Any(l => l.Length < 4 || l[0].DistanceTo(l[^1]) > 0.001f))
        {
            faults.Add($"the seam drew {lines.Count} line(s), not a closed ring round each of its two pieces");
        }
        else
        {
            Vector2[] drawn = lines.SelectMany(l => l).Select(v => VillageMap.InTileSpace(v, SubTile.PerTile)).ToArray();
            float furthest = drawn.Max(v => sides.Min(e => v.DistanceTo(Geometry2D.GetClosestPointToSegment(v, e.A, e.B))));
            if (furthest > 0.5f)
            {
                faults.Add($"a stake stands {furthest:F2} tiles from the seam's edge");
            }

            // Each ring on its own — the jump from one ring's end to the next one's start is not a corner.
            float sharpest = 0f;
            foreach (Vector2[] ring in lines)
            {
                for (int k = 1; k < ring.Length - 1; k++)
                {
                    Vector2 into = ring[k] - ring[k - 1];
                    Vector2 outOf = ring[k + 1] - ring[k];
                    if (into.LengthSquared() > 1e-8f && outOf.LengthSquared() > 1e-8f)
                    {
                        sharpest = Mathf.Max(sharpest, Mathf.RadToDeg(Mathf.Abs(into.AngleTo(outOf))));
                    }
                }
            }

            if (sharpest >= 45f)
            {
                faults.Add($"a corner turns {sharpest:F0}°");
            }

            int posts = lines.Sum(l => VillageMap.PalisadePosts(l).Count);
            if (posts < sides.Count * 6 / 10 || posts > sides.Count * 12 / 10)
            {
                faults.Add($"{posts} posts round a seam {sides.Count} tile-sides long — not one a tile");
            }
        }

        foreach (JobKind claims in new[] { JobKind.Quarrier, JobKind.Miner })
        {
            if (GroundIsPaintedFor(claims, _loop.World))
            {
                faults.Add($"the {claims}'s card still offers the brush");
            }
        }

        foreach (JobKind painted in new[] { JobKind.Farmer, JobKind.Forester, JobKind.Herdsman })
        {
            if (!GroundIsPaintedFor(painted, _loop.World))
            {
                faults.Add($"the {painted}'s card lost the brush");
            }
        }

        return faults.Count == 0
            ? $"[widths] quarry claim: ✅ a posed seam of {seam.Count} tiles staked round, a closed ring round each of its two pieces, within half a tile of its edge, no corner past 45°, a post a tile; the quarrier's and the miner's cards offer no brush, the farmer's, forester's and herder's keep it"
            : $"[widths] quarry claim: ❌ {string.Join("; ", faults)}";
    }

    /// <summary>Open a card on the first workplace, hand it to <paramref name="pose"/>, and close it again.</summary>
    private string? WithAPosedCard(System.Func<Card, string?> pose)
    {
        // Any workplace, a site as well: the writers are posed, and a site's card builds the same Settings fold.
        Workplace? any = _loop.World.Workplaces.FirstOrDefault();
        if (any is null)
        {
            return "no workplace to pose a card on";
        }

        OpenCard(new CardSubject(CardKind.Workplace, any.Id));
        Card? card = _cards.Find(c => c.Subject.Kind == CardKind.Workplace && c.Subject.Id == any.Id);
        if (card is null)
        {
            return "the card did not open";
        }

        RefreshCards(_loop.World);
        try
        {
            return pose(card);
        }
        finally
        {
            CloseCard(card);
        }
    }
}
