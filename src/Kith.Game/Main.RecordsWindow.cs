using Kith.Sim.Core;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The town hall's Records window (W13, `specs/town-hall.md §12`; Joe's calls, D1122 — <i>"All as recommended"</i>): four
/// tabs, <b>Founders · Collections · Knowledge · Charts</b>, opened by <i>View records</i> on the hall's card and by
/// <i>Records</i> in the windows column once the hall stands.
/// </summary>
/// <remarks>
/// <para>
/// ⛔ <b>It is read, never pressed</b> (§12.2): nothing in it makes anything happen in the village. Every sentence is the
/// sim's (<c>SimWorld.FoundersRecord</c>, <c>Shelves</c>, <c>KnowledgeRoster</c>, <c>PeopleHistory</c>, <c>FoodSamples</c>),
/// guarded there (<c>HallRecordsTests</c>); the writer (<see cref="WriteTheRecords"/>) takes those facts, so the probe can
/// pose a full window without a hall standing — the post's ledger's shape (D1080).
/// </para>
/// <para>
/// ⚠️ <b>Written when it opens and once a game day while it is open</b> — never a frame at a time (CLAUDE.md): the people
/// chart is worked out from every villager's life, and that is a reading to take when the village has changed, not sixty
/// times a second.
/// </para>
/// </remarks>
public partial class Main
{
    /// <summary>Everything the window shows, gathered from the sim at once — or posed by the probe.</summary>
    private sealed record RecordsFacts(
        string Hall,
        IReadOnlyList<FounderRecord> Founders,
        string Since,
        IReadOnlyList<RecordShelf> Shelves,
        IReadOnlyList<KnowledgeRow> Knowledge,
        IReadOnlyList<PeopleSample> People,
        IReadOnlyList<PeopleYear> PeopleYears,
        IReadOnlyList<FoodSample> Food,
        ulong KeptSince,
        ulong OldKeptSince,
        ulong Now,
        int TicksPerYear,
        int DaysPerSample);

    private sealed class RecordsWindow
    {
        public required PanelContainer Panel { get; init; }
        public required Label Title { get; init; }
        public List<Button> Tabs { get; } = new();
        public List<Control> Pages { get; } = new();
        public required VBoxContainer Founders { get; init; }
        public required VBoxContainer Shelves { get; init; }
        public required VBoxContainer Knowledge { get; init; }
        public required RecordsChart People { get; init; }
        public required RecordsChart Stores { get; init; }
        public required RecordsChart Flow { get; init; }
        public required Label PeopleSays { get; init; }
        public required Label FoodSays { get; init; }
        public required Label NotKeptBefore { get; init; }
        public List<Button> Lookbacks { get; } = new();

        /// <summary>How many years the charts look back; 0 is the whole run.</summary>
        public int Years { get; set; } = 10;

        /// <summary>The facts last written, so a lookback pressed redraws the charts without asking the sim again.</summary>
        public RecordsFacts? Facts { get; set; }

        /// <summary>The game day last written — the window is written afresh once a day while open.</summary>
        public ulong WrittenOnDay { get; set; } = ulong.MaxValue;
    }

    private RecordsWindow? _recordsWindow;

    /// <summary>The window's width — inside 1280 at the 80 % floor with the columns beside it (§12.2; the probe measures it).</summary>
    private const float RecordsWindowWidth = 760f;

    /// <summary>Each page's height: a page scrolls inside it, so the window never stands taller than <see cref="RecordsWindowTallest"/>.</summary>
    private const float RecordsPageHeight = 440f;

    /// <summary>The tallest the window may stand, on any tab — the post's ledger's number (D597).</summary>
    private const float RecordsWindowTallest = 560f;

    /// <summary>An entry's width on a Collections shelf: four to a row.</summary>
    private const float RecordsEntryWidth = 170f;

    private const float RecordsChartHeight = 120f;

    /// <summary>The lookbacks above the charts (§12.6; D161's list, Joe's): 1 · 5 · 10 · 20 years · the whole run.</summary>
    private static readonly int[] RecordsLookbacks = { 1, 5, 10, 20, 0 };

