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

        Callable.From(SettleThePeopleTabs).CallDeferred();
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
