using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The trading post's window (D597, `specs/trade.md §4.5`; Joe, D587 call 6) — opened from the post's card. ⭐ <b>Since
/// D1080 the ledger</b> (`specs/trade-window.md §6`, Joe's pick of the art lane's mock A): four tabs, <b>Keep · Trade · Buy in ·
/// Beasts</b>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Joe, playing D596:</b> <i>"trading post window is way too long. do multiple columns or something? the colors in the
/// trading post window dont tell me anything. they need text labels too."</i> The orders lived in the card's Settings fold,
/// 268 wide: the dropdown and the number took every pixel and each good's name clipped to nothing — and the probe, which
/// measured minimum widths, passed, because a clipped label's minimum is zero. So the orders moved to a window of their
/// own, <b>every good named in words</b>, and the probe asks that every name shows.
/// </para>
/// <para>
/// <b>Joe, picking the look (D1080):</b> <i>"Go with version A Rename tabs Keep · Trade · Buy in · Beasts, whole-number prices
/// … A tick beside the keep number include beast pictures"</i>. One dropdown a good (— / sell above / buy up to) became two
/// tabs: <i>Keep</i>, a tick and a number (unticked, never sold), and <i>Buy in</i>, a number (0, never). <i>Trade</i> is the
/// hand trade (D1076), and <i>Beasts</i> a tile a kind.
/// </para>
/// <para>
/// ⭐ <b>One window for the village</b>, not one per post: the orders are the village's (<c>TradeKeep</c>,
/// <c>TradeBuy</c>, <c>TradeBuyHead</c>), whichever post the merchant carries them to. Its controls act on the world;
/// the writer (<see cref="WriteThePostsWindow"/>) takes facts, so the probe can pose it without a post standing.
/// </para>
/// </remarks>
public partial class Main
{
    /// <summary>One good's row on the Keep tab: the tick (sold or not), the number kept, and where the good is.</summary>
    private sealed record KeepLine(Goods Goods, HBoxContainer Row, Label Name, CheckBox Sells, SpinBox Keep, Label Village, Label AtPost);

    /// <summary>One good's row on the Buy in tab: the number bought up to (0, never) and what the village holds.</summary>
    private sealed record BuyLine(Goods Goods, HBoxContainer Row, Label Name, SpinBox UpTo, Label Held, Label Waits);

    /// <summary>One good's row on one side of the Trade tab — aboard the boat, or at the post for sale — and its worth a unit.</summary>
    private sealed class TradeLine
    {
        public required Goods Goods { get; init; }
        public required HBoxContainer Row { get; init; }
        public required Label Units { get; init; }
        public required Label Name { get; init; }

        /// <summary>The good's name in a sentence — the boat line's own (<c>ShownNameOf</c>), not the row's capitalised one.</summary>
        public required string Said { get; init; }
        public required Label Worth { get; init; }
        public required SpinBox Pick { get; init; }

        /// <summary>The day's rate for one unit (§5.4 A: it moves within a visit, so it is read afresh each time).</summary>
        public int Each { get; set; }

        /// <summary>⭐ A beast's row on the boat's side (`trade-economy.md §5`, D1362): its animal row, or -1 for a good's.</summary>
        public int Beast { get; init; } = -1;
    }

    /// <summary>One kind's tile on the Beasts tab.</summary>
    private sealed record BeastTile(CheckBox On, SpinBox Amount, Label Kept);

    /// <summary>The window's controls, built once the first time it is opened.</summary>
    private sealed class PostWindow
    {
        public required PanelContainer Panel { get; init; }
        public required Label Title { get; init; }
        public required Label Staffed { get; init; }
        public required Label Works { get; init; }
        public required Label Verdict { get; init; }

        /// <summary>The four tabs' buttons and pages, Keep · Trade · Buy in · Beasts (T2), in that order.</summary>
        public List<Button> Tabs { get; } = new();
        public List<Control> Pages { get; } = new();

        // ---- Keep ----
        public required Label PostFill { get; init; }
        public required Label Region { get; init; }
        public required Label Note { get; init; }
        public required GridContainer KeepGrid { get; init; }
        public List<KeepLine> Keep { get; } = new();

        /// <summary>The Keep list's groups' headings (D1272).</summary>
        public List<GridGroup> KeepGroups { get; } = new();

        // ---- Trade ----
        public required Label BoatLine { get; init; }
        public required Button SendOn { get; init; }

        /// <summary><i>Ask it to wait</i> (D1364): five days more a press, ten at most a visit, never past what gets it home by winter.</summary>
        public required Button Wait { get; init; }
        public required Button TradeNow { get; init; }
        public required Label TradeSays { get; init; }
        public required Label TakeTotal { get; init; }
        public required Label GiveTotal { get; init; }

        /// <summary>The two tables and their totals — shown only while a boat is tied up (D1091).</summary>
        public required Control Sides { get; init; }

        /// <summary>A boat is tied up at the post — the only time there is anything to trade (`WhatTheBoatTrades`).</summary>
        public bool Docked { get; set; }

        /// <summary>A boat is on the river, coming to the post and not tied up yet (`SayWhenTheBoatIsDue`'s own test).</summary>
        public bool BoatComing { get; set; }
        public List<TradeLine> Take { get; } = new();
        public List<TradeLine> Give { get; } = new();

        /// <summary>The neighbour whose boat is tied up — named in the trade's words.</summary>
        public string Neighbour { get; set; } = string.Empty;

        // ---- Buy in ----
        public required GridContainer BuyGrid { get; init; }
        public required Label BuyWaits { get; init; }
        public List<BuyLine> Buy { get; } = new();

        /// <summary>The Buy in list's groups' headings (D1272).</summary>
        public List<GridGroup> BuyGroups { get; } = new();

        // ---- Beasts ----
        public List<BeastTile> Heads { get; } = new();

        /// <summary>Every list that scrolls past <see cref="PostListRows"/> rows (D662), sized to its own rows until then.</summary>
        public List<PostList> Lists { get; } = new();

        /// <summary>The post the window was opened from — its name in the title, and the window closes if it goes.</summary>
        public int PostId { get; set; }
    }

    /// <summary>A list that scrolls, and how many rows of column heads stand above its goods inside it (they scroll with it).</summary>
    private sealed record PostList(ScrollContainer Scroll, int HeadRows);

    private PostWindow? _postWindow;

    /// <summary>The first tab, Keep — open when the window first opens (T2: Keep · Trade · Buy in · Beasts).</summary>
    private const int KeepTab = 0;

