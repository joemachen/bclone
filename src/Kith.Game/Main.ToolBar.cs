using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE TOOL BAR AND ITS FLYOUTS (<c>hud.md §8</c>, D879). One band at the bottom centre, one row: the categories with
/// anything earned (each an icon over its word — its first building's painted icon, call 9), a divider, Move, Remove ▴ and
/// Harvest ▴, a divider, and Menu ▴ (D998, Joe's order — Paint land went into Homes' flyout). A click opens one flyout above
/// its button — that category's buildings, Remove's and Harvest's tools, or the windows' words — and it closes on a pick, the same button, Esc, right-click or a click elsewhere; one at a time, never
/// on hover (§1.2). The flyout is its own floater, so the bar is one height in every state. The tabs, the <i>Show:</i>
/// row, Cancel and the hotkey line went: Esc and right-click put a tool down, and each key is in its button's tooltip or
/// Settings' <i>Keys</i>. While a tool is in hand its options stand beside the bar: the brush's shape for a brush, and an
/// Esc button for every tool, so putting a tool down stays something the player can see.
/// </remarks>
public partial class Main
{
    /// <summary>
    /// ⭐ THE BAR'S PINNED HEIGHT, logical px — measured at D879, one row in every state (a flyout is not the bar), and
    /// asserted by <c>bar height:</c>. <c>CLAUDE.md</c>'s line carries it. Was 183 (three rows and a hint line) to D878;
    /// 104 at D879 with its words in the heading face, 110 since D883 in the body face (narrower by a third, taller by 6).
    /// </summary>
    private const float ToolBarHeight = 110f;

    private PanelContainer _toolBarPanel = null!;
    private HBoxContainer _toolBarRow = null!;
    private PanelContainer _flyout = null!;
    private PanelContainer _toolOptions = null!;
    private Button _escButton = null!;

    /// <summary>Whether a flyout is open — which one is <c>_tab</c> and <c>_filter</c> (a category's on Build).</summary>
    private bool _flyoutOpen;

    /// <summary>The flyout and width its row was last laid out for (D973) — laid out again only when one changes.</summary>
    private (BuildTab Tab, BuildCategory? Filter, float Width)? _flyoutLaidOutFor;

    /// <summary>The category buttons on the bar, in today's order.</summary>
    private readonly List<(BuildCategory Category, Button Button)> _categoryButtons = new();

    /// <summary>Remove ▴ and Harvest ▴.</summary>
    private Button _removeButton = null!;

    private Button _harvestButton = null!;

    /// <summary>Menu, at the bar's right end: opens the windows' words as a flyout (D998).</summary>
    private Button _menuButton = null!;

    /// <summary>Whether the windows' menu is up — a flyout of its own, never with a build flyout (D998).</summary>
    private bool _menuOpen;

    /// <summary>
    /// A tool's own words while it is not in hand — Move's and Paint land's. ⚠️ The relight blanked every unlit button's
    /// tooltip, so the two read nothing until held (the screens review, finding 23, D1286).
    /// </summary>
    private readonly Dictionary<Button, string> _restingTips = new();

    /// <summary>Move: a tool on the bar itself, never in a flyout (§8.1; Paint land was one until D998).</summary>
    private readonly HashSet<Button> _barTools = new();

    /// <summary>The keys that have no button, for Settings' <i>Keys</i> (§8.4) — the old hotkey line's, one a line.</summary>
    private static readonly string[] KeysWithNoButton =
    {
        "W A S D — pan the map", "wheel — zoom", "R — turn what is in hand · shift+R squares it", "Tab — routes",
        "Home — centre on the village", "C — fold every window", "H — hide every window", "B — the brush's shape",
        "Esc — close, put down, pause", "F5 — quicksave · F7 — load it",
    };

    private VBoxContainer? _keysList;

    // ⭐ Each says what its group is for (the screens review, finding 23, D1290): *"Works: the buildings the village knows"* said
    // nothing the button did not. No building is named, so a tooltip never tells of one the village has yet to learn (D502).
    private static readonly (BuildCategory Category, string Label, string Holds)[] Categories =
    {
        (BuildCategory.Works, "Works", "the builders' own work, and the workshops that make things"),
        (BuildCategory.Food, "Food", "fields, herds, the hunt and the kitchens"),
        (BuildCategory.Resources, "Resources", "where the village's wood, stone and the wild's gifts come from"),
        (BuildCategory.Storage, "Storage & trade", "where goods are kept, and where they come and go"),
        (BuildCategory.Knowledge, "Knowledge", "where the village learns, and keeps what it knows"),
        (BuildCategory.Civic, "Civic", "the buildings the whole village shares"),
        (BuildCategory.Homes, "Homes", "where the families live, and the land painted for them"),
        (BuildCategory.Other, "Other", "buildings this build has no group for"),
    };

