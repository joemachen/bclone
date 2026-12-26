using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ Settings persistence (D504, `specs/settings-persistence.md`): <b>what the player set stays set</b>
/// — the UI size, Routes, Paths and every <i>On the map</i> tick, each window's tick, fold and dragged
/// place, and the new-game screen's rows.
/// </summary>
/// <remarks>
/// <para>
/// ⛔ <b>A preference, never the village's state</b> (§3): nothing here is read by the sim or hashed.
/// <i>Share the work out</i> is hashed and is deliberately not here — it travels with save/load.
/// </para>
/// <para>
/// ⛔ <b>The probe never reads the player's file</b> (§7): it asserts the defaults, and Joe's own UI size
/// would move <c>bar height</c> on his machine and nobody else's.
/// </para>
/// </remarks>
public partial class Main
{
    /// <summary>The player's settings file, or <c>null</c> under the probe — then nothing is read or written.</summary>
    private string? _settingsPath;

    /// <summary>The settings as last read or written — the base every capture starts from, so a key this build does not draw is kept.</summary>
    private PlayerSettings _settings = new();

    /// <summary>What was wrong with the file, held until the village's log exists to say so.</summary>
    private readonly List<PlayerSettingsProblem> _settingsProblems = new();

    /// <summary>Every window with a title — the ones the player can fold, drag and (bar Settings) switch off.</summary>
    private readonly List<TitledPanel> _titled = new();

    /// <summary>Where the player dragged each window. ⭐ Written only by a drag or the file — never by the code that moves windows (D340).</summary>
    private readonly Dictionary<PanelContainer, WindowPlace> _playerPlaces = new();

    /// <summary>Places that wait for their window to be shown with a size, because a hidden panel has none (`KeepWindowsOnScreen`).</summary>
    private readonly HashSet<PanelContainer> _placeWhenShown = new();

    /// <summary>Something the player set has changed; written once, at the end of the frame.</summary>
    private bool _settingsDirty;

    /// <summary>Settings are being applied: the ticks they set are not the player changing anything.</summary>
    private bool _applyingSettings;

    /// <summary>The village is built and its settings applied — before this, building the panels is not a change.</summary>
    private bool _settingsLive;

    /// <summary>The UI size as the dial has it, a whole percent — <see cref="_uiScale"/> is what it draws at (<see cref="DrawnScale"/>).</summary>
    private int _uiScalePercent = PlayerSettings.DefaultUiScalePercent;

    private Label _scaleReading = null!;

    /// <summary>
    /// A window's title before it was renamed, read once from an older settings file so the window keeps where the player put
    /// it (D815: <i>Lore</i> was <i>Tree</i>); it is written under the new title from then on.
    /// </summary>
    private static readonly Dictionary<string, string> FormerTitles = new(StringComparer.Ordinal)
    {
        [LoreTitle] = "Tree", [RosterTitle] = "The village", [StoresTitle] = "Stock limits", // D815; D876 (call 8)
    };

    /// <summary>
    /// A window with a title: its fold, the side it starts on, and what it is called in the file. No header, no fold: the
    /// windows' column, which keeps only its place (D897).
    /// </summary>
    private sealed record TitledPanel(string Title, PanelContainer Panel, Button? Header, bool Right);

    /// <summary>The id the Paths overlay is remembered by, beside the map's ticks.</summary>
    private const string PathsToggle = "paths";

    /// <summary>The night view's tick (A249) — the strip's sun and moon and the key n press it.</summary>
    private const string NightToggle = "night";

    /// <summary>The alerts' tick (D578): whether the village goes back to the player's speed after an alert.</summary>
    private const string AlertSpeedToggle = "alert_speed_back";

    /// <summary>
    /// ⭐ THE PLAYER'S TICKS, ONE TABLE (A180, <c>title-screen-art.md §2a</c>; Joe, Settings on the title: <i>"Player's
    /// settings"</i>). Every tick in the village's Settings is made from its row here (<see cref="Tick"/>), and the title's
    /// Settings lists the same rows — so the two can never offer different words or defaults. Each tick's handler stays where
    /// it is built: it moves the map, which the title has none of. <c>Group</c> is the heading the title files it under.
    /// ⛔ <b>Gone at D995</b> (Joe: <i>"they are junking up the settings menu"</i>): <c>watercolour</c>, <c>trees</c>,
    /// <c>moving_water</c>, <c>animals</c> and <c>berries</c> — always on now — and <c>before_after</c> with its slider. An
    /// older file's keys for them are kept as any key this build does not draw is, and never read (<see cref="RetiredTicks"/>).
    /// </summary>
    internal static readonly PlayerTick[] PlayerTicks =
    {
        new(FullScreenToggle, "full screen", true, "The window"),
        new("full_markers", "mark stores with no room", true, "On the map"),
        new("idle_markers", "mark buildings that cannot work", true, "On the map"),
        new(EnoughMarkersToggle, "mark buildings that have met store limit", false, "On the map"),
        new("snap", "snap buildings to the grid", false, "On the map"),
        new("grid", "draw the tile grid", false, "On the map"),
        new("topography", "show the land's height", false, "On the map"),
        new(NightToggle, "show the valley by night", false, "On the map"),
        new("housing", "shade ground marked for housing", true, "On the map"),
        new("work_ground", "shade ground a workplace has claimed", true, "On the map"),
        new("harvest", "shade ground marked for harvest", true, "On the map"),
        new(WellCoverageToggle, "show well coverage", false, "On the map"),
        new(HeapTagsToggle, "tag goods on the ground under the trees", true, "On the map"),
        new(AlertSpeedToggle, "go back to my speed after an alert", false, "Alerts"),
        new(AlertsCloseToggle, "alerts close by themselves", true, "Alerts"), // the oak's countdown (A597)
    };

