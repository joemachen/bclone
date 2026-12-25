using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ <b>No window is ever taller than the game's window</b> (D1262, Joe: <i>"same fix needs to happen for the granary window.
/// all windows should never be taller than the game's window."</i>) — one mechanism for every window and card.
/// </summary>
/// <remarks>
/// <para>
/// A window here is a panel round a column whose first child is its head — the grip, the title, ✕. Everything below the head
/// goes into one <see cref="ScrollContainer"/>, as tall as what it holds up to the room the game's window gives it, then it
/// scrolls; the head stays put. <see cref="FitBelowTheHead"/> is called once where a window is built — <c>Dress</c> for every
/// titled floater, <c>BuildCard</c> for every card, and each window of its own — so a new window gets it by being built the
/// way every window is.
/// </para>
/// <para>
/// ⛔ <b>Not per frame</b> (CLAUDE.md): a window is fitted when what is below its head changes its height (Godot's own
/// <c>MinimumSizeChanged</c>), and every window when the game's window is resized or the dial turned (<see cref="FitEveryWindow"/>).
/// </para>
/// <para>
/// ⚠️ Stores and Lore fit themselves, to the same room (D1260, `lore-panel.md §3.5`), and are left out of the fitting: a
/// second scroll round theirs would hand their sums a stale height. The probe's <c>stores:</c> and <c>tech tree:</c> lines
/// hold them; <c>windows fit:</c> holds the rest.
/// </para>
/// <para>
/// ⭐ <b>And no window covers the build bar</b> (A633, Joe, asked <i>"Fix the windows that run off screen or cover the build bar in the
/// same job?"</i>: <i>"Yes, fix those too"</i>). The room is the screen above the bar, for every window and not only the cards (D1288);
/// a list a window already scrolls gives up its height first (<see cref="LetTheListGive"/>), so there is one bar to pull and not two;
/// and where a window stands is one rule, <see cref="WhereItStands"/>, asked as it opens (<see cref="OpenAt"/>) and every frame
/// (<see cref="KeepWindowsOnScreen"/>). Stores and Lore are kept by it too. The probe's <c>windows stand:</c> holds all of it.
/// </para>
/// <para>
/// ⭐ <b>Nor the boards at the top, where there is room under them</b> (A636, Joe: <i>"Keep tall windows off the top boards"</i>): the food and the
/// speeds stay in sight and under the pointer. How high a window may stand is one rule too, <see cref="TheTopFor"/>, and a tall window is
/// shorter by it and scrolls sooner.
/// </para>
/// </remarks>
public partial class Main
{
    /// <summary>One window fitted: its panel, the scroll below its head, what the scroll holds, and whether it is drawn at the dial.</summary>
    private sealed class WindowFit
    {
        public required string Name { get; init; }

        public required Control Panel { get; init; }

        public required ScrollContainer Scroll { get; init; }

        public required VBoxContainer Below { get; init; }

        /// <summary>Drawn at the UI dial's scale (the floaters and the cards), or at full size (the windows of their own).</summary>
        public required bool Dialed { get; init; }

        /// <summary>The lists below the head that scroll by themselves: they give up their height before the window scrolls (A633).</summary>
        public List<GivingList> Lists { get; } = new();
    }

    /// <summary>A list with a scroll of its own inside a window: how tall it asks to stand, and what it is given.</summary>
    private sealed class GivingList
    {
        public required WindowFit In { get; init; }

        public required Control List { get; init; }

        /// <summary>The height it stands at while its window has the room, logical px.</summary>
        public float Asks { get; set; }

        /// <summary>A height cut to whole rows (the trading post's lists, D1091), or none.</summary>
        public Func<float, float>? Whole { get; init; }
    }

    /// <summary>Every window fitted, the cards among them while they are open.</summary>
    private readonly List<WindowFit> _fits = new();

    /// <summary>Every list that gives, by the list.</summary>
    private readonly Dictionary<Control, GivingList> _givingLists = new();

    /// <summary>The windows drawn at full size, not at the dial's — the Chronicle, the records, a person's page, the post, the visitors', the alerts.</summary>
    private readonly HashSet<Control> _atFullSize = new();