    /// <summary>The bar, its flyout floater and the tool options — built once.</summary>
    private void BuildControlPanel()
    {
        VBoxContainer body = Floating(Edge, Edge, 0f, 0f, Corner.BottomLeft);
        _toolBarPanel = _panels[^1];
        _toolBarPanel.Resized += FitEveryWindow; // every window's room is what the bar leaves (A633)
        _controlBar = body;
        _toolBarRow = new HBoxContainer();
        _toolBarRow.AddThemeConstantOverride("separation", 4);
        body.AddChild(_toolBarRow);

        // The flyout: one floater, the strip's buttons in a flow that wraps before it leaves the window (D242's flow).
        VBoxContainer flyBody = Floating(Edge, Edge, 0f, 0f, Corner.TopLeft);
        _flyout = _panels[^1];
        _flyout.AddThemeStyleboxOverride("panel", UiLook.SmallBox());
        _flyout.Visible = false;
        _stripRow = FlowRow();
        flyBody.AddChild(_stripRow);

        BuildingsCatalog catalogue = _loop.World.BuildingsCatalog;
        foreach ((BuildCategory category, string label, string holds) in Categories)
        {
            BuildingKind? first = FirstBuildingIn(category);
            Control mark = first is BuildingKind kind
                ? UiIcons.Or("buildings", catalogue.NameOf(kind), () => new BuildingGlyph(kind, true))
                : new BuildingGlyph(BuildingKind.Pile, known: false);
            BuildCategory captured = category;
            Button button = StripButton(label, mark, () => ToggleTheFlyout(BuildTab.Build, captured));
            button.TooltipText = $"{label}: {holds}";
            _categoryButtons.Add((category, button));
            _toolBarRow.AddChild(button);
        }

        _toolBarRow.AddChild(new VSeparator());

        // The strip's buttons, then Move lifted onto the bar (a tool, not a building, §8.1). ⭐ PAINT LAND STAYS IN HOMES'
        // FLYOUT (Joe's play note, D998: *"move "paint land" into the "homes" menu"*) — it is where the homes go.
        BuildTheStrip();
        foreach ((BuildTab _, BuildCategory _, Button button, BuildingKind? _, ToolMark? mark) in _strip)
        {
            if (mark is ToolMark.PaintLand)
            {
                button.TooltipText = "Paint land: where the village may build its homes — right-click or Esc to put it down";
                _restingTips[button] = button.TooltipText;
            }

            if (mark is ToolMark.Move)
            {
                _stripRow.RemoveChild(button);
                _toolBarRow.AddChild(button);
                _barTools.Add(button);
                button.TooltipText = "Move: pick a building up and set it down elsewhere — R turns it; right-click or Esc to put the tool down";
                _restingTips[button] = button.TooltipText;
            }
            else
            {
                // ⭐ A pick closes the flyout (§8.2), and a building picked is seen — its gold goes (D880).
                button.Pressed += CloseTheFlyout;
                foreach ((BuildTab _, BuildCategory _, Button b, BuildingKind? kind, ToolMark? _) in _strip)
                {
                    if (ReferenceEquals(b, button) && kind is BuildingKind picked)
                    {
                        button.Pressed += () => Seen(SeenKey(picked));
                    }
                }
            }
        }

        foreach ((BuildingKind house, Button homes) in _homesAs)
        {
            homes.Pressed += CloseTheFlyout;
            homes.Pressed += () => Seen(SeenKey(house)); // a house chosen is seen (D894)
        }

        _removeButton = StripButton("Remove ▴", UiIcons.Or("tools", nameof(ToolMark.Demolish), () => new ToolGlyph(ToolMark.Demolish)),
            () => ToggleTheFlyout(BuildTab.Removal, null));
        _removeButton.TooltipText = "Remove: demolish, empty, destroy — pulling a building down is a builder's job, and costs half what raising it did";
        _harvestButton = StripButton("Harvest ▴", UiIcons.Or("tools", nameof(ToolMark.HarvestAll), () => new ToolGlyph(ToolMark.HarvestAll)),
            () => ToggleTheFlyout(BuildTab.Harvest, null));
        _harvestButton.TooltipText = "Harvest: mark trees, stone and iron to take — painted ground is felled or dug by whoever is spare";
        _toolBarRow.AddChild(_removeButton);
        _toolBarRow.AddChild(_harvestButton);

        // ⭐ MENU, AT THE BAR'S RIGHT END (Joe's play note, D998: *"add "menu" as a button in place of "Paint Land" and that
        // becomes a flyout for the bottom left text menu … that frees up more screen space"*): the windows' words, once a
        // column always in the corner, open above it as a flyout does (§8.2). Its mark was the windows' grip until
        // Joe saw it. ⭐ NO MARK, AND ITS WORD ON THE OTHERS' LINE (Joe, D1000: *"remove the handle/grip from 'menu' and put it
        // in line with the other menu items"*): a blank of Remove's icon's size, laid out above the word as theirs is.
        _toolBarRow.AddChild(new VSeparator());
        _menuButton = StripButton("Menu ▴", new Control { MouseFilter = MouseFilterEnum.Ignore }, ToggleTheMenu);
        if (_removeButton.Icon is Texture2D beside)
        {
            _menuButton.Icon = ImageTexture.CreateFromImage(Image.CreateEmpty(beside.GetWidth(), beside.GetHeight(), false, Image.Format.Rgba8));
            _menuButton.IconAlignment = _removeButton.IconAlignment;
            _menuButton.VerticalIconAlignment = _removeButton.VerticalIconAlignment;
            _menuButton.ExpandIcon = _removeButton.ExpandIcon;
            _menuButton.AddThemeConstantOverride("icon_max_width", _removeButton.GetThemeConstant("icon_max_width"));
        }

        _menuButton.TooltipText = "Menu: the village's windows — People, Professions, Buildings, Stores, the build queue, Lore, the village log, the Chronicle, Settings and, once the hall stands, Records"; // D1286: Chronicle and Records were missing
        _toolBarRow.AddChild(_menuButton);

        // ⭐ THE TOOL'S OPTIONS, BESIDE THE BAR WHILE A TOOL IS IN HAND (§8.4): the brush's shape (key B) for a brush, and Esc.
        VBoxContainer optBody = Floating(Edge, Edge, 0f, 0f, Corner.BottomLeft);
        _toolOptions = _panels[^1];
        _toolOptions.AddThemeStyleboxOverride("panel", UiLook.SmallBox());
        var options = new HBoxContainer();
        options.AddThemeConstantOverride("separation", 4);
        optBody.AddChild(options);
        _shapeButton = new Button { Text = string.Empty, Flat = true, TooltipText = "The brush's shape — B" };
        _shapeButton.Pressed += () => _map.CycleBrushShape();
        options.AddChild(_shapeButton);
        _escButton = new Button { Text = "Esc", Flat = true, TooltipText = "Put the tool down — Esc, or right-click on the map" };
        _escButton.Pressed += () =>
        {
            CloseTheFlyout();
            _map.PutTheToolDown();
        };
        options.AddChild(_escButton);
        _toolOptions.Visible = false;
        _map.BrushChanged += RelabelTheBrush;

        // ⭐ THE INFO CARD (`build-cards.md §2.2`, D971): text only, docked beside the flyout, its foot on the bar.
        BuildTheInfoCard();
        RelabelTheBrush();

        // ⚠️ The body face, not the headers' (D883): set in Metamorphous the row stood 104 logical and 1,160 px wide at
        // 2560, twice the mock's, and the at-rest screen measured 22.5 % against the spec's 16. The old strip's buttons were
        // body text too (A120 made only the old main row of tabs headers).
        RefreshTheStrip();

        // ⛔⛔ NO BUTTON MAY KEEP KEYBOARD FOCUS (D706): a focused button fires on Space's release.
        RefuseKeyboardFocus(body);
        RefuseKeyboardFocus(flyBody);
        RefuseKeyboardFocus(optBody);
        RefuseKeyboardFocus(_infoBody);

        // ⭐ THE BAR RELIGHTS ITSELF FROM THE MAP, NOT FROM THE BUTTON THAT WAS PRESSED — one source (unchanged).
        _map.ToolChanged += RelightTheStrip;

        // ⛔ The refusal goes to the village log (D396); the announce is the lit button's tooltip (D397).
        _map.PlacementMessageChanged += SayInTheLog;
        _map.ToolAnnounced += _ => RelightTheStrip();
    }

