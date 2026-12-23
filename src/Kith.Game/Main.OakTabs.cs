using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ PEOPLE AND PROFESSIONS, ONE WINDOW WITH TABS — IN THE OAK (A581, Joe: <i>"People and Professions: put this into one window with
/// tabs"</i>, after his picture's <i>Population &amp; Labour</i>; it reverses his call 3, A576's <i>two windows</i>). The two windows
/// stay the game's two — each its own title in the settings file, its own word on the Menu, its own place remembered — and in the
/// oak they are worn as one: both headed <i>Population &amp; labour</i> (sentence case, as every title, <c>alternate-ui.md §4.1</c>),
/// a tab for each under the head, the window's own held. ⭐ <b>One is shown at a time, where the other was:</b> a tab pressed, or a
/// Menu word, shows its window in the other's place and puts the other away; a village that remembers both open opens on
/// Professions (D887: Professions on screen, the roster closed by default). The parchment keeps its two windows, untouched: nothing
/// here runs without the look's <c>top_boards</c>.
/// </remarks>
public partial class Main
{
    /// <summary>The oak's one title for the two windows.</summary>
    internal const string PeopleAndProfessionsTitle = "Population & labour";

    /// <summary>The two windows' tabs as dressed — each window's row, its People tab and its Professions tab; empty in the parchment.</summary>
    private readonly List<(PanelContainer Window, Button People, Button Professions)> _oakTabs = new();

    /// <summary>
    /// The oak's one window: both windows headed alike, a tab row on each, the Menu's two words showing one in the other's place.
    /// Called once, after the Menu's words are built (<c>BuildUi</c>); the windows' remembered states are settled after they are read.
    /// </summary>
    private void DressThePeopleTabs()
    {
        if (!UiLook.TopBoards || _roster.GetParent() is not VBoxContainer rosterBody || WindowOf(_rosterPanel) is not { } roster
            || WindowOf(_professionsPanel) is not { } professions)
        {
            return;
        }

        foreach ((PanelContainer window, VBoxContainer body) in new[] { (_rosterPanel, rosterBody), (_professionsPanel, _professionsBody) })
        {
            var row = new HBoxContainer { Name = "OakTabs" };
            row.AddThemeConstantOverride("separation", 2);
            Button Tab(string word, PanelContainer shows)
            {
                var tab = new Button
                {
                    Text = word,
                    ToggleMode = true,
                    Flat = true,
                    FocusMode = Control.FocusModeEnum.None,
                    ButtonPressed = shows == window,
                    TooltipText = _columnWords.Find(w => w.Word == word).Button?.TooltipText ?? word,
                };
                UiLook.Tab(tab);
                tab.Pressed += () => ShowTheTab(window, shows);
                row.AddChild(tab);
                return tab;
            }

            Button people = Tab("People", _rosterPanel);
            Button work = Tab("Professions", _professionsPanel);
            body.AddChild(row);
            body.MoveChild(row, 0);
            _oakTabs.Add((window, people, work));

            // The head's title, kept so across a fold (the fold writes the window's own title back: this runs after it).
            if (_titled.Find(t => t.Panel == window) is { Header: Button header })
            {
                void Retitle(bool open) => header.Text = $"{(open ? "▾" : "▸")} {PeopleAndProfessionsTitle}";
                Retitle(header.ButtonPressed);
                header.Toggled += Retitle;
            }
        }

        // A Menu word shown puts the other window away, in its place.
        foreach ((ShellWindow window, ShellWindow other) in new[] { (roster, professions), (professions, roster) })
        {
            if (window.Toggle is Button word)
            {
                word.Toggled += on =>
                {
                    if (on && other.Panel.Visible)
                    {
                        PutInThePlaceOf(window.Panel, other.Panel);
                        SetShown(other, false);
                    }
                };
            }
        }

        // ⭐ ONE HEIGHT FOR THE TWO, ITS BOTTOM CORNERS DRAGGED (pass 6, A590, Joe: "keep people and professions windows the same height
        // - and allow the user to drag bottom corners to increase/decrease the height of that window specifically"), and remembered
        // between games in the oak's file (A591) — never under the probe.
        _oakPeopleHeight = LookLoader.Probing ? null : LookLoader.ReadPeopleHeight(LookLoader.File);
        foreach (PanelContainer window in new[] { _rosterPanel, _professionsPanel })
        {
            LetTheCornersSize(
                window,
                () => _oakPeopleHeight ?? window.Size.Y,
                tall => HoldThePeopleHeight(tall),
                () =>
                {
                    if (!LookLoader.Probing && _oakPeopleHeight is float held)
                    {
                        LookLoader.WritePeopleHeight(LookLoader.File, Mathf.RoundToInt(held));
                    }
                });
        }

        Callable.From(SettleThePeopleTabs).CallDeferred();
    }

    /// <summary>The two windows' one height, logical px — as last dragged (the oak's file), else Professions at its ceiling.</summary>
    private float? _oakPeopleHeight;

    /// <summary>The least either list stands when a corner is dragged up, logical px: about four rows.</summary>
    private const float OakListFloor = 96f;

    /// <summary>A bottom corner's grab, logical px from the window's bottom and its side — the frame's corner and a little in.</summary>
    internal const float OakCornerGrab = 24f;

    /// <summary>
    /// The professions' scroll asks this before fitting itself to its rows (the one line in <c>Main.cs</c>, A590): in the oak the two
    /// windows' one height holds it, and it is held here; in the parchment, no.
    /// </summary>
    private bool TheOakHoldsThePeopleHeight()
    {
        if (_oakTabs.Count == 0 || _professionsScroll is null)
        {
            return false;
        }

        HoldThePeopleHeight(_oakPeopleHeight);
        return true;
    }

    /// <summary>A window's height less its list's — its head, tabs, counts and frame.</summary>
    private static float ChromeOf(PanelContainer window, Control list) =>
        window.GetCombinedMinimumSize().Y - list.GetCombinedMinimumSize().Y;

    /// <summary>
    /// Both windows <paramref name="tall"/> high (Professions at its ceiling when none is asked), between four rows and the screen:
    /// each list given the rest, each window shrunk onto it. Called at the settling, at a corner's drag and when a trade's row comes —
    /// never per frame.
    /// </summary>
    private void HoldThePeopleHeight(float? tall)
    {
        if (_professionsScroll is null)
        {
            return;
        }

        float people = ChromeOf(_rosterPanel, _roster);
        float work = ChromeOf(_professionsPanel, _professionsScroll);
        float room = (GetViewportRect().Size.Y / Mathf.Max(0.01f, _uiScale)) - (4f * Edge);
        float floor = Mathf.Max(people, work) + OakListFloor;
        float want = Mathf.Clamp(tall ?? (work + ProfessionsHeight), floor, Mathf.Max(floor, room));
        _oakPeopleHeight = want;
        _roster.CustomMinimumSize = new Vector2(_roster.CustomMinimumSize.X, want - people);
        _professionsScroll.CustomMinimumSize = new Vector2(_professionsScroll.CustomMinimumSize.X, want - work);
        _professionsScroll.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        foreach (PanelContainer window in new[] { _rosterPanel, _professionsPanel })
        {
            window.OffsetBottom = window.OffsetTop; // onto its minimum, the height just held — by its offsets, as a fold wants (A581)
        }
    }

    /// <summary>Is a point, in a window's own px, on one of its bottom corners?</summary>
    internal static bool OnABottomCorner(Vector2 at, Vector2 size) =>
        at.Y >= size.Y - OakCornerGrab && at.Y <= size.Y && (at.X <= OakCornerGrab || at.X >= size.X - OakCornerGrab) && at.X >= 0f && at.X <= size.X;

    /// <summary>
    /// A window's bottom corners take a drag up or down: the height <paramref name="hold"/> keeps follows the pointer from where
    /// <paramref name="current"/> stands, and <paramref name="release"/> writes it once, where it is let go — People and Professions'
    /// one height (A590), and since pass 7 the log's, the queue's, the stores' and the buildings' (A596).
    /// </summary>
    private static void LetTheCornersSize(PanelContainer window, Func<float> current, Action<float> hold, Action release)
    {
        bool sizing = false;
        float last = 0f;
        window.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
            {
                if (click.Pressed && OnABottomCorner(click.Position, window.Size))
                {
                    sizing = true;
                    last = click.GlobalPosition.Y;
                    window.AcceptEvent();
                }
                else if (!click.Pressed && sizing)
                {
                    // The release is the gesture (D504's rule for a window's place): the height is written once, where it was let go.
                    sizing = false;
                    release();
                    window.AcceptEvent();
                }

                return;
            }

            if (@event is not InputEventMouseMotion motion)
            {
                return;
            }

            if (!sizing)
            {
                // The pointer says so: up-and-down arrows over a corner, the arrow elsewhere — set as it moves, never per frame.
                window.MouseDefaultCursorShape = OnABottomCorner(motion.Position, window.Size) ? CursorShape.Vsize : CursorShape.Arrow;
                return;
            }

            // The event's own global place, in the game window's px: the window is drawn at the UI's size, so its local px are not
            // the screen's (the windows' drag learned so, D504) — the scale is divided out below.
            float now = motion.GlobalPosition.Y;
            float by = (now - last) / Mathf.Max(0.01f, window.GetGlobalTransform().Scale.Y);
            last = now;
            hold(current() + by);
            window.AcceptEvent();
        };
    }

    /// <summary>
    /// ⭐ The <c>oak look:</c> line's tabs (A581). In the parchment: no tabs, each window headed by its own title. Worn in the oak: both
    /// headed <i>Population &amp; labour</i>, each with its two tabs, its own held; at the founding Professions shown and People not
    /// (D887); People's tab on Professions shows People where Professions stood and puts Professions away, and back; the Menu's People
    /// word with Professions shown does the same. Put back as it was.
    /// </summary>
    private string TheOakTabsStand(List<string> faults)
    {
        string HeadOf(PanelContainer window) => _titled.Find(t => t.Panel == window)?.Header?.Text ?? string.Empty;
        if (!UiLook.TopBoards)
        {
            if (_oakTabs.Count != 0 || !HeadOf(_rosterPanel).EndsWith(RosterTitle, StringComparison.Ordinal) || !HeadOf(_professionsPanel).EndsWith("Professions", StringComparison.Ordinal))
            {
                faults.Add($"in the parchment People and Professions are not two windows under their own titles ({_oakTabs.Count} tab rows; \"{HeadOf(_rosterPanel)}\", \"{HeadOf(_professionsPanel)}\")");
            }

            return "People and Professions two windows in the parchment";
        }

        if (WindowOf(_rosterPanel) is not { } roster || WindowOf(_professionsPanel) is not { } professions || _oakTabs.Count != 2)
        {
            faults.Add($"worn in the oak, People and Professions have {_oakTabs.Count} tab rows, not two");
            return "no tabs";
        }

        foreach ((PanelContainer window, Button people, Button work) in _oakTabs)
        {
            // Folded and opened again: the fold writes the window's own title back, and the oak's must outlast it.
            if (_titled.Find(t => t.Panel == window) is { Header: Button header })
            {
                header.ButtonPressed = !header.ButtonPressed;
                bool folded = HeadOf(window).EndsWith(PeopleAndProfessionsTitle, StringComparison.Ordinal);
                header.ButtonPressed = !header.ButtonPressed;
                if (!folded)
                {
                    faults.Add($"{WindowOf(window)?.Name} folded is headed \"{HeadOf(window)}\"");
                }
            }

            if (!HeadOf(window).EndsWith(PeopleAndProfessionsTitle, StringComparison.Ordinal) || people.ButtonPressed != (window == _rosterPanel)
                || work.ButtonPressed != (window == _professionsPanel) || people.ThemeTypeVariation != OakLook.TabVariation)
            {
                faults.Add($"{WindowOf(window)?.Name} is headed \"{HeadOf(window)}\" with People held {people.ButtonPressed} and Professions held {work.ButtonPressed}");
            }
        }

        // Both remembered open, they settle as one — Professions (D887); posed from whatever the lines before left.
        bool rosterWas = roster.Wanted, professionsWas = professions.Wanted;
        var placedWas = (_rosterPanel.OffsetLeft, _rosterPanel.OffsetTop, _rosterPanel.OffsetRight, _rosterPanel.OffsetBottom);
        bool rememberedWas = _playerPlaces.TryGetValue(_rosterPanel, out Kith.Sim.Config.WindowPlace? rosterPlace);
        SetShown(roster, true);
        SetShown(professions, true);
        SettleThePeopleTabs();
        bool founding = professions.Wanted && _professionsPanel.Visible && !roster.Wanted && !_rosterPanel.Visible;
        Vector2 stood = _professionsPanel.Position;

        _oakTabs.Find(t => t.Window == _professionsPanel).People.EmitSignal(BaseButton.SignalName.Pressed);
        bool toPeople = roster.Wanted && _rosterPanel.Visible && !professions.Wanted && !_professionsPanel.Visible && _rosterPanel.Position == stood;
        _oakTabs.Find(t => t.Window == _rosterPanel).Professions.EmitSignal(BaseButton.SignalName.Pressed);
        bool back = professions.Wanted && _professionsPanel.Visible && !roster.Wanted && !_rosterPanel.Visible && _professionsPanel.Position == stood;

        bool byWord = false;
        if (roster.Toggle is Button word)
        {
            word.ButtonPressed = true;
            byWord = roster.Wanted && _rosterPanel.Visible && !_professionsPanel.Visible && _rosterPanel.Position == stood;
            word.ButtonPressed = false;
        }

        SetShown(professions, professionsWas);
        SetShown(roster, rosterWas);
        (_rosterPanel.OffsetLeft, _rosterPanel.OffsetTop, _rosterPanel.OffsetRight, _rosterPanel.OffsetBottom) = placedWas;
        if (rememberedWas && rosterPlace is not null)
        {
            _playerPlaces[_rosterPanel] = rosterPlace;
        }
        else
        {
            _playerPlaces.Remove(_rosterPanel);
            _placeWhenShown.Remove(_rosterPanel);
        }

        if (!founding || !toPeople || !back || !byWord)
        {
            faults.Add($"the tabs: Professions alone when both were open {founding}; People's tab shows People in its place {toPeople}; Professions' tab back {back}; the Menu's word swaps them {byWord}");
        }

        return $"People and Professions one window, \"{PeopleAndProfessionsTitle}\", its tabs and the Menu's words swapping them in place";
    }

    /// <summary>After the remembered windows are read: both open is one, Professions (D887).</summary>
    private void SettleThePeopleTabs()
    {
        if (_oakTabs.Count > 0 && WindowOf(_rosterPanel) is { } roster && roster.Wanted && _professionsPanel.Visible)
        {
            SetShown(roster, false);
        }

        if (_oakTabs.Count > 0)
        {
            HoldThePeopleHeight(_oakPeopleHeight);
        }
    }

    /// <summary>A tab pressed on <paramref name="from"/>: <paramref name="to"/> shown in its place, it put away.</summary>
    private void ShowTheTab(PanelContainer from, PanelContainer to)
    {
        foreach ((PanelContainer window, Button people, Button work) in _oakTabs)
        {
            people.SetPressedNoSignal(window == _rosterPanel);
            work.SetPressedNoSignal(window == _professionsPanel);
        }

        if (from == to || WindowOf(from) is not { } leaving || WindowOf(to) is not { } coming)
        {
            return;
        }

        PutInThePlaceOf(to, from);
        SetShown(coming, true);
        SetShown(leaving, false);
    }

    /// <summary>
    /// <paramref name="window"/> where <paramref name="other"/> stands — and remembered there if the player placed the other, or at
    /// the default place if not — so the two read as one window.
    /// </summary>
    private void PutInThePlaceOf(PanelContainer window, PanelContainer other)
    {
        // By its offsets, the top and bottom one, as the default arrangement leaves them — a window moved by its Position keeps its
        // height pinned and will not shrink when folded (the probe's fold: line, red on the first try).
        float wide = window.OffsetRight - window.OffsetLeft;
        window.OffsetLeft = other.OffsetLeft;
        window.OffsetRight = other.OffsetLeft + wide;
        window.OffsetTop = other.OffsetTop;
        window.OffsetBottom = other.OffsetTop;
        if (_playerPlaces.TryGetValue(other, out Kith.Sim.Config.WindowPlace? place))
        {
            _playerPlaces[window] = place;
            _placeWhenShown.Add(window);
        }
        else
        {
            _playerPlaces.Remove(window);
            _placeWhenShown.Remove(window);
        }
    }
}