    /// <summary>
    /// The windows the player has dragged since they were last opened: they stay where they are put, over the bar too, as a card does
    /// (D1312 — Joe: <i>"the cart window is locked from being dragged below the bottom red line"</i>). Closed, a window is forgotten here.
    /// </summary>
    private readonly HashSet<PanelContainer> _placedByHand = new();

    /// <summary>What a window has over it, screen px: where it stands across the screen, how tall it would be, and the top it was given (A636).</summary>
    private sealed class Overhead
    {
        public float Left { get; set; }

        public float Right { get; set; }

        /// <summary>How tall it is drawn with all the room it asks, as last fitted; nothing for a box that is not fitted.</summary>
        public float Wants { get; set; }

        /// <summary>The tallest any of its tabs may stand (<see cref="OpenAt"/>), so changing tab does not move it.</summary>
        public float Tallest { get; set; }

        /// <summary>The least it can be drawn in, for a window that does not scroll (Lore); nothing for the rest.</summary>
        public float Least { get; set; }

        /// <summary>The highest it may stand, by <see cref="TheTopFor"/>.</summary>
        public float Top { get; set; } = Edge;
    }

    /// <summary>What each window has over it, by its panel; a card's goes with the card.</summary>
    private readonly Dictionary<Control, Overhead> _overheads = new();

    /// <summary>The gap between the top boards and a window under them, screen px.</summary>
    private const float UnderTheBoards = 6f;

    /// <summary>
    /// ⭐ The room under the top boards that is <b>too small</b> to keep a window to, as a share of the screen's height (A636): a window that
    /// wants more than the room, where the room is less than half the screen, goes over the people's board, or over them all.
    /// </summary>
    private const float LeastUnderTheBoards = 0.5f;

    /// <summary>The least a window's scroll is given, however small the game's window — a row or two, never nothing.</summary>
    private const float FitFloor = 80f;

    /// <summary>The least a window's own list gives down to, logical px — four rows or so; past that the window scrolls.</summary>
    private const float GivesDownTo = 120f;