    /// <summary>The first building of a category, in the catalogue's order — its icon is the category's (call 9).</summary>
    /// <remarks>
    /// ⭐ Homes wears the cabin's (A376): it wore the well's, its one building on the strip, until the well went to Civic; the
    /// dwellings are chosen under *Build homes as*, not filed by <see cref="CategoryOf"/>, so the loop never finds them.
    /// </remarks>
    private BuildingKind? FirstBuildingIn(BuildCategory category)
    {
        if (category == BuildCategory.Homes)
        {
            return BuildingKind.Home;
        }

        BuildingsCatalog catalogue = _loop.World.BuildingsCatalog;
        for (int id = 0; id < catalogue.Count; id++)
        {
            var kind = (BuildingKind)id;
            if (catalogue.Has(id) && catalogue[kind]?.HouseCapacity is not > 0 && System.Enum.IsDefined(kind)
                && CategoryOf(kind, known: true) == category)
            {
                return kind;
            }
        }

        return null;
    }

    /// <summary>Open this flyout, or close it if it is the one open — one at a time (§8.2).</summary>
    private void ToggleTheFlyout(BuildTab tab, BuildCategory? category)
    {
        bool same = _flyoutOpen && _tab == tab && (tab != BuildTab.Build || _filter == category);
        _flyoutOpen = !same;
        _menuOpen = false;
        _tab = tab;
        _filter = tab == BuildTab.Build ? category : null;

        // ⭐ A category's gold goes when its flyout opens (D880): the refresh's relight marks what the flyout shows (D894).
        RefreshTheStrip();
    }

    private void CloseTheFlyout()
    {
        if (!_flyoutOpen && !_menuOpen)
        {
            return;
        }

        _flyoutOpen = false;
        _menuOpen = false;
        RefreshTheStrip();
    }

    /// <summary>Open the windows' menu above its button, or close it — one flyout at a time, so a build flyout closes (D998).</summary>
    private void ToggleTheMenu()
    {
        bool open = !_menuOpen;
        _flyoutOpen = false;
        _menuOpen = open;
        RefreshTheStrip();
    }

    /// <summary>Whether a flyout of either kind is up — a category's, a tool's or the menu (D998).</summary>
    private bool AFlyoutIsUp => _flyoutOpen || _menuOpen;

    /// <summary>The bar's button whose flyout this is.</summary>
    private Button? TheFlyoutsButton() => _tab switch
    {
        BuildTab.Removal => _removeButton,
        BuildTab.Harvest => _harvestButton,
        _ => _categoryButtons.Find(c => c.Category == _filter).Button,
    };

    /// <summary>A click outside the flyout and the bar, or a right-click, closes it (§8.2). Never consumed.</summary>
    public override void _Input(InputEvent @event)
    {
        NoteTheHand(@event);
        if (!AFlyoutIsUp || @event is not InputEventMouseButton { Pressed: true } click)
        {
            return;
        }

        Control open = _menuOpen ? _windowsColumn : _flyout;
        bool inside = open.GetGlobalRect().HasPoint(click.Position) || _toolBarPanel.GetGlobalRect().HasPoint(click.Position);
        if (click.ButtonIndex == MouseButton.Right || !inside)
        {
            CloseTheFlyout();
        }
    }

    /// <summary>Whether the tool in hand is a brush — the one kind with a shape.</summary>
    private bool ABrushIsInHand() => _map.Tool is VillageMap.MapTool.PaintingHomes or VillageMap.MapTool.ErasingHomes
        or VillageMap.MapTool.Harvesting or VillageMap.MapTool.Unmarking or VillageMap.MapTool.Destroying
        or VillageMap.MapTool.Undestroying or VillageMap.MapTool.PaintingGround or VillageMap.MapTool.ErasingGround;