    /// <summary>Open the post's window over the map, for this post (the card's button).</summary>
    private void OpenThePostsWindow(int postId)
    {
        PostWindow w = EnsureThePostsWindow();
        w.PostId = postId;
        bool opens = !w.Panel.Visible;
        w.Panel.Visible = true;
        RaiseToTheFront(w.Panel);
        RefreshThePostsWindow(_loop.World);

        // ⚠️ Placed after the refresh, so its width is the one its words take.
        if (opens)
        {
            OpenAt(w.Panel, WhereThePostsWindowOpens(Size), PostWindowTallest);
        }
    }

    /// <summary>
    /// Where the window opens in a game this size: beside the left column and the card, moved in until all of it, as tall as
    /// any tab may stand, is inside the game with a margin to spare (D1083). ⛔ It opened beside the card whatever its width,
    /// and on Joe's 2,560 × 1,440 screen — 1,441 wide to the game — 868 wide at 693 ran 120 past the right edge, the region's
    /// words, the ✕ and the ends of Keep's lines cut. The mocks were 760 wide.
    /// </summary>
    private Vector2 WhereThePostsWindowOpens(Vector2 game) => WhereItStands(
        new Vector2(Edge + DefaultPanelWidth + CardWidth + 32f, TopOfTheLeftColumn() + 26f),
        new Vector2(_postWindow!.Panel.GetCombinedMinimumSize().X + Edge, Mathf.Min(PostWindowTallest, RoomAboveTheBar(game.Y, _uiScale))),
        game,
        byHand: false);

    /// <summary>Build the window once — the head, the four tabs, every good a row on the tabs that list goods.</summary>
    private PostWindow EnsureThePostsWindow()
    {
        if (_postWindow is not null)
        {
            return _postWindow;
        }

        SimWorld world = _loop.World;
        // ⚠️ A FIXED WIDTH, so the sentences wrap at it: unconstrained, a wrapping label measures its height at its narrowest
        // and the window stood 641 tall (D597's first probe).
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, Visible = false, CustomMinimumSize = new Vector2(PostWindowWidth, 0) };
        panel.AddThemeStyleboxOverride("panel", PanelSkin());
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        panel.AddChild(column);