    /// <summary>The well-coverage tick's key (D1022): every standing well's reach ringed — off unless the player ticks it.</summary>
    internal const string WellCoverageToggle = "well_coverage";

    /// <summary>The "enough already" badge's tick key (A640, Joe: <i>"'enough already' can off by default in the settings"</i>).</summary>
    internal const string EnoughMarkersToggle = "enough_markers";

    /// <summary>The heap tags' tick key (A518, Joe: <i>"it's a settings toggle on/off for all of the 'resources on the ground'
    /// alerts"</i>): the tags over the leaves for goods lying under them (A516) — on unless the player clears it.</summary>
    internal const string HeapTagsToggle = "heap_tags";

    /// <summary>The ticks D995 took out of Settings — an older file may still hold them; nothing applies them.</summary>
    internal static readonly string[] RetiredTicks = { "watercolour", "before_after", "trees", "moving_water", "animals", "berries" };

    /// <summary>A tick's row — a key with no row is a programming error, and throws where it is built.</summary>
    private static PlayerTick TickRow(string key) => PlayerTicks.First(t => t.Key == key);

    /// <summary>A Settings tick made from its row: its words and its default.</summary>
    private static CheckBox Tick(string key)
    {
        PlayerTick row = TickRow(key);
        var box = new CheckBox { Text = row.Label, ButtonPressed = row.Default };
        BuildingBadge.Dress(box, key);
        return box;
    }

    /// <summary>What the village's full-screen tick starts at when its Settings is built (A187): the player's, never the row's default.</summary>
    private bool FullScreenAtTheBuild() => TickValue(FullScreenToggle);

    /// <summary>A tick as the player last left it, with no village open: the file's, else its row's default.</summary>
    private bool TickValue(string key) => _settings.Toggles.TryGetValue(key, out bool on) ? on : TickRow(key).Default;

    /// <summary>
    /// The title's Settings changed a tick (A180): kept and written at once — with no village open nothing else writes the file —
    /// and full screen applied now. The village reads it when it opens (<see cref="ApplySettings"/>).
    /// </summary>
    private void TitleTickChanged(string key, bool on)
    {
        _settings = _settings with { Toggles = new Dictionary<string, bool>(_settings.Toggles, StringComparer.Ordinal) { [key] = on } };
        if (key == FullScreenToggle)
        {
            SetFullScreen(on);
        }

        WriteTheSettings(_settings);
    }