    /// <summary>
    /// Every frame with the floaters: the bar centred at the bottom; the open flyout above its button, touching the bar,
    /// as wide as one line or the window; the tool options to the bar's right. Positions only — nothing is rebuilt.
    /// </summary>
    private void PlaceTheToolBar()
    {
        if (_toolBarPanel is null || Size.X <= 0f)
        {
            return;
        }

        Rect2 bar = ToolBarRect(Size.X, Size.Y);
        _toolBarPanel.OffsetLeft = bar.Position.X;
        _toolBarPanel.OffsetRight = bar.Position.X;
        _toolBarPanel.OffsetTop = -Edge;
        _toolBarPanel.OffsetBottom = -Edge;

        bool shown = _furnitureShown;
        _flyout.Visible = shown && _flyoutOpen;
        if (_flyout.Visible)
        {
            float width = Mathf.Min(FlyoutOnOneLine(), (Size.X - (Edge * 2f)) / _uiScale);
            StyleBox skin = _flyout.GetThemeStylebox("panel");
            float inside = width - skin.GetMargin(Side.Left) - skin.GetMargin(Side.Right);
            if (!Mathf.IsEqualApprox(_stripRow.CustomMinimumSize.X, inside))
            {
                _stripRow.CustomMinimumSize = new Vector2(inside, 0f);
            }

            // ⛔ LAID OUT AT ITS NEW WIDTH BEFORE IT IS PLACED (Joe, D973: *"there seems to be a jump/shift. like it initially
            // opens above and then corrects"*). Left to the next layout pass, the row wrapped at the last flyout's width for one
            // frame — Food's cards stacked three deep and the flyout stood ~500 px high on his Ravenscar, then dropped. Only
            // when the flyout or its width changes, never every frame.
            if (_flyoutLaidOutFor != (_tab, _filter, inside))
            {
                _flyoutLaidOutFor = (_tab, _filter, inside);
                LayOutTheFlyoutRow();
            }

            Rect2 fly = FlyoutRect(Size.X, Size.Y, TheFlyoutsButton());
            _flyout.OffsetLeft = fly.Position.X;
            _flyout.OffsetRight = fly.Position.X;
            _flyout.OffsetTop = fly.Position.Y;
            _flyout.OffsetBottom = fly.Position.Y;
        }

        // ⭐ The windows' menu above its button, as a flyout is (D998).
        _windowsColumn.Visible = shown && _menuOpen;
        if (_windowsColumn.Visible)
        {
            Rect2 menu = MenuRect(Size.X, Size.Y);
            _windowsColumn.OffsetLeft = menu.Position.X;
            _windowsColumn.OffsetRight = menu.Position.X;
            _windowsColumn.OffsetTop = menu.Position.Y;
            _windowsColumn.OffsetBottom = menu.Position.Y;
        }

        _toolOptions.Visible = shown && _map.IsPlacing;
        if (_shapeButton is not null)
        {
            _shapeButton.Visible = ABrushIsInHand();
        }

        PlaceTheInfoCard();
        Rect2 options = ToolOptionsRect(Size.X, Size.Y); // after the card, which it keeps clear of
        _toolOptions.OffsetLeft = options.Position.X;
        _toolOptions.OffsetRight = options.Position.X;
        _toolOptions.OffsetTop = options.End.Y - Size.Y;
        _toolOptions.OffsetBottom = options.End.Y - Size.Y;
    }

    /// <summary>The bar as drawn on a window this size: centred, its foot an edge above the bottom.</summary>
    private Rect2 ToolBarRect(float width, float height)
    {
        Vector2 drawn = _toolBarPanel.GetCombinedMinimumSize() * _uiScale;
        return new Rect2((width - drawn.X) / 2f, height - Edge - drawn.Y, drawn);
    }

    /// <summary>The flyout's width on one line, logical px — its visible buttons and the skin's margins.</summary>
    private float FlyoutOnOneLine()
    {
        float sum = 0f;
        int shown = 0;
        foreach (Node child in _stripRow.GetChildren())
        {
            if (child is Control { Visible: true } item)
            {
                sum += item.GetCombinedMinimumSize().X;
                shown++;
            }
        }

        StyleBox skin = _flyout.GetThemeStylebox("panel");
        return sum + (_stripRow.GetThemeConstant("h_separation") * Mathf.Max(0, shown - 1)) + skin.GetMargin(Side.Left) + skin.GetMargin(Side.Right) + 1f;
    }

    /// <summary>The open flyout as drawn: over its button's centre, kept inside the window, its foot on the bar's top.</summary>
    private Rect2 FlyoutRect(float width, float height, Button? over)
    {
        Vector2 drawn = _flyout.GetCombinedMinimumSize() * _uiScale;
        return AboveTheBar(width, height, drawn, over);
    }

    /// <summary>The windows' menu as drawn: over Menu's centre, kept inside the window, its foot on the bar's top (D998).</summary>
    private Rect2 MenuRect(float width, float height) =>
        AboveTheBar(width, height, _windowsColumn.GetCombinedMinimumSize() * _uiScale, _menuButton);

    /// <summary>
    /// A flyout this size over its button's centre, kept inside the window, its foot on the bar's top. Since D998 no column
    /// stands in the bottom-left corner to keep clear of (D879's rule went with it).
    /// </summary>
    private Rect2 AboveTheBar(float width, float height, Vector2 drawn, Button? over)
    {
        Rect2 bar = ToolBarRect(width, height);
        float centre = over is null ? width / 2f : bar.Position.X + ((over.GetGlobalRect().GetCenter().X - _toolBarPanel.GetGlobalRect().Position.X));
        float x = Mathf.Clamp(centre - (drawn.X / 2f), Edge, Mathf.Max(Edge, width - Edge - drawn.X));
        return new Rect2(x, bar.Position.Y - drawn.Y, drawn);
    }