        // ---- head: grip · name · − n of m + · works · ⌖ · The region · Card · ✕ (6.1) ----
        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop };
        head.AddThemeConstantOverride("separation", 6);
        Label grip = Muted("⋮⋮");
        grip.TooltipText = "Drag to move this window"; // the Menu's grips' words (D1290)
        grip.MouseFilter = MouseFilterEnum.Stop;
        grip.MouseDefaultCursorShape = CursorShape.Move;
        head.AddChild(grip);
        Label title = InTheHeadingFace("the trading post", 20); // as the Chronicle's and the records' (A632)
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.MouseFilter = MouseFilterEnum.Stop;
        title.ClipText = true;
        title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        title.CustomMinimumSize = new Vector2(PostTitleWidth, 0);
        head.AddChild(title);

        // The merchant's staffing, the card's own − n of m + (Q7).
        var fewer = new Button { Text = "−", TooltipText = "One fewer merchant at the post." };
        Label staffed = Body(string.Empty);
        var more = new Button { Text = "+", TooltipText = "One more merchant at the post." };
        UiLook.Square(fewer);
        UiLook.Square(more);
        UiLook.OnTheBand(staffed, faint: false);
        head.AddChild(fewer);
        head.AddChild(staffed);
        head.AddChild(more);
        Label works = Muted(string.Empty);
        works.MouseFilter = MouseFilterEnum.Stop;
        UiLook.OnTheBand(works, faint: true);
        head.AddChild(works);

        var locate = new Button { Text = "⌖", Flat = true, TooltipText = "Centre the map on the post." };
        UiLook.Square(locate);
        head.AddChild(locate);

        // ⭐ The region's window (commit 7): the neighbours, what they have and want, and the rates for these orders.
        var region = new Button { Text = "The region", TooltipText = "The neighbours: what they have plenty of, what they are short of, and their rates for these orders." };
        region.Pressed += OpenTheRegionWindow;
        head.AddChild(region);

        // The post's card — its merchant's seat and its settings — since a click on the post opens this window (D607).
        var card = new Button { Text = "Card", TooltipText = "The post's card: its merchant and its settings." };
        head.AddChild(card);
        var close = new Button { Text = "✕", Flat = true, TooltipText = "Close this window" }; // the Menu's windows' words (D1290)
        head.AddChild(close);
        UiLook.WindowHead(head, grip, title, close);
        column.AddChild(head);

        // ---- the tabs (T2), a word each ----
        var tabRow = new HBoxContainer();
        tabRow.AddThemeConstantOverride("separation", 4);
        column.AddChild(tabRow);
        var tabGroup = new ButtonGroup();

        // The last order's refusal or warning, under the tabs on every one of them.
        Label verdict = Wrapped(Muted(string.Empty));
        verdict.CustomMinimumSize = new Vector2(PostWindowWidth - 40f, 0);
        verdict.Visible = false;
        column.AddChild(verdict);

        // ---- Keep (6.2) ----
        var keepPage = new VBoxContainer();
        keepPage.AddThemeConstantOverride("separation", 6);
        var keepGrid = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        keepGrid.AddThemeConstantOverride("h_separation", 24);
        keepGrid.AddThemeConstantOverride("v_separation", 4);
        keepGrid.AddChild(ColumnHeads(("good", PostNameWidth + UiIcons.Side + 4f), ("hold at post", PostTickWidth + PostAmountWidth + 4f), ("village", PostHeldWidth), ("at post", PostHeldWidth)));
        keepGrid.AddChild(ColumnHeads(("good", PostNameWidth + UiIcons.Side + 4f), ("hold at post", PostTickWidth + PostAmountWidth + 4f), ("village", PostHeldWidth), ("at post", PostHeldWidth)));
        ScrollContainer keepScroll = ScrollingList(keepGrid);
        keepPage.AddChild(keepScroll);
        Label postFill = Muted(string.Empty);
        keepPage.AddChild(postFill);

        // ⭐ The region, a line a neighbour (Joe, D607: the window had "no region"), and what the post will do — at the Keep
        // tab's foot since D1080; *The region* in the head has the rates.
        Label regionLines = Wrapped(Muted(string.Empty));
        regionLines.CustomMinimumSize = new Vector2(PostWindowWidth - 40f, 0);
        keepPage.AddChild(regionLines);
        Label note = Wrapped(Body(string.Empty));
        note.CustomMinimumSize = new Vector2(PostWindowWidth - 40f, 0);
        keepPage.AddChild(note);

        // ---- Trade (6.3) ----
        var tradePage = new VBoxContainer();
        tradePage.AddThemeConstantOverride("separation", 6);
        var boat = new HBoxContainer();
        boat.AddThemeConstantOverride("separation", 8);
        Label boatLine = Wrapped(Muted(string.Empty));
        boatLine.CustomMinimumSize = new Vector2(PostWindowWidth - 260f, 0); // 200 until D1364 gave the row its second button
        boatLine.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        boat.AddChild(boatLine);
        var wait = new Button { Text = "Ask it to wait" };
        boat.AddChild(wait);
        var sendOn = new Button { Text = "Send the boat on" };
        boat.AddChild(sendOn);
        tradePage.AddChild(boat);

        var sides = new HBoxContainer();
        sides.AddThemeConstantOverride("separation", 24);
        var takeSide = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var giveSide = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        sides.AddChild(takeSide);
        sides.AddChild(giveSide);
        takeSide.AddChild(ColumnHeads(("aboard", PostHeldWidth), ("good", PostNameWidth + UiIcons.Side + 4f), ("worth", PostHeldWidth), ("take", PostAmountWidth)));
        giveSide.AddChild(ColumnHeads(("at post", PostHeldWidth), ("good", PostNameWidth + UiIcons.Side + 4f), ("worth", PostHeldWidth), ("give", PostAmountWidth)));
        var takeRows = new VBoxContainer();
        var giveRows = new VBoxContainer();
        ScrollContainer takeScroll = ScrollingList(takeRows), giveScroll = ScrollingList(giveRows);
        takeSide.AddChild(takeScroll);
        giveSide.AddChild(giveScroll);
        Label takeTotal = Muted(string.Empty);
        Label giveTotal = Muted(string.Empty);
        takeSide.AddChild(takeTotal);
        giveSide.AddChild(giveTotal);
        tradePage.AddChild(sides);

        var deal = new HBoxContainer();
        deal.AddThemeConstantOverride("separation", 8);
        Label tradeSays = Wrapped(Body(string.Empty));
        tradeSays.CustomMinimumSize = new Vector2(PostWindowWidth - 160f, 0);
        tradeSays.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        deal.AddChild(tradeSays);
        var tradeNow = new Button { Text = "Trade", TooltipText = "Give what is picked at the post for what is picked aboard." };
        deal.AddChild(tradeNow);
        tradePage.AddChild(deal);

        // ---- Buy in (6.4) ----
        var buyPage = new VBoxContainer();
        buyPage.AddThemeConstantOverride("separation", 6);
        var buyGrid = new GridContainer { Columns = 3, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        buyGrid.AddThemeConstantOverride("h_separation", 24);
        buyGrid.AddThemeConstantOverride("v_separation", 4);
        for (int c = 0; c < 3; c++)
        {
            buyGrid.AddChild(ColumnHeads(("good", PostNameWidth + UiIcons.Side + 4f), ("buy up to", PostAmountWidth), ("held", PostHeldWidth)));
        }

        ScrollContainer buyScroll = ScrollingList(buyGrid);
        buyPage.AddChild(buyScroll);
        Label buyWaits = Wrapped(Muted(string.Empty));
        buyWaits.CustomMinimumSize = new Vector2(PostWindowWidth - 40f, 0);
        buyPage.AddChild(buyWaits);

        // ---- Beasts (6.5) ----
        var beastsPage = new HFlowContainer();
        beastsPage.AddThemeConstantOverride("h_separation", 12);

        var w = new PostWindow
        {
            Panel = panel,
            Title = title,
            Staffed = staffed,
            Works = works,
            Verdict = verdict,
            PostFill = postFill,
            Region = regionLines,
            Note = note,
            KeepGrid = keepGrid,
            BoatLine = boatLine,
            SendOn = sendOn,
            Wait = wait,
            TradeNow = tradeNow,
            TradeSays = tradeSays,
            TakeTotal = takeTotal,
            GiveTotal = giveTotal,
            Sides = sides,
            BuyGrid = buyGrid,
            BuyWaits = buyWaits,
        };

        w.Lists.AddRange(new[] { new PostList(keepScroll, 1), new PostList(takeScroll, 0), new PostList(giveScroll, 0), new PostList(buyScroll, 1) });
        string[] tabNames = { "Keep", "Trade", "Buy in", "Beasts" };
        string[] tabTips =
        {
            "How much of each good the post should hold, ready to trade; the merchant carries it down — never the firewood or food the village needs for its winter.",
            // §5.4 (A), D1077: every trade moves what the neighbour holds, and so its rates — within the same visit.
            "Trade by hand with a boat tied up at the post. Worth is the neighbour's rate today, and each trade moves it: what you give grows cheaper to them, what you take dearer.",
            "What the post buys, up to how much the village holds — 0 is never.",
            "Beasts the post buys when a boat carries them, up to the head the village should keep.",
        };
        Control[] pages = { keepPage, tradePage, buyPage, beastsPage };
        for (int t = 0; t < tabNames.Length; t++)
        {
            var tab = new Button { Text = tabNames[t], TooltipText = tabTips[t], ToggleMode = true, ButtonGroup = tabGroup, ButtonPressed = t == KeepTab };
            int shown = t;
            tab.Pressed += () => ShowThePostsTab(w, shown);
            UiLook.Tab(tab);
            tabRow.AddChild(tab);
            w.Tabs.Add(tab);
            pages[t].Visible = t == KeepTab;
            column.AddChild(pages[t]);
            w.Pages.Add(pages[t]);
        }

        // ⭐ In the goods' groups (D1272), a heading over each on Keep and Buy in; the trade's two sides in the same order. The lines
        // are put back in id order after, so a line's index is still its good's (`OrderFacts`, the probe's `w.Keep[(int)Goods.Firewood]`).
        foreach ((string group, IReadOnlyList<Goods> members) in GoodsInGroups(world))
        {
            GridGroup keepGroup = StartAGridGroup(keepGrid, group), buyGroup = StartAGridGroup(buyGrid, group);
            foreach (Goods goods in members)
            {
                string name = GoodsName(world, goods);

                // Keep: the tick, its number, the village's and the post's.
                HBoxContainer keepRow = GoodsRow(world, goods, out Label keepName);
                var sells = new CheckBox { TooltipText = $"Hold {name} at the post to trade — unticked, {name} is never sold." , CustomMinimumSize = new Vector2(PostTickWidth, 0) };
                var keep = new SpinBox { MinValue = 0, MaxValue = 100_000, Step = 10, CustomMinimumSize = new Vector2(PostAmountWidth, 0), TooltipText = $"How much {name} the post should hold, ready to trade" };
                Label village = Amount(PostHeldWidth);
                village.TooltipText = $"What the village holds of {name}, not counting the post";
                Label atPost = Amount(PostHeldWidth);
                atPost.TooltipText = $"{Capitalise(name)} at the post";
                keepRow.AddChild(sells);
                keepRow.AddChild(keep);
                keepRow.AddChild(village);
                keepRow.AddChild(atPost);
                sells.Toggled += on => ActInThePostsWindow(() => SayTheVerdict(_loop.World.SetTradeKeep(goods, on ? (int)keep.Value : null)));
                keep.ValueChanged += value => ActInThePostsWindow(() =>
                {
                    if (_loop.World.TradeKeep.For(goods) is not null)
                    {
                        SayTheVerdict(_loop.World.SetTradeKeep(goods, (int)value));
                    }
                });
                keepGrid.AddChild(keepRow);
                keepGroup.Rows.Add(keepRow);
                w.Keep.Add(new KeepLine(goods, keepRow, keepName, sells, keep, village, atPost));

                // Buy in: the number (0, never) and what is held.
                HBoxContainer buyRow = GoodsRow(world, goods, out Label buyName);
                var upTo = new SpinBox { MinValue = 0, MaxValue = 100_000, Step = 10, CustomMinimumSize = new Vector2(PostAmountWidth, 0), TooltipText = $"buy {name} until the village holds this many — 0, never" };
                Label held = Amount(PostHeldWidth);
                held.TooltipText = $"what the village holds of {name}, not counting the post";
                Label buyWaitsMark = Muted("⚠");
                buyWaitsMark.MouseFilter = MouseFilterEnum.Stop;
                buyRow.AddChild(upTo);
                buyRow.AddChild(held);
                buyRow.AddChild(buyWaitsMark);
                upTo.ValueChanged += value => ActInThePostsWindow(() => SayTheVerdict(_loop.World.SetTradeBuy(goods, value > 0 ? (int)value : null)));
                buyGrid.AddChild(buyRow);
                buyGroup.Rows.Add(buyRow);
                w.Buy.Add(new BuyLine(goods, buyRow, buyName, upTo, held, buyWaitsMark));

                // Trade: a row a side, hidden until the good is aboard or for sale.
                w.Take.Add(TradeRow(world, goods, takeRows, w));
                w.Give.Add(TradeRow(world, goods, giveRows, w));
            }

            EndAGridGroup(keepGrid, keepGroup);
            EndAGridGroup(buyGrid, buyGroup);
            w.KeepGroups.Add(keepGroup);
            w.BuyGroups.Add(buyGroup);
        }

        w.Keep.Sort((x, y) => x.Goods.CompareTo(y.Goods));
        w.Buy.Sort((x, y) => x.Goods.CompareTo(y.Goods));
        w.Take.Sort((x, y) => x.Goods.CompareTo(y.Goods));
        w.Give.Sort((x, y) => x.Goods.CompareTo(y.Goods));

        // ⭐ Beasts aboard, under the boat's goods, picked like any good (Joe: "3 cows"; `trade-economy.md §5`, D1362).
        for (int kind = 0; kind < world.Config.Animals.Count; kind++)
        {
            w.Take.Add(BeastTradeRow(world, kind, takeRows, w));
        }

        // Beasts: a tile a kind — its picture, its order, the head kept, how often a boat carries them (6.5).
        for (int kind = 0; kind < world.Config.Animals.Count; kind++)
        {
            AnimalRow animal = world.Config.Animals[kind];
            var tile = new VBoxContainer { CustomMinimumSize = new Vector2(PostBeastTileWidth, 0) };
            tile.AddThemeConstantOverride("separation", 4);
            // ⭐ The art lane's beasts (T5, `textures/ui/icons/beasts/`), found by the kind's NAME as the probe asks for them (A506: asked by
            // the plural, the pig's, hen's and goat's pictures were never found — the cow's and sheep's plurals are their names); the barn's
            // picture for a kind not painted.
            tile.AddChild(UiIcons.Or("beasts", animal.Name, () => UiIcons.Or("buildings", "barn", () => Chip(UiLook.Faint), PostBeastPicture), PostBeastPicture));
            tile.AddChild(Body(Capitalise(animal.Plural)));
            var order = new HBoxContainer();
            order.AddThemeConstantOverride("separation", 4);
            var on = new CheckBox
            {
                Text = "buy up to",
                TooltipText = animal.BoatChancePercent < 100
                    ? $"Head the village's {animal.Plural} should hold — a boat carries {animal.Plural} now and then, and this buys them when one does"
                    : $"Head the village's {animal.Plural} should hold",
            };
            var amount = new SpinBox { MinValue = 0, MaxValue = 1_000, Step = 1, CustomMinimumSize = new Vector2(PostAmountWidth, 0) };
            order.AddChild(on);
            order.AddChild(amount);
            tile.AddChild(order);
            Label kept = Muted(string.Empty);
            tile.AddChild(kept);
            tile.AddChild(Wrapped(Muted(animal.BoatChancePercent >= 100
                ? $"Every boat carries {animal.Plural}."
                : BoatsInWords(animal.BoatChancePercent, animal.Plural))));
            int ordered = kind;
            on.Toggled += pressed => ActInThePostsWindow(() => SayTheVerdict(_loop.World.SetTradeBuyHead(pressed ? (int)amount.Value : null, ordered)));
            amount.ValueChanged += value => ActInThePostsWindow(() =>
            {
                if (_loop.World.TradeBuyHeadOf(ordered) is not null)
                {
                    SayTheVerdict(_loop.World.SetTradeBuyHead((int)value, ordered));
                }
            });
            beastsPage.AddChild(tile);
            w.Heads.Add(new BeastTile(on, amount, kept));
        }

        // ---- wiring ----
        MakeDraggable(grip, panel);
        MakeDraggable(title, panel);
        close.Pressed += () => panel.Visible = false;
        card.Pressed += () => OpenCard(new CardSubject(CardKind.Workplace, w.PostId));
        locate.Pressed += () =>
        {
            if (_loop.World.FindWorkplace(w.PostId) is Workplace post)
            {
                _map.CentreOn(new Vector2(post.Tile.X + 0.5f, post.Tile.Y + 0.5f));
            }
        };
        fewer.Pressed += () => ActInThePostsWindow(() => StaffThePost(w.PostId, -1));
        more.Pressed += () => ActInThePostsWindow(() => StaffThePost(w.PostId, +1));
        sendOn.Pressed += () => ActInThePostsWindow(() => SayTheVerdict(_loop.World.SendTheBoatOn()));
        wait.Pressed += () => ActInThePostsWindow(() => SayTheVerdict(_loop.World.AskTheBoatToWait()));
        tradeNow.Pressed += () => ActInThePostsWindow(() => TradeWhatIsPicked(w));
        panel.MouseEntered += () => RaiseToTheFront(panel);
        AddChild(panel);
        FitBelowTheHead(panel, column, "the trading post", dialed: false); // D1262: never taller than the game's window
        foreach (PostList list in w.Lists)
        {
            LetTheListGive(panel, list.Scroll, given => WholeRowsWithin(list, given)); // and never part of a row (D1091)
        }

        _postWindow = w;
        return w;

        // A good's name in words, after its picture, at the width a name needs.
        static HBoxContainer GoodsRow(SimWorld world, Goods goods, out Label name)
        {
            var row = new HBoxContainer { Visible = false };
            row.AddThemeConstantOverride("separation", 4);
            row.AddChild(UiIcons.Or("goods", world.GoodsCatalog.NameOf(goods), () => Chip(ChipColour(goods))));
            name = Body(GoodsName(world, goods));
            name.CustomMinimumSize = new Vector2(PostNameWidth, 0);
            name.ClipText = true;
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            row.AddChild(name);
            return row;
        }

        // A side's row on the Trade tab: how many, the good, its worth a unit, and the number picked.
        TradeLine TradeRow(SimWorld world, Goods goods, VBoxContainer rows, PostWindow window)
        {
            var row = new HBoxContainer { Visible = false };
            row.AddThemeConstantOverride("separation", 4);
            Label units = Amount(PostHeldWidth);
            row.AddChild(units);
            row.AddChild(UiIcons.Or("goods", world.GoodsCatalog.NameOf(goods), () => Chip(ChipColour(goods))));
            Label name = Body(GoodsName(world, goods));
            name.CustomMinimumSize = new Vector2(PostNameWidth, 0);
            name.ClipText = true;
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            row.AddChild(name);
            Label worth = Amount(PostHeldWidth);
            worth.TooltipText = "what one is worth today, in the neighbour's eyes";
            row.AddChild(worth);
            var pick = new SpinBox { MinValue = 0, MaxValue = 0, Step = 1, CustomMinimumSize = new Vector2(PostAmountWidth, 0) };
            pick.ValueChanged += _ => SayTheTrade(window);
            row.AddChild(pick);
            rows.AddChild(row);
            return new TradeLine { Goods = goods, Row = row, Units = units, Name = name, Said = world.GoodsCatalog.ShownNameOf(goods), Worth = worth, Pick = pick };
        }

        // A beast's row on the boat's side: head aboard, its picture and name, its worth a head, and the head picked.
        TradeLine BeastTradeRow(SimWorld world, int kind, VBoxContainer rows, PostWindow window)
        {
            AnimalRow animal = world.Config.Animals[kind];
            var row = new HBoxContainer { Visible = false };
            row.AddThemeConstantOverride("separation", 4);
            Label units = Amount(PostHeldWidth);
            row.AddChild(units);
            row.AddChild(UiIcons.Or("beasts", animal.Name, () => Chip(UiLook.Faint)));
            Label name = Body(Capitalise(animal.Plural));
            name.CustomMinimumSize = new Vector2(PostNameWidth, 0);
            name.ClipText = true;
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            row.AddChild(name);
            Label worth = Amount(PostHeldWidth);
            worth.TooltipText = "what one head is worth today, in the neighbour's eyes";
            row.AddChild(worth);
            var pick = new SpinBox { MinValue = 0, MaxValue = 0, Step = 1, CustomMinimumSize = new Vector2(PostAmountWidth, 0) };
            pick.ValueChanged += _ => SayTheTrade(window);
            row.AddChild(pick);
            rows.AddChild(row);
            return new TradeLine { Goods = default, Beast = kind, Row = row, Units = units, Name = name, Said = animal.Plural, Worth = worth, Pick = pick };
        }
    }

    /// <summary>A row of column heads, each at its column's width.</summary>
    private static HBoxContainer ColumnHeads(params (string Text, float Width)[] heads)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 4);
        foreach ((string text, float width) in heads)
        {
            Label head = Muted(Capitalise(text)); // one heading style, sentence case (the screens review, finding 16, D1290)
            head.CustomMinimumSize = new Vector2(width, 0);
            row.AddChild(head);
        }

        return row;
    }

    /// <summary>A list that scrolls past <see cref="PostListRows"/> rows (D662) — its own height until then.</summary>
    private static ScrollContainer ScrollingList(Control list)
    {
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        scroll.AddChild(list);
        return scroll;
    }

    /// <summary>Show one tab's page, and only it.</summary>
    private static void ShowThePostsTab(PostWindow w, int tab)
    {
        for (int t = 0; t < w.Pages.Count; t++)
        {
            w.Pages[t].Visible = t == tab;
            w.Tabs[t].SetPressedNoSignal(t == tab);
        }

        w.Panel.ResetSize();
    }

    /// <summary>
    /// The window's width: the Keep tab's two columns and the Buy in tab's three, their rows' own widths (the probe measures
    /// them). 1070 with three columns of dropdowns, D664 to D1080.
    /// </summary>
    private const float PostWindowWidth = 860f;

    /// <summary>
    /// The tallest the window may stand, on any tab — the probe holds each to this (Joe, D597: <i>"way too long"</i> at 641,
    /// its names clipped to nothing). 480 until D607 put the region's three lines in; 560 with them.
    /// </summary>
    private const float PostWindowTallest = 560f;

    /// <summary>
    /// Rows of goods a list shows before it scrolls (D662), its column heads besides — <b>whole rows</b> (D1091). ⛔ Until
    /// D1091 the limit was 256 pixels, and a list cut there showed six rows and half a seventh, sliced through its number
    /// box: on Keep and Buy in it looked clipped rather than scrolled (the art lane's photo of the window on Joe's screen).
    /// Seven whole rows stand where the six and a half did, and the tallest tab stays inside 560 (the probe's <c>post:</c>).
    /// </summary>
    private const int PostListRows = 7;

    /// <summary>The trade's words while the boat is on the river, coming and not tied up yet (D1091).</summary>
    private const string TheBoatIsNotTiedUpYet = "The boat is not tied up yet — trade when it is.";

    /// <summary>The trade's words with no boat at the post or on its way to it (D1091).</summary>
    private const string NoBoatIsTiedUp = "No boat is tied up at the post — trade when one is.";

    private const float PostTitleWidth = 120f;
    private const float PostNameWidth = 84f;
    private const float PostHeldWidth = 52f;
    private const float PostTickWidth = 24f;
    private const float PostAmountWidth = 72f;
    private const float PostBeastTileWidth = 200f;
    private const float PostBeastPicture = 64f;

    /// <summary>Act on the world from the window, then write the window and the cards afresh.</summary>
    private void ActInThePostsWindow(System.Action action)
    {
        action();
        RefreshCards(_loop.World);
    }

    /// <summary>One merchant more or fewer at the post — the card's own − / + (Q7; <c>ChangeStaffingOf</c>).</summary>
    private void StaffThePost(int postId, int delta)
    {
        if (_loop.World.FindWorkplace(postId) is { IsSite: false } post)
        {
            _loop.World.SetStaffing(post, Mathf.Max(0, (post.StaffingOverride ?? post.Places) + delta));
        }
    }

    /// <summary>Trade what the Trade tab has picked (`SimWorld.TradeByHand`), then clear the picks if it went through.</summary>
    private void TradeWhatIsPicked(PostWindow w)
    {
        Dictionary<Goods, int> Picked(List<TradeLine> lines) => lines
            .Where(l => l.Beast < 0 && l.Row.Visible && l.Pick.Value > 0)
            .ToDictionary(l => l.Goods, l => (int)l.Pick.Value);
        Dictionary<int, int> heads = w.Take
            .Where(l => l.Beast >= 0 && l.Row.Visible && l.Pick.Value > 0)
            .ToDictionary(l => l.Beast, l => (int)l.Pick.Value);

        PlacementVerdict verdict = _loop.World.TradeByHand(Picked(w.Give), Picked(w.Take), heads);
        SayTheVerdict(verdict);
        if (verdict.Allowed)
        {
            foreach (TradeLine line in w.Take.Concat(w.Give))
            {
                line.Pick.SetValueNoSignal(0);
            }
        }
    }

    /// <summary>The last order's refusal or warning, under the tabs — empty when it was simply done.</summary>
    private void SayTheVerdict(PlacementVerdict verdict)
    {
        if (_postWindow is not PostWindow w)
        {
            return;
        }

        w.Verdict.Text = !verdict.Allowed ? verdict.Reason : verdict.Warning;
        w.Verdict.Visible = w.Verdict.Text.Length > 0;
    }

    /// <summary>
    /// The trade picked, in words (6.3): what is given for what is taken, worth for worth, and whether the neighbour would take
    /// it — green when the give covers the take, and <i>Trade</i> lit only then. The sim decides when it is pressed
    /// (<c>TradeByHand</c>); this says beforehand what it will.
    /// </summary>
    private static void SayTheTrade(PostWindow w)
    {
        long taken = Worth(w.Take), given = Worth(w.Give);
        w.TakeTotal.Text = $"taken: worth {SimWorld.SayWorth(taken)}";
        w.GiveTotal.Text = $"given: worth {SimWorld.SayWorth(given)}";
        bool any = w.Take.Any(l => l.Row.Visible);
        bool covers = taken > 0 && given >= taken;
        w.TradeNow.Disabled = !covers;

        // ⛔ Until D1091, with the boat still on the river, this said "Nothing aboard to trade for." under the boat's line
        // listing what was aboard, over empty tables worth 0: false on its face. Nothing can be traded until it is tied up.
        w.TradeSays.Text = !w.Docked ? (w.BoatComing ? TheBoatIsNotTiedUpYet : NoBoatIsTiedUp)
            : !any ? "Nothing aboard to trade for."
            : taken == 0 ? "Pick what to take from the boat, and what to give for it."
            : $"{Listed(w.Give)} for {Listed(w.Take)}: worth {SimWorld.SayWorth(given)} for {SimWorld.SayWorth(taken)}. "
                + (covers ? $"{w.Neighbour} would take it." : $"{w.Neighbour} would not — give {SimWorld.SayWorth(taken - given)} more worth.");
        UiLook.Tint(w.TradeSays, !w.Docked || !any || taken == 0 ? UiLook.Text : covers ? UiLook.Working : UiLook.Stopped);

        static long Worth(List<TradeLine> lines) => lines.Where(l => l.Row.Visible).Sum(l => (long)l.Each * (long)l.Pick.Value);

        static string Listed(List<TradeLine> lines)
        {
            var parts = lines.Where(l => l.Row.Visible && l.Pick.Value > 0).Select(l => $"{(int)l.Pick.Value:N0} {l.Said}").ToList();
            return parts.Count == 0 ? "nothing" : string.Join(", ", parts);
        }
    }

    /// <summary>One good's line in the post's window: whether it shows, where it is, and its orders.</summary>
    private readonly record struct OrderFacts(bool Shown, int Village, int AtPost, int? Keep, int? Buy, bool NoBoat, string Waits, string Short);

    /// <summary>One kind of beast: its order in head, and the head the village keeps.</summary>
    private readonly record struct BeastFacts(int? Order, int Kept);

    /// <summary>The post's merchants: at work, places, and why it stands idle (null when it works).</summary>
    private readonly record struct StaffFacts(int Workers, int Places, string? Idle);

    /// <summary>What the post's window says — read from the sim once, written by <see cref="WriteThePostsWindow"/>.</summary>
    private readonly record struct PostFacts(
        string Title,
        StaffFacts Staff,
        string Region,
        string Note,
        string PostFill,
        string BoatLine,
        bool Docked,
        bool BoatComing,
        string Neighbour,
        IReadOnlyList<HandTradeRow> Aboard,
        IReadOnlyList<HandTradeBeast> BeastsAboard,
        IReadOnlyList<HandTradeRow> ForSale,
        OrderFacts[] Orders,
        BeastFacts[] Beasts);

    /// <summary>Write the window as the village stands, if it is open; close it if its post is gone.</summary>
    private void RefreshThePostsWindow(SimWorld world)
    {
        if (_postWindow is not { Panel.Visible: true } w)
        {
            return;
        }

        if (world.FindWorkplace(w.PostId) is not { Kind: JobKind.Merchant } post)
        {
            w.Panel.Visible = false;
            return;
        }

        StoreBuilding? store = world.PostStoreOf(post);
        var orders = new OrderFacts[w.Keep.Count];
        for (int i = 0; i < w.Keep.Count; i++)
        {
            Goods goods = w.Keep[i].Goods;
            int? keep = world.TradeKeep.For(goods), buy = world.TradeBuy.For(goods);
            string? noBoat = world.NoBoatBrings(goods);
            orders[i] = new OrderFacts(
                GoodKnown(goods) || keep is not null || buy is not null,
                world.InStores(goods),
                store is null ? 0 : store.Store[goods],
                keep,
                buy,
                noBoat is not null,
                buy is not null && noBoat is not null ? noBoat : string.Empty, // one copy of the words (D1079)
                store is null ? string.Empty : world.SayWhyThePostIsShort(goods, store) ?? string.Empty); // the winter guard (D1361)
        }

        string due = world.SayWhenTheBoatIsDue();
        string boatLine = world.Boat is TradeBoat boat && world.Tick >= boat.AppearsAtTick && world.Tick <= boat.LeavesAtTick
            ? $"{due} It carries {WhatTheBoatCarries(world, boat)}."
            : due;
        var beasts = new BeastFacts[w.Heads.Count];
        for (int kind = 0; kind < beasts.Length; kind++)
        {
            beasts[kind] = new BeastFacts(world.TradeBuyHeadOf(kind), world.HeadKept(kind));
        }

        var trades = world.WhatTheBoatTrades();
        WriteThePostsWindow(w, new PostFacts(
            post.Name,
            new StaffFacts(post.WorkerIds.Count, post.StaffingOverride ?? post.Places, world.IdleNote(post, world.KeptPlan)),
            string.Join('\n', world.SayTheRegionInBrief()),
            world.SayWhatThePostWillDo(),
            store is null ? string.Empty : $"The post holds {store.Store.Held:N0} of {store.Store.Capacity:N0}.",
            boatLine,
            world.BoatIsDocked,
            world.Boat is TradeBoat coming && !world.BoatIsDocked && world.Tick >= coming.AppearsAtTick && world.Tick <= coming.DocksAtTick,
            world.Boat is TradeBoat tied ? world.NeighbourName(tied.NeighbourId) : string.Empty,
            trades?.Aboard ?? System.Array.Empty<HandTradeRow>(),
            world.BeastsTheBoatTrades(),
            trades?.ForSale ?? System.Array.Empty<HandTradeRow>(),
            orders,
            beasts));
    }

    private void WriteThePostsWindow(PostWindow w, PostFacts f)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        w.Title.Text = Capitalise(f.Title); // a title's capital (D1290)
        w.Staffed.Text = $"{f.Staff.Workers} of {f.Staff.Places}";
        w.Works.Text = f.Staff.Idle is null ? "works" : "stands idle";
        w.Works.TooltipText = f.Staff.Idle ?? $"{f.Staff.Workers} of {f.Staff.Places} at work.";

        // ---- Keep ----
        for (int i = 0; i < w.Keep.Count; i++)
        {
            KeepLine line = w.Keep[i];
            OrderFacts o = f.Orders[i];
            line.Row.Visible = o.Shown;
            if (!o.Shown)
            {
                continue;
            }

            line.Sells.SetPressedNoSignal(o.Keep is not null);
            if (o.Keep is int keep)
            {
                line.Keep.SetValueNoSignal(keep);
            }

            // ⭐ T4: the number while the tick is off is the window's own memory for the session — ticking it again sells
            // above what it said. A good the post buys cannot be sold (bought or sold, not both): faint.
            line.Sells.Disabled = o.Buy is not null;
            line.Village.Text = o.Village.ToString("N0", culture);
            line.AtPost.Text = o.AtPost.ToString("N0", culture);

            // ⭐ The winter guard says itself on the row (`trade-economy.md §4`, D1361): the post's number, and why it is short.
            line.AtPost.TooltipText = o.Short.Length > 0 ? o.Short : $"{line.Name.Text} at the post";
            line.Row.TooltipText = o.Short;
            line.Row.Modulate = o.Buy is not null ? UiLook.Fade : Colors.White;
        }

        w.PostFill.Text = f.PostFill;
        w.Region.Text = f.Region;
        w.Note.Text = f.Note;

        // ---- Trade ----
        w.BoatLine.Text = f.BoatLine;
        w.SendOn.Disabled = !f.Docked;
        w.SendOn.TooltipText = f.Docked ? "The boat leaves on the next tick." : "No boat is tied up at the post.";
        w.Wait.Disabled = !f.Docked;
        w.Wait.TooltipText = f.Docked
            ? "Ask the boat to stay five days more — ten at most a visit, and never so late it cannot be home before winter. It costs nothing."
            : "No boat is tied up at the post.";
        w.Neighbour = f.Neighbour;
        w.Docked = f.Docked;
        w.BoatComing = f.BoatComing;
        w.Sides.Visible = f.Docked; // no empty heads and no "worth 0" with nothing tied up to trade with (D1091)
        FillSide(w.Take.Where(l => l.Beast < 0).ToList(), f.Aboard);
        FillBeasts(w.Take.Where(l => l.Beast >= 0).ToList(), f.BeastsAboard);
        FillSide(w.Give, f.ForSale);
        SayTheTrade(w);

        // ---- Buy in ----
        var waits = new List<string>();
        for (int i = 0; i < w.Buy.Count; i++)
        {
            BuyLine line = w.Buy[i];
            OrderFacts o = f.Orders[i];
            line.Row.Visible = o.Shown;
            if (!o.Shown)
            {
                continue;
            }

            line.UpTo.SetValueNoSignal(o.Buy ?? 0);
            line.UpTo.Editable = o.Keep is null;
            line.Held.Text = o.Village.ToString("N0", culture);
            line.Waits.Visible = o.Waits.Length > 0;
            line.Waits.TooltipText = o.Waits;
            line.Row.Modulate = o.NoBoat || o.Keep is not null ? UiLook.Fade : Colors.White;
            if (o.Waits.Length > 0)
            {
                waits.Add(o.Waits);
            }
        }

        w.BuyWaits.Text = string.Join('\n', waits);
        w.BuyWaits.Visible = waits.Count > 0;

        // ---- Beasts ----
        for (int kind = 0; kind < w.Heads.Count && kind < f.Beasts.Length; kind++)
        {
            BeastTile tile = w.Heads[kind];
            BeastFacts b = f.Beasts[kind];
            tile.On.SetPressedNoSignal(b.Order is not null);
            if (b.Order is int head)
            {
                tile.Amount.SetValueNoSignal(head);
            }

            tile.Amount.Editable = b.Order is not null;
            tile.Kept.Text = $"{b.Kept} head kept";
        }

        // ⭐ The groups' headings (D1272) — a goods row tall, so seven rows are still seven whole rows (D1091).
        ShowGridGroups(w.KeepGroups, w.Keep.Find(l => l.Row.Visible)?.Row);
        ShowGridGroups(w.BuyGroups, w.Buy.Find(l => l.Row.Visible)?.Row);

        // The lists take their own height up to seven rows of goods (D662): no blank band while few goods are known, and no
        // growth past the window's limit once every good is — and whole rows, never part of one (D1091).
        foreach (PostList list in w.Lists)
        {
            AskFor(list.Scroll, WholeRowsTall(list.Scroll.GetChild<Control>(0), list.HeadRows + PostListRows));
        }

        static void FillBeasts(List<TradeLine> lines, IReadOnlyList<HandTradeBeast> rows)
        {
            foreach (TradeLine line in lines)
            {
                HandTradeBeast? row = rows.Where(r => r.Kind == line.Beast).Select(r => (HandTradeBeast?)r).FirstOrDefault();
                line.Row.Visible = row is not null;
                if (row is not HandTradeBeast listed)
                {
                    line.Pick.SetValueNoSignal(0);
                    continue;
                }

                line.Each = listed.Worth;
                line.Units.Text = listed.Head.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
                line.Worth.Text = SimWorld.SayWorth(listed.Worth); // in Joe's scale, firewood 4 (D1369)
                line.Pick.MaxValue = listed.Head;
            }
        }

        static void FillSide(List<TradeLine> lines, IReadOnlyList<HandTradeRow> rows)
        {
            foreach (TradeLine line in lines)
            {
                HandTradeRow? row = rows.Where(r => r.Goods == line.Goods).Select(r => (HandTradeRow?)r).FirstOrDefault();
                line.Row.Visible = row is not null;
                if (row is not HandTradeRow listed)
                {
                    line.Pick.SetValueNoSignal(0);
                    continue;
                }

                line.Each = listed.Worth;
                line.Units.Text = listed.Units.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
                line.Worth.Text = SimWorld.SayWorth(listed.Worth); // in Joe's scale, firewood 4 (D1369)
                line.Worth.TooltipText = listed.Said; // ⭐ every offer says why it is what it is (`trade-economy.md §6.2`, D1363)
                line.Pick.MaxValue = listed.Units;
            }
        }
    }

    /// <summary>
    /// How tall a list's first <paramref name="rows"/> rows stand — whole rows, each as tall as its tallest cell, with the
    /// list's own gap between them (a grid's <c>v_separation</c>, a column's <c>separation</c>); all of it when it has fewer.
    /// Measured from the rows' own minimum sizes, as the containers lay them out, so it holds whatever the fonts make a row.
    /// </summary>
    private static float WholeRowsTall(Control list, int rows)
    {
        int columns = list is GridContainer grid ? Mathf.Max(1, grid.Columns) : 1;
        float gap = list is GridContainer ? list.GetThemeConstant("v_separation") : list.GetThemeConstant("separation");
        List<Control> shown = list.GetChildren().OfType<Control>().Where(c => c.Visible).ToList();
        float tall = 0f;
        for (int row = 0; row < rows && row * columns < shown.Count; row++)
        {
            float rowTall = shown.Skip(row * columns).Take(columns).Max(c => c.GetCombinedMinimumSize().Y);
            tall += (row > 0 ? gap : 0f) + rowTall;
        }

        return tall;
    }

    /// <summary>The most whole rows of a list that stand in <paramref name="given"/>, its heads and one row of goods at the least (A633).</summary>
    private static float WholeRowsWithin(PostList list, float given)
    {
        Control rows = list.Scroll.GetChild<Control>(0);
        int shown = list.HeadRows + PostListRows;
        while (shown > list.HeadRows + 1 && WholeRowsTall(rows, shown) > given)
        {
            shown--;
        }

        return WholeRowsTall(rows, shown);
    }

    /// <summary>
    /// What a boat on the river carries, in words (`SimWorld.CargoOf`): sailing in, its cargo; tied up, what the docking sale
    /// and any buying since left aboard (D1051, D1054).
    /// </summary>
    private static string WhatTheBoatCarries(SimWorld world, TradeBoat boat)
    {
        (int[] goods, int[] head) = world.CargoOf(boat);
        var parts = new List<string>();
        bool woolKnown = world.WoolIsKnown(); // W10, call 8: the hills' wool and wool coats wait on the first sheep
        for (int g = 0; g < goods.Length; g++)
        {
            if (goods[g] > 0 && (woolKnown || !SimWorld.WaitsOnTheFirstSheep((Goods)g)))
            {
                parts.Add($"{goods[g]:N0} {world.GoodsCatalog.ShownNameOf((Goods)g)}");
            }
        }

        for (int kind = 0; kind < head.Length; kind++)
        {
            if (head[kind] > 0)
            {
                AnimalRow animal = world.Config.Animals[kind];
                parts.Add($"{head[kind]} {(head[kind] == 1 ? animal.Name : animal.Plural)}");
            }
        }

        return parts.Count == 0 ? "nothing" : string.Join(", ", parts);
    }

    /// <summary>
    /// A boat's chance in words — <i>"About half the boats"</i>, not <i>"About 50 boats in 100"</i> (the screens review, finding 32,
    /// D1286). Every boat at 100; below that, the nearest plain share.
    /// </summary>
    internal static string BoatsInWords(int percent, string carried) => percent switch
    {
        >= 100 => $"Every boat carries {carried}.",
        >= 85 => $"Nearly every boat carries {carried}.",
        >= 60 => $"Most boats carry {carried}.",
        >= 40 => $"About half the boats carry {carried}.",
        > 0 => $"About one boat in {(100 + (percent / 2)) / percent} carries {carried}.",
        _ => $"No boat carries {carried}.",
    };
}