    private const int FoundersTab = 0;

    /// <summary>Open the Records window over the map — the hall card's <i>View records</i>, and <i>Records</i> in the column.</summary>
    private void OpenTheRecords()
    {
        RecordsWindow w = EnsureTheRecordsWindow();
        bool opens = !w.Panel.Visible;
        w.Panel.Visible = true;
        RaiseToTheFront(w.Panel);
        w.WrittenOnDay = ulong.MaxValue;
        RefreshTheRecordsWindow(_loop.World);
        if (opens)
        {
            w.Panel.Position = WhereTheRecordsOpen(Size);
        }
    }

    /// <summary>Where it opens: beside the left column and the card, moved in until the whole of it is inside the game (D1083).</summary>
    private Vector2 WhereTheRecordsOpen(Vector2 game) => WhollyOnScreen(
        new Vector2(Edge + DefaultPanelWidth + CardWidth + 32f, TopOfTheLeftColumn() + 26f),
        new Vector2(_recordsWindow!.Panel.GetCombinedMinimumSize().X + Edge, RecordsWindowTallest + Edge),
        game);

    /// <summary>Write the window as the village stands — once a game day while it is open, and on opening.</summary>
    private void RefreshTheRecordsWindow(SimWorld world)
    {
        if (_recordsWindow is not { Panel.Visible: true } w)
        {
            return;
        }

        ulong day = world.Tick / (ulong)Mathf.Max(1, world.Config.TicksPerDay);
        if (day == w.WrittenOnDay)
        {
            return;
        }

        w.WrittenOnDay = day;
        WriteTheRecords(w, TheRecordsOf(world));
    }

    private static RecordsFacts TheRecordsOf(SimWorld world) => new(
        world.TownHall?.Name ?? "the town hall",
        world.FoundersRecord(),
        world.SinceTheFounders(),
        world.Shelves(),
        world.KnowledgeRoster(),
        world.PeopleHistory(world.Config.RecordsSampleDays),
        world.PeopleByYear(),
        world.FoodSamples,
        world.RecordsKeptSinceTick,
        world.OldKeptSinceTick,
        world.Tick,
        world.Config.TicksPerYear,
        world.Config.RecordsSampleDays);