    /// <summary>
    /// The tool options as drawn: to the bar's right, on the same foot. ⭐ Where the bar leaves no room there (at the largest text they
    /// ran off the screen's edge, A633), on the bar's top at its right end, above whatever is open there already.
    /// </summary>
    private Rect2 ToolOptionsRect(float width, float height)
    {
        Rect2 bar = ToolBarRect(width, height);
        Vector2 drawn = _toolOptions.GetCombinedMinimumSize() * _uiScale;
        if (bar.End.X + Edge + drawn.X <= width)
        {
            return new Rect2(bar.End.X + Edge, height - Edge - drawn.Y, drawn);
        }

        var at = new Rect2(bar.End.X - drawn.X, bar.Position.Y - drawn.Y, drawn);
        var open = new List<Rect2>();
        if (_flyoutOpen)
        {
            open.Add(FlyoutRect(width, height, TheFlyoutsButton()));
        }

        if (_menuOpen)
        {
            open.Add(MenuRect(width, height));
        }

        if (_infoCard is { Visible: true })
        {
            open.Add(InfoCardRect(width, height));
        }

        // From the lowest up, so one step over a low box never lands on a taller one already passed.
        foreach (Rect2 box in open.OrderByDescending(b => b.Position.Y))
        {
            if (at.Grow(-0.5f).Intersects(box))
            {
                at.Position = new Vector2(at.Position.X, box.Position.Y - drawn.Y);
            }
        }

        return at;
    }