    /// <summary>
    /// ⭐ D995 — <b>a probe line</b> (Joe: <i>"those things stay on - just remove the options from the settings"</i>): no Settings
    /// tick and no row of the title's table for any of <see cref="RetiredTicks"/>; at a founding the map shows the watercolour,
    /// the trees, the water moving, the animals and the berries; and an older file holding all six as off, applied, leaves
    /// every one of them on.
    /// </summary>
    private string TheRetiredTicksStayOn()
    {
        var faults = new List<string>();
        foreach (string key in RetiredTicks)
        {
            if (PlayerTicks.Any(t => t.Key == key) || _viewToggles.Any(t => t.Key == key))
            {
                faults.Add($"Settings still offers the {key} tick");
            }
        }

        bool AllOn() => _map.WatercolourShown && _map.TreesShown && _map.GameShown && _map.ForageShown;
        string Shown() => $"watercolour {_map.WatercolourShown}, trees {_map.TreesShown}, "
            + $"animals {_map.GameShown}, berries {_map.ForageShown}";
        if (!AllOn())
        {
            faults.Add($"at a founding {Shown()} (want all on)");
        }

        PlayerSettings now = CaptureSettings();
        var toggles = new Dictionary<string, bool>(now.Toggles, StringComparer.Ordinal);
        foreach (string key in RetiredTicks)
        {
            toggles[key] = false;
        }

        ApplySettings(now with { Toggles = toggles });
        if (!AllOn())
        {
            faults.Add($"an older file with all six off, applied: {Shown()} (want all on)");
        }

        ApplySettings(now);
        return faults.Count == 0
            ? $"[widths] retired ticks: ✅ none of the {RetiredTicks.Length} D995 took out is in Settings or the title's table; the watercolour, the trees, the animals and the berries on at a founding, and still on with an older file that says off (the water always moves: its tick went with D995, A46)"
            : $"[widths] retired ticks: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>The title's Settings moved the UI size a step: kept and written, as the village's dial does.</summary>
    private int TitleUiScaleMoved(int by)
    {
        SetUiScale(_uiScalePercent + by);
        _settings = _settings with { UiScalePercent = _uiScalePercent };
        WriteTheSettings(_settings);
        return _uiScalePercent;
    }

    /// <summary>What the title's Settings reads and writes — the table, and the doors into the player's file.</summary>
    private TitleScreen.SettingsDoors TheTitlesSettings() =>
        new(PlayerTicks, TickValue, TitleTickChanged, () => _uiScalePercent, TitleUiScaleMoved);

    private static bool TheProbeIsRunning => System.Environment.GetEnvironmentVariable("KITH_PROBE_WIDTHS") is not null;

    /// <summary>Read the player's settings before anything is built — the UI size and the new-game rows are needed first.</summary>
    private void ReadTheSettings()
    {
        _settingsPath = NothingIsWritten ? null : ProjectSettings.GlobalizePath("user://settings.json");
        if (_settingsPath is not null)
        {
            _settings = PlayerSettingsFile.Load(_settingsPath, _settingsProblems);
        }

        foreach (PlayerSettingsProblem problem in _settingsProblems)
        {
            if (problem.Level >= LogLevel.Error)
            {
                GD.PushError($"[Kith] {problem.Sentence}");
            }
            else
            {
                GD.PushWarning($"[Kith] {problem.Sentence}");
            }
        }

        SetUiScale(_settings.UiScalePercent ?? PlayerSettings.DefaultUiScalePercent);

        WriteBackWhatWasBroughtForward();
    }

    /// <summary>
    /// ⭐ A version-1 file brought forward (<c>hud.md §11</c>) is written back at once as version 2, so the ×4/3 and the
    /// windows' one reset happen once — never again at the next launch, after the player has opened the roster.
    /// </summary>
    private void WriteBackWhatWasBroughtForward()
    {
        if (_settings.MigratedFrom is null)
        {
            return;
        }

        _settings = _settings with { MigratedFrom = null };
        WriteTheSettings(_settings);
    }

    /// <summary>Into the audit log, once it exists: where the settings came from, and anything wrong with them.</summary>
    private void TellTheLogAboutTheSettings()
    {
        _loop.World.Log(LogLevel.Info, "shell", _settingsPath is null
            ? "Settings: not read or written (the probe runs on the defaults)."
            : $"Settings read from {_settingsPath}.");

        foreach (PlayerSettingsProblem problem in _settingsProblems)
        {
            _loop.World.Log(problem.Level, "shell", problem.Sentence);
        }

        _settingsProblems.Clear();
    }

    /// <summary>The new-game screen opens on these next time: the rows of the valley just founded, never its seed or name.</summary>
    private void RememberTheValley(IReadOnlyDictionary<string, string> rows)
    {
        _settings = _settings with { NewGameRows = new Dictionary<string, string>(rows, StringComparer.Ordinal) };
        WriteTheSettings(_settings);
    }

    /// <summary>The dial, whatever moved it: brought onto its steps, drawn, and said beside it.</summary>
    private void SetUiScale(int percent)
    {
        _uiScalePercent = PlayerSettings.OnTheDial(percent);
        _uiScale = DrawnScale(_uiScalePercent);
        if (_scaleReading is not null)
        {
            _scaleReading.Text = $"{_uiScalePercent}%";
        }

        FitTheStoresScroll(); // the room a window has is the screen's over the dial's scale (D1260)
        FitEveryWindow(); // and every other window's (D1262)
    }

    /// <summary>
    /// Put <paramref name="settings"/> on screen. Absent ticks keep what the panels were built with; the
    /// scale, Routes and Paths go to their defaults.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>Every tick is set through <c>ButtonPressed</c></b>, so its own handler moves the map or the
    /// fold — the tick and the thing it controls cannot come apart here (D380). ⚠️ A place is not
    /// applied here: it waits for <see cref="PlaceWhatThePlayerPlaced"/>, because a window has no
    /// settled size until it has been laid out while shown.
    /// </remarks>
    private void ApplySettings(PlayerSettings settings)
    {
        _applyingSettings = true;
        try
        {
            SetUiScale(settings.UiScalePercent ?? PlayerSettings.DefaultUiScalePercent);

            int routes = settings.Routes is string level
                ? Math.Max(0, IndexOf(PlayerSettings.RoutesLevels, level))
                : (int)MapDetail.Selected;
            _detail = (MapDetail)routes;
            ShowTheDetail();

            _rosterOrder = (RosterOrder)(settings.RosterSort is string sort
                ? Math.Max(0, IndexOf(PlayerSettings.RosterSorts, sort))
                : 0);
            ShowTheRosterOrder();

            int sorted = settings.ProfessionsSort is string column ? IndexOf(PlayerSettings.ProfessionsSorts, column) : -1;
            _professionsOrder = sorted >= 0 ? (ProfessionsOrder)sorted : null;
            ShowTheProfessionsOrder();
            PutTheProfessionsInOrder();

            _buildingsOrder = (BuildingsOrder)(settings.BuildingsSort is string listed ? Math.Max(0, IndexOf(PlayerSettings.BuildingsSorts, listed)) : 0);
            ShowTheBuildingsOrder();
            ShowTheBuildings(_loop.World, rebuild: true);

            _map.ShowWear(settings.Toggles.TryGetValue(PathsToggle, out bool paths) && paths);
            RefreshWearButton();

            for (int i = 0; i < _viewToggles.Count; i++)
            {
                (string key, _, CheckBox box, _) = _viewToggles[i];
                if (settings.Toggles.TryGetValue(key, out bool on))
                {
                    box.ButtonPressed = on;
                }
            }

            _playerPlaces.Clear();
            _placeWhenShown.Clear();
            for (int i = 0; i < _titled.Count; i++)
            {
                TitledPanel titled = _titled[i];
                if (!settings.Windows.TryGetValue(titled.Title, out WindowPrefs? prefs)
                    && !(FormerTitles.TryGetValue(titled.Title, out string? former) && settings.Windows.TryGetValue(former, out prefs)))
                {
                    continue;
                }

                if (prefs.Shown is bool shown && WindowOf(titled.Panel) is ShellWindow window && !GatedByTheVillage(titled.Panel))
                {
                    window.Wanted = shown;

                    // What's here also answers to the selection, which `Refresh` reads every frame.
                    if (titled.Panel != _whatsHerePanel)
                    {
                        titled.Panel.Visible = shown;
                    }
                }

                if (prefs.Open is bool open && titled.Header is not null)
                {
                    titled.Header.ButtonPressed = open;
                }

                if (prefs.Place is WindowPlace place)
                {
                    _playerPlaces[titled.Panel] = place;
                    _placeWhenShown.Add(titled.Panel);
                }
            }

            ThePlacedAreTheDragged();
        }
        finally
        {
            _applyingSettings = false;
        }
    }

    /// <summary>
    /// ⚠️ The Tree is the village's to show: it opens on the first unlock (B2), so a remembered tick
    /// cannot show it before then — that would be the spoiler B7 removed.
    /// </summary>
    private bool GatedByTheVillage(PanelContainer panel) => panel == _treePanel && !_loop.World.ShownTheTechTree;

    /// <summary>
    /// A window with a remembered place is one the player dragged: Settings stops centring itself and
    /// <i>What's here</i> stops opening by its tile. Asked again after the launch arrangement, which
    /// clears <see cref="_whatsHereWasDragged"/>.
    /// </summary>
    private void ThePlacedAreTheDragged()
    {
        _settingsWasDragged |= _playerPlaces.ContainsKey(_settingsPanel);
        _whatsHereWasDragged |= _playerPlaces.ContainsKey(_whatsHerePanel);
    }

    /// <summary>Put each remembered window where the player left it, on the first frame it is shown with a size.</summary>
    /// <remarks>Walks only the waiting list, which is empty after the first frames of a village.</remarks>
    private void PlaceWhatThePlayerPlaced()
    {
        if (_placeWhenShown.Count == 0)
        {
            return;
        }

        foreach (PanelContainer panel in _placeWhenShown.ToList())
        {
            if (!panel.Visible || panel.Size.Y <= 0f)
            {
                continue;
            }

            PutWhereThePlayerPut(panel, _playerPlaces[panel]);
            _placeWhenShown.Remove(panel);
        }
    }

    /// <summary>
    /// A place back to a drawn corner — measured from the window's own side, so a right-hand window stays
    /// on the right in a wider game (§4) — and moved there through <see cref="MovePanel"/>, which clamps.
    /// </summary>
    private void PutWhereThePlayerPut(PanelContainer panel, WindowPlace place)
    {
        float wide = panel.Size.X * _uiScale;
        var wanted = new Vector2(
            place.Side == PlayerSettings.RightSide ? Size.X - place.X - wide : place.X,
            place.Y);

        MovePanel(panel, wanted - DrawnTopLeft(panel));
    }

    /// <summary>Where a window is drawn, as the file says it: whole pixels in from its own side and down from the top.</summary>
    private WindowPlace PlaceOf(TitledPanel titled)
    {
        Vector2 corner = DrawnTopLeft(titled.Panel);
        float wide = titled.Panel.Size.X * _uiScale;

        return titled.Right
            ? new WindowPlace(PlayerSettings.RightSide, Mathf.RoundToInt(Size.X - corner.X - wide), Mathf.RoundToInt(corner.Y))
            : new WindowPlace(PlayerSettings.LeftSide, Mathf.RoundToInt(corner.X), Mathf.RoundToInt(corner.Y));
    }

    /// <summary>⭐ The end of a drag — the gesture, and the only thing that writes a place (D340).</summary>
    private void ThePlayerPlaced(PanelContainer panel)
    {
        TitledPanel? titled = _titled.Find(t => t.Panel == panel);

        // A card is dragged by the same grip and is not a window: it belongs to its selection.
        if (titled is null)
        {
            return;
        }

        _playerPlaces[panel] = PlaceOf(titled);
        _placeWhenShown.Remove(panel);
        SettingsChanged();
    }

    /// <summary>Settings → <i>Reset window positions</i>: the default arrangement, and every remembered place forgotten.</summary>
    private void ResetWindowPositions()
    {
        _playerPlaces.Clear();
        _placeWhenShown.Clear();
        _settingsWasDragged = false;
        ArrangeDefaults();
        SettingsChanged();
    }

    /// <summary>What is on screen now, as the file will say it.</summary>
    private PlayerSettings CaptureSettings()
    {
        var toggles = new Dictionary<string, bool>(_settings.Toggles, StringComparer.Ordinal);
        for (int i = 0; i < _viewToggles.Count; i++)
        {
            (string key, _, CheckBox box, _) = _viewToggles[i];
            toggles[key] = box.ButtonPressed;
        }

        toggles[PathsToggle] = _map.WearShown;

        var windows = new Dictionary<string, WindowPrefs>(_settings.Windows, StringComparer.Ordinal);
        for (int i = 0; i < _titled.Count; i++)
        {
            TitledPanel titled = _titled[i];
            if (FormerTitles.TryGetValue(titled.Title, out string? former))
            {
                windows.Remove(former);
            }

            windows[titled.Title] = new WindowPrefs(
                WindowOf(titled.Panel)?.Wanted,
                titled.Header?.ButtonPressed,
                _playerPlaces.TryGetValue(titled.Panel, out WindowPlace? place) ? place : null);
        }

        return _settings with
        {
            UiScalePercent = _uiScalePercent,
            Routes = PlayerSettings.RoutesLevels[(int)_detail],
            RosterSort = PlayerSettings.RosterSorts[(int)_rosterOrder],
            BuildingsSort = PlayerSettings.BuildingsSorts[(int)_buildingsOrder],
            ProfessionsSort = _professionsOrder is ProfessionsOrder order ? PlayerSettings.ProfessionsSorts[(int)order] : null,
            Toggles = toggles,
            Windows = windows,
        };
    }

    /// <summary>The player changed something: written at the end of the frame, once however many ticks moved.</summary>
    private void SettingsChanged()
    {
        _settingsDirty |= _settingsLive && !_applyingSettings;
    }

    /// <summary>Called every frame; writes only when something changed.</summary>
    private void WriteTheSettingsIfChanged()
    {
        if (!_settingsDirty)
        {
            return;
        }

        _settingsDirty = false;
        _settings = CaptureSettings();
        WriteTheSettings(_settings);
    }

    /// <summary>To disk, whole or not at all; a refusal is said and the game carries on (§6).</summary>
    private void WriteTheSettings(PlayerSettings settings)
    {
        if (_settingsPath is null)
        {
            return;
        }

        try
        {
            PlayerSettingsFile.Save(_settingsPath, settings);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            // Never swallowed (METHODOLOGY §4): said twice, and a preference is not worth halting a village for.
            string sentence = $"The settings could not be written to {_settingsPath} ({ex.Message}); they hold for this session only.";
            GD.PushError($"[Kith] {sentence}");
            // On the title (A180) there is no village yet, so no village log to say it in.
            if (_loop is not null)
            {
                _loop.World.Log(LogLevel.Warn, "shell", sentence);
            }
        }
    }

    private static int IndexOf(IReadOnlyList<string> list, string value)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == value)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// ⭐ THE DIAL'S 100 IS WHAT 75 WAS (<c>hud.md §11</c>, step 2; A213, Joe's call 6): the game opens at 100 % drawn at 0.75;
    /// a version-1 file's 75 reads 100 and draws at 0.75, its ends come to 75 and 150, its windows forget <i>shown</i> and keep
    /// their folds and places, and it is written back as version 2 that reads the same again; the dial stops at its ends.
    /// </summary>
    private string TheDialsHundredIsWhatSeventyFiveWas()
    {
        var faults = new List<string>();
        PlayerSettings founding = CaptureSettings();
        float drawnWas = _uiScale;
        if (_uiScalePercent != 100 || !Mathf.IsEqualApprox(_uiScale, 0.75f))
        {
            faults.Add($"the game opens at {_uiScalePercent}% drawn at {_uiScale:F3} (want 100% at 0.750)");
        }

        if (!Mathf.IsEqualApprox(_topBar.Scale.X, _uiScale))
        {
            faults.Add($"the top bar is drawn at {_topBar.Scale.X:F3}, not the dial's {_uiScale:F3}");
        }

        string scratch = ProjectSettings.GlobalizePath("user://probe-settings-v1.json");
        PlayerSettings Read(string text, List<PlayerSettingsProblem> problems)
        {
            System.IO.File.WriteAllText(scratch, text);
            return PlayerSettingsFile.Load(scratch, problems);
        }

        var said = new List<PlayerSettingsProblem>();
        PlayerSettings v1 = Read(
            $$"""{ "version": 1, "ui_scale_percent": 75, "windows": { "{{RosterTitle}}": { "shown": true, "open": false, "side": "left", "x": 40, "y": 120 } } }""",
            said);
        WindowPrefs? roster = v1.Windows.GetValueOrDefault(RosterTitle);
        if (v1.UiScalePercent != 100 || !Mathf.IsEqualApprox(DrawnScale(v1.UiScalePercent ?? 0), 0.75f) || v1.MigratedFrom != 1)
        {
            faults.Add($"a version-1 75 reads {v1.UiScalePercent} drawn at {DrawnScale(v1.UiScalePercent ?? 0):F3}, brought from {v1.MigratedFrom} (want 100 at 0.750, from 1)");
        }

        if (roster != new WindowPrefs(null, false, new WindowPlace(PlayerSettings.LeftSide, 40, 120)))
        {
            faults.Add($"a version-1 {RosterTitle} reads {roster} (want shown forgotten, the fold and place kept)");
        }

        foreach ((int old, int now) in new[] { (55, 75), (115, 150) })
        {
            int? read = Read($$"""{ "version": 1, "ui_scale_percent": {{old}} }""", new List<PlayerSettingsProblem>()).UiScalePercent;
            if (read != now)
            {
                faults.Add($"a version-1 {old} reads {read}, not {now}");
            }
        }

        // ---- written back once, as version 2, and read again it does not move ----
        string? pathWas = _settingsPath;
        PlayerSettings settingsWas = _settings;
        _settingsPath = scratch;
        _settings = v1;
        WriteBackWhatWasBroughtForward();
        string written = System.IO.File.ReadAllText(scratch);
        var again = new List<PlayerSettingsProblem>();
        PlayerSettings twice = PlayerSettingsFile.Load(scratch, again);
        _settingsPath = pathWas;
        _settings = settingsWas;
        System.IO.File.Delete(scratch);
        if (!written.Contains("\"version\": 2", StringComparison.Ordinal) || twice.UiScalePercent != 100 || twice.MigratedFrom is not null || again.Count > 0)
        {
            faults.Add($"written back the file reads {twice.UiScalePercent}, brought from {twice.MigratedFrom}, {again.Count} problem(s), version 2 {written.Contains("\"version\": 2", StringComparison.Ordinal)}");
        }

