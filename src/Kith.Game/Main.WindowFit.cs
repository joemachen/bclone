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
/// ⚠️ Stores and Lore fit themselves, to the room above the tool bar (D1260, `lore-panel.md §3.5`), and are left out: a
/// second scroll round theirs would hand their sums a stale height. The probe's <c>stores:</c> and <c>tech tree:</c> lines
/// hold them; <c>windows fit:</c> holds the rest.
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

        /// <summary>
        /// Fitted to the room above the tool bar, as Stores and Lore are (D1260) — the cards (the screens review, finding 22,
        /// D1288): a store card 772 tall ran its foot over the tool bar. Every other window keeps D1262's whole screen.
        /// </summary>
        public bool AboveTheBar { get; init; }
    }

    /// <summary>Every window fitted, the cards among them while they are open.</summary>
    private readonly List<WindowFit> _fits = new();

    /// <summary>The least a window's scroll is given, however small the game's window — a row or two, never nothing.</summary>
    private const float FitFloor = 80f;

    /// <summary>
    /// Put everything in <paramref name="column"/> after its head into a scroll that keeps <paramref name="panel"/> no taller
    /// than the game's window, and keep it so.
    /// </summary>
    private WindowFit FitBelowTheHead(Control panel, VBoxContainer column, string name, bool dialed, bool aboveTheBar = false)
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

        var fit = new WindowFit { Name = name, Panel = panel, Scroll = scroll, Below = below, Dialed = dialed, AboveTheBar = aboveTheBar };
        _fits.Add(fit);
        below.MinimumSizeChanged += () => FitTheWindow(fit, null, null);
        panel.TreeExiting += () => _fits.Remove(fit);
        FitTheWindow(fit, null, null);
        return fit;
    }

    /// <summary>
    /// The scroll as tall as what it holds, up to the game's window less the two edges and the window's own head and frame, in
    /// the panel's units. <paramref name="screen"/> and <paramref name="dial"/> are the probe's; the game's own by default.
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

        // The head and the frame: the panel's height less the scroll's, measured with the scroll not scrolling.
        fit.Scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Disabled;
        fit.Scroll.CustomMinimumSize = Vector2.Zero;
        float chrome = fit.Panel.GetCombinedMinimumSize().Y - fit.Scroll.GetCombinedMinimumSize().Y;
        float room = Mathf.Max(FitFloor, ((high - BarFor(fit, scale) - (2f * Edge)) / scale) - chrome);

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

    /// <summary>The tool bar's drawn height at this dial, for a fit kept above it — nothing for the rest (D1288).</summary>
    private float BarFor(WindowFit fit, float scale) =>
        fit.AboveTheBar && _toolBarPanel is not null ? _toolBarPanel.Size.Y * (fit.Dialed ? scale : _uiScale) : 0f;

    /// <summary>Every window fitted again — the game's window resized, the dial turned.</summary>
    private void FitEveryWindow()
    {
        foreach (WindowFit fit in _fits.ToList())
        {
            FitTheWindow(fit, null, null);
        }
    }
}
