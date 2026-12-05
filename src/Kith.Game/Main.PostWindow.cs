using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The trading post's window (D597, `specs/trade.md §4.5`; Joe, D587 call 6) — opened from the post's card.
/// </summary>
/// <remarks>
/// <para>
/// <b>Joe, playing D596:</b> <i>"trading post window is way too long. do multiple columns or something? the colors in the
/// trading post window dont tell me anything. they need text labels too."</i> The orders lived in the card's Settings fold,
/// 268 wide: the dropdown and the number took every pixel and each good's name clipped to nothing — and the probe, which
/// measured minimum widths, passed, because a clipped label's minimum is zero. So the orders moved to a window of their
/// own, in <b>two columns, every good named in words</b>, and the probe now asks that every name shows.
/// </para>
/// <para>
/// ⭐ <b>One window for the village</b>, not one per post: the orders are the village's (<c>TradeKeep</c>,
/// <c>TradeBuy</c>, <c>TradeBuyHead</c>), whichever post the merchant carries them to. Its controls act on the world;
/// the writer (<see cref="WriteThePostsWindow"/>) takes facts, so the probe can pose it without a post standing.
/// </para>
/// </remarks>
public partial class Main
{
    /// <summary>The window's controls, built once the first time it is opened.</summary>
    private sealed class PostWindow
    {
        public required PanelContainer Panel { get; init; }
        public required Label Title { get; init; }
        public required Label Region { get; init; }
        public required Label Note { get; init; }
        public required Label BoatLine { get; init; }
        public required Button SendOn { get; init; }
        public required Label Verdict { get; init; }

        /// <summary>
        /// The post's order for beasts, one an animal row (D595; Joe, D1046: sheep bought <b>by hand at the post</b>): its
        /// <i>buy up to</i> check and its number in head — cattle first, then sheep, so a third kind is a third pair.
        /// </summary>
        public List<(CheckBox On, SpinBox Amount)> Heads { get; } = new();

        /// <summary>The goods' grid and the scroll it sits in (D662): seven rows, then a scrollbar.</summary>
        public required GridContainer Grid { get; init; }
        public required ScrollContainer GridScroll { get; init; }

        /// <summary>One row a good: its name in words, what the village holds, the order's kind and its number.</summary>
        public List<(Goods Goods, HBoxContainer Row, Label Name, Label Held, OptionButton Order, SpinBox Amount)> Orders { get; } = new();

        /// <summary>The post the window was opened from — its name in the title, and the window closes if it goes.</summary>
        public int PostId { get; set; }
    }

    private PostWindow? _postWindow;

    /// <summary>The order dropdown's items, by index.</summary>
    private const int NoOrder = 0;
    private const int SellAbove = 1;
    private const int BuyUpTo = 2;

    /// <summary>Open the post's window over the map, for this post (the card's button).</summary>
    private void OpenThePostsWindow(int postId)
    {
        PostWindow w = EnsureThePostsWindow();
        w.PostId = postId;
        if (!w.Panel.Visible)
        {
            w.Panel.Position = new Vector2(Edge + DefaultPanelWidth + CardWidth + 32f, TopOfTheLeftColumn() + 26f);
        }

        w.Panel.Visible = true;
        RaiseToTheFront(w.Panel);
        RefreshThePostsWindow(_loop.World);
    }

    /// <summary>Build the window once — every good a row, in two columns, named.</summary>
    private PostWindow EnsureThePostsWindow()
    {
        if (_postWindow is not null)
        {
            return _postWindow;
        }

        SimWorld world = _loop.World;
        // ⚠️ A FIXED WIDTH, so the two sentences wrap at it: unconstrained, a wrapping label measures its height at its
        // narrowest and the window stood 641 tall (D597's first probe).
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, Visible = false, CustomMinimumSize = new Vector2(PostWindowWidth, 0) };
        panel.AddThemeStyleboxOverride("panel", CardSkin(true));
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        panel.AddChild(column);

