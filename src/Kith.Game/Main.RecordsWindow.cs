using System.Globalization;
using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The town hall's Records window (W13, `specs/town-hall.md §12`; Joe's calls, D1122) — <b>redesigned by the art lane (A450,
/// `specs/records-window-art.md`; Joe's <i>"All as recommended"</i>)</b>: four tabs, <b>Founders · Collections · Knowledge ·
/// Charts</b>, opened by <i>View records</i> on the hall's card and by <i>Records</i> in the windows column once the hall stands.
/// </summary>
/// <remarks>
/// <para>
/// ⛔ <b>It is read, never pressed</b> (§12.2): nothing in it makes anything happen in the village (a shelf folds; that is all).
/// The sentences are the sim's (<c>FoundersRecord</c>, <c>Shelves</c>, <c>KnowledgeRoster</c>, <c>LifeOf</c>,
/// <c>KnowledgeAtRiskNote</c>); what this file adds is <b>a reading of them laid out</b> — gathered once into
/// <see cref="RecordsFacts"/> by <see cref="TheRecordsOf"/>, so the writer takes facts and the probe can pose a full window.
/// </para>
/// <para>
/// ⭐ <b>A technique's standing</b> (<see cref="StandingOf"/>, the art spec §4) is a count, never a guess: each living soul who
/// carries it (<c>SimWorld.Carries</c>) and each open library that keeps it — exactly what <c>KnowledgeSystem</c> asks before it
/// lets a technique go. Two or more, <i>secure</i>; one, <i>exposed</i>, naming the one thing it rests on; none, <i>lost</i>.
/// Age is shown and decides nothing, because nothing in the sim makes a loss a chance.
/// </para>
/// <para>
/// ⚠️ <b>Written when it opens and once a game day while it is open</b> — never a frame at a time (CLAUDE.md).
/// </para>
/// </remarks>
public partial class Main
{
    /// <summary>A technique's standing (art spec §4), in the order the table sorts them: what needs the player first.</summary>
    internal enum Standing { Exposed, Lost, Secure, NotYet }

    /// <summary>One founder's card (art spec §2).</summary>
    private sealed record FounderCard(string Name, string TradeJob, string Years, string Ended, string Trade, string? WorkedOut, string LiesAt, bool LiesNowhere, string Life, int Id = 0);

    /// <summary>One row of the techniques table (art spec §4).</summary>
    private sealed record TechniqueLine(string TradeJob, string Craft, string Name, Standing Standing, string HeldBy, string HeldTip, string Written, bool Mend, string Says, string? LostNote);

    /// <summary>One row of the masters table (art spec §4.3): a trade's living masters, its first, and the sim's warning.</summary>
    private sealed record MasterLine(string TradeJob, string Trade, string Living, string First, bool Met, string? Risk, string? RiskTip, int Order);

    /// <summary>Everything the window shows, gathered from the sim at once — or posed by the probe.</summary>
    private sealed record RecordsFacts(
        string Hall,
        IReadOnlyList<FounderCard> Founders,
        string Since,
        int AliveSince,
        int GoneSince,
        IReadOnlyList<RecordShelf> Shelves,
        IReadOnlyList<TechniqueLine> Techniques,
        IReadOnlyList<MasterLine> Masters,
        IReadOnlyList<PeopleSample> People,
        IReadOnlyList<PeopleYear> PeopleYears,
        IReadOnlyList<FoodSample> Food,
        int FoodHeld,
        string FoodLasts,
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
        public required VBoxContainer Charts { get; init; }

        /// <summary>The fifth tab's tree (the Chronicle's piece 5, `chronicle.md §3.6`), inside its own scroll both ways.</summary>
        public required VillageTree Tree { get; init; }

        public required ScrollContainer TreeScroll { get; init; }

        /// <summary>A founder's card clicked: their page in the Chronicle (D1150).</summary>
        public Action<int>? Open { get; init; }

        /// <summary>The shelves folded shut — the gifts at first (art spec §3).</summary>
        public HashSet<string> Folded { get; } = new() { "Gifts" };

        /// <summary>How many years the charts look back; 0 is the whole run.</summary>
        public int Years { get; set; } = 10;

        /// <summary>The facts last written, so a lookback or a fold redraws without asking the sim again.</summary>
        public RecordsFacts? Facts { get; set; }

        /// <summary>The game day last written — the window is written afresh once a day while open.</summary>
        public ulong WrittenOnDay { get; set; } = ulong.MaxValue;

        /// <summary>The three charts as last drawn — the probe reads them.</summary>
        public RecordsLineChart? People { get; set; }

        public RecordsLineChart? Stores { get; set; }

        public RecordsLineChart? Flow { get; set; }
    }

    private RecordsWindow? _recordsWindow;

    /// <summary>The window's width (A450: 900, W13's 760) — inside 1280 at the 80 % floor (the probe measures it).</summary>
    private const float RecordsWindowWidth = 900f;

    /// <summary>The most a page stands before it scrolls; a shorter page (Founders) sizes to its content (art spec §1).</summary>
    private const float RecordsPageHeight = 500f;

    /// <summary>The tallest the window may stand, on any tab.</summary>
    private const float RecordsWindowTallest = 620f;

    /// <summary>The page's inner width, where rules and charts run.</summary>
    private const float RecordsInnerWidth = RecordsWindowWidth - 60f;

    /// <summary>The lookbacks above the charts (§12.6; D161's list, Joe's): 1 · 5 · 10 · 20 years · the whole run.</summary>
    private static readonly int[] RecordsLookbacks = { 1, 5, 10, 20, 0 };

    /// <summary>The techniques table's columns: craft, technique, held by, written, standing.</summary>
    private static readonly float[] KnowledgeColumns = { 150f, 150f, 190f, 130f, 190f };

    /// <summary>The masters table's columns: trade, living masters, the first master, the warning.</summary>
    private static readonly float[] MastersColumns = { 150f, 200f, 270f, 190f };

    private const int FoundersTab = 0;

    /// <summary>The founders' cards in a row: every valley's first four.</summary>
    private const int FoundersToARow = 4;

    /// <summary>The fifth tab, the village tree (D1137, piece 5).</summary>
    private const int FamilyTreeTab = 4;

    private static readonly CultureInfo Figures_ = CultureInfo.InvariantCulture;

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
            OpenAt(w.Panel, new Vector2(Edge + DefaultPanelWidth + CardWidth + 32f, TopOfTheLeftColumn() + 26f), RecordsWindowTallest);
        }
    }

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
        if (w.Pages[FamilyTreeTab].Visible)
        {
            LayTheVillageTree(w, world);
        }
    }

    /// <summary>
    /// The village tree laid as the village stands (`chronicle.md §3.6`): when its tab is shown, and once a game day while it shows —
    /// its folds kept, every name opening that person's page (call 8).
    /// </summary>
    private void LayTheVillageTree(RecordsWindow w, SimWorld world) => w.Tree.Lay(world.TheVillageTree(), world, id => OpenThePersonPage(id));

    /// <summary>
    /// <i>"Find in the village tree"</i> on a person's page (call 8): the Records window opened on its fifth tab, every knot above
    /// them opened, and the tree scrolled to centre their ribbon, outlined.
    /// </summary>
    private async void FindInTheVillageTree(int villagerId)
    {
        OpenTheRecords();
        RecordsWindow w = _recordsWindow!;
        ShowTheRecordsTab(w, FamilyTreeTab);
        LayTheVillageTree(w, _loop.World);
        if (w.Tree.Reveal(villagerId) is not Vector2 at)
        {
            return;
        }

        // The scroll's reach is known only once the tree's new size is sorted, a frame on.
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Vector2 view = w.TreeScroll.Size;
        w.TreeScroll.ScrollHorizontal = (int)Mathf.Max(0f, at.X - (view.X / 2f));
        w.TreeScroll.ScrollVertical = (int)Mathf.Max(0f, at.Y - (view.Y / 2f));
    }

    // ---------------------------------------------------------------
    //  Reading the village
    // ---------------------------------------------------------------

    private static RecordsFacts TheRecordsOf(SimWorld world)
    {
        List<RecordShelf> shelves = world.Shelves();
        int since = world.Villagers.Count(v => !v.Founder);
        int alive = world.Villagers.Count(v => !v.Founder && v.Alive);
        int founders = world.Villagers.Count(v => v.Founder);
        int adults = world.Villagers.Count(v => v.Alive && v.LifeStage != LifeStage.Child);
        int children = world.Villagers.Count(v => v.Alive && v.LifeStage == LifeStage.Child);
        int held = world.FoodTheVillageHolds();
        string lasts = SeasonsTheFoodLasts(held, adults, children, world.Config) is int seasons
            ? RunwayWords(held, seasons, adults, children, world.Config)
            : string.Empty;
        return new RecordsFacts(
            world.TownHall?.Name ?? "the town hall",
            FounderCardsOf(world),
            $"{CountWord(founders)} founders. {since} born or come here since; {alive} alive.",
            alive,
            since - alive,
            shelves,
            TechniqueLinesOf(world),
            MasterLinesOf(world, shelves.First(s => s.Title == "Masters")),
            world.PeopleHistory(world.Config.RecordsSampleDays),
            world.PeopleByYear(),
            world.FoodSamples,
            held,
            lasts,
            world.RecordsKeptSinceTick,
            world.OldKeptSinceTick,
            world.Tick,
            world.Config.TicksPerYear,
            world.Config.RecordsSampleDays);
    }

    /// <summary>The founders' cards: the trade they gave most years to, what they worked out, how it ended and where they lie.</summary>
    private static List<FounderCard> FounderCardsOf(SimWorld world)
    {
        List<FounderRecord> records = world.FoundersRecord();
        var cards = new List<FounderCard>();
        foreach (Villager v in world.Villagers.Where(v => v.Founder))
        {
            FounderRecord rec = records.First(r => r.Name == v.FullName);
            SkillProgress? most = null;
            foreach (SkillProgress p in v.Skills)
            {
                if (most is null || p.Ticks > most.Ticks)
                {
                    most = p;
                }
            }

            string job = most is { Ticks: > 0 } && world.Config.SkillWithId(most.SkillId) is SkillRow skill ? world.JobsCatalog.NameOf(skill.GrownBy) : string.Empty;
            int to = SimClock.FromTick(v.GoneAtTick ?? world.Tick, world.Config).Year;
            string ended = v.Alive ? $"still living, at {v.AgeYears}"
                : v.LeftAtTick is not null ? $"left the valley at {v.AgeYears}"
                : v.CauseOfDeath switch
                {
                    CauseOfDeath.OldAge => $"died of old age at {v.AgeYears}",
                    CauseOfDeath.Starvation => $"starved at {v.AgeYears}",
                    CauseOfDeath.Cold => $"died of the cold at {v.AgeYears}",
                    CauseOfDeath.Fever => $"died of a fever at {v.AgeYears}",
                    _ => $"died at {v.AgeYears}",
                };
            var worked = new List<string>();
            for (int id = 0; id < world.TechniquesCatalog.Count; id++)
            {
                if (world.FirstKnownOf(id) is not FirstKnown known)
                {
                    continue;
                }

                // The library's record names its finder (D258) and is the one written down; without one, the first knower noted.
                LibraryRecord? written = world.Libraries.SelectMany(l => l.Records).Where(r => r.TechniqueId == id).Select(r => (LibraryRecord?)r).FirstOrDefault();
                bool theirs = written is LibraryRecord r ? r.FoundBy == v.Name || r.FoundBy == v.FullName : known.FinderId == v.Id;
                if (theirs)
                {
                    worked.Add(world.TechniquesCatalog[id].Name.ToLowerInvariant());
                }
            }

            cards.Add(new FounderCard(
                v.FullName,
                job,
                v.Alive ? $"Year 1 to now" : $"Year 1 to Year {to}",
                ended,
                rec.Trade,
                worked.Count == 0 ? null : string.Join(" and ", worked),
                rec.LiesAt.Length > 0 ? rec.LiesAt : "living",
                rec.LiesAt.Contains("no cemetery", StringComparison.Ordinal) || rec.LiesAt.Length == 0,
                string.Join("\n", world.LifeOf(v)),
                v.Id));
        }

        return cards;
    }

    /// <summary>⭐ A technique's standing (art spec §4) — what stands between it and its loss, counted.</summary>
    internal static Standing StandingOf(bool known, int holders, int openLibraries, bool everKnown) =>
        known ? (holders + openLibraries >= 2 ? Standing.Secure : Standing.Exposed)
        : everKnown ? Standing.Lost
        : Standing.NotYet;

    /// <summary>Every technique's row: who carries it, which open library keeps it, its standing and what it rests on.</summary>
    private static List<TechniqueLine> TechniqueLinesOf(SimWorld world)
    {
        List<KnowledgeRow> roster = world.KnowledgeRoster();
        var lines = new List<TechniqueLine>();
        for (int id = 0; id < world.TechniquesCatalog.Count; id++)
        {
            TechniqueRow t = world.TechniquesCatalog[id];
            KnowledgeRow k = roster[id];
            bool known = world.KnowledgeStates[id] != KnowledgeState.Unknown;
            List<Villager> holders = known
                ? world.Villagers.Where(v => v.Alive && world.Carries(v, t)).OrderByDescending(v => v.FindProgressIn(t.Skill)?.Ticks ?? 0).ThenBy(v => v.Id).ToList()
                : new List<Villager>();
            var libraries = world.Libraries.Where(l => !l.Closed && l.Holds(id)).ToList();
            Standing standing = StandingOf(known, holders.Count, libraries.Count, k.State == "lost");
            string job = world.Config.SkillWithId(t.Skill) is SkillRow skill ? world.JobsCatalog.NameOf(skill.GrownBy) : string.Empty;

            string heldBy = holders.Count switch
            {
                0 => standing == Standing.NotYet ? "—" : "nobody living",
                1 => $"{holders[0].Name}, {holders[0].AgeYears}",
                _ => $"{holders.Count} hold it · best {holders[0].Name}, {holders[0].AgeYears}",
            };
            string heldTip = holders.Count > 0 ? "Holds it: " + string.Join(", ", holders.Select(h => $"{h.Name} ({h.AgeYears})")) : string.Empty;

            // ⚠️ A failing library is the next to fall to a ruin, and a ruin is closed (`SimWorld.Condition.cs`): its records stop
            // counting the day it does — the written technique's hidden risk (art spec §4.2).
            bool mend = libraries.Any(l => world.ConditionOf(l) >= Condition.Failing);
            string written = !t.Recordable ? "cannot be written"
                : libraries.Count == 0 ? (standing == Standing.NotYet ? "—" : "not written")
                : string.Join(", ", libraries.Select(l => l.Name)) + (mend ? " · needs mending" : string.Empty);

            string needs = t.AfterYears is int years ? $"needs a master {job} of {years} years" : $"needs a master {job}";
            string says = standing switch
            {
                Standing.Secure => "secure",
                Standing.Exposed => holders.Count == 1 ? $"rests on {holders[0].Name} alone" : $"rests on {libraries[0].Name} alone",
                Standing.Lost => "lost",
                _ => needs,
            };

            string? lostNote = null;
            if (standing == Standing.Lost)
            {
                // The year it went is not kept (A450); the last holder is (`LastKnowerIds`), and when they went is theirs.
                string last = world.FindVillager(world.LastKnowerIds[id]) is not Villager l ? string.Empty
                    : l.Alive ? $"last held by {l.FullName} · "
                    : $"last held by {l.FullName}, who {(l.LeftAtTick is not null ? "left" : "died")} in Year {SimClock.FromTick(l.GoneAtTick ?? 0, world.Config).Year} · ";
                lostNote = $"{last}comes back with a master {job} raised here, or the carter";
            }

            lines.Add(new TechniqueLine(job, Capitalised(k.Trade), k.Name, standing, heldBy, heldTip, written, mend, says, lostNote));
        }

        return lines;
    }

    /// <summary>Every trade's row: its living masters, its first master (Collections' Masters shelf), and the sim's warning.</summary>
    private static List<MasterLine> MasterLinesOf(SimWorld world, RecordShelf firsts)
    {
        var lines = new List<MasterLine>();
        for (int i = 0; i < world.Config.Skills.Count; i++)
        {
            SkillRow skill = world.Config.Skills[i];
            string job = world.JobsCatalog.NameOf(skill.GrownBy);
            List<Villager> masters = world.Villagers
                .Where(v => v.Alive && v.FindProgressIn(skill.Id) is { Mastered: true })
                .OrderByDescending(v => v.FindProgressIn(skill.Id)!.Ticks).ThenBy(v => v.Id).ToList();
            ShelfEntry first = firsts.Entries[i];
            string living = masters.Count switch
            {
                0 => first.Met ? "none living" : "—",
                1 => $"{masters[0].Name}, {masters[0].AgeYears}",
                _ => $"{masters.Count} · best {masters[0].Name}, {masters[0].AgeYears}",
            };

            // ⭐ The sim's own warning (`KnowledgeAtRiskNote`, D147's one place): the only living master, and old.
            string? tip = masters.Count == 1 ? world.KnowledgeAtRiskNote(masters[0]) : null;
            string? risk = tip is null ? null : $"only {masters[0].Name}, and old";
            int order = risk is not null ? 0 : masters.Count == 0 && first.Met ? 1 : first.Met ? 2 : 3;
            lines.Add(new MasterLine(job, Capitalised(job), living, first.Met ? $"{first.Note}, {first.When}" : "no master yet", first.Met, risk, tip, order));
        }

        return lines;
    }

    private static string Capitalised(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    private static string CountWord(int n) => n switch
    {
        1 => "One", 2 => "Two", 3 => "Three", 4 => "Four", 5 => "Five", 6 => "Six", 7 => "Seven", 8 => "Eight",
        _ => n.ToString(Figures_),
    };

    private static string Grouped(int n) => n.ToString("N0", Figures_);

    // ---------------------------------------------------------------
    //  The pieces it is laid out with
    // ---------------------------------------------------------------

    /// <summary>Words in the heading face, Metamorphous (hud.md §12; D879) — the title, a section's head.</summary>
    private static Label InTheHeadingFace(string text, int size)
    {
        var label = new Label { Text = text, ThemeTypeVariation = UiLook.HeaderLabel };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    /// <summary>A figure standing on its own, in Cardo's lining figures (hud.md §12, D881) — never a figure inside a sentence.</summary>
    private static Label AFigure(string text, int size)
    {
        var label = new Label { Text = text };
        UiLook.Figures(label);
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private static Label Sized(Label label, int size)
    {
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    /// <summary>A label held to a column's width, its overflow an ellipsis.</summary>
    private static Label Cell(Label label, float wide)
    {
        label.CustomMinimumSize = new Vector2(wide, 0);
        label.ClipText = true;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        label.MouseFilter = MouseFilterEnum.Pass;
        return label;
    }

    /// <summary>A painted icon (`textures/ui/icons/`), faded when what it stands for is not met.</summary>
    private static TextureRect IconIn(string set, string name, float side, bool faded = false) => new()
    {
        Texture = UiIcons.Find(set, name),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(side, side),
        MouseFilter = MouseFilterEnum.Pass,
        Modulate = new Color(1, 1, 1, faded ? 0.45f : 1f),
    };

    private static ColorRect Hairline(float wide) => new()
    {
        Color = UiLook.Faint * new Color(1, 1, 1, 0.45f),
        CustomMinimumSize = new Vector2(wide, 1),
        MouseFilter = MouseFilterEnum.Ignore,
    };

    private static HBoxContainer Across(int separation)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", separation);
        return row;
    }

    private static VBoxContainer Down(int separation)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", separation);
        return column;
    }

    /// <summary>
    /// A plate on the window's paper (art spec §1) — a faint wash and a hairline with small margins: a founder's card, a shelf's
    /// tile, the tally. ⚠️ Not <c>CardSkin</c>: its margins are a card's, and seven tiles in it stood 1,040 wide.
    /// </summary>
    private static StyleBox Plate(float margin)
    {
        var plate = new StyleBoxFlat
        {
            BgColor = UiLook.Text * new Color(1, 1, 1, 0.07f),
            BorderColor = UiLook.Text * new Color(1, 1, 1, 0.3f),
            CornerRadiusTopLeft = 3,
            CornerRadiusTopRight = 3,
            CornerRadiusBottomLeft = 3,
            CornerRadiusBottomRight = 3,
        };
        plate.SetBorderWidthAll(1);
        plate.SetContentMarginAll(margin);
        return plate;
    }

    private static PanelContainer OnAPlate(Control inside, float margin)
    {
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
        panel.AddThemeStyleboxOverride("panel", Plate(margin));
        panel.AddChild(inside);
        return panel;
    }

    // ---------------------------------------------------------------
    //  The window
    // ---------------------------------------------------------------

    /// <summary>Build the window once — its head, the four tabs and a page each.</summary>
    private RecordsWindow EnsureTheRecordsWindow()
    {
        if (_recordsWindow is not null)
        {
            return _recordsWindow;
        }

        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, Visible = false, CustomMinimumSize = new Vector2(RecordsWindowWidth, 0) };
        panel.AddThemeStyleboxOverride("panel", PanelSkin());
        VBoxContainer column = Down(6);
        panel.AddChild(column);

        HBoxContainer head = Across(6);
        head.MouseFilter = MouseFilterEnum.Stop;
        Label grip = Muted("⋮⋮");
        grip.TooltipText = "Drag to move this window"; // the Menu's grips' words (D1290)
        grip.MouseFilter = MouseFilterEnum.Stop;
        grip.MouseDefaultCursorShape = CursorShape.Move;
        head.AddChild(grip);
        Label title = InTheHeadingFace("the village's records", 20);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.MouseFilter = MouseFilterEnum.Stop;
        title.ClipText = true;
        title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        head.AddChild(title);
        var close = new Button { Text = "✕", Flat = true, TooltipText = "Close this window" }; // the Menu's windows' words (D1290)
        head.AddChild(close);
        UiLook.WindowHead(head, grip, title, close);
        column.AddChild(head);

        // ⭐ The fifth: the Chronicle's Family tree (D1137, piece 5), the whole village as one house chart (art spec §6).
        HBoxContainer tabRow = Across(18);
        column.AddChild(tabRow);
        var tabGroup = new ButtonGroup();

        VBoxContainer founders = Down(12), shelves = Down(8), knowledge = Down(4), charts = Down(6);
        var tree = new VillageTree { MouseFilter = MouseFilterEnum.Pass, TooltipText = "A name opens their page; a knot folds or opens their family." };
        var treeScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            CustomMinimumSize = new Vector2(RecordsWindowWidth - 24f, RecordsPageHeight - 24f),
        };
        treeScroll.AddChild(tree);
        VBoxContainer treePage = Down(4);
        treePage.AddChild(Muted("Founders at the top · a row a generation · a knot folds or opens a family · a name opens their page"));
        treePage.AddChild(treeScroll);
        var w = new RecordsWindow
        {
            Panel = panel, Title = title, Founders = founders, Shelves = shelves, Knowledge = knowledge, Charts = charts, Tree = tree, TreeScroll = treeScroll,
            Open = id => OpenThePersonPage(id),
        };

        string[] tabNames = { "Founders", "Collections", "Knowledge", "Charts", "Family tree" };
        string[] tabTips =
        {
            "The village's founders: their trades, what they worked out, how each one ended.",
            "What the village has met, and when — its buildings, fields and beasts, and gifts. A record; it grants nothing.",
            "Every technique and what stands between it and its loss; every trade's masters.",
            "The village's people and its food, over the years.",
            "The whole village as one family tree: a line for each founding couple, band and relative by letter, a row a generation.",
        };
        Control[] pages = { Scrolled(founders), Scrolled(shelves), Scrolled(knowledge), Scrolled(charts), treePage };
        for (int t = 0; t < tabNames.Length; t++)
        {
            var tab = new Button { Text = tabNames[t], TooltipText = tabTips[t], ToggleMode = true, ButtonGroup = tabGroup, ButtonPressed = t == FoundersTab, Flat = true };
            tab.AddThemeFontSizeOverride("font_size", 18);
            UiLook.Tab(tab); // the oak's tabs (alternate-ui.md §2 row 4, A577)
            int shown = t;
            tab.Pressed += () =>
            {
                ShowTheRecordsTab(w, shown);
                if (shown == FamilyTreeTab)
                {
                    LayTheVillageTree(w, _loop.World);
                }
            };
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
        FitBelowTheHead(panel, column, "the records", dialed: false); // D1262: never taller than the game's window
        foreach (ScrollContainer page in w.Pages.OfType<ScrollContainer>().Append(treeScroll))
        {
            LetTheListGive(panel, page);
        }

        _recordsWindow = w;
        return w;

        static ScrollContainer Scrolled(Control page)
        {
            page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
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

    /// <summary>Show one tab: its page stands as tall as it needs, up to <see cref="RecordsPageHeight"/>, then scrolls (art spec §1).</summary>
    private void ShowTheRecordsTab(RecordsWindow w, int tab)
    {
        for (int t = 0; t < w.Pages.Count; t++)
        {
            w.Pages[t].Visible = t == tab;
            w.Tabs[t].SetPressedNoSignal(t == tab);
        }

        FitThePage(w, tab);
        w.Panel.ResetSize();
    }

    private void FitThePage(RecordsWindow w, int tab)
    {
        if (w.Pages[tab] is ScrollContainer scroll && scroll.GetChild(0) is Control page)
        {
            float wants = page.GetCombinedMinimumSize().Y + 4f;
            AskFor(scroll, Mathf.Min(wants, RecordsPageHeight));
        }
    }

    /// <summary>Write every tab from the facts — once a day, never a frame at a time.</summary>
    private void WriteTheRecords(RecordsWindow w, RecordsFacts facts)
    {
        w.Facts = facts;
        w.Title.Text = $"The records of {facts.Hall}"; // a title's capital (D1290)
        WriteTheFounders(w.Founders, facts, w.Open);
        WriteTheShelves(w, facts);
        WriteTheKnowledge(w.Knowledge, facts);
        WriteTheCharts(w, facts);
        for (int t = 0; t < w.Pages.Count; t++)
        {
            if (w.Pages[t].Visible)
            {
                FitThePage(w, t);
            }
        }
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

    // ---------------------------------------------------------------
    //  Founders (art spec §2)
    // ---------------------------------------------------------------

    /// <summary>
    /// The Founders tab: a line for the village they left, a card a founder — the trade's icon in a ring, the name, the years, how
    /// it ended; the trade, what they worked out, where they lie — and a mark for everyone since. A card's tooltip is their life
    /// (<c>LifeOf</c>, the Chronicle's piece 1), and a click opens their page (piece 4, D1150).
    /// </summary>
    private static void WriteTheFounders(VBoxContainer page, RecordsFacts facts, Action<int>? open)
    {
        Emptied(page);
        page.AddChild(Sized(Body(facts.Since), 20));

        // ⭐ Four to a row (A633): a valley settled again has eight founders and more (`SimWorld.Refounding`), and in one row they ran
        // the window off the screen's side.
        var cards = new GridContainer { Columns = FoundersToARow };
        cards.AddThemeConstantOverride("h_separation", 12);
        cards.AddThemeConstantOverride("v_separation", 12);
        int count = Mathf.Clamp(facts.Founders.Count, 1, FoundersToARow);
        float wide = (RecordsWindowWidth - 70f - (12f * (count - 1))) / count;
        foreach (FounderCard f in facts.Founders)
        {
            VBoxContainer inside = Down(3);
            inside.AddChild(new RecordsMedallion { Icon = UiIcons.Find("trades", f.TradeJob), CustomMinimumSize = new Vector2(0, 70), MouseFilter = MouseFilterEnum.Pass });
            Label name = InTheHeadingFace(f.Name, 19);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            name.CustomMinimumSize = new Vector2(wide - 24f, 0);
            inside.AddChild(name);
            Label years = Body(f.Years);
            years.HorizontalAlignment = HorizontalAlignment.Center;
            inside.AddChild(years);
            Label ended = Muted(f.Ended);
            ended.HorizontalAlignment = HorizontalAlignment.Center;
            inside.AddChild(ended);
            inside.AddChild(new RecordsFlourish { CustomMinimumSize = new Vector2(0, 14) });
            inside.AddChild(FounderLine("trades", f.TradeJob, f.Trade, false));
            inside.AddChild(FounderLine("buildings", "library", f.WorkedOut is string w ? $"worked out {w}" : "no technique worked out", f.WorkedOut is null));
            inside.AddChild(FounderLine("buildings", "small cemetery", f.LiesAt, f.LiesNowhere));

            PanelContainer card = OnAPlate(inside, 10f);
            card.CustomMinimumSize = new Vector2(wide, 0);
            card.TooltipText = f.Life;
            if (f.Id != 0 && open is not null)
            {
                int id = f.Id;
                card.TooltipText += "\n\nClick for their page in the Chronicle.";
                card.MouseDefaultCursorShape = CursorShape.PointingHand;
                card.GuiInput += e =>
                {
                    if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                    {
                        open(id);
                    }
                };
            }

            cards.AddChild(card);
        }

        page.AddChild(cards);

        int since = facts.AliveSince + facts.GoneSince;
        VBoxContainer strip = Down(2);
        strip.AddChild(new RecordsEveryoneSince
        {
            Alive = facts.AliveSince,
            Gone = facts.GoneSince,
            CustomMinimumSize = new Vector2(RecordsWindowWidth - 80f, RecordsEveryoneSince.RowTall * Mathf.Max(1, RecordsEveryoneSince.RowsFor(since, RecordsWindowWidth - 80f))),
            MouseFilter = MouseFilterEnum.Pass,
        });
        Label under = Muted("everyone since");
        under.HorizontalAlignment = HorizontalAlignment.Center;
        strip.AddChild(under);
        PanelContainer plate = OnAPlate(strip, 8f);
        plate.TooltipText = $"A mark for each soul born or come here since the founders — {facts.AliveSince} living, inked; {facts.GoneSince} gone, faded.";
        page.AddChild(plate);
    }

    private static HBoxContainer FounderLine(string set, string icon, string words, bool faded)
    {
        HBoxContainer line = Across(6);
        line.AddChild(IconIn(set, icon, 20f, faded));
        Label label = Body(words);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(140f, 0);
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (faded)
        {
            UiLook.Tint(label, UiLook.Ghost);
        }

        line.AddChild(label);
        return line;
    }

    // ---------------------------------------------------------------
    //  Collections (art spec §3)
    // ---------------------------------------------------------------

    /// <summary>The shelves this tab holds; techniques and masters are the Knowledge tab's (art spec §3, Joe's call 4).</summary>
    private static readonly string[] CollectionShelves = { "Buildings", "Fields and beasts", "Gifts" };

    /// <summary>A met entry's year for the sort — <i>before the records</i> first, as 0.</summary>
    internal static int YearOfAFirst(string when) =>
        when.StartsWith("Year ", StringComparison.Ordinal) && int.TryParse(when.AsSpan(5), NumberStyles.Integer, Figures_, out int year) ? year : 0;

    /// <summary>
    /// The Collections tab: three shelves, each headed with how many of its entries are met and a bar for it, folding; a grid of
    /// seven, met first by the year first met, each its painted icon, name and year; what is not met, one plain silhouette, so
    /// no shape is given away.
    /// </summary>
    private void WriteTheShelves(RecordsWindow w, RecordsFacts facts)
    {
        VBoxContainer page = w.Shelves;
        Emptied(page);
        foreach (string title in CollectionShelves)
        {
            if (facts.Shelves.FirstOrDefault(s => s.Title == title) is not RecordShelf shelf)
            {
                continue;
            }

            bool folded = w.Folded.Contains(title);
            HBoxContainer head = Across(12);
            var fold = new Button { Text = $"{(folded ? "▸" : "▾")}  {title} — {shelf.Met} of {shelf.Entries.Count}", Flat = true, ThemeTypeVariation = UiLook.HeaderButton };
            fold.AddThemeFontSizeOverride("font_size", 19);
            fold.Pressed += () =>
            {
                if (!w.Folded.Remove(title))
                {
                    w.Folded.Add(title);
                }

                WriteTheShelves(w, facts);
                FitThePage(w, 1);
                w.Panel.ResetSize();
            };
            head.AddChild(fold);
            head.AddChild(new RecordsShelfBar
            {
                Share = shelf.Entries.Count == 0 ? 0f : (float)shelf.Met / shelf.Entries.Count,
                CustomMinimumSize = new Vector2(220, 18),
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
            });
            page.AddChild(head);
            if (folded)
            {
                continue;
            }

            var grid = new GridContainer { Columns = 7 };
            grid.AddThemeConstantOverride("h_separation", 8);
            grid.AddThemeConstantOverride("v_separation", 8);
            bool goods = title == "Fields and beasts";
            foreach (ShelfEntry e in shelf.Entries.Where(e => e.Met).OrderBy(e => YearOfAFirst(e.When)).Concat(shelf.Entries.Where(e => !e.Met)))
            {
                grid.AddChild(ATile(e, goods));
            }

            page.AddChild(grid);
        }

        page.AddChild(Muted("A record of what the village has met. It grants nothing. Techniques and masters are on the Knowledge tab."));
    }

    private static PanelContainer ATile(ShelfEntry e, bool goods)
    {
        VBoxContainer inside = Down(0);
        PanelContainer tile = OnAPlate(inside, 4f);
        tile.CustomMinimumSize = new Vector2(112, 94);
        if (!e.Met)
        {
            inside.AddChild(new RecordsSilhouette { CustomMinimumSize = new Vector2(46, 46), Sheaf = goods });
            tile.Modulate = new Color(1, 1, 1, 0.55f);
            tile.TooltipText = "Not met yet.";
            return tile;
        }

        inside.AddChild(IconIn(goods && e.Note == "kept" ? "beasts" : goods ? "goods" : "buildings", e.Name, 46f));
        Label name = Cell(Sized(Body(e.Name), 14), 100f);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        inside.AddChild(name);
        bool before = e.When == "before the records";
        Label year = Muted(before ? "before records" : e.When);
        year.HorizontalAlignment = HorizontalAlignment.Center;
        inside.AddChild(year);
        string note = e.Note.Length > 0 && e.Note != "kept" ? $" {Capitalised(e.Note)}." : string.Empty;
        tile.TooltipText = before
            ? $"{e.Name} — first met before the hall kept its records.{note}"
            : $"{e.Name} — first {(goods ? (e.Note == "kept" ? "kept" : "brought in") : "raised")} in {e.When}.{note}";
        return tile;
    }

    // ---------------------------------------------------------------
    //  Knowledge (art spec §4)
    // ---------------------------------------------------------------

    /// <summary>
    /// The Knowledge tab: the tally of standings, then every technique — craft, technique, held by, written, standing — what needs
    /// the player first; then every trade's masters, the sim's <i>only one, and old</i> warning first.
    /// </summary>
    private static void WriteTheKnowledge(VBoxContainer page, RecordsFacts facts)
    {
        Emptied(page);
        HBoxContainer tally = Across(10);
        foreach ((Standing standing, string word) in new[] { (Standing.Secure, "secure"), (Standing.Exposed, "exposed"), (Standing.Lost, "lost"), (Standing.NotYet, "not worked out") })
        {
            tally.AddChild(new RecordsStandingMark { Kind = standing, CustomMinimumSize = new Vector2(16, 16), SizeFlagsVertical = SizeFlags.ShrinkCenter });
            tally.AddChild(AFigure(facts.Techniques.Count(t => t.Standing == standing).ToString(Figures_), 18));
            tally.AddChild(Body(word));
            tally.AddChild(new Control { CustomMinimumSize = new Vector2(14, 0) });
        }

        page.AddChild(OnAPlate(tally, 8f));
        page.AddChild(Muted("Standing counts what stands between a technique and its loss: each living soul who holds it, and each open library that keeps it."));

        page.AddChild(InTheHeadingFace("Techniques", 18));
        page.AddChild(ColumnHeads(new[] { "Craft", "Technique", "Held by", "Written", "Standing" }, KnowledgeColumns));
        page.AddChild(Hairline(RecordsInnerWidth));
        foreach (TechniqueLine t in facts.Techniques.OrderBy(t => (int)t.Standing))
        {
            page.AddChild(ATechniqueRow(t));
            page.AddChild(Hairline(RecordsInnerWidth));
        }

        page.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        page.AddChild(InTheHeadingFace("Masters", 18));
        page.AddChild(ColumnHeads(new[] { "Trade", "Living masters", "The first master", string.Empty }, MastersColumns));
        page.AddChild(Hairline(RecordsInnerWidth));
        foreach (MasterLine m in facts.Masters.OrderBy(m => m.Order))
        {
            page.AddChild(AMasterRow(m));
        }
    }

    private static HBoxContainer ColumnHeads(string[] heads, float[] widths)
    {
        HBoxContainer row = Across(4);
        for (int i = 0; i < heads.Length; i++)
        {
            row.AddChild(Cell(Muted(heads[i]), widths[i]));
        }

        return row;
    }

    private static HBoxContainer ACraft(string job, string words, float wide, bool faded)
    {
        HBoxContainer craft = Across(6);
        craft.CustomMinimumSize = new Vector2(wide, 0);
        craft.AddChild(IconIn("trades", job, 22f, faded));
        craft.AddChild(Cell(Body(words), wide - 30f));
        return craft;
    }

    private static Control ATechniqueRow(TechniqueLine t)
    {
        bool notYet = t.Standing == Standing.NotYet;
        HBoxContainer row = Across(4);
        row.AddChild(ACraft(t.TradeJob, t.Craft, KnowledgeColumns[0], notYet));
        row.AddChild(Cell(Body(t.Name), KnowledgeColumns[1]));
        Label held = Cell(Body(t.HeldBy), KnowledgeColumns[2]);
        held.TooltipText = t.HeldTip;
        row.AddChild(held);
        Label written = Cell(Body(t.Written), KnowledgeColumns[3]);
        if (t.Mend)
        {
            UiLook.Tint(written, UiLook.Warned);
            written.TooltipText = "The library is failing: once it falls to a ruin it is closed, and what it keeps no longer counts. The builders mend it.";
        }

        row.AddChild(written);
        HBoxContainer standing = Across(6);
        standing.CustomMinimumSize = new Vector2(KnowledgeColumns[4], 0);
        standing.AddChild(new RecordsStandingMark { Kind = t.Standing, CustomMinimumSize = new Vector2(18, 18), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        Label says = Body(t.Says);
        says.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        says.CustomMinimumSize = new Vector2(KnowledgeColumns[4] - 26f, 0);
        UiLook.Tint(says, RecordsStandingMark.InkOf(t.Standing));
        standing.AddChild(says);
        row.AddChild(standing);
        if (notYet)
        {
            row.Modulate = new Color(1, 1, 1, 0.6f);
        }

        if (t.LostNote is not string lost)
        {
            return row;
        }

        VBoxContainer both = Down(0);
        both.AddChild(row);
        Label note = Muted(lost);
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        note.CustomMinimumSize = new Vector2(RecordsInnerWidth - 40f, 0);
        var indent = Across(0);
        indent.AddChild(new Control { CustomMinimumSize = new Vector2(30, 0) });
        indent.AddChild(note);
        both.AddChild(indent);
        return both;
    }

    private static HBoxContainer AMasterRow(MasterLine m)
    {
        HBoxContainer row = Across(4);
        row.AddChild(ACraft(m.TradeJob, m.Trade, MastersColumns[0], !m.Met));
        row.AddChild(Cell(Body(m.Living), MastersColumns[1]));
        row.AddChild(Cell(Body(m.First), MastersColumns[2]));
        Label risk = Cell(Body(m.Risk ?? string.Empty), MastersColumns[3]);
        if (m.Risk is not null)
        {
            UiLook.Tint(risk, UiLook.Warned);
            risk.TooltipText = m.RiskTip ?? string.Empty;
        }

        row.AddChild(risk);
        if (!m.Met)
        {
            row.Modulate = new Color(1, 1, 1, 0.55f);
        }

        return row;
    }

    // ---------------------------------------------------------------
    //  Charts (art spec §5)
    // ---------------------------------------------------------------

    /// <summary>
    /// The Charts tab at the lookback chosen: People — three figures from today's count, the living, children and old placed by
    /// the day they were counted, each year's comings and goings beneath on the same years; Food — the stores and how long they
    /// last, brought in and eaten so far this year, the stores on a chart of their own, brought in and eaten on another with the
    /// stretch between them shaded. A stretch before a record was kept is hatched and says so, so the years line up.
    /// </summary>
    private void WriteTheCharts(RecordsWindow w, RecordsFacts facts)
    {
        VBoxContainer page = w.Charts;
        Emptied(page);
        HBoxContainer look = Across(14);
        look.AddChild(Muted("Looking back:"));
        foreach (int years in RecordsLookbacks)
        {
            var button = new Button { Text = years == 0 ? "the whole run" : years == 1 ? "1 year" : $"{years} years", ToggleMode = true, ButtonPressed = years == w.Years, Flat = true };
            button.AddThemeFontSizeOverride("font_size", 16);
            int chosen = years;
            button.Pressed += () =>
            {
                w.Years = chosen;
                Redrawn(w, facts);
            };
            look.AddChild(button);
        }

        page.AddChild(look);
        int perYear = Mathf.Max(1, facts.TicksPerYear);
        ulong back = (ulong)(Mathf.Max(1, w.Years) * perYear);
        ulong from = w.Years == 0 || facts.Now < back ? 0UL : facts.Now - back;

        // ---- People ----
        page.AddChild(InTheHeadingFace("People", 18));
        PeopleSample now = facts.People.Count > 0 ? facts.People[^1] : default;
        page.AddChild(HeadlineFigures(new[] { (Grouped(now.Alive), "living"), (Grouped(now.Children), "children"), (now.Old >= 0 ? Grouped(now.Old) : "—", "old") }));
        List<PeopleSample> people = facts.People.Where(p => p.Tick >= from).ToList();
        w.People = new RecordsLineChart
        {
            From = from,
            To = facts.Now,
            TicksPerYear = perYear,
            CustomMinimumSize = new Vector2(RecordsInnerWidth, 130),
            Lines = new[]
            {
                new RecordsSeries("living", UiLook.Text, people.Select(p => (p.Tick, (float)p.Alive)).ToArray()),
                new RecordsSeries("children", UiLook.Known, people.Select(p => (p.Tick, (float)p.Children)).ToArray()),

                // ⭐ The old (D1126): counted, never worked out — drawn only over the days somebody counted them.
                new RecordsSeries("old", UiLook.Stamp, people.Where(p => p.Old >= 0).Select(p => (p.Tick, (float)p.Old)).ToArray()),
            },
        };
        page.AddChild(w.People);
        int firstYear = (int)(from / (ulong)perYear) + 1;
        List<PeopleYear> years2 = facts.PeopleYears.Where(y => y.Year >= firstYear).ToList();
        page.AddChild(new RecordsComingsAndGoings
        {
            From = from,
            To = facts.Now,
            TicksPerYear = perYear,
            CustomMinimumSize = new Vector2(RecordsInnerWidth, 44),
            Years = years2.Select(y => (y.Year, y.Born + y.Came, y.Died + y.Left)).ToArray(),
        });
        int born = years2.Sum(y => y.Born), died = years2.Sum(y => y.Died), came = years2.Sum(y => y.Came), left = years2.Sum(y => y.Left);
        string oldNote = facts.OldKeptSince > from ? $" Who was old was not kept before Year {(int)(facts.OldKeptSince / (ulong)perYear) + 1} — this village is older than that record." : string.Empty;
        Label peopleSays = Muted($"In these years {born} were born, {came} came up the valley, {died} died and {left} left.{oldNote}");
        peopleSays.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        peopleSays.CustomMinimumSize = new Vector2(RecordsInnerWidth, 0);
        page.AddChild(peopleSays);

        // ---- Food ----
        page.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6) });
        page.AddChild(InTheHeadingFace("Food", 18));
        List<FoodSample> food = facts.Food.Where(f => f.Tick >= from && f.Tick != SimWorld.BeforeTheRecords).ToList();
        ulong yearBegan = facts.Now - (facts.Now % (ulong)perYear);
        var thisYear = facts.Food.Where(f => f.Tick >= yearBegan && f.Tick != SimWorld.BeforeTheRecords).ToList();
        string stores = facts.FoodLasts.Length > 0 ? $"in the stores · {facts.FoodLasts}" : "in the stores";
        page.AddChild(HeadlineFigures(new[] { (Grouped(facts.FoodHeld), stores), (Grouped(thisYear.Sum(f => f.BroughtIn)), "brought in so far this year"), (Grouped(thisYear.Sum(f => f.Eaten)), "eaten so far this year") }));
        ulong unkept = facts.KeptSince > from ? facts.KeptSince : 0UL;
        string noRecord = unkept > 0 ? $"no record before Year {(int)(facts.KeptSince / (ulong)perYear) + 1}" : string.Empty;
        w.Stores = new RecordsLineChart
        {
            From = from,
            To = facts.Now,
            TicksPerYear = perYear,
            NoRecordUntil = unkept,
            NoRecord = noRecord,
            YearTicks = false,
            CustomMinimumSize = new Vector2(RecordsInnerWidth, 86),
            Lines = new[] { new RecordsSeries("in the stores", UiLook.Text, food.Select(f => (f.Tick, (float)f.Held)).ToArray()) },
        };
        page.AddChild(w.Stores);
        w.Flow = new RecordsLineChart
        {
            From = from,
            To = facts.Now,
            TicksPerYear = perYear,
            NoRecordUntil = unkept,
            NoRecord = noRecord,
            ShadeBetween = true,
            CustomMinimumSize = new Vector2(RecordsInnerWidth, 96),
            Lines = new[]
            {
                new RecordsSeries("brought in", UiLook.Known, food.Select(f => (f.Tick, (float)f.BroughtIn)).ToArray()),
                new RecordsSeries("eaten", UiLook.Refused, food.Select(f => (f.Tick, (float)f.Eaten)).ToArray()),
            },
        };
        page.AddChild(w.Flow);
        Label foodSays = Muted(food.Count == 0 ? "No food has been counted yet — the first count is in a few days."
            : $"Brought in and eaten are counted every {facts.DaysPerSample} days: shaded green where more came in than was eaten, red where more was eaten.");
        foodSays.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        foodSays.CustomMinimumSize = new Vector2(RecordsInnerWidth, 0);
        page.AddChild(foodSays);
    }

    /// <summary>A lookback pressed: the charts written again at its span, the page refitted.</summary>
    private void Redrawn(RecordsWindow w, RecordsFacts facts)
    {
        WriteTheCharts(w, facts);
        FitThePage(w, 3);
    }

    /// <summary>Headline figures over a chart — each a figure in Cardo and its words under it (art spec §5).</summary>
    private static HBoxContainer HeadlineFigures((string Figure, string Words)[] figures)
    {
        HBoxContainer row = Across(40);
        foreach ((string figure, string words) in figures)
        {
            VBoxContainer one = Down(-4);
            one.AddChild(AFigure(figure, 28));
            one.AddChild(Muted(words));
            row.AddChild(one);
        }

        return row;
    }
}