    /// <summary>Build the window once — its head, the four tabs and a page each.</summary>
    private RecordsWindow EnsureTheRecordsWindow()
    {
        if (_recordsWindow is not null)
        {
            return _recordsWindow;
        }

        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, Visible = false, CustomMinimumSize = new Vector2(RecordsWindowWidth, 0) };
        panel.AddThemeStyleboxOverride("panel", CardSkin(true));
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        panel.AddChild(column);

        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop };
        head.AddThemeConstantOverride("separation", 6);
        Label grip = Muted("⋮⋮");
        grip.MouseFilter = MouseFilterEnum.Stop;
        grip.MouseDefaultCursorShape = CursorShape.Move;
        head.AddChild(grip);
        Label title = Body("the village's records");
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.MouseFilter = MouseFilterEnum.Stop;
        title.ClipText = true;
        title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        head.AddChild(title);
        var close = new Button { Text = "✕", Flat = true, TooltipText = "Close" };
        head.AddChild(close);
        column.AddChild(head);

        var tabRow = new HBoxContainer();
        tabRow.AddThemeConstantOverride("separation", 4);
        column.AddChild(tabRow);
        var tabGroup = new ButtonGroup();

        VBoxContainer founders = PageColumn(), shelves = PageColumn(), knowledge = PageColumn();

        // ---- Charts (§12.6) ----
        var charts = new VBoxContainer();
        charts.AddThemeConstantOverride("separation", 6);
        var lookRow = new HBoxContainer();
        lookRow.AddThemeConstantOverride("separation", 4);
        lookRow.AddChild(Muted("Looking back:"));
        charts.AddChild(lookRow);
        charts.AddChild(Body("People"));
        var people = new RecordsChart { CustomMinimumSize = new Vector2(RecordsWindowWidth - 48f, RecordsChartHeight) };
        charts.AddChild(people);
        Label peopleSays = Wrapped(Muted(string.Empty));
        peopleSays.CustomMinimumSize = new Vector2(RecordsWindowWidth - 48f, 0);
        charts.AddChild(peopleSays);
        charts.AddChild(Body("Food"));
        var stores = new RecordsChart { CustomMinimumSize = new Vector2(RecordsWindowWidth - 48f, RecordsChartHeight * 0.75f) };
        charts.AddChild(stores);
        var flow = new RecordsChart { CustomMinimumSize = new Vector2(RecordsWindowWidth - 48f, RecordsChartHeight * 0.75f) };
        charts.AddChild(flow);
        Label foodSays = Wrapped(Muted(string.Empty));
        foodSays.CustomMinimumSize = new Vector2(RecordsWindowWidth - 48f, 0);
        charts.AddChild(foodSays);
        Label notKept = Wrapped(Muted(string.Empty));
        notKept.CustomMinimumSize = new Vector2(RecordsWindowWidth - 48f, 0);
        charts.AddChild(notKept);

        var w = new RecordsWindow
        {
            Panel = panel,
            Title = title,
            Founders = founders,
            Shelves = shelves,
            Knowledge = knowledge,
            People = people,
            Stores = stores,
            Flow = flow,
            PeopleSays = peopleSays,
            FoodSays = foodSays,
            NotKeptBefore = notKept,
        };

        foreach (int years in RecordsLookbacks)
        {
            var look = new Button
            {
                Text = years == 0 ? "the whole run" : years == 1 ? "1 year" : $"{years} years",
                ToggleMode = true,
                ButtonPressed = years == w.Years,
            };
            int chosen = years;
            look.Pressed += () =>
            {
                w.Years = chosen;
                foreach (Button b in w.Lookbacks)
                {
                    b.SetPressedNoSignal(b == look);
                }

                if (w.Facts is RecordsFacts facts)
                {
                    WriteTheCharts(w, facts);
                }
            };
            lookRow.AddChild(look);
            w.Lookbacks.Add(look);
        }

        string[] tabNames = { "Founders", "Collections", "Knowledge", "Charts" };
        string[] tabTips =
        {
            "The village's founders: their trades, their years here, how each one ended.",
            "What the village has met, and when — its buildings, fields and beasts, techniques, masters and gifts. A record; it grants nothing.",
            "Every technique: who carries it, the best of them, where it is written — and what rests on one pair of hands.",
            "The village's people and its food, over the years.",
        };
        Control[] pages = { Scrolled(founders), Scrolled(shelves), Scrolled(knowledge), Scrolled(charts) };
        for (int t = 0; t < tabNames.Length; t++)
        {
            var tab = new Button { Text = tabNames[t], TooltipText = tabTips[t], ToggleMode = true, ButtonGroup = tabGroup, ButtonPressed = t == FoundersTab };
            int shown = t;
            tab.Pressed += () => ShowTheRecordsTab(w, shown);
            tabRow.AddChild(tab);
            w.Tabs.Add(tab);
            pages[t].Visible = t == FoundersTab;
            column.AddChild(pages[t]);
            w.Pages.Add(pages[t]);
        }

        MakeDraggable(grip, panel);
        MakeDraggable(title, panel);
        close.Pressed += () => panel.Visible = false;
        panel.MouseEntered += () => RaiseToTheFront(panel);
        AddChild(panel);
        _recordsWindow = w;
        return w;

        static VBoxContainer PageColumn()
        {
            var page = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            page.AddThemeConstantOverride("separation", 6);
            return page;
        }

        static ScrollContainer Scrolled(Control page)
        {
            var scroll = new ScrollContainer
            {
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
                CustomMinimumSize = new Vector2(RecordsWindowWidth - 24f, RecordsPageHeight),
            };
            scroll.AddChild(page);
            return scroll;
        }
    }

    private static void ShowTheRecordsTab(RecordsWindow w, int tab)
    {
        for (int t = 0; t < w.Pages.Count; t++)
        {
            w.Pages[t].Visible = t == tab;
            w.Tabs[t].SetPressedNoSignal(t == tab);
        }

        w.Panel.ResetSize();
    }

    /// <summary>Write every tab from the facts. The pages are written afresh — once a day, never a frame at a time.</summary>
    private static void WriteTheRecords(RecordsWindow w, RecordsFacts facts)
    {
        w.Facts = facts;
        w.Title.Text = $"the records of {facts.Hall}";
        WriteTheFounders(w.Founders, facts);
        WriteTheShelves(w.Shelves, facts.Shelves);
        WriteTheKnowledge(w.Knowledge, facts.Knowledge);
        WriteTheCharts(w, facts);
    }

    private static void Emptied(Container page)
    {
        while (page.GetChildCount() > 0)
        {
            Node child = page.GetChild(0);
            page.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>A label that wraps at the page's width — every wrapped label gets its width (D597).</summary>
    private static Label PageLine(Label label)
    {
        Label line = Wrapped(label);
        line.CustomMinimumSize = new Vector2(RecordsWindowWidth - 60f, 0);
        return line;
    }

    /// <summary>The Founders tab (§12.3): a block a founder, then the line for the village they left.</summary>
    private static void WriteTheFounders(VBoxContainer page, RecordsFacts facts)
    {
        Emptied(page);
        foreach (FounderRecord f in facts.Founders)
        {
            page.AddChild(Heading(f.Name));
            page.AddChild(PageLine(Body($"{f.Trade} · {f.Lived}")));
            page.AddChild(PageLine(Muted(f.LiesAt.Length > 0 ? $"{f.Ended} · {f.LiesAt}" : f.Ended)));
        }

        page.AddChild(PageLine(Body(facts.Since)));
    }

    /// <summary>
    /// The Collections tab (§12.4): five shelves, each with how many of its entries are met. A met entry is its name, its year
    /// and who; a blank is a faded <i>?</i> — but a technique not worked out shows its name, faded, with what it takes (call 2).
    /// </summary>
    private static void WriteTheShelves(VBoxContainer page, IReadOnlyList<RecordShelf> shelves)
    {
        Emptied(page);
        foreach (RecordShelf shelf in shelves)
        {
            page.AddChild(Heading($"{shelf.Title} — {shelf.Met} of {shelf.Entries.Count}"));
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 8);
            flow.AddThemeConstantOverride("v_separation", 6);
            bool techniques = shelf.Title == "Techniques";
            foreach (ShelfEntry entry in shelf.Entries)
            {
                var tile = new VBoxContainer { CustomMinimumSize = new Vector2(RecordsEntryWidth, 0) };
                tile.AddThemeConstantOverride("separation", 0);
                if (entry.Met || techniques)
                {
                    Label name = Body(entry.Name);
                    name.ClipText = true;
                    name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                    name.CustomMinimumSize = new Vector2(RecordsEntryWidth, 0);
                    name.TooltipText = entry.Name;
                    name.MouseFilter = MouseFilterEnum.Pass;
                    tile.AddChild(name);
                    string says = string.Join(" · ", new[] { entry.When, entry.Note }.Where(s => s.Length > 0));
                    Label under = Wrapped(Muted(says));
                    under.CustomMinimumSize = new Vector2(RecordsEntryWidth, 0);
                    tile.AddChild(under);
                    if (!entry.Met)
                    {
                        tile.Modulate = new Color(1, 1, 1, 0.45f);
                    }
                    else if (entry.Lost)
                    {
                        UiLook.Tint(name, UiLook.Faint);
                    }
                }
                else
                {
                    Label blank = Body("?");
                    UiLook.Tint(blank, UiLook.Ghost);
                    blank.TooltipText = "Not met yet.";
                    blank.MouseFilter = MouseFilterEnum.Pass;
                    tile.AddChild(blank);
                }

                flow.AddChild(tile);
            }

            page.AddChild(flow);
        }

        page.AddChild(PageLine(Muted("A record of what the village has met. It grants nothing.")));
    }

    /// <summary>The Knowledge tab (§12.5): a block a technique — its trade and state, who carries it, the best, where written, and the warning.</summary>
    private static void WriteTheKnowledge(VBoxContainer page, IReadOnlyList<KnowledgeRow> rows)
    {
        Emptied(page);
        foreach (KnowledgeRow row in rows)
        {
            Label name = Body($"{row.Name} — {row.Trade.ToLowerInvariant()} · {row.State}");
            page.AddChild(name);
            if (row.State is "not worked out")
            {
                UiLook.Tint(name, UiLook.Faint);
                continue;
            }

            if (row.Lost is string lost)
            {
                page.AddChild(PageLine(Muted(lost)));
                continue;
            }

            string best = row.Best.Length > 0 ? $" · the best, {row.Best}" : string.Empty;
            page.AddChild(PageLine(Muted($"Known by {row.Carriers}{best} · written: {row.Written}")));
            if (row.AtRisk is string risk)
            {
                Label warning = PageLine(Body(risk));
                UiLook.Tint(warning, UiLook.Warned);
                page.AddChild(warning);
            }
        }
    }

    /// <summary>
    /// The years a food chart spans — its own samples', not the lookback's: an older village's samples begin at the load, and a
    /// chart labelled ten years over forty days of food lied (seen in a window on his Ashbourne, D1123).
    /// </summary>
    private static string TheSpan(ulong first, ulong last, int ticksPerYear, bool sinceTheLoad)
    {
        int year = Mathf.Max(1, ticksPerYear);
        (Kith.Sim.World.Season Season, int Year) At(ulong tick) =>
            ((Kith.Sim.World.Season)((int)(tick % (ulong)year) / Mathf.Max(1, year / 4)), (int)(tick / (ulong)year) + 1);
        var (fromSeason, fromYear) = At(first);
        var (toSeason, toYear) = At(last);
        string from = sinceTheLoad ? $"{fromSeason}, Year {fromYear}" : $"Year {fromYear}";
        return fromYear == toYear && !sinceTheLoad ? $"Year {toYear}" : $"{from} to {toSeason}, Year {toYear}";
    }

    /// <summary>The Charts tab (§12.6), at the lookback chosen: people, then the food in the stores and what came in and went.</summary>
    private static void WriteTheCharts(RecordsWindow w, RecordsFacts facts)
    {
        ulong from = w.Years == 0 || facts.Now < (ulong)(w.Years * facts.TicksPerYear) ? 0UL : facts.Now - (ulong)(w.Years * facts.TicksPerYear);
        int firstYear = (int)(from / (ulong)Mathf.Max(1, facts.TicksPerYear)) + 1;
        int lastYear = (int)(facts.Now / (ulong)Mathf.Max(1, facts.TicksPerYear)) + 1;
        string span = firstYear == lastYear ? $"Year {lastYear}" : $"Year {firstYear} to Year {lastYear}";

        List<PeopleSample> people = facts.People.Where(p => p.Tick >= from).ToList();
        List<PeopleYear> years = facts.PeopleYears.Where(y => y.Year >= firstYear).ToList();
        w.People.Show(
            span,
            new[]
            {
                new ChartLine("living", UiLook.Text, people.Select(p => (float)p.Alive).ToArray()),
                new ChartLine("children", UiLook.Known, people.Select(p => (float)p.Children).ToArray()),

                // ⭐ The old (D1126, Joe: "yes record who was old"): counted, not worked out — NaN where nobody counted, and the
                // chart leaves that stretch undrawn rather than drawing a zero that never was.
                new ChartLine("old", UiLook.Stamp, people.Select(p => p.Old < 0 ? float.NaN : p.Old).ToArray()),
            },
            years.Select(y => (float)(y.Born + y.Came)).ToArray(),
            years.Select(y => (float)(y.Died + y.Left)).ToArray());
        int born = years.Sum(y => y.Born), died = years.Sum(y => y.Died), came = years.Sum(y => y.Came), left = years.Sum(y => y.Left);
        PeopleSample now = facts.People.Count > 0 ? facts.People[^1] : default;
        string old = now.Old >= 0 ? $", {now.Old} old" : string.Empty;
        int oldFrom = (int)(facts.OldKeptSince / (ulong)Mathf.Max(1, facts.TicksPerYear)) + 1;
        w.PeopleSays.Text = $"{now.Alive} living, {now.Children} of them children{old}. {span}: {born} born, {came} came up the valley, "
            + $"{died} died, {left} left. The marks under the line are each year's comings and goings."
            + (facts.OldKeptSince > 0 ? $"\nWho was old was not kept before Year {oldFrom} — this village is older than that record." : string.Empty);

        List<FoodSample> food = facts.Food.Where(f => f.Tick >= from && f.Tick != SimWorld.BeforeTheRecords).ToList();
        string foodSpan = food.Count == 0 ? span : TheSpan(food[0].Tick, food[^1].Tick, facts.TicksPerYear, facts.KeptSince > from);
        w.Stores.Show(foodSpan, new[] { new ChartLine("in the stores", UiLook.Text, food.Select(f => (float)f.Held).ToArray()) }, null, null);
        w.Flow.Show(
            $"every {facts.DaysPerSample} days",
            new[]
            {
                new ChartLine("brought in", UiLook.Working, food.Select(f => (float)f.BroughtIn).ToArray()),
                new ChartLine("eaten", UiLook.Warned, food.Select(f => (float)f.Eaten).ToArray()),
            },
            null,
            null);
        int inTotal = food.Sum(f => f.BroughtIn), eaten = food.Sum(f => f.Eaten);
        w.FoodSays.Text = food.Count == 0 ? "No food has been counted yet — the first count is in a few days."
            : $"{foodSpan}: {inTotal} food brought in, {eaten} eaten; {food[^1].Held} in the stores now.";
        int keptFrom = (int)(facts.KeptSince / (ulong)Mathf.Max(1, facts.TicksPerYear)) + 1;
        w.NotKeptBefore.Text = facts.KeptSince > 0 ? $"Food was not kept before Year {keptFrom} — this village is older than its records." : string.Empty;
        w.NotKeptBefore.Visible = facts.KeptSince > 0;
    }

    /// <summary>
    /// <c>records:</c> (W13, `town-hall.md §12.8`) — the Records window posed at its fullest: four founders with the longest
    /// names, every shelf full and every entry's note long, every technique carried by a crowd and at risk, eighty years of
    /// charts. Each tab stands inside the game's width and <see cref="RecordsWindowTallest"/>; every founder is named; a blank
    /// shelf shows its <i>?</i>; the charts hold their lines; and the hall card's <i>View records</i> opens it.
    /// </summary>
    private string TheRecordsAreKept()
    {
        RecordsWindow w = EnsureTheRecordsWindow();
        bool wasOpen = w.Panel.Visible;
        w.Panel.Visible = true;
        try
        {
            SimWorld world = _loop.World;
            string longName = new('F', SimWorld.NameLengthLimit);
            var founders = Enumerable.Range(0, 4)
                .Select(_ => new FounderRecord(longName, "41 years a woodcutter", "61 years here", "died of old age in Year 62, at 78", "lies in the cemetery by the river"))
                .ToList();
            var shelves = world.Shelves()
                .Select((shelf, n) => new RecordShelf(shelf.Title, shelf.Entries
                    .Select((e, i) => n == 0 && i == 0 ? e with { Met = false, When = string.Empty, Note = string.Empty }
                        : e with { Met = true, When = "before the records", Note = $"we knew this once — it went with {longName}", Lost = n == 2 })
                    .ToList()))
                .ToList();
            string crowd = string.Join(", ", Enumerable.Range(0, 4).Select(_ => $"{longName} (78)")) + " and 31 more";
            var knowledge = Enumerable.Range(0, Mathf.Max(1, world.TechniquesCatalog.Count))
                .Select(_ => new KnowledgeRow(new string('T', 30), "Woodcutting", "worked out", crowd, longName, "cannot be written down",
                    $"{longName}, 78, is the only one who knows crop rotation, and it is not written down."))
                .ToList();
            const int perYear = 480, years = 80;
            var people = Enumerable.Range(0, (years * 12) + 1)
                .Select(i => new PeopleSample((ulong)(i * 40), 4 + (i % 120), i % 30, (ulong)(i * 40) < 75UL * perYear ? -1 : i % 20)).ToList();
            var peopleYears = Enumerable.Range(1, years).Select(y => new PeopleYear(y, y % 5, y % 3, y % 2, y % 7 == 0 ? 1 : 0)).ToList();
            var food = Enumerable.Range(0, years * 12).Select(i => new FoodSample((ulong)(i * 40), 300 + (i % 50), 280, 2_000 + (i % 400))).ToList();
            var facts = new RecordsFacts(new string('H', SimWorld.NameLengthLimit), founders, "Since them: 121 born or come here; 90 alive.",
                shelves, knowledge, people, peopleYears, food, 72UL * perYear, 75UL * perYear, (ulong)(years * perYear), perYear, 10);
            WriteTheRecords(w, facts);

            var faults = new List<string>();
            float widest = 0f, tallest = 0f;
            for (int t = 0; t < w.Tabs.Count; t++)
            {
                ShowTheRecordsTab(w, t);
                ForceUpdateTransform();
                Vector2 wants = w.Panel.GetCombinedMinimumSize();
                widest = Mathf.Max(widest, wants.X);
                tallest = Mathf.Max(tallest, wants.Y);
                if (wants.X > Size.X - (2f * Edge))
                {
                    faults.Add($"{w.Tabs[t].Text} wants {wants.X:F0} of a {Size.X:F0} game");
                }

                if (wants.Y > RecordsWindowTallest)
                {
                    faults.Add($"{w.Tabs[t].Text} stands {wants.Y:F0} tall, past {RecordsWindowTallest:F0}");
                }
            }

            int named = w.Founders.GetChildren().OfType<Label>().Count(l => l.Text == longName);
            if (named != 4)
            {
                faults.Add($"{named} of 4 founders named");
            }

            int headings = w.Shelves.GetChildren().OfType<Label>().Count(l => l.Text.Contains(" of ", StringComparison.Ordinal) && l.Text.Contains(" — ", StringComparison.Ordinal));
            bool blank = w.Shelves.FindChildren("*", nameof(Label), true, false).OfType<Label>().Any(l => l.Text == "?");
            if (headings != 5 || !blank)
            {
                faults.Add($"{headings} of 5 shelves headed, a blank {(blank ? "shows" : "does not show")}");
            }

            if (w.People.Lines.Count != 3 || w.People.Lines[0].Values.Length < 2 || w.Flow.Lines.Count != 2 || w.Stores.Lines.Count != 1)
            {
                faults.Add("a chart holds no lines");
            }

            // ⭐ The old line (D1126): undrawn before its count began, drawn after, and the sentence under it saying when.
            float[] oldLine = w.People.Lines.Count == 3 ? w.People.Lines[2].Values : Array.Empty<float>();
            if (!oldLine.Any(float.IsNaN) || !oldLine.Any(v => !float.IsNaN(v)) || !w.PeopleSays.Text.Contains("not kept before Year 76", StringComparison.Ordinal))
            {
                faults.Add($"the old line is not kept from Year 76 (\"{w.PeopleSays.Text}\")");
            }

            if (!w.NotKeptBefore.Visible || !w.NotKeptBefore.Text.Contains("Year 73", StringComparison.Ordinal))
            {
                faults.Add($"an older village's food chart says \"{w.NotKeptBefore.Text}\", not when its records began");
            }

            if (faults.Count > 0)
            {
                return $"[widths] records: ❌ {string.Join("; ", faults)}";
            }

            // The hall card's button opens it (it is the one path a player has, with Records in the column).
            w.Panel.Visible = false;
            OpenTheRecords();
            return !w.Panel.Visible ? "[widths] records: ❌ View records did not open the window"
                : $"[widths] records: ✅ four tabs at their fullest, widest {widest:F0}, tallest {tallest:F0} (of {RecordsWindowTallest:F0}); four founders named, five shelves and a blank, three charts, the older village's line; View records opens it";
        }
        finally
        {
            ShowTheRecordsTab(w, FoundersTab);
            w.Panel.Visible = wasOpen;
        }
    }
}