        // ---- head: grip · title · ✕ (a card's) ----
        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop };
        head.AddThemeConstantOverride("separation", 6);
        Label grip = Muted("⋮⋮");
        grip.MouseFilter = MouseFilterEnum.Stop;
        grip.MouseDefaultCursorShape = CursorShape.Move;
        head.AddChild(grip);
        Label title = Body("the trading post");
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.MouseFilter = MouseFilterEnum.Stop;
        head.AddChild(title);

        // ⭐ The region's window (commit 7): the neighbours, what they have and want, and the rates for these orders.
        var region = new Button { Text = "The region", TooltipText = "The neighbours: what they have plenty of, what they are short of, and their rates for these orders." };
        region.Pressed += OpenTheRegionWindow;
        head.AddChild(region);

        // The post's card — its merchant's seat and its settings — since a click on the post opens this window (D607).
        var card = new Button { Text = "Card", TooltipText = "The post's card: its merchant and its settings." };
        head.AddChild(card);
        var close = new Button { Text = "✕", Flat = true, TooltipText = "Close" };
        head.AddChild(close);
        column.AddChild(head);

        // ⭐ The region first, a line a neighbour (Joe, D607: the window had "no region") — what each has plenty of and is
        // short of; *The region* above has the rates.
        Label regionLines = Wrapped(Muted(string.Empty));
        regionLines.CustomMinimumSize = new Vector2(PostWindowWidth - 40f, 0);
        column.AddChild(regionLines);

        // ⚠️ Each sentence gets the width it wraps at: an autowrapping label measures its height at its own width, and
        // with none it stood a word a line — 165 and 137 tall (D597's probe, part by part).
        Label note = Wrapped(Body(string.Empty));
        note.CustomMinimumSize = new Vector2(PostWindowWidth - 40f, 0);
        column.AddChild(note);

        var boat = new HBoxContainer();
        boat.AddThemeConstantOverride("separation", 8);
        Label boatLine = Wrapped(Muted(string.Empty));
        boatLine.CustomMinimumSize = new Vector2(PostWindowWidth - 200f, 0);
        boatLine.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        boat.AddChild(boatLine);
        var sendOn = new Button { Text = "Send the boat on" };
        boat.AddChild(sendOn);
        column.AddChild(boat);

        Label verdict = Wrapped(Muted(string.Empty));
        verdict.CustomMinimumSize = new Vector2(PostWindowWidth - 40f, 0);
        verdict.Visible = false;
        column.AddChild(verdict);

        // ⭐ Two columns, every good named (Joe, D597).
        // ⭐ THREE COLUMNS (Joe, D664), AND THE GOODS SCROLL PAST SEVEN ROWS (D662): every known good is a row, and the
        // fifteenth good (clothing) made two columns 573 tall against the 560 Joe accepted (D597, D607). Three a row shows
        // every good the game has at once (15 goods, five rows, ~470 tall); the scroll stays for a twenty-second.
        var grid = new GridContainer { Columns = 3, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 18);
        grid.AddThemeConstantOverride("v_separation", 4);
        var gridScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        gridScroll.AddChild(grid);
        column.AddChild(gridScroll);

        var w = new PostWindow
        {
            Panel = panel,
            Title = title,
            Region = regionLines,
            Note = note,
            BoatLine = boatLine,
            SendOn = sendOn,
            Verdict = verdict,
            Grid = grid,
            GridScroll = gridScroll,
        };

        for (int g = 0; g < world.GoodsCatalog.Count; g++)
        {
            var goods = (Goods)g;
            var row = new HBoxContainer { Visible = false };
            row.AddThemeConstantOverride("separation", 4);
            row.AddChild(UiIcons.Or("goods", world.GoodsCatalog.NameOf(goods), () => Chip(ChipColour(goods))));
            Label name = Body(GoodsName(world, goods));
            name.CustomMinimumSize = new Vector2(PostNameWidth, 0);
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            name.ClipText = true;
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            row.AddChild(name);
            Label held = Amount(PostHeldWidth);
            held.TooltipText = $"what the village holds of {GoodsName(world, goods)}, not counting the post";
            row.AddChild(held);
            var order = new OptionButton { FitToLongestItem = false, CustomMinimumSize = new Vector2(PostOrderWidth, 0), ClipText = true };
            order.AddItem("—", NoOrder);
            order.AddItem("sell above", SellAbove);
            order.AddItem("buy up to", BuyUpTo);
            row.AddChild(order);
            var amount = new SpinBox { MinValue = 0, MaxValue = 100_000, Step = 10, CustomMinimumSize = new Vector2(PostAmountWidth, 0) };
            row.AddChild(amount);
            order.ItemSelected += index => ActInThePostsWindow(() => SetTheOrder(goods, (int)index, (int)amount.Value));
            amount.ValueChanged += value => ActInThePostsWindow(() => SetTheOrder(goods, order.Selected, (int)value));
            grid.AddChild(row);
            w.Orders.Add((goods, row, name, held, order, amount));
        }

        // The beasts' row, a good's shape a kind: its name, then the order and its number in head — every kind on one line
        // (D1046: sheep beside cattle), so the window grows no taller.
        var beasts = new HBoxContainer();
        beasts.AddThemeConstantOverride("separation", 4);
        for (int kind = 0; kind < world.Config.Animals.Count; kind++)
        {
            AnimalRow animal = world.Config.Animals[kind];
            Label herd = Body(animal.Plural);
            herd.CustomMinimumSize = new Vector2(PostNameWidth, 0);
            herd.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            beasts.AddChild(herd);
            var on = new CheckBox
            {
                Text = "buy up to",
                TooltipText = animal.BoatChancePercent < 100
                    ? $"head the village's {animal.Plural} should hold — a boat carries {animal.Plural} now and then, and this buys them when one does"
                    : $"head the village's {animal.Plural} should hold",
            };
            var amount = new SpinBox { MinValue = 0, MaxValue = 1_000, Step = 1, CustomMinimumSize = new Vector2(PostAmountWidth, 0) };
            beasts.AddChild(on);
            beasts.AddChild(amount);
            int ordered = kind;
            on.Toggled += pressed => ActInThePostsWindow(() => SayTheVerdict(_loop.World.SetTradeBuyHead(pressed ? (int)amount.Value : null, ordered)));
            amount.ValueChanged += value => ActInThePostsWindow(() =>
            {
                if (_loop.World.TradeBuyHeadOf(ordered) is not null)
                {
                    SayTheVerdict(_loop.World.SetTradeBuyHead((int)value, ordered));
                }
            });
            w.Heads.Add((on, amount));
        }

        column.AddChild(beasts);

        // ---- wiring ----
        MakeDraggable(grip, panel);
        MakeDraggable(title, panel);
        close.Pressed += () => panel.Visible = false;
        card.Pressed += () =>
        {
            if (_postWindow is PostWindow open)
            {
                OpenCard(new CardSubject(CardKind.Workplace, open.PostId));
            }
        };
        sendOn.Pressed += () => ActInThePostsWindow(() => SayTheVerdict(_loop.World.SendTheBoatOn()));
        panel.MouseEntered += () => RaiseToTheFront(panel);
        AddChild(panel);
        _postWindow = w;
        return w;
    }

    /// <summary>Three columns of rows and the gaps between them (Joe, D664: *"do 3 columns"*) — the rows' own widths, measured by the probe; 720 with two until D664.</summary>
    private const float PostWindowWidth = 1070f;

    /// <summary>
    /// The tallest the window may stand — the probe holds it to this (Joe, D597: <i>"way too long"</i> at 641, its names
    /// clipped to nothing). 480 until D607 put the region's three lines at the top; 560 with them.
    /// </summary>
    private const float PostWindowTallest = 560f;

    /// <summary>Seven rows of goods before the grid scrolls (D662) — three a row since D664, so the scroll waits for a twenty-second good.</summary>
    private const float PostGridTallest = 242f;

    private const float PostNameWidth = 84f;
    private const float PostHeldWidth = 52f;
    private const float PostOrderWidth = 94f;
    private const float PostAmountWidth = 66f;

    /// <summary>Act on the world from the window, then write the window and the cards afresh.</summary>
    private void ActInThePostsWindow(System.Action action)
    {
        action();
        RefreshCards(_loop.World);
    }

    /// <summary>Set one good's order from its row: the dropdown's kind and the row's number.</summary>
    private void SetTheOrder(Goods goods, int kind, int amount)
    {
        SimWorld world = _loop.World;
        PlacementVerdict verdict = kind switch
        {
            SellAbove => world.SetTradeBuy(goods, null) is var cleared && cleared.Allowed ? world.SetTradeKeep(goods, amount) : cleared,
            BuyUpTo => world.SetTradeKeep(goods, null) is var cleared && cleared.Allowed ? world.SetTradeBuy(goods, amount) : cleared,
            _ => Both(world.SetTradeKeep(goods, null), world.SetTradeBuy(goods, null)),
        };
        SayTheVerdict(verdict);

        static PlacementVerdict Both(PlacementVerdict keep, PlacementVerdict buy) => keep.Allowed ? buy : keep;
    }

    /// <summary>The last order's refusal or warning, under the window's sentence — empty when it was simply done.</summary>
    private void SayTheVerdict(PlacementVerdict verdict)
    {
        if (_postWindow is not PostWindow w)
        {
            return;
        }

        w.Verdict.Text = !verdict.Allowed ? verdict.Reason : verdict.Warning;
        w.Verdict.Visible = w.Verdict.Text.Length > 0;
    }

    /// <summary>One good's line in the post's window.</summary>
    private readonly record struct OrderFacts(bool Shown, int Held, int? Keep, int? Buy, string Waits);

    /// <summary>What the post's window says — read from the sim once, written by <see cref="WriteThePostsWindow"/>.</summary>
    private readonly record struct PostFacts(string Title, string Region, string Note, string BoatLine, bool Docked, OrderFacts[] Orders, int?[] Heads);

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

        var orders = new OrderFacts[w.Orders.Count];
        for (int i = 0; i < w.Orders.Count; i++)
        {
            Goods goods = w.Orders[i].Goods;
            int? keep = world.TradeKeep.For(goods), buy = world.TradeBuy.For(goods);
            orders[i] = new OrderFacts(
                GoodKnown(goods) || keep is not null || buy is not null,
                world.InStores(goods),
                keep,
                buy,
                buy is not null && !world.ABoatCanBring(goods) ? $"No boat brings {GoodsName(world, goods)} — the order waits for carts." : string.Empty);
        }

        string due = world.SayWhenTheBoatIsDue();
        string boatLine = world.Boat is TradeBoat boat && world.Tick >= boat.AppearsAtTick && world.Tick <= boat.LeavesAtTick
            ? $"{due} It carries {WhatTheBoatCarries(world, boat)}."
            : due;
        var heads = new int?[w.Heads.Count];
        for (int kind = 0; kind < heads.Length; kind++)
        {
            heads[kind] = world.TradeBuyHeadOf(kind);
        }

        WriteThePostsWindow(w, new PostFacts(post.Name, string.Join('\n', world.SayTheRegionInBrief()), world.SayWhatThePostWillDo(), boatLine, world.BoatIsDocked, orders, heads));
    }

    private static void WriteThePostsWindow(PostWindow w, PostFacts f)
    {
        w.Title.Text = $"{f.Title} — what the village sells and buys";
        w.Region.Text = f.Region;
        w.Note.Text = f.Note;
        w.SendOn.Disabled = !f.Docked;
        w.SendOn.TooltipText = f.Docked ? "The boat leaves on the next tick." : "No boat is tied up at the post.";
        w.BoatLine.Text = f.BoatLine;

        for (int i = 0; i < w.Orders.Count; i++)
        {
            (Goods _, HBoxContainer row, Label _, Label held, OptionButton order, SpinBox amount) = w.Orders[i];
            OrderFacts o = f.Orders[i];
            row.Visible = o.Shown;
            if (!o.Shown)
            {
                continue;
            }

            held.Text = o.Held.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            int kind = o.Keep is not null ? SellAbove : o.Buy is not null ? BuyUpTo : NoOrder;
            if (order.Selected != kind)
            {
                order.Select(kind);
            }

            if ((o.Keep ?? o.Buy) is int set)
            {
                amount.SetValueNoSignal(set);
            }

            amount.Editable = kind != NoOrder;
            order.TooltipText = o.Waits;
        }

        for (int kind = 0; kind < w.Heads.Count && kind < f.Heads.Length; kind++)
        {
            (CheckBox on, SpinBox amount) = w.Heads[kind];
            on.SetPressedNoSignal(f.Heads[kind] is not null);
            if (f.Heads[kind] is int head)
            {
                amount.SetValueNoSignal(head);
            }

            amount.Editable = f.Heads[kind] is not null;
        }

        // The scroll takes the grid's own height up to seven rows (D662): no blank band while few goods are known, and no
        // growth past the window's limit once every good is.
        w.GridScroll.CustomMinimumSize = new Vector2(0, Mathf.Min(w.Grid.GetCombinedMinimumSize().Y, PostGridTallest));
    }

    /// <summary>What a boat on the river carries, in words — its cargo, derived (`SimWorld.CargoOf`).</summary>
    private static string WhatTheBoatCarries(SimWorld world, TradeBoat boat)
    {
        (int[] goods, int[] head) = world.CargoOf(boat);
        if (world.BoatIsDocked && boat.HeadLeftAboard is int[] aboard)
        {
            head = aboard; // D1051: tied up, it carries what the docking sale left, not a fresh roll
        }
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
}