        // ---- applied, it draws at 0.75 and the dial stops at its ends ----
        ApplySettings(v1);
        if (!Mathf.IsEqualApprox(_uiScale, 0.75f))
        {
            faults.Add($"applied, a version-1 75 draws at {_uiScale:F3}");
        }

        SetUiScale(PlayerSettings.LargestUiScalePercent + PlayerSettings.UiScaleStep);
        int top = _uiScalePercent;
        SetUiScale(PlayerSettings.SmallestUiScalePercent - PlayerSettings.UiScaleStep);
        int bottom = _uiScalePercent;
        if (top != 150 || bottom != 75)
        {
            faults.Add($"the dial runs {bottom}–{top}, not 75–150");
        }

        ApplySettings(founding);
        ArrangeDefaults();
        if (!Mathf.IsEqualApprox(_uiScale, drawnWas))
        {
            faults.Add("the probe did not put the dial back");
        }

        return faults.Count == 0
            ? $"[widths] ui scale: ✅ opens at 100% drawn at 0.75; a version-1 75 reads 100 at 0.75, 55 → 75 and 115 → 150; its "
              + $"{RosterTitle} forgets shown and keeps its fold and place; written back as version 2, read again unmoved; the dial runs 75–150"
            : $"[widths] ui scale: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ Every setting goes out and comes back as it went — <b>a probe line</b> (§8, view guards 1–2).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Posed twice. First everything but places: every tick flipped, the dial at 100, Routes on all,
    /// every window the player can switch flipped and every titled window rolled up — through a scratch
    /// file, applied, captured back. Then places: every window on screen moved, on both sides, at 90 %,
    /// and read back off where it is actually drawn, to the pixel. <b>What this catches is a tick or a
    /// window that apply or capture forgets</b>, and place arithmetic that does not invert.
    /// </para>
    /// <para>
    /// Finally the founding's own capture is applied and must come back, and the windows are arranged
    /// again — the probe ends where it started.
    /// </para>
    /// </remarks>
    /// <summary>
    /// The probe's <c>well coverage:</c> line (D1022, Joe: <i>"it should be off by default and only the user should toggle it on"</i>):
    /// the row's default is off, the tick is built off, no ring is drawn while it is off, ticked it rings every standing well, and
    /// unticked they go — the tick's own <c>Toggled</c>, not the map's switch. A well is posed if the founding has none, and taken away.
    /// </summary>
    private string TheWellCoverageIsThePlayersAlone()
    {
        var faults = new List<string>();
        SimWorld world = _loop.World;
        if (TickRow(WellCoverageToggle).Default)
        {
            faults.Add("its row is on by default");
        }

        if (_viewToggles.Find(t => t.Key == WellCoverageToggle) is not (_, _, CheckBox box, _))
        {
            return "[widths] well coverage: ⛔ no tick in Settings";
        }

        bool was = box.ButtonPressed;
        if (was)
        {
            faults.Add("the tick was built on");
        }

        Well? posed = null;
        if (!world.Wells.Any(w => !w.Closed))
        {
            posed = new Well { Position = Point.CentreOf(world.Map.FoundingSite), Name = "the probe's well", Kind = BuildingKind.Well };
            world.Wells.Add(posed);
        }

        int standing = world.Wells.Count(w => !w.Closed);
        try
        {
            box.ButtonPressed = false;
            int off = _map.WellRings().Count;
            box.ButtonPressed = true;
            int on = _map.WellRings().Count;
            box.ButtonPressed = false;
            int offAgain = _map.WellRings().Count;
            if (off != 0 || offAgain != 0)
            {
                faults.Add($"{off} rings off, {offAgain} off again");
            }

            if (on != standing)
            {
                faults.Add($"{on} rings ticked for {standing} standing wells");
            }
        }
        finally
        {
            box.ButtonPressed = was;
            if (posed is not null)
            {
                world.Wells.Remove(posed);
            }
        }

        return faults.Count == 0
            ? $"[widths] well coverage: ✅ off by default and built off; no ring while off, {standing} ticked (every standing well), none unticked"
            : $"[widths] well coverage: ⛔ {string.Join("; ", faults)}";
    }