/// <summary>One line on a records chart: its name in the legend, its ink, its values left to right.</summary>
internal sealed record ChartLine(string Name, Color Ink, float[] Values);

/// <summary>
/// A records chart (W13, `town-hall.md §12.6`): lines over a span, the top value written at the left, the span at the foot, a
/// legend at the right — and, for people, a mark a year for its comings (above the floor) and goings (below). Drawn when it is
/// given new values, never asked anything per frame. Stand-in inks until the art lane's (§12.10).
/// </summary>
internal sealed partial class RecordsChart : Control
{
    private IReadOnlyList<ChartLine> _lines = Array.Empty<ChartLine>();
    private float[]? _up;
    private float[]? _down;
    private string _span = string.Empty;

    /// <summary>What the chart holds now — the probe reads it.</summary>
    public IReadOnlyList<ChartLine> Lines => _lines;

    public void Show(string span, IReadOnlyList<ChartLine> lines, float[]? up, float[]? down)
    {
        _span = span;
        _lines = lines;
        _up = up;
        _down = down;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Font font = ThemeDB.FallbackFont;
        const int size = 11;
        const float left = 44f, foot = 16f, marks = 10f;
        float wide = Size.X - left - 110f;
        float floor = Size.Y - foot - (_up is null ? 0f : marks);
        float top = 4f;
        DrawRect(new Rect2(left, top, wide, floor - top), UiLook.Empty);

        float most = 1f;
        foreach (ChartLine line in _lines)
        {
            foreach (float v in line.Values)
            {
                if (!float.IsNaN(v))
                {
                    most = Mathf.Max(most, v);
                }
            }
        }

        DrawString(font, new Vector2(2f, top + size), $"{most:0}", HorizontalAlignment.Left, left - 6f, size, UiLook.Faint);
        DrawString(font, new Vector2(2f, floor), "0", HorizontalAlignment.Left, left - 6f, size, UiLook.Faint);
        DrawString(font, new Vector2(left, Size.Y - 3f), _span, HorizontalAlignment.Left, wide, size, UiLook.Faint);

        for (int l = 0; l < _lines.Count; l++)
        {
            float[] values = _lines[l].Values;
            if (values.Length >= 2)
            {
                // ⭐ A NaN is a day nobody counted (D1126, the old before their count began): the line is drawn in its counted
                // runs only, so a village older than the record shows a gap, never a zero that never was.
                var run = new List<Vector2>(values.Length);
                for (int i = 0; i <= values.Length; i++)
                {
                    if (i < values.Length && !float.IsNaN(values[i]))
                    {
                        run.Add(new Vector2(left + (wide * i / (values.Length - 1)), floor - ((floor - top) * values[i] / most)));
                        continue;
                    }

                    if (run.Count >= 2)
                    {
                        DrawPolyline(run.ToArray(), _lines[l].Ink, 1.5f, true);
                    }
                    else if (run.Count == 1)
                    {
                        DrawCircle(run[0], 2f, _lines[l].Ink);
                    }

                    run.Clear();
                }
            }
            else if (values.Length == 1 && !float.IsNaN(values[0]))
            {
                DrawCircle(new Vector2(left + (wide / 2f), floor - ((floor - top) * values[0] / most)), 2f, _lines[l].Ink);
            }

            DrawString(font, new Vector2(left + wide + 10f, top + size + (l * (size + 4))), _lines[l].Name, HorizontalAlignment.Left, 100f, size, _lines[l].Ink);
        }

        if (_up is { Length: > 0 } up && _down is { } down)
        {
            float most2 = 1f;
            for (int i = 0; i < up.Length; i++)
            {
                most2 = Mathf.Max(most2, Mathf.Max(up[i], i < down.Length ? down[i] : 0f));
            }

            float step = wide / up.Length;
            float mid = floor + (marks / 2f);
            for (int i = 0; i < up.Length; i++)
            {
                float x = left + (step * (i + 0.5f));
                DrawLine(new Vector2(x, mid), new Vector2(x, mid - ((marks / 2f) * up[i] / most2)), UiLook.Working, 2f);
                if (i < down.Length)
                {
                    DrawLine(new Vector2(x, mid), new Vector2(x, mid + ((marks / 2f) * down[i] / most2)), UiLook.Refused, 2f);
                }
            }
        }
    }
}
