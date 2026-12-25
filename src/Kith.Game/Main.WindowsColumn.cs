using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE WINDOWS' COLUMN (<c>hud.md §9.3</c>, D876; Joe, A215: <i>"stack the window buttons as a narrow column"</i>): one
/// word a line in the bottom-left corner — Centre, People, Professions, Stores, Build queue, Lore, Village log, Chronicle, Settings, and
/// Records once the hall stands. Each word shows or hides its window and is held in lapis while it is shown (§10). It
/// replaced Settings' window ticks (D306) and took Centre, Settings, Records and Lore off the control bar: the column is the
/// one thing always on screen now, so a window switched off is always one click back (D103).
/// ⭐ SINCE D998 A FLYOUT ABOVE THE TOOL BAR'S <i>MENU</i> (Joe's play note: <i>"add "menu" as a button in place of "Paint Land"
/// and that becomes a flyout for the bottom left text menu … that frees up more screen space"</i>): the same words, opened and
/// closed as every flyout is (<c>hud.md §8.2</c>), a word picked closing it. The corner is the map's again; D897's grip and its
/// remembered place went with the corner — Menu is the one thing always on screen now, and the way back to every window.
/// </remarks>
public partial class Main
{
    /// <summary>The menu's sheet of words: not a window — never foldable, never in its own list, placed by the bar (D998).</summary>
    private PanelContainer _windowsColumn = null!;

    /// <summary>Settings' word, held while Settings is open.</summary>
    private Button? _settingsWord;

    /// <summary>Every word on the column, in its order, for the probe.</summary>
    private readonly List<(string Word, Button Button)> _columnWords = new();

    private void BuildTheWindowsColumn()
    {
        // Placed by the bar, as the build flyouts are (`PlaceTheToolBar`), and hidden until Menu opens it (D998).
        VBoxContainer body = Floating(Edge, Edge, 0, 0, Corner.TopLeft);
        _windowsColumn = _panels[^1];
        _windowsColumn.Visible = false;
        body.AddThemeConstantOverride("separation", 0);

        Button Word(string word, string tooltip, bool toggles)
        {
            var button = new Button
            {
                Text = word,
                Flat = true,
                ToggleMode = toggles,
                Alignment = HorizontalAlignment.Left,
                TooltipText = tooltip,
            };
            UiLook.Header(button);
            body.AddChild(button);
            _columnWords.Add((word, button));

            // ⭐ A word picked closes the menu, as a pick closes every flyout (§8.2, D998).
            button.Pressed += CloseTheFlyout;
            return button;
        }

        void WindowWord(string word, PanelContainer panel, string tooltip)
        {
            Button button = Word(word, tooltip, toggles: true);
            ShellWindow window = WindowOf(panel) ?? throw new InvalidOperationException($"{word} names no window");
            window.Toggle = button;
            button.SetPressedNoSignal(window.Wanted);
            button.Toggled += on => SetShown(window, on);
        }

        // With a valley this size and free panning, getting lost is easy and a way back is not optional.
        Word("Centre", "Centre on the village — Home", toggles: false).Pressed += () => _map.CentreOnTheVillage();
        WindowWord("People", _rosterPanel, "The village's people, by name, age and trade");
        WindowWord("Professions", _professionsPanel, "How many of each trade you ask for, and who works it");
        WindowWord(BuildingsTitle, _buildingsPanel, "Every building standing, by name, kind and condition — click one to go there");
        WindowWord("Stores", _stockLimitsPanel, "How much of each good to keep before the work stops");
        WindowWord("Build queue", _buildQueuePanel, "What is waiting to be built, in the order the builders take it");

        // ⭐ THE TREE, ONCE THE VILLAGE HAS LEARNED SOMETHING BY DOING (D440; B2, D486) — hidden until then.
        _treeButton = Word(LoreTitle, "What the village may yet learn, and what each will take", toggles: true);
        _treeButton.Visible = false;
        if (WindowOf(_treePanel) is ShellWindow tree)
        {
            tree.Toggle = _treeButton;
            _treeButton.SetPressedNoSignal(tree.Wanted);
        }

        _treeButton.Pressed += ToggleTheTree;

        // ⭐ The Menu's words are the windows' own titles (the screens review, finding 8, D1286): it said Log and Valley.
        WindowWord("Village log", _villageLogPanel, "The village's story, as it happens");

        // ⭐ THE CHRONICLE, FROM YEAR 1 (`chronicle.md §3.5`, D1150) — never behind the town hall, which comes after two generations.
        Word("Chronicle", "The valley's people and its story, told back", toggles: false).Pressed += () => OpenTheChronicle();

        // Settings is not a window (it lists itself out of nothing to switch off), but it is held while open.
        _settingsWord = Word("Settings", "The window, the map's ticks, the UI size and the run", toggles: true);
        _settingsWord.Pressed += () =>
        {
            ToggleSettings();
            _settingsWord.SetPressedNoSignal(_settingsPanel.Visible);
        };

        // ⭐ RECORDS, ONE CLICK AWAY, ONCE THE HALL STANDS (D397) — on the column for the bar's old reason.
        _recordsButton = Word("Records", "The town hall's records", toggles: false);
        _recordsButton.Visible = false;
        _recordsButton.Pressed += OpenTheRecords;

        // D706: no word keeps keyboard focus, or Space would press it on release.
        RefuseKeyboardFocus(body);
    }