    // ---------------------------------------------------------------
    //  The probe
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ <c>categories:</c>, <c>flyouts:</c> and <c>bar height:</c> (<c>hud.md §8</c>, step 6). At the founding Knowledge
    /// and Other are hidden and Works, Food and Civic shown (A210; Civic since the well joined it, A376). Then, with every category
    /// posed earned: every category's flyout and both tools' open above their buttons, inside the window, their foot on the
    /// bar's top, one at a time; and the bar stands <see cref="ToolBarHeight"/> tall in every state — closed, each flyout
    /// open, a tool in hand — the number, not only the spread (the old line asserted 183 nowhere).
    /// </summary>
    private void ProbeTheControlBar()
    {
        var hidden = _categoryButtons.Where(c => !c.Button.Visible).Select(c => c.Category.ToString()).ToList();
        var shown = _categoryButtons.Where(c => c.Button.Visible).Select(c => c.Category.ToString()).ToList();
        // ⭐ Civic shown at the founding since the well joined it (A376): the well is buildable from the first day.
        bool rightAtTheFounding = hidden.Contains("Knowledge") && hidden.Contains("Other")
            && shown.Contains("Works") && shown.Contains("Food") && shown.Contains("Civic")
            && CategoryOf(BuildingKind.Well, known: true) == BuildCategory.Civic
            && CategoryOf(BuildingKind.GravelRoad, known: true) == BuildCategory.Works
            && CategoryOf(BuildingKind.CobbledRoad, known: true) == BuildCategory.Works
            // ⭐ D1296 (Joe, finding 20): the sawpit and the mason's yard with the workshops, the tailor's shop where he put it (D665).
            && CategoryOf(BuildingKind.Sawpit, known: true) == BuildCategory.Works
            && CategoryOf(BuildingKind.MasonsYard, known: true) == BuildCategory.Works
            && CategoryOf(BuildingKind.TailorShop, known: true) == BuildCategory.Resources
            // ⭐ D1302 (Joe: *"move it"*): the clay pit, a source with no input, under Resources by the same rule; the kiln stays in Works.
            && CategoryOf(BuildingKind.ClayPit, known: true) == BuildCategory.Resources
            && CategoryOf(BuildingKind.Kiln, known: true) == BuildCategory.Works
            && FirstBuildingIn(BuildCategory.Works) == BuildingKind.BuilderHut
            && FirstBuildingIn(BuildCategory.Homes) == BuildingKind.Home && FirstBuildingIn(BuildCategory.Civic) == BuildingKind.TownHall;
        string pictures = $"Homes wears the {FirstBuildingIn(BuildCategory.Homes)}'s picture, Civic the {FirstBuildingIn(BuildCategory.Civic)}'s";
        GD.Print(rightAtTheFounding
            ? $"[widths] categories: ✅ hidden at the founding: {string.Join(", ", hidden)}; shown: {string.Join(", ", shown)}; the well in Civic, the roads, the sawpit, the mason's yard and the kiln in Works, the tailor's shop and the clay pit in Resources; {pictures}"
            : $"[widths] categories: ⛔ hidden at the founding: {string.Join(", ", hidden)}; shown: {string.Join(", ", shown)}; the well in {CategoryOf(BuildingKind.Well, known: true)}, the roads in {CategoryOf(BuildingKind.GravelRoad, known: true)} and {CategoryOf(BuildingKind.CobbledRoad, known: true)}, the sawpit in {CategoryOf(BuildingKind.Sawpit, known: true)}, the mason's yard in {CategoryOf(BuildingKind.MasonsYard, known: true)}, the tailor's shop in {CategoryOf(BuildingKind.TailorShop, known: true)}, the clay pit in {CategoryOf(BuildingKind.ClayPit, known: true)}, the kiln in {CategoryOf(BuildingKind.Kiln, known: true)}, Works wears the {FirstBuildingIn(BuildCategory.Works)}'s; {pictures} — Knowledge and Other should be hidden, Works, Food and Civic shown (the well in Civic, the roads in Works, D1098; the sawpit and the mason's yard in Works and the tailor's shop in Resources, D1296; the clay pit in Resources and the kiln in Works, D1302), Works the builder's hut's picture, Homes the cabin's picture and Civic the hall's");

        using PosedEarned posed = PoseEveryCategoryEarned();
        var faults = new List<string>();
        var heights = new List<string>();
        void Height(string where)
        {
            float tall = _toolBarPanel.GetCombinedMinimumSize().Y;
            heights.Add($"{where} {tall:F0}");
            if (!Mathf.IsEqualApprox(tall, ToolBarHeight))
            {
                faults.Add($"{where}: the bar stands {tall:F0}, not {ToolBarHeight:F0}");
            }
        }

        Height("closed");
        var opened = new List<string>();
        var targets = _categoryButtons.Select(c => (BuildTab.Build, (BuildCategory?)c.Category, c.Button)).ToList();
        targets.Add((BuildTab.Removal, null, _removeButton));
        targets.Add((BuildTab.Harvest, null, _harvestButton));
        foreach ((BuildTab tab, BuildCategory? category, Button button) in targets)
        {
            // ⭐ The first frame, as the game draws it (D973): placed by the bar's own pass, then compared with the row laid out
            // by hand — a flyout drawn at the last one's wrap for a frame jumps, and this is the frame Joe saw.
            ToggleTheFlyout(tab, category);
            PlaceTheToolBar();
            Rect2 firstFrame = FlyoutRect(Size.X, Size.Y, button);
            LayOutTheFlyoutRow();
            Rect2 fly = FlyoutRect(Size.X, Size.Y, button);
            Rect2 bar = ToolBarRect(Size.X, Size.Y);
            string name = category?.ToString() ?? tab.ToString();
            if (!firstFrame.IsEqualApprox(fly))
            {
                faults.Add($"{name}'s flyout opens at {firstFrame} and then jumps to {fly}");
            }
            int items = _stripRow.GetChildren().OfType<Control>().Count(c => c.Visible);
            // Other is posed shown with nothing in it (no modded building here): its count is not asked.
            if (!_flyoutOpen || !button.ButtonPressed || (items == 0 && category != BuildCategory.Other))
            {
                faults.Add($"{name}: opened {_flyoutOpen}, its button held {button.ButtonPressed}, {items} items");
            }

            if (fly.Position.X < Edge - 0.5f || fly.End.X > Size.X - Edge + 0.5f || fly.Position.Y < 0f
                || !Mathf.IsEqualApprox(fly.End.Y, bar.Position.Y))
            {
                faults.Add($"{name}'s flyout at {fly} leaves the window or does not stand on the bar at {bar.Position.Y:F0}");
            }

            Height($"{name} open");
            opened.Add($"{name} {items}");
            ToggleTheFlyout(tab, category);
            if (_flyoutOpen)
            {
                faults.Add($"{name}: pressed again it stayed open");
            }
        }

        // A pick closes it (§8.2): the first building of Works, pressed as a click does.
        ToggleTheFlyout(BuildTab.Build, BuildCategory.Works);
        Button? pick = _strip.Find(e => e.Category == BuildCategory.Works && e.Kind is not null && e.Button.Visible).Button;
        pick?.EmitSignal(BaseButton.SignalName.Pressed);
        bool pickCloses = pick is not null && !_flyoutOpen;
        _map.PutTheToolDown();

        // A click on the map closes it, and so does a right-click anywhere (§8.2) — not consumed, so the map still has it.
        ToggleTheFlyout(BuildTab.Build, BuildCategory.Food);
        _Input(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = new Vector2(Size.X / 2f, Size.Y / 3f) });
        bool mapCloses = !_flyoutOpen;
        ToggleTheFlyout(BuildTab.Build, BuildCategory.Food);
        Vector2 onTheFlyout = _toolBarPanel.GetGlobalRect().GetCenter();
        _Input(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = onTheFlyout });
        bool barKeeps = _flyoutOpen;
        _Input(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true, Position = onTheFlyout });
        bool rightCloses = !_flyoutOpen;
        if (!pickCloses || !mapCloses || !barKeeps || !rightCloses)
        {
            faults.Add($"a pick closed it {pickCloses}; a map click {mapCloses}; a click on the bar kept it {barKeeps}; a right-click closed it {rightCloses}");
        }

        // Settings holds the keys with no button, one a line (§8.4).
        if (_keysList is null || _keysList.GetChildCount() != KeysWithNoButton.Length || !_settingsPanel.IsAncestorOf(_keysList))
        {
            faults.Add("Settings has no Keys list of the keys with no button");
        }

        // Esc closes an open flyout before anything else (§8.2).
        ToggleTheFlyout(BuildTab.Build, BuildCategory.Works);
        _UnhandledKeyInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });
        if (_flyoutOpen || ThePauseIsUp)
        {
            faults.Add($"Esc left the flyout open {_flyoutOpen} or opened the pause {ThePauseIsUp}");
            if (ThePauseIsUp)
            {
                CloseThePause(resume: false);
            }
        }

        // A tool in hand: the bar's height holds, its options stand beside it with Esc, the shape only for a brush.
        _map.BeginHarvesting(HarvestBrush.Trees, 1);
        PlaceTheToolBar();
        Height("a brush in hand");
        bool brushOptions = _toolOptions.Visible && _shapeButton is { Visible: true } && _escButton.Visible;
        _map.PutTheToolDown();
        _map.BeginMoving();
        PlaceTheToolBar();
        bool moveOptions = _toolOptions.Visible && _shapeButton is { Visible: false };
        _map.PutTheToolDown();
        PlaceTheToolBar();
        if (!brushOptions || !moveOptions || _toolOptions.Visible)
        {
            faults.Add($"the tool options: with a brush {brushOptions}, with Move (no shape) {moveOptions}, put down hidden {!_toolOptions.Visible}");
        }

        foreach (string gone in new[] { "BUILD", "REMOVAL", "HARVEST", "Cancel", "Show:" })
        {
            if (_toolBarPanel.FindChildren("*", owned: false).Any(n => n is Button b && b.Text == gone || n is Label l && l.Text == gone))
            {
                faults.Add($"the bar still holds {gone}");
            }
        }

        GD.Print($"[widths] bar height, every state: {string.Join(", ", heights)}");
        GD.Print(faults.Count == 0
            ? $"[widths] flyouts: ✅ {opened.Count} flyouts ({string.Join(", ", opened)}) open one at a time above their buttons, inside the window, on the bar; pressed again, a pick, a map click, a right-click or Esc, closed (a click on the bar keeps it); Settings lists the keys; a brush shows its shape and Esc beside the bar, Move only Esc; no tab, Cancel or Show: left"
            : $"[widths] flyouts: ⛔ {string.Join("; ", faults)}");
        GD.Print(heights.All(h => h.EndsWith($" {ToolBarHeight:F0}", StringComparison.Ordinal))
            ? $"[widths] bar height: ✅ {ToolBarHeight:F0} everywhere"
            : $"[widths] bar height: ⛔ {string.Join(", ", heights)} — want {ToolBarHeight:F0}");
    }

    /// <summary>Every category earned for a while — the latched flags the bar reads, and Other's button shown — then put back.</summary>
    private PosedEarned PoseEveryCategoryEarned() => new(this);

    private sealed class PosedEarned : IDisposable
    {
        private readonly Main _main;
        private readonly bool[] _was;
        private readonly bool _otherWas;
        private readonly string[] _seenWas;
        private readonly string[] _shownWas;

        public PosedEarned(Main main)
        {
            _main = main;

            // ⚠️ The seen set too (D880): opening every flyout here marks every category seen, and the `new:` line after
            // read Knowledge as already looked at — the pose has to put back everything it touches (D876's trap).
            _seenWas = main._seen.ToArray();
            _shownWas = main._shown.ToArray();
            _was = new[] { main._literacy, main._foundersGone, main._quarryKnown, main._mineKnown, main._smithyKnown, main._millKnown,
                main._bakeryKnown, main._tailorKnown, main._workshopKnown, main._schoolKnown, main._breweryKnown, main._tavernKnown,
                main._marketStallKnown, main._bridgeKnown, main._stoneBridgeKnown, main._hallTradeKnown, main._cemeteryKnown,
                main._herbalistsHutKnown, main._infirmaryKnown, main._gravelRoadKnown, main._cobbledRoadKnown, main._barnKnown,
                main._creameryKnown, main._smokehouseKnown, main._sawpitKnown, main._masonsYardKnown, main._clayPitKnown, main._kilnKnown };
            Set(main, Enumerable.Repeat(true, _was.Length).ToArray());
            main.RefreshTheStrip();
            Button other = main._categoryButtons.Find(c => c.Category == BuildCategory.Other).Button;
            _otherWas = other.Visible;
            other.Visible = true;
        }

        private static void Set(Main m, bool[] v) =>
            (m._literacy, m._foundersGone, m._quarryKnown, m._mineKnown, m._smithyKnown, m._millKnown, m._bakeryKnown, m._tailorKnown,
                m._workshopKnown, m._schoolKnown, m._breweryKnown, m._tavernKnown, m._marketStallKnown, m._bridgeKnown,
                m._stoneBridgeKnown, m._hallTradeKnown, m._cemeteryKnown, m._herbalistsHutKnown, m._infirmaryKnown, m._gravelRoadKnown,
                m._cobbledRoadKnown, m._barnKnown, m._creameryKnown, m._smokehouseKnown, m._sawpitKnown, m._masonsYardKnown, m._clayPitKnown,
                m._kilnKnown) =
            (v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12], v[13], v[14], v[15], v[16], v[17], v[18],
                v[19], v[20], v[21], v[22], v[23], v[24], v[25], v[26], v[27]);

        public void Dispose()
        {
            Set(_main, _was);
            _main._seen.Clear();
            _main._seen.UnionWith(_seenWas);
            _main._shown.Clear();
            _main._shown.UnionWith(_shownWas);
            _main._flyoutOpen = false;
            _main.RefreshTheStrip();
            _main._categoryButtons.Find(c => c.Category == BuildCategory.Other).Button.Visible = _otherWas;
        }
    }

    /// <summary>
    /// ⭐ <c>hud overlap:</c> (<c>hud.md §9.3, §14</c> step 6; A215) — no two floaters meet: the strip, the dev bar, the
    /// valley, the log, Professions, the tool bar, each open flyout, the windows' menu (a flyout since D998) and the tool options; a flyout
    /// touching its own bar is the one meeting allowed. Posed with every category earned, at 1,280 × 800 and 1,422 × 800 —
    /// each floater placed by its own rule for that window (anchored right, centred, under the strip …), from its drawn size.
    /// </summary>
    private string NoTwoFloatersMeet()
    {
        using PosedEarned posed = PoseEveryCategoryEarned();
        bool optionsWere = _toolOptions.Visible;
        var faults = new List<string>();
        var widths = new List<string>();
        int infoCards = 0;
        float flyTallest = 0f;
        float infoTallest = 0f;
        foreach ((float w, float h) in new[] { (1280f, 800f), (1422f, 800f) })
        {
            var rects = TheFloatersAt(w, h);
            Rect2 bar = rects.Find(r => r.Name == "the tool bar").Rect;
            var targets = _categoryButtons.Where(c => c.Button.Visible).Select(c => (BuildTab.Build, (BuildCategory?)c.Category, c.Button)).ToList();
            targets.Add((BuildTab.Removal, null, _removeButton));
            targets.Add((BuildTab.Harvest, null, _harvestButton));
            foreach ((BuildTab tab, BuildCategory? category, Button button) in targets)
            {
                ToggleTheFlyout(tab, category);
                PlaceTheToolBar();
                LayOutTheFlyoutRow();
                Rect2 fly = FlyoutRect(w, h, button);
                flyTallest = Mathf.Max(flyTallest, fly.Size.Y / _uiScale);
                foreach ((string name, Rect2 rect) in rects)
                {
                    if (name != "the tool bar" && Meet(fly, rect))
                    {
                        faults.Add($"at {w:F0}: {category?.ToString() ?? tab.ToString()}'s flyout meets {name}");
                    }
                }

                // ⭐ And the info card open beside it (`build-cards.md §5`, D971) — every card's, since each is its own height.
                foreach (BuildCardButton card in CardsShownInTheFlyout())
                {
                    _cardHovered = card.Kind;
                    PlaceTheInfoCard();
                    Rect2 info = InfoCardRect(w, h);
                    infoTallest = Mathf.Max(infoTallest, info.Size.Y / _uiScale);
                    infoCards++;
                    if (Meet(info, fly) || info.Position.X < Edge - 0.5f || info.End.X > w - Edge + 0.5f || info.Position.Y < 0f)
                    {
                        faults.Add($"at {w:F0}: {card.Text}'s info card {info} meets its flyout {fly} or leaves the window");
                    }

                    foreach ((string name, Rect2 rect) in rects)
                    {
                        if (name != "the tool bar" && Meet(info, rect))
                        {
                            faults.Add($"at {w:F0}: {card.Text}'s info card meets {name}");
                        }
                    }
                }

                _cardHovered = null;
                ToggleTheFlyout(tab, category);
            }

            for (int i = 0; i < rects.Count; i++)
            {
                for (int j = i + 1; j < rects.Count; j++)
                {
                    if (Meet(rects[i].Rect, rects[j].Rect))
                    {
                        faults.Add($"at {w:F0}: {rects[i].Name} {rects[i].Rect} meets {rects[j].Name} {rects[j].Rect}");
                    }
                }
            }

            // ⭐ The windows' menu, a flyout above Menu since D998 — clear of all but its bar, as every flyout is.
            ToggleTheMenu();
            PlaceTheToolBar();
            Rect2 menu = MenuRect(w, h);
            foreach ((string name, Rect2 rect) in rects)
            {
                if (name != "the tool bar" && Meet(menu, rect))
                {
                    faults.Add($"at {w:F0}: the windows' menu {menu} meets {name} {rect}");
                }
            }

            CloseTheFlyout();
            widths.Add($"{w:F0}: the bar {bar.Position.X:F0}–{bar.End.X:F0}, the menu {menu.Position.X:F0}–{menu.End.X:F0} over it");
        }

        _toolOptions.Visible = optionsWere;
        PlaceTheInfoCard();
        if (infoCards == 0)
        {
            faults.Add("no info card was posed beside a flyout");
        }

        return faults.Count == 0
            ? $"[widths] hud overlap: ✅ every category earned, no two floaters meet at 1,280 × 800 or 1,422 × 800 ({string.Join("; ", widths)}); every flyout clear of all but its bar (the tallest {flyTallest:F0} logical), and every card's info card ({infoCards} posed, the tallest {infoTallest:F0}) clear of all but the bar"
            : $"[widths] hud overlap: ⛔ {string.Join("; ", faults.Distinct())}";

        static bool Meet(Rect2 a, Rect2 b) => a.Size.X > 0f && b.Size.X > 0f && a.Grow(-0.5f).Intersects(b.Grow(-0.5f));
    }

    /// <summary>Each floater on screen at the founding (and the tool options, posed), placed by its own rule for a window this size.</summary>
    private List<(string Name, Rect2 Rect)> TheFloatersAt(float w, float h)
    {
        var rects = new List<(string, Rect2)>();
        float s = _uiScale;
        float stripLines = StripLinesAt(Mathf.Min(StripOnOneLine(), StripRoom(w)));
        float stripTall = stripLines > 1 ? StripTwoLinesTall() : _topBar.GetCombinedMinimumSize().Y * s;
        rects.Add(("the strip", new Rect2(Edge, Edge, Mathf.Min(StripOnOneLine(), StripRoom(w)) * s, stripTall)));
        if (_devBar is not null)
        {
            Vector2 dev = _devBar.GetCombinedMinimumSize() * s;
            rects.Add(("the dev bar", new Rect2(RightColumnBegins(w) - Edge - dev.X, TopOfTheLeftColumn(), dev)));
        }

        // The right column stacks from the top, the left from under the strip (`ArrangeDefaults`' own rule).
        float rightY = Edge;
        foreach ((PanelContainer panel, string name) in new[] { (_villageLogPanel, "the log") })
        {
            Vector2 size = panel.GetCombinedMinimumSize() * s;
            rects.Add((name, new Rect2(w - Edge - size.X, rightY, size)));
            rightY += size.Y + Edge;
        }

        Vector2 professions = _professionsPanel.GetCombinedMinimumSize() * s;
        rects.Add(("Professions", new Rect2(Edge, TopOfTheLeftColumn(), professions)));
        rects.Add(("the tool bar", ToolBarRect(w, h)));
        _toolOptions.Visible = true;
        rects.Add(("the tool options", ToolOptionsRect(w, h)));
        return rects;
    }
}