    /// <summary>
    /// Put everything in <paramref name="column"/> after its head into a scroll that keeps <paramref name="panel"/> no taller
    /// than the game's window, and keep it so.
    /// </summary>
    private WindowFit FitBelowTheHead(Control panel, VBoxContainer column, string name, bool dialed)
    {
        var below = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        below.AddThemeConstantOverride("separation", column.GetThemeConstant("separation"));
        foreach (Node child in column.GetChildren().Skip(1).ToList())
        {
            column.RemoveChild(child);
            below.AddChild(child);
        }

        // Not scrolling until it must: a window that fits is as it was (see `FitTheWindow`).
        var scroll = new ScrollContainer
        {
            Name = "FitsTheWindow",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        scroll.AddChild(below);
        column.AddChild(scroll);

        var fit = new WindowFit { Name = name, Panel = panel, Scroll = scroll, Below = below, Dialed = dialed };
        _fits.Add(fit);
        below.MinimumSizeChanged += () => FitTheWindow(fit, null, null);
        panel.TreeExiting += () =>
        {
            _fits.Remove(fit);
            _overheads.Remove(panel);
        };
        panel.VisibilityChanged += () =>
        {
            // As it is opened: the bar has its height by then, which it may not have had when the window was built (D1260's for Stores).
            if (panel.Visible)
            {
                FitTheWindow(fit, null, null);
            }
        };
        if (!dialed)
        {
            _atFullSize.Add(panel);
        }

        FitTheWindow(fit, null, null);
        return fit;
    }

    /// <summary>
    /// The scroll as tall as what it holds, up to the game's window less the two edges and the window's own head and frame, in
    /// the panel's units, and under the top boards it stands beneath (A636). <paramref name="screen"/> and <paramref name="dial"/> are the
    /// probe's, for a screen the boards are not laid out on, so they are not asked there; the game's own by default.
    /// </summary>
    /// <returns>The room the scroll was given.</returns>
    private float FitTheWindow(WindowFit fit, Vector2? screen, float? dial)
    {
        float scale = fit.Dialed ? dial ?? _uiScale : 1f;
        float high = (screen ?? Size).Y;
        if (high <= 0f)
        {
            return 0f;
        }

        foreach (GivingList list in fit.Lists)
        {
            StandTheList(list, list.Asks);
        }

        // The head and the frame: the panel's height less the scroll's, measured with the scroll not scrolling.
        fit.Scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Disabled;
        fit.Scroll.CustomMinimumSize = Vector2.Zero;
        float whole = fit.Panel.GetCombinedMinimumSize().Y, chrome = whole - fit.Scroll.GetCombinedMinimumSize().Y;
        float top = screen is null ? TheTopOf(fit.Panel, whole * scale) : Edge;

        // ⛔ WHOLE PIXELS, DOWN (A633): Godot rounds a least height up, so a scroll given 577.3 stood 578 — a pixel over the bar at 150 %,
        // and a list that had given all it was asked for still left its window a second bar, a pixel long.
        float room = Mathf.Max(FitFloor, Mathf.Floor((RoomAboveTheBar(high, dial ?? _uiScale) + Edge - top) / scale) - chrome);

        // ⭐ ITS OWN LISTS FIRST (A633): the Chronicle's page, the roster, the queue. What is over the room comes off the list that scrolls
        // already, down to a few rows; two that stand side by side each give it, and of two one over the other the first does.
        foreach (GivingList list in fit.Lists)
        {
            float over = fit.Below.GetCombinedMinimumSize().Y - room;
            if (over <= 0.5f)
            {
                break;
            }

            if (ShownIn(list.List, fit.Below))
            {
                float given = Mathf.Max(Mathf.Min(list.Asks, GivesDownTo), list.Asks - over);
                StandTheList(list, list.Whole?.Invoke(given) ?? given);
            }
        }

        // ⛔ DISABLED WHILE IT FITS, THE BAR SHOWN WHILE IT DOES NOT — NEVER AUTO (D1262). An Auto scroll asks its own laid-out
        // size whether to count the bar, and before a layout pass that size is stale: the first run's probe found a panel 4px
        // wider than it was given, a card that would not shrink and three folded windows that kept their height. Disabled, the
        // scroll is exactly what it holds, the same frame; past the room it is the room, with the bar.
        if (fit.Below.GetCombinedMinimumSize().Y > room + 0.5f)
        {
            fit.Scroll.VerticalScrollMode = ScrollContainer.ScrollMode.ShowAlways;
            fit.Scroll.CustomMinimumSize = new Vector2(0f, room);
        }

        return room;
    }

    /// <summary>
    /// What a window has to stand in on a screen this high, screen px: from an edge below the top to the build bar's top, the bar drawn at
    /// this dial with its own edge under it. The whole screen less two edges before there is a bar.
    /// </summary>
    private float RoomAboveTheBar(float high, float dial) =>
        high - (2f * Edge) - (_toolBarPanel is null ? 0f : _toolBarPanel.GetCombinedMinimumSize().Y * dial);

    /// <summary>
    /// ⭐ How high a window may stand that reaches from <paramref name="left"/> to <paramref name="right"/> and would be
    /// <paramref name="wants"/> tall, screen px (A636 — Joe: <i>"Keep tall windows off the top boards"</i>): under every top board it stands
    /// beneath, an edge below the top where there is none. Where the room left above the build bar is less than it wants <b>and</b> less than
    /// <see cref="LeastUnderTheBoards"/> of the screen, it may cover the people's board — never first the goods or the speeds — and where that is
    /// too small as well, all of them, as before A636. A window that cannot be drawn shorter than <paramref name="least"/> asks that much.
    /// </summary>
    /// <remarks>The boards are read where they are drawn: five rectangles, a shown window, a frame. Nothing is worked out again unless the answer is another.</remarks>
    private float TheTopFor(float left, float right, float wants, float least = 0f)
    {
        if (_oakBoards is not { } boards || !_topBar.IsVisibleInTree())
        {
            return Edge;
        }

        float kept = 0f;
        foreach (Control board in new Control[] { boards.Sign, boards.Dial, boards.Speeds, boards.Goods })
        {
            kept = Mathf.Max(kept, FootOver(board));
        }

        float enough = Mathf.Max(least, Mathf.Min(wants, LeastUnderTheBoards * Size.Y));
        foreach (float foot in new[] { Mathf.Max(kept, FootOver(boards.People)), kept })
        {
            float top = foot > 0f ? Mathf.Ceil(foot) + UnderTheBoards : Edge;
            if (RoomAboveTheBar(Size.Y, _uiScale) + Edge - top >= enough - 0.5f)
            {
                return top;
            }
        }

        return Edge;

        float FootOver(Control board)
        {
            Rect2 at = board.GetGlobalRect();
            return left < at.End.X - 0.5f && right > at.Position.X + 0.5f ? at.End.Y : 0f;
        }
    }

    /// <summary>What a window has over it, begun when first asked.</summary>
    private Overhead OverheadOf(Control panel)
    {
        if (!_overheads.TryGetValue(panel, out Overhead? over))
        {
            _overheads[panel] = over = new Overhead();
        }

        return over;
    }

    /// <summary>A window's top, found again for <paramref name="wants"/> px of it where it last stood across the screen.</summary>
    private float TheTopOf(Control panel, float wants)
    {
        Overhead over = OverheadOf(panel);
        over.Wants = wants;
        return over.Top = TheTopFor(over.Left, over.Right, Mathf.Max(wants, over.Tallest), over.Least);
    }

    /// <summary>What a window has to stand in under its top, screen px.</summary>
    private float RoomUnderItsTop(Control panel) => RoomAboveTheBar(Size.Y, _uiScale) + Edge - OverheadOf(panel).Top;

    /// <summary>
    /// A window reaches from here to here across the screen: its top is found, and the window fitted again <b>only when that is another</b>.
    /// Asked as it opens and every frame, for the boards grow a row as the village does; never of a window the player has dragged.
    /// </summary>
    private float StandUnder(PanelContainer panel, float left, float right, float drawnTall)
    {
        Overhead over = OverheadOf(panel);
        (over.Left, over.Right) = (left, right);
        float top = TheTopFor(left, right, Mathf.Max(over.Wants > 0f ? over.Wants : drawnTall, over.Tallest), over.Least);
        if (Mathf.IsEqualApprox(top, over.Top))
        {
            return top;
        }

        over.Top = top;
        if (panel == _stockLimitsPanel)
        {
            FitTheStoresScroll();
        }
        else if (panel == _treePanel)
        {
            AskTheTreeToFit(comeOnScreen: false);
        }
        else if (_fits.Find(f => f.Panel == panel) is WindowFit fit)
        {
            FitTheWindow(fit, null, null);
        }

        return over.Top;
    }

    /// <summary>The scale a window is drawn at: the dial's, or full size for the windows of their own.</summary>
    private float DrawnAt(Control panel) => _atFullSize.Contains(panel) ? 1f : _uiScale;

    /// <summary>A list's height written, only when it is another — its width is its owner's.</summary>
    private static void StandTheList(GivingList list, float tall)
    {
        if (!Mathf.IsEqualApprox(list.List.CustomMinimumSize.Y, tall))
        {
            list.List.CustomMinimumSize = new Vector2(list.List.CustomMinimumSize.X, tall);
        }
    }

    /// <summary>Whether <paramref name="list"/> is on the page its window shows — asked of the page, for a window not yet opened.</summary>
    private static bool ShownIn(Control list, Control below)
    {
        for (Node? node = list; node is not null && node != below; node = node.GetParent())
        {
            if (node is Control { Visible: false })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// A list with a scroll of its own, inside a fitted window: it asks for the height it has now, and gives it up when the window has
    /// less room (<see cref="FitTheWindow"/>). Called once, where the list is built; <see cref="AskFor"/> changes what it asks.
    /// </summary>
    private void LetTheListGive(Control panel, Control list, Func<float, float>? whole = null)
    {
        if (_fits.Find(f => f.Panel == panel) is WindowFit fit)
        {
            var gives = new GivingList { In = fit, List = list, Asks = list.CustomMinimumSize.Y, Whole = whole };
            fit.Lists.Add(gives);
            _givingLists[list] = gives;
        }
    }

    /// <summary>
    /// A list's height as its owner wants it, logical px: given at once while there is room, less while there is not, and all of it again
    /// when the room comes back — the height asked is kept apart from the height given. Nothing is done when it already asks that.
    /// </summary>
    private void AskFor(Control list, float tall)
    {
        if (!_givingLists.TryGetValue(list, out GivingList? gives))
        {
            list.CustomMinimumSize = new Vector2(list.CustomMinimumSize.X, tall);
        }
        else if (!Mathf.IsEqualApprox(gives.Asks, tall))
        {
            gives.Asks = tall;
            FitTheWindow(gives.In, null, null);
        }
    }

    /// <summary>A window's height less this list's, logical px — its head, its frame and the rest of what it shows, whether or not it scrolls.</summary>
    private float AllBut(PanelContainer window, Control list)
    {
        float below = _fits.Find(f => f.Panel == window) is WindowFit fit
            ? fit.Below.GetCombinedMinimumSize().Y - fit.Scroll.GetCombinedMinimumSize().Y
            : 0f;
        return window.GetCombinedMinimumSize().Y + below - list.GetCombinedMinimumSize().Y;
    }

    /// <summary>The tallest a window drawn at the dial may be dragged where it stands now, logical px: under the top boards it is beneath (A636).</summary>
    private float TallestDragged(PanelContainer window)
    {
        float left = DrawnTopLeft(window).X, tall = RoomAboveTheBar(Size.Y, _uiScale);
        return (tall + Edge - TheTopFor(left, left + (window.Size.X * _uiScale), tall)) / Mathf.Max(0.01f, _uiScale);
    }

    /// <summary>A window's corner is dragged: one the player had moved is measured where it now stands, so out from under the boards it may be taller.</summary>
    private void MeasureWhereItStands(PanelContainer window)
    {
        if (_placedByHand.Contains(window))
        {
            float left = DrawnTopLeft(window).X;
            StandUnder(window, left, left + (window.Size.X * _uiScale), window.Size.Y * _uiScale);
        }
    }

    // ---------------------------------------------------------------
    //  Where a window stands (A633)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Where a window this size may stand, asked at <paramref name="corner"/>: wholly on the screen, and where it would lie over the
    /// build bar, up until its foot is on the bar's top. Beside the bar it may stand as low as it likes, and no higher than
    /// <paramref name="top"/>, its place under the boards (<see cref="TheTopFor"/>) — the bar's the last word, for a window that cannot be short
    /// enough for both. <paramref name="byHand"/>, it stays over either where it was dragged.
    /// </summary>
    private Vector2 WhereItStands(Vector2 corner, Vector2 drawn, Vector2 screen, bool byHand, float top = 0f)
    {
        Vector2 at = WhollyOnScreen(corner, drawn, screen);
        if (byHand)
        {
            return at;
        }

        at.Y = Mathf.Max(at.Y, top);
        if (_toolBarPanel is null)
        {
            return at;
        }

        Rect2 bar = ToolBarRect(screen.X, screen.Y);
        bool over = at.X < bar.End.X - 0.5f && at.X + drawn.X > bar.Position.X + 0.5f && at.Y + drawn.Y > bar.Position.Y + 0.5f;
        return over ? at with { Y = Mathf.Max(0f, bar.Position.Y - drawn.Y) } : at;
    }

    /// <summary>
    /// A window of its own, just opened, at <paramref name="wanted"/> or as near as it may stand, <paramref name="tallest"/> the height it
    /// may grow to on another of its tabs: kept clear for from the start, so changing tab does not move it.
    /// </summary>
    private void OpenAt(PanelContainer panel, Vector2 wanted, float tallest = 0f)
    {
        panel.ResetSize();
        Vector2 size = panel.GetCombinedMinimumSize();
        OverheadOf(panel).Tallest = tallest;
        float left = WhollyOnScreen(wanted, size + new Vector2(Edge, 0f), Size).X;
        float top = StandUnder(panel, left, left + size.X, size.Y);
        size = panel.GetCombinedMinimumSize();

        // No taller than the room, though it asks for more until its words are laid out: a full window opens at its top.
        float tall = Mathf.Min(Mathf.Max(size.Y, tallest), RoomUnderItsTop(panel));
        panel.Position = WhereItStands(wanted, new Vector2(size.X + Edge, tall), Size, byHand: false, top);
    }

    /// <summary>
    /// Every window kept where it may stand — <b>every frame, not only while dragging</b>.
    /// </summary>
    /// <remarks>
    /// ⛔ Joe: *"all windows/panels can still be moved outside of the game window — they should not be able to."* Clamping only on drag
    /// left three other ways out: the default arrangement, the UI-size dial changing how much room a panel takes, and <b>the player
    /// resizing the window smaller</b>, which moves the edge rather than the panel. Checking every frame closes all of them at once and
    /// costs a comparison per window. ⭐ Since A633 the windows of their own are kept too (the Chronicle, the records, a person's page, the
    /// post, the region, the visitors', the alerts), and none of them over the build bar; until then only the Menu's were.
    /// </remarks>
    private void KeepWindowsOnScreen()
    {
        for (int i = 0; i < _docked.Count; i++)
        {
            KeepOnScreen(_docked[i].Panel);
        }

        for (int i = 0; i < _fits.Count; i++)
        {
            if (!_fits[i].Dialed && _fits[i].Panel is PanelContainer panel)
            {
                // Its rectangle is let down to nothing, which Godot draws at the window's own least size: a window that held more a
                // moment ago (another tab, a bigger screen) kept that size until it was dragged.
                if (panel.Visible && (panel.OffsetBottom > panel.OffsetTop || panel.OffsetRight > panel.OffsetLeft))
                {
                    panel.OffsetBottom = panel.OffsetTop;
                    panel.OffsetRight = panel.OffsetLeft;
                }

                KeepOnScreen(panel);
            }
        }

        if (_devBar is not null)
        {
            KeepOnScreen(_devBar); // no window of the Menu's, so not docked (`hud.md`), and at 1,280 wide it stood over the bar's end
        }
    }

    private void KeepOnScreen(PanelContainer panel)
    {
        // ⚠️ A hidden panel has no settled size — Godot reports the unconstrained content height, measured at 1,676 for a professions
        // window that lays out at a fraction of it. Clamping against that shoves the window somewhere wrong, and it gets clamped
        // honestly on the first frame it is actually shown.
        if (!panel.Visible)
        {
            _placedByHand.Remove(panel);
            return;
        }

        Vector2 corner = DrawnTopLeft(panel), drawn = panel.Size * DrawnAt(panel);
        bool byHand = _placedByHand.Contains(panel);
        float left = WhollyOnScreen(corner, drawn, Size).X;
        Vector2 allowed = WhereItStands(corner, drawn, Size, byHand, byHand ? 0f : StandUnder(panel, left, left + drawn.X, drawn.Y));
        if (panel == _buildQueuePanel)
        {
            allowed = ClearOfTheLog(allowed, drawn);
        }

        if (!allowed.IsEqualApprox(corner))
        {
            ShiftBy(panel, allowed - corner);
        }
    }

    /// <summary>
    /// ⭐ The build queue off the village log (A633): both keep to the right, and at the largest text the queue opened with half of itself
    /// under the log. It goes under the log where there is room above the bar, beside it where there is not, or over it. Neither moves for the
    /// other once the player has dragged one of them.
    /// </summary>
    private Vector2 ClearOfTheLog(Vector2 at, Vector2 drawn)
    {
        if (!_villageLogPanel.Visible || _placedByHand.Contains(_buildQueuePanel) || _placedByHand.Contains(_villageLogPanel))
        {
            return at;
        }

        var log = new Rect2(DrawnTopLeft(_villageLogPanel), _villageLogPanel.Size * _uiScale);
        if (!log.Grow(-0.5f).Intersects(new Rect2(at, drawn)))
        {
            return at;
        }

        // Under it, beside it, over it: the first that has the room. With none it stays, and one of the two is dragged.
        Vector2 past = log.Position - drawn - new Vector2(Edge, Edge), after = log.End + new Vector2(Edge, Edge);
        foreach (Vector2 to in new[] { at with { Y = after.Y }, at with { X = past.X }, at with { X = after.X }, at with { Y = past.Y } })
        {
            Vector2 stands = WhereItStands(to, drawn, Size, byHand: false);
            if (stands.IsEqualApprox(to))
            {
                return stands;
            }
        }

        return at;
    }

    /// <summary>A window moved by its offsets, never <c>Position</c>, which the layout writes over (<see cref="MovePanel"/>).</summary>
    private static void ShiftBy(PanelContainer panel, Vector2 by)
    {
        panel.OffsetLeft += by.X;
        panel.OffsetRight += by.X;
        panel.OffsetTop += by.Y;
        panel.OffsetBottom += by.Y;
    }

    /// <summary>Every window fitted again — the game's window resized, the dial turned.</summary>
    private void FitEveryWindow()
    {
        foreach (WindowFit fit in _fits.ToList())
        {
            FitTheWindow(fit, null, null);
        }
    }
}