    /// <summary>A word toggled: its window shown or hidden — the state the ✕ writes too (as Settings' tick did, D380).</summary>
    private void SetShown(ShellWindow window, bool on)
    {
        window.Wanted = on;
        window.Panel.Visible = on;
        window.Toggle?.SetPressedNoSignal(on);
        SettingsChanged();
    }

    /// <summary>
    /// ⭐ D998 — a probe line, <c>menu:</c> (Joe's play note: <i>"Works Food Resources Storage &amp; Trade Knowledge Civic Homes |
    /// Move Remove Harvest | Menu"</i>). The bar reads in his order with his two dividers; Paint land is in Homes' flyout, not on
    /// the bar; nothing stands in the bottom-left corner at rest; Menu opens the windows' words above itself, inside the window,
    /// held while open; a category's flyout and the menu close each other; a word picked, Menu again and Esc each close it.
    /// </summary>
    private string TheMenuIsAFlyout()
    {
        var faults = new List<string>();
        CloseTheFlyout();
        PlaceTheToolBar();
        if (_windowsColumn.Visible)
        {
            faults.Add("the windows' words stand in the corner at rest");
        }

        // The bar's order: the categories, a divider, the tools, a divider, Menu.
        var read = new List<string>();
        foreach (Node child in _toolBarRow.GetChildren())
        {
            read.Add(child switch
            {
                VSeparator => "|",
                Button b when _categoryButtons.Exists(c => c.Button == b) => "category",
                Button b => b.Text,
                _ => "?",
            });
        }

        string tail = string.Join(" ", read.SkipWhile(r => r == "category"));
        if (tail != "| Move Remove ▴ Harvest ▴ | Menu ▴")
        {
            faults.Add($"after the categories the bar reads \"{tail}\"");
        }

        string[] categories = _categoryButtons.Select(c => c.Button.Text).ToArray();
        string[] joes = { "Works", "Food", "Resources", "Storage & trade", "Knowledge", "Civic", "Homes" };
        if (!categories.Take(joes.Length).SequenceEqual(joes))
        {
            faults.Add($"the categories read {string.Join(" · ", categories)}");
        }

        // ⭐ D1000: Menu carries no mark and its word stands on Remove's line — an icon of Remove's size above it; and Take
        // back is gone from Remove's flyout.
        if (_menuButton.Icon is not Texture2D blank || _removeButton.Icon is not Texture2D beside || blank.GetSize() != beside.GetSize()
            || Mathf.Abs(_menuButton.GetCombinedMinimumSize().Y - _removeButton.GetCombinedMinimumSize().Y) > 0.5f
            || _menuButton.GetChildren().OfType<Label>().Any())
        {
            faults.Add($"Menu's word is not on Remove's line (its icon {_menuButton.Icon?.GetSize()}, Remove's {_removeButton.Icon?.GetSize()}; "
                + $"{_menuButton.GetCombinedMinimumSize().Y:F0} tall against {_removeButton.GetCombinedMinimumSize().Y:F0}), or it wears a mark");
        }

        if (_strip.Exists(s => s.Mark == ToolMark.TakeBack))
        {
            faults.Add("Take back is still in Remove's flyout");
        }

        Button? paint = _strip.Find(s => s.Mark == ToolMark.PaintLand).Button;
        ToggleTheFlyout(BuildTab.Build, BuildCategory.Homes);
        if (paint is null || paint.GetParent() != _stripRow || !paint.Visible || _barTools.Contains(paint))
        {
            faults.Add($"Paint land is not in Homes' flyout (under {paint?.GetParent()?.Name}, shown {paint?.Visible})");
        }

        // Menu over an open category: the category's flyout closes, the words open above Menu.
        ToggleTheMenu();
        PlaceTheToolBar();
        Rect2 bar = ToolBarRect(Size.X, Size.Y);
        Rect2 menu = MenuRect(Size.X, Size.Y);
        if (_flyoutOpen || !_windowsColumn.Visible || !_menuButton.ButtonPressed)
        {
            faults.Add($"Menu over Homes' flyout: the flyout open {_flyoutOpen}, the words shown {_windowsColumn.Visible}, Menu held {_menuButton.ButtonPressed}");
        }

        if (Mathf.Abs(menu.End.Y - bar.Position.Y) > 1f || menu.Position.X < Edge - 0.5f || menu.End.X > Size.X - Edge + 0.5f || menu.Position.Y < 0f)
        {
            faults.Add($"the words stand at {menu}, not on the bar's top ({bar.Position.Y:F0}) inside {Size}");
        }

        // A category's flyout closes the menu; Menu again closes it; a word picked closes it; Esc closes it.
        ToggleTheFlyout(BuildTab.Build, BuildCategory.Works);
        bool categoryCloses = !_menuOpen;
        CloseTheFlyout();
        ToggleTheMenu();
        ToggleTheMenu();
        bool againCloses = !_menuOpen;
        ToggleTheMenu();
        _columnWords.Find(w => w.Word == "People").Button.EmitSignal(BaseButton.SignalName.Pressed);
        bool pickCloses = !_menuOpen;
        ToggleTheMenu();
        _UnhandledKeyInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });
        bool escCloses = !_menuOpen && !ThePauseIsUp;
        if (!categoryCloses || !againCloses || !pickCloses || !escCloses)
        {
            faults.Add($"closed by a category {categoryCloses}, Menu again {againCloses}, a word {pickCloses}, Esc {escCloses}");
        }

        CloseTheFlyout();
        PlaceTheToolBar();

        // The whole-on-screen rule the Lore window keeps (written out: off the right and bottom of 1,280 × 800; off the top
        // left; and a window it does not fit keeps its head) — checked by the column's line until D998.
        if (WhollyOnScreen(new Vector2(1250f, 700f), new Vector2(100f, 250f), new Vector2(1280f, 800f)) != new Vector2(1180f, 550f)
            || WhollyOnScreen(new Vector2(-40f, -5f), new Vector2(100f, 250f), new Vector2(1280f, 800f)) != Vector2.Zero
            || WhollyOnScreen(new Vector2(60f, 90f), new Vector2(100f, 250f), new Vector2(320f, 200f)) != new Vector2(60f, 0f))
        {
            faults.Add("the whole-on-screen rule is wrong at one of its three posed corners");
        }

        // ⭐ AND THE MENU'S WINDOWS KEEP IT (D1288): Build queue posed at the right edge, as Joe's remembered x 1077 put it, comes
        // back wholly on — it kept only a 60 px handle on until D1288.
        Vector2 queueDrawn = _buildQueuePanel.Size * _uiScale;
        Vector2 kept = ClampToWindow(_buildQueuePanel, new Vector2(Size.X - 40f, Size.Y - 40f));
        if (kept.X + queueDrawn.X > Size.X + 0.5f || kept.Y + Mathf.Min(queueDrawn.Y, Size.Y) > Size.Y + 0.5f || kept.X < 0f || kept.Y < 0f)
        {
            faults.Add($"Build queue posed at the right edge is kept at {kept.X:F0},{kept.Y:F0}, {queueDrawn.X:F0} wide, on a window {Size.X:F0} wide");
        }

        return faults.Count == 0
            ? "[widths] menu: ✅ the bar reads Works … Homes | Move Remove Harvest | Menu; Menu's word on Remove's line, no mark; no Take back; Paint land in Homes' flyout; the corner empty at rest; Menu opens the windows' words on the bar's top, inside the window, held while open; a category, Menu again, a word picked and Esc each close it"
            : $"[widths] menu: ⛔ {string.Join("; ", faults)}";
    }

    private void PoseTheRosterOpen(bool open)
    {
        if (WindowOf(_rosterPanel) is not ShellWindow roster)
        {
            return;
        }

        if (open)
        {
            _rosterWantedBeforeThePose = roster.Wanted;
        }

        bool shown = open || _rosterWantedBeforeThePose;
        roster.Wanted = shown;
        _rosterPanel.Visible = shown;
        roster.Toggle?.SetPressedNoSignal(shown);
    }

    private bool _rosterWantedBeforeThePose;

    /// <summary>
    /// ⭐ <c>windows:</c> (<c>hud.md §9.1, §9.3</c>, step 3) — a new village opens the log and Professions (shown
    /// and unfolded, B1) and keeps People, Buildings, Stores and Build queue shut; every titled window but What's here has its word on
    /// the column, in the spec's order, each word's hold reading its window; a word shows its window and hides it again; Lore's
    /// word is hidden until the tree is shown; and Settings holds no window ticks.
    /// </summary>
    /// <remarks>Red on the code it replaced: the ticks were written <c>true</c> once at build (D380).</remarks>
    private string EveryWindowHasItsWordAndOpensAsItShould()
    {
        Refresh();
        var wrong = new List<string>();
        foreach ((PanelContainer panel, string name, bool open) in new[]
        {
            (_villageLogPanel, "the log", true),
            (_professionsPanel, "Professions", true), (_rosterPanel, RosterTitle, false), (_buildingsPanel, BuildingsTitle, false), (_stockLimitsPanel, StoresTitle, false),
            (_buildQueuePanel, "Build queue", false),
        })
        {
            if (WindowOf(panel) is not ShellWindow window || window.Wanted != open || panel.Visible != open)
            {
                wrong.Add($"{name} should start {(open ? "shown" : "shut")} (wanted {WindowOf(panel)?.Wanted}, drawn {panel.Visible})");
            }
        }

        // B1 (Joe, 2026-10-04): the Professions window is shown AND unfolded at the founding.
        if (!_professionsBody.Visible)
        {
            wrong.Add("Professions should start unfolded");
        }

        string[] order = { "Centre", "People", "Professions", BuildingsTitle, "Stores", "Build queue", LoreTitle, "Village log", "Chronicle", "Settings", "Records" };
        string[] words = _columnWords.Select(w => w.Word).ToArray();
        if (!words.SequenceEqual(order))
        {
            wrong.Add($"the column reads {string.Join(" · ", words)}");
        }

        int worded = 0;
        foreach (ShellWindow window in _windows)
        {
            if (window.Panel == _whatsHerePanel)
            {
                continue;
            }

            if (window.Toggle is not Button word || !_columnWords.Exists(w => w.Button == word))
            {
                wrong.Add($"{window.Name} has no word on the column");
                continue;
            }

            worded++;
            if (word.ButtonPressed != window.Wanted)
            {
                wrong.Add($"{window.Name}'s word is held {word.ButtonPressed}, the window is {(window.Wanted ? "wanted" : "not wanted")}");
            }
        }

        // A word shows its window, and hides it again — toggled, as a click does.
        if (WindowOf(_rosterPanel) is { Toggle: Button people } roster)
        {
            people.ButtonPressed = !people.ButtonPressed;
            bool shown = roster.Wanted && _rosterPanel.Visible && people.ButtonPressed;
            people.ButtonPressed = !people.ButtonPressed;
            bool hidden = !roster.Wanted && !_rosterPanel.Visible && !people.ButtonPressed;
            if (!shown || !hidden)
            {
                wrong.Add($"People's word did not show and hide its window (shown {shown}, hidden again {hidden})");
            }

            // People put Professions away, one window with it (A581): shown again for the lines after, as this one found it.
            if (WindowOf(_professionsPanel) is { } professions)
            {
                SetShown(professions, true);
            }
        }

        // A window's ✕ writes the same state, and its word lets go at the next refresh (D380's rule, kept).
        if (WindowOf(_villageLogPanel) is { Toggle: Button log } logWindow)
        {
            CloseTheWindow(_villageLogPanel);
            Refresh();
            bool letGo = !log.ButtonPressed;
            SetShown(logWindow, true);
            Refresh();
            if (!letGo || !log.ButtonPressed || !_villageLogPanel.Visible)
            {
                wrong.Add($"the log's ✕ left its word held {!letGo}, or showing it again did not hold it");
            }
        }

        if (!_loop.World.ShownTheTechTree && _treeButton is { Visible: true })
        {
            wrong.Add($"{LoreTitle} is on the column before it is shown");
        }

        var ticks = new List<string>();
        foreach (Node node in _settingsPanel.FindChildren("*", nameof(CheckBox), owned: false))
        {
            if (node is CheckBox box && _windows.Exists(w => w.Name == box.Text))
            {
                ticks.Add(box.Text);
            }
        }

        if (ticks.Count > 0)
        {
            wrong.Add($"Settings still ticks {string.Join(", ", ticks)}");
        }

        return wrong.Count == 0
            ? $"[widths] windows: ✅ the log and Professions open, {RosterTitle}, {BuildingsTitle}, {StoresTitle} and Build queue shut; "
              + $"{worded} windows worded on the column ({string.Join(" · ", order)}), each held as its window is; People shows "
              + $"and hides its window; the log's ✕ lets its word go; {LoreTitle} is not on it until shown; Settings ticks no window"
            : "[widths] windows: ⛔ " + string.Join("; ", wrong);
    }
}