    private string TheSettingsComeBackAsTheyWent()
    {
        var faults = new List<string>();
        if (_settingsPath is not null)
        {
            faults.Add($"the probe read the player's settings ({_settingsPath})");
        }

        PlayerSettings founding = CaptureSettings();

        // ⛔⛔ THE POSE COMES FROM THE REGISTRIES, NEVER FROM THE CAPTURE (D419's trap, paid again in
        // D505). The first draft flipped `founding.Toggles` — so a tick the capture forgot was missing
        // from the pose too, and the round trip agreed with itself: that mutant scored ZERO. The truth
        // is what the screen has (`_viewToggles`, `_titled`); the claim is what the capture says.
        foreach ((string key, _, _, _) in _viewToggles)
        {
            if (!founding.Toggles.ContainsKey(key))
            {
                faults.Add($"the capture forgets the {key} tick");
            }
        }

        if (!founding.Toggles.ContainsKey(PathsToggle))
        {
            faults.Add($"the capture forgets the {PathsToggle} overlay");
        }

        foreach (TitledPanel titled in _titled)
        {
            if (!founding.Windows.ContainsKey(titled.Title))
            {
                faults.Add($"the capture forgets the {titled.Title} window");
            }
        }

        // ---- everything but places ----
        var toggles = new Dictionary<string, bool>(StringComparer.Ordinal) { [PathsToggle] = !_map.WearShown };
        foreach ((string key, _, CheckBox box, _) in _viewToggles)
        {
            toggles[key] = !box.ButtonPressed;
        }

        var windows = new Dictionary<string, WindowPrefs>(StringComparer.Ordinal);
        foreach (TitledPanel titled in _titled)
        {
            bool? shown = WindowOf(titled.Panel) is ShellWindow window
                ? (GatedByTheVillage(titled.Panel) ? window.Wanted : !window.Wanted)
                : null;
            windows[titled.Title] = new WindowPrefs(shown, titled.Header is null ? null : false, null);
        }

        PlayerSettings posed = founding with
        {
            UiScalePercent = 100,
            Routes = PlayerSettings.RoutesLevels[^1],
            RosterSort = PlayerSettings.RosterSorts[^1],
            ProfessionsSort = PlayerSettings.ProfessionsSorts[^1],
            BuildingsSort = PlayerSettings.BuildingsSorts[^1],
            Toggles = toggles,
            Windows = windows,
        };

        string scratch = ProjectSettings.GlobalizePath("user://probe-settings.json");
        var problems = new List<PlayerSettingsProblem>();
        PlayerSettingsFile.Save(scratch, posed);
        PlayerSettings read = PlayerSettingsFile.Load(scratch, problems);
        System.IO.File.Delete(scratch);

        faults.AddRange(problems.Select(p => $"the scratch file said: {p.Sentence}"));
        Compare("the file", posed, read, faults);

        ApplySettings(read);
        Compare("on screen", posed, CaptureSettings(), faults);

        // ---- places, on both sides, read back off the screen: with Professions shown, then with People in its place, for the two are
        // one window with tabs (A581) and only one of them is on the screen at a time ----
        ApplySettings(founding);
        var tried = new SortedSet<string>(StringComparer.Ordinal);
        ShellWindow work = WindowOf(_professionsPanel)!, people = WindowOf(_rosterPanel)!;
        bool workWas = work.Wanted, peopleWas = people.Wanted;
        foreach (bool showPeople in new[] { false, true })
        {
            SetShown(people, showPeople);
            SetShown(work, !showPeople);
            PlaceAndReadBack();
        }

        SetShown(people, peopleWas);
        SetShown(work, workWas);
        string[] mustBeTried = { "People", "Professions", "Village log" };
        if (mustBeTried.Where(t => !tried.Contains(t)).ToList() is { Count: > 0 } untried)
        {
            faults.Add($"{string.Join(", ", untried)} never placed: only {string.Join(", ", tried)} on screen");
        }

        void PlaceAndReadBack()
        {
            PlayerSettings asShown = CaptureSettings();
            var placed = new Dictionary<string, WindowPrefs>(asShown.Windows, StringComparer.Ordinal);
            var onScreen = _titled.Where(t => t.Panel.Visible && t.Panel.Size.Y > 0f).ToList();
            for (int i = 0; i < onScreen.Count; i++)
            {
                TitledPanel titled = onScreen[i];
                var place = new WindowPlace(titled.Right ? PlayerSettings.RightSide : PlayerSettings.LeftSide, 40 + (i * 10), 120 + (i * 20));
                placed[titled.Title] = placed.TryGetValue(titled.Title, out WindowPrefs? was)
                    ? was with { Place = place }
                    : new WindowPrefs(null, null, place);
            }

            // ⚠️ At 90, not 100: at 100 a drawn width WAS the laid-out width, and a place that forgot the
            // scale would come back right anyway. Measured: that mutant scored zero at 100. (Since A213 100 draws at 0.75 and
            // 133⅓ would be the blind one — off the dial's steps, so no pose can land on it.)
            PlayerSettings places = asShown with { UiScalePercent = 90, Windows = placed };
            ApplySettings(places);
            PlaceWhatThePlayerPlaced();
            Compare("placed", places, CaptureSettings(), faults);

            foreach (TitledPanel titled in onScreen)
            {
                WindowPlace wanted = places.Windows[titled.Title].Place!;
                WindowPlace drawn = PlaceOf(titled);
                if (drawn.Side != wanted.Side || Math.Abs(drawn.X - wanted.X) > 1 || Math.Abs(drawn.Y - wanted.Y) > 1)
                {
                    faults.Add($"{titled.Title} was put at {wanted} and is drawn at {drawn}");
                }
            }

            if (_placeWhenShown.Count(p => p.Visible) is > 0 and int waiting)
            {
                faults.Add($"{waiting} shown window(s) still waiting to be placed");
            }

            tried.UnionWith(onScreen.Select(t => t.Title));
        }

        // ---- a renamed window keeps what its old title remembered (D815: Lore was Tree), and is written under the new ----
        var former = new Dictionary<string, WindowPrefs>(founding.Windows, StringComparer.Ordinal);
        former.Remove(LoreTitle);
        bool openWas = _titled.First(t => t.Title == LoreTitle).Header!.ButtonPressed;
        former["Tree"] = new WindowPrefs(null, !openWas, null);

        // ⚠️ As the file was READ, not only applied: a capture starts from the file it read (`_settings`), and a file that
        // remembers Tree is the case that must not write Tree back. Applied alone, the drop had nothing to drop (scored zero).
        PlayerSettings readWas = _settings;
        _settings = founding with { Windows = former };
        ApplySettings(_settings);
        if (_titled.First(t => t.Title == LoreTitle).Header!.ButtonPressed == openWas)
        {
            faults.Add($"{LoreTitle} did not take the fold its old title, Tree, remembered");
        }

        PlayerSettings renamed = CaptureSettings();
        _settings = readWas;
        if (renamed.Windows.ContainsKey("Tree") || !renamed.Windows.ContainsKey(LoreTitle))
        {
            faults.Add($"written back, the file keeps Tree ({renamed.Windows.ContainsKey("Tree")}) or lacks {LoreTitle}");
        }

        // ---- and back ----
        ApplySettings(founding);
        Compare("restored", founding, CaptureSettings(), faults);
        ArrangeDefaults();

        return faults.Count == 0
            ? $"[widths] settings: ✅ the player's file not read; {toggles.Count} toggles, {windows.Count} windows, the dial and "
                + $"Routes and the roster's order through a file and back; {tried.Count} windows ({string.Join(", ", tried)}) placed on both sides and drawn where they were put; "
                + $"{LoreTitle} reads what Tree remembered and is written as {LoreTitle}"
            : $"[widths] settings: ⛔ {string.Join("; ", faults)}";

        static void Compare(string where, PlayerSettings wanted, PlayerSettings got, List<string> faults)
        {
            string[] want = wanted.ToJson().Split('\n');
            string[] have = got.ToJson().Split('\n');
            if (want.SequenceEqual(have))
            {
                return;
            }

            // Named by the object the first difference is in, so *"open": false* says which window.
            string first = $"{want.Length} lines ≠ {have.Length}";
            string within = string.Empty;
            for (int i = 0; i < Math.Min(want.Length, have.Length); i++)
            {
                if (want[i] != have[i])
                {
                    first = $"{within}{want[i].Trim()} ≠ {have[i].Trim()}";
                    break;
                }

                if (want[i].TrimEnd().EndsWith('{'))
                {
                    within = want[i].Trim().TrimEnd('{').Trim() + " ";
                }
            }

            faults.Add($"{where}: {first}");
        }
    }
}

/// <summary>One tick the player sets (A180): the key it is remembered by, its words, its default, and the title's heading for it.</summary>
internal sealed record PlayerTick(string Key, string Label, bool Default, string Group);
