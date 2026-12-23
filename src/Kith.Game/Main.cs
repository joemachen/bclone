using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// The Phase 1 view: watch a village, and be able to ask any villager why.
/// </summary>
/// <remarks>
/// <para>
/// Reads sim state, never writes it (DESIGN.md §3). The only thing it does to the
/// simulation is decide how many ticks to run.
/// </para>
/// <para>
/// The layout is built around the phase's Success Test — <em>watching twelve
/// villagers is still legible</em>. So the roster is always visible and one click
/// gives a full account of a person: what they are doing, why they hold that job,
/// who they live with. The reason strings exist in the sim either way; this is where
/// they become legibility for a player rather than a test assertion.
/// </para>
/// </remarks>
public partial class Main : Control
{
    /// <summary>The ENTRIES the village log keeps when it trims; it trims at twice this many (D807 — entries, not wrapped lines).</summary>
    private const int MaxLogLines = 400;

    /// <summary>How many times the village log has trimmed itself — the probe's count (D807).</summary>
    private int _logTrims;

    /// <summary>
    /// How many idle workplaces to name before falling back to a count.
    /// </summary>
    /// <remarks>
    /// The alert wraps inside a floating panel now, so this is about how much a person
    /// wants to read rather than about what fits on a line. Four names, then a count —
    /// a player told the village is short of hands does not need the full inventory to
    /// act on it.
    /// </remarks>

    private SimLoop _loop = null!;
    private FixedTimestepDriver _driver = null!;
    private InMemoryLogSink _sink = null!;

    /// <summary>The full audit trail on disk — everything down to DEBUG.</summary>
    private FileLogSink _audit = null!;
    private string _logPath = string.Empty;

    private string _configSource = string.Empty;

    /// <summary>Which build this is, read off the assembly rather than typed anywhere.</summary>
    /// <remarks>
    /// <b>It comes from the <c>VERSION</c> file by way of <c>Directory.Build.props</c></b>, so
    /// there is one number and no second place to forget to update — which is the whole point of
    /// METHODOLOGY §5's "single source of version truth", and was not true of it until now.
    /// `VersionTests` fails the build if the wiring ever comes undone.
    /// </remarks>
    private static string BuildVersion
    {
        get
        {
            System.Version? v = typeof(Main).Assembly.GetName().Version;
            return v is null ? "?" : $"v{v.Major}.{v.Minor}.{v.Build}";
        }
    }

    private Label _clockLabel = null!;
    private Label _seedLabel = null!;
    private Label _speedLabel = null!;
    private Tree _roster = null!;
    private RichTextLabel _inspector = null!;
    private PanelContainer _whatsHerePanel = null!;
    private RichTextLabel _villageLog = null!;
    private VillageMap _map = null!;

    private Button _detailButton = null!;
    private Button _wearButton = null!;

    private int _renderedLogEntries;
    private int _selectedVillagerId;

    /// <summary>
    /// The tile the player last clicked, when they clicked a building rather than
    /// picking a villager off the roster.
    /// </summary>
    /// <remarks>
    /// <b>Mutually exclusive with <see cref="_selectedVillagerId"/> on purpose.</b> One
    /// panel answers "what is that?", so there is exactly one thing selected at a time
    /// and no question about which of two selections the panel is describing.
    /// </remarks>
    private GridPos? _selectedTile;

    private MapDetail _detail = MapDetail.Selected;

    public override void _Ready()
    {
        SimConfig config = ConfigLocator.LoadOrDefault(out _configSource);

        // ⭐ THE PLAYER'S SETTINGS FIRST (D504): the UI size and the new-game screen's rows are needed
        // before anything is built. Under the probe nothing is read (`settings-persistence.md §7`).
        ReadTheSettings();

        // ⭐ THE TITLE FIRST (D516, `title-and-pause.md`) — or, after a Load… from the pause screen reloaded the
        // scene, straight into the save the player picked (§6). Under the probe the title is measured, then it
        // presses New village, and the new-game screen is measured and founds the config's own valley (D479), so
        // every probe line after it reads the village it always has.
        if (TakeTheSaveToOpen() is (string copy, string chosen))
        {
            OpenTheVillage(config, copy, chosen);
            return;
        }

        // A frame sample (D528) passes the title by and founds the config's valley, as the probe does.
        if (FrameSampleSeconds > 0d)
        {
            StartTheFrameSample(config);
            return;
        }

        ShowTheTitle(config);
    }

    /// <summary>The title screen, until the player leaves it; then <c>null</c>.</summary>
    private TitleScreen? _title;

    /// <summary>The title, over the saves on disk (§3). Each button raises an event and Main acts on it.</summary>
    private void ShowTheTitle(SimConfig config)
    {
        // ⭐ The window as the player left it, from the title on (A180): it used to wait for a village's Settings to be built.
        SetFullScreen(TickValue(FullScreenToggle));
        _title = new TitleScreen(config, TheSavesOnDisk(config), BuildVersion, TheTitlesSettings());
        _title.LoadAsked += path => OpenTheVillage(config, path);
        _title.NewVillageAsked += () =>
        {
            CloseTheTitle();
            ShowTheNewGameScreen(config);
        };
        _title.QuitAsked += () => GetTree().Quit();
        AddChild(_title);
    }

    private void CloseTheTitle()
    {
        if (_title is not null)
        {
            RemoveChild(_title);
            _title.QueueFree();
            _title = null;
        }
    }

    /// <summary>The new-game screen (D479), with Back to the title (D516).</summary>
    private void ShowTheNewGameScreen(SimConfig config)
    {
        _newGame = new NewGameScreen(config, _settings.NewGameRows, _settingsProblems);
        _newGame.Founded += FoundTheVillage;
        _newGame.BackAsked += () =>
        {
            CloseTheNewGameScreen();
            ShowTheTitle(config);
        };
        AddChild(_newGame);
    }

    /// <summary>The new-game screen, until the village is founded; then <c>null</c>.</summary>
    private NewGameScreen? _newGame;

    /// <summary>The share code that names this run's valley — beside the seed wherever a bug report looks.</summary>
    private string _shareCode = string.Empty;

    /// <summary>
    /// Found the village the new-game screen chose: the log sinks, the world, the driver and the
    /// whole UI — what <c>_Ready</c> did before there was a screen.
    /// </summary>
    private void FoundTheVillage(SimConfig config, string shareCode, IReadOnlyDictionary<string, string> rows)
    {
        _shareCode = shareCode;
        CloseTheNewGameScreen();
        CompositeLogSink sinks = OpenTheLogs();

        _loop = SimFactory.CreatePhase0(config, sinks);
        _loop.World.Log(LogLevel.Info, "shell", $"Founded from the new-game screen: {shareCode} (seed {_loop.World.Seed}).");
        TellTheLogAboutTheSettings();
        RememberTheValley(rows);
        StartTheVillage(sinks);
    }

    private void CloseTheNewGameScreen()
    {
        if (_newGame is not null)
        {
            RemoveChild(_newGame);
            _newGame.QueueFree();
            _newGame = null;
        }
    }

    /// <summary>The driver, the saves' folder and the whole UI, over <see cref="_loop"/> — a village founded or loaded.</summary>
    private void StartTheVillage(CompositeLogSink sinks)
    {
        _driver = new FixedTimestepDriver(_loop.World.Config, sinks);
        BeginSaving();
        FamilyShields.Use(_loop.World.Config);
        BuildUi();
        ApplySettings(_settings);
        _settingsLive = true;
        Refresh();
    }

    /// <summary>The village log on screen and the audit file — opened before the world, which logs as it is made.</summary>
    private CompositeLogSink OpenTheLogs()
    {
        // TWO SINKS, WANTING DIFFERENT THINGS.
        //
        // The village log on screen is the story (D8) and stays at INFO — six hundred
        // foraging trips would bury the handful of lines that carry it (D9). The file
        // takes everything down to DEBUG so a run can be audited afterwards: every
        // state change, every load carried, every job and every refusal, tick-stamped.
        //
        // The wall-clock filename is a filesystem concern and never enters the sim,
        // which is why FileLogSink takes the name rather than reading a clock —
        // Kith.Sim is not allowed to know what time it is (BannedSymbols.txt).
        _sink = new InMemoryLogSink(LogLevel.Info);

        // ⚠️ NOTHING PRUNES THESE, AND THEY ARE THE LARGEST THING IN THE REPOSITORY DIRECTORY
        // (measured 2026-08-28: 235 files, **159 MB**, one of them 24 MB, against 5.5 MB of
        // tracked source). Every launch writes a new unbounded DEBUG file; there is no cap, no
        // rotation and no delete path here or in `FileLogSink`.
        //
        // ⛔ **Do not "fix" this by lowering the level or capping the file.** The audit trail at
        // full DEBUG is how D236 was found — the bug that had stopped the village working in
        // Year 3 was invisible in the code and obvious in a histogram of state transitions per
        // year. **A truncated log would have hidden it.**
        //
        // ⭐ The right cure is housekeeping, not a smaller log: delete old ones periodically and
        // keep the recent ones. Pruned by hand on 2026-08-28 to everything from 2026-08-26
        // onward (159 MB → 16 MB), deliberately keeping Joe's Year-44 session because it is the
        // evidence D236 rests on.
        string logDirectory = System.IO.Path.Combine(
            System.IO.Directory.GetCurrentDirectory(), "logs");
        string logPath = System.IO.Path.Combine(
            logDirectory, $"Kith-{System.DateTime.Now:yyyyMMdd-HHmmss}.log");

        _audit = new FileLogSink(logPath, LogLevel.Debug, alsoConsole: false);
        _logPath = logPath;

        return new CompositeLogSink(_sink, _audit);
    }

    // ⛔ THE SCREENSHOT HOOK IS DELETED, NOT FIXED (D160, Joe's call). `KITH_SCREENSHOT` and
    // `KITH_SCREENSHOT_YEARS` fast-forwarded an *unattended* founding and then photographed
    // it — and since D110 an unattended founding raises nothing, so the hook had been
    // photographing a dead valley ever since. D143 then made that correct rather than broken:
    // an unattended village is supposed to die out.
    //
    // Teaching the harness to play the opening would mean moving `PlayTheOpening` out of the
    // test project and into shipped code, which is a real cost for a convenience.
    //
    // ⚠️ THIS REOPENS D11'S WARNING RATHER THAN ANSWERING IT: `src/Kith.Game` now has no
    // automated verification of any kind. Looking at it is the verification, and Joe's eyes are
    // the test.

    public override void _Process(double delta)
    {
        if (_title is not null)
        {
            ProbeTheTitle();
            return;
        }

        if (_newGame is not null)
        {
            ProbeTheNewGameScreen();
            return;
        }

        // ⭐⭐ THE WHOLE FRAME (D528): the frame before this one closes now — its gap, and what it did.
        // Joe saw every founder skip in the same instant, which is a frame, not a villager (`FrameWatch`).
        TheFrameBegins();

        // The single wall-clock read in the entire program.
        int ticks = _driver.Advance(delta, _loop.World.Tick);
        if (ticks > 0 && !_halted)
        {
            ulong firstTick = _loop.World.Tick;

            // ⭐⭐ HOW MANY TICKS LANDED IN ONE FRAME, AND HOW LONG THEY TOOK (D402, the D395
            // investigation: *"villagers (and forest animals) skip a tile at the start of a day"*,
            // and Joe again on 2026-09-22: *"it feels like villagers appear at the market — the
            // skipping has gotten worse"*). **Instrument before touching anything**, because the
            // hypothesis and the cause are different things: a frame that steps two ticks moves
            // everybody two ticks' worth while the view interpolates ONE frame of it
            // (`VillageMap.AdvanceInterpolation` reads *the previous frame*, not the previous
            // tick), and that reads on screen exactly as a skip.
            //
            // ⚠️ `Stopwatch` is a wall-clock read and is deliberately the ONLY other one: it is
            // the view's, never the sim's, and nothing it produces reaches `SimWorld`.
            long before = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                StepAndAutosave(ticks);
            }
            catch (SimSystemException fault)
            {
                HaltTheVillage(fault);
            }

            double spent = (System.Diagnostics.Stopwatch.GetTimestamp() - before)
                * 1000.0 / System.Diagnostics.Stopwatch.Frequency;

            _ticksThisFrame = ticks;
            _framesStepped++;
            if (ticks > 1)
            {
                _framesThatCaughtUp++;
                _mostTicksInAFrame = System.Math.Max(_mostTicksInAFrame, ticks);
            }

            _slowestStepMs = System.Math.Max(_slowestStepMs, spent);
            _frameWatch.Stepped(ticks, firstTick, spent, _loop.World.Config.TicksPerDay, _loop.World.Config.TicksPerSeason);
        }

        long refreshStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        if (TheWordsAreDue(ticks, _handsOn, _framesUnread) || ProbingTheWidths)
        {
            _framesUnread = 0;
            Refresh();
        }
        else
        {
            _framesUnread++;
            RefreshTheMapAlone();
        }

        _handsOn = System.Math.Max(0, _handsOn - 1);
        _frameWatch.Refreshed(System.Diagnostics.Stopwatch.GetElapsedTime(refreshStarted).TotalMilliseconds);

        WriteTheSettingsIfChanged();
        ProbeColumnWidths();
        EndTheFrameSampleWhenDue();
    }

    /// <summary>
    /// ⭐⭐ The error boundary — <b>what the game does when a tick throws</b> (D364,
    /// `tick-loop.md §5d`, the shell's first piece).
    /// </summary>
    /// <remarks>
    /// <para>
    /// For a week `gridless.md §10` carried the question: four things throw from inside a tick and
    /// nothing caught any of them — a throw took the process down and the village with it, with
    /// nothing on screen to say why. Now: the driver pauses and refuses every speed key from here
    /// on; the village log gets one line in the death colour that says which system failed, when
    /// in the village's own calendar, and where the log file and the seed are; the full exception
    /// goes to Godot's error stream; and the view keeps drawing the last state so every panel still
    /// reads. It does not crash, and it does not quietly carry on — a half-run tick is not a state
    /// anyone can resume from (`SimLoop.Fault`).
    /// </para>
    /// <para>
    /// ⚠️ Not a recovery. Save/load is its own shell piece and will want this same door for a
    /// corrupt file.
    /// </para>
    /// </remarks>
    private void HaltTheVillage(SimSystemException fault)
    {
        _halted = true;
        _driver.SpeedMultiplier = 0.0;
        _speedLabel.Text = "STOPPED";
        _speedLabel.Visible = true;

        string sentence = TheVillageStoppedBecause(fault);
        _villageLog.AppendText(
            $"[color=#{ColourOf(LogCategory.Death).ToRgba32():x8}][b]⛔ {sentence.Replace("[", "[lb]", StringComparison.Ordinal)}[/b][/color]\n");
        GD.PushError($"{sentence}\n{fault}");
    }

    /// <summary>The one sentence the player reads when the village stops — the calendar, the system, the cause, and where to look.</summary>
    private string TheVillageStoppedBecause(SimSystemException fault)
    {
        SimClock when = SimClock.FromTick(fault.Tick, _loop.World.Config);
        Exception cause = fault.InnerException ?? fault;
        return $"The village stopped: system '{fault.SystemName}' failed at tick {fault.Tick:N0}, "
            + $"{when.SeasonAndYear()} — {cause.GetType().Name}: {cause.Message.TrimEnd('.')}. Nothing more will "
            + $"happen. This is a bug; the log at {_logPath} has the details, and the valley is {_shareCode} (seed {_loop.World.Seed}).";
    }

    private bool _halted;

    /// <summary>
    /// ⭐ Measure the new-game screen, then found the config's own valley (D479, guard §8.9) — off
    /// unless <c>KITH_PROBE_WIDTHS</c> is set.
    /// </summary>
    /// <remarks>
    /// The screen's right column must fit 1280 with the longest refusal it can say showing and the
    /// longest stats line under the preview (every row at its widest — the pose a snapshot caught
    /// pushing the column off the screen), and the preview must have baked a valley. Then the config's valley is founded with the screen's
    /// defaults — not the dice — so every probe line after this one reads the village it always has.
    /// </remarks>
    private void ProbeTheNewGameScreen()
    {
        if (_newGame is null || System.Environment.GetEnvironmentVariable("KITH_PROBE_WIDTHS") is null)
        {
            return;
        }

        if (++_newGameProbeFrames == 4)
        {
            _newGameAsOpened = _newGame.StripFaults(); // A152: the strip as Joe first sees it, before any pose re-lays it
        }

        if (_newGameProbeFrames == 5)
        {
            _newGame.PoseTheLongestStats();
            _newGame.PoseTheLongestRefusal();
            _newGame.PoseTheSmallestWindow(); // A147: the footer pinned at 1280 x 720
        }

        if (_newGameProbeFrames < 20)
        {
            return;
        }

        // Past the first bake's warm-up: what a player waits for after letting go of a slider.
        _newGame.BakeAgain();
        _newGame.BakeAgain();
        double settled = _newGame.LastBakeMs;

        var faults = new List<string>();
        Control column = _newGame.Column;
        float wants = column.GetCombinedMinimumSize().X;

        // ⛔ WHERE THE COLUMN ENDS, NOT HOW WIDE IT IS. The first pose of this line asked the column's
        // width and the screen's minimum, and scored ZERO against the bug it was written for: a stats
        // line that will not wrap pushes the column off the right edge at its full 400px, and a plain
        // `Control` root reports no minimum of its children's. The right edge is the claim.
        float ends = column.GetGlobalRect().End.X;
        if (ends > Size.X + 0.5f)
        {
            faults.Add($"the column ends at {ends:F0}px of a {Size.X:F0}px window");
        }

        if (column.Size.X + 0.5f < wants)
        {
            faults.Add($"the column has {column.Size.X:F0}px and wants {wants:F0}");
        }

        if (!_newGame.HasAPreview)
        {
            faults.Add("the preview has no valley on it");
        }

        faults.AddRange(_newGameAsOpened.Select(f => "as it opened, " + f));
        faults.AddRange(_newGame.ScreenFaults()); // A148-A149: footer, ring, panel, seed box (new-game-screen.md §12.7)

        GD.Print(faults.Count == 0
            ? $"[widths] new game: ✅ the column wants {wants:F0}px and has {column.Size.X:F0}, the longest refusal showing; "
                + $"the preview bakes in {settled:F0} ms ({_newGame.SlowestBakeMs:F0} the first time)"
            : $"[widths] new game: ❌ {string.Join("; ", faults)}");

        SimConfig config = ConfigLocator.LoadOrDefault(out _);
        NewGameSettings defaults = NewGame.Defaults(config, config.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture));
        FoundTheVillage(NewGame.Apply(config, defaults), NewGame.ShareCode(config, defaults), defaults.Values);
    }

    private int _newGameProbeFrames;
    private IReadOnlyList<string> _newGameAsOpened = [];

    /// <summary>
    /// ⭐ The probe's <c>title:</c> line (`title-and-pause.md §8`): the title as the probe meets it — no saves, so a
    /// rolled valley behind it, the band inside the window, and the parchment panel's own checks (A180,
    /// <see cref="TitleScreen.WhatTheTitleHolds"/>) on it and on a title posed over a save —
    /// then it presses <i>New village</i> and the <c>new game:</c> line runs as it always has.
    /// </summary>
    private void ProbeTheTitle()
    {
        if (_title is null || !TheProbeIsRunning || ++_titleProbeFrames < 5)
        {
            return;
        }

        var faults = new List<string>();
        if (!_title.HasABackdrop)
        {
            faults.Add("the backdrop has no valley on it");
        }

        float ends = _title.Band.GetGlobalRect().End.X;
        if (ends > Size.X + 0.5f)
        {
            faults.Add($"the band ends at {ends:F0}px of a {Size.X:F0}px window");
        }

        // ⭐ The parchment panel (A180, `title-screen-art.md §2`): its checks are the title's own; the settings it moves while it
        // checks are put back, so the village founded next is the probe's as always.
        // ⚠️ In a `try`, as every art line is (A180's red-check: a Settings page missing its first group threw here, and the
        // probe died with no title line — a crash is never a red, so it scored nothing).
        PlayerSettings settingsWere = _settings;
        try
        {
            faults.AddRange(_title.WhatTheTitleHolds());
        }
        catch (Exception e)
        {
            faults.Add($"the title's checks threw {e.GetType().Name}: {e.Message}");
        }

        _settings = settingsWere;

        // And a title over a save: a listing whose file does not open (the backdrop falls back to a rolled valley, as today) —
        // the grid's tick set away from its default first, so its Settings shows what the player left, not the default.
        _settings = _settings with { Toggles = new Dictionary<string, bool>(StringComparer.Ordinal) { ["grid"] = !TickRow("grid").Default } };
        var posed = new TitleScreen(
            _title.Config, new[] { new TitleScreen.SaveListing("user://probe-no-such.save", "A posed village — Year 1", null) }, BuildVersion, TheTitlesSettings());
        AddChild(posed);
        faults.AddRange(TitleScreen.WhatASavedTitleShows(posed));
        RemoveChild(posed);
        posed.QueueFree();
        _settings = settingsWere;

        GD.Print(faults.Count == 0
            ? $"[widths] title: ✅ {TitleScreen.GameName} over the four seasons, the band ends at {ends:F0}px; {TitleScreen.WhatTheTitleShowed}"
            : $"[widths] title: ❌ {string.Join("; ", faults)}");
        _title.PressNewVillage();
    }

    private int _titleProbeFrames;

    private static readonly bool ProbingTheWidths = System.Environment.GetEnvironmentVariable("KITH_PROBE_WIDTHS") is not null;

    /// <summary>Frames since the panels were last read afresh, and how many more to read them every frame after the player's hand moved.</summary>
    private int _framesUnread;
    private int _handsOn;

    /// <summary>How many frames a click, a key or a drag keeps the panels read every frame.</summary>
    internal const int HandsOnFrames = 20;

    /// <summary>The panels are read afresh at least this often while nothing has happened.</summary>
    internal const int FramesUnreadAtMost = 3;

    /// <summary>
    /// ⭐ Whether the panels' words are read again this frame (D1313, <c>view-speed.md §3</c>): always when the village has stepped or
    /// the player has just done something, and otherwise every fourth frame — at 10× four frames in five step nothing, and every
    /// figure, tooltip and button was asked of the world again in each.
    /// </summary>
    internal static bool TheWordsAreDue(int ticks, int handsOn, int framesUnread) =>
        ticks > 0 || handsOn > 0 || framesUnread >= FramesUnreadAtMost;

    /// <summary>When the panels are read again — a probe line (D1313).</summary>
    private string TheWordsAreReadWhenTheyAreDue()
    {
        bool stepped = TheWordsAreDue(1, 0, 0), touched = TheWordsAreDue(0, 1, 0);
        int unread = 0;
        while (unread < 100 && !TheWordsAreDue(0, 0, unread))
        {
            unread++;
        }

        int was = _handsOn;
        _handsOn = 0;
        NoteTheHand(new InputEventMouseMotion());
        int passing = _handsOn;
        NoteTheHand(new InputEventMouseMotion { ButtonMask = MouseButtonMask.Left });
        int dragging = _handsOn;
        _handsOn = 0;
        NoteTheHand(new InputEventKey());
        int typing = _handsOn;
        _handsOn = was;
        return stepped && touched && unread == FramesUnreadAtMost && passing == 0 && dragging == HandsOnFrames && typing == HandsOnFrames
            ? $"[widths] the panels' words: ✅ read every frame the village steps or for {HandsOnFrames} after a click, a key or a drag, otherwise every {FramesUnreadAtMost + 1}th"
            : $"[widths] the panels' words: ⛔ on a step {stepped}, with a hand on {touched}, left {unread} frames, the mouse passing holds {passing}, dragging {dragging}, a key {typing} (want true, true, {FramesUnreadAtMost}, 0, {HandsOnFrames}, {HandsOnFrames})";
    }

    /// <summary>A click, a key, a wheel or a drag: anything but the mouse passing over.</summary>
    private void NoteTheHand(InputEvent given)
    {
        if (given is not InputEventMouseMotion { ButtonMask: 0 })
        {
            _handsOn = HandsOnFrames;
        }
    }

    /// <summary>
    /// Print what every control in the two panel columns is claiming as a minimum width,
    /// then quit. Off unless <c>KITH_PROBE_WIDTHS</c> is set.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE THIRD TIME THIS QUESTION HAS BEEN ASKED, SO IT STOPS BEING A THROWAWAY.</b>
    /// D149 wrote this probe by hand to find that <em>"six stock-limit rows at 438 held a
    /// column at 450"</em>; D169 wrote it again for Joe's *"how dumb the width of the windows
    /// on the right side of the screen are."* Both times the answer was invisible from the
    /// layout code, because <b>a column is never narrower than its widest child</b> —
    /// a column could hand a <see cref="ScrollContainer"/> whatever
    /// <c>Offset</c> it likes and Godot will overrule it.
    /// </para>
    /// <para>
    /// <b>⚠️ The inspector's rows are empty and hidden until something is selected</b>, so a
    /// probe of a fresh village would report them at nothing and miss the ones that matter.
    /// The second pass poses the longest sentence each row can really hold and asks what it
    /// would then want — which is the number that decides the column the moment the player
    /// clicks a building.
    /// </para>
    /// <para>
    /// Diagnostic output only: it never changes what the game does and it is not a hook with
    /// a side effect, which is the distinction D160 drew when it deleted the screenshot one.
    /// </para>
    /// </remarks>
    private void ProbeColumnWidths()
    {
        if (_probed || !ProbingTheWidths)
        {
            return;
        }

        // A few frames in, so the containers have been laid out at least once.
        if (++_probeFrames < 20)
        {
            // B3: What's here is opened eight frames early, after the default arrangement, so the
            // frames between fit and place it through the game's own path rather than the probe's.
            if (_probeFrames == 12)
            {
                _whatsHerePosedOn = PoseWhatsHere();
                PoseTheRosterOpen(true);
            }

            return;
        }

        _probed = true;

        GD.Print(
            $"[widths] window {Size.X:F0} x {Size.Y:F0}, the dial at {_uiScalePercent}%, drawn at {_uiScale * 100f:F0}%");
        GD.Print(WhatsHereOpensWhereItBelongs());

        ProbePanelWidths("at the founding");
        GD.Print(TheCardsHoldTheirShape());
        GD.Print(TheCardKeepsItsHeight());
        GD.Print(ACarcassIsNamedWhereItLies());
        GD.Print(TheDryYearIsOnTheStrip());
        GD.Print(TheBandWalksInAndWaits());
        GD.Print(TheCarterDrivesInAndLaysOutHisWares());
        GD.Print(TheFireBurnsAndTheMinstrelSings());
        GD.Print(TheBlightIsOnTheStrip());
        GD.Print(AFireIsOnTheCard());
        GD.Print(TheWearReadsTrue(_loop.World.Config));
        GD.Print(TheNomadsTickIsTheVillages());
        GD.Print(TheArrivalMomentShowsAtTheSlowDown());
        GD.Print(TheMomentSpeaksInParagraphs());
        GD.Print(TheAlertLeavesTheVillageAt1x());
        GD.Print(NothingUnlearnedIsOffered());
        GD.Print(TheMarketStallWaitsForTheLongWalk());
        GD.Print(ThePersonsCardHoldsItsShape());
        GD.Print(ThePersonPageOpens());
        GD.Print(TheVillagersHaveTheirPortraits());
        GD.Print(VillageMap.TheStonesArePicked());
        GD.Print(VillageMap.TheClothIsPicked());
        GD.Print(TheGoodsAreInGroups());
        GD.Print(TheChronicleOpens());
        GD.Print(TheCardSaysTheCoat());
        GD.Print(TheWoolWaitsOnTheFirstSheep());
        GD.Print(TheSchoolIsSaid());
        GD.Print(TheCardSaysTheCart());
        GD.Print(TheHouseTiersReadApart());
        GD.Print(ACounterIsStaffedFromItsCard());
        GD.Print(TheWaterIsOnTheCards());
        GD.Print(TheLettersAreOnTheCards());
        GD.Print(TheContentmentIsOnTheCard());
        GD.Print(TheEstablishedLineReads());
        GD.Print(TheLookIsOneDoor());
        GD.Print(TheOakLookIsWorn());
        GD.Print(TheWordsReadOnParchment());
        GD.Print(TheRubricMeansWrongAndLapisMeansOn());
        GD.Print(TheIconsArePainted());
        GD.Print(TheWorkshopSaysWhatItMakes());
        GD.Print(TheFarmSaysWhatItGrows());
        GD.Print(TheDropdownSaysWhatIsNew());
        GD.Print(TheTreeHoldsItsShape());
        GD.Print(TheBarsHoldTheirShape());
        GD.Print(TheStripKeepsItsTallest());
        GD.Print(TheZerosLeaveTheFront("at the founding"));
        GD.Print(TheFoodFigureIsTheVillages());
        GD.Print(TheRunwayIsTheSum());
        GD.Print(TheAmountsAreInLiningFigures());
        GD.Print(TheDevBarHoldsTheDebugTools());
        GD.Print(TheNightHolds());
        GD.Print(_map.TheHomesAreLit());
        GD.Print(TheLaborersAreCountedWhereJoeReadsThem());
        GD.Print(TheNumbersAddUpOnThePanel());
        GD.Print(TheWindowIsFullScreenByDefault());
        GD.Print(TheRetiredTicksStayOn());
        GD.Print(F5SavesAndF7SaysWhenThereIsNothing());
        GD.Print(AMetLimitIsMarkedOnTheBar());

        // ⭐⭐ THE TWO SELF-SCROLLING PANELS, MEASURED — because they are the two that can hold
        // their content correctly and draw NONE of it. Both were `size 288x0` for the life of
        // D306: an `ItemList` and a `ScrollFollowing` `RichTextLabel` each report a minimum
        // height of zero, so a `ScrollContainer` around either lays it out at nothing. **Joe saw
        // a blank roster beside "6 villagers in 2 households".** *A count beside a drawn height
        // is the only pair that can say this; neither number alone can.*
        ProbeASelfScroller("roster", _roster, _roster.GetRoot()?.GetChildCount() ?? 0, "items");
        GD.Print(TheRosterSortsAsAsked());
        GD.Print(TheProfessionsSortAsAsked());
        GD.Print(KinsLineIsWashed());
        GD.Print(TheBuildingsAreListed());
        PoseTheRosterOpen(false);
        GD.Print(TheBuildQueueReadsTheQueue());
        GD.Print(TheStoresFitTheScreen());
        GD.Print(TheHillsAreShadedAndSaid());
        GD.Print(TheHomeCardSaysTheShopWalk());
        GD.Print(AProfessionRowKeepsTheNumberItFinds());
        GD.Print(TheMarketCardStopsAtTheRoom());
        GD.Print(TheClaimedSeamIsStakedRound());
        ProbeASelfScroller("vlog", _villageLog, _villageLog.GetParsedText().Length, "chars");

        ProbeFolding();

        // ⛔ BEFORE `ProbeTheControlBar`, NOT AFTER, AND THE ORDER IS THE MEASUREMENT. That method
        // poses the bar with every button showing at once — 1657px, wider than the 1280 window —
        // and the restore does not shrink `Size.X` back within the same call. Asked afterwards,
        // this measured every sentence against 377 pixels the player does not have.
        GD.Print(_map.TheCentreOfATileDrawsWhereTheTileDoes());
        GD.Print(_map.AVillagerDrawsWhereTheyStand());
        GD.Print(VillageMap.TheCrowdDoesNotSkip());
        GD.Print(_map.PavingGlides());
        GD.Print(VillageMap.AMealIsSeen());
        GD.Print(_map.ACartIsSeen());
        GD.Print(VillageMap.DashesEnd());
        GD.Print(_map.TheNomadsWalkInFromTheEdge());
        GD.Print(_map.TheLeaversWalkOutToTheEdge());
        GD.Print(FrameWatch.SelfCheck());
        GD.Print(ZoneOutline.SelfCheck());
        GD.Print(ZoneOutline.AVillageSizedFillIsQuick());
        GD.Print(_map.ATracedOutlineLandsOnItsOwnRectangle());
        GD.Print(_map.TheGroundAloneRetracesAsAWholeTraceWould());
        GD.Print(ValleyTexture.SelfCheck(_loop.World));
        GD.Print(ValleyTexture.SeamsHugTheirTiles(_loop.World));
        GD.Print(_map.TheWatercolourHolds());
        GD.Print(_map.TheTopographyHolds(_viewToggles.Find(t => t.Key == "topography").Box, TickRow("topography").Default));
        GD.Print(_map.ThePaintedTreesHold());
        GD.Print(_map.TheSitesShowThroughTheCanopy());
        GD.Print(_map.TheFreeBuildingsWaitingAreDrawn());
        GD.Print(_map.TheDemolishFindsWhatIsDrawn());
        GD.Print(_map.TheDemolishTakesTheNearerDrawing());
        GD.Print(TheWellCoverageIsThePlayersAlone());
        GD.Print(TheHeapTagsAreThePlayers());
        GD.Print(TheFamiliesHaveTheirShields()); // D1318, `family-sigils.md §10`
        GD.Print(_map.ThePaintedDepositsHold());
        GD.Print(_map.ThePaintedCropsHold());
        GD.Print(_map.TheDryYearIsPainted());
        GD.Print(_map.TheFieldsFade());
        GD.Print(_map.TheBuildingsFade());
        GD.Print(_map.TheHillEdgesHold());
        GD.Print(_map.TheGreenGroundHolds());
        GD.Print(_map.ThePaintedPathsHold());
        GD.Print(_map.TheSnowfallHolds());
        GD.Print(_map.TheBirdsHold());       // A520, `skies.md §7`
        GD.Print(_map.TheFishJumpsHold());
        GD.Print(_map.ThePaintedBuildingsHold());
        GD.Print(_map.TheCemeteryHolds());
        GD.Print(_map.ThePaintedPeopleHold());
        GD.Print(_map.TheBuildingYardsHold());
        GD.Print(_map.TheShearingHolds());
        GD.Print(_map.TheRiverDrawnHolds());
        GD.Print(TheRiverKeepsTheGamesSpeed());
        SaveTheValleyBake();
        GD.Print(EveryTickSaysWhatTheMapIsActuallyDoing());
        GD.Print(EveryWindowHasItsWordAndOpensAsItShould());
        GD.Print(_map.TheTreesAreScatteredAndOverhang());
        GD.Print(_map.TheDepositsAreScatteredAndOverhang());
        GD.Print(_map.TheSceneryIsMeshed());
        GD.Print(_map.TheFacesAreWorked());
        GD.Print(_map.WhatIsKeptIsWhatItWas());                  // D1313, `view-speed.md §3`
        GD.Print(ValleyTexture.AFieldsYearRepaintsNothing(_loop.World));
        GD.Print(TheWordsAreReadWhenTheyAreDue());
        GD.Print(_map.AHeapAtADoorIsSeen());
        GD.Print(_map.EveryStoreShowsItsStock());
        GD.Print(_map.TheFieldsStayInsideTheirFences());

        ProbeTheControlBar();
        GD.Print(NoTwoFloatersMeet());
        GD.Print(TheMenuIsAFlyout());
        GD.Print(TheBuildCardsAreWired());
        GD.Print(WhatIsNewIsGoldUntilClicked());
        GD.Print(TheRedBrushIsOnTheBar());
        GD.Print(_map.TheSquareBrushTurns());
        GD.Print(_map.ABrushShowsWhatItPaints());
        GD.Print(TheAnnounceIsAHintNotALogLine());
        GD.Print(ShiftRSquaresTheGhost());
        GD.Print(ABridgeIsDraggedBankToBank());
        GD.Print(ARoadIsStakedWithTheBrush());
        ProbeTheProfessionsPanel();

        ProbeTheLogLines();

        // ⛔ AND THE PANELS AGAIN, TWELVE YEARS IN (D367). At the founding there are no heaps and
        // the larders are empty, so the first measurement cannot see the strings that used to
        // widen the Overview; this one can. The ground row under `more ▾` is posed as well, in
        // case the run happens to have nothing on the ground.
        Refresh();

        // ⭐ The live door (D573): that refresh is the first since the run, so the band that knocked in it must be
        // on the road now — and then swept away, so every line after reads as it did.
        GD.Print(TheArrivalsWalkedIn());
        _onTheGround.Text = "+1,234";
        ForceUpdateTransform();
        ProbePanelWidths("twelve years in, with heaps posed");
        GD.Print(TheZerosLeaveTheFront("twelve years in"));
        GD.Print(OnlyTheKnownTradesHaveRows("twelve years in"));

        // ⚠️ After the log probe, which is what runs the valley twelve years — asked before it the
        // line reads "0 worn tiles" and proves nothing (D358).
        GD.Print(_map.TheTrailNetworkReadsTheShapes());
        GD.Print(_map.TheTrailsLieOnTheGround());
        GD.Print(_map.ALaneThroughAFieldIsDrawn());

        // Asked again here (D419): the founding has only the cart, twelve years in the granaries and
        // warehouses stand — so the rule the draw obeys is read on every kind that exists.
        GD.Print(_map.EveryStoreShowsItsStock());

        // ⭐ And every window and card no taller than the game's window (D1262), twelve years in, when every kind that has a card stands.
        GD.Print(EveryWindowFitsTheGame());

        // ⭐ The fences (D712), twelve years in: whatever the village has built by now is counted.
        GD.Print(_map.FencesShowWhateverTheShading());

        // ⭐ The doors (`doors.md §12.6`), twelve years in, when every kind that has one stands.
        GD.Print(_map.EveryDoorIsDrawnOnItsWall());
        GD.Print(_map.TheGhostStartsTowardTheStore());
        GD.Print(_map.TheMoveIsAskedAndTurns(() => TheMoveQuestionShows));
        GD.Print(TheCallOffHoldsStill());
        GD.Print(TheBridgeAsksBeforeItIsSetInStone());
        GD.Print(ThePullDownAsksFirst());
        GD.Print(TheCardSaysWhereItsDoorIs());
        GD.Print(TheCardKeepsTheBuildingsHistory());
        GD.Print(TheCardSaysWhereSomethingWasFirstWorkedOut());
        GD.Print(TheSettingsComeBackAsTheyWent());
        GD.Print(TheDialsHundredIsWhatSeventyFiveWas());
        GD.Print(TheVillageSavesAndLoads());
        GD.Print(EverySaveAsksForThePicture());
        GD.Print(TheWordsGoUpBeforeAnotherOpens());
        GD.Print(ThePauseOpensAndCloses());
        GD.Print(SpaceIsPressedNotHeld());

        // Trade and the herd (D596): last but one, so the orders they set and clear disturb no other line.
        GD.Print(TheHerdGrazesItsPasture());
        GD.Print(ThePenHoldsItsBeasts());
        GD.Print(TheDroveWalksItsRoad());
        GD.Print(ThePostsWindowWorks());
        GD.Print(TheRegionIsSaid());
        GD.Print(TheRecordsAreKept());
        GD.Print(TheVillageTreeIsDrawn());
        GD.Print(_map.TheBoatSailsTheRiver());
        GD.Print(TheFenceIsDrawnAndItsButtonFollowsIt());

        // The grass lab (D629) is its own scene; posed here, freed at once, and the grass textures' import read back.
        GD.Print(GrassLab.SelfCheck(this));

        // Last of the lines, because it floods the village log (D807).
        GD.Print(TheLogTrimsOnceNotEveryFrame());
        ProbeTheErrorBoundary();
        GD.Print("[widths] done.");
        GetTree().Quit();
        return;

        static void ProbeASelfScroller(string tag, Control control, int held, string unit)
        {
            bool wrapped = control.GetParent()?.GetParent() is ScrollContainer;
            GD.Print(
                $"[widths] {tag}: {held} {unit}, drawn {control.Size.X:F0}x{control.Size.Y:F0}, "
                + $"min {control.GetCombinedMinimumSize().Y:F0}"
                + (control.Size.Y < 1f
                    ? "  ⛔ ZERO TALL — it holds its content and draws none of it"
                    : string.Empty)
                + (wrapped
                    ? "  ⛔ inside a ScrollContainer, which lays it out at its minimum"
                    : string.Empty));
        }
    }

    /// <summary>The control bar at the bottom, which the column probe never looked at.</summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ ADDED BECAUSE THE BAR BROKE TWICE IN ONE DAY AND THIS TOOL COULD NOT SEE IT</b>
    /// (2026-08-27). D169 built the probe for the columns and the inspector rows, and the bottom
    /// bar — the one part of the UI that <b>grows during play</b>, when the library button
    /// appears — was the part nothing measured.
    /// </para>
    /// <para>
    /// <b>⭐ It prints the two numbers whose disagreement IS the bug, for each row:</b> what the
    /// row's contents demand, and how much room the row actually has. Wider than the window is
    /// the first failure (buttons walk off the edge); a bar far narrower than the window is the
    /// second (a flow container with no width to wrap inside, stacking into a column). <b>Both
    /// are obvious here and neither is guessable from the layout code.</b>
    /// </para>
    /// </remarks>
    /// <summary>
    /// What the village log will actually render, run through the real markup and stripped of it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ KEPT BECAUSE IT EARNED ITS KEEP IN ONE RUN (2026-08-29).</b> Written as a throwaway
    /// to check the new timestamp column, it immediately printed
    /// <em>"Agnes is dangerously cold and is going in to get warm —"</em>: **taking the date off
    /// the end of a sentence that joined it with an em dash left the line hanging mid-thought.**
    /// No amount of reading <c>Stamped</c> would have shown that. *Print what the control will
    /// actually show before believing a string transform.*
    /// </para>
    /// <para>
    /// <b>⚠️ IT STEPS THE SIM, WHICH THE OTHER PROBES DELIBERATELY DO NOT.</b> A fresh village has
    /// three log lines and none of the interesting shapes, so a probe of tick zero would report
    /// almost nothing. **That is only acceptable because it runs LAST, one line before
    /// <c>GetTree().Quit()</c>** — nothing observes the world afterwards. ⛔ *If anything is ever
    /// added after this call, this has to move or stop stepping.*
    /// </para>
    /// <para>
    /// It goes through <see cref="LogMarkup"/> rather than reimplementing it, then strips the
    /// BBCode back off — so what it prints is what the panel would show, including the stamp, the
    /// stripping and the season lines that deliberately have no stamp.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Every docked panel's position and size — <b>and whether it has widened past the width it
    /// was given</b> (D367).
    /// </summary>
    /// <remarks>
    /// A panel's rect is a starting width, not a limit: Godot grows a Control to its children's
    /// minimum, so a Label with a long string in it is a wider panel. Joe: *"I hate how the size
    /// of the panels change when information updates."* The width a panel was given is
    /// <c>OffsetRight − OffsetLeft</c> (a drag moves all four offsets together); what it wants is
    /// its combined minimum. Called twice — at the founding, and twelve years in with heaps and
    /// larders posed — because the strings that widen a panel do not exist at tick zero.
    /// </remarks>

    private void ProbePanelWidths(string when)
    {
        // ⚠️ UNFOLDED, OR A FOLDED PANEL HIDES ITS WIDTH. A folded panel's contents are not
        // visible and do not count toward its minimum — the Professions window was folded at the
        // founding (until B1), and the first red check of this probe scored zero on it for exactly that.
        var wereOpen = new List<bool>(_headers.Count);
        foreach (Button header in _headers)
        {
            wereOpen.Add(header.ButtonPressed);
            header.ButtonPressed = true;
        }

        ForceUpdateTransform();

        int widened = 0;
        for (int i = 0; i < _docked.Count; i++)
        {
            (PanelContainer panel, bool right) = _docked[i];
            float given = panel.OffsetRight - panel.OffsetLeft;
            float wants = panel.GetCombinedMinimumSize().X;
            bool wide = wants > given + 1f;
            widened += wide ? 1 : 0;
            GD.Print(
                $"[widths] panel {(right ? "right" : "left ")} at "
                + $"({panel.Position.X:F0}, {panel.Position.Y:F0}) "
                + $"size {panel.Size.X:F0}x{panel.Size.Y:F0}"
                + (panel.Visible ? string.Empty : " (hidden)")
                + (wide ? $"  ⛔ widened to {wants:F0} from {given:F0}" : string.Empty));
        }

        for (int i = 0; i < _headers.Count; i++)
        {
            _headers[i].ButtonPressed = wereOpen[i];
        }

        // ⭐ AND THE TOP STRIP. Until D878 the question was "did it move between the two passes" (D378's fixed bar); since
        // the strip hides a good at zero its width moves by design (hud.md §6), so the question is the one its room asks —
        // does it stay inside the room before the right column (`StripRoom`), wrapping rather than widening.
        Vector2 bar = _topBar.GetCombinedMinimumSize();
        bool past = bar.X > StripRoom(Size.X) + 0.5f;
        widened += past ? 1 : 0;
        GD.Print(
            $"[widths] panel top   at ({_topBar.Position.X:F0}, {_topBar.Position.Y:F0}) "
            + $"size {_topBar.Size.X:F0}x{_topBar.Size.Y:F0}, wants {bar.X:F0}x{bar.Y:F0} of {StripRoom(Size.X):F0}"
            + (past ? "  ⛔ past its room before the right column" : string.Empty));

        GD.Print(widened == 0
            ? $"[widths] panels: ✅ none wider than it was given, {when}"
            : $"[widths] panels: ⛔ {widened} widened past the width they were given, {when}");
    }


    /// <summary>
    /// The top bars at their longest: every number posed at six figures and a sign, the clock
    /// line at a long date — and the bar must not move (D378).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The founding's numbers are one and two digits, so a bar measured there proves nothing
    /// about a cell without <see cref="Amount"/>'s trio — the same zero the first cards probe
    /// scored until a long name was posed (handoff trap 58). Posed instead: <c>+12,345</c> in
    /// every cell on the bar and in the popup, and a four-digit year with two-digit households.
    /// </para>
    /// <para>
    /// Also says where the bar ends against where the right column begins at the 1280 layout
    /// width, because a bar that runs under the minimap is a bar nobody can read.
    /// </para>
    /// </remarks>
    private string AMetLimitIsMarkedOnTheBar()
    {
        SimWorld world = _loop.World;
        int? was = world.StockLimits.For(Goods.Logs);
        (Goods _, Label mark) = _limitMarks.Find(m => m.Goods == Goods.Logs);
        if (mark is null)
        {
            return "[widths] limits: ⛔ logs have no ⚠ slot on the bar";
        }

        Refresh();
        string open = mark.Text;
        world.SetStockLimit(Goods.Logs, 0);
        Refresh();
        string met = mark.Text;
        string why = mark.TooltipText;
        world.SetStockLimit(Goods.Logs, was);
        Refresh();

        return met == "⚠" && why.Length > 0 && open.Length == 0 && mark.Text.Length == 0
            ? $"[widths] limits: ✅ a met log limit marks logs ⚠ and says \"{why}\"; unmet, the slot is empty"
            : $"[widths] limits: ⛔ logs read \"{open}\" unmet and \"{met}\" met, tooltip \"{why}\"";
    }

    /// <summary>
    /// ⭐ The Nomads tick on the villagers bar is the village's switch (D572): it reads the world, and it drives it.
    /// </summary>
    private string TheNomadsTickIsTheVillages()
    {
        var faults = new List<string>();
        bool was = _loop.World.NomadsEnabled;

        // ⛔ On the bar, and shown (D1158): every line below passed for a box D1101 had taken off the screen.
        if (!_nomadsTick.IsInsideTree() || !_topStrip.IsAncestorOf(_nomadsTick))
        {
            faults.Add("the tick is not on the bar");
        }
        else if (!_nomadsTick.IsVisibleInTree())
        {
            faults.Add("the tick is on the bar and hidden");
        }

        _loop.World.NomadsEnabled = false;
        Refresh();
        if (_nomadsTick.ButtonPressed)
        {
            faults.Add("the village switched off and the tick stayed ticked");
        }

        _loop.World.NomadsEnabled = true;
        Refresh();
        if (!_nomadsTick.ButtonPressed)
        {
            faults.Add("the village switched on and the tick stayed clear");
        }

        _nomadsTick.ButtonPressed = false;
        if (_loop.World.NomadsEnabled)
        {
            faults.Add("the tick cleared and the village stayed on");
        }

        _nomadsTick.ButtonPressed = true;
        if (!_loop.World.NomadsEnabled)
        {
            faults.Add("the tick set and the village stayed off");
        }

        _loop.World.NomadsEnabled = was;
        Refresh();

        return faults.Count == 0
            ? "[widths] nomads: ✅ the tick is on the bar, shown, and reads the village's switch and drives it, both ways"
            : $"[widths] nomads: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ The arrival moment shows at the slow-down, and the walk waits for it (D732, Joe: <i>"the pop-up should trigger as
    /// soon as the game speed change happens, not when they reach the village"</i>; it waited for the walk-in from D573):
    /// the frame a band starts walking the village drops to 1× and the moment shows; while it is open the walk stands at
    /// the edge; on Go on they walk in at 1×, and once they are in the player's speed comes back (the tick on).
    /// </summary>
    private string TheArrivalMomentShowsAtTheSlowDown()
    {
        var faults = new List<string>();
        SimWorld world = _loop.World;
        DismissTheMoment();
        double speedWas = _driver.SpeedMultiplier;
        bool slowedWas = _slowedForAnAlert;
        double beforeWas = _speedBeforeTheAlert;
        bool heldWas = _map.WalkInHeld;
        bool pausedWas = _map.Paused;
        _slowedForAnAlert = false;
        SetSpeed(4.0);

        // ⚠️ With the speed handed back (D578's tick on): off, every "the hold kept 1×" below would pass for nothing.
        bool givesBackWas = _alertsGiveTheSpeedBack;
        _alertsGiveTheSpeedBack = true;

        var ids = new List<int>();
        for (int i = 0; i < world.Villagers.Count && ids.Count < 2; i++)
        {
            if (world.Villagers[i].Alive)
            {
                ids.Add(world.Villagers[i].Id);
            }
        }

        double wholeWalk = VillageMap.WalkInSeconds + (ids.Count * VillageMap.WalkInFileGapSeconds) + 0.01;
        _map.BeginWalkIn(new List<GridPos> { new(0, 0), new(1, 0), new(2, 0) }, ids);
        if (!_map.WalkInUnderway)
        {
            faults.Add("a walk-in just begun is not underway");
        }

        // What `Refresh` does the frame a walk begins: slow down, show any moment, then set the walk's clock.
        SlowDownForAnAlert();
        var posed = new Moment { Title = "Posed arrival", Body = "posed by the probe", WaitsToBeDismissed = true };
        world.Moments.Add(posed);
        ShowAnyMoment(world);
        _map.Paused = _driver.IsPaused;
        _map.WalkInHeld = TheWalkInStandsStill();
        if (world.Moments.Contains(posed) || _momentPanel is not { Visible: true } || _momentTitle.Text != posed.Title)
        {
            faults.Add("the moment did not show the frame the band started walking");
        }

        if (_driver.SpeedMultiplier != 1.0)
        {
            faults.Add($"the village ran at {_driver.SpeedMultiplier}x with the band at the edge");
        }

        // ⚠️ Running at 1×, not paused: the probe's village starts paused, and a paused map would stand the walk still
        // whatever the moment did — this check would pass for the wrong reason (the first run's red found it).
        if (_map.Paused)
        {
            faults.Add("the map thinks the village is paused, so the hold below proves nothing");
        }

        // A whole walk's worth of frames with the moment open: the band has not moved.
        _map.StepTheWalkClockForTheProbe(wholeWalk);
        if (!_map.WalkInUnderway)
        {
            faults.Add("the band walked in behind the open moment");
        }

        // Go on: the moment goes, the walk sets off, and the village stays at 1× while they walk.
        DismissTheMoment();
        _map.Paused = _driver.IsPaused;
        _map.WalkInHeld = TheWalkInStandsStill();
        if (_map.WalkInHeld)
        {
            faults.Add("the walk is still held after Go on");
        }

        if (_driver.SpeedMultiplier != 1.0)
        {
            faults.Add($"Go on let the village up to {_driver.SpeedMultiplier}x before the band was in");
        }

        // A discovery banner fading mid-walk asks for the speed back; the walk keeps the hold.
        LetTheVillageBackUpToSpeed();
        if (_driver.SpeedMultiplier != 1.0)
        {
            faults.Add($"a banner fading mid-walk let the village back up to {_driver.SpeedMultiplier}x");
        }

        _map.StepTheWalkClockForTheProbe(wholeWalk);
        if (_map.WalkInUnderway)
        {
            faults.Add("the walk-in did not end when the last was in");
        }

        // What `Refresh` does the frame the walk ends.
        LetTheVillageBackUpToSpeed();
        if (_driver.SpeedMultiplier != 4.0)
        {
            faults.Add($"once they were in the village came back to {_driver.SpeedMultiplier}x, not the 4x the walk found");
        }

        _map.ClearWalkInsForTheProbe();
        world.Moments.Remove(posed);
        _celebrated.Remove(posed.LogLine);
        _slowedForAnAlert = slowedWas;
        _speedBeforeTheAlert = beforeWas;
        _alertsGiveTheSpeedBack = givesBackWas;
        _map.WalkInHeld = heldWas;
        _map.Paused = pausedWas;
        SetSpeed(speedWas);

        return faults.Count == 0
            ? "[widths] arrival: ✅ the moment shows the frame the band starts walking, the village at 1×; while it is open they stand at the edge; on Go on they walk in at 1×, and once in the speed comes back (the tick on)"
            : $"[widths] arrival: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ The alerts' speed (Joe, D578): a waiting moment and a passing banner each bring a 4× village to 1×; with the
    /// Settings tick off — the default — it stays at 1× once the alert is gone; on, the 4× comes back; and the tick
    /// drives the switch and reads it, both ways.
    /// </summary>
    private string TheAlertLeavesTheVillageAt1x()
    {
        var faults = new List<string>();
        SimWorld world = _loop.World;
        DismissTheMoment();
        double speedWas = _driver.SpeedMultiplier;
        bool slowedWas = _slowedForAnAlert;
        double beforeWas = _speedBeforeTheAlert;
        bool givesBackWas = _alertsGiveTheSpeedBack;
        CheckBox tick = _viewToggles.Find(t => t.Key == AlertSpeedToggle).Box;

        if (tick.ButtonPressed)
        {
            faults.Add("the tick starts on — the default is off");
        }

        foreach (bool givesBack in new[] { false, true })
        {
            tick.ButtonPressed = givesBack;
            if (_alertsGiveTheSpeedBack != givesBack)
            {
                faults.Add($"the tick set {givesBack} and the switch reads {_alertsGiveTheSpeedBack}");
            }

            double after = givesBack ? 4.0 : 1.0;

            // A waiting moment, and Go on.
            _slowedForAnAlert = false;
            SetSpeed(4.0);
            var waits = new Moment { Title = "Posed alert", Body = "posed by the probe", WaitsToBeDismissed = true };
            world.Moments.Add(waits);
            ShowAnyMoment(world);
            if (_driver.SpeedMultiplier != 1.0)
            {
                faults.Add($"a waiting alert left the village at {_driver.SpeedMultiplier}x");
            }

            DismissTheMoment();
            if (_driver.SpeedMultiplier != after)
            {
                faults.Add($"tick {(givesBack ? "on" : "off")}: Go on left {_driver.SpeedMultiplier}x, not {after}x");
            }

            // A passing banner, and its fade (the clock run past it by hand).
            _slowedForAnAlert = false;
            SetSpeed(4.0);
            var passes = new Moment { Title = "Posed banner", Body = "posed by the probe, passing", WaitsToBeDismissed = false };
            world.Moments.Add(passes);
            ShowAnyMoment(world);
            if (_driver.SpeedMultiplier != 1.0)
            {
                faults.Add($"a passing alert left the village at {_driver.SpeedMultiplier}x");
            }

            _passingUntilMsec = 0;
            ShowAnyMoment(world);
            if (_driver.SpeedMultiplier != after)
            {
                faults.Add($"tick {(givesBack ? "on" : "off")}: the banner faded at {_driver.SpeedMultiplier}x, not {after}x");
            }

            // ⛔ A passing banner put away with Good (D1159, Joe's Willowdale note 8): the speed as its fade leaves it, and the hold let go —
            // the player back at 4× and the next waiting alert slows the village again.
            _slowedForAnAlert = false;
            SetSpeed(4.0);
            var good = new Moment { Title = "Posed banner, Good", Body = "posed by the probe, put away", WaitsToBeDismissed = false };
            world.Moments.Add(good);
            ShowAnyMoment(world);
            _passingGood.EmitSignal(BaseButton.SignalName.Pressed);
            if (_passingPanel is { Visible: true })
            {
                faults.Add("Good left the banner up");
            }

            if (_driver.SpeedMultiplier != after)
            {
                faults.Add($"tick {(givesBack ? "on" : "off")}: Good left {_driver.SpeedMultiplier}x, not {after}x");
            }

            // ⭐ The answer's word and the warning's box (D1223): good news says Good with no box; a warning says Heeded, and its
            // box silences that kind of warning for the game and un-ticked lets it speak again; a misfortune says So be it, no box.
            if (_passingGood.Text != "Good" || _passingSilence.Visible)
            {
                faults.Add($"good news answered '{_passingGood.Text}', its box shown {_passingSilence.Visible} (want Good, none)");
            }

            var warned = new Moment
            {
                Title = "Posed warning", Body = "posed by the probe, a warning", WaitsToBeDismissed = false, Tone = MomentTone.Warning,
                Key = "Posed warning",
            };
            world.Moments.Add(warned);
            ShowAnyMoment(world);
            if (_passingGood.Text != "Heeded" || !_passingSilence.Visible || _passingSilence.ButtonPressed)
            {
                faults.Add($"a warning answered '{_passingGood.Text}', its box shown {_passingSilence.Visible} and ticked "
                    + $"{_passingSilence.ButtonPressed} (want Heeded, shown, clear)");
            }

            _passingSilence.ButtonPressed = true;
            bool silenced = world.SilencedMoments.Contains("Posed warning");
            _passingSilence.ButtonPressed = false;
            if (!silenced || world.SilencedMoments.Contains("Posed warning"))
            {
                faults.Add($"the warning's box silenced it {silenced}, and un-ticked it still was {world.SilencedMoments.Contains("Posed warning")}");
            }

            DismissThePassing();
            var befell = new Moment
            {
                Title = "Posed misfortune", Body = "posed by the probe, a misfortune", WaitsToBeDismissed = false, Tone = MomentTone.Misfortune,
            };
            world.Moments.Add(befell);
            ShowAnyMoment(world);
            if (_passingGood.Text != "So be it" || _passingSilence.Visible)
            {
                faults.Add($"a misfortune answered '{_passingGood.Text}', its box shown {_passingSilence.Visible} (want So be it, none)");
            }

            DismissThePassing();
            _celebrated.Remove(warned.LogLine);
            _celebrated.Remove(befell.LogLine);

            SetSpeed(4.0);
            var next = new Moment { Title = "Posed alert after Good", Body = "posed by the probe", WaitsToBeDismissed = true };
            world.Moments.Add(next);
            ShowAnyMoment(world);
            if (_driver.SpeedMultiplier != 1.0)
            {
                faults.Add($"after Good the next waiting alert left the village at {_driver.SpeedMultiplier}x");
            }

            DismissTheMoment();

            world.Moments.Remove(waits);
            world.Moments.Remove(passes);
            world.Moments.Remove(good);
            world.Moments.Remove(next);
            _celebrated.Remove(waits.LogLine);
            _celebrated.Remove(passes.LogLine);
            _celebrated.Remove(good.LogLine);
            _celebrated.Remove(next.LogLine);
        }

        tick.ButtonPressed = givesBackWas;
        _slowedForAnAlert = slowedWas;
        _speedBeforeTheAlert = beforeWas;
        SetSpeed(speedWas);

        return faults.Count == 0
            ? "[widths] alert speed: ✅ waiting and passing alerts slow a 4× village to 1×; tick off (the default) it stays at 1×, on the 4× comes back; Good on a banner lets go as its fade does, and the next alert slows again; good news says Good, a warning Heeded with its Tell me no more box (ticked, silenced; un-ticked, back), a misfortune So be it; the tick drives the switch"
            : $"[widths] alert speed: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ A moment in paragraphs, each with its mark (D577): a posed two-paragraph moment marked nomads then bridge
    /// shows two rows, each led by its own mark and holding its own paragraph; a posed plain moment shows its one
    /// paragraph with no mark; and the text column is no wider for the marks — ⚠️ the column, not the panel, whose
    /// own 460px floor hid a 38px widening (a zero, D577).
    /// </summary>
    private string TheMomentSpeaksInParagraphs()
    {
        var faults = new List<string>();
        SimWorld world = _loop.World;
        DismissTheMoment();
        double speedWas = _driver.SpeedMultiplier;
        bool slowedWas = _slowedForAnAlert;
        double beforeWas = _speedBeforeTheAlert;

        var plain = new Moment { Title = "Posed plain", Body = "One paragraph, posed by the probe." };
        world.Moments.Add(plain);
        ShowAnyMoment(world);
        ForceUpdateTransform();
        float plainWidth = _momentParagraphs.GetCombinedMinimumSize().X;
        Node[] plainRows = _momentParagraphs.GetChildren().ToArray();
        if (plainRows.Length != 1 || plainRows[0] is not Label { Text: "One paragraph, posed by the probe." })
        {
            faults.Add($"a plain moment shows {plainRows.Length} block(s), not its one paragraph as a label");
        }

        DismissTheMoment();

        string first = "The Posed, 4 souls, have come up the valley to make a home here.";
        string second = "On the long road here they learned to lay timber across running water.";
        var marked = new Moment
        {
            Title = "Posed nomads",
            Body = first + Moment.ParagraphBreak + second,
            Marks = new[] { MomentMark.Nomads, MomentMark.Bridge },
        };
        world.Moments.Add(marked);
        ShowAnyMoment(world);
        ForceUpdateTransform();
        float markedWidth = _momentParagraphs.GetCombinedMinimumSize().X;
        Node[] rows = _momentParagraphs.GetChildren().ToArray();
        static string? MarkOf(Node mark) => mark is MomentGlyph glyph ? glyph.Mark.ToString() : (mark as UiIcon)?.Of;
        string Row(int i) => i < rows.Length && rows[i] is HBoxContainer row && row.GetChildCount() == 2
            && MarkOf(row.GetChild(0)) is string mark && row.GetChild(1) is Label text
                ? $"{mark}:{text.Text}"
                : "not a mark and a paragraph";
        if (rows.Length != 2 || Row(0) != $"Nomads:{first}" || Row(1) != $"Bridge:{second}")
        {
            faults.Add($"a marked moment shows [{string.Join(" | ", Enumerable.Range(0, rows.Length).Select(Row))}]");
        }

        if (Mathf.Abs(markedWidth - plainWidth) > 0.5f)
        {
            faults.Add($"the marks widen the text column {plainWidth:F0} → {markedWidth:F0}px");
        }

        DismissTheMoment();

        // ⭐ His screenshot's moment (play note 7, D894): the house's paragraph wears the house, and a paragraph with no mark
        // keeps its column and shows nothing at all in it — never a glyph's empty ground.
        var housed = new Moment
        {
            Title = "Posed nomads, houses",
            Body = string.Join(Moment.ParagraphBreak, first, "learned to build in stone", "learned to build tight", "no mark"),
            Marks = new[] { MomentMark.Nomads, MomentMark.Cottage, MomentMark.Manor },
        };
        world.Moments.Add(housed);
        ShowAnyMoment(world);
        rows = _momentParagraphs.GetChildren().ToArray();
        string cottage = world.BuildingsCatalog.NameOf(BuildingKind.Cottage);
        string manor = world.BuildingsCatalog.NameOf(BuildingKind.Manor);
        Node? unmarked = rows.Length == 4 && rows[3] is HBoxContainer { } last && last.GetChildCount() == 2 ? last.GetChild(0) : null;
        if (rows.Length != 4 || !Row(1).StartsWith(cottage + ":", StringComparison.Ordinal) || !Row(2).StartsWith(manor + ":", StringComparison.Ordinal)
            || unmarked is not Control blank || blank.GetType() != typeof(Control) || blank.CustomMinimumSize.X != UiIcons.MomentSide)
        {
            faults.Add($"a moment of houses shows [{string.Join(" | ", Enumerable.Range(0, rows.Length).Select(Row))}], its unmarked paragraph led by {unmarked?.GetType().Name ?? "nothing"}");
        }

        DismissTheMoment();

        // ⭐ The carter and the minstrel on the road (A543): each alert wears its own painted face, twice a mark's size, its second
        // paragraph starting at the same edge, and the box no wider for it.
        foreach ((MomentMark face, string file) in new[] { (MomentMark.Carter, "carter"), (MomentMark.Minstrel, "minstrel") })
        {
            var onTheRoad = new Moment { Title = $"Posed {file}", Body = first + Moment.ParagraphBreak + second, Marks = new[] { face } };
            world.Moments.Add(onTheRoad);
            ShowAnyMoment(world);
            ForceUpdateTransform();
            rows = _momentParagraphs.GetChildren().ToArray();
            if (!_momentPanel!.Visible || rows.Length != 2 || Row(0) != $"{face}:{first}")
            {
                faults.Add($"the {file}'s alert shows [{string.Join(" | ", Enumerable.Range(0, rows.Length).Select(Row))}]");
            }
            else if (rows[0].GetChild(0) is not UiIcon picture || picture.CustomMinimumSize.X != UiIcons.FaceSide || picture.Texture?.ResourcePath != UiIcons.Root + $"moments/{file}.png"
                || rows[1].GetChild(0) is not Control beside || beside.CustomMinimumSize.X != UiIcons.FaceSide
                || Mathf.Abs(_momentParagraphs.GetCombinedMinimumSize().X - plainWidth) > 0.5f)
            {
                faults.Add($"the {file}'s alert has not their painted face at {UiIcons.FaceSide:F0}, its second paragraph starts elsewhere, or it is wider than {plainWidth:F0}px");
            }

            DismissTheMoment();

            // And with their picture missing the alert still opens, its words whole and the column drawn by the stand-in.
            UiIcons.PretendMissing("moments", face.ToString(), true);
            world.Moments.Add(onTheRoad);
            ShowAnyMoment(world);
            ForceUpdateTransform();
            rows = _momentParagraphs.GetChildren().ToArray();
            if (!_momentPanel!.Visible || rows.Length != 2 || Row(0) != $"{face}:{first}" || rows[0].GetChild(0) is not MomentGlyph stand
                || stand.CustomMinimumSize.X != UiIcons.FaceSide)
            {
                faults.Add($"with {file}.png missing the alert shows [{string.Join(" | ", Enumerable.Range(0, rows.Length).Select(Row))}], open {_momentPanel!.Visible}");
            }

            UiIcons.PretendMissing("moments", face.ToString(), false);
            DismissTheMoment();
            world.Moments.Remove(onTheRoad);
            _celebrated.Remove(onTheRoad.LogLine);
        }

        world.Moments.Remove(plain);
        world.Moments.Remove(housed);
        _celebrated.Remove(housed.LogLine);
        world.Moments.Remove(marked);
        _celebrated.Remove(plain.LogLine);
        _celebrated.Remove(marked.LogLine);
        _slowedForAnAlert = slowedWas;
        _speedBeforeTheAlert = beforeWas;
        SetSpeed(speedWas);

        return faults.Count == 0
            ? $"[widths] moment: ✅ two paragraphs, each led by its own mark (nomads, bridge); a house's wears the house and an unmarked one nothing; the carter's and the minstrel's alerts their own faces, and open without them; a plain moment one label; the text column {markedWidth:F0}px either way"
            : $"[widths] moment: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ The live door (D573): after the twelve-year run the shipped valley has met its first band (Year 8–12), and the
    /// refresh that followed must have set them walking — the one check that can see <c>Refresh</c> asking the map to
    /// watch for arrivals. Then the broom and a refresh, so the held moment drains and every later line reads as it did.
    /// </summary>
    private string TheArrivalsWalkedIn()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();

        // What the run itself did: how many bands knocked, and how many who came are still alive. On the shipped
        // seed the unattended valley is thin by Year 12, so this is information, not the check.
        int arrivedAlive = 0;
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            if (world.Villagers[i].Alive && world.Villagers[i].ArrivedAtTick != 0UL)
            {
                arrivedAlive++;
            }
        }

        bool naturalWalk = _map.WalkInUnderway;
        if (arrivedAlive > 0 && !naturalWalk)
        {
            faults.Add($"{arrivedAlive} who arrived in the run are alive and nobody is walking in");
        }

        _map.ClearWalkInsForTheProbe();
        Refresh();

        // ⭐ THE DOOR ITSELF, POSED: one tick on, a villager stamped as the sim stamps an arrival in that step is put on
        // the roster, and the next refresh — the game's own path — must set them walking and hold the village at 1×.
        // Posed because the natural band may be dead or unborn by now, and a check that depends on the seed is a check
        // that scores zero quietly.
        double speedWas = _driver.SpeedMultiplier;
        bool slowedWas = _slowedForAnAlert;
        double beforeWas = _speedBeforeTheAlert;
        _slowedForAnAlert = false;
        SetSpeed(4.0);
        _loop.Step(1);

        int household = world.Households.Count > 0 ? world.Households[0].Id : 0;
        int nextId = 1;
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            nextId = Math.Max(nextId, world.Villagers[i].Id + 1);
        }

        var posed = new Villager
        {
            Id = nextId,
            Name = "Posed",
            LifespanYears = 60,
            Carried = new Stockpile(world.GoodsCatalog.Count),
            Position = world.BandCamp,
            HouseholdId = household,
            BirthTick = (long)world.Tick - (30L * world.Config.TicksPerYear),
            AgeYears = 30,
            // ⛔ The stamp the sim would have written in the step just taken — the tick its systems ran at, one
            // before the clock now (D575). D573 posed `world.Tick`, a stamp the sim never writes, and this line was
            // green over a window no real band could pass.
            ArrivedAtTick = world.Tick - 1,
        };
        world.Villagers.Add(posed);

        // ⭐ And the arrival moment the sim raises in the same step (D732): the refresh — the game's own path — shows it
        // this frame and holds the walk at the edge; the refresh after Go on lets the band walk.
        // ⚠️ The run's own moments are set aside first and put back after: one queued ahead of this would show first,
        // and Go on would bring this one up — the game right, the check wrong (its first run).
        DismissTheMoment();
        var queued = world.Moments.ToList();
        world.Moments.Clear();
        var arrival = new Moment { Title = "Posed band", Body = "posed by the probe's arrived line", WaitsToBeDismissed = true };
        world.Moments.Add(arrival);

        Refresh();
        if (!_map.WalkInUnderway)
        {
            faults.Add("a villager who arrived in the step just taken is not walking in after the refresh — Refresh is not watching for arrivals");
        }

        if (_driver.SpeedMultiplier != 1.0)
        {
            faults.Add($"the village ran at {_driver.SpeedMultiplier}x while the posed arrival walked in");
        }

        if (_momentPanel is not { Visible: true } || _momentTitle.Text != arrival.Title || !_map.WalkInHeld)
        {
            faults.Add($"the refresh that began the walk did not show the moment and hold the walk (shown {_momentPanel is { Visible: true }}, held {_map.WalkInHeld})");
        }

        DismissTheMoment();
        Refresh();
        if (_map.WalkInHeld || !_map.WalkInUnderway || _driver.SpeedMultiplier != 1.0)
        {
            faults.Add($"after Go on the refresh left the walk held {_map.WalkInHeld}, underway {_map.WalkInUnderway}, at {_driver.SpeedMultiplier}x");
        }

        world.Moments.Remove(arrival);
        _celebrated.Remove(arrival.LogLine);
        world.Moments.AddRange(queued);
        world.Villagers.Remove(posed);
        _map.ClearWalkInsForTheProbe();
        _slowedForAnAlert = slowedWas;
        _speedBeforeTheAlert = beforeWas;
        SetSpeed(speedWas);
        Refresh();

        string natural = $"{world.BandsEverKnocked} band(s) knocked in the run, {arrivedAlive} of theirs alive"
            + (naturalWalk ? ", walking in" : string.Empty);
        return faults.Count == 0
            ? $"[widths] arrived: ✅ a villager stamped as arrived in the step just taken (the tick before the clock, as the sim stamps it) is walking in from the edge after the next refresh, at 1×, its moment up and the walk held until Go on — {natural}"
            : $"[widths] arrived: ⛔ {string.Join("; ", faults)} — {natural}";
    }

    /// <summary>
    /// ⭐ Joe's play notes 3 and 5 (D816) — <b>a probe line</b>: Professions shows <i>Able adults: n</i> and
    /// <i>Laborers: n</i> side by side, the laborers' sentence their tooltip and no longer a caption; the top bar counts no
    /// laborers. Every label is asked, by its words, so a cell or caption put back under another field is still found.
    /// </summary>
    private string TheLaborersAreCountedWhereJoeReadsThem()
    {
        Refresh();
        SimWorld world = _loop.World;
        var faults = new List<string>();
        if (_ableAdultsReadout.Text != AbleAndAskedFor(world.AbleAdults, LabourQuota.AskedFor(world)).Words || _laborerReadout.Text != $"Laborers: {world.Laborers}")
        {
            faults.Add($"Professions reads '{_ableAdultsReadout.Text}' and '{_laborerReadout.Text}'");
        }

        if (_laborerReadout.TooltipText != LaborersAre || _laborerReadout.MouseFilter == MouseFilterEnum.Ignore)
        {
            faults.Add("the laborers' count has no tooltip a pointer can reach");
        }

        if (_ableAdultsReadout.GetParent() != _laborerReadout.GetParent() || _laborerReadout.GetParent() is not HBoxContainer)
        {
            faults.Add("the two counts are not side by side");
        }

        if (LabelsUnder(_professionsBody).Any(l => l.Text.Contains("spare hands", StringComparison.Ordinal)))
        {
            faults.Add("the spare-hands sentence is still a caption");
        }

        if (LabelsUnder(_topBar).Any(l => l.Text.Contains("laborer", StringComparison.OrdinalIgnoreCase)))
        {
            faults.Add("the top bar still counts laborers");
        }

        // ⭐ The bar counts the children at school (D817): none at a founding, and a child posed at school is one.
        string atFounding = _inSchoolCell.Text;
        Villager? child = world.Villagers.FirstOrDefault(v => v.Alive && !v.IsPupil);
        string posed = "-";
        if (child is not null)
        {
            child.SchoolId = int.MaxValue;
            Refresh();
            posed = _inSchoolCell.Text;
            child.SchoolId = 0;
            Refresh();
        }

        int pupils = world.Villagers.Count(v => v.Alive && v.IsPupil);
        if (atFounding != pupils.ToString() || posed != (pupils + 1).ToString())
        {
            faults.Add($"the top bar's students reads {atFounding} with {pupils} at school, and {posed} with one more posed");
        }

        return faults.Count == 0
            ? $"[widths] laborers: ✅ Professions reads '{_ableAdultsReadout.Text}' beside '{_laborerReadout.Text}', the sentence its tooltip; the top bar counts none, and counts the children at school ({atFounding}, {posed} with one posed)"
            : $"[widths] laborers: ⛔ {string.Join("; ", faults)}";

        static IEnumerable<Label> LabelsUnder(Node root)
        {
            foreach (Node child in root.GetChildren())
            {
                if (child is Label label)
                {
                    yield return label;
                }

                foreach (Label deeper in LabelsUnder(child))
                {
                    yield return deeper;
                }
            }
        }
    }

    /// <summary>
    /// ⭐ Joe's play note 1 (D816) — <b>a probe line</b>: Settings has a <i>full screen</i> tick, pressed at a founding with no
    /// settings file; unticked it asks for a window, and a settings file that says off is read as off. Headless, the
    /// display takes no window mode, so what is asked is read back, not the screen — how it looks is Joe's to play.
    /// </summary>
    private string TheWindowIsFullScreenByDefault()
    {
        var faults = new List<string>();
        CheckBox? tick = null;
        for (int i = 0; i < _viewToggles.Count; i++)
        {
            if (_viewToggles[i].Key == FullScreenToggle)
            {
                tick = _viewToggles[i].Box;
            }
        }

        if (tick is null)
        {
            return "[widths] full screen: ⛔ Settings has no full-screen tick";
        }

        if (!tick.ButtonPressed || !_fullScreen)
        {
            faults.Add($"at a founding the tick is {(tick.ButtonPressed ? "pressed" : "clear")} and the window asked {(_fullScreen ? "full screen" : "windowed")}");
        }

        // ⭐ The village's ticks and the title's are one table (A180): every tick Settings holds is a row of PlayerTicks, in its
        // words, and every row is a tick here — so the title can never offer a setting the village does not have, or miss one.
        var rowsHere = new List<string>();
        for (int i = 0; i < _viewToggles.Count; i++)
        {
            (string key, _, CheckBox box, _) = _viewToggles[i];
            PlayerTick? row = PlayerTicks.FirstOrDefault(t => t.Key == key);
            if (row is null || row.Label != box.Text)
            {
                faults.Add($"Settings' {key} tick ('{box.Text}') is not the table's row ('{row?.Label}')");
            }

            rowsHere.Add(key);
        }

        if (PlayerTicks.Any(t => !rowsHere.Contains(t.Key)))
        {
            faults.Add($"the table has rows Settings does not ({string.Join(", ", PlayerTicks.Select(t => t.Key).Except(rowsHere))})");
        }

        tick.ButtonPressed = false;
        bool windowed = !_fullScreen;
        tick.ButtonPressed = true;
        if (!windowed || !_fullScreen)
        {
            faults.Add("the tick does not move the window between full screen and windowed");
        }

        PlayerSettings now = CaptureSettings();
        var toggles = new Dictionary<string, bool>(now.Toggles, StringComparer.Ordinal) { [FullScreenToggle] = false };
        ApplySettings(now with { Toggles = toggles });
        bool readOff = !_fullScreen && !tick.ButtonPressed;
        ApplySettings(now);
        if (!readOff || !_fullScreen)
        {
            faults.Add("a settings file that says off is not read as off, or the way back is not on");
        }

        // ⭐ A187 (Joe's note): with a file that says off, the village's tick starts off when its Settings is built — so the
        // founding never asks for full screen and takes it back a frame later.
        PlayerSettings held = _settings;
        _settings = _settings with { Toggles = new Dictionary<string, bool>(_settings.Toggles, StringComparer.Ordinal) { [FullScreenToggle] = false } };
        bool startsOff = !FullScreenAtTheBuild();
        _settings = held;
        if (!startsOff || !FullScreenAtTheBuild())
        {
            faults.Add($"with a file that says off the tick is built {(startsOff ? "off" : "on")} (want off), and with none {(FullScreenAtTheBuild() ? "on" : "off")} (want on)");
        }

        return faults.Count == 0
            ? "[widths] full screen: ✅ the tick is pressed at a founding and asks for full screen; unticked asks for a window; a file's off is read as off, and the tick is built off from it (no flash at a founding); every Settings tick a row of the title's table, and every row a tick"
            : $"[widths] full screen: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// The error boundary, posed — <b>a throw the sim never made, handed to the handler, and the
    /// sentence it produces</b> (D364). Last, because it stops the village.
    /// </summary>
    private void ProbeTheErrorBoundary()
    {
        var posed = new SimSystemException(
            "paths", _loop.World.Tick, new InvalidOperationException("posed by the probe"));
        HaltTheVillage(posed);
        SetSpeed(4.0);

        bool stopped = _halted && _driver.IsPaused && _speedLabel.Text == "STOPPED";
        GD.Print(stopped
            ? $"[widths] fault: ✅ the village stops and stays stopped — \"{TheVillageStoppedBecause(posed)}\""
            : "[widths] fault: ⛔ a speed key restarted a stopped village");
    }

    private void ProbeTheLogLines()
    {
        GD.Print("[log] --- what the village log renders, twelve years in ---");
        _loop.Step(_loop.World.Config.TicksPerYear * 12);

        IReadOnlyList<LogEntry> seen = _sink.Entries;
        int shown = 0;
        for (int i = 0; i < seen.Count && shown < 18; i++)
        {
            if (!Shown(seen[i]))
            {
                continue;
            }

            shown++;
            string plain = System.Text.RegularExpressions.Regex.Replace(
                LogMarkup(seen[i]), @"\[[^\]]*\]", string.Empty);
            GD.Print("[log] " + plain.TrimEnd());
        }
    }

    /// <summary>
    /// Measure the professions window, which is the first table this project has drawn.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>A `GridContainer`'s minimum width is the SUM of its column minimums</b>, which is why
    /// this table could not live in a side column and why it needs measuring rather than
    /// eyeballing. The bug it is guarding against is recorded twice already: an inspector row
    /// wanting 733px against a 267px column, and six stock-limit rows holding the left column at
    /// 450.
    /// </para>
    /// <para>
    /// ⚠️ <b>Measured while HIDDEN, and that is fine</b> — `GetCombinedMinimumSize` is a layout
    /// question, not a drawing one. It is also the only way to measure it once the player has folded or
    /// closed the panel, and D242's whole lesson is that a layout correct at startup can be wrong later.
    /// </para>
    /// </remarks>
    private void ProbeTheProfessionsPanel()
    {
        if (_professionsPanel is null)
        {
            GD.Print("[widths] --- professions panel: NOT BUILT ---");
            return;
        }

        // ⚠️ The width it was ASKED for, read off the panel rather than repeated here — the
        // first draft hard-coded 520 and went on saying it after the panel was narrowed to
        // 380, which is a probe lying about the thing it exists to measure.
        float given = _professionsPanel.Size.X;
        float wants = _professionsPanel.GetCombinedMinimumSize().X;

        GD.Print(
            $"[widths] --- professions panel wants {wants:F0}, is {given:F0} wide, drawn at "
            + $"{_uiScale * 100f:F0}% ---"
            + (wants > given ? "  ⚠️ TOO WIDE" : string.Empty));

        PrintWidths(_professionsPanel, "prof", 0);
        GD.Print(OnlyTheKnownTradesHaveRows("at the founding"));
        GD.Print(TheProfessionsTableScrollsPastItsCeiling());
    }

    /// <summary>
    /// ⭐ The professions table stands no taller than its ceiling and scrolls past it (Joe, 2026-11-22) — <b>a probe line</b>,
    /// asked with every trade posed learned (the table at its tallest, a village late in the game) and put back after.
    /// </summary>
    private string TheProfessionsTableScrollsPastItsCeiling()
    {
        if (_professionsScroll is null || _professionsTable is null)
        {
            return "[widths] professions height: ⛔ the table is not in a scroll";
        }

        (bool quarry, bool mine, bool smithy, bool mill, bool bakery, bool trade, bool tailor, bool workshop) =
            (_quarryKnown, _mineKnown, _smithyKnown, _millKnown, _bakeryKnown, _hallTradeKnown, _tailorKnown, _workshopKnown);
        (bool school, bool brewery, bool tavern, bool cemetery) = (_schoolKnown, _breweryKnown, _tavernKnown, _cemeteryKnown);
        bool herbalist = _herbalistsHutKnown;
        bool chapel = _chapelKnown;
        (bool orchard, bool apiary) = (_orchardKnown, _apiaryKnown);
        (bool creamery, bool smokehouse) = (_creameryKnown, _smokehouseKnown);
        (_creameryKnown, _smokehouseKnown) = (true, true);
        (bool sawpit, bool masonsYard, bool clayPit, bool kiln) = (_sawpitKnown, _masonsYardKnown, _clayPitKnown, _kilnKnown);
        (_sawpitKnown, _masonsYardKnown, _clayPitKnown, _kilnKnown) = (true, true, true, true); // 7H: the materials' four trades
        bool barn = _barnKnown;
        _barnKnown = true;
        _chapelKnown = true;
        (_orchardKnown, _apiaryKnown) = (true, true);
        (_quarryKnown, _mineKnown, _smithyKnown, _millKnown, _bakeryKnown, _hallTradeKnown, _tailorKnown, _workshopKnown) =
            (true, true, true, true, true, true, true, true);
        (_schoolKnown, _breweryKnown, _tavernKnown, _cemeteryKnown) = (true, true, true, true);
        _herbalistsHutKnown = true;
        RefreshTheStrip();

        float table = _professionsTable.GetCombinedMinimumSize().Y;
        float shown = _professionsScroll.GetCombinedMinimumSize().Y;
        int rows = _professionRows.Count(r => r.Cells[0].Visible);

        (_quarryKnown, _mineKnown, _smithyKnown, _millKnown, _bakeryKnown, _hallTradeKnown, _tailorKnown, _workshopKnown) =
            (quarry, mine, smithy, mill, bakery, trade, tailor, workshop);
        (_schoolKnown, _breweryKnown, _tavernKnown, _cemeteryKnown) = (school, brewery, tavern, cemetery);
        _herbalistsHutKnown = herbalist;
        _chapelKnown = chapel;
        (_orchardKnown, _apiaryKnown) = (orchard, apiary);
        (_creameryKnown, _smokehouseKnown) = (creamery, smokehouse);
        (_sawpitKnown, _masonsYardKnown, _clayPitKnown, _kilnKnown) = (sawpit, masonsYard, clayPit, kiln);
        _barnKnown = barn;
        RefreshTheStrip();
        float founding = _professionsScroll.GetCombinedMinimumSize().Y;
        float foundingRows = _professionsTable.GetCombinedMinimumSize().Y;
        int foundingCount = _professionRows.Count(r => r.Cells[0].Visible);

        var faults = new List<string>();
        if (table <= ProfessionsHeight)
        {
            faults.Add($"every trade learned, the table is only {table:F0}px — the pose does not reach the ceiling ({ProfessionsHeight:F0})");
        }

        // Equal, not only under: a scroll never refitted stands at the founding's height and is under the ceiling too.
        if (Mathf.Abs(shown - Mathf.Min(table, ProfessionsHeight)) > 0.5f)
        {
            faults.Add($"every trade learned, the table wants {table:F0}px and stands {shown:F0} against a ceiling of {ProfessionsHeight:F0}");
        }

        // A new village's rows (hud.md §9.2, D887), as tall as they are and under the ceiling.
        if (foundingCount == 0 || Mathf.Abs(founding - (_oakTabs.Count > 0 ? shown : Mathf.Min(foundingRows, ProfessionsHeight))) > 0.5f) // the oak's one height (A590)
        {
            faults.Add($"at the founding its {foundingCount} rows want {foundingRows:F0}px and it stands {founding:F0}");
        }

        return faults.Count == 0
            ? $"[widths] professions height: ✅ every trade learned ({rows} rows), the table wants {table:F0}px and stands "
                + $"{shown:F0}, scrolling past its ceiling of {ProfessionsHeight:F0}; at the founding {foundingCount} rows stand {founding:F0}"
            : $"[widths] professions height: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ A trade has a row as soon as its building can be built, and none while it is locked — <b>a probe line</b>
    /// (D460, hud.md §9.2, D887), asked at the founding and again twelve years in.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Asked of the sim's gate (<c>SimWorld.IsUnlocked</c>), never of <see cref="TradeKnown"/> or the bar's latches</b>: from
    /// D878 to D887 this line repeated the panel's own rule and agreed with the bug. And the founding's three rows are asked
    /// by name — the builder's and the forager's there with no hut of either standing, the quarrier's not.
    /// Then the quarry's flag is posed and the strip refreshed, the path every real unlock takes; put back after.
    /// </remarks>
    private string OnlyTheKnownTradesHaveRows(string when)
    {
        SimWorld world = _loop.World;
        var shown = new List<string>();
        var faults = new List<string>();
        foreach ((JobKind kind, Control[] cells) in _professionRows)
        {
            string trade = world.JobsCatalog.NameOf(kind);
            bool want = world.JobsCatalog.WorksAt(kind) is not BuildingKind building || world.IsUnlocked(building);
            if (System.Array.Exists(cells, c => c.Visible != want))
            {
                faults.Add($"{trade}'s building is {(want ? "open" : "locked")} and its row is {(cells[0].Visible ? "shown" : "hidden")}");
            }

            if (cells[0].Visible)
            {
                shown.Add(trade);
            }
        }

        if (_professionRows.Count != JobLimits.Kinds.Count)
        {
            faults.Add($"{_professionRows.Count} rows for {JobLimits.Kinds.Count} trades");
        }

        Control[] Row(JobKind kind) => _professionRows.Find(r => r.Kind == kind).Cells;
        if (world.Tick == 0)
        {
            foreach (JobKind open in new[] { JobKind.Builder, JobKind.Forager })
            {
                if (world.Workplaces.Exists(w => w.Kind == open && !w.IsSite) || !Row(open)[0].Visible)
                {
                    faults.Add($"{world.JobsCatalog.NameOf(open)} has no row before its building is placed, or the pose has one standing");
                }
            }

            bool quarryWas = _quarryKnown;
            bool hiddenFirst = !Row(JobKind.Quarrier)[0].Visible;
            _quarryKnown = true;
            RefreshTheStrip();
            bool cameIn = System.Array.TrueForAll(Row(JobKind.Quarrier), c => c.Visible);
            _quarryKnown = quarryWas;
            RefreshTheStrip();
            if (!hiddenFirst || !cameIn)
            {
                faults.Add($"the quarrier's row: {(hiddenFirst ? "hidden" : "shown")} before the quarry is learned, {(cameIn ? "shown" : "hidden")} after");
            }
        }

        return faults.Count == 0
            ? $"[widths] trades: ✅ {when}: {shown.Count} rows of {_professionRows.Count} trades, one for each whose building the sim would let be marked ({string.Join(", ", shown)})"
            : $"[widths] trades: ⛔ {when}: {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ Shift+R squares a ghost turned to any angle — <b>a probe line</b> (D401).
    /// </summary>
    /// <remarks>
    /// Joe: *"what is a good method to get it back to 'square'?"* There was none — shift+R ADDED a
    /// quarter, so a free-dragged ghost kept its offset for ever. It snaps to the next quarter now,
    /// and this poses the two cases that matter: an off-square ghost squares in one tap, and a
    /// square one still steps a quarter, which is what the control did before.
    /// </remarks>
    private string ShiftRSquaresTheGhost()
    {
        BuildingKind? was = _map.PendingBuilding;
        Angle facingWas = _map.GhostFacing;

        _map.BeginBuilding(BuildingKind.Granary);
        var faults = new List<string>();

        foreach (int posed in new[] { 1, 4_321, 16_383, 16_384, 40_000, 65_000 })
        {
            _map.GhostFacing = Angle.FromRaw((ushort)posed);
            _map.TurnTheGhost(toTheQuarter: true);
            int now = _map.GhostFacing.Raw;
            if (now % 16_384 != 0)
            {
                faults.Add($"{posed} → {now}, which is not square");
            }
            else if (posed % 16_384 == 0 && now == posed)
            {
                faults.Add($"a square ghost at {posed} did not step a quarter");
            }
        }

        _map.PutTheToolDown();
        if (was is BuildingKind holding)
        {
            _map.BeginBuilding(holding);
        }

        _map.GhostFacing = facingWas;

        return faults.Count == 0
            ? "[widths] turning: ✅ shift+R squares a ghost from any angle in one tap, and steps a quarter from square"
            : $"[widths] turning: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ A bridge is laid by pressing on one bank and dragging to the other, at any angle — <b>a probe line</b>
    /// (Joe, D549; `bridges.md §7`). Posed through the map's own press and drag, and put back; nothing is marked.
    /// </summary>
    private string ABridgeIsDraggedBankToBank()
    {
        SimWorld world = _loop.World;
        BuildingKind? was = _map.PendingBuilding;
        Angle facingWas = _map.GhostFacing;
        var faults = new List<string>();

        _map.BeginBuilding(BuildingKind.Bridge);
        _map.GhostFacing = Angle.Zero;
        _map.TurnTheGhost();
        _map.TurnTheGhost(toTheQuarter: true);
        if (_map.GhostFacing != Angle.Zero)
        {
            faults.Add($"R turned a bridge to {_map.GhostFacing.Raw} — a bridge has no facing");
        }

        // A crossing at an angle near the founding: a bank tile on one side, a bank tile some way along on the other.
        (Point From, Point To)? diagonal = null;
        GridPos site = world.Map.FoundingSite;
        for (int radius = 1; radius < 80 && diagonal is null; radius++)
        {
            for (int ring = 0; ring < radius * 8 && diagonal is null; ring++)
            {
                // Round the square ring at this radius, every side — the river may lie any way from the founding.
                int side = ring / (radius * 2), along = (ring % (radius * 2)) - radius;
                (int dx, int dy) = side switch { 0 => (along, -radius), 1 => (radius, along), 2 => (-along, radius), _ => (-radius, -along) };
                var water = new GridPos(site.X + dx, site.Y + dy);
                if (!world.Map.Contains(water) || world.Map.TerrainAt(water) != Terrain.Water)
                {
                    continue;
                }

                GridPos north = water;
                while (world.Map.Contains(north) && world.Map.TerrainAt(north) == Terrain.Water) { north = new GridPos(north.X, north.Y - 1); }
                foreach (int slant in new[] { 2, -2, 3, -3 })
                {
                    GridPos south = new(water.X + slant, water.Y);
                    while (world.Map.Contains(south) && world.Map.TerrainAt(south) == Terrain.Water) { south = new GridPos(south.X, south.Y + 1); }
                    if (world.Map.Contains(north) && world.Map.Contains(south)
                        && world.BridgeLineFrom(BuildingKind.Bridge, Point.CentreOf(north), Point.CentreOf(south)).Allowed)
                    {
                        diagonal = (Point.CentreOf(north), Point.CentreOf(south));
                        break;
                    }
                }
            }
        }

        int length = 0;
        if (diagonal is not (Point from, Point to))
        {
            faults.Add("no crossing at an angle anywhere near the founding to pose");
        }
        else
        {
            _map.PressABridgeAt(from);
            _map.DragABridgeTo(to);
            length = world.BridgeLineFrom(BuildingKind.Bridge, from, to).Length;
            if (_map.BridgeBeingDragged != (from, to))
            {
                faults.Add("the ghost is not the line between the press and the cursor");
            }

            if (_map.Verdict != world.CanBridge(BuildingKind.Bridge, from, to))
            {
                faults.Add($"the ghost says \"{_map.Verdict.Reason}\" where the sim says \"{world.CanBridge(BuildingKind.Bridge, from, to).Reason}\"");
            }

            // Dragged onto the water, the sim's refusal is the ghost's sentence.
            GridPos wet = to.ToTile();
            for (int y = from.ToTile().Y; y < to.ToTile().Y; y++)
            {
                if (world.Map.TerrainAt(new GridPos(from.ToTile().X, y)) == Terrain.Water)
                {
                    wet = new GridPos(from.ToTile().X, y);
                    break;
                }
            }

            // ⚠️ At the founding the village has not learned to bridge, so the ghost's verdict is the lock — the button
            // is hidden in play until it is learned. The drag's own rule is asked of the sim, and the ghost of the sim.
            _map.DragABridgeTo(Point.CentreOf(wet));
            string onTheWater = world.BridgeLineFrom(BuildingKind.Bridge, from, Point.CentreOf(wet)).Reason;
            if (onTheWater != "A bridge begins and ends on dry land.")
            {
                faults.Add($"a drag ending on the water said \"{onTheWater}\"");
            }

            if (_map.Verdict != world.CanBridge(BuildingKind.Bridge, from, Point.CentreOf(wet)))
            {
                faults.Add("the ghost dragged onto the water does not say what the sim says");
            }

            if (!world.BridgeLineFrom(BuildingKind.Bridge, from, to).Allowed)
            {
                faults.Add("the angled crossing the probe found is not one the drag rule allows");
            }
        }

        _map.PutTheToolDown();
        if (_map.BridgeBeingDragged is not null)
        {
            faults.Add("putting the tool down left a drag behind");
        }

        if (was is BuildingKind holding)
        {
            _map.BeginBuilding(holding);
        }

        _map.GhostFacing = facingWas;

        return faults.Count == 0
            ? $"[widths] bridge: ✅ pressed on a bank and dragged at an angle, {length} tiles end to end — the ghost is the line and the sim's verdict; on the water it says why not; R does nothing"
            : $"[widths] bridge: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ W9's probe line, <c>paving brush:</c> (the art lane's own <c>paving:</c> is its shader's) — the roads on the bar wait for their unlocks, the paving brush lights its road's card
    /// with its own sentence, and a laid tile and a stake are drawn and taken away again (`paving.md §8`).
    /// </summary>
    private string ARoadIsStakedWithTheBrush()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        foreach (BuildingKind road in new[] { BuildingKind.GravelRoad, BuildingKind.CobbledRoad })
        {
            (BuildTab Tab, BuildCategory Category, Button Button, BuildingKind? Kind, ToolMark? Mark) entry =
                _strip.Find(e => e.Kind == road);
            if (entry.Button is null)
            {
                faults.Add($"no {road} on the bar");
                continue;
            }

            if (EarnedYet(road) != world.IsUnlocked(road))
            {
                faults.Add($"{road} shown {EarnedYet(road)} while the sim says {world.IsUnlocked(road)}");
            }

            _map.BeginPaving(road, 1);
            RelightTheStrip();
            string sentence = _map.TheSentenceForWhatIsHeld();
            if (_map.Tool != VillageMap.MapTool.Paving || _map.PendingRoad != road || !entry.Button.ButtonPressed)
            {
                faults.Add($"{road}: the brush is {_map.Tool}, its card {(entry.Button.ButtonPressed ? "lit" : "dark")}");
            }

            if (!sentence.Contains("worn path", System.StringComparison.Ordinal))
            {
                faults.Add($"{road} said '{sentence}'");
            }

            _map.PutTheToolDown();
        }

        if (!_strip.Exists(e => e.Mark == ToolMark.TakeUpRoad && e.Tab == BuildTab.Removal))
        {
            faults.Add("no Take up road on Removal");
        }

        faults.AddRange(_map.ARoadIsDrawn());
        RelightTheStrip();
        return faults.Count == 0
            ? "[widths] paving brush: ✅ gravel and cobbles shown as the sim unlocks them; each card lights the paving brush with its sentence; "
                + "Take up road on Removal; a cobbled tile and a stake drawn when posed and gone when taken away"
            : $"[widths] paving brush: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// A tool picked up puts its sentence on the lit button's tooltip and nothing in the log — <b>a probe line</b> (D397).
    /// </summary>
    /// <remarks>
    /// Joe's log after D396: *"Free — click to mark it out. Middle-drag turns it…"* between every
    /// refusal. Posed and put back: the land brush is picked up, the strip relit, the tool put down.
    /// </remarks>
    private string TheAnnounceIsAHintNotALogLine()
    {
        string saidBefore = _lastSaidInTheLog;
        int linesBefore = _villageLog.GetLineCount();
        _map.BeginPainting(1);
        RelightTheStrip();

        Button? lit = null;
        foreach ((BuildTab Tab, BuildCategory Category, Button Button, BuildingKind? Kind, ToolMark? Mark) entry in _strip)
        {
            if (entry.Button.ButtonPressed)
            {
                lit = entry.Button;
            }
        }

        string sentence = _map.TheSentenceForWhatIsHeld();
        string tip = lit?.TooltipText ?? string.Empty;
        bool logged = _villageLog.GetLineCount() != linesBefore || _lastSaidInTheLog != saidBefore;
        _map.PutTheToolDown();

        return lit is not null && tip == sentence && sentence.Length > 0 && !logged
            ? $"[widths] hints: ✅ the land brush lit its button with its sentence as the tooltip ({sentence.Length} chars) and wrote nothing to the log"
            : $"[widths] hints: ⛔ lit button {(lit is null ? "none" : "found")}, tooltip {(tip == sentence ? "matches" : $"reads '{tip}'")}, log {(logged ? "GAINED a line" : "untouched")}";
    }

    /// <summary>
    /// ⭐ Does folding a panel actually make it smaller? — Joe, 2026-09-06.
    /// </summary>
    /// <remarks>
    /// <b>*"the panels do not minimize properly, the shape stays open but the content
    /// minimizes."*</b> A fold that hides the contents and leaves the frame at full size is worse
    /// than no fold at all: it costs the same map room and loses the information. **Only a height
    /// read on both sides of the toggle can say whether it worked**, which is why this poses the
    /// fold rather than trusting that `Visible = false` shrinks anything.
    /// </remarks>
    private void ProbeFolding()
    {
        GD.Print("[widths] --- folding, panel by panel ---");

        // ⛔⛔ MINIMUM HEIGHT, NOT `Size.Y`, AND THE FIRST VERSION OF THIS PROBE GOT IT WRONG.
        // Godot settles an anchored control's SIZE in its own layout pass, so reading `Size.Y`
        // in the same synchronous block returns the height from before the fold — it reported
        // `444 → 444` while the panel's minimum had correctly dropped to 37 and the offsets were
        // already a zero-height rectangle. **The probe was measuring staleness and calling it a
        // bug.** The minimum is what the layout will settle to, and it is available immediately.
        // ⚠️ UNFOLD EVERYTHING FIRST, AND PUT IT BACK AFTERWARDS (D326). This measured whatever
        // state each panel happened to be in, which was fine while every panel started open — and
        // became a FALSE POSITIVE the moment one started folded, because its "open" height was
        // already its folded height and it duly "failed to shrink".
        // *An instrument that assumes a default is an instrument that breaks when the default moves.*
        var wereOpen = new List<bool>(_headers.Count);
        foreach (Button header in _headers)
        {
            wereOpen.Add(header.ButtonPressed);
            header.ButtonPressed = true;
        }

        ForceUpdateTransform();

        var open = new List<float>(_docked.Count);
        foreach ((PanelContainer panel, bool _) in _docked)
        {
            open.Add(panel.GetCombinedMinimumSize().Y);
        }

        foreach (Button header in _headers)
        {
            header.ButtonPressed = false;
        }

        foreach ((PanelContainer panel, bool _) in _docked)
        {
            panel.QueueSort();
        }

        ForceUpdateTransform();

        int stuck = 0;
        for (int i = 0; i < _docked.Count; i++)
        {
            (PanelContainer panel, bool _) = _docked[i];
            if (!panel.Visible)
            {
                continue;
            }

            float folded = panel.GetCombinedMinimumSize().Y;

            // ⛔ AND THE OFFSETS HAVE TO BE A ZERO-HEIGHT RECTANGLE, or the minimum is irrelevant:
            // a panel whose top and bottom are pinned apart renders that far apart whatever it
            // wants to be. That is exactly what `ArrangeDefaults` used to do.
            bool free = Mathf.Abs(panel.OffsetBottom - panel.OffsetTop) < 1f;
            bool shrank = folded < open[i] - 1f && free;
            if (!shrank)
            {
                stuck++;
            }

            GD.Print(
                $"[widths] fold: wants {open[i]:F0} open → {folded:F0} folded, "
                + $"offsets {panel.OffsetTop:F0}..{panel.OffsetBottom:F0}"
                + (free ? string.Empty : " ⛔ PINNED APART")
                + (shrank ? string.Empty : "  ⛔ THE FRAME WILL NOT SHRINK"));
        }

        for (int i = 0; i < _headers.Count; i++)
        {
            _headers[i].ButtonPressed = wereOpen[i];
        }

        ForceUpdateTransform();

        GD.Print(
            stuck == 0
                ? "[widths] fold: ✅ every panel shrinks when folded"
                : $"[widths] fold: ⛔ {stuck} panels keep their full height when folded");
    }

    /// <summary>
    /// ⭐ The inspector holds ALL of a market's description — <b>the `Holding:` line included,
    /// above any fold</b> (D350).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe: *"the market doesn't tell how many units of each item are within."*</b> It did.
    /// The market is a workplace and a store, its description was the longest in the game, and the
    /// line sat one below a 140px scroll with no visible bar. Posed rather than waited for: the
    /// cold start has no market, so the text is the two descriptions a market produces, and the
    /// label's minimum height has to hold every line of it.
    /// </para>
    /// <para>
    /// ⚠️ One thing measured — the label's minimum against its content. The store-first ORDER is
    /// a fact about `DescribeWhatIsAt` and is read there, not here: the cold start has no market to
    /// ask, and a probe that checks its own posed string would be measuring itself.
    /// </para>
    /// </remarks>

    /// <summary>One line per control: how wide it insists on being, and what it is.</summary>
    private static void PrintWidths(Node node, string side, int depth)
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is Control control)
            {
                float wants = control.GetCombinedMinimumSize().X;

                // Only the ones that could actually be pinning a column open. A tree of
                // four hundred lines is the same as no answer at all.
                if (wants >= 200f)
                {
                    string text = control switch
                    {
                        Label label => label.Text,
                        Button button => button.Text,
                        _ => string.Empty,
                    };

                    GD.Print($"[widths] {side} {new string(' ', depth * 2)}{control.GetType().Name} "
                        + $"wants {wants:F0}{(control.Visible ? string.Empty : " (hidden)")}"
                        + $"{(text.Length == 0 ? string.Empty : $" — \"{text}\"")}");
                }
            }

            PrintWidths(child, side, depth + 1);
        }
    }

    /// <summary>Enough of a sentence to recognise it in a probe line.</summary>

    private bool _probed;

    /// <summary>The bottom bar, kept so the width probe can measure it (2026-08-27).</summary>
    private VBoxContainer? _controlBar;
    private int _probeFrames;

    /// <summary>Close the audit log cleanly when the window goes.</summary>
    /// <remarks>
    /// It auto-flushes on every line, so nothing is lost if the process is killed — but
    /// leaving the handle open would keep the file locked against whoever wants to read
    /// it, which is the whole point of writing it.
    /// </remarks>
    public override void _ExitTree() => _audit?.Dispose();

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (_title is not null || _newGame is not null || @event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        // ⭐ WHILE THE PAUSE SCREEN IS UP, ESC RESUMES AND NOTHING ELSE DOES ANYTHING (D516, §5).
        if (ThePauseIsUp)
        {
            KeyOnThePause(key.Keycode);
            return;
        }

        // ⛔ WHILE A MOMENT IS UP, THE KEYBOARD DISMISSES IT AND DOES NOTHING ELSE. A player who
        // hits space to unpause would otherwise resume the village behind a panel that is still
        // covering it — and the speed keys would fight `DismissTheMoment`'s restore. **One thing to
        // do, and the two obvious keys both do it.**
        //
        // ⭐ THIS DELIBERATELY ASKS ABOUT `_momentPanel` ONLY, NOT THE PASSING BANNER (2026-08-27).
        // A moment that does not stop the village must not take the keyboard either — the whole
        // point of it is that play continues, and a banner that swallowed the speed keys for
        // fourteen seconds would be the interruption `Moment.WaitsToBeDismissed` exists to avoid.
        if (_momentPanel is { Visible: true })
        {
            if (key.Keycode is Key.Space or Key.Escape or Key.Enter)
            {
                DismissTheMoment();
            }

            return;
        }

        switch (key.Keycode)
        {
            case Key.Space: SetSpeed(_driver.IsPaused ? _resumeSpeed : 0.0); break;
            case Key.Key1: SetSpeed(1.0); break;
            case Key.Key2: SetSpeed(2.0); break;
            case Key.Key3: SetSpeed(4.0); break;
            case Key.Key4: SetSpeed(10.0); break;

            // ⭐ 5 IS 20x (D706, Joe: *"1x = 1, 2x = 2, 4x = 3, 10x = 4, 20x = 5"*). The 20x button has
            // been on the bar since 2026-08-29; the key was the one missing from the row.
            case Key.Key5 when OS.IsDebugBuild(): SetSpeed(20.0); break; // the dev bar's (hud.md §7, A212)
            case Key.Tab: CycleDetail(); break;
            case Key.P: ToggleWear(); break;

            // ⭐ F5 SAVES, F7 LOADS IT BACK (Joe's play note 2, D816) — one quicksave a village, in its own folder.
            case Key.F5: QuickSave(); break;
            case Key.F7: QuickLoad(); break;

            // ⭐ R TURNS WHAT IS IN YOUR HAND (gridless 2b, D320). Without a key, facing would be
            // a sim capability the player cannot reach — this project's fifth such feature if it
            // shipped that way, and D227's standing rule is that a sim feature is not done until
            // something in the view calls it.
            case Key.R: _map.TurnTheGhost(toTheQuarter: key.ShiftPressed); break;

            // ⭐ ENTER IS "MOVE IT" WHILE A MOVE'S QUESTION IS UP (D947, `move-revamp.md §2.2`); Esc is "Not here", below.
            // And "Rebuild it" while a bridge's rebuild is asked about (D1197, `bridges.md §5.3a`) — the same box.
            case Key.Enter or Key.KpEnter when _map.AQuestionIsAsked: _map.ConfirmTheQuestion(); break;
            case Key.Home: _map.CentreOnTheVillage(); break;

            // ⭐⭐ ESC IS THE CANCEL FOR EVERY TOOL (D327). Right-click used to be, and it is a
            // brush's "take back" now — **a gesture removed without a replacement is a tool the
            // player cannot put down**, so this is not a convenience.
            // ⚠️ Correctly shadowed while a moment panel is up: that branch early-returns above
            // this switch, and Esc there means "dismiss", which is the nearer meaning.
            // ⭐ AND WITH NOTHING IN HAND, ESC CLOSES *WHAT'S HERE* (D390, Joe: *"the what's here
            // window should disappear with the esc button"*) — the ✕'s own path, so the selection
            // clears with it. A tool in hand goes down first; the next Esc closes the window.
            case Key.Escape:
                // ⭐ An open flyout goes first (hud.md §8.2, D879) — the windows' menu is one (D998) — then a tool, then What's
                // here, then the pause.
                if (AFlyoutIsUp)
                {
                    CloseTheFlyout();
                }
                // ⭐ An open question goes next (D1197): the rebuild's is asked from a card with nothing in hand, so it cannot wait
                // for the tool's branch below — "Not now", and a Stone bridge in hand stays there.
                else if (_map.AQuestionIsAsked)
                {
                    _map.DeclineTheQuestion();
                }
                // ⭐ A move steps back first (call 6, D947): the question closes, then the building is let go, then the tool.
                else if (_map.IsPlacing)
                {
                    if (!_map.LetGoFirst())
                    {
                        _map.PutTheToolDown();
                    }
                }
                else if (_whatsHerePanel.Visible)
                {
                    CloseTheWindow(_whatsHerePanel);
                }

                // ⭐ AND WITH NOTHING NEARER OPEN, ESC PAUSES (D516, `title-and-pause.md §5`) — the third step,
                // so a tool and a window still go down first and no Esc that used to close something now pauses.
                else
                {
                    OpenThePause();
                }

                break;

            // The brush's shape, beside its own tools rather than in Settings (Joe's call). The
            // button on the filter row says the same thing; a key is there because sizing with
            // the wheel and shaping with the mouse would be two hands for one brush.
            case Key.B: _map.CycleBrushShape(); break;

            // H hides the furniture, C rolls it up. Two keys because they answer two different
            // wants: "get out of the way, I am watching" and "I need more room to work".
            case Key.H: ToggleFurniture(); break;
            case Key.C: ToggleAllPanels(); break;

            // N is night, and day again (A249) — the strip's sun and moon.
            case Key.N: ToggleTheNight(); break;
        }
    }

    /// <summary>
    /// Cycle how much explanation the map draws: nothing, the selected villager, or
    /// everybody.
    /// </summary>
    private void CycleDetail()
    {
        _detail = _detail switch
        {
            MapDetail.Off => MapDetail.Selected,
            MapDetail.Selected => MapDetail.All,
            _ => MapDetail.Off,
        };

        ShowTheDetail();
        SettingsChanged();
    }

    /// <summary>The one place the Routes button's text is written.</summary>
    private void ShowTheDetail() =>
        _detailButton.Text = _detail switch
        {
            MapDetail.Off => "Routes: off",
            MapDetail.Selected => "Routes: selected",
            _ => "Routes: all",
        };

    /// <summary>Switch the wear overlay (D358), and say so on the button that switched it.</summary>
    /// <remarks>
    /// <b>⛔ ONE PLACE WRITES THE LABEL.</b> The Ground overlay's label was once written in
    /// <see cref="CycleDetail"/>, the Routes button's handler, so pressing Ground flipped the
    /// overlay and left the button insisting <em>"Ground: off"</em> (Joe: <em>"it stays as 'off'
    /// regardless"</em>). Ground is gone (D395, built in D470); the rule stays with Paths.
    /// </remarks>
    private void ToggleWear()
    {
        _map.ShowWear(!_map.WearShown);
        RefreshWearButton();
        SettingsChanged();
    }

    /// <summary>The one place the paths button's text is written.</summary>
    private void RefreshWearButton() =>
        _wearButton.Text = _map.WearShown ? "Paths: ON" : "Paths: off";

    /// <summary>
    /// Change playback speed — ticks per real second, never the size of a tick
    /// (decision D4).
    /// </summary>
    /// <summary>
    /// The one panel that sits over the valley rather than beside it.
    /// </summary>
    /// <remarks>
    /// <b>⭐ EVERY OTHER PANEL LIVES IN A COLUMN so that two of them cannot overlap</b> — the rule
    /// D54/D55 arrived at after a growing panel shoved the map sideways. **This one deliberately
    /// breaks that rule**, because it is the only thing in the game that is meant to be in the
    /// way: the village is paused behind it and nothing else is competing for the space.
    /// </remarks>
    private Button? _libraryButton;
    private Button? _greatLibraryButton;
    private bool _greatLibraryKnown;

    // ⭐ The tier-2 gifts (W12, `specs/gifts.md §5`): shown once earned, starred while owed — the great library's three rules.
    private Button? _fountainButton;
    private bool _fountainKnown;
    private Button? _shiningRockButton;
    private bool _shiningRockKnown;
    private Button? _townHallButton;
    private Button? _quarryButton;
    private Button? _mineButton;
    private Button? _smithyButton;
    private Button? _millButton;
    private Button? _bakeryButton;
    private Button? _tailorButton;
    private Button? _workshopButton;
    private Button? _schoolButton;
    private Button? _breweryButton;
    private Button? _tavernButton;

    // ⭐ The chapel and the church (7B, `faith-chapel.md §4`): learned at the fifth burial, and at eighty ever alive.
    private Button? _chapelButton;
    private Button? _churchButton;

    // ⭐ The orchard and the apiary (7C, `orchards-bees.md §4`): learned together at a forager's find.
    private Button? _orchardButton;
    private Button? _apiaryButton;
    private Button? _herbalistsHutButton;
    private Button? _infirmaryButton;

    // ⭐ The kitchen (7G, `kitchen.md §8`): the creamery and the smokehouse, each learned by doing.
    private Button? _creameryButton;
    private Button? _smokehouseButton;

    // ⭐ The materials (7H, `materials.md §4`): the sawpit, the mason's yard, the clay pit and the kiln, each learned by doing.
    private Button? _sawpitButton;
    private Button? _masonsYardButton;
    private Button? _clayPitButton;
    private Button? _kilnButton;
    private Button? _marketStallButton;

    // ⭐ The cemeteries (W4, `cemetery.md §5`): the small learned at the first death, the gift; the large when a small cemetery's
    // worth are buried (Joe, D1232). The medium is retired: a row with no button (until D1232, three buttons learned together).
    private Button? _smallCemeteryButton;
    private Button? _largeCemeteryButton;
    private Button? _bridgeButton;
    private Button? _stoneBridgeButton;
    private Button? _gravelRoadButton;
    private Button? _cobbledRoadButton;

    /// <summary>The bar's <i>Records</i> (D397) — shown while the hall stands.</summary>
    private Button? _recordsButton;

    /// <summary>Which tab of the build bar is showing.</summary>
    private BuildTab _tab = BuildTab.Build;

    /// <summary>Which category the BUILD tab is narrowed to, or null for ALL.</summary>
    private BuildCategory? _filter;

    /// <summary>True once the village can write, so the library has a button.</summary>
    private bool _literacy;

    /// <summary>True once the founders are gone, so the town hall has one (D252).</summary>
    private bool _foundersGone;

    /// <summary>
    /// True once the town hall stands — the sim's gate for the barn and the trading post (D590, `trade.md §4.1`),
    /// latched like every learned building so the probe can pose it.
    /// </summary>
    private bool _hallTradeKnown;

    /// <summary>
    /// True once the barn may be built (D1160): the town hall stands, or the wandering carter has sold the village beasts
    /// (`CarterTaughtTheBarn`, D1106) — the sim's own <c>IsUnlocked(Barn)</c>, latched apart from the post's. ⛔ Read off the post's latch
    /// until D1160, so a village that bought beasts from the carter before it had a hall was told it could build a barn and never shown
    /// the button: Joe's Willowdale bought 2 cattle and 2 sheep, held owed for twenty years with nowhere to land (his note 9).
    /// </summary>
    private bool _barnKnown;

    /// <summary>Every button on the strip, with what decides whether it is showing.</summary>
    /// <remarks>
    /// ⭐ <b>Built once and shown or hidden, never rebuilt.</b> Tearing the strip down on every
    /// tab press would make the widths unmeasurable — <see cref="ProbeTheControlBar"/> has to be
    /// able to pose the whole thing at once (`specs/build-bar.md §5.3`) — and it would throw away
    /// the library's tint mid-frame.
    /// </remarks>
    private readonly List<(BuildTab Tab, BuildCategory Category, Button Button, BuildingKind? Kind, ToolMark? Mark)> _strip = new();

    /// <summary>The <i>Build homes as</i> buttons (D721) — beside the land brush, kept apart from the strip's tools.</summary>
    private readonly List<(BuildingKind Kind, Button Button)> _homesAs = new();

    /// <summary><i>Rebuild older homes</i> (D723) — beside the <i>Build homes as</i> buttons, shown once a house above the cabin is learned.</summary>
    private CheckBox? _rebuildOlder;




    private HFlowContainer _stripRow = null!;

    /// <summary>What the tab in front of you does — the row that keeps the bar one height.</summary>
    /// <remarks>
    /// ⛔ <b>It replaces <c>_harvestNote</c>, which lived in the strip row and showed on one tab
    /// of three.</b> That is what made the bar change height as Joe switched tabs. This label
    /// sits in the filter row and is written for every tab, so the row is always exactly one
    /// line tall and the bar never moves under the cursor.
    /// </remarks>

    /// <summary>Square or round, for the brush (D327). Sits on the filter row, on every tab.</summary>
    /// <remarks>
    /// ⚠️ Nullable and null-checked in <see cref="RefreshTheStrip"/>, because that method runs from
    /// inside <c>BuildControlPanel</c> before this is assigned — the same ordering hazard
    /// the bar's old height pin guarded against with its two-field test (gone with the tabs, D879).
    /// </remarks>
    private Button? _shapeButton;

    /// <summary>Say which shape the brush is set to, on the button and after every change.</summary>
    private void RelabelTheBrush()
    {
        if (_shapeButton is not null)
        {
            _shapeButton.Text = _map.BrushShapeInHand == BrushShape.Round
                ? "Brush: round"
                : "Brush: square";
        }
    }

    /// <summary>
    /// Show the library only once the village can write, and glow while the gift is unspent.
    /// </summary>
    /// <remarks>
    /// <b>⭐ A BUTTON YOU HAVE BEEN LOOKING AT FOR EIGHTEEN YEARS IS NOT A SURPRISE WHEN IT
    /// UNLOCKS</b> (Joe, from play). Hiding it until literacy is what makes the moment land as a
    /// gift rather than as permission. **The tint clears when the free one is spent**, so the
    /// highlight means *"this is the gift"* rather than *"this is a library"*.
    /// </remarks>
    private void RefreshTheLibraryButton(SimWorld world)
    {
        if (_literacy != world.HasLiteracy)
        {
            _literacy = world.HasLiteracy;
            RefreshTheStrip();
        }

        if (_libraryButton is null)
        {
            return;
        }

        // ⚠️ Owed wins; otherwise a building marked new keeps its gold (D880) — this runs every refresh.
        if (world.AFreeLibraryIsOwed || !_libraryButton.HasMeta(NewMeta))
        {
            UiLook.Tint(_libraryButton, world.AFreeLibraryIsOwed ? UiLook.Owed : UiLook.Text);
        }
        UiIcons.MarkOwed(_libraryButton, world.AFreeLibraryIsOwed);

        // ⭐ THE NAME COMES FROM THE CATALOGUE AND THE STAR IS ADDED TO IT, rather than the word
        // "Library" being typed here. D240 is why: the build bar said *"gatherer's hut"* for a
        // year after the trade became *forager*, because the bar held its own copy of the word.
        _libraryButton.Text = world.AFreeLibraryIsOwed
            ? Titled(world.BuildingsCatalog.NameOf(BuildingKind.Library)) + " ★"
            : Titled(world.BuildingsCatalog.NameOf(BuildingKind.Library));
    }

    /// <summary>
    /// Show the town hall only once the founders are gone, and glow while the gift is unplaced.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE SAME THREE RULES AS THE LIBRARY BUTTON, FOR THE SAME REASON</b> (Joe, from play,
    /// about the library: <i>"the library is in the UI from the beginning — shouldn't it show up
    /// once gifted?"</i>). A button you have been looking at for fifty years is not a surprise
    /// when it unlocks, and the tint means <em>"this is the gift"</em> rather than <em>"this is a
    /// town hall"</em>.
    /// </para>
    /// <para>
    /// <b>⛔ IT DOES NOT GO AWAY ONCE THE HALL STANDS</b>, and the reason is the singleton refusal
    /// (D38): hiding the button would leave a player who pulled theirs down with no way to raise
    /// another, and a control that vanishes is harder to reason about than one that says no.
    /// <b>Pressing it while one stands gets the sentence</b> — <em>"there is only ever one"</em> —
    /// which is `SimWorld.CanBuildAt`'s job, not this method's.
    /// </para>
    /// <para>
    /// ⚠️ <b>The Civic group appears mid-play, which is the failure mode D242 cost an evening on.</b>
    /// The bottom bar grows by a whole category the year the founders die, exactly as it did the
    /// year the village learned to write — and that bug was invisible because <em>every look
    /// anybody takes at the UI is a look at a young village.</em> The bar wraps now
    /// (<c>HFlowContainer</c> + <c>spanWidth</c>), so this is a second category it has to absorb
    /// rather than a second bug. <b>Ask what this bar looks like in year sixty.</b>
    /// </para>
    /// </remarks>
    /// <summary>
    /// Show the quarry once the village has dug its stone by hand (D434, `quarry.md §3.3`).
    /// </summary>
    /// <remarks>
    /// The library button's shape: a flag the strip is rebuilt on when it changes, read from the
    /// sim's one gate (<c>SimWorld.IsUnlocked</c>) so the button and <c>Mark</c> agree. Not a gift
    /// — no tint, no star; the discovery is said in the village log.
    /// </remarks>
    private void RefreshTheQuarryButton(SimWorld world)
    {
        RefreshALearnedButton(world, BuildingKind.Quarry, JobKind.Quarrier, _quarryButton, ref _quarryKnown, ref _quarryTried);

        // The mine is the quarry's twin, learned from the smith's first iron tool (D449).
        RefreshALearnedButton(world, BuildingKind.Mine, JobKind.Miner, _mineButton, ref _mineKnown, ref _mineTried);

        // The mill, learned from reaped wheat, and the bakery from its first flour (D522) — paid for, lit
        // until the first is marked, as the quarry's.
        RefreshALearnedButton(world, BuildingKind.Mill, JobKind.Miller, _millButton, ref _millKnown, ref _millTried);
        RefreshALearnedButton(world, BuildingKind.Bakery, JobKind.Baker, _bakeryButton, ref _bakeryKnown, ref _bakeryTried);

        // The tailor's shop, learned at fifty leather handled (D661, `clothing.md §3.6`) — paid for, lit until the first is marked.
        RefreshALearnedButton(world, BuildingKind.TailorShop, JobKind.Tailor, _tailorButton, ref _tailorKnown, ref _tailorTried);

        // The workshop, learned by felling wood (D678, `workshop-and-the-carpenter.md §4.1a`) — paid for, lit until the first is marked.
        RefreshALearnedButton(world, BuildingKind.Workshop, JobKind.Carpenter, _workshopButton, ref _workshopKnown, ref _workshopTried);

        // ⭐ WOOL AND THE WOOL COAT APPEAR WITH THE FIRST SHEEP (W10, call 8). Not a building's flag, so nothing else would refresh
        // the lists the day a flock lands: asked once a sim day (a walk of the workplaces), never per frame (CLAUDE.md).
        ulong day = world.Tick / (ulong)System.Math.Max(1, world.Config.TicksPerDay);
        if (day != _woolAskedOn || !ReferenceEquals(world, _woolAskedOf))
        {
            (_woolAskedOn, _woolAskedOf) = (day, world);
            bool wool = world.WoolIsKnown();

            // ⭐ AND THE WILD'S KINDS WITH THE FIRST ONE HAD (7E, `wild-split.md §5.5`): the first nuts of an autumn, the first venison home
            // — the sim's own answer, latched here once a day as wool's is, so the lists show a kind the day it comes in.
            // ⭐ 7F (`farmyard.md §0` call 8): and the farmyard's pork, chicken and eggs, by the same rule.
            var wild = new HashSet<Goods>();
            foreach (Goods kind in KnownOnceHad(world))
            {
                if (world.KnowsOf(kind))
                {
                    wild.Add(kind);
                }
            }

            if (wool != _woolKnown || !wild.SetEquals(_wildHad))
            {
                _woolKnown = wool;
                _wildHad = wild;
                RefreshTheStrip();
            }
        }

        // ⭐ Barley, a forager's find (W7, D824) — a crop, not a building, so no button to light: the flag the stock limits,
        // the cart and the bar's more ▾ read (`KnowsOf`'s crop answer), latched as the others are, so they cannot disagree.
        _barleyKnown |= world.BarleyLearned;

        // ⭐ Rye at the first dry year's telling, and the kitchen garden at the first cottage's spring (7D) — latched the same way.
        _ryeKnown |= world.RyeLearned;
        _gardenKnown |= world.GardenLearned;

        // The school, learned once a library stands (D755, `school-and-education.md §12.1`) — paid for, lit until the first is marked.
        RefreshALearnedButton(world, BuildingKind.School, JobKind.Teacher, _schoolButton, ref _schoolKnown, ref _schoolTried);

        // ⭐ The brewery and the tavern, learned with barley at the forager's find (W3, Joe's call 2A, D834) — lit until marked.
        RefreshALearnedButton(world, BuildingKind.Brewery, JobKind.Brewer, _breweryButton, ref _breweryKnown, ref _breweryTried);
        RefreshALearnedButton(world, BuildingKind.Tavern, JobKind.TavernKeeper, _tavernButton, ref _tavernKnown, ref _tavernTried);

        // ⭐ The chapel and the large cemetery when a small cemetery's worth are buried, the church at the fortieth burial (7B,
        // `faith-chapel.md §0`; Joe, D1232) — lit until marked. The church and the large have no trade of their own (the priest and
        // the groundskeeper work at more than one), so only their own sites mark them tried.
        RefreshALearnedButton(world, BuildingKind.Chapel, JobKind.Priest, _chapelButton, ref _chapelKnown, ref _chapelTried);
        RefreshALearnedButton(world, BuildingKind.Church, null, _churchButton, ref _churchKnown, ref _churchTried);
        RefreshALearnedButton(world, BuildingKind.CemeteryLarge, null, _largeCemeteryButton, ref _largeCemeteryKnown, ref _largeCemeteryTried);

        // ⭐ The orchard and the apiary, learned together at a forager's find (7C, `orchards-bees.md §5.4`; Joe's call 2) — lit until
        // marked. The orchard's trade is the farmer's, who works the farmhouse too, so only its own site marks it tried.
        RefreshALearnedButton(world, BuildingKind.Orchard, null, _orchardButton, ref _orchardKnown, ref _orchardTried);
        RefreshALearnedButton(world, BuildingKind.Apiary, JobKind.Beekeeper, _apiaryButton, ref _apiaryKnown, ref _apiaryTried);

        // ⭐ The herbalist's hut, learned at the village's first illness (W6 piece 2, `health.md §6.3`) — lit until marked.
        RefreshALearnedButton(world, BuildingKind.HerbalistsHut, JobKind.Herbalist, _herbalistsHutButton, ref _herbalistsHutKnown,
            ref _herbalistsHutTried);

        // ⭐ The infirmary, learned at the first outbreak (W6 piece 3, `health.md §7.2`) — lit until marked. No trade: the herbalist
        // already works at the hut, so only an infirmary's own site marks it tried (the market stall's way).
        RefreshALearnedButton(world, BuildingKind.Infirmary, null, _infirmaryButton, ref _infirmaryKnown, ref _infirmaryTried);

        // ⭐ The creamery and the smokehouse (7G, `kitchen.md §5.5`) — each learned by doing, lit until marked.
        RefreshALearnedButton(world, BuildingKind.Creamery, JobKind.DairyHand, _creameryButton, ref _creameryKnown, ref _creameryTried);
        RefreshALearnedButton(world, BuildingKind.Smokehouse, JobKind.Smoker, _smokehouseButton, ref _smokehouseKnown, ref _smokehouseTried);

        // ⭐ The materials' four (7H, `materials.md §4`) — each learned by doing, lit until marked. ⚠️ Known means markable: the kiln waits on
        // cut stone as well as its own learning (`WhyNotYet`), so its button lights the day both are true.
        RefreshALearnedButton(world, BuildingKind.Sawpit, JobKind.Sawyer, _sawpitButton, ref _sawpitKnown, ref _sawpitTried);
        RefreshALearnedButton(world, BuildingKind.MasonsYard, JobKind.Mason, _masonsYardButton, ref _masonsYardKnown, ref _masonsYardTried);
        RefreshALearnedButton(world, BuildingKind.ClayPit, JobKind.ClayDigger, _clayPitButton, ref _clayPitKnown, ref _clayPitTried);
        RefreshALearnedButton(world, BuildingKind.Kiln, JobKind.Potter, _kilnButton, ref _kilnKnown, ref _kilnTried);

        // ⭐ The market stall, learned by the long walk (W14, `market-stand.md §5.4`) — lit until the first is marked. No trade:
        // the marketer already works at the market, so only a stall's own site marks it tried.
        RefreshALearnedButton(world, BuildingKind.MarketStall, null, _marketStallButton, ref _marketStallKnown, ref _marketStallTried);

        // ⭐ The bridges (D546): the wooden one when the village has held enough people, the stone one when
        // feet have crossed enough — lit until the first is marked, as the quarry's. No trade works there.
        RefreshALearnedButton(world, BuildingKind.Bridge, null, _bridgeButton, ref _bridgeKnown, ref _bridgeTried);
        RefreshALearnedButton(world, BuildingKind.StoneBridge, null, _stoneBridgeButton, ref _stoneBridgeKnown, ref _stoneBridgeTried);

        // ⭐ The roads (W9, A336): gravel while a quarry stands, cobbles while a master builder lives — lit until the first
        // stretch is staked. Not latched in the sim: either can be lost again, and the button goes with it.
        RefreshALearnedButton(world, BuildingKind.GravelRoad, null, _gravelRoadButton, ref _gravelRoadKnown, ref _gravelRoadTried);
        RefreshALearnedButton(world, BuildingKind.CobbledRoad, null, _cobbledRoadButton, ref _cobbledRoadKnown, ref _cobbledRoadTried);

        // ⭐ The houses (D721): a choice on the brush's bar rather than a building to place, so nothing to light as a gift.
        RefreshAHouseTier(world, BuildingKind.Cottage, ref _cottageKnown);
        RefreshAHouseTier(world, BuildingKind.Manor, ref _manorKnown);
    }

    /// <summary>A house the family tree has taught — its <i>Build homes as</i> button shown from then on (D721).</summary>
    private void RefreshAHouseTier(SimWorld world, BuildingKind dwelling, ref bool knownSoFar)
    {
        bool known = world.IsUnlocked(dwelling);
        if (knownSoFar != known)
        {
            knownSoFar = known;
            RefreshTheStrip();
        }
    }

    /// <summary>A building learned by doing — the quarry, the mine — on the bar (D440, D449).</summary>
    private void RefreshALearnedButton(
        SimWorld world, BuildingKind kind, JobKind? trade, Button? button, ref bool knownSoFar, ref bool tried)
    {
        bool known = world.IsUnlocked(kind);
        if (knownSoFar != known)
        {
            knownSoFar = known;
            RefreshTheStrip();
        }

        // ⭐ Lit like a gift until the first one is marked (Joe, D440) — something new to find on
        // the bar — but no ★ and no free timber: it is paid for. ⛔ Latched, not asked every frame
        // (CLAUDE.md): the scan of the workplaces runs only between the unlock and the first one
        // marked, and never again once one has been.
        if (button is not null && known && !tried)
        {
            tried = world.Workplaces.Exists(w => w.Kind == trade || w.Construction?.Kind == kind)
                || world.Bridges.Exists(b => b.Kind == kind);
            UiLook.Tint(button, tried ? UiLook.Text : UiLook.Owed);
            UiIcons.MarkOwed(button, !tried);
        }
    }

    private bool _quarryKnown;
    private bool _quarryTried;

    /// <summary>Whether the lists show wool and the wool coat (W10, call 8) — <see cref="SimWorld.WoolIsKnown"/>, asked once a day.</summary>
    private bool _woolKnown;

    /// <summary>The wild's kinds the village has had (7E) — <see cref="SimWorld.KnowsOf(Goods)"/>, asked once a day with wool.</summary>
    private HashSet<Goods> _wildHad = new();

    /// <summary>
    /// The goods known only once the village has had one (7E's wild kinds, `wild-split.md §5.5`; 7F's farmyard goods, `farmyard.md §0`
    /// call 8) — the set <see cref="_wildHad"/> latches once a sim day.
    /// </summary>
    private static IEnumerable<Goods> KnownOnceHad(SimWorld world) =>
        world.GoodsCatalog.ForagedKinds.Concat(world.GoodsCatalog.Game)
            .Concat(Enumerable.Range(0, world.GoodsCatalog.Count).Select(g => (Goods)g).Where(world.IsAFarmyardGood));
    private ulong _woolAskedOn = ulong.MaxValue;
    private SimWorld? _woolAskedOf;
    private bool _mineKnown;
    private bool _mineTried;
    private bool _millKnown;
    private bool _millTried;
    private bool _bakeryKnown;
    private bool _bakeryTried;
    private bool _tailorKnown;
    private bool _tailorTried;
    private bool _workshopKnown;
    private bool _workshopTried;

    /// <summary>Barley learned (W7) — latched from <c>SimWorld.BarleyLearned</c>; the spoilers probe poses it with the rest.</summary>
    private bool _barleyKnown;

    /// <summary>Rye and the kitchen garden learned (7D) — latched from <c>SimWorld</c>; the spoilers probe poses them with the rest.</summary>
    private bool _ryeKnown;
    private bool _gardenKnown;
    private bool _schoolKnown;
    private bool _schoolTried;
    private bool _breweryKnown;
    private bool _breweryTried;
    private bool _tavernKnown;
    private bool _tavernTried;
    private bool _chapelKnown;
    private bool _chapelTried;
    private bool _orchardKnown;
    private bool _orchardTried;
    private bool _apiaryKnown;
    private bool _apiaryTried;
    private bool _largeCemeteryKnown;
    private bool _largeCemeteryTried;
    private bool _churchKnown;
    private bool _churchTried;
    private bool _herbalistsHutKnown;
    private bool _herbalistsHutTried;
    private bool _infirmaryKnown;
    private bool _infirmaryTried;
    private bool _creameryKnown;
    private bool _creameryTried;
    private bool _smokehouseKnown;
    private bool _smokehouseTried;
    private bool _sawpitKnown;
    private bool _sawpitTried;
    private bool _masonsYardKnown;
    private bool _masonsYardTried;
    private bool _clayPitKnown;
    private bool _clayPitTried;
    private bool _kilnKnown;
    private bool _kilnTried;
    private bool _marketStallKnown;
    private bool _marketStallTried;
    private bool _bridgeKnown;
    private bool _bridgeTried;
    private bool _stoneBridgeKnown;
    private bool _stoneBridgeTried;
    private bool _gravelRoadKnown;
    private bool _gravelRoadTried;
    private bool _cobbledRoadKnown;
    private bool _cobbledRoadTried;
    private bool _cottageKnown;
    private bool _manorKnown;
    private bool _smithyKnown;

    /// <summary>The cemeteries learned (W4) — latched from <c>SimWorld.IsUnlocked</c>, the three at once.</summary>
    private bool _cemeteryKnown;

    /// <summary>
    /// Show the small cemetery once somebody has died (the large has its own count since D1232), and gold and ★ on it while it is the unplaced gift
    /// (W4, D906) — the smithy's rules, one gift over.
    /// </summary>
    private void RefreshTheCemeteryButtons(SimWorld world)
    {
        bool known = world.IsUnlocked(BuildingKind.CemeterySmall);
        if (_cemeteryKnown != known)
        {
            _cemeteryKnown = known;
            RefreshTheStrip();
        }

        if (_smallCemeteryButton is null)
        {
            return;
        }

        if (world.AFreeCemeteryIsOwed || !_smallCemeteryButton.HasMeta(NewMeta))
        {
            UiLook.Tint(_smallCemeteryButton, world.AFreeCemeteryIsOwed ? UiLook.Owed : UiLook.Text);
        }

        UiIcons.MarkOwed(_smallCemeteryButton, world.AFreeCemeteryIsOwed);
        string name = Titled(world.BuildingsCatalog.NameOf(BuildingKind.CemeterySmall));
        _smallCemeteryButton.Text = world.AFreeCemeteryIsOwed ? name + " ★" : name;
    }

    /// <summary>
    /// Show the smithy once the village has dug its iron, gold and ★ while the gift is unplaced
    /// (D444) — the library button's three rules, one gift over.
    /// </summary>
    /// <summary>⭐ The great library's button (W5, D922): shown once every technique is known, starred while its gift is owed.</summary>
    private void RefreshTheGreatLibraryButton(SimWorld world)
    {
        bool known = world.IsUnlocked(BuildingKind.GreatLibrary);
        if (_greatLibraryKnown != known)
        {
            _greatLibraryKnown = known;
            RefreshTheStrip();
        }

        if (_greatLibraryButton is null)
        {
            return;
        }

        if (world.AFreeGreatLibraryIsOwed || !_greatLibraryButton.HasMeta(NewMeta))
        {
            UiLook.Tint(_greatLibraryButton, world.AFreeGreatLibraryIsOwed ? UiLook.Owed : UiLook.Text);
        }
        UiIcons.MarkOwed(_greatLibraryButton, world.AFreeGreatLibraryIsOwed);
        _greatLibraryButton.Text = world.AFreeGreatLibraryIsOwed
            ? Titled(world.BuildingsCatalog.NameOf(BuildingKind.GreatLibrary)) + " ★"
            : Titled(world.BuildingsCatalog.NameOf(BuildingKind.GreatLibrary));
    }

    /// <summary>⭐ A tier-2 gift's button (W12): shown once its checklist is done, starred while its gift is owed.</summary>
    private void RefreshATierTwoButton(SimWorld world, BuildingKind kind, bool owed, ref bool known, Button? button)
    {
        bool now = world.IsUnlocked(kind);
        if (known != now)
        {
            known = now;
            RefreshTheStrip();
        }

        if (button is null)
        {
            return;
        }

        if (owed || !button.HasMeta(NewMeta))
        {
            UiLook.Tint(button, owed ? UiLook.Owed : UiLook.Text);
        }

        UiIcons.MarkOwed(button, owed);
        string name = Titled(world.BuildingsCatalog.NameOf(kind));
        button.Text = owed ? name + " ★" : name;
    }

    private void RefreshTheSmithyButton(SimWorld world)
    {
        bool known = world.IsUnlocked(BuildingKind.Smithy);
        if (_smithyKnown != known)
        {
            _smithyKnown = known;
            RefreshTheStrip();
        }

        if (_smithyButton is null)
        {
            return;
        }

        // ⚠️ Owed wins; otherwise a building marked new keeps its gold (D880) — this runs every refresh.
        if (world.AFreeSmithyIsOwed || !_smithyButton.HasMeta(NewMeta))
        {
            UiLook.Tint(_smithyButton, world.AFreeSmithyIsOwed ? UiLook.Owed : UiLook.Text);
        }
        UiIcons.MarkOwed(_smithyButton, world.AFreeSmithyIsOwed);
        _smithyButton.Text = world.AFreeSmithyIsOwed
            ? Titled(world.BuildingsCatalog.NameOf(BuildingKind.Smithy)) + " ★"
            : Titled(world.BuildingsCatalog.NameOf(BuildingKind.Smithy));
    }

    private Button? _treeButton;
    private Button? _seeTheTree;

    /// <summary>The id the full-screen tick is remembered by in the settings file's toggles (D816).</summary>
    internal const string FullScreenToggle = "full_screen";

    /// <summary>Whether the window was last asked to be full screen — what the tick says, read back by the probe.</summary>
    private bool _fullScreen;

    /// <summary>The window full screen or in a window (D816). Headless, the display ignores it and the wish is still kept.</summary>
    private void SetFullScreen(bool on)
    {
        _fullScreen = on;
        DisplayServer.WindowSetMode(on ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }

    /// <summary>
    /// ⭐ What the player calls the tech tree: <b>Lore</b> (Joe, 2026-11-21, play note 6; D815). The words he sees only — the
    /// data's <c>techniques</c>, the save's <c>shown_the_tech_tree</c> and the code's names keep theirs, so no save or mod
    /// breaks. The window was <i>"Tree"</i> until then, and a settings file that remembers it is read by
    /// <see cref="FormerTitles"/>.
    /// </summary>
    internal const string LoreTitle = "Lore";

    /// <summary>
    /// The roster's title — the window the settings file remembers it by. <i>People</i> since D876 (call 8, A215: shorter on the
    /// windows' column, and the title follows); <see cref="FormerTitles"/> keeps what <i>The village</i> remembered.
    /// </summary>
    internal const string RosterTitle = "People";

    /// <summary>The stock limits' window — <i>Stores</i> since D876 (call 8); it was <i>Stock limits</i>.</summary>
    internal const string StoresTitle = "Stores";
    private PanelContainer _treePanel = null!;
    private TechTreeView _treeView = null!;
    private bool _treeEverOpened;
    private ulong _treeSeason = ulong.MaxValue;

    /// <summary>
    /// ⭐ Lore at its fullest fits the worst screen and says everything it holds — <b>a probe line</b> (`lore-panel.md §6`,
    /// replacing D443's card check; traps 138/139: assert the budget, not only the behaviour inside it).
    /// </summary>
    /// <remarks>
    /// Posed with every technique in progress, one short of its bar (the bar and the longest words a chip and the band
    /// carry), at the UI dial's 100 % and at its biggest on this screen — the game lays out at 1280 × 800 and stretches, so
    /// the dial is the squeeze (§3.5). Posed in the view, never written to the sim; the dial is put back.
    /// </remarks>
    private string TheTreeHoldsItsShape()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        float dial = _uiScale;

        _treePanel.Visible = true;

        // ⭐ D1210 (`paving.md §11.5`): the roads say who holds them — posed at their longest, a technique lost with one long name
        // and the nearest another.
        string? LongestHolding(TechNodeRow node) => node.Condition switch
        {
            TechCondition.KnowsTechnique => "Lost with Wilhelmina Thistlewood. A master builder can work it out again. "
                + "The nearest: Bartholomew Ashworth, 19 years as a builder.",
            TechCondition.QuarryStands => "Known — while a quarry stands. It is in the build menu.",
            _ => null,
        };

        // ⭐ D1210: a known road ticked in the warning ink while only people hold it, in the known ink once written.
        _treeView.Show(
            world,
            node => (node.Condition is TechCondition.KnowsTechnique or TechCondition.QuarryStands ? TechState.Known : TechState.InSight, 1, 1),
            node => node.Condition == TechCondition.KnowsTechnique,
            _ => null);
        foreach ((string id, Color want, string why) in new[]
        {
            ("cobbled-roads", UiLook.Warned, "held only in people"),
            ("gravel-roads", UiLook.Known, "a quarry standing"),
        })
        {
            if (_treeView.TickInkOf(id) is not Color ink || ink != want)
            {
                faults.Add($"{id} known with {why} is not ticked in its ink");
            }
        }

        _treeView.Show(
            world,
            node =>
            {
                (int _, int of) = TechTree.ProgressOf(world, node);
                return (TechState.InSight, Math.Max(1, of - 1), Math.Max(2, of));
            },
            _ => false,
            LongestHolding);
        ForceUpdateTransform();

        // Every trunk with a technique has its lane, in the data's order, and no other (Joe's call 1, D978).
        IReadOnlyList<TechNodeRow> nodes = world.Config.TechNodeRows;
        string[] wanted = world.Config.TechTrunkRows
            .Where(t => nodes.Any(n => TechTree.TrunkOf(nodes, n) == t.Id))
            .Select(t => t.Id)
            .ToArray();
        string[] lanes = _treeView.Lanes.Select(l => l.Trunk).ToArray();
        if (!wanted.SequenceEqual(lanes))
        {
            faults.Add($"lanes {string.Join(",", lanes)} for trunks {string.Join(",", wanted)}");
        }

        // Every technique a chip, inside its own lane, overlapping no other; the band below every lane.
        var chips = _treeView.Chips().ToList();
        if (chips.Count != nodes.Count)
        {
            faults.Add($"{chips.Count} chips for {nodes.Count} techniques");
        }

        foreach ((string id, TechTreeView.Look _, Rect2 rect) in chips)
        {
            string? trunk = TechTree.TrunkOf(nodes, nodes.First(n => n.Id == id));
            (string Trunk, Rect2 Rect) lane = _treeView.Lanes.FirstOrDefault(l => l.Trunk == trunk);
            if (rect.Position.Y < lane.Rect.Position.Y - 0.5f || rect.End.Y > lane.Rect.End.Y + 0.5f)
            {
                faults.Add($"{id} outside its lane");
            }

            if (chips.Any(o => o.Id != id && o.Rect.Intersects(rect)))
            {
                faults.Add($"{id} overlaps another chip");
            }
        }

        Rect2 band = _treeView.BandRect;
        foreach ((string trunk, Rect2 rect) in _treeView.Lanes)
        {
            if (band.Position.Y < rect.End.Y)
            {
                faults.Add($"the band overlaps the {trunk} lane");
            }
        }

        // Every chip holds its words at its size.
        float chipNeeds = 0f;
        foreach (Vector2 needs in _treeView.ChipsNeed())
        {
            chipNeeds = Mathf.Max(chipNeeds, needs.Y);
            if (needs.X > TechTreeView.ChipWidth + 1f || needs.Y > TechTreeView.ChipHeight + 1f)
            {
                faults.Add($"a chip needs {needs.X:F0}×{needs.Y:F0}, more than its {TechTreeView.ChipWidth:F0}×{TechTreeView.ChipHeight:F0}");
                break;
            }
        }

        // The band holds the longest of what it can say, hovered or not.
        float bandNeeds = 0f;
        string longest = string.Empty;
        foreach (string? id in nodes.Select(n => (string?)n.Id).Append(null))
        {
            _treeView.Hover(id);
            if (_treeView.BandWants > bandNeeds)
            {
                bandNeeds = _treeView.BandWants;
                longest = id ?? "nothing hovered";
            }
        }

        // ⭐ D1210: a road's band says who holds it, in place of how far.
        _treeView.Hover("cobbled-roads");
        if (!_treeView.BandFar.StartsWith("Lost with Wilhelmina Thistlewood.", StringComparison.Ordinal))
        {
            faults.Add($"cobbled-roads' band says \"{_treeView.BandFar}\", not who holds it");
        }

        _treeView.Hover(null);
        if (bandNeeds > TechTreeView.BandHeight + 1f)
        {
            faults.Add($"the band needs {bandNeeds:F0} for {longest}, more than its {TechTreeView.BandHeight:F0}");
        }

        int trimming = _treeView.Labels().Count(l => l.ClipText || l.TextOverrunBehavior != TextServer.OverrunBehavior.NoTrimming);
        if (trimming > 0)
        {
            faults.Add($"{trimming} label(s) may trim");
        }

        // ⭐ It fits the smallest screen the game lays out on — the project's 1280 × 800, whatever window the probe has —
        // at the dial's 100 %, and at its biggest drawn no smaller than the floor (§3.5, D978).
        var smallest = new Vector2(
            (int)ProjectSettings.GetSetting("display/window/size/viewport_width"),
            (int)ProjectSettings.GetSetting("display/window/size/viewport_height"));
        _uiScale = DrawnScale(PlayerSettings.DefaultUiScalePercent);
        (Vector2 roomUsual, float atUsual) = FitTheTree(smallest);
        _uiScale = DrawnScale(PlayerSettings.LargestUiScalePercent);
        (Vector2 roomWorst, float atWorst) = FitTheTree(smallest);
        Vector2 natural = _treeView.Natural;
        if (natural.X * atUsual > roomUsual.X + 1f || natural.Y * atUsual > roomUsual.Y + 1f)
        {
            faults.Add($"at the dial's {PlayerSettings.DefaultUiScalePercent}% it needs {natural.X:F0}×{natural.Y:F0} at {atUsual:P0} against a room of {roomUsual.X:F0}×{roomUsual.Y:F0}");
        }

        if (natural.X * atWorst > roomWorst.X + 1f || natural.Y * atWorst > roomWorst.Y + 1f)
        {
            faults.Add($"at the dial's {PlayerSettings.LargestUiScalePercent}% it needs {natural.X:F0}×{natural.Y:F0} at {atWorst:P0} against a room of {roomWorst.X:F0}×{roomWorst.Y:F0} — past the floor");
        }

        _uiScale = dial;
        FitTheTree();
        _treePanel.Visible = false;

        return faults.Count == 0
            ? $"[widths] tech tree: ✅ {chips.Count} chips in {lanes.Length} lanes ({string.Join(", ", lanes)}); {natural.X:F0}×{natural.Y:F0}; on {smallest.X:F0}×{smallest.Y:F0} "
                + $"at the dial's {PlayerSettings.DefaultUiScalePercent}% drawn at {atUsual:P0} (room {roomUsual.X:F0}×{roomUsual.Y:F0}), at its {PlayerSettings.LargestUiScalePercent}% at {atWorst:P0} "
                + $"(room {roomWorst.X:F0}×{roomWorst.Y:F0}; floor {TechTreeView.Floor:P0}); the chips need {chipNeeds:F0} of {TechTreeView.ChipHeight:F0}; "
                + $"the band needs {bandNeeds:F0} of {TechTreeView.BandHeight:F0} ({longest}), below every lane; no label trims"
            : $"[widths] tech tree: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ The room the screen gives Lore — the screen above the tool bar, less the window's own title and caption, in the
    /// panel's units at the dial's scale — and the view fitted to it (`lore-panel.md §3.5`). Lore may lie over the top bar
    /// while it is read; it never runs under the tool bar.
    /// </summary>
    private (Vector2 Room, float DrawnAt) FitTheTree(Vector2? screen = null)
    {
        Vector2 on = screen ?? Size;
        float bar = _toolBarPanel.Size.Y * _uiScale;
        Vector2 chrome = _treePanel.GetCombinedMinimumSize() - _treeView.CustomMinimumSize;
        var room = new Vector2(
            ((on.X - (2f * Edge)) / _uiScale) - chrome.X,
            ((on.Y - bar - (2f * Edge)) / _uiScale) - chrome.Y);
        return (room, _treeView.Fit(room));
    }

    /// <summary>
    /// Fit Lore when it was asked to be (opened, rebuilt) or when the screen or the dial changed — a comparison a frame, the
    /// work only then. ⚠️ Not on the frame it is asked: the caption wraps to the panel's width, so the window's chrome is
    /// only honest once it has been laid out (the mock read 1,759 for it on the first frame). Three passes, so the caption
    /// re-wrapping at the fitted width settles; on opening, the last pass brings the window wholly on screen (§3.5).
    /// </summary>
    private void FitTheTreeWhenAsked()
    {
        if (!_treePanel.Visible)
        {
            return;
        }

        if (Size != _treeFittedFor || !Mathf.IsEqualApprox(_uiScale, _treeFittedAt))
        {
            _treeFittedFor = Size;
            _treeFittedAt = _uiScale;
            _treeFitPasses = Math.Max(_treeFitPasses, 3);
        }

        if (_treeFitPasses <= 0 || ++_treeSettled < 2)
        {
            return;
        }

        FitTheTree();
        if (--_treeFitPasses == 0 && _treeComesOnScreen)
        {
            _treeComesOnScreen = false;
            float bar = _toolBarPanel.Size.Y * _uiScale;
            Vector2 corner = DrawnTopLeft(_treePanel);
            Vector2 to = WhollyOnScreen(corner, _treePanel.Size * _uiScale, Size - new Vector2(0f, bar));
            MovePanel(_treePanel, to - corner);
        }
    }

    /// <summary>Ask for <see cref="FitTheTreeWhenAsked"/>'s passes — on opening (and then on screen) or on a rebuild.</summary>
    private void AskTheTreeToFit(bool comeOnScreen)
    {
        _treeFitPasses = 3;
        _treeSettled = 0;
        _treeComesOnScreen |= comeOnScreen;
    }

    private int _treeFitPasses;
    private int _treeSettled;
    private bool _treeComesOnScreen;
    private Vector2 _treeFittedFor;
    private float _treeFittedAt;

    private void BuildTheTreePanel()
    {
        VBoxContainer body = Floating(
            Edge + DefaultPanelWidth + 16f, Edge + 40f, TreeWidth, 0f, Corner.TopLeft, LoreTitle, startOpen: true, fitsItself: true);

        _treePanel = _panels[^1];
        _treePanel.Visible = false;
        _windows[^1].Wanted = false;

        // One line, never wrapped: the window's chrome is then the same before a layout pass as after, so Lore can be
        // fitted the frame it is asked (`lore-panel.md §3.5`). It is narrower than the narrowest tree at the floor.
        Label caption = Caption("What the village may yet learn, and what each will take. Nothing here is "
            + "clicked — it is done.");
        caption.AutowrapMode = TextServer.AutowrapMode.Off;
        body.AddChild(caption);
        _treeView = new TechTreeView();
        body.AddChild(_treeView);
    }

    /// <summary>The tree's window's starting width — the panel grows to its lanes (`lore-panel.md §3.5`).</summary>
    private const float TreeWidth = 640f;

    /// <summary>The button follows the sim's flag; an open tree is re-read once a season, never per frame.</summary>
    private void RefreshTheTree(SimWorld world)
    {
        if (_treeButton is not null)
        {
            _treeButton.Visible = world.ShownTheTechTree;
        }

        // ⭐ B2 (D486): not offered until the tech tree is first unlocked — its word on the column is `_treeButton` itself.

        ulong season = world.Tick / (ulong)world.Config.TicksPerSeason;
        if (_treePanel.Visible && season != _treeSeason)
        {
            _treeSeason = season;
            _treeView.Show(world);
            AskTheTreeToFit(comeOnScreen: false);
        }
    }

    private void ToggleTheTree()
    {
        if (_treePanel.Visible)
        {
            CloseTheWindow(_treePanel);
            return;
        }

        OpenTheTree();
    }

    private void OpenTheTree()
    {
        _treeEverOpened = true;
        if (WindowOf(_treePanel) is ShellWindow window)
        {
            window.Wanted = true;
            window.Toggle?.SetPressedNoSignal(true);
        }

        _treePanel.Visible = true;
        _treeSeason = _loop.World.Tick / (ulong)_loop.World.Config.TicksPerSeason;
        _treeView.Show(_loop.World);

        // Read whole, so it opens in front of the windows already open, as a selected card comes forward (`lore-panel.md §3.5`).
        _treePanel.MoveToFront();
        AskTheTreeToFit(comeOnScreen: true);
    }

    private void RefreshTheTownHallButton(SimWorld world)
    {
        if (_foundersGone != world.SaidTheFoundersAreGone)
        {
            _foundersGone = world.SaidTheFoundersAreGone;
            RefreshTheStrip();
        }

        // The barn and the post wait for the hall to stand (D590) — the sim's `WhyNotYet`, latched here.
        bool tradeKnown = world.IsUnlocked(BuildingKind.TradingPost);
        if (_hallTradeKnown != tradeKnown)
        {
            _hallTradeKnown = tradeKnown;
            RefreshTheStrip();
        }

        bool barnKnown = world.IsUnlocked(BuildingKind.Barn);
        if (_barnKnown != barnKnown)
        {
            _barnKnown = barnKnown;
            RefreshTheStrip();
        }

        if (_recordsButton is not null)
        {
            _recordsButton.Visible = world.TownHall is not null;
        }

        if (_townHallButton is null)
        {
            return;
        }

        // ⚠️ Owed wins; otherwise a building marked new keeps its gold (D880) — this runs every refresh.
        if (world.ATownHallIsOwed || !_townHallButton.HasMeta(NewMeta))
        {
            UiLook.Tint(_townHallButton, world.ATownHallIsOwed ? UiLook.Owed : UiLook.Text);
        }
        UiIcons.MarkOwed(_townHallButton, world.ATownHallIsOwed);

        _townHallButton.Text = world.ATownHallIsOwed
            ? Titled(world.BuildingsCatalog.NameOf(BuildingKind.TownHall)) + " ★"
            : Titled(world.BuildingsCatalog.NameOf(BuildingKind.TownHall));
    }

    private PanelContainer? _momentPanel;
    private Label _momentTitle = null!;
    private VBoxContainer _momentParagraphs = null!;
    /// <summary>The speed the player had set before an alert slowed the village down.</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ AN ALERT SLOWS THE VILLAGE TO 1×; IT DOES NOT STOP IT</b> (Joe, 2026-08-30):
    /// *"they should both slow the game down to 1x. If it was already at 1x no change. Presently
    /// gifts pause the game; slow it down to 1x only … after acknowledging the alert, the game
    /// goes back to whatever speed the user was at before the alert."*
    /// </para>
    /// <para>
    /// ⛔ <b>WHAT THAT REPLACES, AND WHY THE OLD ARGUMENT NO LONGER HOLDS.</b> The gift modal used
    /// to pause outright, on the reasoning that *"at 4× or 10× an unpaused panel slides past
    /// unread"*. **A panel does not slide past at 1×** — that was an argument against 10×, and it
    /// is answered by slowing down rather than by stopping. ⭐ Slowing keeps §1.2's promise
    /// (interruptions remove time pressure, never add it) **without taking the village away from
    /// the player mid-look**, which is what a hard pause does to a discovery worth watching.
    /// </para>
    /// <para>
    /// ⚠️ <b>ONE HOLD SHARED BY BOTH KINDS OF ALERT, AND THAT IS NOT TIDINESS.</b> A passing
    /// banner can still be up when a gift modal arrives. Two independent remember-and-restore
    /// pairs would have the second one record **1×** as *"the speed the player was at"* and hand
    /// that back — quietly stealing the 10× they actually chose. The first alert to slow the
    /// village takes the hold; the last one to leave gives it back.
    /// </para>
    /// </remarks>
    private double _speedBeforeTheAlert = 1.0;

    /// <summary>True while an alert is holding the village at 1×.</summary>
    private bool _slowedForAnAlert;

    /// <summary>Whether the village goes back to the player's speed once the alerts are gone — the player's choice, off by default.</summary>
    /// <remarks>
    /// ⭐ <b>D578 amends D268</b> (Joe, 2026-10-13): <i>"after the pop-up is dismissed, it should leave the timer at 1x. it
    /// should not remember/revert to the previous game speed as i have previously asked for. ive play tested a lot and
    /// its kind of weird to go back to max speed. actually, that should be an option in game settings … default to
    /// off."</i> Every alert still slows the village to 1× and the hold is still shared (the remarks above); only the
    /// hand-back asks this. A tick under <i>Alerts</i> in Settings, remembered in <c>settings.json</c> — the player's,
    /// never the village's (`settings-persistence.md §3`).
    /// </remarks>
    private bool _alertsGiveTheSpeedBack;

    /// <summary>The passing moment — celebrated, but the village keeps working.</summary>
    private PanelContainer? _passingPanel;
    private Label _passingTitle = null!;
    private Label _passingBody = null!;

    /// <summary>The empty valley's offer on its banner: the run told back (D1150).</summary>
    private Button? _passingHistory;

    /// <summary>When the passing moment fades, in view-side milliseconds.</summary>
    /// <remarks>
    /// <b>⚠️ WALL-CLOCK, AND THAT IS ALLOWED HERE BECAUSE IT IS THE VIEW.</b> The sim may never
    /// read a clock (`DESIGN.md §3`), but how long a banner stays on screen is a fact about the
    /// person reading it, not about the village — the same licence the speed control already
    /// takes. **Nothing in the sim knows this number exists.**
    /// </remarks>
    private ulong _passingUntilMsec;

    /// <summary>How long a passing moment stays up — long enough to read twice.</summary>
    private const ulong PassingMomentMsec = 14_000;

    /// <summary>Bodies of moments already raised, so the log can pick them out in colour.</summary>
    /// <remarks>
    /// <b>⭐ The colour comes from the moment, not from parsing the sentence</b> (Joe wanted the
    /// discovery *"a different font color in the village log"*). The sim writes every moment's
    /// body to the log as well as raising it, so the two are the same string by construction —
    /// which means the view can highlight it without the sim growing a presentation field, and
    /// without `LogEntry` changing shape and moving the audit trail.
    /// <para>
    /// ⚠️ <b>Drained before the log is appended in the same frame</b> (`Refresh` calls
    /// `ShowAnyMoment` first), so a moment's own line is always already known by the time it is
    /// drawn. That ordering is load-bearing — swap the two calls and every celebration renders
    /// plain for one frame and then never again.
    /// </para>
    /// </remarks>
    private readonly HashSet<string> _celebrated = new(StringComparer.Ordinal);

    /// <summary>
    /// Stop the village and show the next thing worth stopping for, if there is one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ IT SLOWS THE VILLAGE TO 1× RATHER THAN PAUSING IT</b> (Joe, 2026-08-30 — see
    /// <c>_speedBeforeTheAlert</c>). The 2026-08-26 original paused outright, on the reasoning
    /// that *"at 4× or 10× an unpaused panel slides past unread"*. **That is an argument against
    /// 10×, and slowing down answers it** — a panel does not slide past at 1× — while leaving the
    /// player the village they were watching. §1.2's test is still met: the interruption removes
    /// time pressure, it does not add any.
    /// </para>
    /// <para>
    /// <b>⭐ It restores the speed the player was at, not 1×.</b> Resuming slower than they left is
    /// a small theft of a setting they chose, and the sort of thing that makes an interruption feel
    /// like an imposition.
    /// </para>
    /// <para>
    /// ⚠️ <b>One at a time, and the queue keeps the rest.</b> Two gifts in one tick would otherwise
    /// stack panels; the second waits for the first to be dismissed, which is also why the sim
    /// hands over a list rather than an event.
    /// </para>
    /// </remarks>
    private void ShowAnyMoment(SimWorld world)
    {
        // ⭐⭐ PASSING MOMENTS ARE DRAINED FIRST AND ALL AT ONCE, AND NEITHER HALF OF THAT IS
        // INCIDENTAL (2026-08-27). They must not queue behind a gift waiting to be dismissed —
        // a player who leaves the library modal up for a minute would otherwise collect a
        // backlog of discoveries that then fire one per frame. And every body has to reach
        // `_celebrated` this frame, or its own log line renders plain and never gets another
        // chance.
        for (int i = world.Moments.Count - 1; i >= 0; i--)
        {
            Moment passing = world.Moments[i];
            if (passing.WaitsToBeDismissed)
            {
                continue;
            }

            world.Moments.RemoveAt(i);
            _celebrated.Add(passing.LogLine);

            // ⚠️ THE NEWEST WINS RATHER THAN A QUEUE. Two discoveries in one season is already
            // unusual; showing them in sequence would hold the second banner up long after its
            // news went stale, and the log has both regardless — a moment is never the only
            // surface (`Moment` remarks).
            _passingTitle.Text = passing.Title;
            _passingBody.Text = passing.Body;

            // ⭐ Answered in the moment's own word, and a warning may be told no more of this game (D1223, Joe's walk).
            _passingGood.Text = passing.Answer;
            _passingKey = passing.Key;
            _passingSilence.SetPressedNoSignal(false);
            _passingSilence.Visible = passing.CanBeSilenced;
            ShowThePassingMark(passing);
            DressTheAlert(_passingPanel, passing); // the oak's seal and picture (A585)
            _passingHistory!.Visible = world.EmptiedAtTick is not null;
            _passingPanel!.Visible = true;
            _passingUntilMsec = Time.GetTicksMsec() + PassingMomentMsec;

            // ⭐ A DISCOVERY SLOWS THE VILLAGE TOO, WHICH IT NEVER USED TO (Joe, 2026-08-30):
            // *"technique alerts dont affect game speed; change that to slow down to 1x."* At 10×
            // the fourteen seconds this banner is up are two and a half village years, and the
            // news it carries — somebody worked something out — is exactly the kind of thing
            // §1.2 says the player should get to look at.
            SlowDownForAnAlert();
        }

        if (_passingPanel is { Visible: true } && Time.GetTicksMsec() >= _passingUntilMsec)
        {
            _passingPanel.Visible = false;

            // The banner fading IS the acknowledgement — there is no button on it.
            LetTheVillageBackUpToSpeed();
        }

        if (_momentPanel is { Visible: true })
        {
            return;
        }

        // ⭐ THE MOMENT SHOWS AT THE SLOW-DOWN, AND THE WALK WAITS FOR IT (D732, Joe: *"the pop-up should trigger as
        // soon as the game speed change happens, not when they reach the village"* — reversing D573's hold). The band
        // never walks behind a panel either way: while one is open the walk-in stands at the edge
        // (`TheWalkInStandsStill`), and on Go on they walk in at 1×, people the player now knows about.
        for (int i = 0; i < world.Moments.Count; i++)
        {
            if (!world.Moments[i].WaitsToBeDismissed)
            {
                continue;
            }

            Moment moment = world.Moments[i];
            world.Moments.RemoveAt(i);
            _celebrated.Add(moment.LogLine);

            _momentTitle.Text = moment.Title;
            ShowTheParagraphs(moment);
            DressTheAlert(_momentPanel, moment); // the oak's seal and picture (A585)
            _seeTheTree!.Visible = world.ShownTheTechTree && !_treeEverOpened;

            // ⭐⭐ SLOWED TO 1×, NOT PAUSED (Joe, 2026-08-30). See `_speedBeforeTheAlert`.
            //
            // ⛔ THE THREE CASES THAT USED TO NEED THEIR OWN BRANCHES ARE NOW ONE SENTENCE, and
            // that is the point of putting the rule in `SlowDownForAnAlert`: it only ever slows
            // down. **A paused village stays paused** — which is what `SkipYears` needs and what
            // the old `_stayPausedAfterTheMoment` flag existed to arrange — a village at 1× is
            // untouched, and only a village running faster than the player can read gives
            // anything up, and gets it straight back when the panel closes.
            SlowDownForAnAlert();

            _momentPanel!.Visible = true;
            return;
        }
    }

    /// <summary>The banner for a moment the village does not stop for.</summary>
    /// <remarks>
    /// <b>⭐ TOP-CENTRE, NOT CENTRE.</b> A panel over the middle of the map while the village is
    /// still moving covers the thing the player is watching; the gift modal may do that because
    /// it has stopped the world and there is nothing behind it to see.
    /// </remarks>
    private void BuildThePassingPanel()
    {
        var panel = new PanelContainer { Visible = false };
        panel.SetAnchorsPreset(LayoutPreset.CenterTop, keepOffsets: false);
        panel.GrowHorizontal = GrowDirection.Both;
        panel.GrowVertical = GrowDirection.End;
        panel.OffsetTop = 24f;
        panel.CustomMinimumSize = new Vector2(460f, 0f);

        // ⚠️ It must not eat clicks meant for the map behind it. `Stop` is the default for a
        // PanelContainer, and a banner nobody asked for stealing a build click would be a worse
        // bug than the one this feature fixes.
        panel.MouseFilter = MouseFilterEnum.Pass;

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);

        _passingTitle = Heading(string.Empty);
        box.AddChild(_passingTitle);

        _passingBody = Wrapped(Body(string.Empty));
        _passingBody.CustomMinimumSize = new Vector2(MomentTextWidth, 0f);

        // ⭐ Its moment's mark beside the words, as a waiting moment's paragraphs have it (A373, `drought-art.md` pick 5): the dry
        // year's warning is a passing moment, and the banner drew no mark, so its face was never seen.
        _passingRow = new HBoxContainer();
        _passingRow.AddThemeConstantOverride("separation", MomentMarkGap);
        _passingRow.AddChild(_passingBody);
        box.AddChild(_passingRow);

        _passingGood = new Button { Text = "Good" };
        _passingGood.Pressed += DismissThePassing;

        // ⭐ "TELL ME NO MORE OF THIS" (D1223, Joe's walk: *"add a checkbox to hide future instances of this warning in a given
        // playthrough. it gets annoying after a while."*). Ticked or unticked, it is the world's at once — kept in the save, so it
        // holds for the game, and whether the banner is put away or fades. The warning still goes in the village log.
        _passingSilence = new CheckBox { Text = "Tell me no more of this", Visible = false, FocusMode = FocusModeEnum.None };
        _passingSilence.Toggled += on =>
        {
            if (_passingKey.Length > 0)
            {
                _loop.World.SilenceMoment(_passingKey, on);
                ShowTheSilenced(); // Settings → Alerts lists it at once (D1288)
            }
        };
        // ⭐ While the valley is empty its banner offers the run told back (`chronicle.md §3.4`, D1150) — the closing page, read any day.
        _passingHistory = new Button { Text = "Read the valley's history", Visible = false };
        _passingHistory.Pressed += () =>
        {
            DismissThePassing();
            OpenTheChronicle(onTheValley: true);
        };
        HBoxContainer buttons = new();
        buttons.AddThemeConstantOverride("separation", 10);
        buttons.AddChild(_passingGood);
        buttons.AddChild(_passingSilence);
        buttons.AddChild(_passingHistory);
        box.AddChild(buttons);

        panel.AddChild(box);
        AddChild(panel);
        _passingPanel = panel;
        FitBelowTheHead(panel, box, "the passing moment", dialed: false); // D1262
    }

    /// <summary>
    /// The passing banner's mark (A373): the moment's first, beside its words; none, and the words take the whole width.
    /// </summary>
    private void ShowThePassingMark(Moment passing)
    {
        if (_passingMark is not null)
        {
            _passingRow.RemoveChild(_passingMark);
            _passingMark.QueueFree();
            _passingMark = null;
        }

        bool marked = passing.Marks.Count > 0 && passing.Marks[0] != MomentMark.None;
        if (marked)
        {
            _passingMark = MarkFor(passing.Marks[0], SideOfMark(passing.Marks[0]));
            _passingRow.AddChild(_passingMark);
            _passingRow.MoveChild(_passingMark, 0);
        }

        _passingBody.CustomMinimumSize = new Vector2(marked ? MomentTextWidth - SideOfMark(passing.Marks[0]) - MomentMarkGap : MomentTextWidth, 0f);
    }

    private HBoxContainer _passingRow = null!;

    private Control? _passingMark;

    /// <summary>
    /// A moment's paragraphs, each its own block with the mark the sim named beside it (D577, Joe: <i>"1 word wall.
    /// break it into 2 paragraphs. maybe even a bridge icon and a nomad icon"</i>). A moment without marks is its
    /// paragraphs alone, as wide as the one label used to be.
    /// </summary>
    private void ShowTheParagraphs(Moment moment)
    {
        foreach (Node old in _momentParagraphs.GetChildren())
        {
            _momentParagraphs.RemoveChild(old);
            old.QueueFree();
        }

        IReadOnlyList<string> paragraphs = moment.Paragraphs;
        bool marked = moment.Marks.Count > 0;
        float column = marked ? moment.Marks.Max(SideOfMark) : 0f;
        for (int i = 0; i < paragraphs.Count; i++)
        {
            Label text = Wrapped(Body(paragraphs[i]));
            if (!marked)
            {
                text.CustomMinimumSize = new Vector2(MomentTextWidth, 0f);
                _momentParagraphs.AddChild(text);
                continue;
            }

            // Every paragraph keeps the mark's column, marked or not, so the text of each starts at the same edge.
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", MomentMarkGap);
            MomentMark mark = i < moment.Marks.Count ? moment.Marks[i] : MomentMark.None;
            row.AddChild(MarkFor(mark, column));
            text.CustomMinimumSize = new Vector2(MomentTextWidth - column - MomentMarkGap, 0f);
            row.AddChild(text);
            _momentParagraphs.AddChild(row);
        }
    }

    /// <summary>
    /// A paragraph's mark — a house's is the building's own painted icon (Joe's play note 7, D894: <i>"what image is supposed to
    /// be on that empty spot"</i>); a paragraph with none keeps the column, <paramref name="column"/> wide, and draws nothing in it.
    /// </summary>
    private Control MarkFor(MomentMark mark, float column)
    {
        BuildingKind? house = mark switch
        {
            MomentMark.Cottage => BuildingKind.Cottage,
            MomentMark.Manor => BuildingKind.Manor,
            _ => null,
        };

        Control shown = house is BuildingKind kind
            ? UiIcons.Or("buildings", _loop.World.BuildingsCatalog.NameOf(kind), () => new BuildingGlyph(kind, true), UiIcons.MomentSide)
            : mark is MomentMark.None
                ? new Control { CustomMinimumSize = new Vector2(column, UiIcons.MomentSide), MouseFilter = MouseFilterEnum.Ignore }
                : UiIcons.Or("moments", mark.ToString(), () => new MomentGlyph(mark), SideOfMark(mark));
        shown.CustomMinimumSize = new Vector2(column, shown.CustomMinimumSize.Y); // a stand-in is smaller than a face; its words start no nearer
        return shown;
    }

    /// <summary>
    /// How large a mark is drawn: the carter's and the minstrel's faces twice the rest (A543, Joe: <i>"display Perrin and Tobin's
    /// respective images on their alerts"</i>) — a face at a thing's size is a smudge.
    /// </summary>
    private static float SideOfMark(MomentMark mark) => mark is MomentMark.Carter or MomentMark.Minstrel ? UiIcons.FaceSide : UiIcons.MomentSide;

    /// <summary>The moment panel's text column, as wide as its one label was before D577.</summary>
    private const float MomentTextWidth = 420f;

    /// <summary>Between a paragraph's mark and its text.</summary>
    private const int MomentMarkGap = 12;

    private void BuildTheMomentPanel()
    {
        // ⚠️ CENTRED PROPERLY, WHICH IT WAS NOT (Joe, from play: *"it should be centered"*).
        // `LayoutPreset.Center` anchors the middle of the control to the middle of the screen and
        // then leaves the offsets where they were — so a panel that grows to fit its text drifts
        // off to one side, which is what the screenshot showed. **Growing both ways from the
        // centre is what `Center` sounds like it does and does not.**
        //
        // ⚠️ Draggable is Joe's other half and is NOT built — he said the UI pass comes later, so
        // this is the centring only. **Recorded rather than silently dropped.**
        var panel = new PanelContainer { Visible = false };
        panel.SetAnchorsPreset(LayoutPreset.Center, keepOffsets: false);
        panel.GrowHorizontal = GrowDirection.Both;
        panel.GrowVertical = GrowDirection.Both;
        panel.CustomMinimumSize = new Vector2(460f, 0f);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);

        _momentTitle = Heading(string.Empty);
        box.AddChild(_momentTitle);

        _momentParagraphs = new VBoxContainer();
        _momentParagraphs.AddThemeConstantOverride("separation", 12);
        box.AddChild(_momentParagraphs);

        var go = new Button { Text = "Go on" };
        go.Pressed += DismissTheMoment;
        box.AddChild(go);

        // ⭐ The introduction's second door (D440): shown on the first stop after the village has
        // learned something by doing, until the tree has been opened once.
        _seeTheTree = new Button { Text = "See " + LoreTitle, Visible = false };
        _seeTheTree.Pressed += () =>
        {
            DismissTheMoment();
            OpenTheTree();
        };
        box.AddChild(_seeTheTree);

        panel.AddChild(box);
        AddChild(panel);
        _momentPanel = panel;
        FitBelowTheHead(panel, box, "the moment", dialed: false); // D1262
    }

    private Button _passingGood = null!;

    /// <summary>The passing banner's <i>Tell me no more of this</i> (D1223) — shown for a warning only.</summary>
    private CheckBox _passingSilence = null!;

    /// <summary>The kind of the moment on the passing banner, for its silence box (D1223).</summary>
    private string _passingKey = string.Empty;

    /// <summary>
    /// The passing banner put away by a button on it (D1159) — <i>Good</i>, or the valley's history. ⛔ It lets go of the speed hold as
    /// the banner's fade does: hidden alone, the hold stayed taken, and <see cref="SlowDownForAnAlert"/> does nothing while it is,
    /// so after one <i>Good</i> no alert could slow the village again until a waiting moment's <i>Go on</i> — Joe's first death went
    /// by at 10× in Willowdale (his note 8).
    /// </summary>
    private void DismissThePassing()
    {
        if (_passingPanel is null || !_passingPanel.Visible)
        {
            return;
        }

        _passingPanel.Visible = false;
        LetTheVillageBackUpToSpeed();
    }

    private void DismissTheMoment()
    {
        if (_momentPanel is null || !_momentPanel.Visible)
        {
            return;
        }

        _momentPanel.Visible = false;
        LetTheVillageBackUpToSpeed();
    }

    /// <summary>Bring the village down to 1× for an alert, remembering where it was.</summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ IT ONLY EVER SLOWS DOWN.</b> A player at 1× sees no change, which is Joe's own
    /// condition; a player who is <b>paused</b> stays paused, and that is what keeps `Skip 1y` /
    /// `Skip 10y` honest — a skip stops early on a moment and pauses, and starting the village
    /// running the instant they read the thing they skipped to is the complaint the skip exists
    /// to answer.
    /// </para>
    /// <para>
    /// ⚠️ <b>The first alert to take the hold keeps it.</b> A second one arriving while the
    /// village is already held must not overwrite the remembered speed with the 1× the first one
    /// imposed.
    /// </para>
    /// </remarks>
    private void SlowDownForAnAlert()
    {
        if (_slowedForAnAlert || _driver.IsPaused || _driver.SpeedMultiplier <= 1.0)
        {
            return;
        }

        _speedBeforeTheAlert = _driver.SpeedMultiplier;
        _slowedForAnAlert = true;
        SetSpeed(1.0);
    }

    /// <summary>
    /// Let go of the hold once no alert is still holding it — and give the player their speed back only if they asked
    /// for that in Settings (D578); by default the village stays at 1×.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ BOTH PANELS ARE ASKED, NOT JUST THE ONE BEING CLOSED.</b> Dismissing a gift while a
    /// discovery banner is still on screen would otherwise jump straight back to 10× and leave
    /// the banner to slide past unread — the exact failure the slowdown exists to prevent.
    /// </remarks>
    private void LetTheVillageBackUpToSpeed()
    {
        if (!_slowedForAnAlert
            || _momentPanel is { Visible: true }
            || _passingPanel is { Visible: true }
            || _map.WalkInUnderway)
        {
            return;
        }

        _slowedForAnAlert = false;
        if (_alertsGiveTheSpeedBack)
        {
            SetSpeed(_speedBeforeTheAlert);
        }
    }

    /// <summary>
    /// Whether the walk-in stands still this frame: the village is paused, or a moment is open over it (D732) — so a band
    /// never walks in behind a panel, and on Go on walks in for the player to watch.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>Its own flag, not <c>Paused</c>.</b> The river's clock reads <c>Paused</c> (A46), and the village runs on at
    /// 1× behind a moment as it always has (Joe, 2026-08-30), so the river must keep running under one.
    /// </remarks>
    private bool TheWalkInStandsStill() => _driver.IsPaused || _momentPanel is { Visible: true };

    /// <summary>Whether the last refresh saw a band on the road (D573) — so the refresh that sees it end can hand the speed back.</summary>
    private bool _walkInWasUnderway;

    /// <summary>
    /// ⭐ The probe's <c>river pace:</c> line (A46): the refresh hands the map the game's speed, so the ripples run 20 times
    /// as fast at 20× as at 1× — Joe's <i>"Keep the game's speed"</i>. <c>VillageMap.TheRiverDrawnHolds</c> proves the clock
    /// uses the pace; this proves the pace is the game's.
    /// </summary>
    private string TheRiverKeepsTheGamesSpeed()
    {
        double speedWas = _driver.SpeedMultiplier;
        var faults = new List<string>();
        foreach (double speed in new[] { 1.0, 2.0, 20.0 })
        {
            SetSpeed(speed);
            Refresh();
            if (_map.FlowPace != speed)
            {
                faults.Add($"at {speed}x the river runs at {_map.FlowPace}x");
            }
        }

        SetSpeed(speedWas);
        Refresh();
        return faults.Count == 0
            ? "[widths] river pace: ✅ the river keeps the game's speed — 1×, 2× and 20× hand the map 1, 2 and 20"
            : $"[widths] river pace: ⛔ {string.Join("; ", faults)}";
    }

    private void SetSpeed(double multiplier)
    {
        // A stopped village stays stopped (D364): nothing sound is left to run.
        if (_halted)
        {
            return;
        }

        _driver.SpeedMultiplier = multiplier;
        if (multiplier > 0.0)
        {
            _resumeSpeed = multiplier;
        }

        HoldTheSpeed();
    }

    // ---------------------------------------------------------------
    //  Rendering
    // ---------------------------------------------------------------

    private void Refresh()
    {
        SimWorld world = _loop.World;
        WatchTheWalkIn(world);

        RefreshTheLibraryButton(world);
        RefreshTheTownHallButton(world);
        RefreshTheQuarryButton(world);
        RefreshTheSmithyButton(world);
        RefreshTheGreatLibraryButton(world);
        RefreshATierTwoButton(world, BuildingKind.Fountain, world.AFreeFountainIsOwed, ref _fountainKnown, _fountainButton);
        RefreshATierTwoButton(world, BuildingKind.ShiningRock, world.AFreeShiningRockIsOwed, ref _shiningRockKnown, _shiningRockButton);
        RefreshTheCemeteryButtons(world);
        RefreshTheTree(world);

        RefreshCards(world);

        ShowTheFrameCost();
        CentreSettingsIfItJustOpened();
        FitWhatsHere();

        // WHO IS HERE, BROKEN DOWN BY LIFE STAGE (Joe's area 1, on the villagers bar since D378).
        // "17 villagers" is the number; "11 adults and 4 children" is the one that tells you
        // whether the village is growing or ageing out, which is the question a generational
        // game is about. Counted here rather than on the world: the roster already walks this
        // list every frame, a village is tens of people, and a sim reader would be a second way
        // of asking the same question.
        int adults = 0;
        int children = 0;
        int elders = 0;
        int pupils = 0;
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager person = world.Villagers[i];
            if (!person.Alive)
            {
                continue;
            }

            if (person.IsPupil)
            {
                pupils++;
            }

            switch (person.LifeStage)
            {
                case LifeStage.Child: children++; break;
                case LifeStage.Elder: elders++; break;
                default: adults++; break;
            }
        }

        _populationCell.Text = world.Population.ToString();
        _adultsCell.Text = adults.ToString();
        _childrenCell.Text = children.ToString();
        _inSchoolCell.Text = pupils.ToString();
        _eldersCell.Text = elders.ToString();

        // ⭐ A HEADCOUNT AT ZERO LEAVES THE STRIP (A208, hud.md §6 item 4): children, students and elders when there are any;
        // adults only beside another kind — alone they restate "villagers".
        _childrenCell.GetParent<Control>().Visible = children > 0;
        _inSchoolCell.GetParent<Control>().Visible = pupils > 0;
        _eldersCell.GetParent<Control>().Visible = elders > 0;
        _adultsCell.GetParent<Control>().Visible = children > 0 || pupils > 0 || elders > 0;

        // ⭐ EACH HEADCOUNT SAYS WHAT IT COUNTS (the screens review, finding 7, D1286): the students are among the children, the
        // elders are not among the adults, and Professions' "able adults" is a third count — on the strip with no word for any.
        int able = world.AbleAdults;
        _populationCell.GetParent<Control>().TooltipText =
            $"{world.Population} villagers: {adults} adults, {elders} {(elders == 1 ? "elder" : "elders")} and {children} {(children == 1 ? "child" : "children")}.";
        _adultsCell.GetParent<Control>().TooltipText =
            $"{adults} adults, not counting the {elders} {(elders == 1 ? "elder" : "elders")} — {able} of the village are able to work (Professions).";
        _childrenCell.GetParent<Control>().TooltipText =
            pupils > 0 ? $"{children} {(children == 1 ? "child" : "children")}, {pupils} of them at school." : $"{children} {(children == 1 ? "child" : "children")}, none at school.";
        _inSchoolCell.GetParent<Control>().TooltipText =
            $"{pupils} of the {children} {(children == 1 ? "child" : "children")} are at school — counted among the children, not beside them.";
        _eldersCell.GetParent<Control>().TooltipText =
            $"{elders} {(elders == 1 ? "elder" : "elders")}, counted apart from the {adults} adults; they still work while they are able.";
        RefreshTheFoodFigure(world, adults + elders, children);

        // Counted by household, not by villager: a roofless family is rare and `HouseholdOf` is a scan per call.
        int unhoused = 0;
        for (int i = 0; i < world.Households.Count; i++)
        {
            if (!world.Households[i].HasHome)
            {
                unhoused += world.LivingMembersOf(world.Households[i]);
            }
        }

        bool nowhereToBuild = world.NeedsMoreResidentialLand && unhoused > 0;
        _unhousedLabel.Text = $"·  {unhoused} unhoused";
        _unhousedLabel.Visible = unhoused > 0;
        UiLook.Tint(_unhousedLabel, nowhereToBuild ? UiLook.Text : UiLook.Faint);
        ShowShortfall(
            _unhousedLabel,
            nowhereToBuild,
            unhoused == 1
                ? "1 person has no roof and the painted land is full — paint more housing"
                : $"{unhoused} people have no roof and the painted land is full — paint more housing");
        int runDown = world.RunDownCount();
        _runDownLabel.Text = $"·  {runDown} run down";
        _runDownLabel.Visible = runDown > 0 && world.HealthShown; // hidden until the first fever (D990)
        _runDownLabel.TooltipText = runDown == 1
            ? "1 person has eaten one kind of food for three years and falls ill now and then — a second kind of food sets it right"
            : $"{runDown} people have eaten one kind of food for three years and fall ill now and then — a second kind of food sets it right";
        _runDownLabel.MouseFilter = Control.MouseFilterEnum.Stop;
        // ⭐ W8 (`drought.md §5.4`, `fire-and-blight.md §5.1.3`): the year's chip — a dry year's or a blight's, from its warning to
        // Winter's turn, never before its gate opens. One chip for both: they never fall in the same year (call 6, D1016).
        // The dot is its own label and its icon the year's: the sun over a crack a dry year's (A374), the black ear a blight's (A380)
        // — one slot, its picture swapped only when the year's kind changes.
        bool blight = world.BlightNow || world.BlightForetold;
        if (blight != _dryYearIconIsBlight)
        {
            _dryYearIconIsBlight = blight;
            UiIcons.Show(_dryYearIcon, "alerts", blight ? "blight" : "dry-year");
        }

        _dryYearLabel.Visible = world.DryYearNow || world.DryYearForetold || blight;
        _dryYearIcon.Visible = DryYearIconShows();
        string struck = world.Crops[world.BlightCrop]?.Name ?? "crop";
        _dryYearLabel.Text = blight ? (world.BlightNow ? "A blight year" : "Blight coming")
            : world.DryYearNow ? "A dry year" : "A dry year coming";
        _dryYearLabel.TooltipText = blight
            ? $"Blight {(world.BlightNow ? "is in" : "is coming to")} the {struck}: every ripe tile of it will blacken at the harvest"
                + " — a farm set to the other crop before spring stands"
            : $"The summer {(world.DryYearNow ? "is" : "will be")} dry: half of every field more than "
                + $"{world.Config.DroughtWellReachTiles} tiles from a well, or {world.Config.DroughtRiverReachTiles} from the river, will wither at the "
                + "ripening — a well in the field saves it";
        _dryYearLabel.MouseFilter = Control.MouseFilterEnum.Stop;
        _clockLabel.Text = world.Clock.ToString();
        _householdsLabel.Text = $"·  {LivingHouseholds(world)} households";
        ShowTheSeason(world.Clock.Season);
        ShowTheBandComing(world);
        ShowTheCarter(world);
        ShowTheMinstrel(world);
        if (_nomadsTick.ButtonPressed != world.NomadsEnabled)
        {
            _nomadsTick.SetPressedNoSignal(world.NomadsEnabled);
        }

        _seedLabel.Text = TheRunLine(world);

        // The column's words read the windows' state rather than remembering what they were set
        // to (D380): a ✕ on a panel writes `Wanted`, and the word follows next frame.
        for (int i = 0; i < _windows.Count; i++)
        {
            _windows[i].Toggle?.SetPressedNoSignal(_windows[i].Wanted);
        }

        _settingsWord?.SetPressedNoSignal(_settingsPanel.Visible);

        // WHAT IS IN THE STORES, one cell per good (D83). Totals across every granary and
        // warehouse, not the first of each (D38) — a village that has built a second one should
        // see what is in it.
        int onTheGround = 0;
        var whyOnTheGround = new List<string>();
        for (int i = 0; i < _goodsReadouts.Count; i++)
        {
            (Goods goods, Label held) = _goodsReadouts[i];

            // ⭐ A good kept at the hut reads where it is kept (D1161, Joe's Willowdale note 12): `HeldForTheBar` is the stores for every
            // other good, as before.
            int inStores = world.HeldForTheBar(goods);

            // ⭐ AND WHAT IS LYING IN THE YARD (D134). A valley has one timber store, it fills,
            // and everything hauled in after that is set down outside it — measured at 320 logs
            // in store against 5,977 on the ground. Reading "Logs 320" while a mountain sits in
            // the open is the village lying to the player about a shortage it does not have.
            // ⛔ AND IT USED TO ASSERT A CAUSE IT NEVER TESTED (2026-08-27). The string was
            // hard-coded to "no room in store" and fired on `OnTheGround > 0` alone. Joe read
            // "Stone 0 (+12 on the ground — no room in store)" while a stone-filtered pile stood
            // empty beside it, and reasonably reported an impossible village — the panel was
            // simply naming the wrong reason. **The real one was that the store REFUSED it.**
            //
            // Full and unwilling are different states with different remedies — empty a store,
            // versus change what it takes — so the sentence has to tell them apart.
            // ⚠️ `Grouped()` on every good, not just food. Four figures of stone read as "1968"
            // in one row and "1,968" in another, which is the panel looking unfinished for no
            // reason anybody chose.
            // ⛔⛔ THE NUMBER ALONE, IN A CELL THAT CANNOT WIDEN (D367). This cell used to carry
            // the parenthetical — `132  (+4 on the ground — still to be carried in)` — and a
            // Label's minimum width is its text, so the whole panel grew and shrank as heaps came
            // and went. Joe: *"I hate how the size of the panels change when information
            // updates."* The heaps go to the permanent row under `more ▾`; the sentence is its tooltip.
            int inHeaps = world.OnTheGround(goods);
            held.Text = inStores.Grouped();

            // ⭐ THE NUMBER SAYS WHAT IT COUNTS (the screens review, finding 1, D1286): the strip read firewood 971 while its ⚠ and
            // the woodcutter's card said 1,002 — the stores against everything held. The tooltip names both.
            int inAll = world.HeldAgainstItsLimit(goods);
            string counts = inAll == inStores
                ? $"{inStores.Grouped()} {GoodsName(world, goods)} in the stores."
                : $"{inStores.Grouped()} {GoodsName(world, goods)} in the stores; {inAll.Grouped()} held in all, with what lies on the ground, waits at the huts and is being carried.";
            if (inHeaps > 0)
            {
                onTheGround += inHeaps;
                whyOnTheGround.Add($"{inHeaps.Grouped()} {GoodsName(world, goods).ToLowerInvariant()} — {world.WhyItLiesOnTheGround(goods)}");
            }

            // ⭐ AMBER WHILE THE VILLAGE IS SHORT OF IT (D378) — by the trade's own reckoning, so
            // the bar says what the Professions panel is about to staff for.
            switch (goods)
            {
                case Goods.Firewood:
                    int woodcutters = LabourQuota.WoodcuttersWanted(world);
                    ShowShortfall(held, woodcutters > 0,
                        $"the village is short of firewood — {woodcutters} on splitting it would cover the winter", counts);
                    break;
                case Goods.Logs:
                    int foresters = LabourQuota.ForestersWanted(world);
                    ShowShortfall(held, foresters > 0,
                        $"the village is short of logs — {foresters} on felling would cover what is waiting to be built", counts);
                    break;
                case Goods.Tools:
                    // ⭐ Tools have a quota since D391 (they had none when D378 ruled *"stone and
                    // tools never go amber"*): short when the hands that use one, and a spare
                    // each, outnumber what the stores and the hands hold.
                    int smiths = LabourQuota.SmithsWanted(world);
                    ShowShortfall(held, smiths > 0,
                        $"the village is short of tools — {smiths} at a forge would cover the hands that use them", counts);
                    break;
                case Goods.Handcart:
                    // ⭐ Handcarts have a quota since D678 (`workshop-and-the-carpenter.md §4.4`): amber while households
                    // lack a cart and a workshop could make one — the tools' shape, one good over.
                    int carpenters = LabourQuota.CarpentersWanted(world);
                    ShowShortfall(held, carpenters > 0,
                        $"the village wants a carpenter — {LabourQuota.HandcartsShortfall(world)} households are short of a handcart", counts);
                    break;
                default:
                    held.TooltipText = counts;
                    held.MouseFilter = MouseFilterEnum.Pass;
                    break;
            }
        }

        for (int i = 0; i < _limitMarks.Count; i++)
        {
            (Goods goods, Label mark) = _limitMarks[i];
            string? why = world.WhyTheLimitIsMet(goods);
            mark.Text = why is null ? string.Empty : "⚠";
            mark.TooltipText = why ?? string.Empty;
        }

        // ⭐ A GOOD AT ZERO LEAVES THE FRONT (A208, Joe: "the bar can hide goods") — ⛔ but a shortage never hides: a good the
        // village is short of keeps its amber (D378's `ShowShortfall`, the colour override read back), and a met limit its ⚠.
        for (int i = 0; i < _frontCells.Count; i++)
        {
            (Goods goods, Control cell, Label held, Label mark) = _frontCells[i];
            cell.Visible = world.HeldForTheBar(goods) > 0 || held.HasThemeColorOverride("font_color") || mark.Text.Length > 0;
        }

        // ⛔ NO FOOD TOTAL ON THE BAR, AND NO SHORTAGE AMBER FOR ONE (D410, Joe: *"why do i still
        // see 'food' in the top bar? remove it."* — and asked where its two jobs should go, *"Remove
        // it entirely"*). Forage, wheat, fish and meat are read one by one, as their limits are
        // (D409). This reverses D394's one number and D396's survival-floor amber on his word;
        // `FoodTheVillageHolds` is still what the rules read — it is simply not on the bar.
        _onTheGround.Text = onTheGround > 0 ? $"+{onTheGround.Grouped()}" : "—";
        _onTheGround.TooltipText = string.Join("\n", whyOnTheGround);
        _onTheGroundLabel.TooltipText = _onTheGround.TooltipText;

        // ⛔ THE ROWS NO LONGER SAY WHAT IS STORED (D421/D422, Joe: *"I want that whole section
        // removed. only have the limits and the related buttons on this pane."*). The ⚠ per good
        // is the top bar's (`WhyTheLimitIsMet`), which is where a met limit is seen from anywhere.

        // ⭐ THE FOOD HEADING (D409): a ⚠ when the food rows add up to less than the next child
        // needs — the one thing only this panel says, so it stayed when the totals went (D422).
        if (_foodCeiling is not null)
        {
            int? ceiling = world.FoodLimitsCeiling();
            int nextChild = world.FoodABirthNeeds(world.Population + 1);
            bool caps = ceiling is int c && c < nextChild;
            _foodCeiling.Text = caps ? "⚠" : string.Empty;
            _foodCeiling.TooltipText = caps
                ? $"The food limits add up to {ceiling!.Value.Grouped()}, and a village of {world.Population + 1} needs {nextChild.Grouped()} held before another child is born — births stop here. Raise a food row."
                : string.Empty;
            _foodCeiling.MouseFilter = caps ? MouseFilterEnum.Pass : MouseFilterEnum.Ignore;
        }

        // The same glance for the professions: how many are actually on this work, and how
        // many places there are to be on it (D106). "0 of 2" is Joe's screenshot, and it is
        // what tells you whether asking for three would achieve anything.
        // ⚠️ AND IT SAYS "WORKING", BECAUSE THE COLUMN HELD TWO MEANINGS AT ONCE (Joe, D148).
        // He read *"Laborer 1"* against four villagers he had assigned to four jobs and asked
        // why one was spare. The sim was right: the number in the − N + box is what he ASKED
        // for, and the row beside it is who actually turned up — his woodcutter row said
        // *"1"* in the box and *"0 of 2"* next to it, because firewood was at its limit. Two
        // different meanings in one column, and the Laborer row's number is a third: a count.
        //
        // **That is D139's bug one panel over** — a number that reads like a fact and is not —
        // and the fix is the same one: say the word. "0 of 2" becomes "nobody working of 2
        // seats", and where the player's number is not being met the row says so out loud
        // rather than leaving them to subtract.
        LabourQuota quota = LabourQuota.For(world);
        int askedFor = LabourQuota.AskedFor(world);
        for (int i = 0; i < _professionReadouts.Count; i++)
        {
            (JobKind kind, Label maximum, Label name) = _professionReadouts[i];

            // ⭐ A stall's keeper is one of the marketers the number asks for (D860, Joe: *"it should within the professions
            // number"*), seated first — the row counts them all, and says how many are at the stalls.
            (int atStalls, int stallSeats) = kind == JobKind.Marketer ? StallKeepersAndSeats(world) : (0, 0);
            int working = WorkingAt(world, kind);
            int seats = SeatsFor(world, kind);
            int? asked = world.JobLimits.For(kind);

            // The MAX half of the ASSIGNED / MAX cell. It cannot be written once at construction:
            // seats appear and vanish as the player raises buildings and pulls them down.
            maximum.Text = $"/ {seats}";

            // The spec's words, as the column says Assigned (finding 16, D1290) — and the number in the box, not what a shortage leaves
            // of it: the two are the same until the numbers ask for more people than there are (D1329).
            string row = $"Asked for: {asked ?? quota.For(kind)}";

            // ⭐⭐ HOW MANY ARE ACTUALLY WORKING, AND ONLY WHEN IT DIFFERS FROM WHAT WAS ASKED (Joe,
            // 2026-09-05). His mockup dropped this number, and it is the one he has already had to
            // ask for once: D270/D271 exist because a hut with somebody in it read as unstaffed —
            // *"it IS staffed and somebody DOES work there, even if there is presently no demand."*
            //
            // ⚠️ Silent when they agree, which is nearly always. A row that says "1 working" beside
            // "1 assigned" every frame teaches the player to stop reading the column, and then the
            // one time it matters they will not see it either.
            if (asked is int wanted && wanted != working)
            {
                row += $" · {working} working";
                if (askedFor > world.AbleAdults && quota.For(kind) < System.Math.Min(wanted, seats))
                {
                    row += quota.For(kind) == 0 ? " — nobody to spare for it" : $" — people enough for {quota.For(kind)}";
                }
            }

            if (stallSeats > 0)
            {
                row += $" · {atStalls} of them at the {(stallSeats == 1 ? "stall" : "stalls")}, kept first";
            }

            // ⛔⛔ NO ALERTS ON THIS PANEL (D379, Joe: *"the alert is on again and it doesn't make
            // sense. remove professions panels alerts altogether."*). Two clauses used to follow —
            // *"⚠ {why the village wants none}"* (D147's why, when the player asked for hands the
            // village would not use) and *"⚠ needs N, build another X"* (D274's seat-cap
            // shortage, gated by D374, re-based by D375) — with a ⚠ on the trade's name while
            // either stood. He read *"needs 3, build another forager's hut"* beside 1,875 food a
            // third time and the words were true by the quota and wrong to him, which is the
            // test. The row is what he asked for and what turned up; the sentence stays as the
            // name's tooltip, plain. The numbers behind the deleted clauses are still the sim's
            // (`LabourQuota.Needed`, `WhyTheVillageWantsNone`) and still guarded there.
            name.Text = ProfessionName(world, kind);
            name.TooltipText = row;
        }

        // And what the 1 is one OF, which is the whole of Joe's question.
        (_ableAdultsReadout.Text, _ableAdultsReadout.TooltipText) = AbleAndAskedFor(world.AbleAdults, askedFor);
        _laborerReadout.Text = $"Laborers: {world.Laborers}";

        // The two standing alerts used to be composed here every frame and shown in the
        // overview. They are narrated by the sim on their edges now and read in the village
        // log like everything else that happens (Joe) — so the view no longer asks the
        // question at all.
        //
        // ⚠️ ~~which also takes a `LabourQuota.For` off every single frame~~ — WRONG, corrected
        // 2026-08-28. That was true of the ALERTS and false of this method: the professions panel
        // a few lines up still calls `LabourQuota.For(world)` every frame, and `_Process` calls
        // `Refresh()` unconditionally, paused or not. **D220's shape in a performance claim** —
        // true of one path, written as though true of the method.
        //
        // ⭐ And it is not a cheap call: `LabourQuota.For` walks every villager, and
        // `MarketersWanted` loops every household calling `LivingMembersOf`, which loops every
        // villager again. **Left measured rather than fixed** — it is a real cost and changing
        // when the quota is computed is a behaviour change, not housekeeping.

        RefreshRoster(world);
        RefreshTheBuildings(world);
        RefreshBuildQueue(world);
        RefreshInspector(world);
        AppendNewLogLines();

        PresentTheVillage(world);
    }

    /// <summary>What every frame does, its words read again or not (D1313): the walk-in watched, the windows kept in their places, the map moved on.</summary>
    private void RefreshTheMapAlone()
    {
        WatchTheWalkIn(_loop.World);
        PresentTheVillage(_loop.World);
    }

    private void WatchTheWalkIn(SimWorld world)
    {
        // ⭐ THE NOMADS' WALK-IN IS NOTICED HERE, BEFORE ANY MOMENT (D573): a walk that begins holds the village at 1×
        // as an alert does, and the arrival moment raised in the same tick shows this same frame (D732, Joe). The
        // walk's clock is set AFTER the moment, so the frame the panel goes up the band already stands still.
        _map.SetFlowPace(_driver.SpeedMultiplier); // A46: the river keeps the game's speed
        if (_map.WatchForArrivals(world))
        {
            SlowDownForAnAlert();
        }

        ShowAnyMoment(world);
        _map.Paused = _driver.IsPaused;
        _map.WalkInHeld = TheWalkInStandsStill();

        // A walk that ended with no moment behind it (there always is one) hands the speed back itself.
        bool walkInUnderway = _map.WalkInUnderway;
        if (_walkInWasUnderway && !walkInUnderway)
        {
            LetTheVillageBackUpToSpeed();
        }

        _walkInWasUnderway = walkInUnderway;
    }

    private void PresentTheVillage(SimWorld world)
    {
        // After the panels have been filled, because how tall a column wants to be depends on
        // what was just put in it — an alert that grew to six lines this tick included.
        FitColumns();
        FitFloaters();

        // Alpha is the fraction of a tick elapsed, so villagers glide between tiles
        // instead of teleporting once a second.
        // ⭐ A heap asked by its chip or its tag is not its building (Joe's Larkspur, 2026-12-21: the outline is for a villager or a
        // building the player picked): the map is told no tile, so a heap at a store's door does not outline the store.
        _map.Present(world, _driver.Alpha, _selectedVillagerId, _heapAsked ? null : _selectedTile, _detail);

        // After the map, because the box it draws is the map's own camera and asking for it
        // before the map has been told what frame this is would box the previous one.
        _minimap.Present(world, _map.VisibleTiles);
    }

    private void RefreshInspector(SimWorld world)
    {
        // The docked panel is for what has no card (D377): hidden the moment the selection has one.
        bool carded = _selectedVillagerId != 0
            || (!_heapAsked && _selectedTile is GridPos at
                && (world.StoreAt(at) is not null || world.WorkplaceCovering(at) is not null || world.HouseholdAt(at) is not null
                    || world.LibraryCovering(at) is not null || (world.TownHall is not null && world.TownHallCovers(at))
                    || world.WellCovering(at) is not null));
        // ⚠️ And only while the player wants the window at all (its Settings tick, D380) and the
        // furniture is shown (`h`) — this line used to override both every frame. ⭐ And not once
        // the player has shut it (B3): a left-click selects, it does not reopen what they closed.
        bool wasShown = _whatsHerePanel.Visible;
        _whatsHerePanel.Visible = _furnitureShown
            && (WindowOf(_whatsHerePanel)?.Wanted ?? true)
            && !_whatsHereShut
            && !carded && (_selectedTile is not null);
        OpenWhatsHereWhereItBelongs(wasShown);

        if (_selectedTile is GridPos tile)
        {
            _inspector.Text = DescribeWhatIsAt(world, tile, _heapAsked);
            return;
        }

        _inspector.Text = string.Empty;
    }

    /// <summary>
    /// The player clicked a person on the map — <b>which has never worked until now</b>.
    /// </summary>
    /// <remarks>
    /// Straight into the same selection the roster sets, so there is one selected villager
    /// and not two: the roster highlights whoever you clicked on the map, the inspector
    /// describes them, and the map draws their route. Two ways in, one answer — which is the
    /// distinction the roster and the panel got wrong in D80 and is worth not repeating.
    /// </remarks>
    private void OnVillagerClicked(int villagerId) => SelectVillager(villagerId);

    private void SelectVillager(int villagerId)
    {
        _selectedVillagerId = villagerId;
        _heapAsked = false;

        // Clearing the tile is what makes the inspector describe the person rather than
        // the doorstep they are standing on: RefreshInspector reads the tile first.
        _selectedTile = null;

        // ⭐ AND THE PERSON GETS A CARD (D376) — the card is what you read now.
        if (villagerId != 0 && _loop.World.FindVillager(villagerId) is { Alive: true })
        {
            OpenCard(new CardSubject(CardKind.Villager, villagerId));
        }

        RefreshInspector(_loop.World);
    }

    /// <summary>The player clicked the map while not placing anything.</summary>
    private Workplace? SelectedWorkplace()
    {
        if (_selectedTile is not GridPos tile)
        {
            return null;
        }

        // A standing workplace first, then a site — because the market is a store and a
        // workplace at one position (D36's seam) and a finished building is the more likely
        // thing the player meant.
        //
        // ⚠️ A site is still SELECTABLE — it has a queue position and a materials line to
        // read — but it is no longer STAFFABLE (D108). The caller decides which of those it
        // is asking about; this only decides what the player clicked on.
        // ⭐ Through the sim's own finders (D328), not a fourth copy of the loop. Standing first,
        // then whatever else covers the tile — which can only be a site, because nothing may be
        // raised on ground something already stands on.
        return _loop.World.StandingWorkplaceCovering(tile) ?? _loop.World.WorkplaceCovering(tile);
    }

    /// <summary>A bare right-click (D390): <i>What's here</i> for the tile, or closed again on the same tile.</summary>
    private void OnWhatsHereAsked(GridPos tile)
    {
        if (_selectedTile == tile && _whatsHerePanel.Visible)
        {
            CloseTheWindow(_whatsHerePanel);
            return;
        }

        // ⭐ The right-click is the asking (B3, Joe's call): it reopens a window the player shut.
        _whatsHereShut = false;
        OnBuildingClicked(tile);
    }

    /// <summary>
    /// Whether the player has shut <i>What's here</i> (B3) — by its ✕, by Esc, or by a second
    /// right-click on the same tile. Only a bare right-click or its Settings tick opens it again;
    /// a left-click still selects the tile, and leaves the window closed.
    /// </summary>
    private bool _whatsHereShut;

    /// <summary>Whether the player has moved <i>What's here</i> — after which it opens where they left it (B3).</summary>
    private bool _whatsHereWasDragged;

    /// <summary>The tile <i>What's here</i> was last placed beside, so a new tile moves it and the same one does not.</summary>
    private GridPos? _whatsHerePlacedFor;

    /// <summary>
    /// Frames until <i>What's here</i> is placed beside its tile — two, because the window's
    /// height is fitted to its text the frame it opens and the layout settles the frame after
    /// (the Settings window waits for the same reason, <see cref="CentreSettingsIfItJustOpened"/>).
    /// </summary>
    private int _placeWhatsHereIn;

    /// <summary>The box inside <i>What's here</i> that scrolls once the text is taller than <see cref="InspectorHeight"/>.</summary>
    private ScrollContainer _whatsHereScroll = null!;

    /// <summary>
    /// ⭐ <i>What's here</i>, opening: <b>on top, and beside the tile it describes</b> (B3, Joe:
    /// *"it opens behind The valley and Village log"*, and *"it should first open beside the tile
    /// it describes, then remember where the player moved it"*).
    /// </summary>
    /// <remarks>
    /// Raised the frame it appears, the way a card is (<c>SelectCard</c>) — panels are siblings
    /// and the later child draws on top, so a window built before the two it opens under stays
    /// under them until something moves it. Placed for a new tile only until the player drags it,
    /// on the Settings window's rule (<see cref="_settingsWasDragged"/>): re-placing a window the
    /// player has parked is the complaint <see cref="ArrangeDefaults"/> exists to prevent.
    /// </remarks>
    private void OpenWhatsHereWhereItBelongs(bool wasShown)
    {
        if (!_whatsHerePanel.Visible)
        {
            return;
        }

        if (!wasShown)
        {
            RaiseToTheFront(_whatsHerePanel);
        }

        if (_selectedTile is GridPos tile && (!wasShown || _whatsHerePlacedFor != tile))
        {
            _whatsHerePlacedFor = tile;
            _placeWhatsHereIn = 2;
        }
    }

    /// <summary>
    /// ⭐ <i>What's here</i> as tall as what it says (B3, Joe: *"it is very tall"*), up to
    /// <see cref="InspectorHeight"/>, past which the text scrolls with a visible bar (D350, D367).
    /// </summary>
    /// <remarks>
    /// ⚠️ This reverses half of D367, at Joe's word: D367 held the box at 460 whatever was
    /// selected because the window changing size on every click was the complaint then. Bare
    /// ground says three lines, and 460 pixels of nothing under them is the complaint now. A
    /// card's people list does the same (<c>PeopleScroll</c>: its rows, capped). Asked every frame
    /// because the text is rewritten every frame; written only when it changes.
    /// </remarks>
    private void FitWhatsHere()
    {
        if (!_whatsHerePanel.Visible)
        {
            return;
        }

        float wants = Mathf.Min(_inspector.GetCombinedMinimumSize().Y, InspectorHeight);
        if (!Mathf.IsEqualApprox(_whatsHereScroll.CustomMinimumSize.Y, wants))
        {
            _whatsHereScroll.CustomMinimumSize = new Vector2(0, wants);
        }

        // ⚠️ Dragged is asked when the placing lands, not when it is queued: a window grabbed in
        // the two frames between is the player's (the probe found it, B3).
        if (_placeWhatsHereIn > 0 && --_placeWhatsHereIn == 0 && !_whatsHereWasDragged && _selectedTile is GridPos tile)
        {
            Vector2 drawn = _whatsHerePanel.GetCombinedMinimumSize() * _uiScale;
            MovePanel(_whatsHerePanel, BesideTheTile(_map.OnScreen(tile), drawn) - DrawnTopLeft(_whatsHerePanel));
        }
    }

    /// <summary>
    /// Where a window of <paramref name="drawn"/> size goes beside a tile: to its right, or its
    /// left if the right has no room, centred on it, between the top bars and the control bar.
    /// </summary>
    private Vector2 BesideTheTile(Rect2 tile, Vector2 drawn)
    {
        const float Gap = 24f;

        float x = tile.End.X + Gap;
        if (x + drawn.X > Size.X - Edge)
        {
            x = tile.Position.X - Gap - drawn.X;
        }

        float top = TopOfTheLeftColumn();
        float bottom = TopOfTheControlBar() - Edge - drawn.Y;

        return new Vector2(
            Mathf.Clamp(x, Edge, Mathf.Max(Edge, Size.X - Edge - drawn.X)),
            Mathf.Clamp(tile.GetCenter().Y - (drawn.Y / 2f), top, Mathf.Max(top, bottom)));
    }

    /// <summary>Where the control bar's drawn top edge is, in screen pixels.</summary>
    private float TopOfTheControlBar() =>
        _controlBar?.GetParent()?.GetParent() is PanelContainer bar ? DrawnTopLeft(bar).Y : Size.Y;

    /// <summary>
    /// Whether the selection is a heap the player clicked by its chip (D396) — so <i>What's
    /// here</i> lists the heap even when a building covers the heap's tile (a heap at a door).
    /// </summary>
    /// <remarks>
    /// Cleared by every other click: a card click, a villager, bare ground. Not state about the
    /// village — the pile is in the sim; this is only which thing on the tile the player meant.
    /// </remarks>
    private bool _heapAsked;

    /// <summary>The player clicked a heap's chip: <i>What's here</i> for the pile, whatever stands on its tile.</summary>
    private void OnHeapClicked(GridPos tile)
    {
        _selectedTile = tile;
        _selectedVillagerId = 0;
        _heapAsked = true;
        _roster.DeselectAll();
        RefreshInspector(_loop.World);
    }

    private void OnBuildingClicked(GridPos tile)
    {
        _selectedTile = tile;
        _selectedVillagerId = 0;
        _heapAsked = false;
        _roster.DeselectAll();

        // ⭐ A CARD FOR WHAT WAS CLICKED (D376): a store, a workplace or a home; bare ground still
        // reads in the Settings panel's line and opens nothing.
        SimWorld world = _loop.World;

        // ⭐ The barn and the post are workplaces whose store is their own building (D596): their card is the
        // workplace's — the herd, the post's window — and it reads the store from there.
        // ⭐ AND THE POST OPENS ITS WINDOW (Joe, D607: "the trading post's window is missing a lot of important information
        // … no region, no items to sell" — he was reading the card; the window was a button away, and no order was ever
        // set). The card is a button on the window.
        if (world.StoreAt(tile) is { Kind: StoreKind.TradingPost } && world.WorkplaceCovering(tile) is { Kind: JobKind.Merchant } post)
        {
            OpenThePostsWindow(post.Id);
        }
        else if (world.StoreAt(tile) is { Kind: StoreKind.Barn or StoreKind.TradingPost }
            && world.WorkplaceCovering(tile) is { Kind: JobKind.Herdsman or JobKind.Merchant } trade)
        {
            OpenCard(new CardSubject(CardKind.Workplace, trade.Id));
        }
        else if (world.StoreAt(tile) is StoreBuilding store)
        {
            OpenCard(new CardSubject(CardKind.Store, store.Id));
        }
        else if (world.WorkplaceCovering(tile) is Workplace place)
        {
            OpenCard(new CardSubject(CardKind.Workplace, place.Id));
        }
        else if (world.HouseholdAt(tile) is Household home)
        {
            OpenCard(new CardSubject(CardKind.Household, home.Id));
        }
        else if (world.LibraryCovering(tile) is Library library)
        {
            // ⭐ A card for the library and the hall too (D396, Joe's QA pass) — they were the two
            // buildings still reading in the docked *What's here* window.
            OpenCard(new CardSubject(CardKind.Library, world.Libraries.IndexOf(library)));
        }
        else if (world.TownHall is not null && world.TownHallCovers(tile))
        {
            OpenCard(new CardSubject(CardKind.TownHall, 0));
        }
        else if (world.WellCovering(tile) is Well well)
        {
            OpenCard(new CardSubject(CardKind.Well, world.Wells.IndexOf(well)));
        }
        else if (world.MonumentCovering(tile) is Monument monument)
        {
            OpenCard(new CardSubject(CardKind.Monument, world.Monuments.IndexOf(monument)));
        }
        else if (world.PenCovering(tile) is Pen pen)
        {
            // ⭐ A holding pen's card (`holding-pen.md §5.9`) — by its id, which a pen pulled down never hands to another.
            OpenCard(new CardSubject(CardKind.Pen, pen.Id));
        }
        else if (world.BridgeAt(tile) is Bridge bridge)
        {
            // ⭐ A bridge has a card too (D546): what it is made of, how far it spans, how often it is crossed.
            OpenCard(new CardSubject(CardKind.Bridge, world.Bridges.IndexOf(bridge)));
        }
        else if (world.BridgeSiteAt(tile) is Workplace bridgeSite)
        {
            // A bridge being raised is a site — its card is the site's, wherever on the span it is clicked.
            OpenCard(new CardSubject(CardKind.Workplace, bridgeSite.Id));
        }

        RefreshInspector(world);
    }

    // ---------------------------------------------------------------
    //  "What is that?" — the building inspector
    // ---------------------------------------------------------------

    /// <summary>
    /// Everything the sim has standing on one tile, in plain sentences.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Reports every occupant of the tile rather than the first one found.</b> The
    /// market is both a <see cref="StoreBuilding"/> and a <see cref="Workplace"/> at one
    /// position — D36's recorded seam — so a panel that picked one would describe the
    /// market as half of itself. Asking "what is here?" sidesteps the seam instead of
    /// having to know about it.
    /// </para>
    /// <para>
    /// Every branch ends in a sentence a player can act on. A workplace with nobody at
    /// it says so; a store that is full says so; a site that is waiting on logs says how
    /// many. That is non-negotiable 1 applied to the thing this panel exists for — a
    /// building standing idle has always been silent, and silence is the one thing a
    /// legibility-first game cannot do.
    /// </para>
    /// </remarks>
    private static string DescribeWhatIsAt(SimWorld world, GridPos tile, bool heapOnly = false)
    {
        var lines = new List<string>();

        // ⭐ THE PILE, NOT WHAT IT LIES BESIDE (D396). A heap set down at a full store's door is on
        // the store's own tile (D370), and the store has a card; a click on the chip means the
        // pile, so the building's early return is skipped and the heap lines read alone.
        if (heapOnly)
        {
            foreach (GroundStack heap in world.GroundStacksAt(tile))
            {
                lines.Add($"On the ground: {heap.Amount.Grouped()} {GoodsName(world, heap.Goods)} — "
                    + $"{world.WhyItLiesOnTheGround(heap.Goods)}.");
            }

            if (lines.Count == 0)
            {
                lines.Add("Nothing on the ground here any more — it was carried in.");
            }

            lines.Add(string.Empty);
            lines.Add($"Tile {tile.X}, {tile.Y}");
            return string.Join("\n", lines);
        }

        // ⭐ A BUILDING IS ITS CARD NOW (D376). This panel keeps the controls; one line says which
        // building they are for. Joe: *"such a mess of stacked sentences i dont even know what to
        // read. Remove text where you can."* Bare ground and heaps still read here (the library and
        // the hall have cards since D396).

        // ⭐ THE STORE FIRST, THEN WHO WORKS IT (D350). A market is both, and described stall-first
        // its `Holding:` line — the one sentence a store exists to say — came eleventh, below the
        // fold of a panel that gave no sign there was more. Joe: *"the market doesn't tell how many
        // units of each item are within."* It did; nobody could see it.
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            if (store.Footprint.Covers(tile))
            {
                return string.Empty;
            }
        }

        foreach (Workplace workplace in world.Workplaces)
        {
            if (workplace.Footprint.Covers(tile))
            {
                return string.Empty;
            }
        }

        if (world.HouseholdAt(tile) is not null)
        {
            return string.Empty;
        }

        // ⭐ The library and the hall are cards now too (D396) — the fourth and fifth lists this
        // method used to describe (D221's finding, twice) have gone where the other three went.
        if (world.LibraryCovering(tile) is not null || (world.TownHall is not null && world.TownHallCovers(tile))
            || world.WellCovering(tile) is not null)
        {
            return string.Empty;
        }

        if (lines.Count == 0)
        {
            DescribeBareGround(world, tile, lines);
        }

        // ⭐ A HEAP IS SOMETHING HERE (D390, Joe: *"piles of resources on the ground should be
        // clickable and show in the 'what's here' window"*). What was set down on this tile and
        // why it is still here — the reason the overview bar gives, per good.
        foreach (GroundStack heap in world.GroundStacksAt(tile))
        {
            lines.Add($"On the ground: {heap.Amount.Grouped()} {GoodsName(world, heap.Goods)} — "
                + $"{world.WhyItLiesOnTheGround(heap.Goods)}.");
        }

        lines.AddRange(CarcassLines(world, tile));

        lines.Add(string.Empty);
        lines.Add($"Tile {tile.X}, {tile.Y}");
        return string.Join("\n", lines);
    }

    /// <summary>
    /// ⭐ What a hunt for the hide left on this tile (D1004, `store-limits-by-trade.md §4.2`): the meat, why it lies here, and
    /// when it is gone — so the waste the meat row makes is a thing the player can click on, not a number going nowhere.
    /// </summary>
    private static IEnumerable<string> CarcassLines(SimWorld world, GridPos tile)
    {
        int perDay = world.Config.TicksPerDay;
        foreach (Carcass carcass in world.Carcasses)
        {
            if (carcass.Position != tile)
            {
                continue;
            }

            ulong left = carcass.RotsAtTick > world.Tick ? carcass.RotsAtTick - world.Tick : 0UL;
            int days = (int)((left + (ulong)perDay - 1UL) / (ulong)perDay);
            yield return $"A carcass, left for its hide — {carcass.Meat.Grouped()} meat the village had no use for; "
                + $"it rots in {days} {(days == 1 ? "day" : "days")}.";
        }
    }

    /// <summary>
    /// ⭐ D1004 — a probe line, <c>carcass:</c>: a carcass posed on a tile is named on that tile's card with its meat and its
    /// days, on no other tile's; and the world is put back as it was (the pose leaves no carcass and no count behind).
    /// </summary>
    private string ACarcassIsNamedWhereItLies()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        GridPos store = world.StoreBuildings[0].Tile;
        var tile = new GridPos(store.X + 4, store.Y + 4);
        int countWas = world.CarcassesLeftThisSeason;
        world.LeaveACarcass(tile, 812);
        try
        {
            string here = DescribeWhatIsAt(world, tile);
            string beside = DescribeWhatIsAt(world, new GridPos(tile.X + 1, tile.Y));
            int days = world.Config.CarcassRotDays;
            if (!here.Contains("A carcass, left for its hide", StringComparison.Ordinal) || !here.Contains("812 meat", StringComparison.Ordinal)
                || !here.Contains($"rots in {days} days", StringComparison.Ordinal))
            {
                faults.Add($"its tile's card reads \"{here.Replace('\n', ' ')}\"");
            }

            if (beside.Contains("carcass", StringComparison.OrdinalIgnoreCase))
            {
                faults.Add("the next tile's card names it too");
            }
        }
        finally
        {
            world.Carcasses.Clear();
            world.CarcassesLeftThisSeason = countWas;
        }

        return faults.Count == 0
            ? $"[widths] carcass: ✅ a carcass is named on its own tile's card — its meat, and that it rots in {world.Config.CarcassRotDays} days — and on no other"
            : $"[widths] carcass: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ D1011 — a probe line, <c>dry year:</c>: the strip's chip is hidden at the founding (nothing of drought before the gate,
    /// call 6), shows <i>A dry year</i> with a dry year posed, and hides again when the pose is taken back.
    /// </summary>
    private string TheDryYearIsOnTheStrip()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        (int harvests, int next, int told) was = (world.HarvestsRipened, world.NextDryYear, world.DryYearToldFor);
        Refresh();
        if (_dryYearLabel.Visible || _dryYearDot.Visible || _dryYearIcon.Visible)
        {
            faults.Add("the chip shows at the founding, before the gate");
        }

        try
        {
            world.HarvestsRipened = Math.Max(1, world.Config.DroughtAfterHarvests);
            world.NextDryYear = world.Clock.Year;
            world.DryYearToldFor = world.Clock.Year;
            Refresh();
            if (world.DroughtOn && (!_dryYearLabel.Visible || !_dryYearLabel.Text.Contains("A dry year", StringComparison.Ordinal)))
            {
                faults.Add($"with a dry year posed the chip reads \"{_dryYearLabel.Text}\", visible {_dryYearLabel.Visible}");
            }

            // ⭐ Its dot and painted icon with the words (A373).
            if (world.DroughtOn && (!_dryYearDot.Visible || !_dryYearIcon.Visible || _dryYearIcon.Texture is null
                || _dryYearIcon.Texture != UiIcons.Find("alerts", "dry-year")))
            {
                faults.Add($"with a dry year posed the chip's dot shows {_dryYearDot.Visible}, its icon {_dryYearIcon.Visible} ({_dryYearIcon.Texture?.ResourcePath ?? "no picture"})");
            }
        }
        finally
        {
            (world.HarvestsRipened, world.NextDryYear, world.DryYearToldFor) = was;
            Refresh();
        }

        if (_dryYearLabel.Visible || _dryYearDot.Visible || _dryYearIcon.Visible)
        {
            faults.Add("the chip stays after the pose is taken back");
        }

        // ⭐ The passing banner wears its moment's mark (A373): the warning's face beside its words, none for an unmarked moment.
        ShowThePassingMark(new Moment { Title = "Posed", Body = "posed by the probe", Marks = new[] { MomentMark.DryYear } });
        if (_passingMark is not UiIcon || _passingMark.GetParent() != _passingRow || _passingMark.GetIndex() != 0)
        {
            faults.Add($"the passing banner's dry-year mark is {_passingMark?.GetType().Name ?? "none"}, not the painted face before the words");
        }

        ShowThePassingMark(new Moment { Title = "Posed", Body = "posed by the probe" });
        if (_passingMark is not null || _passingBody.CustomMinimumSize.X != MomentTextWidth)
        {
            faults.Add("an unmarked passing moment kept a mark, or its words not the whole width");
        }

        return !world.DroughtOn ? "[widths] dry year: ⛔ drought is off in the data the game loads"
            : faults.Count == 0 ? "[widths] dry year: ✅ the strip's chip hidden before the gate, shown with a dry year posed — its dot and the sun over a crack with the words — hidden again; the passing banner wears the warning's face, an unmarked one none"
            : $"[widths] dry year: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ D1017 — a probe line, <c>blight:</c>: the year's chip is hidden at the founding (nothing of blight before its gate, call
    /// 2), reads <i>Blight coming</i> with a blight foretold and <i>A blight year</i> with one under way, and hides again when the
    /// pose is taken back.
    /// </summary>
    private string TheBlightIsOnTheStrip()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        (int next, int told, int crop) was = (world.NextBlightYear, world.BlightToldFor, world.BlightCrop);
        string blightedSaid = string.Empty;
        Refresh();
        if (_dryYearLabel.Visible)
        {
            faults.Add("the chip shows at the founding, before the gate");
        }

        try
        {
            world.BlightCrop = Workplace.DefaultGrows;
            foreach ((int year, string reads) in new[] { (world.Clock.Year + 1, "Blight coming"), (world.Clock.Year, "A blight year") })
            {
                world.NextBlightYear = year;
                world.BlightToldFor = year;
                Refresh();
                if (world.BlightOn && (!_dryYearLabel.Visible || !_dryYearLabel.Text.Contains(reads, StringComparison.Ordinal)))
                {
                    faults.Add($"with a blight posed for Year {year} the chip reads \"{_dryYearLabel.Text}\", visible {_dryYearLabel.Visible}");
                }

                // The chip wears blight's own picture, the black ear (A380) — never the dry year's sun (A374).
                if (world.BlightOn && (!_dryYearIcon.Visible || !_dryYearDot.Visible || _dryYearIcon.Texture != UiIcons.Find("alerts", "blight")
                    || _dryYearIcon.Texture is null))
                {
                    faults.Add($"with a blight posed for Year {year} the chip's icon shows {_dryYearIcon.Visible} ({_dryYearIcon.Texture?.ResourcePath ?? "no picture"}), the dot {_dryYearDot.Visible}");
                }
            }

            // ⭐ What's here on a blackened tile says the blight took it (D1094, Joe: "the whats here window should say what's
            // happening with spoiled crops") — the sim's own sentence, not the bare field's.
            GridPos tile = world.Map.FoundingSite;
            Terrain ground = world.Map.TerrainAt(tile);
            byte cropWas = world.Map.CropAt(tile);
            try
            {
                world.SetTerrain(tile, Terrain.Field);
                world.Map.SetCrop(tile, (byte)Workplace.DefaultGrows);
                world.BlightedTiles.Add(tile);
                var lines = new List<string>();
                DescribeBareGround(world, tile, lines);
                blightedSaid = lines.Count > 0 ? lines[0] : string.Empty;
                if (!blightedSaid.StartsWith("Blighted", StringComparison.Ordinal) || blightedSaid != world.SayTheField(tile))
                {
                    faults.Add($"What's here on a blackened tile reads \"{blightedSaid}\"");
                }
            }
            finally
            {
                world.BlightedTiles.Remove(tile);
                world.SetTerrain(tile, ground);
                world.Map.SetCrop(tile, cropWas);
            }
        }
        finally
        {
            (world.NextBlightYear, world.BlightToldFor, world.BlightCrop) = was;
            Refresh();
        }

        if (_dryYearLabel.Visible)
        {
            faults.Add("the chip stays after the pose is taken back");
        }

        return !world.BlightOn ? "[widths] blight: ⛔ blight is off in the data the game loads"
            : faults.Count == 0 ? $"[widths] blight: ✅ the year's chip hidden before the gate, \"Blight coming\" foretold, \"A blight year\" under way — its dot and the black ear with the words — hidden again; What's here on a blackened tile: \"{blightedSaid}\""
            : $"[widths] blight: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ D1021 — a probe line, <c>fire:</c>: a founding household's card reads no fire at the founding; posed burnt out and
    /// taken in by its neighbour (a fire's state, nothing burnt), the line says where they sleep; the founding's store, posed
    /// scorched, says so; the poses taken back, both cards read as they did.
    /// ⚠️ The probe's founding has painted no housing, so its families are roofless — the household is posed as one whose house
    /// burnt, and the scorch is read on the store, which stands. A roofless host cannot take anyone in, so the sim keeps such a
    /// family under its own name (the host's choice is <c>FireTests</c>' to prove); the card is held to say whom the sim says.
    /// </summary>
    private string AFireIsOnTheCard()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        List<Household> homes = world.Households.Where(h => world.LivingMembersOf(h) > 0).ToList();
        if (!world.FireOn)
        {
            return "[widths] fire: ⛔ fire is off in the data the game loads";
        }

        if (homes.Count < 2 || world.StoreBuildings.Count == 0)
        {
            return "[widths] fire: ⛔ the founding has no two households and a store to pose on";
        }

        bool wasClosed = homes[0].HomeClosed;
        StoreBuilding store = world.StoreBuildings[0];
        string Line() => _selectedCard is Card c && c.Wear.Visible ? c.Wear.Text : "(none)";
        string Read(CardSubject subject)
        {
            if (_selectedCard is Card open)
            {
                CloseCard(open);
            }

            OpenCard(subject);
            Refresh();
            return Line();
        }

        var household = new CardSubject(CardKind.Household, homes[0].Id);
        var storeCard = new CardSubject(CardKind.Store, store.Id);
        try
        {
            string homeSound = Read(household), storeSound = Read(storeCard);
            foreach (string sound in new[] { homeSound, storeSound })
            {
                if (sound.Contains("fire", StringComparison.OrdinalIgnoreCase) || sound.Contains("Burnt", StringComparison.Ordinal))
                {
                    faults.Add($"at the founding a card reads \"{sound}\"");
                }
            }

            homes[0].HomeClosed = true;
            world.TakenIn[homes[0].Id] = homes[1].Id;
            string burnt = Read(household);
            if (!burnt.StartsWith($"Burnt out of their house — taken in by the {world.HouseKeptBy(homes[0]).Name} household", StringComparison.Ordinal))
            {
                faults.Add($"burnt out, the household's card reads \"{burnt}\"");
            }

            homes[0].HomeClosed = wasClosed;
            world.TakenIn.Clear();
            world.FireMarks.Add(new FireMark(store.Tile, world.Tick, Scorched: true));
            string scorched = Read(storeCard);
            if (!scorched.StartsWith("Scorched", StringComparison.Ordinal))
            {
                faults.Add($"scorched, the store's card reads \"{scorched}\"");
            }

            world.FireMarks.Clear();
            if (Read(storeCard) != storeSound || Read(household) != homeSound)
            {
                faults.Add("with the poses taken back a card no longer reads as it did");
            }
        }
        finally
        {
            homes[0].HomeClosed = wasClosed;
            world.TakenIn.Clear();
            world.FireMarks.Clear();
            if (_selectedCard is Card card)
            {
                CloseCard(card);
            }

            Refresh();
        }

        return faults.Count == 0
            ? "[widths] fire: ✅ a household's card reads \"taken in by\" burnt out, the store's \"Scorched\" put out, and both as they were after"
            : $"[widths] fire: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>"1st", "2nd", "3rd", "4th" — for a queue position a player reads aloud.</summary>
    private static string Ordinal(int number)
    {
        int lastTwo = number % 100;
        if (lastTwo is >= 11 and <= 13)
        {
            return $"{number}th";
        }

        return (number % 10) switch
        {
            1 => $"{number}st",
            2 => $"{number}nd",
            3 => $"{number}rd",
            _ => $"{number}th",
        };
    }

    private static void DescribeBareGround(SimWorld world, GridPos tile, List<string> lines)
    {
        string ground = world.Map.TerrainAt(tile) switch
        {
            // ⭐ The river is crossable now (D546), and the sentence says how — or how the village learns to.
            Terrain.Water => world.BridgeAt(tile) is Bridge bridge
                ? $"The river, and {bridge.Name} across it — {bridge.Length} tiles long."
                : world.IsUnlocked(BuildingKind.Bridge)
                    ? "The river. Nothing can be built on it — the village crosses it by bridge, at the narrows."
                    : "The river. Nobody can cross it until the village learns to bridge water, and nothing can be built on it.",
            Terrain.Forest => "Woodland.",

            // ⭐⭐ THE SAPLING SAYS SO (Joe, 2026-08-25): *"right now it reads as open land until
            // it's woodland with no sapling specific verbiage in between."* It fell through to
            // the `_ =>` arm, so a tile with young trees standing on it described itself as bare.
            //
            // ⚠️ AND IT SAYS THE TWO THINGS THAT MATTER TO A DECISION, not just the name. It
            // cannot be felled — `TerrainRules.Yields` returns null for it — and it is worth
            // nothing to a gatherer's ring, which counts `Forest` only. A player looking at a
            // cleared patch needs to know their wood is on its way and not yet theirs; that is
            // D125's whole argument for making a sapling its own ground rather than a hidden
            // timer, and the inspector was the one place still not making it.
            // ⭐ And the hut is named by the buildings catalogue for the same reason as the
            // workers one screen up: this said *"a gatherer's ring"* while the build button,
            // the roster and the professions panel all said forager.
            Terrain.Sapling => "Young trees, not yet grown. Nothing to fell here yet, "
                + $"and a {world.BuildingsCatalog.NameOf(BuildingKind.GathererHut)}'s ring "
                + "counts it as bare.",

            // The field says which part of its year it is in, because that is the mechanic
            // (`specs/crops-and-orchards.md`) rather than a label on one.
            // ⚠️ Both seams fell through to "Open ground." until D347 — the same hole
            // the sapling line above records being fixed once already.
            Terrain.Rock =>
                $"A stone seam. Each tile gives {world.GoodsCatalog.YieldPerTileOf(Goods.Stone)} "
                + "stone when dug, by whoever is spare, and then it is ground.",
            Terrain.IronDeposit =>
                $"An iron seam. Each tile gives {world.GoodsCatalog.YieldPerTileOf(Goods.Iron)} "
                + "iron when dug, by whoever is spare, and then it is ground.",
            // ⭐ The field's own sentence is the sim's (D1094, Joe: *"the whats here window should say what's happening with
            // spoiled crops"*): blackened by blight, withered in a dry year, or what this year's will do to what stands.
            Terrain.Field or Terrain.Sown or Terrain.Ripe => world.SayTheField(tile) ?? "A field.",

            // ⭐ A fruit tree's own sentence is the sim's (7C, `orchards-bees.md §4`): what it is, when it was planted, when it bears.
            Terrain.Orchard or Terrain.Fruiting => world.SayTheTree(tile) ?? "A fruit tree.",
            _ => "Open ground.",
        };

        lines.Add(ground);

        // ⭐ And the bees' share where they reach a field or a tree (7C, `orchards-bees.md §5.7`) — the sim's sentence, with the number.
        if (world.SayTheBeesAt(tile) is string bees)
        {
            lines.Add(bees);
        }

        // ⭐ AND HOW STEEP IT IS (D735, `heights.md §6`) — only where it is not flat, for the trail lines' reason below.
        if (world.SayTheSlope(tile) is string slope)
        {
            lines.Add(slope);
        }

        // ⭐ AND WHETHER PEOPLE WALK HERE (D358). The trail on the map is a thing you compare; this
        // is a thing you read. Only where it is true:
        // "nobody walks here" on nine thousand tiles would be noise.
        // ⭐ A road says it is one (D1162, Joe's Willowdale note 2): a laid tile is its road, not the trail its wear beneath still
        // counts, so the trail lines below are left off it; a stake is said beside the trail it will cover.
        string? road = world.SayTheRoad(tile);
        bool laid = world.Paths.PavedAt(tile) != 0;
        if (road is not null)
        {
            lines.Add(road);
        }

        int wear = laid ? 0 : world.Paths.At(tile);
        if (wear >= world.Config.PathPackedAt)
        {
            lines.Add("A packed trail — walked so often the earth is hard, and quick underfoot.");
        }
        else if (wear >= world.Config.PathWornAt)
        {
            lines.Add("A worn path — the grass has gone where people walk, and the going is easier.");
        }
        else if (wear > 0)
        {
            lines.Add("Trodden a little. Left alone, the grass will have it back by next season.");
        }

        if (world.Zones.IsResidential(tile))
        {
            lines.Add("Painted for housing — the village may build a home here.");
        }
    }

    /// <summary>
    /// What this person has given their working life to — <b>the years, not a number</b>
    /// (`specs/skills-catalog.md §7`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE SENTENCE, NOT THE NUMBER.</b> *"Sixteen years as a farmer"* is the diegetic
    /// fact; <c>proficiency 73</c> is the spreadsheet this game is defined against (§1.4), and
    /// §7 rejects it by name. The years are also the only thing the sim actually stores — time
    /// on the task (§3.1) — so the panel is not translating anything, it is reading it out.
    /// </para>
    /// <para>
    /// <b>Every trade they have given a year to, longest first</b>, because that is the career
    /// rather than the job — a farmer who spent a decade as a forester first is a different
    /// person from one who did not, and §5's whole argument is that what a village loses when
    /// somebody dies is that history.
    /// </para>
    /// <para>
    /// <b>⚠️ The workplace panel's version of this is landing 2's, deliberately.</b> §7 wants a
    /// hut to say how practised its workers are *"because that is the panel a player looks at
    /// when they want to know why a hut is slow"* — and until mastery bites (§3.3), a hut is
    /// never slow **for that reason**, so the sentence would be answering a question the sim
    /// cannot yet be asked.
    /// </para>
    /// </remarks>
    private static List<(SkillRow Skill, SkillProgress Progress, int Years, string Sentence)> TheirTrades(SimWorld world, Villager villager)
    {
        var trades = new List<(SkillRow, SkillProgress, int, string)>();
        int ticksPerYear = world.Config.TicksPerYear;
        if (ticksPerYear <= 0)
        {
            return trades;
        }

        // Longest first. Copied rather than sorted in place: `Villager.Skills` is kept in id
        // order because the state hash reads it in list order (D15), and a view that reordered
        // it would desync the sim from the panel that drew it.
        List<SkillProgress> held = villager.Skills
            .Where(progress => progress.Ticks >= ticksPerYear)
            .OrderByDescending(progress => progress.Ticks)
            .ThenBy(progress => progress.SkillId)
            .ToList();

        for (int i = 0; i < held.Count; i++)
        {
            SkillProgress progress = held[i];
            SkillRow? skill = world.Config.Skills.FirstOrDefault(row => row.Id == progress.SkillId);
            if (skill is null)
            {
                continue;
            }

            int years = progress.Ticks / ticksPerYear;
            string phrase = skill.YearsPhrase.Length > 0
                ? skill.YearsPhrase
                : $"at {skill.Name}";

            trades.Add((skill, progress, years, progress.Mastered
                ? $"{Years(years)} {phrase} — a master of the work."
                : $"{Years(years)} {phrase}."));
        }

        return trades;
    }

    /// <summary>"Nineteen years", spelled out — a life is counted, not measured.</summary>
    /// <remarks>
    /// Words up to the end of a working life, digits past it. §7's example is written out in
    /// words (*"sixteen years as a farmer"*) and the difference is register: a number in a
    /// sentence about a person reads like a stat block, and this game keeps saying it is not one.
    /// </remarks>
    private static string Years(int years)
    {
        if (years == 1)
        {
            return "One year";
        }

        string[] ones =
        {
            "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine",
            "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen",
            "seventeen", "eighteen", "nineteen",
        };

        string[] tens =
        {
            string.Empty, string.Empty, "twenty", "thirty", "forty", "fifty", "sixty",
            "seventy", "eighty", "ninety",
        };

        if (years < 0 || years >= 100)
        {
            return $"{years} years";
        }

        string word = years < 20
            ? ones[years]
            : years % 10 == 0
                ? tens[years / 10]
                : $"{tens[years / 10]}-{ones[years % 10]}";

        return $"{char.ToUpperInvariant(word[0])}{word[1..]} years";
    }

    /// <summary>A good's name as a player would say it.</summary>
    private static string Describe(JobKind kind) => kind switch
    {
        JobKind.Forager => "food is gathered here",
        JobKind.Forester => "trees are felled here",
        JobKind.Woodcutter => "logs are split into firewood here",
        JobKind.Marketer => "goods are handed out from here",
        // The HUT, not the site — a site describes itself and never reaches this (D108).
        JobKind.Builder => "the village's builders work from here",
        JobKind.Farmer => "the fields around it are sown and reaped from here",
        JobKind.Quarrier => "stone is cut from its rock here",
        JobKind.Miner => "iron is dug from its seam here",
        JobKind.Miller => "wheat is ground into flour here",
        JobKind.Baker => "flour is baked into bread here",
        JobKind.Tailor => "leather is sewn into coats here",
        JobKind.Carpenter => "logs are made into handcarts here",
        JobKind.Brewer => "barley is brewed into ale here",
        JobKind.TavernKeeper => "the village spends an evening here over a cup of ale",
        JobKind.Priest => "a priest leads a service here, and it eases a worry for those who come",
        JobKind.Beekeeper => "a beekeeper tends the hives here, and the fields around bear more for the bees",
        JobKind.DairyHand => "milk is made into cheese here",
        JobKind.Smoker => "meat and fish are smoked here, over a wood fire",
        JobKind.Sawyer => "logs are sawn into planks here", // 7H
        JobKind.Mason => "stone is dressed into blocks, or split into slate, here",
        JobKind.ClayDigger => "clay is dug from the bank here",
        JobKind.Potter => "clay is fired into bricks, or roof tiles, here",
        _ => kind.ToString().ToLowerInvariant(),
    };

    /// <summary>
    /// ⭐ D807's guard (Joe's crash): the village log, filled past its limit with entries that wrap, trims ONCE and then
    /// not at all on frames with nothing new — where it used to trim on every frame for ever. Non-vacuous only if the kept
    /// entries wrap past twice <see cref="MaxLogLines"/> lines, which is what the old count tripped on; said if not.
    /// </summary>
    private string TheLogTrimsOnceNotEveryFrame()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        int before = _logTrims;
        int flood = (MaxLogLines * 2) + 50;
        for (int i = 0; i < flood; i++)
        {
            world.Narrate(
                $"A long sentence the probe writes, number {i}, so that one entry wraps to two or three lines in the log's "
                + "column, as the village's own departures and deaths do.",
                LogCategory.Life);
        }

        AppendNewLogLines();
        int onTheFlood = _logTrims - before;
        for (int frame = 0; frame < 5; frame++)
        {
            AppendNewLogLines();
        }

        int whileIdle = _logTrims - before - onTheFlood;
        int lines = _villageLog.GetLineCount();
        int paragraphs = _villageLog.GetParagraphCount();
        if (onTheFlood != 1)
        {
            faults.Add($"{flood} entries trimmed {onTheFlood} times, not once");
        }

        if (whileIdle != 0)
        {
            faults.Add($"five frames with nothing new trimmed {whileIdle} more times — the every-frame loop");
        }

        if (!_villageLog.GetParsedText().Contains($"number {flood - 1},", StringComparison.Ordinal))
        {
            faults.Add("the newest entry is not in the log after the trim");
        }

        if (lines <= MaxLogLines * 2)
        {
            faults.Add($"vacuous: the kept {paragraphs} entries wrap to {lines} lines, under the {MaxLogLines * 2} the old count tripped on");
        }

        return faults.Count == 0
            ? $"[widths] log trim: ✅ {flood} entries trim once to {paragraphs} paragraphs ({lines} wrapped lines, past the {MaxLogLines * 2} the old count looped on), and five idle frames trim none"
            : $"[widths] log trim: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ <c>kin line:</c> (Joe's play note 9, D898) — a line saying a posed relative has come washes gold, the everyday lines about
    /// them and the line of a nomad born the same tick do not; the wash stands on that line's own paragraph, through a filter's
    /// redraw; it is full, then half, then gone in six seconds; the text is unchanged by it; and a redraw lights nothing again.
    /// </summary>
    private string KinsLineIsWashed()
    {
        var faults = new List<string>();
        SimWorld world = _loop.World;
        Villager kin = world.Villagers[0];
        Villager other = world.Villagers[1];
        int letterWas = kin.CameByLetterOf;
        AppendNewLogLines();
        _logWash.Pass(60.0);
        try
        {
            kin.CameByLetterOf = world.Households[0].Id;
            string line = $"{kin.FullName} has come up the valley to live with the Posed household, at the probe's letter.";
            void Say(ulong tick, string words, LogCategory category) => _sink.Log(tick, LogLevel.Info, "life", words, category);

            // A villager's own tick of arrival cannot be posed, so the line is written at it. Beside it: another's line on the
            // same tick, an everyday line of theirs, and their name at the head of a later year's line.
            Say(kin.ArrivedAtTick, $"{other.FullName} is born, posed by the probe.", LogCategory.Life);
            Say(kin.ArrivedAtTick, line, LogCategory.Life);
            Say(kin.ArrivedAtTick, $"{kin.FullName} is posed at an everyday thing.", LogCategory.Ordinary);
            Say(kin.ArrivedAtTick + 1UL, $"{kin.FullName} has a child, posed by the probe.", LogCategory.Life);
            AppendNewLogLines();
            string text = _villageLog.GetParsedText();
            int at = text.LastIndexOf(line, StringComparison.Ordinal);
            int paragraph = at < 0 ? -2 : _villageLog.GetCharacterParagraph(at);
            IReadOnlyList<(int Entry, int Paragraph, float Strength)> washed = _logWash.Washed;
            if (washed.Count != 1 || washed[0].Paragraph != paragraph || washed[0].Strength < 0.99f)
            {
                faults.Add($"the line is paragraph {paragraph}, washed [{string.Join(", ", washed)}]");
            }

            // Behind the text, inside the log, over the line and no other.
            Rect2 rect = _logWash.RectOf(paragraph);
            if (!_logWash.ShowBehindParent || _logWash.GetParent() != _villageLog || _logWash.MouseFilter != MouseFilterEnum.Ignore || rect.Size.Y <= 1f)
            {
                faults.Add($"it is drawn {(_logWash.ShowBehindParent ? "behind" : "over")} the text, {rect.Size.Y:F0} tall");
            }

            // A filter's click writes the log again: the wash follows the line, and no old line lights.
            RedrawTheLog();
            at = _villageLog.GetParsedText().LastIndexOf(line, StringComparison.Ordinal);
            washed = _logWash.Washed;
            if (at < 0 || washed.Count != 1 || washed[0].Paragraph != _villageLog.GetCharacterParagraph(at))
            {
                faults.Add($"redrawn, the line is paragraph {(at < 0 ? -2 : _villageLog.GetCharacterParagraph(at))}, washed [{string.Join(", ", washed)}]");
            }

            // Two seconds full, four more to nothing.
            _logWash.Pass(LogWash.Holds);
            float held = _logWash.Washed.Count == 1 ? _logWash.Washed[0].Strength : -1f;
            _logWash.Pass(2.0);
            float half = _logWash.Washed.Count == 1 ? _logWash.Washed[0].Strength : -1f;
            _logWash.Pass(1.9);
            int nearlyOver = _logWash.Washed.Count;
            _logWash.Pass(0.2);
            if (held < 0.99f || Mathf.Abs(half - 0.5f) > 0.01f || nearlyOver != 1 || _logWash.Washed.Count != 0 || _logWash.IsProcessing())
            {
                faults.Add($"after 2 s {held:F2}, 4 s {half:F2}, 5.9 s {nearlyOver} washed, 6.1 s {_logWash.Washed.Count}, still counting {_logWash.IsProcessing()}");
            }

            RedrawTheLog();
            if (_logWash.Washed.Count != 0)
            {
                faults.Add("a redraw lit an old line");
            }
        }
        finally
        {
            kin.CameByLetterOf = letterWas;
        }

        return faults.Count == 0
            ? "[widths] kin line: ✅ a relative's line is washed gold, behind its own text, and no other; through a filter's redraw; full, half, and gone in six seconds"
            : $"[widths] kin line: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>Append only entries not yet drawn; rebuilding would reset scroll.</summary>
    private void AppendNewLogLines()
    {
        IReadOnlyList<LogEntry> entries = _sink.Entries;

        for (int i = _renderedLogEntries; i < entries.Count; i++)
        {
            if (!Shown(entries[i]))
            {
                continue;
            }

            // ⭐ Kin come at a letter: their line is washed gold and fades (Joe's play note 9, D898). Asked only of a line that is
            // news — a redraw (a filter's click) writes old lines again and must not light them.
            if (i >= _logSeenThrough && SaysKinHaveCome(_loop.World, entries[i]))
            {
                _logWash.Begin(i, AppendEntry(entries[i]));
            }
            else
            {
                _logWash.MovedTo(i, AppendEntry(entries[i]));
            }
        }

        _renderedLogEntries = entries.Count;
        _logSeenThrough = entries.Count;

        // ⛔⛔ COUNTED IN PARAGRAPHS — ONE AN ENTRY — NEVER IN WRAPPED LINES (D807, Joe's crash, 2026-11-20). This asked
        // `GetLineCount()`, which counts the lines each entry WRAPS to, against keeping `MaxLogLines` ENTRIES: once the
        // kept entries wrapped past twice that many lines (three a line in a narrow column: 400 entries, 1,200 lines), the
        // trim fired again on the very next frame, and on every frame after it — `Clear()` and 400 entries of BBCode
        // re-parsed, ~30 ms a refresh with nothing new, for as long as the game ran. Joe's Ravenscar ran so for an hour
        // and a half and died inside one of those `Clear()`s (a native 0xC0000005). A paragraph is an entry and is
        // counted without laying anything out; the trim now comes once per 400 entries.
        if (_villageLog.GetParagraphCount() > MaxLogLines * 2)
        {
            _logTrims++;
            _villageLog.Clear();
            _logWash.Cleared();
            _villageLog.AppendText("(earlier entries trimmed)\n");
            for (int i = entries.Count - MaxLogLines; i < entries.Count; i++)
            {
                if (i >= 0 && Shown(entries[i]))
                {
                    _logWash.MovedTo(i, AppendEntry(entries[i]));
                }
            }
        }
    }

    /// <summary>One entry written at the log's foot; the paragraph it is — the last one, empty until now.</summary>
    private int AppendEntry(LogEntry entry)
    {
        int paragraph = _villageLog.GetParagraphCount() - 1;
        _villageLog.AppendText(LogMarkup(entry));
        return paragraph;
    }

    /// <summary>The gold behind a line of the log (D898), a child of it.</summary>
    private LogWash _logWash = null!;

    /// <summary>The entries the log has been given once: past these, an entry is news.</summary>
    private int _logSeenThrough;

    /// <summary>
    /// Whether this is the line that says a relative has come up the valley at a letter — somebody who came by letter, on this
    /// tick, named at its head (<c>SimWorld.Library.cs</c>'s sentence opens with the name): found by who came, not by the words.
    /// </summary>
    private static bool SaysKinHaveCome(SimWorld world, LogEntry entry)
    {
        if (entry.Category != LogCategory.Life)
        {
            return false;
        }

        // Newest first: kin come at the list's end, and an entry is asked once.
        for (int v = world.Villagers.Count - 1; v >= 0; v--)
        {
            Villager villager = world.Villagers[v];
            if (villager.CameByLetterOf != 0 && villager.ArrivedAtTick == entry.Tick
                && entry.Message.StartsWith(villager.FullName + " ", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether this entry belongs in the village log as the player has set it.</summary>
    private bool Shown(LogEntry entry) =>
        entry.Subsystem == "life" && _shownCategories.Contains(entry.Category);

    /// <summary>One village-log line, escaped, and coloured if it was a moment.</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ A celebration reads as one</b> (Joe, 2026-08-27). The line is picked out by identity
    /// rather than by parsing: the sim writes a moment's body to the log as well as raising it,
    /// so the two are the same string by construction and the view needs no rule about what
    /// counts as good news.
    /// </para>
    /// <para>
    /// ⚠️ <b>The escape is not optional now BBCode is on.</b> A `[` in a village sentence would
    /// otherwise be swallowed as markup and take the rest of the tag with it. Nothing narrated
    /// today contains one — this is so nothing has to keep checking.
    /// </para>
    /// <para>
    /// ⚠️ <b>One colour, not a palette.</b> The full categorisation Joe asked for — deaths,
    /// important events, ordinary information, with filters — is its own slice and wants the
    /// category to come from the sim rather than from a set of strings the view happens to hold.
    /// <b>This is the foothold, not that feature.</b>
    /// </para>
    /// </remarks>
    private string LogMarkup(LogEntry entry)
    {
        string safe = Stamped(entry, out string when).Replace("[", "[lb]", StringComparison.Ordinal);

        // ⭐ THE CATEGORY DECIDES THE COLOUR NOW, AND `_celebrated` ONLY DECIDES EMPHASIS.
        // D241 picked celebrations out by identity because the sim had no category to offer; it
        // has one now, so the colour comes from the sim's own answer and the moment-matching is
        // left doing the one thing it is still better at — **saying which discovery was big
        // enough to interrupt for.** A technique worked out is gold; the one that stopped the
        // game to tell you is gold and bold.
        Color colour = ColourOf(entry.Category);
        string tinted = $"[color=#{colour.ToRgba32():x8}]{safe}[/color]";

        // ⭐ THE STAMP IS DIMMED AND THE SENTENCE IS NOT. It is a finding aid, not a thing to read
        // — the eye should land on the prose and use the column only when it is looking for a
        // date. A stamp in the line's own colour would make every entry start with the least
        // interesting words in it.
        string stamp = when.Length == 0
            ? string.Empty
            : $"[color=#{StampColour.ToRgba32():x8}]{when}[/color]  ";

        return _celebrated.Contains(entry.Message)
            ? $"{stamp}[b]{tinted}[/b]\n"
            : $"{stamp}{tinted}\n";
    }

    /// <summary>
    /// The entry's own date, and its sentence with the now-redundant prose date taken off.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ HALF THE LOG ALREADY ENDS WITH THE DATE, SO A STAMP BOLTED ON THE FRONT WOULD SAY IT
    /// TWICE.</b> **Measured over a sixty-year run, not guessed: 94 of 193 stamped lines (48%)**
    /// end with exactly the date their own tick produces. **The stamp replaces that rather than
    /// joining it** — and because the prose form is longer than the stamp, <b>this makes those
    /// lines SHORTER, not longer.</b>
    /// </para>
    /// <para>
    /// <b>⛔⛔ SEASONAL SUMMARIES GET NO STAMP, AND FINDING OUT WHY IS THE REASON TO PROBE BEFORE
    /// SHIPPING.</b> They are written at the turn INTO a season but are ABOUT the one just ended —
    /// so a stamp read <em>"Y1 Sum · Spring of Year 1 — the village foraged 12 times"</em>, which
    /// looks like the log contradicting itself. **The stamp was right and it still read as a bug.**
    /// ⭐ They already carry their own date, in better English than a stamp, so the sim's own
    /// <c>LogCategory.Season</c> answers this — <em>no parsing, and no view-side rule about which
    /// sentences are retrospective.</em> ⚠️ They are **42% of a sixty-year log**, so the column is
    /// deliberately ragged: unstamped season lines read as headers between stamped entries, and a
    /// player who filters seasons off (one click, the biggest noise cut there is) sees every
    /// remaining line stamped.
    /// </para>
    /// <para>
    /// ⚠️ <b>THE OTHER 52% STILL SAY THE DATE MID-SENTENCE AND ARE LEFT ALONE ON PURPOSE</b> —
    /// <em>"Amos was born to the Thatcher household — Spring, Year 2. The village is now 5."</em>
    /// Ten narrating call sites across `HouseholdSystem`, `MortalitySystem`, `AgeingSystem`,
    /// `LabourAllocator` and the founding write it into the middle of a clause. **Taking those out
    /// is a change to the game's narrative voice, which is Joe's call rather than a refactor** —
    /// and two of them (the deaths) carry <c>Day 4, Spring, Year 58</c>, which is more precise than
    /// any stamp. *Recorded rather than done.*
    /// </para>
    /// <para>
    /// <b>⛔ IT IS NOT PARSING THE SENTENCE, AND THE DISTINCTION MATTERS BECAUSE D241 REFUSED TO
    /// PARSE ONE.</b> That ruling was about inferring *meaning* from prose — which line is a
    /// celebration — and it stands. This asks a different question: the view **constructs** the
    /// exact string the clock would have produced for this entry's own tick and tests whether the
    /// sentence ends with it. **A match is proof, not a guess**, and a miss changes nothing:
    /// the eleven sentences that carry the date mid-clause (<em>"X starved to death at 77, Day 4,
    /// Spring, Year 58. They had survived…"</em>) simply keep it, and are still stamped.
    /// </para>
    /// <para>
    /// <b>⚠️ THE HONEST ALTERNATIVE, NAMED SO NOBODY THINKS THIS WAS THE ONLY OPTION:</b> take the
    /// dates out of all 47 sentences at the source. **That is the cleaner end state and it is a
    /// change to the game's narrative voice across every system**, which is Joe's call rather than
    /// a refactor — several of those sentences are written to end on the date. If he wants it,
    /// this method collapses to two lines.
    /// </para>
    /// <para>
    /// ⚠️ <b>The clock is derived from the tick, never stored</b> (<see cref="SimClock.FromTick"/>),
    /// so this is the same calendar the sim used when it wrote the line — not a second opinion
    /// about what time it was.
    /// </para>
    /// </remarks>
    private string Stamped(LogEntry entry, out string when)
    {
        SimClock at = SimClock.FromTick(entry.Tick, _loop.World.Config);

        // "Y58 Spr" — the year first, because that is what a player scanning sixty years is
        // looking for, and three letters of season because the four are distinguishable at three.
        // Empty for a seasonal summary, which dates itself; see this method's remarks.
        when = entry.Category == LogCategory.Season
            ? string.Empty
            : $"Y{at.Year} {SeasonRules.Named(at.Season)[..3]}";

        string prose = $" {at.SeasonAndYear()}.";
        if (!entry.Message.EndsWith(prose, StringComparison.Ordinal))
        {
            return entry.Message;
        }

        // ⛔⛔ AND THE CUT LEAVES A DANGLING CONNECTIVE IF YOU DO NOT TIDY AFTER IT — which is not
        // a thing I reasoned out, it is a thing the rendered output said out loud:
        // *"Agnes is dangerously cold and is going in to get warm —"*. **Some sentences join the
        // date with an em dash rather than a full stop**, so removing the date removes what the
        // dash was pointing at and leaves the line hanging mid-thought.
        // ⭐ *Print what the control will actually show before believing a string transform.*
        string cut = entry.Message[..^prose.Length].TrimEnd(' ', '—', '-', ',', ';', ':');

        return cut.Length == 0 || cut[^1] is '.' or '!' or '?'
            ? cut
            : cut + ".";
    }

    /// <summary>The village log's timestamp column — present, and quiet.</summary>
    private static Color StampColour => UiLook.Stamp;

    private static int LivingHouseholds(SimWorld world)
    {
        int count = 0;
        for (int i = 0; i < world.Households.Count; i++)
        {
            if (world.LivingMembersOf(world.Households[i]) > 0)
            {
                count++;
            }
        }

        return count;
    }

    // ---------------------------------------------------------------
    //  Layout
    // ---------------------------------------------------------------

    /// <summary>
    /// The valley fills the window and everything else floats on top of it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Rebuilt on Joe's call after watching the old one — <em>"I'm finding the info hard
    /// to read"</em> — with Banished itself as the reference. The old layout was a single
    /// vertical stack: header, controls, map, panels underneath. Everything competed with
    /// the map for height, the map got whatever was left, and the header's own sentences
    /// were squeezed into one clipped line because there was nowhere else for them to go.
    /// </para>
    /// <para>
    /// <b>Floating panels fix the class of bug rather than an instance of it.</b> Nothing
    /// shares a layout with the map any more, so a panel that grows by a line cannot move
    /// the world — which is what D54 spent a fixed-height strip and an ellipsis working
    /// around. The alert wraps to three lines now and the only consequence is that the
    /// alert is three lines tall.
    /// </para>
    /// <para>
    /// Panels are pinned to the corners the way Banished pins them: what the village is
    /// doing top-left, what just happened top-right, who lives here bottom-left, whatever
    /// you clicked on the right, and the controls bottom-right where your hand already is.
    /// </para>
    /// </remarks>
    private void BuildUi()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        // The valley, full-window and BEHIND everything. Added first, because draw order
        // here is child order and every panel has to be on top of the world it describes.
        _map = new VillageMap { ClipContents = true };
        _map.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _map.BuildingClicked += OnBuildingClicked;
        _map.StoneClicked += id => OpenThePersonPage(id);
        _map.WaitingDeadClicked += id => OpenThePersonPage(id);
        _map.WhatsHereAsked += OnWhatsHereAsked;
        _map.HeapClicked += OnHeapClicked;
        _map.VillagerClicked += OnVillagerClicked;

        // ⭐ A click on one of the band greets them (D1101, call N1) — the strip's chip does the same.
        _map.BandClicked += WelcomeTheBand;
        _map.CarterClicked += GreetTheCarter;
        _map.MinstrelClicked += HearTheMinstrel;
        AddChild(_map);

        AddTheFrameCounter();

        // ⭐ TWO COLUMNS, AND PANELS LIVE IN THEM RATHER THAN BESIDE THEM. Joe: *"when the
        // 'what the village is told' window is open, you can see 'the village' window
        // underneath."* Every panel used to anchor itself to a corner at an offset somebody
        // had to work out, so two panels growing toward each other overlapped — and once they
        // were see-through, what showed through was another panel rather than the valley.
        //
        // **A column makes overlap impossible by construction** instead of by choosing sizes
        // carefully, which is the only kind of fix that survives adding a seventh panel.

        BuildTopBars();
        // ⭐ THE ROSTER FIRST, SO PROFESSIONS STACKS BELOW IT (D326, Joe). `_docked` order IS the
        // default stacking order, so "immediately below The village" is a build-order fact rather
        // than a coordinate — which is what keeps it true when a panel above them changes height.
        BuildRosterPanel();
        BuildTheBuildingsPanel();
        BuildProfessionsPanel();
        BuildStockLimitsPanel();
        BuildTheBuildQueuePanel();
        BuildTheTreePanel();

        // Top of the right-hand column, which is where Banished puts it and where Joe's
        // screenshot has it — above the log, so the two things you glance at are together.
        BuildMinimapPanel();
        BuildLogPanel();
        BuildInspectorPanel();

        // Last of the panels, because it lists the ones built before it.
        BuildSettingsPanel();
        BuildControlPanel();
        DressTheBuildBar(); // the oak's tray and tiles on the build bar (alternate-ui.md §2 row 10, A583)
        BuildTheWindowsColumn();
        DressThePeopleTabs(); // the oak's one window for People and Professions, tabbed (alternate-ui.md §2 row 1, A581)
        StartTheSeen(_viewToRestore);
        BuildTheDevBar();

        // ⭐ START PAUSED (Joe, 2026-08-25): the player unpauses to begin. It was 1.0, so
        // the valley started running the moment the window appeared — and the founding is
        // the one stretch of this game that asks the player to act inside a single year
        // (D74). Reading the map, painting ground and marking a store is not something to
        // do against a clock that started without being asked.
        //
        // Space unpauses, and `SetSpeed` already writes "PAUSED" into the label from
        // `_driver.IsPaused`, so the header says so from the first frame.
        SetSpeed(0.0);

        BuildTheMomentPanel();
        BuildThePassingPanel();
        DressTheAlertsAndTheLog(); // the oak's alerts and the log's rule (alternate-ui.md §2 rows 12–13, A585)
        BuildTheMoveQuestion();

        // Start on Selected, and set the button's label from the same switch that the
        // key binding uses — two places writing that text would eventually disagree.
        _detail = MapDetail.Off;
        CycleDetail();
    }

    /// <summary>Where the panels sit, in pixels from the edge they are pinned to.</summary>
    private const int Edge = 14;

    /// <summary>
    /// How tall the two scrolling lists stand — the roster and the village log.
    /// </summary>
    /// <remarks>
    /// They were 280 and 210, chosen separately and for no stated reason. One number, and a
    /// smaller one, because the type came down (<see cref="RowSize"/>): 190 pixels is about
    /// eleven names at 13-point, against ten at 16. <b>More list in less panel</b>, which is
    /// the whole trade Joe asked for.
    /// </remarks>
    private const int ListHeight = 190;

    /// <summary>
    /// The village at a glance, along the map's top edge: what it holds, and who is here (D378).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe's UI pass, slice 2</b> (`specs/the-cards.md §5`): the Overview panel — a dozen
    /// rows in a window — becomes two bars where the eye already is. *"Remove text where you
    /// can."* The resources box is two rows of eight goods with a <c>more ▾</c> for the rest; the
    /// villagers box is the four counts he looks at most, a laborer count beside them, and the
    /// clock. Everything the Overview held that is not a number the player glances at — the
    /// seed, the log path, the build, the roadmap of goods that do not exist yet — went to
    /// Settings, where a thing consulted once belongs.
    /// </para>
    /// <para>
    /// <b>⛔ Fixed height and fixed width, by construction.</b> Every number is an
    /// <see cref="Amount"/> cell (D367), so a heap of 12,345 cannot widen the bar; the names
    /// are static; <c>more ▾</c> opens a popup rather than a fold, because a fold would grow the
    /// bar and push the roster under it. The probe's <c>bars:</c> line poses every cell at its
    /// longest and refuses a bar that moved.
    /// </para>
    /// <para>
    /// <b>One floater, two boxes.</b> The outer panel has no skin and no title — so it is not
    /// foldable, not draggable and not in Settings' window list, exactly like the control bar —
    /// and the two skinned boxes inside it are what the player sees. One node to position, one
    /// to measure, and the left column starts below it (<see cref="TopOfTheLeftColumn"/>).
    /// </para>
    /// </remarks>
    private void BuildTopBars()
    {
        VBoxContainer body = Floating(Edge, Edge, 0, 0, Corner.TopLeft);
        _topBar = _panels[^1];
        _topBar.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());

        // ⭐ THE STRIP (hud.md §6, D877): one slip, its groups in a flow — name and time, the goods, the people, the nomads
        // switch — that wraps a whole group onto a second line only when one line would reach the right column (Joe:
        // "Wrap to two lines"). Its width is set where the window, the scale or a cell's showing changes (`FitTheStrip`).
        _stripSlip = new PanelContainer();
        _stripSlip.AddThemeStyleboxOverride("panel", UiLook.TopBox(0.94f));
        body.AddChild(_stripSlip);

        _topStrip = new HFlowContainer();
        _topStrip.AddThemeConstantOverride("h_separation", StripGap);
        _topStrip.AddThemeConstantOverride("v_separation", 3);
        _stripSlip.AddChild(_topStrip);

        _topStrip.AddChild(BuildTheNameAndTime());
        _topStrip.AddChild(BuildResourcesBox());
        _topStrip.AddChild(BuildVillagersBox());
        _topStrip.AddChild(BuildTheNomadsSwitch());
        DressTheTopBoards(); // the oak's four boards and the year's dial (alternate-ui.md §2 rows 7–8, A579)
        RefuseKeyboardFocus(_topStrip);
    }

    /// <summary>The bar itself, for the probe and for whatever has to sit below it.</summary>
    private PanelContainer _topBar = null!;

    /// <summary>
    /// The eight goods on the bar, in Joe's order, two rows. <b>Every other good the catalogue
    /// has goes behind <c>more ▾</c></b>, in catalogue order.
    /// </summary>
    /// <remarks>
    /// A short hand list rather than the catalogue walk the Overview did, because the rows are
    /// his (*"food, produce, wheat, fish, meat / logs, firewood, stone, tools"*) and the
    /// catalogue's order is not (fish and meat sit before wheat there). ⚠️ The catalogue is
    /// still what decides <em>whether</em> a good exists: a modded good lands in the popup the
    /// day it is added, which is D210's rule kept — the bar never hides a good, it only
    /// decides which eight are on the front. *"Customisable which goods show"* is Joe's later.
    /// </remarks>
    private static readonly Goods[][] BarRows =
    {
        new[] { Goods.Produce, Goods.Wheat, Goods.Fish, Goods.Meat },
        // ⭐ Iron beside stone since the mine (Joe, D449): a miner's output was otherwise on store
        // cards only. Nine on the front now.
        new[] { Goods.Logs, Goods.Firewood, Goods.Stone, Goods.Iron, Goods.Tools },
    };

    /// <summary>The strip's goods (hud.md §6.2): every good on the front in `BarRows`' order, then <c>more ▾</c> — one group.</summary>
    private HBoxContainer BuildResourcesBox()
    {
        SimWorld world = _loop.World;
        HBoxContainer goods = BarRow();

        // ⭐ ONE FOOD FIGURE, AND THE FOOD GOODS FOLDED INTO IT (hud.md §6.1–6.2, A209, call 4): forage, wheat, fish and meat
        // are in its tooltip and in `more ▾`. Every other good shows while the stores hold any (`Refresh`).
        AddTheFoodFigure(goods);
        foreach (Goods[] row in BarRows)
        {
            foreach (Goods good in row)
            {
                if (!world.GoodsCatalog.Edible(good))
                {
                    AddGoodsCell(goods, world, good);
                }
            }
        }

        goods.AddChild(BuildTheMoreButton(world));
        return goods;
    }

    private static HBoxContainer BarRow()
    {
        // 7 between cells, not 9, since iron joined the second row (D449): nine wide there ran the
        // bar 7px under the right column at 75 %, which the probe's `bars:` line caught.
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 7);
        return row;
    }

    /// <summary>A chip, a number that cannot widen, and a name — one cell of a bar.</summary>
    private static Label AddBarCell(HBoxContainer row, Control? mark, string name, float width = BarAmountWidth)
    {
        var cell = new HBoxContainer();
        cell.AddThemeConstantOverride("separation", 5);
        if (mark is not null)
        {
            cell.AddChild(mark);
        }

        // ⚠️ `Fill`, not the `ExpandFill` the Overview's cells had: in a row of cells an
        // expanding one takes the slack and the bar's width stops being its contents'.
        Label number = Amount(width);
        number.SizeFlagsHorizontal = SizeFlags.Fill;
        cell.AddChild(number);
        cell.AddChild(Muted(name));
        row.AddChild(cell);
        return number;
    }

    private void AddGoodsCell(HBoxContainer row, SimWorld world, Goods goods)
    {
        string goodsName = world.GoodsCatalog.NameOf(goods);
        Label held = AddBarCell(row, UiIcons.Or("goods", goodsName, () => WorldChip(ChipColour(goods)), UiIcons.BarSide),
            world.GoodsCatalog.ShownNameOf(goods));
        _goodsReadouts.Add((goods, held));

        // ⭐ THE ⚠ WHEN THE PLAYER'S LIMIT IS MET (D409). Joe: *"there should be a message or signal
        // somewhere visible for the user in the UI to indicate that the limit for logs is reached."*
        // A slot of its own at a fixed width, so the bar never moves when it comes and goes (D367),
        // and beside amber rather than instead of it: amber is *short*, ⚠ is *stopped at your number*.
        var mark = new Label { CustomMinimumSize = new Vector2(LimitMarkWidth, 0f), MouseFilter = MouseFilterEnum.Pass };
        mark.AddThemeFontSizeOverride("font_size", 12);
        mark.AddThemeColorOverride("font_color", LightStopped);
        UiLook.WarningMark(mark); // the oak's wax badge (alternate-ui.md §2 row 9, A577)
        held.GetParent().AddChild(mark);
        _limitMarks.Add((goods, mark));
        _frontCells.Add((goods, (Control)held.GetParent(), held, mark));
    }

    /// <summary>The goods on the strip's front, each with its whole cell — hidden at zero unless short or stopped (A208).</summary>
    private readonly List<(Goods Goods, Control Cell, Label Held, Label Mark)> _frontCells = new();

    /// <summary>Room for one ⚠ at the bar's size.</summary>
    private const float LimitMarkWidth = 18f;

    private readonly List<(Goods Goods, Label Mark)> _limitMarks = new();

    /// <summary>Room for "123,456" at <see cref="RowSize"/> — a bar's cell, narrower than a panel's.</summary>
    private const float BarAmountWidth = 48f;

    /// <summary>
    /// <c>more ▾</c>: the goods not on the front of the bar, and the two things that are not
    /// in the stores — in a popup, so the bar's height never moves.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The permanent row is D367's: goods lying in the yard, <c>—</c> when there is nothing and
    /// <c>+N</c> when there is. The per-good reason a heap is on the ground (D134's three states)
    /// is its tooltip. ⛔ The three food-total rows (D394's shelves, huts and larders) went with the
    /// food total (D410).
    /// </para>
    /// <para>
    /// ⚠️ A <see cref="PopupPanel"/> is a <see cref="Window"/>, not a child in the scaled tree, so
    /// it is told the UI scale each time it opens rather than inheriting it.
    /// </para>
    /// </remarks>
    private Button BuildTheMoreButton(SimWorld world)
    {
        var more = new Button
        {
            Text = "more ▾",
            Flat = true,
            TooltipText = "The rest of the goods · on the ground",
        };
        more.AddThemeFontSizeOverride("font_size", 12);

        _morePopup = new PopupPanel { WrapControls = true };
        _morePopup.AddThemeStyleboxOverride("panel", PanelSkin());
        more.AddChild(_morePopup);

        // ⭐ In the goods' groups (D1272), a heading over each — the same groups as every store's card and the Stores list — and laid
        // out in three columns of whole groups, a group never split: one column of 54 goods and 14 headings stood taller than the
        // game's window (D1262), seen on a copy of Joe's Ravenscar save. A column starts a new group once it holds its third.
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 24);
        _morePopup.AddChild(columns);
        IReadOnlyList<(string Group, IReadOnlyList<Goods> Goods)> groups = GoodsInGroups(world);
        int third = (groups.Sum(g => g.Goods.Count + 1) + 1 + MoreColumns - 1) / MoreColumns; // + the "on the ground" row
        GridContainer table = MoreColumn(columns);
        int rows = 0;
        foreach ((string group, IReadOnlyList<Goods> members) in groups)
        {
            if (rows > 0 && rows + ((members.Count + 1) / 2) > third && columns.GetChildCount() < MoreColumns)
            {
                table = MoreColumn(columns);
                rows = 0;
            }

            rows += members.Count + 1;
            Control[] head = { new Control(), Muted(group.ToUpperInvariant()), new Control() };
            foreach (Control cell in head)
            {
                table.AddChild(cell);
            }

            var firsts = new List<Control>();
            foreach (Goods goods in members)
            {
                // ⭐ EVERY GOOD, the front's too (hud.md §6.2): a good at zero leaves the strip's front, so `more ▾` is where every
                // good the village knows stays with its zero (D502 still hides what it does not know).
                Control chip = UiIcons.Or("goods", world.GoodsCatalog.NameOf(goods), () => Chip(ChipColour(goods)));
                Label name = Muted(world.GoodsCatalog.ShownNameOf(goods));
                table.AddChild(chip);
                table.AddChild(name);
                Label held = Amount();
                table.AddChild(held);
                _goodsReadouts.Add((goods, held));
                _goodRows.Add((goods, new Control[] { chip, name, held }));
                firsts.Add(chip);
            }

            _goodHeads.Add((head, firsts));
        }

        table.AddChild(new Control());
        _onTheGroundLabel = Muted("on the ground");
        _onTheGroundLabel.MouseFilter = MouseFilterEnum.Pass;
        table.AddChild(_onTheGroundLabel);
        _onTheGround = Amount();
        _onTheGround.MouseFilter = MouseFilterEnum.Pass;
        table.AddChild(_onTheGround);

        more.Pressed += () =>
        {
            Rect2 at = more.GetGlobalRect();
            _morePopup.ContentScaleFactor = _uiScale;
            _morePopup.Popup(new Rect2I((int)at.Position.X, (int)at.End.Y + 2, 0, 0));
        };

        return more;

        static GridContainer MoreColumn(HBoxContainer columns)
        {
            var column = new GridContainer { Columns = 3, SizeFlagsVertical = SizeFlags.ShrinkBegin };
            column.AddThemeConstantOverride("h_separation", 10);
            column.AddThemeConstantOverride("v_separation", 2);
            columns.AddChild(column);
            return column;
        }
    }

    /// <summary>How many columns <c>more ▾</c> lays its groups out in (D1272).</summary>
    private static int MoreColumns => UiLook.TopBoards ? 4 : 3; // four under the oak's taller boards (alternate-ui.md §2 row 7, A579)

    private PopupPanel _morePopup = null!;
    private Label _onTheGround = null!;
    private Label _onTheGroundLabel = null!;

    /// <summary>
    /// Who is here — total, adults, children, elders, laborers — and the clock.
    /// </summary>
    /// <remarks>
    /// *"17 villagers"* is the number; *"11 adults and 4 children"* is the one that tells you
    /// whether the village is growing or ageing out, which is the question a generational game
    /// is about. ~~The laborer count is the Professions panel's, put where it is read~~ — off the bar since D816 (Joe's
    /// play note 5: it is in Professions, beside the able adults it is one of). The dots
    /// are the map's own villager colours, so a child on the bar and a child in the valley are
    /// one fact.
    /// </remarks>
    private HBoxContainer BuildVillagersBox()
    {
        HBoxContainer counts = BarRow();
        _populationCell = AddBarCell(counts, WorldChip(VillageMap.AdultColour), "villagers", HeadcountWidth);
        _adultsCell = AddBarCell(counts, null, "adults", HeadcountWidth);
        _childrenCell = AddBarCell(counts, WorldChip(VillageMap.ChildColour), "children", HeadcountWidth);

        // ⭐ AND HOW MANY OF THEM ARE AT SCHOOL (Joe's play note 5, D817) — "students" (his word).
        _inSchoolCell = AddBarCell(counts, null, "students", HeadcountWidth);
        _eldersCell = AddBarCell(counts, WorldChip(VillageMap.ElderColour), "elders", HeadcountWidth);

        // Households beside the people since the strip (hud.md §6.4); they were on the clock's line.
        _householdsLabel = Muted(string.Empty);
        counts.AddChild(_householdsLabel);

        // ⭐ THE STANDING UNHOUSED COUNT (D571; Joe, D568) — faint until there is nowhere left to build, then ink with its
        // tooltip (`NeedsMoreResidentialLand`): a family with a site being raised is a number, not a warning.
        _unhousedLabel = Muted(string.Empty);
        counts.AddChild(_unhousedLabel);

        // ⭐ THE RUN-DOWN COUNT (W6, `health.md §5.4`, Joe's call 8): shown only while anybody is, so a glance says whether it is
        // one person or the village; its tooltip says why and what answers it.
        _runDownLabel = Muted(string.Empty);
        counts.AddChild(_runDownLabel);

        // ⭐ THE DRY YEAR (W8, `drought.md §5.4`): shown from its warning to Winter's turn; its tooltip says what answers it.
        // Its dot and its painted icon before the words (A373, `drought-art.md` pick 6), shown and hidden with them, so every
        // place that sets the words' visibility sets the chip's.
        _dryYearDot = Muted("·");
        _dryYearIcon = UiIcons.Slot(UiIcons.Side);
        _dryYearIcon.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        UiIcons.Show(_dryYearIcon, "alerts", "dry-year");
        _dryYearLabel = Muted(string.Empty);
        _dryYearLabel.VisibilityChanged += () =>
        {
            _dryYearDot.Visible = _dryYearLabel.Visible;
            _dryYearIcon.Visible = DryYearIconShows();
        };
        _dryYearLabel.Visible = false;
        _dryYearDot.Visible = false;
        _dryYearIcon.Visible = false;
        counts.AddChild(_dryYearDot);
        counts.AddChild(_dryYearIcon);
        counts.AddChild(_dryYearLabel);
        return counts;
    }

    /// <summary>
    /// ⭐ THE NOMADS SWITCH (Joe, D568 → D572), the strip's last group (hud.md §6 item 5, A207: <i>"keep nomads toggle in top
    /// bar"</i>). The village's own switch: hashed when off, saved with the village, never a setting.
    /// </summary>
    private HBoxContainer BuildTheNomadsSwitch()
    {
        var group = new HBoxContainer();
        _nomadsTick = new CheckBox
        {
            Text = "nomads may come",
            ButtonPressed = true,
            TooltipText = "Bands of nomads come up the valley every few years and settle here. Off: nobody comes, and an empty valley is never found again.",
            FocusMode = Control.FocusModeEnum.None,
        };
        _nomadsTick.AddThemeFontSizeOverride("font_size", 12);
        _nomadsTick.Toggled += on => _loop.World.NomadsEnabled = on;

        // ⛔ The box itself goes on the bar (D1158): D1101 dropped this line when it added the chip, and the box was built, kept in step
        // with the village and driven by the probe, and never shown — Joe's Willowdale note 1, "nomads toggle gone".
        group.AddChild(_nomadsTick);

        // ⭐ THE BAND COMING (D1101, `nomads.md §4.3b`, call N1): from the knock until they are greeted, the chip beside the switch
        // says where they are and greets them when pressed — as a click on any of them on the map does.
        _welcomeTheBand = new Button { Visible = false, FocusMode = Control.FocusModeEnum.None };
        _welcomeTheBand.AddThemeFontSizeOverride("font_size", 12);
        _welcomeTheBand.Pressed += WelcomeTheBandFromTheChip;
        group.AddChild(_welcomeTheBand);

        // ⭐ The wandering carter's chip (W11, D1106): while he waits to be greeted, then while his wares are laid out.
        group.AddChild(BuildTheCartersChip());

        // ⭐ The minstrel's chip (D1324): while they sing at the tavern and the village has a song to choose.
        group.AddChild(BuildTheMinstrelsChip());
        return group;
    }

    private Button _welcomeTheBand = null!;

    /// <summary>
    /// The chip pressed: the camera goes to the band, then they are welcomed (Joe's Willowdale note 6, D1165 — "pressing the greeting
    /// should bring the camera to them"). A click on one of them on the map is already where they are, and leaves the camera be.
    /// </summary>
    private void WelcomeTheBandFromTheChip()
    {
        if (_map.WhereTheBandIs(_loop.World) is Vector2 at)
        {
            _map.CentreOn(at);
        }

        WelcomeTheBand();
    }

    /// <summary>The player greets the band — from the chip or from a click on one of them (D1101).</summary>
    private void WelcomeTheBand()
    {
        if (_loop.World.WelcomeTheBand())
        {
            ShowTheBandComing(_loop.World);
        }
    }

    /// <summary>
    /// The chip while a band is coming and not yet greeted (D1101): on the road, then at the camp. Its words are set only when they
    /// change — a refresh that writes the same text still relays the strip out.
    /// </summary>
    private void ShowTheBandComing(SimWorld world)
    {
        bool shows = world.BandComing is { Welcomed: false };
        string text = !shows ? string.Empty
            : world.BandWaiting ? $"Nomads wait {world.WhereTheBandCamps} — welcome them" : "Nomads on the road — welcome them";
        if (_welcomeTheBand.Text != text)
        {
            _welcomeTheBand.Text = text;
            _welcomeTheBand.TooltipText = !shows ? string.Empty
                : $"{world.BandComing!.Band.FamilyNames}, {world.BandComing.Band.People} souls, come to make a home here. Welcome them "
                    + "here or by clicking one of them on the map; if nobody does, they settle on their own when the season turns.";
        }

        if (_welcomeTheBand.Visible != shows)
        {
            _welcomeTheBand.Visible = shows;
        }
    }

    /// <summary>
    /// Room for "1,234" — a headcount, which is never six figures. Narrower than a goods cell so
    /// the whole bar clears the right-hand column at the default scale (the probe says where it ends).
    /// </summary>
    private const float HeadcountWidth = 34f;

    private Label _populationCell = null!;
    private Label _adultsCell = null!;
    private Label _childrenCell = null!;
    private Label _eldersCell = null!;
    private Label _unhousedLabel = null!;
    private Label _runDownLabel = null!;

    private Label _dryYearLabel = null!;

    private Label _dryYearDot = null!;

    private TextureRect _dryYearIcon = null!;

    /// <summary>Which picture the chip's icon holds: the black ear (a blight's, A380) or the sun over a crack (a dry year's).</summary>
    private bool _dryYearIconIsBlight;

    /// <summary>The chip's icon shows with its words, when its year's picture is painted.</summary>
    private bool DryYearIconShows() => _dryYearLabel.Visible && _dryYearIcon.Texture is not null;

    private CheckBox _nomadsTick = null!;

    /// <summary>
    /// A right-aligned number cell that <b>cannot widen its column</b> (D367).
    /// </summary>
    /// <remarks>
    /// A Godot <see cref="Label"/> reports its text's width as its minimum, so a long string in
    /// one cell is a wider panel — which is how the Overview breathed in and out as heaps and
    /// larders came and went. <c>ClipText</c> is what stops the text from being the minimum; the
    /// fixed minimum is what keeps the numbers aligned; the ellipsis is the honest failure if a
    /// number ever outgrows it.
    /// </remarks>
    private static Label Amount(float width = AmountWidth)
    {
        Label label = Body(string.Empty);
        UiLook.Figures(label); // lining figures (hud.md §12, D881)
        label.HorizontalAlignment = HorizontalAlignment.Right;
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;

        // ⚠️ THE OVERRUN BEHAVIOUR IS THE ONE THAT MATTERS, measured: a Label with any trimming
        // set stops counting its text toward its minimum; `ClipText` alone does not (the red
        // check with only it reverted scored zero). Both, so the intent is legible.
        label.ClipText = true;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        label.CustomMinimumSize = new Vector2(width, 0f);
        return label;
    }

    /// <summary>
    /// Amber on a bar's number: <b>the village is short of it</b>, by the sim's own reckoning.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>The same predicates that staff the trades, so the bar and the Professions panel
    /// cannot disagree</b> (D378): firewood while <see cref="LabourQuota.WoodcuttersWanted"/>
    /// wants hands, logs while <see cref="LabourQuota.ForestersWanted"/> does, tools while
    /// <see cref="LabourQuota.SmithsWanted"/> does (D391). Nothing else has a demand function
    /// today, so nothing else goes amber — and a stock limit is deliberately not one: a limit is
    /// a ceiling, and holding less than a ceiling is not a shortage. ⛔ Food no longer goes amber:
    /// its amber was the food total's, and the total left the bar on Joe's word (D410).
    /// </para>
    /// <para>
    /// A founding village is short of all three, so the bar opens amber. That is honest: it is.
    /// </para>
    /// </remarks>
    private static void ShowShortfall(Label number, bool wanting, string why, string? counts = null)
    {
        if (wanting)
        {
            number.AddThemeColorOverride("font_color", LightStopped);
            number.TooltipText = counts is null ? why : $"{counts} {Capitalise(why)}.";
            number.MouseFilter = MouseFilterEnum.Pass;
        }
        else
        {
            number.RemoveThemeColorOverride("font_color");
            number.TooltipText = counts ?? string.Empty;
            if (counts is not null)
            {
                number.MouseFilter = MouseFilterEnum.Pass; // a good's number always says what it counts (D1286)
            }
        }
    }

    /// <summary>Room for "1,269,000" at <see cref="RowSize"/>.</summary>
    private const float AmountWidth = 64f;

    /// <summary>A small square of colour standing in for an icon.</summary>
    private static ColorRect Chip(Color colour) => new()
    {
        Color = colour,
        CustomMinimumSize = new Vector2(10, 10),
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
    };

    /// <summary>
    /// A world thing's colour in the bar — a villager, a good — inked on a square of the world's parchment (D637), so a
    /// dark villager or a pale flour reads on the slate bar as it does in the valley. Same 10 px as <see cref="Chip"/>.
    /// </summary>
    private static ColorRect WorldChip(Color colour)
    {
        ColorRect chip = Chip(VillageMap.Parchment);
        var swatch = new Panel { Position = new Vector2(2, 2), Size = new Vector2(6, 6), MouseFilter = MouseFilterEnum.Ignore };
        swatch.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = colour,
            BorderColor = VillageMap.Ink,
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
        });
        chip.AddChild(swatch);
        return chip;
    }

    /// <summary>What colour a good reads as — <b>one answer, shared with the map</b>.</summary>
    /// <remarks>
    /// ⭐ The table moved to <see cref="GoodsPalette"/> when goods started being drawn where
    /// they lie (2026-09-05). A chip in this panel and a heap in the valley have to be the
    /// same colour, or they are two facts rather than one.
    /// </remarks>
    private static Color ChipColour(Goods goods) => GoodsPalette.ColourOf(goods);

    /// <summary>Every goods row's amount label, so the tick can fill them in.</summary>
    private readonly List<(Goods Goods, Label Held)> _goodsReadouts = new();

    /// <summary>The whole valley, small, with a box round what you are looking at.</summary>
    /// <remarks>
    /// <b>An ordinary panel</b>, so it collapses with <c>c</c>, hides with <c>h</c> and turns
    /// off from Settings like everything else — the alternative was a control anchored to a
    /// corner of its own, which is precisely the second panel mechanism D113 spent a session
    /// arguing out of existence.
    /// </remarks>
    private void BuildMinimapPanel()
    {
        VBoxContainer body = InColumn(right: true, 0, "The valley");
        _minimapPanel = _panels[^1];

        _minimap = new Minimap();
        _minimap.LookAt += tile => _map.CentreOn(tile);
        body.AddChild(_minimap);
    }

    private Minimap _minimap = null!;

    /// <summary>The valley's window (the minimap) and the log's — named for the windows' column (D876).</summary>
    private PanelContainer _minimapPanel = null!;

    private PanelContainer _villageLogPanel = null!;

    /// <summary>The story so far — Banished's event log, in much the same corner.</summary>
    private void BuildLogPanel()
    {
        // ⛔ HEIGHT 0 for the same reason as the roster: a `RichTextLabel` with
        // `ScrollFollowing` scrolls itself, so a `ScrollContainer` around it lays it out at its
        // minimum of zero. Measured: `chars 73, size 288x0` — **every line the village had
        // narrated was present and none of it was drawn.** See `BuildRosterPanel`.
        VBoxContainer body = InColumn(right: true, 0, "Village log");
        _villageLogPanel = _panels[^1];

        // ⭐ BBCODE IS ON SO A CELEBRATION CAN READ AS ONE (Joe, 2026-08-27: a discovery should be
        // *"a different font color in the village log"*). ⚠️ **Everything appended must go through
        // `LogMarkup` from here on** — with BBCode enabled a stray `[` in a village sentence
        // becomes markup and the line silently loses text. Nothing narrated today contains one;
        // the escape is there so nothing has to remember that.
        _villageLog = new RichTextLabel
        {
            ScrollFollowing = true,
            BbcodeEnabled = true,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, ListHeight),
        };

        // A RichTextLabel does not go through `Body`, so it kept Godot's 16 while everything
        // around it shrank — which is exactly the panel Joe named first.
        // ⛔⛔ EVERY VARIANT, NOT JUST `normal` — Joe, 2026-08-28, with a screenshot: *"what is this
        // font size in the village log? got big out of nowhere!"*
        //
        // **A `RichTextLabel` picks a DIFFERENT theme font per markup variant**, and only
        // `normal_font_size` was overridden. That was invisible for as long as nothing in the log
        // was ever bold — and D241 started wrapping a celebrated discovery in `[b]`, which fell
        // through to Godot's default **16** while every other line rendered at `RowSize`. So the
        // one line the player is most meant to notice was the one that looked broken.
        //
        // ⚠️ **Turning BBCode on is what made a second font size reachable at all.** The lesson
        // is not "remember bold": it is that enabling markup enables every theme slot the markup
        // can name, and overriding one of them is overriding none of them.
        // ⭐ AND THE LOG ALONE RUNS SMALLER THAN EVERY OTHER PANEL SINCE 2026-08-29 (Joe, asking
        // for timestamps: *"smaller font to compensate for the extra text"*). ⚠️ **It is the one
        // panel that is READ rather than SCANNED** — every other list is short labelled rows, and
        // this is prose that has to hold sixty years of it. **The variants are all set together
        // for the reason the paragraph above records**: overriding one theme slot is overriding
        // none of them.
        _villageLog.AddThemeFontSizeOverride("normal_font_size", LogSize);
        _villageLog.AddThemeFontSizeOverride("bold_font_size", LogSize);
        _villageLog.AddThemeFontSizeOverride("italics_font_size", LogSize);
        _villageLog.AddThemeFontSizeOverride("bold_italics_font_size", LogSize);
        _villageLog.AddThemeFontSizeOverride("mono_font_size", LogSize);
        body.AddChild(_villageLog);
        _logWash = new LogWash(_villageLog);
        _villageLog.AddChild(_logWash);

        // ⭐⭐ ONE SWITCH PER CATEGORY (Joe, 2026-08-27: *"a filter for each category… optimize
        // noise to signal ratio"*). **Under the log rather than above it**, because the log is
        // what the panel is for and a row of controls above it pushes the newest line down.
        //
        // ⚠️ **`Ordinary` gets a switch too, and it is the one worth having.** It is the bulk of
        // the log by a wide margin, so *"show me only what I chose to care about"* is exactly
        // "turn Ordinary off" — a filter set that could not mute the majority would not change
        // the ratio it exists to change.
        var filters = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        filters.AddThemeConstantOverride("h_separation", 6);
        filters.AddThemeConstantOverride("v_separation", 2);

        foreach (LogCategory category in System.Enum.GetValues<LogCategory>())
        {
            _shownCategories.Add(category);

            var toggle = new CheckBox
            {
                Text = CategoryName(category),
                ButtonPressed = true,
                Flat = true,
            };

            toggle.AddThemeFontSizeOverride("font_size", RowSize);

            // ⭐ THE SWITCH IS THE COLOUR, so the filter row doubles as the legend. A key
            // somewhere else is a second thing to keep in step with the first.
            toggle.AddThemeColorOverride("font_color", ColourOf(category));
            toggle.AddThemeColorOverride("font_pressed_color", ColourOf(category));
            toggle.AddThemeColorOverride("font_hover_color", ColourOf(category));
            UiLook.Chip(toggle, ColourOf(category)); // the oak's tinted chip (alternate-ui.md §2 row 11, A577)

            LogCategory captured = category;
            toggle.Toggled += on =>
            {
                if (on)
                {
                    _shownCategories.Add(captured);
                }
                else
                {
                    _shownCategories.Remove(captured);
                }

                RedrawTheLog();
            };

            filters.AddChild(toggle);
        }

        body.AddChild(filters);
    }

    /// <summary>Which categories the player is currently letting through.</summary>
    private readonly HashSet<LogCategory> _shownCategories = new();

    /// <summary>What a category is called on the switch that filters it.</summary>
    /// <remarks>
    /// <b>Named for the player, not for the enum.</b> <c>Life</c> is the births and the pairings
    /// and reads as nothing at all on a switch; <em>"Born"</em> says what it lets through.
    /// </remarks>
    private static string CategoryName(LogCategory category) => category switch
    {
        LogCategory.Ordinary => "Everyday",
        LogCategory.Death => "Deaths",
        LogCategory.Life => "Born",
        LogCategory.Discovery => "Learned",
        LogCategory.Warning => "Warnings",
        LogCategory.Building => "Building",
        LogCategory.Season => "Seasons",
        _ => category.ToString(),
    };

    /// <summary>What a category reads as in the log.</summary>
    /// <remarks>
    /// <b>Joe's shape:</b> <i>"deaths, important events in colors, general info in white."</i> So
    /// <c>Ordinary</c> is the parchment white everything used to be, and every other colour has
    /// to earn its place against it — <b>a log where everything is coloured is a log where
    /// nothing is.</b> Deaths take the red the food chip already uses and discoveries the gold
    /// the library gift used, so a colour means the same thing in two places.
    /// </remarks>
    private static Color ColourOf(LogCategory category) => UiLook.Log(category);

    /// <summary>Rebuild the whole log — the one thing a filter change has to do.</summary>
    /// <remarks>
    /// <b>⚠️ A filter change cannot be incremental</b>, which is the one place `AppendNewLogLines`'
    /// cursor has to be given up: turning a category back on has to bring back lines that were
    /// never drawn. Resetting the cursor and clearing is the whole of it, and it happens on a
    /// click rather than per frame.
    /// </remarks>
    private void RedrawTheLog()
    {
        _villageLog.Clear();
        _logWash.Cleared();
        _renderedLogEntries = 0;
        AppendNewLogLines();
    }

    /// <summary>Everyone alive, and what they are doing about it.</summary>
    private void BuildRosterPanel()
    {
        // ⛔⛔ HEIGHT 0 — NO SCROLL WRAPPER — BECAUSE AN `ItemList` SCROLLS ITSELF.
        // Passing `ListHeight` here wraps the list in a `ScrollContainer`, and a scroll
        // container lays its content out at the content's MINIMUM height — that is what makes
        // scrolling possible. An `ItemList` reports a minimum of **0** (it scrolls internally),
        // and `SizeFlagsVertical = ExpandFill` buys nothing inside a scroll because there is no
        // spare space to expand into. Measured: `items 4, size 288x0`. **The village was listed
        // correctly and drawn zero pixels tall**, which is what Joe saw as a blank panel.
        // ⚠️ D306's own lesson arriving from the other side: it gave every panel its own scroll
        // because panels used to borrow the column's — and the two panels whose content already
        // scrolled are the two it broke. *A self-scrolling control needs a HEIGHT, not a scroll.*
        VBoxContainer body = InColumn(right: false, 0, RosterTitle);

        // ⭐ CLOSED ON A NEW VILLAGE (A211, Joe: *"Close the roster by default"*): one word on the windows' column away.
        _rosterPanel = _panels[^1];
        _rosterPanel.Visible = false;
        _windows[^1].Wanted = false;

        _roster = MakeTheRoster();
        ShowTheRosterOrder();
        body.AddChild(_roster);
    }

    /// <summary>Whoever — or whatever — you last clicked on.</summary>
    private void BuildInspectorPanel()
    {
        // Below the log on the right-hand edge, which is where Banished puts the panel
        // for the thing you have selected.
        // ⚠️ SIZED TO ITS CONTENT, NOT PINNED TO A HEIGHT — and that was a real bug rather
        // than a preference. Pinned at 330 the panel could not grow, so the rows added to the
        // bottom of it (staffing, the build queue, and then a forester's ground) were drawn
        // OUTSIDE the panel, on top of the map and underneath the control bar — which is added
        // after it and therefore draws over it. Joe: *"clicking 'give ground' seems to bring
        // the bottom menu to the foreground and clicking on the map doesn't paint anything."*
        // The button was never receiving the click at all.
        //
        // A height of zero means "as tall as what is in you", so a control can never end up
        // outside the panel that owns it — and with nothing selected the panel is a title bar
        // rather than 330 pixels of reserved emptiness, which is a down payment on Joe's
        // *"they are HUGE and take up so much real estate"*.
        //
        // ⚠️ A busy selection can still reach the control bar. The z-order rule below stops
        // that being fatal; making panels small, movable and resizable is the real answer and
        // is its own piece of work.
        // ⛔⛔ A FIXED HEIGHT AGAIN, BUT ON THE INSIDE, AND WITH A BAR (D367). Joe: *"I hate how
        // the size of the panels change when information updates"* — this panel was a different
        // height for every thing he clicked. `InColumn` with a height puts a `ScrollContainer` of
        // that height INSIDE the panel's contents: the frame is still zero-height-means-content
        // (D314, so folding still shrinks it), the content is `InspectorHeight` tall whatever is
        // selected, and a description longer than that scrolls with a VISIBLE bar — which is what
        // D350's "a scroll with no visible bar is a cut" forbids, and the probe checks.
        // ⛔ A THING WITH A CARD IS NOT DESCRIBED HERE (D376, D377). Joe: *"such a mess of stacked
        // sentences i dont even know what to read"* and then *"why 2 panels for one structure?"* —
        // the card is the one surface for a building or a person, its controls under its Settings
        // fold. This panel is left for what has no card yet: bare ground, the library, the hall.
        // It hides whenever the selection has a card.
        // ⭐ AND THE BOX IS AS TALL AS ITS TEXT NOW, UP TO THAT HEIGHT (B3, Joe: *"it is very
        // tall"*) — `FitWhatsHere` writes the scroll's minimum every frame; past `InspectorHeight`
        // it still scrolls with its bar. It opens on top, beside its tile, until it is dragged.
        VBoxContainer body = InColumn(right: true, InspectorHeight, "What's here");

        // ScrollActive so a long reason scrolls rather than being cut off. The one panel
        // whose job is explaining a decision must never truncate the explanation.
        //
        // ⚠️ AND IT NEEDS A HEIGHT OF ITS OWN, which is the whole of the bug Joe reported as
        // *"I have selected the cart but none of the windows tell me what is in the cart."*
        // A scrolling RichTextLabel has a minimum height of ZERO — it assumes something else
        // is giving it room. That was true while the panel was pinned to 330 and stopped being
        // true the moment the panel sized itself to its contents, so the label asked for
        // nothing, got nothing, and every description in the game was rendered into a box no
        // pixels tall. **The text was always there. There was nowhere to draw it.**
        //
        // A minimum rather than a fixed size, so the panel still grows for the staffing, queue
        // and ground rows beneath it.
        //
        // ⛔⛔ AND IT GROWS TO ITS CONTENT NOW, BECAUSE A SCROLL WITH NO VISIBLE BAR IS A CUT
        // (D350). The market is a workplace AND a store, so its description was the longest in the
        // game — and its `Holding:` line, the one a store exists to say, sat one line below the
        // 140px fold. Joe: *"the market doesn't tell how many units of each item are within."* It
        // did; the panel hid it and gave no sign. `FitContent` makes the label as tall as its text,
        // so the window (a free-floating one since D306, folding to its title bar since D314) is
        // exactly as tall as what it has to say. The comment two paragraphs up said *"the one
        // panel whose job is explaining a decision must never truncate the explanation"* — this
        // is that sentence kept.
        _inspector = new RichTextLabel
        {
            BbcodeEnabled = false,
            ScrollActive = false,

            // As tall as its text (D350), inside a box that is always `InspectorHeight` (D367):
            // the label never scrolls itself, the box around it does, so the bar is the box's
            // and it shows.
            FitContent = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };

        _inspector.AddThemeFontSizeOverride("normal_font_size", RowSize);
        body.AddChild(_inspector);

        _whatsHerePanel = _docked[^1].Panel;
        _whatsHereScroll = (ScrollContainer)body.GetParent();
    }

        // ⭐ STAFFING WHERE THE BUILDING IS (Joe). It lived on the toolbar and acted on
        // whatever happened to be selected, which D93 recorded as "in a weird place right
        // now" — and it becomes a lever the player reaches for often, so hunting for it
        // reads as the game being unfair.
        //
        // Here it is unmistakably ABOUT the thing named directly above it. It hides when
        // the selection is not a staffable workplace, which is the opposite of the old
        // reasoning ("a button that comes and goes is a button you hunt for") — and the
        // reason it is safe to reverse is that the buttons now sit inside the panel that
        // says what they would act on. A control with no subject is worse than an absent one.
        // ⭐⭐ KEEPING A NAMED VILLAGER ON A TRADE (Joe, 2026-08-22, built 2026-08-28) — the first
        // per-VILLAGER control in the game; every other one acts on a building or on the village.
        //
        // ⛔ A BUTTON PER TRADE RATHER THAN A DROPDOWN. Joe asked for a dropdown and a
        // *"permanent?"* checkbox, which is two controls and two clicks for one decision. Six
        // trades fit on a wrapped row, the current pin reads off which button is pressed, and
        // pressing the pressed one hands them back — **so the checkbox has nothing left to do.**
        //
        // ⚠️ It sits ABOVE staffing deliberately: staffing is about a building you have selected,
        // this is about a person, and the inspector shows one or the other.


    /// <summary>Set, or hand back to the starting number, one good's limit at the selected market (D372, D612).</summary>
    private void SetSelectedMarketLimit(Goods goods, int? limit)
    {
        if (SelectedStore() is not { Kind: StoreKind.Market } market)
        {
            return;
        }

        // A refusal is said too (D612: the limits may not add up past the room) — `Warn` alone says only warnings.
        PlacementVerdict verdict = _loop.World.SetMarketLimit(market, goods, limit);
        if (!verdict.Allowed)
        {
            SayInTheLog(verdict.Reason);
        }

        Warn(verdict);
        RefreshInspector(_loop.World);
    }

    /// <summary>
    /// One row of the inspector: what it is about on its own wrapped line, and the controls
    /// that act on it flowing underneath.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⭐⭐ THIS IS WHY THE PANELS ATE THE MAP (D169, Joe: *"look at the attached screenshot
    /// to see how dumb the width of the windows on the right side of the screen are"*).</b>
    /// Every one of these rows used to be an <see cref="HBoxContainer"/> holding a sentence and
    /// some buttons, and <b>an HBox's minimum width is the sum of its children's</b> while a
    /// column's is its widest child's. So a column could be handed
    /// 27% of the window and Godot would overrule it the instant the player selected a
    /// building. <b>Measured with the probe rather than guessed</b>
    /// (<see cref="ProbeColumnWidths"/>): the idle row wanted <b>733</b> pixels, the ground row
    /// 548 and the build-queue row 459, against a column that is 267 on Joe's window. **Over
    /// half his screen, decided by one sentence.**
    /// </para>
    /// <para>
    /// <b>Two changes, and both are about minimum width rather than about layout.</b> The
    /// caption <em>wraps</em>, so a long sentence grows downwards; and the controls sit in an
    /// <see cref="HFlowContainer"/>, whose minimum width is its <em>widest single child</em>
    /// rather than the sum — so three buttons that will not fit side by side stack instead of
    /// forcing the column open. A wide window still draws them on one line and looks exactly as
    /// it did.
    /// </para>
    /// <para>
    /// <b>D114 reached this answer once already</b>, for the build menu: *"the caption sits
    /// above its group rather than beside it, which is a width decision."* It was right, and it
    /// was applied to one panel.
    /// </para>
    /// </remarks>
    private static (VBoxContainer Row, HFlowContainer Controls) InspectorRow(
        Control parent, Label caption)
    {
        var row = new VBoxContainer { Visible = false };
        row.AddThemeConstantOverride("separation", 4);

        row.AddChild(Wrapped(caption));

        var controls = new HFlowContainer();
        controls.AddThemeConstantOverride("h_separation", 6);
        controls.AddThemeConstantOverride("v_separation", 4);
        row.AddChild(controls);

        parent.AddChild(row);
        return (row, controls);
    }



    /// <summary>Turn one kind of goods on or off for the selected store.</summary>
    private void SetSelectedStocking(Stocking state)
    {
        if (SelectedStore() is not StoreBuilding store)
        {
            return;
        }

        Warn(_loop.World.SetStocking(store, state));
        RefreshInspector(_loop.World);
    }

    private void ToggleSelectedAccepts(Goods goods)
    {
        if (SelectedStore() is not StoreBuilding store)
        {
            return;
        }

        Warn(_loop.World.SetStoreAccepts(store, goods, !store.Accepts(goods)));
        RefreshInspector(_loop.World);
    }

    /// <summary>Silence, or restore, the idle ring on the selected workplace.</summary>
    private void ToggleSelectedIdleMarker()
    {
        if (SelectedWorkplace() is not { IsSite: false } workplace)
        {
            return;
        }

        _map.ToggleIdleMarker(workplace.Id);
        RefreshInspector(_loop.World);
    }

    /// <summary>Silence, or restore, the full-store ring on the selected store.</summary>
    private void ToggleSelectedFullMarker()
    {
        if (SelectedStore() is not StoreBuilding store)
        {
            return;
        }

        _map.ToggleFullMarker(store.Id);
        RefreshInspector(_loop.World);
    }

    /// <summary>The store on the selected tile, if the selection is one.</summary>
    private StoreBuilding? SelectedStore()
    {
        if (_selectedTile is not GridPos tile)
        {
            return null;
        }

        return _loop.World.StoreAt(tile);
    }

    /// <summary>Hand the ground brush to whichever building is selected (D86).</summary>
    private void PaintGroundForSelection(int direction)
    {
        if (SelectedWorkplace() is { IsSite: false } workplace)
        {
            _map.BeginPaintingGround(workplace.Id, direction);
        }
    }

    /// <summary>Switch a forester's hut between taking trees down and putting them back.</summary>
    /// <summary>Set what the selected smithy forges, from its card's dropdown (D446, `tools-and-the-smith.md §9.3`).</summary>
    private void SetSelectedForgeGood(int index)
    {
        if (SelectedWorkplace() is not { IsSite: false, Kind: JobKind.Smith } smithy
            || _selectedCard?.Controls.ForgeGoods is not { } goods
            || index < 0 || index >= goods.Count)
        {
            return;
        }

        Warn(_loop.World.SetForgeGood(smithy, goods[index]));
        RefreshInspector(_loop.World);
    }

    /// <summary>Set which coat the selected tailor's shop sews, from its card's dropdown (D1057, `warm-clothing.md §12.2`).</summary>
    private void SetSelectedSewsCoat(int index)
    {
        if (SelectedWorkplace() is not { IsSite: false } shop
            || _selectedCard?.Controls.SewsGoods is not { } goods
            || index < 0 || index >= goods.Count)
        {
            return;
        }

        Warn(_loop.World.SetSewsCoat(shop, goods[index]));
        RefreshInspector(_loop.World);
    }

    /// <summary>Set which drink the selected brewery brews, from its card's dropdown (7C, `orchards-bees.md §5.5`) — the coat's twin.</summary>
    private void SetSelectedBrews(int index)
    {
        if (SelectedWorkplace() is not { IsSite: false } brewery
            || _selectedCard?.Controls.BrewsGoods is not { } goods
            || index < 0 || index >= goods.Count)
        {
            return;
        }

        Warn(_loop.World.SetBrews(brewery, goods[index]));
        RefreshInspector(_loop.World);
    }

    /// <summary>Set what the selected smokehouse smokes, from its card's dropdown (7G, `kitchen.md §5.3`) — the brewery's twin.</summary>
    private void SetSelectedSmokes(int index)
    {
        if (SelectedWorkplace() is not { IsSite: false } smokehouse
            || _selectedCard?.Controls.SmokesGoods is not { } goods
            || index < 0 || index >= goods.Count)
        {
            return;
        }

        Warn(_loop.World.SetSmokes(smokehouse, goods[index]));
        RefreshInspector(_loop.World);
    }

    /// <summary>Set what the selected workshop makes, from its card's dropdown (D678, `workshop-and-the-carpenter.md §4.3`) — the forge's twin.</summary>
    private void SetSelectedMakeGood(int index)
    {
        if (SelectedWorkplace() is not { IsSite: false, Kind: JobKind.Carpenter } workshop
            || _selectedCard?.Controls.MakeGoods is not { } goods
            || index < 0 || index >= goods.Count)
        {
            return;
        }

        Warn(_loop.World.SetMakeGood(workshop, goods[index]));
        RefreshInspector(_loop.World);
    }

    /// <summary>Set what the selected farm sows from its next spring, from its card's dropdown (W7, `barley.md §4`) — the workshop's twin.</summary>
    private void SetSelectedGrows(int index)
    {
        if (SelectedWorkplace() is not { IsSite: false, Kind: JobKind.Farmer } farm
            || _selectedCard?.Controls.GrowsCrops is not { } crops
            || index < 0 || index >= crops.Count)
        {
            return;
        }

        Warn(_loop.World.SetGrows(farm, crops[index]));
        RefreshInspector(_loop.World);
    }

    private void ToggleSelectedMode()
    {
        if (SelectedWorkplace() is not { IsSite: false } workplace)
        {
            return;
        }

        workplace.Mode = workplace.Mode == WorkMode.FellAndPlant
            ? WorkMode.PlantOnly
            : WorkMode.FellAndPlant;
        RefreshInspector(_loop.World);
    }

    /// <summary>Move the selected construction site one place along the queue.</summary>
    private void MoveSelectedInQueue(int places)
    {
        Workplace? site = SelectedWorkplace();
        if (site?.Construction is not null)
        {
            _loop.World.MoveInBuildQueue(site, places);
            _buildQueueAsked++;
            RefreshInspector(_loop.World);
        }
    }

    /// <summary>
    /// The two standing instructions the player gives the village: who works, and how much.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ A panel rather than two slide-ups off the toolbar</b> (Joe: *"the professions and
    /// stock limits slide-up menus suck for UX"*). The old shape had them unfold the control
    /// bar <em>upward over the map</em>, which is the worst possible place for them: these are
    /// the two controls whose whole purpose is watching what changes when you move them, and
    /// they covered the thing that changes.
    /// </para>
    /// <para>
    /// <b>Both, together, because they are one question asked twice.</b> A profession says how
    /// many hands on this work; a stock limit says until when. D62 and D106 both call them
    /// halves of one control, and putting them in one panel is that finally being true on
    /// screen rather than only in the decisions log.
    /// </para>
    /// <para>
    /// <b>Collapsible and left open by default</b> — they are standing orders, not a dialog you
    /// dismiss. ⚠️ The limits carry no readout of their own since D422 (Joe) — the top bar's ⚠ says
    /// when one is met.
    /// </para>
    /// </remarks>
    private void BuildProfessionsPanel()
    {
        // ⭐ OPEN AT THE FOUNDING (Joe, 2026-10-04, B1: *"the Professions panel starts open"*).
        // It started rolled up for a long time — standing orders are set and then watched, so the
        // resting state was a strip of title — but the first thing a new village asks of the
        // player is who works, and a folded title hid the answer behind a click nobody knew to
        // make. The fold is still one click away for a player who wants the valley back.
        // ⛔⛔ A FLOATING WINDOW, NOT A COLUMN PANEL, AND THE TABLE WAS WHY. A side column clamps
        // to 240–400 logical px, and a `GridContainer`'s minimum width is the SUM of its column
        // minimums — so a table with a notes column in it re-opened the exact bug recorded at
        // `BuildInspectorPanel` (an idle row wanting 733px against a 267px column). ⭐ The notes
        // column is gone (D367) and the table is glyph + name + stepper, so the window is the
        // ordinary width now — Joe: *"professions is too wide."*
        VBoxContainer body = Floating(
            Edge, Edge, DefaultPanelWidth, 0f, Corner.TopLeft, "Professions", startOpen: true);
        _professionsBody = body;

        // ⚠️ Taken off the end of `_panels` the way `BuildSettingsPanel` does, because
        // `Dress` owns the registration and handing the panel back would be a second way to
        // do it. It starts HIDDEN but OPEN, which are two different things and both matter:
        // standing orders are set and then watched, so the resting state of the screen is
        // the valley — but a player who presses the button wants the table, not a title bar
        // they then have to unfold.
        // Registered so "Reset window positions" reaches it too — Joe asked for *all* panels,
        // and a window the reset cannot find is a window that can still be lost.
        _docked.Add((_panels[^1], false));
        _professionsPanel = _panels[^1];
        // ⭐ ON SCREEN (Joe, 2026-09-07), AND OPEN SINCE B1 (2026-10-04). Hidden meant a player had
        // to know it existed and go to Settings to find it.
        // *A panel you cannot see and a panel you have not opened are different states.*
        _professionsPanel.Visible = true;

        // ⭐ What the village HAS, before what it is doing with it. The old panel opened with a
        // "Laborer" row among the trades, which read as an eighth profession rather than as the
        // pool the other seven are drawn from.
        // ⚠️ Clipped, not wrapped: the one line whose numbers grow with the village, and a
        // wrapped line is a taller panel every time it does (D367).
        // ⭐ Two counts side by side, the laborers' sentence their tooltip (Joe's play note 3, D816): the caption under them
        // was a line read once and then only in the way.
        var counts = new HBoxContainer();
        counts.AddThemeConstantOverride("separation", 18);
        _ableAdultsReadout = Body(string.Empty);
        _ableAdultsReadout.MouseFilter = MouseFilterEnum.Stop;
        _laborerReadout = Body(string.Empty);
        _laborerReadout.TooltipText = LaborersAre;
        _laborerReadout.MouseFilter = MouseFilterEnum.Stop;
        counts.AddChild(_ableAdultsReadout);
        counts.AddChild(_laborerReadout);
        body.AddChild(counts);

        // ⭐ A CEILING AND A SCROLL BAR (Joe, 2026-11-22, playing W3: "The professions tab needs a height limit and a scroll
        // bar") — the brewer and the tavern keeper took the table past the bottom of his screen. As tall as its rows up to
        // `ProfessionsHeight`, then it scrolls: the build queue's shape (D730). Re-measured where a row appears
        // (`ShowTheKnownTrades`), never per frame.
        _professionsScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            // ⛔ RESERVE, NOT AUTO (W4, D908): the bar appearing took 6px of width the panel did not have, and the probe's
            // `panels:` line went red twelve years in — the groundskeeper's row was the one that took the table past the
            // ceiling. Reserved, the table is as wide with the bar as without it; the columns gave the 6px back (below).
            VerticalScrollMode = ScrollContainer.ScrollMode.Reserve,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        _professionsTable = BuildProfessionsTable();
        _professionsScroll.AddChild(_professionsTable);
        body.AddChild(_professionsScroll);
        FitTheProfessionsScroll();
    }

    /// <summary>The most the professions table stands before it scrolls — about twelve rows, logical px.</summary>
    private const float ProfessionsHeight = 360f;

    private ScrollContainer? _professionsScroll;
    private GridContainer? _professionsTable;

    /// <summary>The scroll as tall as the table's shown rows, up to <see cref="ProfessionsHeight"/>.</summary>
    private void FitTheProfessionsScroll()
    {
        if (_professionsScroll is null || _professionsTable is null || TheOakHoldsThePeopleHeight()) // the oak: the two windows' one height (A590)
        {
            return;
        }

        float tall = _professionsTable.GetCombinedMinimumSize().Y;
        _professionsScroll.CustomMinimumSize = new Vector2(0, Math.Min(tall, ProfessionsHeight));
    }

    /// <summary>
    /// The stock limits, in <b>their own window</b> (Joe, 2026-09-05).
    /// </summary>
    /// <remarks>
    /// <para>
    /// *"Separate the resource limits into its own panel."* ⭐ **They were only ever together
    /// because both were lists of numbers**, which is a reason to put two things in one panel and
    /// not a good one: professions are about **who does what**, limits are about **when to stop**,
    /// and stacking nine goods under eight trades made a window tall enough to cover the valley.
    /// </para>
    /// <para>
    /// ⚠️ Its own corner, so opening both does not bury one behind the other — and both are
    /// draggable now anyway.
    /// </para>
    /// </remarks>
    private void BuildStockLimitsPanel()
    {
        VBoxContainer body = Floating(
            Edge + DefaultPanelWidth + 16f, Edge, StockLimitsWidth, 0f, Corner.TopLeft, StoresTitle, startOpen: true, fitsItself: true);

        _docked.Add((_panels[^1], false));
        _stockLimitsPanel = _panels[^1];
        _stockLimitsPanel.Visible = false;
        _windows[^1].Wanted = false;

        // ⛔ ONE LINE, NOT WRAPPED (D1260): a wrapped label is as tall as its width allows, and a window never yet shown has
        // no width — the caption measured 728 tall, a letter a line, and the scroll below it was fitted to the 80 left.
        Label caption = Caption("How much to keep before the work stops.");
        caption.AutowrapMode = TextServer.AutowrapMode.Off;
        body.AddChild(caption);

        // ⭐ A SCROLL, AS TALL AS THE SCREEN LETS IT BE (D1260, Joe, playing Ravenscar: *"the stores list is too tall for
        // the window - needs a scroll bar and/or a redesign"*). Phase 7's goods took the list past Cut stone and off the
        // bottom of a 1,070-high screen. As tall as its rows up to the room the screen gives it, then it scrolls — the
        // professions' shape (Joe's ceiling, 2026-11-22), with the ceiling the screen's rather than a number.
        // ⛔ Reserve, not Auto: the bar appearing would take its width from a panel that has none to give (W4, D908).
        _stockLimitsBody = body;
        _stockLimitsScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Reserve,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        _stockLimitsTable = BuildStockLimitTable();
        _stockLimitsScroll.AddChild(_stockLimitsTable);
        body.AddChild(_stockLimitsScroll);
        Resized += FitTheStoresScroll;
        Resized += FitEveryWindow; // D1262

        // And as it is opened: the tool bar has its height by then, which it may not have had at the first fit.
        _stockLimitsPanel.VisibilityChanged += FitTheStoresScroll;
    }

    private VBoxContainer? _stockLimitsBody;
    private ScrollContainer? _stockLimitsScroll;
    private GridContainer? _stockLimitsTable;

    /// <summary>
    /// ⭐ The Stores list as tall as its shown rows, up to the room the screen gives it (D1260): the screen above the tool
    /// bar, less the window's own title and caption, in the panel's units at the dial's scale — Lore's room
    /// (<see cref="FitTheTree"/>), so the window drawn at the top of the screen ends above the bar.
    /// </summary>
    /// <remarks>
    /// ⛔ Not per frame (CLAUDE.md): called where one of its three inputs changes — the window resized
    /// (<c>Resized</c>), the dial turned (<see cref="SetUiScale"/>), a row shown or hidden (<see cref="ShowTheKnownGoods"/>).
    /// <paramref name="screen"/> is the probe's: the smallest screen the game lays out on, whatever window it has.
    /// </remarks>
    private void FitTheStoresScroll(Vector2? screen)
    {
        if (_stockLimitsScroll is null || _stockLimitsTable is null || _stockLimitsBody is null)
        {
            return;
        }

        Vector2 on = screen ?? Size;
        float bar = _toolBarPanel is null ? 0f : _toolBarPanel.Size.Y * _uiScale;

        // The window less the scroll: its title, the caption, the skin's margins. Measured with the scroll at nothing, so
        // what it held last time is not counted twice; a rolled-up window still counts the body it would show.
        _stockLimitsScroll.CustomMinimumSize = Vector2.Zero;
        float chrome = _stockLimitsPanel.GetCombinedMinimumSize().Y - _stockLimitsScroll.GetCombinedMinimumSize().Y;
        if (!_stockLimitsBody.Visible)
        {
            chrome += _stockLimitsBody.GetCombinedMinimumSize().Y - _stockLimitsScroll.GetCombinedMinimumSize().Y + 4f;
        }

        float room = Mathf.Max(80f, ((on.Y - bar - (2f * Edge)) / _uiScale) - chrome);
        float tall = Math.Min(_stockLimitsTable.GetCombinedMinimumSize().Y, room);
        _stockLimitsScroll.CustomMinimumSize = new Vector2(0f, OakListHeight("stores") ?? tall); // the oak's dragged height first (A596)
    }

    private void FitTheStoresScroll() => FitTheStoresScroll(null);

    /// <summary>
    /// ⭐ The professions table — <b>type, what you asked for against what there is room for, and
    /// what the village makes of it</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe's mockup, built. The three-line-per-trade stack it replaces existed only because there
    /// was no table: a name padded to 84px, a stepper, then a wrapped sentence indented under it.
    /// Columns say the same things and line up while doing it.
    /// </para>
    /// <para>
    /// ⛔ <b>There is no notes column any more (D367).</b> It wrapped rather than widened, which
    /// kept the width honest and let the HEIGHT move with every clause the sim produced — Joe:
    /// *"I hate how the size of the panels change when information updates."* The sentence is the
    /// trade name's tooltip now, with a ⚠ on the name while a warning stands.
    /// </para>
    /// </remarks>
    private GridContainer BuildProfessionsTable()
    {
        var table = new GridContainer { Columns = 3 };

        // 3, not 6, since the scroll bar's room is reserved (W4, D908): the two gaps gave it the 6px, so the panel keeps its width.
        table.AddThemeConstantOverride("h_separation", 3);
        table.AddThemeConstantOverride("v_separation", 1);

        table.AddChild(new Control());
        AddTheProfessionHeads(table); // ⭐ each a click away from being the sort (Joe's play note 6, D896)

        foreach (JobKind kind in JobLimits.Kinds)
        {
            AddProfessionRow(table, kind);
        }

        ShowTheKnownTrades();
        return table;
    }

    /// <summary>
    /// ⭐ A trade the village has not learned has no row (D460, Joe: *"The professions that are
    /// 'unlocked' shouldn't show in the professions menu until they are unlocked — don't want to
    /// spoil the surprise."*) — and every other trade has one from Day 1, before its building is placed (hud.md §9.2, D887,
    /// Joe: *"a trade appears as soon as its building is available"*).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Asked of the bar's own question, never of a list of trades.</b> A row shows when its
    /// building is <see cref="EarnedYet"/> — the latched flags the build bar reads, set from the sim's
    /// one gate (<c>SimWorld.IsUnlocked</c>) — so the bar, the tree and this panel cannot disagree,
    /// and a modded gated building hides its trade with no line here. ⛔ <b>Not per frame</b>
    /// (CLAUDE.md): called when the table is built and from <see cref="RefreshTheStrip"/>, which is
    /// where every one of those flags lands when it flips. The gates are monotonic, so a row appears
    /// once and stays. <c>GridContainer</c> lays out only visible children, so a row hidden whole is
    /// gone from the table rather than a gap in it.
    /// </remarks>
    private void ShowTheKnownTrades()
    {
        // The strip is refreshed while the bar is being built, before this panel exists.
        if (_professionRows.Count == 0)
        {
            return;
        }

        bool newlyKnown = false;
        for (int i = 0; i < _professionRows.Count; i++)
        {
            (JobKind kind, Control[] cells) = _professionRows[i];
            bool known = TradeKnown(kind);
            newlyKnown |= known != cells[0].Visible;
            foreach (Control cell in cells)
            {
                cell.Visible = known;
            }
        }

        // A row shown or hidden changes the table's height: the scroll follows it (Joe's ceiling, 2026-11-22).
        FitTheProfessionsScroll();

        // ⭐ And a trade that appears takes its place in the order clicked (D896) — only then, never as a number moves.
        if (newlyKnown)
        {
            PutTheProfessionsInOrder();
        }
    }

    /// <summary>Whether a trade is offered anywhere — the panel's row, the villager card's dropdown (D460, D502).</summary>
    private bool TradeKnown(JobKind kind) => EarnedYet(_loop.World.JobsCatalog.WorksAt(kind));

    /// <summary>
    /// Whether a good is offered in a store's rows, the stock limits and the bar's <i>more ▾</i> (D502,
    /// Joe: <i>"iron tools are unlocked later, and shouldn't be storable … yet"</i>) — the sim's one rule,
    /// <c>SimWorld.KnowsOf</c>, given the smithy flag the bar latched.
    /// </summary>
    /// <remarks>
    /// ⛔ Cached where the flags flip (<see cref="ShowTheKnownGoods"/>), never asked per frame of the sim;
    /// a good outside the cache (the cache not yet built) is known.
    /// </remarks>
    private bool GoodKnown(Goods goods) => (int)goods >= _goodKnown.Length || _goodKnown[(int)goods];

    private bool[] _goodKnown = System.Array.Empty<bool>();

    /// <summary>
    /// ⭐ Bumped whenever what is known changes — the cheapest honest answer to <i>"has it changed since I
    /// last filled this?"</i> (CLAUDE.md), read by each villager card's dropdown.
    /// </summary>
    private int _knownGeneration;

    private bool[] _tradeKnown = System.Array.Empty<bool>();

    /// <summary>Every good row in the stock limits and the bar's <i>more ▾</i>, hidden whole while unknown.</summary>
    private readonly List<(Goods Goods, Control[] Cells)> _goodRows = new();

    /// <summary>The goods' groups' headings on the Stores list and under more ▾ (D1272): the heading's cells and each good's first cell under it.</summary>
    private readonly List<(Control[] Head, List<Control> Firsts)> _goodHeads = new();

    /// <summary>
    /// Recompute what is known from the bar's flags and hide or show the rows that ask (D502). Called from
    /// <see cref="RefreshTheStrip"/>, where every flag lands when it flips — the gates are monotonic.
    /// </summary>
    private void ShowTheKnownGoods()
    {
        SimWorld world = _loop.World;
        var goods = new bool[world.GoodsCatalog.Count];
        for (int g = 0; g < goods.Length; g++)
        {
            // The bar's latched flags (the smithy, the mill, the bakery), so its lists cannot disagree with it.
            // ⛔ A tree crop's fruit waits on the orchard's flag, not barley's (7C): read off `_barleyKnown`, apples and cider were offered
            // from the forager's first find, years before the second (the probe's `spoilers:` line caught it).
            // ⛔ And rye waits on its own flag (7D): read off `_barleyKnown`, it was offered from barley's find, before any dry year.
            // ⭐ A wild kind by the day's latch (7E), so the lists, the cart and the bar cannot disagree within a day.
            if (world.GoodsCatalog[(Goods)g].WildGround != WildGround.None || world.IsAFarmyardGood((Goods)g))
            {
                goods[g] = _wildHad.Contains((Goods)g);
                continue;
            }

            goods[g] = world.KnowsOf((Goods)g, kind => EarnedYet(kind),
                crop => world.Crops[crop]?.IsTree == true ? EarnedYet(BuildingKind.Orchard)
                    : world.CropWaitsOnADryYear(crop) ? _ryeKnown
                    : _barleyKnown || world.WhyCannotGrow(crop) is null,
                () => _gardenKnown);
        }

        var trades = new bool[JobLimits.Kinds.Count];
        for (int t = 0; t < trades.Length; t++)
        {
            trades[t] = TradeKnown(JobLimits.Kinds[t]);
        }

        if (!goods.AsSpan().SequenceEqual(_goodKnown) || !trades.AsSpan().SequenceEqual(_tradeKnown))
        {
            _goodKnown = goods;
            _tradeKnown = trades;
            _knownGeneration++;
        }

        bool flipped = false;
        foreach ((Goods good, Control[] cells) in _goodRows)
        {
            bool known = GoodKnown(good);
            flipped |= cells[0].Visible != known;
            foreach (Control cell in cells)
            {
                cell.Visible = known;
            }
        }

        // ⭐ A group's heading (D1272) while any good under it shows — on the Stores list and under more ▾.
        foreach ((Control[] head, List<Control> firsts) in _goodHeads)
        {
            bool any = firsts.Exists(f => f.Visible);
            foreach (Control cell in head)
            {
                cell.Visible = any;
            }
        }

        // A row shown or hidden changes the Stores list's height: its scroll follows it — only then (D1260).
        if (flipped)
        {
            FitTheStoresScroll();
        }
    }

    /// <summary>Three cells for one trade.</summary>
    private void AddProfessionRow(GridContainer table, JobKind kind)
    {
        Control glyph = UiIcons.Or("trades", _loop.World.JobsCatalog.NameOf(kind), () => new TradeGlyph(kind));
        table.AddChild(glyph);

        // ⚠️ A Label ignores the mouse unless told otherwise, and a tooltip needs the mouse.
        //
        // ⛔ AND A FIXED WIDTH, OR THE ⚠ WIDENS THE COLUMN (D374, Joe: *"the alert symbol changes
        // the width of the panel"*). `Amount()`'s trio — the overrun behaviour is the bound
        // (D367): a Label with trimming set stops counting its text toward its minimum.
        Label name = Body(ProfessionName(_loop.World, kind));
        name.MouseFilter = MouseFilterEnum.Pass;
        name.ClipText = true;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        name.CustomMinimumSize = new Vector2(ProfessionNameWidth, 0f);
        table.AddChild(name);

        // ---- assigned / max ----
        var stepper = new HBoxContainer();
        stepper.AddThemeConstantOverride("separation", 4);

        // ⚠️ SEEDED AT ZERO AND MEANT (D136) — FOR A VILLAGE NOBODY HAS STAFFED YET. Every profession carries an
        // explicit number from the first frame; a laborer is not an unemployed villager, so an unstaffed founding is four
        // people doing the work that is on the map.
        // ⛔ BUT SEEDED FROM THE WORLD (D745): a loaded save already holds the player's numbers, and every load reloads
        // the scene and builds this row again — seeded at a flat 0, the last line below wrote 0 over every one of them
        // (Joe: *"reloading a save sets all professions to 0"*; his Hollowmere's 51 people idle at Year 66). A number the
        // world already has is pushed back unchanged, which `SetJobLimit` treats as nothing happening.
        int asked = _loop.World.JobLimits.For(kind) ?? 0;

        Label amount = Body($"{asked}");
        UiLook.Figures(amount);
        amount.CustomMinimumSize = new Vector2(18, 0);
        amount.HorizontalAlignment = HorizontalAlignment.Right;

        var fewer = new Button { Text = "−", Flat = true };
        var more = new Button { Text = "+", Flat = true };
        UiLook.Square(fewer); // the oak's dark squares (alternate-ui.md §2 row 6, A577)
        UiLook.Square(more);

        Label seats = Muted(string.Empty);
        seats.CustomMinimumSize = new Vector2(26, 0);

        void Apply()
        {
            amount.Text = $"{asked}";
            Warn(_loop.World.SetJobLimit(kind, asked));
        }

        fewer.Pressed += () =>
        {
            asked = System.Math.Max(0, asked - 1);
            Apply();
        };

        more.Pressed += () =>
        {
            int spoken = 0;
            foreach (JobKind trade in System.Enum.GetValues<JobKind>())
            {
                spoken += _loop.World.JobLimits.For(trade) ?? 0;
            }

            int hands = _loop.World.AbleAdults;
            if (spoken >= hands)
            {
                Warn(PlacementVerdict.Yes(
                    $"There are only {hands} able "
                    + $"{(hands == 1 ? "adult" : "adults")} in {_loop.World.Name}, and all of "
                    + $"{(hands == 1 ? "them is" : "them are")} already spoken for. Take somebody "
                    + "off another kind of work first."));
                return;
            }

            asked++;
            Apply();
        };

        stepper.AddChild(fewer);
        stepper.AddChild(amount);
        stepper.AddChild(more);
        stepper.AddChild(seats);
        table.AddChild(stepper);

        _professionReadouts.Add((kind, seats, name));
        _professionRows.Add((kind, new Control[] { glyph, name, stepper }));
        Apply();
    }

    /// <summary>
    /// The stock limits table — <b>resource, limit, clear</b> (Joe, D422: only the limits and their buttons).
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>Bounded by the ENUM where the overview's goods table is bounded by the CATALOGUE</b>,
    /// so a mod-added good gets an overview row and no limit row. That mismatch predates this
    /// redesign and is not its to fix, but it is written here rather than left to be rediscovered:
    /// <c>EveryGoodTheGameHasCanBeLimited</c> currently pins the enum bound.
    /// </remarks>
    private GridContainer BuildStockLimitTable()
    {
        var table = new GridContainer { Columns = 4 };
        table.AddThemeConstantOverride("h_separation", 6);
        table.AddThemeConstantOverride("v_separation", 1);

        // ⭐ The food limits' ⚠ (D409) in the head row's last cell since the groups (D1272): it adds up every food, and no one
        // group's heading is all the food any more.
        _foodCeiling = Muted(string.Empty);
        table.AddChild(new Control());
        table.AddChild(Muted("Good")); // one heading style, sentence case, and one word for a good (the screens review, finding 16, D1290)
        table.AddChild(Muted("Limit"));
        table.AddChild(_foodCeiling);

        // ⭐ IN THE GOODS' GROUPS (D1272, Joe's Ravenscar: *"the same category grouping"* on every list), the data file's, so a modded
        // good lands under a heading with no line here. *(Until D1272 by the good's category, D409: FOOD, MATERIALS, FUEL & GOODS.)*
        SimWorld world = _loop.World;
        foreach ((string group, IReadOnlyList<Goods> members) in GoodsInGroups(world))
        {
            // ⚠️ THE HEADING IN A PLAIN CONTROL, WHICH TAKES NO SIZE FROM ITS CHILD. In the name
            // column as a label it set that column's width — "FUEL & GOODS" is wider than any
            // good's name — and the panel widened past its 360 (the probe's ⛔, 379 then 385). The
            // row's LIMIT and clear cells are empty, so the heading simply draws across them.
            var heading = new Control { CustomMinimumSize = new Vector2(0f, 18f), MouseFilter = MouseFilterEnum.Ignore };
            heading.AddChild(Muted(group.ToUpperInvariant()));
            Control[] head = { new Control(), heading, new Control(), new Control() };
            foreach (Control cell in head)
            {
                table.AddChild(cell);
            }

            var firsts = new List<Control>();
            foreach (Goods goods in members)
            {
                // ⭐ 7E (`wild-split.md §5.4`): a good held against another's row has no row of its own — venison is the meat row's.
                if (StockLimits.Kinds.Contains(goods) && world.GoodsCatalog[goods].CountedAs is null)
                {
                    firsts.Add(AddStockLimitRow(table, goods));
                }
            }

            _goodHeads.Add((head, firsts));
        }

        return table;
    }

    // Six hand-worked panel sizes used to live here and just above — a width and a height for
    // the status panel, the log, the roster, the inspector and this one. Every last one was
    // dead: since the columns arrived nothing reads a panel's position or size but the column
    // it is in. Deleted rather than left, on D98's rule that a number nothing reads is a lie
    // waiting to be found — and these were the exact numbers whose hand-tuning D113 replaced.

    // ---------------------------------------------------------------
    //  The furniture the panels are made of
    // ---------------------------------------------------------------

    /// <summary>Which corner a floating panel is pinned to.</summary>
    private enum Corner { TopLeft, TopRight, BottomLeft, BottomRight }

    /// <summary>Every floating panel, with the corner it hangs off, so scaling holds that corner.</summary>
    private readonly List<(PanelContainer Panel, bool Right, bool Bottom, bool Spans)> _floaters = new();

    /// <summary>Scale every floating panel about the corner it hangs off.</summary>
    /// <remarks>
    /// ⚠️ <b>The pivot is the anchored corner</b>, the same rule the columns follow: scaling about
    /// the origin would walk a bottom-anchored bar up off its edge and a right-anchored panel in
    /// from the window. Set every frame rather than once, because the pivot depends on the panel's
    /// own size and that changes with its contents.
    /// </remarks>
    private void FitFloaters()
    {
        FitTheStrip();
        for (int i = 0; i < _floaters.Count; i++)
        {
            (PanelContainer panel, bool right, bool bottom, bool spans) = _floaters[i];

            // ⛔⛔ A BAR THAT SPANS THE WINDOW HAS TO BE WIDENED BEFORE IT IS SCALED, OR SHRINKING
            // THE UI MAKES IT TALLER. The control bar is an `HFlowContainer`: it wraps to fit its
            // width, so scaling it to four fifths leaves it four fifths as WIDE, which wraps more
            // rows and eats more of the valley than it saved. **The opposite of what was asked
            // for**, and it would have looked like the dial was backwards.
            //
            // ⭐ So its unscaled width is set to `window / scale`, and scaling brings it back to
            // exactly the window. The bar keeps its full width and only its CONTENTS get smaller,
            // which is the thing Joe was actually asking to shrink.
            if (spans)
            {
                float wanted = (Size.X - (Edge * 2f)) / Mathf.Max(0.01f, _uiScale);
                panel.OffsetLeft = Edge;
                panel.OffsetRight = Edge + wanted - Size.X;

            }

            panel.PivotOffset = new Vector2(
                right && !spans ? panel.Size.X : 0f,
                bottom ? panel.Size.Y : 0f);

            panel.Scale = new Vector2(_uiScale, _uiScale);
        }
    }

    /// <summary>
    /// What still has to happen every frame now the columns are gone.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>THE COLUMNS WENT (2026-09-06) AND TOOK MOST OF THIS WITH THEM.</b> It used to size
    /// two <c>ScrollContainer</c>s against the window, reserve room above the control bar, and
    /// scale them — all of it there to lay panels out automatically. <b>Panels are windows the
    /// player arranges now</b>, so the only thing left is the scaling, which
    /// <see cref="FitFloaters"/> does for every panel at once.
    /// </remarks>
    private void FitColumns()
    {
        FitFloaters();

        // ⭐ ONCE, AND NOT ON THE FIRST FRAME. A panel has no settled height until Godot has run
        // a layout pass or two over it, and arranging against a stale height stacks the windows
        // ON TOP of one another — measured: three right-hand panels landing at y=14, 61 and 260
        // when 14, 194 and 400 were wanted. **The probe waits twenty frames for the same reason.**
        //
        // ⚠️ And then NEVER AGAIN automatically. Re-running it is precisely what Joe objected to:
        // *"adding or removing windows from the settings panel resets the position of all four
        // right-side-default panels — it shouldn't do that."*
        if (!_arranged && Size.X > 0f && ++_settling > 8)
        {
            ArrangeDefaults();
            ThePlacedAreTheDragged();
            _arranged = true;
        }

        // ⭐ Then every window the player dragged goes back where they left it (D504), as each is
        // first shown with a size — before the clamp, so a place off a smaller screen comes back on.
        if (_arranged)
        {
            PlaceWhatThePlayerPlaced();
            KeepWindowsOnScreen();
            FitTheTreeWhenAsked();
        }

        PlaceTheToolBar();
    }


    /// <summary>
    /// How much of its natural size a side column is drawn at — <b>four fifths</b> (Joe, 2026-08-30).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ *"Make all of the UI info panels 20% smaller (height and width), to give more UI space
    /// back to the user."*</b> Applied as one scale on the two columns rather than as twenty edits
    /// to font sizes and paddings — which is what "20% smaller" actually means, keeps every panel
    /// in proportion with every other, and is one number to change if he wants it back.
    /// </para>
    /// <para>
    /// ⚠️ <b>THE LAYOUT IS DONE IN UNSCALED UNITS AND THEN SCALED, WHICH IS WHY <see
    /// cref="FitColumns"/> DIVIDES.</b> A column is laid out to a logical width and height and
    /// drawn at 0.8 of it, so the space it is allowed to occupy on screen has to be converted
    /// back into logical units before it is handed to the container — otherwise the panels would
    /// shrink AND stop using the room they were given, which is a fifth of the screen wasted
    /// rather than returned.
    /// </para>
    /// <para>
    /// ⛔ <b>The pivot is the column's own outer edge</b>, so a scaled panel hugs the side of the
    /// window it is anchored to. Scaling about the default top-left would leave the right-hand
    /// column floating twenty per cent of a column away from the edge — a gap that reads as a
    /// layout bug rather than as more room.
    /// </para>
    /// </remarks>
    /// <summary>
    /// How big the furniture is drawn, against the window — <b>one dial for every panel</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, 2026-09-05:</b> *"These all need to be smaller. Including the build bar. Smaller
    /// please. Give me more room to see the game map."*
    /// </para>
    /// <para>
    /// ⛔⛔ <b>IT USED TO REACH THE COLUMNS AND NOTHING ELSE, WHICH IS WHY THE PROFESSIONS WINDOW
    /// DWARFED EVERYTHING.</b> `FitColumns` scaled the two side columns and floating panels were
    /// never in that list — so the new table and the control bar were drawn at **full size beside
    /// panels drawn at four fifths**, and looked 25% too big because they were.
    /// </para>
    /// <para>
    /// ⭐ <b>A setting rather than a constant</b> (his call): one number he can turn until the map
    /// has the room he wants, instead of four hand-tuned font sizes that drift apart. Clamped so
    /// it cannot be driven to something unreadable or off-screen.
    /// </para>
    /// <para>
    /// ⭐ <b>The default is 75%</b> (Joe, 2026-09-06, having played the build bar at 80%). It is
    /// the <em>opening</em> value only — the player's turn of the dial wins. *A default is what the
    /// map looks like before anybody has opened Settings, which is the only view most players will
    /// ever judge it on.* ⭐ <b>That 75 % reads 100 % since A213</b> (Joe: <i>"what I use as 75% should
    /// be 100% size going forward"</i>): the dial runs 75–150 and its 100 draws at 0.75 (<see cref="DrawnScale"/>),
    /// so no drawn size moved.
    /// </para>
    /// </remarks>
    // ⭐ The dial's numbers live in `PlayerSettings` (D504) — one source for the dial and the file.
    private float _uiScale = DrawnScale(PlayerSettings.DefaultUiScalePercent);

    /// <summary>
    /// ⭐ What the dial's percent draws at (<c>hud.md §11</c>, A213): <c>percent / 100 × 0.75</c> —
    /// <see cref="PlayerSettings.DrawnPercentAtTheDialsHundred"/>, the one constant — so 100 % is what 75 % was.
    /// </summary>
    internal static float DrawnScale(int percent) => percent / 100f * (PlayerSettings.DrawnPercentAtTheDialsHundred / 100f);

    /// <summary>A panel stacked into one of the side columns.</summary>
    /// <remarks>
    /// <para>
    /// <b>The ordinary way to add a panel now.</b> It takes no position at all — the column
    /// decides that, which is the point: an offset somebody works out by hand is an overlap
    /// waiting to happen the next time a panel is added or grows.
    /// </para>
    /// <para>
    /// A <paramref name="height"/> of zero means <em>as big as the contents need</em>: Godot
    /// clamps a control to its own minimum size, so a panel asked for nothing grows to fit and
    /// then stops. That is what lets the status panel swell by a line when the village starts
    /// asking for something.
    /// </para>
    /// <para>
    /// <b>Mouse filter set to Stop, explicitly.</b> A Container defaults to Pass, so every
    /// click on a panel would have gone through to the map behind it — and the map covers the
    /// whole window, so "behind it" means placing a granary under the button you just pressed.
    /// </para>
    /// </remarks>
    /// <summary>
    /// A window that <b>starts</b> on one side of the screen and is free after that.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>THESE USED TO LIVE INSIDE A SCROLLING COLUMN, AND THAT IS WHAT JOE HIT.</b> Three of
    /// his four complaints were one cause: *"most of them cannot go overtop of the middle 1/3rd of
    /// the UI, they go underneath"* and *"adding or removing windows from the settings panel resets
    /// the position of all four right-side-default panels."*
    /// </para>
    /// <para>
    /// **A `ScrollContainer` clips its children — it has to, that is what scrolling is** — so a
    /// panel dragged out of its column was cut off at the column's edge rather than moving. And a
    /// `VBoxContainer` owns its children's positions, so hiding one shuffled the rest **and threw
    /// away wherever they had been put.** Neither is a bug in the columns; it is what columns are.
    /// They were simply the wrong container for windows the player can move.
    /// </para>
    /// <para>
    /// ⭐ So every panel is free-floating now, and the side is only a <b>starting position</b>,
    /// arranged once by <see cref="ArrangeDefaults"/> and never again — which is the whole of what
    /// he asked for: *"it shouldn't do that. 'reset all panels' could maybe be a settings button."*
    /// </para>
    /// <para>
    /// ⚠️ <b>A panel that asked the column for a height needs its own scroll now.</b> The column
    /// was doing that job; a roster of forty villagers in a 190px window would otherwise simply
    /// run off the bottom of it.
    /// </para>
    /// </remarks>
    private VBoxContainer InColumn(
        bool right, float height, string? title = null, bool startOpen = true)
    {
        VBoxContainer contents = Floating(
            Edge, Edge, DefaultPanelWidth, 0f,
            right ? Corner.TopRight : Corner.TopLeft, title, startOpen);

        _docked.Add((_panels[^1], right));

        if (height <= 0f)
        {
            return contents;
        }

        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            CustomMinimumSize = new Vector2(0, height),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };

        var inner = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        inner.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(inner);
        contents.AddChild(scroll);

        return inner;
    }

    /// <summary>How wide a panel starts. It is free to be dragged, not resized.</summary>
    private static float DefaultPanelWidth => 300f + UiLook.FrameWidth(card: false);

    /// <summary>
    /// The most the inspector's contents stand before they scroll (D367; a ceiling since B3, when
    /// <see cref="FitWhatsHere"/> bound the box to its text) — logical px, scaled with the rest. ⚠️ Measured, not guessed: the probe poses a market-sized description (the
    /// longest in the game) with its store rows and prints the content height beside this number.
    /// </summary>
    private const float InspectorHeight = 460f;

    /// <summary>
    /// The stock-limits window's width: five columns with a spin box and a wrapped readout want
    /// 360, and a window given less than it wants is a window that grows (the probe's
    /// <c>widened</c> check, D367). The readout wraps, so it wants no more than this.
    /// </summary>
    private const float StockLimitsWidth = 360f;

    /// <summary>Panels that have a default side, in the order they were built.</summary>
    private readonly List<(PanelContainer Panel, bool Right)> _docked = new();

    /// <summary>
    /// Put every window back where it started — <b>once at launch, and on request</b>.
    /// </summary>
    /// <remarks>
    /// ⭐ Joe: *"'reset all panels' could maybe be a settings button."* Run once after the first
    /// layout pass so the panels have real heights to stack by, and then **never automatically
    /// again** — the entire complaint was windows moving when he had not asked them to.
    /// </remarks>
    private void ArrangeDefaults()
    {
        // ⭐ THE LEFT COLUMN STARTS UNDER THE TOP BARS (D378); the right one still starts at the
        // top, because the minimap is top-right and the bar is content-sized on the left. The
        // debug frame counter sits in the gap under the bar, where it can actually be read — it
        // used to sit at the corner, under the Overview.
        float leftY = TopOfTheLeftColumn();
        float rightY = TheBarMeetsTheRightColumn(BarWidest(), Size.X) ? leftY : Edge;

        // *What's here* starts where it started (B3): beside its tile, from the next one.
        _whatsHereWasDragged = false;

        PlaceTheDevBar(leftY);

        // The passing banner is centred at the top and 460 wide, which now runs under the
        // villagers box; it drops below the bar with the column.
        if (_passingPanel is not null)
        {
            _passingPanel.OffsetTop = leftY;
        }

        for (int i = 0; i < _docked.Count; i++)
        {
            (PanelContainer panel, bool right) = _docked[i];

            // ⚠️ A hidden window takes no room in the stack. Otherwise switching one off in
            // Settings would leave a gap where it used to be, which reads as a layout bug.
            if (!panel.Visible)
            {
                continue;
            }

            float tall = Mathf.Max(panel.Size.Y, panel.GetCombinedMinimumSize().Y) * _uiScale;

            // ⚠️ A stack taller than the window would push the last panels off the bottom with no
            // handle left to drag them back by — the same trap the drag clamp exists for. Once the
            // side is full, the rest start again at the top; overlapping is recoverable, off-screen
            // is not.
            float y = right ? rightY : leftY;
            if (y + tall > Size.Y - Edge)
            {
                y = Edge;
            }

            // ⛔⛔ THE BOTTOM EDGE IS NOT PINNED, AND PINNING IT IS WHAT BROKE FOLDING.
            // This used to write `OffsetBottom = y + panel.Size.Y`, which fixes the panel's
            // HEIGHT to whatever it happened to be at arrange time — so `contents.Visible =
            // false` hid the contents and **left the frame at full size.** Joe: *"the panels do
            // not minimize properly, the shape stays open but the content minimizes."* Measured
            // before the fix: all five panels `open 444 → folded 444`.
            // ⭐ Top and bottom equal means a zero-height rectangle that Godot clamps up to the
            // panel's own minimum — so the frame is **always exactly as tall as what is in it**,
            // which is what makes a fold a fold. *A window that reserves the room it is not
            // using costs the map the same pixels either way.*
            panel.OffsetTop = y;
            panel.OffsetBottom = y;

            if (right)
            {
                rightY = y + tall + Edge;
            }
            else
            {
                leftY = y + tall + Edge;
            }
        }
    }

    private bool _arranged;

    /// <summary>
    /// Where the left-hand stack — and a new card — may begin: just under the top bars, in
    /// screen pixels (D378).
    /// </summary>
    /// <remarks>
    /// The bar is laid out in logical units and drawn at <see cref="_uiScale"/>, so its drawn
    /// height is its size times the scale — the same conversion <see cref="ArrangeDefaults"/>
    /// makes for every panel it stacks. Asked of the bar's minimum as well as its size, because
    /// a panel that has not settled reports a size of nothing.
    /// </remarks>
    /// <summary>
    /// Whether a top bar this wide reaches the right column in a window this wide (A113). The painted frames widened the
    /// columns (Joe: <i>"A, frames add width"</i>), and at a 1280 window at 75 % the bar ran 20 px under the right one —
    /// so where they meet, the right column starts under the bars as the left one always has (D378); where they do not,
    /// it keeps the top, beside the bar, as before.
    /// </summary>
    private bool TheBarMeetsTheRightColumn(float barWidth, float windowWidth) =>
        _topBar is { Visible: true } && Edge + (barWidth * _uiScale) >= windowWidth - Edge - DefaultPanelWidth;

    /// <summary>The top bar's width as laid out — its cells are fixed-width (D367), so numbers growing do not widen it.</summary>
    private float BarWidest() => _topBar is null ? 0f : Mathf.Max(_topBar.Size.X, _topBar.GetCombinedMinimumSize().X);

    private float TopOfTheLeftColumn()
    {
        if (_topBar is null || !_topBar.Visible)
        {
            return Edge;
        }

        // ⭐ Below where TWO lines of strip would end (D877): the strip wraps a group onto a second line when one would reach
        // the right column, and a left column that started under one line would be covered the day it did.
        return Edge + StripTwoLinesTall() + Edge;
    }

    private int _settling;

    private VBoxContainer Floating(
        float x,
        float y,
        float width,
        float height,
        Corner corner,
        string? title = null,
        bool startOpen = true,
        bool spanWidth = false,
        bool fitsItself = false)
    {
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };

        // ⚠️ The bar is the one panel that stays see-through: it spans the window, so a solid
        // one would wall off the bottom of the valley. Every other window is something the
        // player reads, and the map showing through a table of numbers costs legibility.
        panel.AddThemeStyleboxOverride("panel", spanWidth ? UiLook.Strip(0.72f) : PanelSkin());

        bool right = corner is Corner.TopRight or Corner.BottomRight;
        bool bottom = corner is Corner.BottomLeft or Corner.BottomRight;

        // ⭐⭐ `spanWidth` PINS BOTH SIDES, AND THE CONTROL BAR NEEDS IT TO WRAP AT ALL
        // (2026-08-27). Every other floating panel is sized BY ITS CONTENTS and hangs off one
        // corner, which is right for a panel and **wrong for a bar that must fill the window**.
        //
        // ⛔ **This is what my first attempt at D242 got wrong, and Joe caught it in one look:**
        // *"i think you messed it up. its tall and wide on the right side."* Swapping the bar to
        // an `HFlowContainer` removed the very thing that had been holding it open. An
        // `HBoxContainer`'s minimum width is **the sum of its children**, so the panel was
        // dragged wide (and then off the left edge — the original bug); a flow container's
        // minimum width is **its widest single child**, so the panel collapsed to one button and
        // wrapped everything into a tall column in the corner.
        //
        // ⚠️ **A wrapping container cannot decide where to wrap unless something else decides
        // how wide it is.** Flow containers do not create width; they consume it. The two
        // changes are one change and shipping either alone is a different bug.
        if (spanWidth)
        {
            panel.AnchorLeft = 0f;
            panel.AnchorRight = 1f;
            panel.OffsetLeft = x;
            panel.OffsetRight = -x;
            panel.GrowHorizontal = GrowDirection.Both;
        }
        else
        {
            panel.AnchorLeft = panel.AnchorRight = right ? 1f : 0f;
            panel.OffsetLeft = right ? -(x + width) : x;
            panel.OffsetRight = right ? -x : x + width;
        }

        panel.AnchorTop = panel.AnchorBottom = bottom ? 1f : 0f;
        panel.OffsetTop = bottom ? -(y + height) : y;
        panel.OffsetBottom = bottom ? -y : y + height;

        // WHICH WAY IT GROWS WHEN IT OUTGROWS THE SIZE IT WAS ASKED FOR, and the default
        // is wrong for half the corners. Godot clamps a control to its minimum size by
        // pushing its right and bottom edges outward, so a panel pinned to the
        // bottom-right and asked for nothing grew off the screen entirely — the controls
        // vanished, leaving one lit pixel in the corner. Panels pinned to an edge have to
        // grow away from it.
        if (!spanWidth)
        {
            panel.GrowHorizontal = right ? GrowDirection.Begin : GrowDirection.End;
        }

        panel.GrowVertical = bottom ? GrowDirection.Begin : GrowDirection.End;

        VBoxContainer floated = Dress(panel, title, startOpen, right, fitsItself);
        AddChild(panel);

        // ⭐ Registered so `FitColumns` can scale it with everything else. Before this the side
        // columns were drawn at `_uiScale` and every floating panel at full size, which is the
        // whole reason the professions window looked enormous beside the overview.
        _floaters.Add((panel, right, bottom, spanWidth));
        return floated;
    }

    /// <summary>
    /// Give a panel its collapsible title and its contents box. <b>The one panel mechanism.</b>
    /// </summary>
    /// <remarks>
    /// Shared by the columns and by the control bar deliberately: two ways of making a panel is
    /// how two layouts come to disagree about what a panel is, and this project has a standing
    /// record of what that costs (D76, five instalments).
    /// </remarks>
    /// <summary>
    /// Let a grip drag its panel around, and <b>leave it where it is dropped</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, 2026-09-05:</b> *"it needs to be draggable/pinnable"* — and his call on what pinning
    /// means: **moving it IS pinning it.** A window stays where you put it for the session rather
    /// than snapping back to its corner.
    /// </para>
    /// <para>
    /// ⚠️ <b>The offsets move, not the position.</b> A panel is anchored to a corner and Godot
    /// recomputes `Position` from the anchors every layout pass, so writing `Position` directly
    /// would be undone on the next frame — the panel would judder back under the cursor. Nudging
    /// all four offsets moves the anchor itself, which is the thing layout reads.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>IT MOVES IN SCREEN SPACE, AND THE FIRST DRAFT DID NOT.</b> Joe: *"the dragging feels
    /// sluggish and slow — like the window moves faster than the cursor and the distance between
    /// the two keeps growing."* **Exactly right, and it was arithmetic rather than feel.**
    /// </para>
    /// <para>
    /// A <c>_GuiInput</c> event arrives <b>already transformed into the control's local space</b>,
    /// and this panel is drawn at <c>_uiScale</c> — so <c>Relative</c> was already 1.25× the screen
    /// delta at 80%. Dividing by the scale on top of that applied <b>1.5625×</b>, the panel drew at
    /// 0.8 of it, and the window ran away from the pointer at 1.25× with the gap compounding for as
    /// long as the drag lasted.
    /// </para>
    /// <para>
    /// ⭐ <b>So the delta is taken from the global mouse instead</b>, which is in screen pixels
    /// whatever any ancestor is scaled to. That is one fact rather than a chain of two, and it
    /// stays correct if the scale ever moves mid-drag.
    /// </para>
    /// <para>
    /// ⚠️ <b>And it is clamped to the window</b> (Joe: *"panels aren't bound to the window and they
    /// can get stuck outside it with no way to move them"*). The grip is what has to stay
    /// reachable, so the clamp keeps a strip of the title bar on screen rather than the whole
    /// panel — a window half off the right edge is a legitimate thing to want, one whose only
    /// handle is off the edge is a lost window.
    /// </para>
    /// </remarks>
    private void MakeDraggable(Control grip, PanelContainer panel)
    {
        bool dragging = false;
        bool moved = false;
        Vector2 last = Vector2.Zero;

        grip.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton click && click.ButtonIndex == MouseButton.Left)
            {
                // ⭐ THE RELEASE IS THE GESTURE (D504): where the player let go is the place the
                // settings remember — never a frame of the drag, and never a click that did not move.
                if (dragging && moved && !click.Pressed)
                {
                    ThePlayerPlaced(panel);
                }

                moved = false;
                dragging = click.Pressed;
                last = GetGlobalMousePosition();
                grip.AcceptEvent();
                return;
            }

            if (!dragging || @event is not InputEventMouseMotion)
            {
                return;
            }

            Vector2 now = GetGlobalMousePosition();
            Vector2 by = now - last;
            last = now;
            moved = true;
            DragPanel(panel, by);
            grip.AcceptEvent();
        };
    }

    /// <summary>A drag's step: the panel is the player's to place from now on, and it moves.</summary>
    private void DragPanel(PanelContainer panel, Vector2 by)
    {
        // ⚠️ Set HERE rather than in `MovePanel`, because the centring goes through
        // `MovePanel` too and would otherwise mark the panel as dragged the first time it
        // opened — which would make the setting work exactly once.
        _settingsWasDragged |= panel == _settingsPanel;
        _whatsHereWasDragged |= panel == _whatsHerePanel;
        if (_cards.Find(c => c.Panel == panel) is Card card)
        {
            card.PlacedByHand = true;
        }

        MovePanel(panel, by);
    }

    /// <summary>Shift a floating panel by a screen-space delta, keeping its handle reachable.</summary>
    /// <remarks>
    /// ⚠️ <b>The OFFSETS move, never <c>Position</c>.</b> Layout recomputes position from the
    /// anchors every frame, so a panel written to directly judders straight back under the cursor.
    /// </remarks>
    private void MovePanel(PanelContainer panel, Vector2 by)
    {
        Vector2 corner = DrawnTopLeft(panel);

        Vector2 want = corner + by;
        Vector2 allowed = ClampToWindow(panel, want);

        by = allowed - corner;

        panel.OffsetLeft += by.X;
        panel.OffsetRight += by.X;
        panel.OffsetTop += by.Y;
        panel.OffsetBottom += by.Y;
    }

    /// <summary>Where a panel's top-left corner actually lands on screen, scaling included.</summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>THIS IS WHAT THE RIGHT-HAND WINDOWS WERE MISSING, AND IT IS WHY ONLY THEY WERE
    /// BROKEN.</b> Joe: *"the windows on the left side move smoothly. The windows on the right only
    /// display in a small column on the right side and still suffer from the drifting issue, and
    /// the inability to move left at all."*
    /// </para>
    /// <para>
    /// A right-anchored panel is pinned to <c>AnchorLeft = AnchorRight = 1</c>, so its
    /// <c>OffsetLeft</c> is <b>negative</b> — a distance back from the right edge, not a position
    /// on screen. The first clamp treated it as a screen X and compared <b>-314 against a floor of
    /// -254</b>, so every drag was shoved straight back to the right: the window could not go left,
    /// sat in a narrow band, and *appeared* to drift because it was refusing to follow a cursor
    /// that kept going. **Left-anchored panels have positive offsets, so they worked by accident.**
    /// </para>
    /// <para>
    /// ⚠️ <c>Position</c> is the laid-out rect whichever edge it is anchored to, so it is the
    /// honest quantity — but the panel is then SCALED about its pivot, and for a right-anchored
    /// panel that pivot is its right edge. So the drawn corner is the rect's corner pulled in by
    /// the width the scaling removed.
    /// </para>
    /// </remarks>
    private Vector2 DrawnTopLeft(PanelContainer panel)
    {
        Vector2 shrunk = panel.Size * (1f - _uiScale);

        return new Vector2(
            panel.Position.X + (panel.PivotOffset.X > 0.5f ? shrunk.X : 0f),
            panel.Position.Y + (panel.PivotOffset.Y > 0.5f ? shrunk.Y : 0f));
    }

    /// <summary>A corner moved until all of something this size is inside the window, its head kept where it cannot all fit.</summary>
    private static Vector2 WhollyOnScreen(Vector2 corner, Vector2 drawn, Vector2 window) => new(
        Mathf.Clamp(corner.X, 0f, Mathf.Max(0f, window.X - drawn.X)),
        Mathf.Clamp(corner.Y, 0f, Mathf.Max(0f, window.Y - drawn.Y)));

    /// <summary>A Menu window's wanted corner, moved until the whole window is on the screen.</summary>
    /// <remarks>
    /// ⛔ <b>WHOLLY ON SCREEN, AS THE WINDOWS OF THEIR OWN ARE</b> (the screens review, finding 5, D1288). Until D1288 the Menu's
    /// windows kept only a 60 px handle on, on the reading that a window half off an edge was a thing to want — and Build
    /// queue opened at Joe's remembered x 1077, 405 wide in a 1422 room, its ✕ and ▲▼ off the screen at both his sizes.
    /// Joe's own words, the rule's: <i>"all windows/panels can still be moved outside of the game window — they should not be
    /// able to."</i> Lore, Records, the Chronicle and the post were already held wholly on (<see cref="WhollyOnScreen"/>).
    /// </remarks>
    private Vector2 ClampToWindow(PanelContainer panel, Vector2 corner) =>
        WhollyOnScreen(corner, panel.Size * _uiScale, Size);

    /// <summary>
    /// Shove every window back inside the screen — <b>every frame, not only while dragging</b>.
    /// </summary>
    /// <remarks>
    /// ⛔ Joe: *"all windows/panels can still be moved outside of the game window — they should not
    /// be able to."* Clamping only on drag left three other ways out: the default arrangement, the
    /// UI-size dial changing how much room a panel takes, and **the player resizing the window
    /// smaller**, which moves the edge rather than the panel. Checking every frame closes all of
    /// them at once and costs a comparison per window.
    /// </remarks>
    private void KeepWindowsOnScreen()
    {
        for (int i = 0; i < _docked.Count; i++)
        {
            PanelContainer panel = _docked[i].Panel;

            // ⚠️ A hidden panel has no settled size — Godot reports the unconstrained content
            // height, measured at 1,676 for a professions window that lays out at a fraction
            // of it. Clamping against that shoves the window somewhere wrong, and it gets
            // clamped honestly on the first frame it is actually shown.
            if (!panel.Visible)
            {
                continue;
            }

            Vector2 corner = DrawnTopLeft(panel);
            Vector2 allowed = ClampToWindow(panel, corner);

            if (allowed.IsEqualApprox(corner))
            {
                continue;
            }

            Vector2 by = allowed - corner;
            panel.OffsetLeft += by.X;
            panel.OffsetRight += by.X;
            panel.OffsetTop += by.Y;
            panel.OffsetBottom += by.Y;
        }
    }

    private VBoxContainer Dress(PanelContainer panel, string? title, bool startOpen, bool right, bool fitsItself = false)
    {
        var body = new VBoxContainer();
        body.AddThemeConstantOverride("separation", 4);
        panel.AddChild(body);

        // ⭐ A TITLE YOU CAN CLICK TO ROLL THE PANEL UP (Joe). The contents go in their own
        // box so the header can hide everything below it and leave a strip of title behind —
        // *"let me see more of what's happening in the game"* answered by letting the player
        // choose what is on screen moment to moment, rather than by guessing which panel they
        // wanted smaller.
        //
        // A title is what makes a panel collapsible, which is why the control bar has none:
        // rolling up the thing you press to do anything would be a trap.
        // ⚠️ AND IT EXPANDS, WHICH IS THE SAME BUG AS THE INSPECTOR ONE LEVEL DEEPER. A VBox
        // child defaults to Fill, not ExpandFill — so this box took only its own minimum
        // height, and anything inside it asking to expand was expanding into nothing. The
        // roster is an `ItemList` doing exactly that: it was being filled with five villagers
        // every frame and given no pixels to draw them in, which is Joe's *"there used to be a
        // list of all villagers, but that list doesn't show up now"*.
        //
        // **The inspector only escaped because I had just given its label a minimum height** —
        // a fix for the symptom that hid the cause. This is the cause.
        var contents = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        contents.AddThemeConstantOverride("separation", 4);

        if (title is not null)
        {
            var header = new Button
            {
                Text = startOpen ? $"▾ {title}" : $"▸ {title}",
                Flat = true,
                Alignment = HorizontalAlignment.Left,
                ToggleMode = true,
                ButtonPressed = startOpen,
            };

            contents.Visible = startOpen;

            header.AddThemeFontSizeOverride("font_size", 12);
            UiLook.Header(header);
            UiLook.Tint(header, UiLook.Faint);
            header.Toggled += open =>
            {
                contents.Visible = open;
                header.Text = open ? $"▾ {title}" : $"▸ {title}";
                SettingsChanged();
            };

            // ⭐⭐ A SEPARATE GRIP RATHER THAN DRAGGING THE HEADER ITSELF (Joe: *"it needs to be
            // draggable"*). The header is a toggle: dragging it would mean guessing, on every
            // release, whether the player meant to move the panel or fold it — and guessing wrong
            // either strands the panel or folds it under the cursor. **A grip that only drags and
            // a title that only folds cannot be confused for one another**, which is the same
            // argument that gave the map its own brush modes rather than one clever click.
            var handle = new HBoxContainer();
            handle.AddThemeConstantOverride("separation", 0);

            var grip = new Button
            {
                Text = "⠿",
                Flat = true,
                TooltipText = "Drag to move this window",
                MouseDefaultCursorShape = CursorShape.Move,
            };

            grip.AddThemeFontSizeOverride("font_size", 12);
            UiLook.Tint(grip, UiLook.Ghost);
            MakeDraggable(grip, panel);
            handle.AddChild(grip);

            header.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            handle.AddChild(header);

            // ✕, the card's own glyph, at the far right where the card keeps it (D380).
            var close = new Button { Text = "✕", Flat = true, TooltipText = "Close this window" };
            close.AddThemeFontSizeOverride("font_size", 12);
            UiLook.Tint(close, UiLook.Faint);
            close.Pressed += () => CloseTheWindow(panel);
            handle.AddChild(close);
            UiLook.WindowHead(handle, grip, header, close); // the oak's dark band and cream title (alternate-ui.md §2 row 3, A577)

            body.AddChild(handle);
            _headers.Add(header);

            // Remembered by its title (D504): its fold, its Settings tick, and where it was dragged.
            _titled.Add(new TitledPanel(title, panel, header, right));
        }

        body.AddChild(contents);

        // ⭐ Never taller than the game's window (D1262): what is below the title scrolls when it would be. A window with no
        // title is the furniture — the tool bar, the strip, the flyouts — and a window that fits itself says so.
        if (title is not null && !fitsItself)
        {
            WindowFit fit = FitBelowTheHead(panel, body, title, dialed: true);
            contents.VisibilityChanged += () => FitTheWindow(fit, null, null); // folded or opened, fitted the same frame
        }
        _panels.Add(panel);

        // Every titled panel is something the player can switch off from Settings (Joe:
        // *"that should be a menu the user can activate/deactivate from the settings menu —
        // that's how the user should be able to show/hide all of these information windows"*).
        // Registered here rather than listed by hand, so a panel added later appears in the
        // menu the day it is written instead of the day somebody remembers.
        if (title is not null)
        {
            _windows.Add(new ShellWindow { Name = title, Panel = panel });
        }

        // ⚠️ THE PANEL YOU CLICKED ON WINS THE CLICK. Panels are siblings, so the one added
        // last draws — and receives — on top, which made the order they happen to be built in
        // decide whether a control could be pressed at all. That is how a forester's "Give
        // ground" button ended up under the control bar (D11: nothing here is testable, so it
        // took Joe playing it to find).
        //
        // Raised on mouse-enter rather than by fixing a build order, because there is no build
        // order that is right for every selection: whichever panel the pointer is over is the
        // one the player means. What actually gets raised is whatever ancestor of the panel the
        // root is holding, since `MoveChild` reorders a node's own children and nothing else.
        //
        // ⚠️ THIS COUNTED THE LEVELS RATHER THAN WALKING THEM, and D116's scrolling columns
        // added one — panel → column → scroller → root, where it had been panel → column →
        // root. So every hover on a panel in a column threw *"Child is not a child of this
        // node"* into the terminal and raised nothing. Found by Joe running the game; a
        // screenshot cannot hover, so nothing I can take would have caught it.
        //
        // Walking is the fix rather than counting one level more, because the next container
        // somebody wraps a column in would break a count again and this cannot.
        panel.MouseEntered += () => RaiseToTheFront(panel);

        return contents;
    }

    /// <summary>
    /// Draw a panel — and whatever is carrying it — on top of everything else.
    /// </summary>
    /// <remarks>
    /// Climbs to the ancestor this node actually holds, because that is the only thing
    /// <see cref="Node.MoveChild"/> can reorder. If the panel is not under us at all it is
    /// left alone rather than throwing, which is the honest answer to a question with no
    /// answer: a panel nobody is holding cannot be raised above anything.
    /// </remarks>
    private void RaiseToTheFront(Control panel)
    {
        Node top = panel;
        while (top.GetParent() is Node parent && parent != this)
        {
            top = parent;
        }

        if (top.GetParent() == this)
        {
            MoveChild(top, -1);
        }
    }

    /// <summary>Every floating panel, so one key can put them all away.</summary>
    private readonly List<PanelContainer> _panels = new();

    /// <summary>Every panel header, so one key can roll them all up.</summary>
    private readonly List<Button> _headers = new();

    /// <summary>Every information window the player may switch off, by name.</summary>
    private readonly List<ShellWindow> _windows = new();

    /// <summary>
    /// An information window: its panel, whether the player wants it on screen, and the tick in
    /// Settings that says so (D380).
    /// </summary>
    /// <remarks>
    /// ⛔ <b><c>Wanted</c> is the state; <c>Panel.Visible</c> is a consequence of it</b> — and of
    /// the selection, for *What's here*, and of <c>h</c>. The Settings ticks used to be written
    /// <c>true</c> once at build and never read: *Stock limits* showed ticked while hidden from
    /// the founding, and *What's here*'s tick held for one frame before the selection rewrote
    /// its visibility. The tick reads <c>Wanted</c> every refresh now, and the ✕ on a panel
    /// writes the same state the tick does.
    /// </remarks>
    private sealed class ShellWindow
    {
        public required string Name { get; init; }
        public required PanelContainer Panel { get; init; }
        public bool Wanted { get; set; } = true;

        /// <summary>Its word on the windows' column (D876; Settings' tick until then) — What's here has none.</summary>
        public Button? Toggle { get; set; }
    }

    /// <summary>The window a panel belongs to, or null for the two that are not windows (Settings, the bars).</summary>
    private ShellWindow? WindowOf(PanelContainer panel) => _windows.Find(w => w.Panel == panel);

    /// <summary>
    /// The ✕ on a panel's header (D380, Joe: *"add an X to close on to all panels — otherwise i
    /// cant figure out how to close the 'what's here' pane"*).
    /// </summary>
    /// <remarks>
    /// One rule: it does what unticking the window in Settings does, so the tick follows.
    /// ⭐ <b>*What's here* is the exception, deliberately:</b> it is about what you clicked, like a
    /// card, so its ✕ clears the selection — and it stays shut until a bare right-click asks again
    /// or its Settings tick is set (B3, Joe: *"stay closed if closed"*; it used to return on the
    /// next bare-ground left-click). Settings itself is not a window and simply hides.
    /// </remarks>
    private void CloseTheWindow(PanelContainer panel)
    {
        if (panel == _whatsHerePanel)
        {
            _whatsHereShut = true;
            _selectedTile = null;
            _selectedVillagerId = 0;
            RefreshInspector(_loop.World);
            return;
        }

        if (WindowOf(panel) is ShellWindow window)
        {
            window.Wanted = false;
            SettingsChanged();
        }

        panel.Visible = false;
    }

    /// <summary>The settings panel itself, which is the one window not in that list.</summary>
    private PanelContainer _professionsPanel = null!;

    private PanelContainer _stockLimitsPanel = null!;

    /// <summary>The roster, <i>People</i> — closed on a new village (A211).</summary>
    private PanelContainer _rosterPanel = null!;

    private PanelContainer _settingsPanel = null!;

    /// <summary>How tall Settings stands before it scrolls — on screen at the default scale, centred.</summary>
    private const float SettingsHeight = 600f;

    /// <summary>Settings → Alerts' list of the warnings told no more of (D1288): its heading and one tick a kind.</summary>
    private Label? _silencedHeading;

    /// <summary>The ticks themselves, rebuilt by <see cref="ShowTheSilenced"/>.</summary>
    private VBoxContainer? _silencedList;

    /// <summary>
    /// Write the silenced list afresh from the world's set (D1288) — called on opening Settings and when a banner's tick changes.
    /// A row unticked lets its warning speak again at once and stays until the list is next written, so a slip can be ticked back.
    /// </summary>
    private void ShowTheSilenced()
    {
        if (_silencedList is null || _silencedHeading is null)
        {
            return;
        }

        foreach (Node row in _silencedList.GetChildren())
        {
            _silencedList.RemoveChild(row);
            row.QueueFree();
        }

        IReadOnlyCollection<string> silenced = _loop.World.SilencedMoments;
        _silencedHeading.Visible = silenced.Count > 0;
        foreach (string key in silenced)
        {
            var tick = new CheckBox { Text = key, ButtonPressed = true, TooltipText = $"Ticked: no banner for \"{key}\" this game. Untick to be told again." };
            tick.AddThemeFontSizeOverride("font_size", 12);
            tick.Toggled += on => _loop.World.SilenceMoment(key, on);
            _silencedList.AddChild(tick);
        }
    }

    /// <summary>
    /// ⭐ Open Settings in the middle of the screen — <b>where the player is looking</b>
    /// (D340).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe: *"when the settings button is clicked in the control menu (bottom) — it should
    /// spawn the settings menu in the middle of the screen. presently it spawns on the right-side
    /// behind the other panels there and is annoying to get to."*</b> It is built through
    /// <see cref="InColumn"/> with <c>right: true</c>, so its starting position is the bottom of
    /// the right-hand stack — *underneath every panel already open there.*
    /// </para>
    /// <para>
    /// ⭐ <b>It stays in <c>_docked</c></b>, so *"Reset window positions"* still reaches it,
    /// which is what Joe asked for when that button was built (*"all panels"*).
    /// </para>
    /// <para>
    /// ⚠️ <b>And it is centred only until he moves it.</b> Re-centring a window the
    /// player has parked somewhere is the complaint <see cref="ArrangeDefaults"/> exists to
    /// prevent — *"the panels do that thing where they move when I haven't asked them to"* —
    /// so one flag remembers that it was dragged and this stops touching it.
    /// </para>
    /// <para>
    /// ⛔ <b><c>LayoutPreset.Center</c> is NOT available here</b>, though
    /// <c>BuildTheMomentPanel</c> uses it: an anchored panel cannot then be dragged by offsets.
    /// The size comes from <c>GetCombinedMinimumSize</c> the way <see cref="ArrangeDefaults"/>
    /// takes it.
    /// </para>
    /// </remarks>
    private void ToggleSettings()
    {
        bool opening = !_settingsPanel.Visible;
        if (opening)
        {
            ShowTheSilenced();
        }

        _settingsPanel.Visible = opening;
        _centreSettingsWhenItHasASize = opening && !_settingsWasDragged;
    }

    /// <summary>
    /// ⚠️ Centre it on the frame after it opens, <b>because a hidden panel has no
    /// settled size</b>.
    /// </summary>
    /// <remarks>
    /// <c>KeepWindowsOnScreen</c> carries the same warning ten lines down and measured **1,676px
    /// for a professions window that lays out at a fraction of that**. Centring on the click would
    /// use that number and put the panel somewhere arbitrary, so this waits for a real one —
    /// which costs one comparison a frame and never has to guess.
    /// </remarks>
    private void CentreSettingsIfItJustOpened()
    {
        if (!_centreSettingsWhenItHasASize || !_settingsPanel.Visible || _settingsPanel.Size.Y <= 0f)
        {
            return;
        }

        _centreSettingsWhenItHasASize = false;

        // ⭐ Through `MovePanel`, not by writing offsets: a right-anchored panel's OffsetLeft
        // is a negative distance back from the right edge rather than a position on screen, and
        // treating it as one is the exact bug D242's drag clamp was written to fix.
        Vector2 drawn = _settingsPanel.Size * _uiScale;
        var wanted = new Vector2((Size.X - drawn.X) / 2f, (Size.Y - drawn.Y) / 2f);

        MovePanel(_settingsPanel, wanted - DrawnTopLeft(_settingsPanel));
    }

    private bool _centreSettingsWhenItHasASize;

    /// <summary>Whether the player has moved Settings themselves, in which case leave it alone.</summary>
    private bool _settingsWasDragged;

    /// <summary>
    /// Which information windows are on screen — Joe's answer to *"they are HUGE"*.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ The player decides what is on screen, permanently, rather than per moment.</b>
    /// Collapsing (D113) answers *"not right now"*; this answers *"I never want to see that"*,
    /// and they are different wants — which is why both exist rather than one standing in for
    /// the other.
    /// </para>
    /// <para>
    /// <b>It lists itself out of the list it draws</b>, and that is not tidiness: a settings
    /// menu that could switch itself off is a menu the player cannot get back to.
    /// </para>
    /// </remarks>
    private void BuildSettingsPanel()
    {
        // ⭐ SCROLLS (D380): opened centred, the panel ran off the bottom under the control bar and
        // *About this run* was behind it — in Joe's screenshot and in the probe's shot both.
        // 600 logical plus the header draws at 478 of an 800-logical window at the default 75 %, which clears
        // the bar (161 × 0.75 + the edge) when centred.
        VBoxContainer body = InColumn(right: true, SettingsHeight, "Settings");
        _settingsPanel = _panels[^1];
        _settingsPanel.Visible = false;

        // Dropped from the list of switchable windows for the reason above, and from the
        // headers list so `c` cannot fold the thing you opened to un-fold something else.
        _windows.RemoveAt(_windows.Count - 1);
        _headers.RemoveAt(_headers.Count - 1);

        // ⭐ TIDIED (D380, Joe: *"review the settings panel and clean up the UI to be more aligned
        // with what we're doing"*): five groups under one style of heading — Windows, Size, On
        // the map, How the village runs, About this run — the same controls, less prose. The
        // hint line the control bar already carries is not repeated here.
        // ⭐ THE WINDOW FIRST, AS ON THE TITLE (the screens review, finding 21, D1288): full screen sat under *On the map* and the
        // UI size under *Size*, where the title's Settings files both under *The window* — one place for each, the title's.
        body.AddChild(Muted("The window"));
        // ⭐ FULL SCREEN, ON BY DEFAULT (Joe's play note 1, D816: "a full-screen option in Settings, on by default"). The
        // tick starts pressed and the window is set with it here — a tick pressed in its initializer never fires its handler
        // (the watercolour's rule, below) — and a settings file that says off is applied after. Borderless full screen, not
        // exclusive: the desktop is an Alt-Tab away, as it is in a window.
        var fullScreen = Tick(FullScreenToggle);
        fullScreen.AddThemeFontSizeOverride("font_size", 12);

        // ⭐ As the player left it, not the row's default (A187, Joe: *"even with fullscreen deselected in the settings, the game
        // goes full screen for a second when founding a new village before reverting back to windowed"*): built at its default
        // it asked for full screen here, and the settings applied a frame later asked for the window back. The title has
        // already set the window from the same value (A180), so this asks for the mode the window is in.
        fullScreen.ButtonPressed = FullScreenAtTheBuild();
        fullScreen.Toggled += SetFullScreen;
        SetFullScreen(fullScreen.ButtonPressed);
        body.AddChild(fullScreen);
        _viewToggles.Add((FullScreenToggle, "full screen", fullScreen, () => _fullScreen));

        // ⭐ THE ONE DIAL JOE ASKED FOR: *"smaller please. give me more room to see the game
        // map."* It reaches every panel, every card and the control bar, so the whole furniture
        // shrinks together rather than four font sizes drifting apart.
        var sizing = new HBoxContainer();
        sizing.AddThemeConstantOverride("separation", 4);

        _scaleReading = Muted(string.Empty);
        _scaleReading.CustomMinimumSize = new Vector2(38, 0);
        _scaleReading.HorizontalAlignment = HorizontalAlignment.Right;

        var smaller = new Button { Text = "−", Flat = true };
        var bigger = new Button { Text = "+", Flat = true };

        // ⭐ Whole percents on the dial's steps (D504): five hundredths added as floats drifted off
        // the steps, and the file holds what the dial reads.
        smaller.Pressed += () =>
        {
            SetUiScale(_uiScalePercent - PlayerSettings.UiScaleStep);
            SettingsChanged();
        };

        bigger.Pressed += () =>
        {
            SetUiScale(_uiScalePercent + PlayerSettings.UiScaleStep);
            SettingsChanged();
        };

        smaller.AddThemeFontSizeOverride("font_size", 12);
        bigger.AddThemeFontSizeOverride("font_size", 12);

        sizing.AddChild(Muted("UI size"));
        sizing.AddChild(smaller);
        sizing.AddChild(_scaleReading);
        sizing.AddChild(bigger);
        body.AddChild(sizing);
        SetUiScale(_uiScalePercent);

        // ⭐ Joe: *"'reset all panels' could maybe be a settings button."* Under The window, because
        // it is about windows; run once after the first layout pass and then never automatically.
        // Since D504 it also forgets every place the player dragged a window to.
        var reset = new Button { Text = "Reset window positions", Flat = true, Alignment = HorizontalAlignment.Left };
        reset.AddThemeFontSizeOverride("font_size", 12);
        reset.Pressed += ResetWindowPositions;
        body.AddChild(reset);

        // ⛔ THE WINDOW TICKS HAVE GONE TO THE WINDOWS' COLUMN (D876, `hud.md §9.3`, A215): one word a window in the
        // bottom-left corner shows or hides it, held in lapis while shown. Settings keeps display and game settings only —
        // and the reset above, which is about where windows sit, not whether.

        // ⭐ KEYS (hud.md §8.4, D879): the hotkey line left the bar; a key with a button is in its tooltip, and the keys with
        // none are here, one a line.
        _keysList = new VBoxContainer();
        body.AddChild(Muted("Keys"));
        foreach (string line in KeysWithNoButton)
        {
            Label key = Muted(line);
            key.AddThemeFontSizeOverride("font_size", 12);
            _keysList.AddChild(key);
        }

        body.AddChild(_keysList);

        // ⭐ THE GLOBAL HALF OF THE FULL-STORE MARKER (Joe, D140): *"visibility of which should
        // be able to be disabled by building or globally."* The per-building half lives on the
        // building's own panel, which is where you are already standing when one store is the
        // one annoying you.
        body.AddChild(Muted("On the map"));

        // ⭐ ROUTES, MOVED OFF THE CONTROL BAR (Joe, 2026-09-06), with Ground, which is gone
        // (D395, built in D470). It sits at the top of this group because it changes what the
        // whole valley looks like, where the ones below it each add or remove one mark.
        // ⚠️ A button, not a checkbox, and deliberately: Routes cycles through three detail
        // levels. **A checkbox that cycles is a
        // control that lies about what it will do next.**
        _detailButton = new Button { Flat = true, Alignment = HorizontalAlignment.Left };
        _detailButton.AddThemeFontSizeOverride("font_size", 12);
        _detailButton.Pressed += CycleDetail;
        body.AddChild(_detailButton);

        // ⭐ WHERE EVERYBODY WALKS (D358). The trails on the map show what has become a path; this
        // shows every trodden tile on its way to becoming one — the diagnostic §2.6 needs for its
        // own tuning (*lock-in* or *no paths*) and the only heatmap the game allows, because a
        // tile's wear is sim state and hashed (D357). Off by default: it answers a question the
        // player asks occasionally, and a permanent wash is D42's standing alert in another medium.
        _wearButton = new Button { Flat = true, Alignment = HorizontalAlignment.Left };
        _wearButton.AddThemeFontSizeOverride("font_size", 12);
        _wearButton.Pressed += ToggleWear;
        body.AddChild(_wearButton);
        RefreshWearButton();

        var markers = Tick("full_markers");
        markers.AddThemeFontSizeOverride("font_size", 12);
        markers.Toggled += on => _map.ShowFullMarkers(on);
        body.AddChild(markers);
        _viewToggles.Add(("full_markers", "stores with no room", markers, () => _map.FullMarkersShown));

        // The global half of D147's idle ring, beside the global half of D140's, because they
        // are the same kind of preference and a player looking for one will look for the other.
        var idle = Tick("idle_markers");
        idle.AddThemeFontSizeOverride("font_size", 12);
        idle.Toggled += on => _map.ShowIdleMarkers(on);
        body.AddChild(idle);
        _viewToggles.Add(("idle_markers", "buildings that cannot work", idle, () => _map.IdleMarkersShown));

        // ⭐ The wildlife is scenery rather than a marker, but it belongs with the other two:
        // all three answer *"what is drawn on the valley"*, and a player who wants a plainer
        // map will look for them in one place. ⚠️ It is deliberately NOT on the "Routes:"
        // cycle — that control says routes, and hiding animals under it would surprise.
        // ⭐⭐ SNAP TO GRID (D330, Joe's call: on by default). Filed under "On the map" beside the
        // other four view toggles even though it changes what placement DOES — because it acts on
        // the input before the sim sees it, so nothing about the village changes when it is off,
        // only what the player is allowed to aim at.
        // ⛔ OFF BY DEFAULT SINCE D345 (Joe: *"snap buildings to the grid should be off by
        // default"*). ⚠️ Two defaults, this tick and `VillageMap._snapToGrid`, and the
        // probe below checks they agree — it did not check this one until D345, and its own
        // doc said an unregistered toggle was invisible to it.
        var snap = Tick("snap");
        snap.AddThemeFontSizeOverride("font_size", 12);
        snap.Toggled += on => _map.SnapToGrid(on);
        body.AddChild(snap);
        _viewToggles.Add(("snap", "snap to the grid", snap, () => _map.SnapsToGrid));

        // ⚠️ This caption used to promise that the ghost shows the tiles a building will
        // claim when snap is off. **The code never did that** — it showed them always, and
        // since D345 it shows them only while the grid is drawn.
        body.AddChild(Caption("With the grid drawn, the ghost also shows the tiles it will claim."));

        // ⭐⭐ THE GRID LINES (D332, Joe: *"if the game is gridless, then why is everything still in
        // a grid?"*). **They were always on above 6px/tile with no way to turn them off**, and they
        // are the most literal answer to his question.
        // ⛔ **OFF BY DEFAULT SINCE D340** (Joe: *"the default setting for showing the grid
        // should be off. it is presently on."*). ⚠️ **TWO DEFAULTS, AND THEY HAVE TO
        // MOVE TOGETHER**: this tick and `VillageMap._showGrid`. Changing one leaves the checkbox
        // lying about the map, which is worse than either state.

        var grid = Tick("grid");
        grid.AddThemeFontSizeOverride("font_size", 12);
        grid.Toggled += on => _map.ShowGrid(on);
        body.AddChild(grid);
        _viewToggles.Add(("grid", "the tile grid", grid, () => _map.GridShown));

        // The land's height (A267, `topography.md`; Joe's play note 3): off by default, beside the grid. The map's half is
        // `VillageMap.Topography.cs`.
        var topography = Tick("topography");
        topography.AddThemeFontSizeOverride("font_size", 12);
        topography.TooltipText = "Contour lines and steep ground, drawn on the watercolour valley (off with it).";
        topography.Toggled += on => _map.ShowTopography(on);
        body.AddChild(topography);
        _viewToggles.Add(("topography", "the land's height", topography, () => _map.TopographyShown));

        // ⭐ THE VALLEY IN WATERCOLOUR (A25, `terrain-shader.md §5`), THE DEFAULT SINCE A58 AND ALWAYS SINCE D995 — Joe: *"this
        // is the default game state and players dont get the option"*. Its tick and A23's before/after slider are gone, and so
        // are the trees', the moving water's, the animals' and the berries' (*"those things stay on - just remove the options
        // from the settings"*): the map's own switches for those start on, and only the probes turn them off to compare.
        // Everything behind the watercolour is `VillageMap.Watercolour.cs`.
        _map.ShowWatercolour(true);

        // ⭐ THE NIGHT VIEW (A249, `night-view.md`; Joe: "a button toggle on the main screen … basically lights on/lights off"). One
        // tick: the strip's sun and moon and the key n press this, so there is one answer. Off by default.
        _nightTick = Tick(NightToggle);
        _nightTick.AddThemeFontSizeOverride("font_size", 12);
        _nightTick.Toggled += NightChanged;
        body.AddChild(_nightTick);
        _viewToggles.Add((NightToggle, "the night", _nightTick, () => _map.NightShown));

        // ⭐⭐ THE THREE PAINTED LAYERS, ONE SWITCH EACH (D340, Joe: *"i would like to be
        // able to toggle these overlays of the painted areas for trees, houses, and farms off in
        // the settings."*). **One each rather than a single "painted ground" tick was his call**,
        // and it is the right one: the three answer different questions and somebody quietening
        // the map may well want to keep one of them.
        // ⛔ **Each hides the wash AND the border.** Half a layer showing reads as a bug
        // rather than as a setting — and the border is the louder half, so hiding only the
        // fill would barely quieten anything.
        var homes = Tick("housing");
        homes.AddThemeFontSizeOverride("font_size", 12);
        homes.Toggled += on => _map.ShowResidentialLand(on);
        body.AddChild(homes);
        _viewToggles.Add(("housing", "ground marked for housing", homes, () => _map.ResidentialLandShown));

        var fields = Tick("work_ground");
        fields.AddThemeFontSizeOverride("font_size", 12);
        fields.Toggled += on => _map.ShowWorkGround(on);
        body.AddChild(fields);
        _viewToggles.Add(("work_ground", "ground a workplace claimed", fields, () => _map.WorkGroundShown));

        var marked = Tick("harvest");
        marked.AddThemeFontSizeOverride("font_size", 12);
        marked.Toggled += on => _map.ShowHarvestLand(on);
        body.AddChild(marked);
        _viewToggles.Add(("harvest", "ground marked for harvest", marked, () => _map.HarvestLandShown));

        // ⭐ WELL COVERAGE, THE PLAYER'S AND ONLY THE PLAYER'S (D1022, Joe: *"i just want the well coverage ring shown/hidden by
        // settings - it should be off by default and only the user should toggle it on."*). It was drawn by itself through a dry
        // year (D1011); now nothing but this tick draws it, and ticked it rings every standing well, any year.
        var wellReach = Tick(WellCoverageToggle);
        wellReach.AddThemeFontSizeOverride("font_size", 12);
        wellReach.Toggled += on => _map.ShowWellCoverage(on);
        body.AddChild(wellReach);
        _viewToggles.Add((WellCoverageToggle, "well coverage", wellReach, () => _map.WellCoverageShown));

        // ⭐ THE HEAP TAGS, THE PLAYER'S (A518, Joe: *"it's a settings toggle on/off for all of the 'resources on the ground' alerts"*):
        // the tags over the leaves that say what lies under them (A516). On by default, so a full store's overflow can be found.
        var heapTags = Tick(HeapTagsToggle);
        heapTags.AddThemeFontSizeOverride("font_size", 12);
        heapTags.Toggled += on => _map.ShowHeapTags(on);
        body.AddChild(heapTags);
        _viewToggles.Add((HeapTagsToggle, "heap tags", heapTags, () => _map.HeapTagsShown));

        // ⭐ THE ALERTS' SPEED (Joe, D578): every pop-up brings the village to 1×, and by default it stays there. The
        // player's own preference — under its own heading, not *How the village runs*, which is the village's rules.
        body.AddChild(Muted("Alerts"));
        var speedBack = Tick(AlertSpeedToggle);
        speedBack.AddThemeFontSizeOverride("font_size", 12);
        speedBack.Toggled += on => _alertsGiveTheSpeedBack = on;
        body.AddChild(speedBack);
        _viewToggles.Add((AlertSpeedToggle, "go back to my speed after an alert", speedBack, () => _alertsGiveTheSpeedBack));
        body.AddChild(Caption("Off: every alert slows the village to 1×, and it stays at 1× once you have read it."));
        AddTheAlertsCloseTick(body); // the oak's alerts close by themselves, its tick there alone (A597)

        // ⭐ THE WAY BACK FOR A SILENCED WARNING (the screens review, finding 6, D1288): "Tell me no more of this" could only be
        // unticked on the banner itself, before it went (D1223). Every kind told no more of, this game, a tick each — untick
        // to be told again. Rebuilt when Settings opens and when a banner's tick changes, never per frame.
        _silencedHeading = Caption("Told no more of, this game — untick one to have its banner again (it is always said in the log):");
        body.AddChild(_silencedHeading);
        _silencedList = new VBoxContainer();
        _silencedList.AddThemeConstantOverride("separation", 2);
        body.AddChild(_silencedList);

        // ⭐ THE SHARE-OUT SWITCH (Joe, 2026-09-03): *"give the user the option to toggle the
        // 'work share' function on/off."* Every three years the village tears every allocation
        // down and rebuilds it, which is how a fifteen-year woodcutter ends up pushing a cart —
        // and a player who has arranged their village on purpose is entitled to keep it.
        //
        // ⛔ UNDER ITS OWN HEADING, NOT WITH THE MARKERS. Everything above this line changes what
        // is DRAWN; this changes what the village DOES. Filing a rule among the view preferences
        // is how a player switches off a mechanic while believing they dimmed an icon.
        body.AddChild(Muted("How the village runs"));

        var share = new CheckBox
        {
            Text = "share the work out every few years",
            ButtonPressed = _loop.World.VillageSharesOutWork,
        };
        share.AddThemeFontSizeOverride("font_size", 12);
        share.Toggled += on => _loop.World.VillageSharesOutWork = on;
        body.AddChild(share);

        body.AddChild(Caption(
            "Off: nobody is moved between jobs unless you change a professions number. "
            + "Empty seats are still filled and a death is still answered."));

        // ⛔ Save is on the pause screen now (D516) — it sat here until the pause screen existed (Joe, D508). The
        // share-out tick above is saved with the village and set from it on a load.

        // ⭐ Every map tick is remembered (D504) — hooked here, once, off the registry, so a tick added
        // above is remembered the day it is written. ⛔ The share-out tick is NOT: it is the village's
        // (hashed), and goes with save/load (`settings-persistence.md §3`).
        foreach ((_, _, CheckBox box, _) in _viewToggles)
        {
            box.Toggled += _ => SettingsChanged();
        }

        // ⭐ THE OVERVIEW'S LEFTOVERS (D378). The seed and the audit log together, because they
        // are the two things you need to reproduce and explain a run: the seed says which world,
        // the log says what happened in it — and the build, which is the third (METHODOLOGY §5):
        // a bug report quoting a seed and a log is worth much less if nobody can say which build
        // produced them. The tick joined them here when it left the villagers bar — which is why it
        // does not belong on a bar the player reads every minute.
        // ⭐ FOLDED SHUT, FOR A BUG REPORT (the screens review, finding 21, D1288): a tick number, a seed and three paths were the
        // last thing on the player's Settings — code-speak, wanted only when something has gone wrong. One click shows them.
        var aboutTheRun = new VBoxContainer { Visible = false };
        var forABugReport = new Button { Text = "For a bug report ▸", Flat = true, Alignment = HorizontalAlignment.Left, ToggleMode = true };
        forABugReport.AddThemeFontSizeOverride("font_size", 12);
        forABugReport.TooltipText = "The build, the valley, the seed and where the logs are — what a bug report quotes";
        forABugReport.Toggled += on =>
        {
            aboutTheRun.Visible = on;
            forABugReport.Text = on ? "For a bug report ▾" : "For a bug report ▸";
        };
        body.AddChild(forABugReport);
        _seedLabel = Wrapped(Muted(TheRunLine(_loop.World)));
        aboutTheRun.AddChild(_seedLabel);
        aboutTheRun.AddChild(Wrapped(Muted(_settingsPath is null
            ? "settings: not read or written (the probe)"
            : $"settings: {_settingsPath}")));
        body.AddChild(aboutTheRun);

        // ⭐ The roadmap of goods not here yet went with W13 (`town-hall.md §12.7`): ale, medicine, health and cloth had all
        // shipped (W3, W6, W10), and coal was ruled out of a medieval valley (D1031) — every row it held was untrue.
    }

    /// <summary>Build, seed, tick, config and log — the line a bug report quotes.</summary>
    private string TheRunLine(SimWorld world) =>
        $"Kith {BuildVersion}   ·   valley {_shareCode}   ·   seed {world.Seed}   ·   tick {world.Tick}   ·   "
        + $"config: {_configSource}   ·   log: {_logPath}";

    /// <summary>
    /// Hide the furniture entirely, so the valley is the only thing on screen.
    /// </summary>
    /// <remarks>
    /// <b>The whole point of a generational village-builder is watching it</b> (§1.5, and D49's
    /// argument that a life is the unit that matters). Collapsing panels one at a time answers
    /// *"I want more room"*; this answers *"get out of the way, I am watching"*, and they are
    /// different wants. The control bar goes too — there is nothing to press while you watch.
    /// </remarks>
    private void ToggleFurniture()
    {
        _furnitureShown = !_furnitureShown;
        foreach (PanelContainer panel in _panels)
        {
            panel.Visible = _furnitureShown;
        }
    }

    private bool _furnitureShown = true;

    /// <summary>Roll every panel up to its title, or open them all again.</summary>
    private void ToggleAllPanels()
    {
        // Open them all unless they are all already open, so one press always does something
        // rather than toggling half of them each way.
        bool open = _headers.Exists(header => !header.ButtonPressed);
        foreach (Button header in _headers)
        {
            header.ButtonPressed = open;
        }
    }

    /// <summary>The look of every floating panel: dark, bordered, readable over a lit map.</summary>
    /// <remarks>
    /// Nearly opaque rather than lightly tinted. A panel you can see the valley through is
    /// a panel whose text sits on grass one moment and on a roof the next, and the whole
    /// complaint that prompted this was that the information was hard to read.
    /// </remarks>
    /// <summary>
    /// How a panel is drawn — <b>see-through, and tight</b> (Joe, 2026-08-08).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe: <em>"They are HUGE and take up so much real estate. Let's make them smaller so I
    /// can see more of what's happening in the game."</em></b> Two of his three answers land
    /// here: the panels let the valley through now (0.93 → 0.72), and their padding is closer
    /// (10 → 6). Between them a panel costs attention rather than area, which is the point —
    /// this is a game you <em>watch</em>, and a panel that hides the thing it is describing is
    /// working against the reason it exists.
    /// </para>
    /// <para>
    /// <b>Not fully transparent, deliberately.</b> The village log is small text over a moving
    /// map, and legibility is the non-negotiable this whole layer serves (§1.1) — a panel you
    /// cannot read is worse than one that covers something.
    /// </para>
    /// </remarks>
    /// <summary>
    /// The panel background — <b>solid, except the control bar</b>.
    /// </summary>
    /// <remarks>
    /// ⭐ Joe, 2026-09-06: *"I want to remove the transparency from all panel backgrounds EXCEPT
    /// the build menu."* Every window is something you read; the valley showing through a table of
    /// numbers costs legibility and buys nothing. **The bar is the exception because it runs the
    /// width of the screen** — solid, it would wall off the bottom of the valley entirely.
    /// </remarks>
    private static StyleBox PanelSkin(float alpha = 1f) => UiLook.Panel(alpha);

    /// <summary>
    /// A label that wraps instead of running off the edge or ending in an ellipsis.
    /// </summary>
    /// <remarks>
    /// The opposite call from D54's, and only because the layout changed underneath it.
    /// Wrapping was refused then because a label whose height depends on the window width
    /// would move the map; inside a floating panel it moves nothing, so the sentence the
    /// game took the trouble to write can be read to the end.
    /// </remarks>
    /// <remarks>
    /// <para>
    /// <b>⭐ AND IT IS ALSO THE ANSWER TO D169, WHICH IS WORTH SAYING OUT LOUD:</b> this helper
    /// existed, did the right thing, and had been applied to five labels while <em>every
    /// sentence in the inspector</em> went into a bare <c>Label</c> inside an
    /// <see cref="HBoxContainer"/> — which is a minimum width, which is a column width, which
    /// is why Joe's map was a strip. **The fix was not a new idea; it was this one, reaching
    /// the panels that needed it.**
    /// </para>
    /// <para>
    /// The minimum is deliberately small and not zero: at zero a column could be squeezed to a
    /// sliver of one word per line, and a panel's own minimum width is the floor that is
    /// supposed to decide how narrow a column gets.
    /// </para>
    /// </remarks>
    private static Label Wrapped(Label label)
    {
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(WrappedTextMinWidth, 0);

        // Take the leftover width rather than only the minimum, so a sentence in a row that
        // has room uses it instead of wrapping early into a tall thin block.
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return label;
    }

    /// <summary>How narrow a wrapped sentence may be asked to get.</summary>
    private const float WrappedTextMinWidth = 120f;

    /// <summary>Show the sim's own warning — in the village log, since D396.</summary>
    private void Warn(PlacementVerdict verdict)
    {
        if (verdict.HasWarning)
        {
            SayInTheLog(verdict.Warning);
        }
    }

    /// <summary>A refusal or a warning, said once while it repeats — what the map's own sentences come through.</summary>
    private void SayInTheLog(string message) => SayInTheLog(message, everyTime: false);

    /// <summary>The last sentence <see cref="SayInTheLog(string, bool)"/> said, so a repeat is not said again.</summary>
    private string _lastSaidInTheLog = string.Empty;

    /// <summary>
    /// A refusal or a warning, said in the village log in the warning colour.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>Where the control bar's yellow line went (D396).</b> Placement refusals from the map,
    /// the sim's own verdicts (a limit below the floor, more hands than seats) and a tool's
    /// announce sentence all came to one label under the buttons that Joe asked to have removed.
    /// The log is the place the player already reads for what happened, it wraps, and it keeps
    /// the sentence after the moment — the label lost it on the next click.
    /// </para>
    /// <para>
    /// ⚠️ <b>Appended by the view, not narrated by the sim</b> — the precedent is
    /// <see cref="HaltTheVillage"/>. These are answers to the player's hand, not events in the
    /// village, so they are not hashed, not in the audit file and not replayable; the sim's own
    /// verdict sentences are still logged by the sim where it logs them. An empty message (the
    /// tool put down) says nothing. Guarded the way the old label was: a verdict from a
    /// professions row applied at construction arrives before the log exists.
    /// </para>
    /// <para>
    /// ⚠️ <b>Said once, not once per motion event.</b> The label overwrote itself, so a brush
    /// stroke re-sending its warning on every drag step and alt+wheel announcing the brush on
    /// every notch cost nothing; a log line each would be D42's click-farm in reverse. The same
    /// sentence twice running is said once.
    /// </para>
    /// </remarks>
    /// <param name="message">The sentence.</param>
    /// <param name="everyTime">
    /// ⭐ Said even when it repeats the last one (Joe's play note 8, D894): a save is an act, and each one answers the hand that
    /// made it — a second F5 in a season said nothing and looked as if it had not saved.
    /// </param>
    private void SayInTheLog(string message, bool everyTime)
    {
        if (message.Length == 0 || (!everyTime && message == _lastSaidInTheLog))
        {
            return;
        }

        _lastSaidInTheLog = message;

        if (_villageLog is null)
        {
            GD.Print($"[placement] {message}");
            return;
        }

        _villageLog.AppendText(
            $"[color=#{ColourOf(LogCategory.Warning).ToRgba32():x8}]{message.Replace("[", "[lb]", StringComparison.Ordinal)}[/color]\n");
    }

    /// <summary>What a kind of work is called on screen. Every value named (D108).</summary>
    /// <summary>What a kind of work is called on screen — <b>the one place that decides</b>.</summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THERE USED TO BE TWO OF THESE AND THEY DISAGREED</b> (found 2026-08-23, D188). This
    /// said **Gatherer** and **Vendor** while <see cref="TradeOf"/> said **forager** and
    /// **marketer** — the professions panel and the stock rows using one vocabulary, the roster
    /// beside every villager's name using the other. **The same job, two words, two panels**,
    /// which is D148's finding arriving in the UI.
    /// </para>
    /// <para>
    /// <b>It stopped being cosmetic when the skill line landed.</b> *"Sixteen years as a
    /// farmer"* sits directly under the roster entry that names the villager, so a third place
    /// had to agree with the other two — and two of the three did not.
    /// </para>
    /// <para>
    /// <b>Joe's call: *"forager and marketer win."*</b> <see cref="TradeOf"/> lower-cases this
    /// rather than keeping its own list, so there is now exactly one place a job is named.
    /// </para>
    /// </remarks>
    /// <remarks>
    /// ⛔⛔ <b>THIS WAS SIX NAMED ARMS AND A DEFAULT THAT THREW, AND IT IS THE SAME BUG AS
    /// <c>GoodsName</c> ONE PANEL OVER.</b> D108's every-value-named rule is right for a closed
    /// enum; `JobKind` has been open since D218 (*"a seventh trade has a slot here the day a
    /// modder adds one"*), so a seventh trade **crashed the professions panel on every frame** —
    /// measured when fishing shipped: the suite was 905 green and the game threw **3,609 times in
    /// two hundred ticks**, which is what a headless run is for.
    /// <para>
    /// ⭐ `JobsCatalog.NameOf` had the answer the whole time, and `jobs-catalog.md` already
    /// forbids the sim switching on a trade by name — the view had simply never been held to it.
    /// </para>
    /// </remarks>
    private static string ProfessionName(SimWorld world, JobKind kind)
    {
        string name = world.JobsCatalog.NameOf(kind);
        return name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];
    }


    /// <summary>The Food heading's ⚠ when the food limits would stop births (D409).</summary>
    private Label? _foodCeiling;

    /// <summary>Four cells for one good's limit; the first returned, for its group's heading (D1272).</summary>
    /// <remarks>
    /// The controls are unchanged from the two-line rows this replaced — same <c>SpinBox</c>, same
    /// defaults, same <c>SetStockLimit</c> call, same clear button. **Only the layout moved.**
    /// </remarks>
    private Control AddStockLimitRow(GridContainer table, Goods goods)
    {
        Control chip = UiIcons.Or("goods", _loop.World.GoodsCatalog.NameOf(goods), () => Chip(ChipColour(goods)));
        Label name = Body(GoodsName(_loop.World, goods));

        // ⭐ 7E (`wild-split.md §5.4`): a row that holds goods counted as it says so — the name stays short for the panel's width.
        if (_loop.World.GoodsCatalog.HeldWith(goods).Count > 1)
        {
            name.TooltipText = $"Counts {_loop.World.LimitRowNameOf(goods)} together — one limit for them all.";
            name.MouseFilter = MouseFilterEnum.Stop;
        }

        table.AddChild(chip);
        table.AddChild(name);

        // ⛔⛔ THE PANEL NO LONGER HAS NUMBERS OF ITS OWN (D409). It set food 2000, firewood 400 and
        // 200 for the rest into the sim the moment it was built — so the game Joe played always
        // had limits and no test or measurement ever did, and the firewood branch that measured
        // fine headless left nobody alive in his game. The starting limits live in
        // `data/sim.config.json` now and the sim holds them from the first tick; this row shows
        // and edits what the sim holds. Joe: *"synced with and regulated by the stock limit panel."*
        int? starts = _loop.World.StockLimits.For(goods);

        var amount = new SpinBox
        {
            MinValue = 0,
            MaxValue = 100_000,
            Step = 10,
            Editable = true,
            CustomMinimumSize = new Vector2(74, 0),
        };
        amount.SetValueNoSignal(starts ?? 0);
        UiLook.Figures(amount.GetLineEdit());

        var clear = new Button { Text = "clear", Flat = true, Disabled = starts is null };

        void Set(int? limit)
        {
            clear.Disabled = limit is null;
            Warn(_loop.World.SetStockLimit(goods, limit));
        }

        amount.ValueChanged += _ => Set((int)amount.Value);
        clear.Pressed += () => Set(null);

        table.AddChild(amount);
        table.AddChild(clear);

        // ⭐ Hidden whole while the village does not know the good (D502); a limit already set still holds.
        _goodRows.Add((goods, new Control[] { chip, name, amount, clear }));
        return chip;
    }

    /// <summary>
    /// Two live cells per trade — <b>the max, and the notes</b>.
    /// </summary>
    /// <remarks>
    /// ⚠️ The seat count needs its own readout now that it lives in the ASSIGNED / MAX cell
    /// rather than inside the sentence: seats change as buildings go up and come down, so it
    /// cannot be written once at construction.
    /// </remarks>
    private readonly List<(JobKind Kind, Label Seats, Label Name)> _professionReadouts = new();

    /// <summary>Each trade's three cells — glyph, name, stepper — so a row not yet learned can be hidden whole (D460).</summary>
    private readonly List<(JobKind Kind, Control[] Cells)> _professionRows = new();

    /// <summary>The trade name's column, wide enough for "Woodcutter ⚠" and no wider for anything (D374).</summary>
    private const float ProfessionNameWidth = 110f;

    private Label _ableAdultsReadout = null!;

    /// <summary>The top bar's count of children at school (D817).</summary>
    private Label _inSchoolCell = null!;

    private Label _laborerReadout = null!;

    /// <summary>What a laborer is — the tooltip on <i>Laborers: n</i> (D816; it was a caption under the counts).</summary>
    internal const string LaborersAre = "Laborers are the spare hands: clearing ground, hauling and tidying, and nobody's trade yet.";

    /// <summary>The Professions window's contents — visible exactly when the window is unfolded (the probe asks).</summary>
    private VBoxContainer _professionsBody = null!;

    /// <summary>How many people are actually on this kind of work right now.</summary>
    /// <summary>
    /// Probe <c>market stall:</c> (W14, `market-stand.md §5.5`) — the stall is not offered at the founding (it is learned by the
    /// long walk); posed learned in the view only (never in the sim) it is, on the Storage tab; it draws in the market's tone,
    /// not a modder's grey; and the founding's professions row says no stall. Put back after.
    /// </summary>
    private string TheMarketStallWaitsForTheLongWalk()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        if (world.IsUnlocked(BuildingKind.MarketStall) || EarnedYet(BuildingKind.MarketStall))
        {
            faults.Add("the founding offers a stall nobody has walked for");
        }

        if (_marketStallButton is null)
        {
            faults.Add("the bar has no stall button");
        }

        bool was = _marketStallKnown;
        _marketStallKnown = true;
        RefreshTheStrip();
        if (!EarnedYet(BuildingKind.MarketStall))
        {
            faults.Add("posed learned, the stall is still not offered");
        }

        _marketStallKnown = was;
        RefreshTheStrip();

        if (BuildingGlyph.ColourOf(BuildingKind.MarketStall) != VillageMap.MarketTone)
        {
            faults.Add("the stall's glyph is not in the market's tone");
        }

        if (StallKeepersAndSeats(world) != (0, 0))
        {
            faults.Add("the founding counts a stall's keeper");
        }

        return faults.Count == 0
            ? "[widths] market stall: ✅ not offered at the founding, offered once learned (posed in the view), in the market's tone, no stall keeper counted"
            : $"[widths] market stall: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>The marketers at market stalls and the stalls' seats (W14) — counted within the professions number (D860).</summary>
    private static (int Working, int Seats) StallKeepersAndSeats(SimWorld world)
    {
        int working = 0;
        int seats = 0;
        foreach (Workplace workplace in world.Workplaces)
        {
            if (workplace.Kind == JobKind.Marketer && !workplace.IsSite && world.BuildingKindOf(workplace) == BuildingKind.MarketStall)
            {
                working += workplace.WorkerIds.Count;
                seats += workplace.Places;
            }
        }

        return (working, seats);
    }

    private static int WorkingAt(SimWorld world, JobKind kind)
    {
        int count = 0;
        foreach (Workplace workplace in world.Workplaces)
        {
            if (workplace.Kind == kind)
            {
                count += workplace.WorkerIds.Count;
            }
        }

        return count;
    }

    /// <summary>How many places there are to be on it — the "of N" in Joe's screenshot.</summary>
    private static int SeatsFor(SimWorld world, JobKind kind)
    {
        int seats = 0;
        foreach (Workplace workplace in world.Workplaces)
        {
            if (workplace.Kind == kind)
            {
                // ⛔ `Places`, NOT `Capacity` (2026-09-01). `Places` is `StaffingOverride ?? Capacity`
            // — what `IsFull` and the allocator both use — so counting `Capacity` here had the
            // professions row describing a rule that is not in force: turn a 2-seat hut down to
            // one and the inspector said *"1 of 1 places filled"* while this column said
            // *"1 working of 2 seats"*, eight pixels apart.
            seats += workplace.Places;
            }
        }

        return seats;
    }

    /// <summary>A villager's trade, for the roster. What they are, not where they are.</summary>
    /// <summary>The same names as <see cref="ProfessionName"/>, in the roster's register.</summary>
    /// <remarks>
    /// <b>⛔ IT USED TO KEEP ITS OWN LIST, AND THE TWO DRIFTED</b> (D188) — this said *forager*
    /// and *marketer* where <see cref="ProfessionName"/> said *Gatherer* and *Vendor*. **One
    /// place names a job now**; this only lower-cases it, because the roster reads
    /// *"Hattie, 39 (adult) — farmer"* mid-sentence while the professions panel heads a column.
    /// Two registers of one vocabulary is fine; two vocabularies is what was not.
    /// </remarks>
    private string TradeOf(Villager villager)
    {
        Workplace? job = _loop.World.FindWorkplace(villager.WorkplaceId);
        return job is null ? "working" : ProfessionName(_loop.World, job.Kind).ToLowerInvariant();
    }

    /// <summary>What a good is called on screen.</summary>
    /// <remarks>
    /// <b>Every value named, and the default throws</b> (D108's rule). This used to fall back
    /// to <c>goods.ToString()</c>, which was harmless while three goods had limits and became
    /// load-bearing the moment the overview listed all six — a new good would have shown up
    /// under its enum spelling, which is the version of a name nobody chose.
    /// </remarks>
    /// <summary>
    /// What a good is called on screen — <b>asked of the catalogue, capitalised for a heading</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>THIS WAS SIX NAMED ARMS AND A DEFAULT THAT THREW</b>, on D108's rule that every
    /// value be named. That rule is right for a <em>closed</em> enum and wrong here: `Goods` has
    /// been open since D210 (*"a seventh good is held, hashed and carried like any other"*), so
    /// **the first good a modder added would crash the overview panel** the moment it was drawn —
    /// and `GoodsCatalog.NameOf` had the answer the whole time. `goods-catalog.md §2.1` forbids the
    /// sim switching on a good by name; the view had simply never been held to it.
    /// </para>
    /// <para>
    /// ⭐ Capitalisation is the view's business, not the catalogue's. The row holds *"produce"*
    /// because that is the word the village uses in a sentence (*"12 food"*); a table heading
    /// wants *"Produce"*. **One word, two presentations, and the row keeps the word.**
    /// </para>
    /// </remarks>
    private static string GoodsName(SimWorld world, Goods goods)
    {
        string name = world.GoodsCatalog.ShownNameOf(goods); // W10, call 10: "Leather coats" beside "Wool coats"; the icon keeps the name
        return name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];
    }

    // ---------------------------------------------------------------
    //  The build bar (`specs/build-bar.md`)
    // ---------------------------------------------------------------

    /// <summary>Which kind of act the strip is showing.</summary>
    /// <remarks>
    /// ⭐ <b>Three tabs and more than three brushes</b>, and the strays are placed by what the
    /// player is <em>doing</em> rather than by growing the tab row (Joe, 2026-09-06). The land
    /// brush and Move are things you add, so they are BUILD; taking land back and emptying a
    /// store are things you undo, so they are REMOVAL.
    /// ⚠️ <b>Move and Empty were this spec's reading rather than his word</b> —
    /// `specs/build-bar.md §8.1`.
    /// </remarks>
    private enum BuildTab
    {
        Build,
        Removal,
        Harvest,
    }

    /// <summary>
    /// What kind of thing a building is, <b>for the player</b>.
    /// </summary>
    /// <remarks>
    /// ⛔⛔ <b>THIS IS A VIEW ENUM AND IT MUST STAY ONE.</b> `buildings-catalog.md §8.1` settled
    /// it: the category is <em>"a column the sim does not want — it is presentation, and putting
    /// it on the row would be the sim carrying the view's vocabulary."</em> The catalogue answers
    /// what a building <em>costs</em>, <em>stores</em> and <em>employs</em>; which shelf of a menu
    /// it belongs on is nobody's business but this bar's.
    /// </remarks>
    private enum BuildCategory
    {
        Works,
        Food,
        Resources,
        Storage,
        Knowledge,
        Civic,
        Homes,

        /// <summary>
        /// A building this view has never heard of — a modder's, or a built-in added since.
        /// </summary>
        /// <remarks>
        /// ⭐ <b>This is `buildings-catalog.md §8.2`'s recorded cheap option, arriving inside the
        /// catalogue-driven answer rather than instead of it.</b> Built-ins keep their hand-placed
        /// grouping and ordering; <b>anything past them appears automatically here</b>, with a
        /// drawn mark and a name, on the day it has a row. D223's deferral is what this closes,
        /// and D221's hole — <em>a feature the player cannot reach does not exist</em> — with it.
        /// </remarks>
        Other,
    }

    /// <summary>A flow row with the bar's spacing. Never an <c>HBoxContainer</c>.</summary>
    /// <remarks>
    /// ⛔ <b>An <c>HBoxContainer</c> has no way to fail gracefully</b> (D242): it has one line, and
    /// children that do not fit simply leave the screen — <em>"Pause"</em> clipped to <em>"use"</em>
    /// on the left edge and <em>"Cancel"</em> half off the right. A flow container puts the
    /// overflow on a second row. <b>This bar grows by a whole category twice in a normal game</b>,
    /// when the village learns to write and when its founders die, so it will need that.
    /// ⚠️ Flow containers take <c>h_separation</c>/<c>v_separation</c>; the plain <c>separation</c>
    /// an <c>HBoxContainer</c> uses is silently ignored.
    /// </remarks>
    private static HFlowContainer FlowRow()
    {
        var row = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("h_separation", 6);
        row.AddThemeConstantOverride("v_separation", 4);
        return row;
    }

    /// <summary>A catalogue name, as a button reads it.</summary>
    /// <remarks>
    /// The catalogue holds <em>"forager's hut"</em> because that is how a sentence says it. A
    /// button starts its own sentence, so it gets the capital — and <b>only the capital</b>: the
    /// word itself is never restated here, which is what D240 cost a year of the bar saying
    /// <em>"gatherer's hut"</em> under a roster that said <em>forager</em>.
    /// </remarks>
    private static string Titled(string name) =>
        name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];

    /// <summary>
    /// Every button the bar will ever show, built once from the <b>catalogue</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐⭐ <b>THIS IS WHAT D223 DEFERRED AND `buildings-catalog.md §8.2` SAID TO DECIDE HERE.</b>
    /// The bar was ten hand-written <c>BuildButton("Granary", BuildingKind.Granary)</c> calls in
    /// four groups, and §8.2's own words are that this <em>"does not scale to 45 buildings
    /// whatever the data model underneath says … the menu wants a redesign when the content
    /// lands, and THAT is the moment to decide whether it reads from the catalogue."</em> This is
    /// that moment, and Joe's call is that it does.
    /// </para>
    /// <para>
    /// ⛔ <b>The house is the one row skipped.</b> A house is placed by the land brush and never
    /// by a button (D42, D102) — the village decides which tiles and when, and the player decides
    /// where it <em>may</em>. Everything else in the catalogue gets a button, including a row that
    /// did not exist when this code was written.
    /// </para>
    /// <para>
    /// ⚠️ <b>The names come from the catalogue too</b>, which is the half that is a bug fix rather
    /// than a feature: D240 found the bar still saying <em>"gatherer's hut"</em> a year after the
    /// trade became <em>forager</em>, because the bar held its own copy of every word.
    /// </para>
    /// </remarks>
    private void BuildTheStrip()
    {
        BuildingsCatalog catalogue = _loop.World.BuildingsCatalog;

        for (int id = 0; id < catalogue.Count; id++)
        {
            var kind = (BuildingKind)id;
            // ⭐ Nor a pasture's fence (D598): it is put up from its barn's card, round the ground the barn was given.
            // ⭐ Nor a retired row (D1232, the medium cemetery): kept for the ones standing, never placed again.
            if (!catalogue.Has(id) || catalogue[kind]?.HouseCapacity > 0 || catalogue[kind]?.EnclosesPasture == true
                || catalogue[kind]?.Retired == true)
            {
                // Every house is the brush's — the cabin, the cottage and the manor (D719); a retired id (D571) has no row to make a button of.
                continue;
            }

            // ⚠️ ASKED OF THE VALUE, NOT OF A RANGE. `BuildingKind` is appended to and never
            // renumbered, so a hand-written `id <= (int)BuildingKind.HunterLodge` would go stale
            // the day a fifteenth built-in lands — quietly, by drawing it as a modder's square.
            bool known = System.Enum.IsDefined(kind);
            BuildingKind captured = kind;

            // ⭐ A CARD, ITS NAME OVER ITS PAINTING (`build-cards.md §2.1`, D971) — the strip's button still, so every light,
            // tint, star and new mark below reaches it as it reached the icon button.
            // ⭐ A road is staked along the worn paths with the paving brush (W9), never placed as a building.
            System.Action act = catalogue[kind]?.Paves > 0 ? () => _map.BeginPaving(captured, 1) : () => _map.BeginBuilding(captured);
            Button button = CardButton(Titled(catalogue.NameOf(kind)), kind, known, act);

            if (kind == BuildingKind.Library)
            {
                _libraryButton = button;
            }
            else if (kind == BuildingKind.GreatLibrary)
            {
                _greatLibraryButton = button;
            }
            else if (kind == BuildingKind.Fountain)
            {
                _fountainButton = button;
            }
            else if (kind == BuildingKind.ShiningRock)
            {
                _shiningRockButton = button;
            }
            else if (kind == BuildingKind.TownHall)
            {
                _townHallButton = button;
            }
            else if (kind == BuildingKind.Quarry)
            {
                _quarryButton = button;
            }
            else if (kind == BuildingKind.Mine)
            {
                _mineButton = button;
            }
            else if (kind == BuildingKind.Smithy)
            {
                _smithyButton = button;
            }
            else if (kind == BuildingKind.Mill)
            {
                _millButton = button;
            }
            else if (kind == BuildingKind.Bakery)
            {
                _bakeryButton = button;
            }
            else if (kind == BuildingKind.TailorShop)
            {
                _tailorButton = button;
            }
            else if (kind == BuildingKind.Workshop)
            {
                _workshopButton = button;
            }
            else if (kind == BuildingKind.School)
            {
                _schoolButton = button;
            }
            else if (kind == BuildingKind.Brewery)
            {
                _breweryButton = button;
            }
            else if (kind == BuildingKind.Tavern)
            {
                _tavernButton = button;
            }
            else if (kind == BuildingKind.Chapel)
            {
                _chapelButton = button;
            }
            else if (kind == BuildingKind.Church)
            {
                _churchButton = button;
            }
            else if (kind == BuildingKind.Orchard)
            {
                _orchardButton = button;
            }
            else if (kind == BuildingKind.Apiary)
            {
                _apiaryButton = button;
            }
            else if (kind == BuildingKind.HerbalistsHut)
            {
                _herbalistsHutButton = button;
            }
            else if (kind == BuildingKind.Infirmary)
            {
                _infirmaryButton = button;
            }
            else if (kind == BuildingKind.Creamery)
            {
                _creameryButton = button;
            }
            else if (kind == BuildingKind.Smokehouse)
            {
                _smokehouseButton = button;
            }
            else if (kind == BuildingKind.Sawpit)
            {
                _sawpitButton = button;
            }
            else if (kind == BuildingKind.MasonsYard)
            {
                _masonsYardButton = button;
            }
            else if (kind == BuildingKind.ClayPit)
            {
                _clayPitButton = button;
            }
            else if (kind == BuildingKind.Kiln)
            {
                _kilnButton = button;
            }
            else if (kind == BuildingKind.MarketStall)
            {
                _marketStallButton = button;
            }
            else if (kind == BuildingKind.CemeterySmall)
            {
                _smallCemeteryButton = button;
            }
            else if (kind == BuildingKind.CemeteryLarge)
            {
                _largeCemeteryButton = button;
            }
            else if (kind == BuildingKind.Bridge)
            {
                _bridgeButton = button;
            }
            else if (kind == BuildingKind.StoneBridge)
            {
                _stoneBridgeButton = button;
            }
            else if (kind == BuildingKind.GravelRoad)
            {
                _gravelRoadButton = button;
            }
            else if (kind == BuildingKind.CobbledRoad)
            {
                _cobbledRoadButton = button;
            }

            _strip.Add((BuildTab.Build, CategoryOf(kind, known), button, kind, null));
            _stripRow.AddChild(button);
        }

        // The brush (D42). Its own category because it is a different kind of decision: the
        // others place one thing, this says where a whole neighbourhood may grow — and the
        // village decides which tiles, and when, and whether at all.
        Add(BuildTab.Build, BuildCategory.Homes, "Paint land", ToolMark.PaintLand,
            () => _map.BeginPainting(1));

        // ⭐ BUILD HOMES AS (`house-tiers.md §4.5`, §6, D721): one village-wide choice beside the brush — the cabin always,
        // the cottage and the manor as the family tree teaches them, the chosen one lit. ⚠️ NOT IN `_strip`: they are a
        // setting, not a tool, and the strip's lit button is the hand's (the `hints:` probe reads the last one pressed).
        foreach ((BuildingKind kind, string label) in new[]
        {
            (BuildingKind.Home, "Cabins"), (BuildingKind.Cottage, "Cottages"), (BuildingKind.Manor, "Manors"),
        })
        {
            if (!catalogue.Has((int)kind))
            {
                continue;
            }

            BuildingKind captured = kind;
            // A card too (D971): the house, the stone cottage and the manor are three of the paintings.
            Button button = CardButton(label, kind, true, () => ChooseHomesAs(captured));
            _homesAs.Add((kind, button));
            _stripRow.AddChild(button);
        }

        // ⭐ REBUILD OLDER HOMES (`house-tiers.md §4.5`, D723; Joe: *"the user should have the option to disable automatic
        // house tier upgrades"*): ticked, the builders rebuild the standing houses below the choice; unticked, new homes are
        // still raised at it and nothing standing is touched. Shown once a house above the cabin is learned.
        _rebuildOlder = new CheckBox
        {
            Text = "Rebuild older homes",
            ButtonPressed = true,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            TooltipText = "Ticked, the builders rebuild the older houses as the chosen kind, one at a time when nothing else is "
                + "waiting. Unticked, new homes are still built as the chosen kind and nothing standing is touched. A house "
                + "can be kept as it is from its own card.",
        };
        _rebuildOlder.Toggled += on =>
        {
            _loop.World.SetRebuildsOlderHomes(on);
            RelightTheStrip();
        };
        _stripRow.AddChild(_rebuildOlder);

        // ⛔ MOVE AND EMPTY SHIP WITH THE SIM FEATURES THEY DRIVE, and their absence is what Joe
        // hit: *"I don't see anything in the UI that allows me to move a building?"* and *"no
        // option to 'empty' to another storage building."* **Both had been built and neither was
        // reachable.** *Placeable is not reachable, and neither is relocatable.*
        Add(BuildTab.Build, BuildCategory.Works, "Move", ToolMark.Move, () => _map.BeginMoving());

        Add(BuildTab.Removal, BuildCategory.Works, "Demolish", ToolMark.Demolish,
            () => _map.BeginDemolishing());
        // ⛔ TAKE BACK WENT (Joe, D1000: *"remove the 'take back' brush. its redundant."*) — a right-click with Paint land's
        // brush takes land back (D327), and Demolish pulls a house down.
        Add(BuildTab.Removal, BuildCategory.Storage, "Empty", ToolMark.Empty,
            () => _map.BeginEmptying());

        // ⭐ TAKE UP ROAD (W9, S7, assumed overnight): the stone comes up at once and some of it goes back to store. Beside
        // Demolish, because it pulls down what the builders laid — and only once a road can be laid at all.
        if (catalogue.Has((int)BuildingKind.GravelRoad))
        {
            Add(BuildTab.Removal, BuildCategory.Works, "Take up road", ToolMark.TakeUpRoad, () => _map.BeginTakingUpRoad());
        }

        // ⭐ THE RED BRUSH (D494, Joe: *"a red (destructive) brush"*) — on Removal, because it takes
        // things away and keeps nothing; harvest is the tab for taking and keeping.
        Add(BuildTab.Removal, BuildCategory.Resources, "Destroy", ToolMark.Destroy,
            () => _map.BeginDestroying(1));

        foreach ((string Label, HarvestBrush Mode, ToolMark Mark) entry in new[]
        {
            ("Trees", HarvestBrush.Trees, ToolMark.HarvestTrees),
            ("Stone", HarvestBrush.Stone, ToolMark.HarvestStone),
            ("Iron", HarvestBrush.Iron, ToolMark.HarvestIron),
            ("All", HarvestBrush.Everything, ToolMark.HarvestAll),
        })
        {
            HarvestBrush mode = entry.Mode;
            Add(BuildTab.Harvest, BuildCategory.Resources, entry.Label, entry.Mark,
                () => _map.BeginHarvesting(mode, 1));
        }

        Add(BuildTab.Harvest, BuildCategory.Resources, "Unmark", ToolMark.Unmark,
            () => _map.BeginHarvesting(HarvestBrush.Everything, -1));

        void Add(BuildTab tab, BuildCategory category, string label, ToolMark mark, System.Action act)
        {
            Button button = StripButton(label, UiIcons.Or("tools", mark.ToString(), () => new ToolGlyph(mark)), act);
            _strip.Add((tab, category, button, null, mark));
            _stripRow.AddChild(button);
        }
    }

    /// <summary>The player chose what the village builds its homes as — refused in words above what is learned (D721).</summary>
    private void ChooseHomesAs(BuildingKind dwelling)
    {
        if (_loop.World.SetHomesBuiltAs(dwelling) is string refused)
        {
            SayInTheLog(refused);
        }

        RelightTheStrip();
    }

    /// <summary>What a <i>Build homes as</i> button does, in words (`house-tiers.md §6`) — the rows' own numbers.</summary>
    private string HomesAsTooltip(BuildingKind dwelling)
    {
        BuildingsCatalog catalogue = _loop.World.BuildingsCatalog;
        int cabin = catalogue[BuildingKind.Home]?.WinterFirewood ?? 0;
        if (dwelling == BuildingKind.Home)
        {
            return $"Build homes as: Cabin. New homes are built as wooden cabins, which burn {cabin} firewood a winter, and "
                + "no house is rebuilt.";
        }

        BuildingRow? row = catalogue[dwelling];
        string lower = dwelling == BuildingKind.Manor ? "the cabins and cottages" : "the cabins";
        string name = row?.Name ?? "house";
        return $"Build homes as: {(dwelling == BuildingKind.Manor ? "Manor" : "Cottage")}. New homes are built as {name}s, and "
            + $"while Rebuild older homes is ticked the builders rebuild {lower} one at a time when nothing else is waiting. "
            + $"{Capitalise(SimWorld.WithArticle(name))} burns {row?.WinterFirewood} firewood a winter where a cabin burns {cabin}.";
    }

    /// <summary>One button on the strip: a drawn mark over its word.</summary>
    /// <remarks>
    /// ⭐ <b>THE WORD STAYS.</b> §1.1 is the hardest non-negotiable and an icon-only strip is a
    /// memory test — the player would learn nine shapes or hover nine times. The mark is drawn
    /// inside the button rather than beside it, so <b>the whole button is the click target</b>
    /// and the mark is not a decoration you can miss.
    /// ⚠️ The mark is anchored to the button's top centre by hand: a <c>Button</c> is not a
    /// container, so nothing lays its children out, which is exactly what makes the position
    /// predictable at every UI scale.
    /// </remarks>
    private static Button StripButton(string label, Control mark, System.Action act)
    {
        var button = new Button
        {
            Text = label,
            Alignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(0, 48),

            // ⭐ TOGGLE MODE SO THE HELD BUTTON CAN BE LIT WITHOUT TOUCHING `Modulate`. The
            // library and the town hall already use `Modulate` to say *"this is the gift"*, and
            // two meanings in one channel is how a highlight stops meaning anything.
            ToggleMode = true,
        };

        mark.AnchorLeft = 0.5f;
        mark.AnchorRight = 0.5f;
        mark.AnchorTop = 0f;
        mark.AnchorBottom = 0f;
        // ⭐ A painted icon is the button's own icon, laid out over the label by the button (A111) — a 20 px picture
        // placed by hand ran into the label's capitals. A glyph keeps its hand placement.
        if (mark is UiIcon icon)
        {
            icon.ShowOn(button);
            button.Pressed += act;
            return button;
        }

        mark.OffsetLeft = -7f;
        mark.OffsetRight = 7f;
        mark.OffsetTop = 4f;
        mark.OffsetBottom = 18f;
        button.AddChild(mark);

        button.Pressed += act;
        return button;
    }

    /// <summary>Which shelf of the menu a building belongs on. <b>View vocabulary only.</b></summary>
    private static BuildCategory CategoryOf(BuildingKind kind, bool known) => !known
        ? BuildCategory.Other
        : kind switch
        {
            // Works first, because it is first in the game (D108): nothing anywhere on this
            // strip is ever raised without a builder's hut. The group will hold roads, bridges
            // and fences when the builder gets them (`professions.md §4`).
            BuildingKind.BuilderHut => BuildCategory.Works,

            // The smithy beside it (D391): the second building whose product is for every trade.
            BuildingKind.Smithy => BuildCategory.Works,

            // The workshop beside the smithy (D678, `workshop-and-the-carpenter.md §6`): a workshop makes things, so it sits
            // with the smithy under Works where the tailor's shop, a shop, went to Resources (Joe, D665).
            BuildingKind.Workshop => BuildCategory.Works,

            // The tailor's shop under Resources (Joe, D665: *"move the tailor from the works menu into the resources"*),
            // beside the quarry and the mine it was first filed with the smithy against (D662).
            BuildingKind.TailorShop => BuildCategory.Resources,

            // ⭐ The materials (7H, `materials.md §4`): the clay pit and the kiln under Works, with the smithy and the workshop that make
            // things — and the sawpit and the mason's yard with them since D1296 (Joe, the screens review's finding 20: *"use the rule for
            // the sawpit and mason's yard, but leave the tailor where i put it"*). The rule: Resources is where a good comes from the land,
            // Works is where one good is made into another. They sat under Resources beside the woodcutter and the quarry whose logs and
            // stone they work. ⭐ The clay pit, which digs clay out of the bank with no input, goes the other way under the same rule: to
            // Resources with the quarry and the mine since D1302 (Joe: *"move it"*); the kiln, which fires it, stays here.
            BuildingKind.Sawpit or BuildingKind.MasonsYard => BuildCategory.Works,
            BuildingKind.Kiln => BuildCategory.Works,
            BuildingKind.ClayPit => BuildCategory.Resources,

            // ⭐ And the bridges, which this group was named for (D546) — the builder's work on the land.
            BuildingKind.Bridge or BuildingKind.StoneBridge => BuildCategory.Works,

            // ⭐ And the roads beside them (D1098, Joe: *"put gravel and cobbled roads in works please"*): they sat alone on Other,
            // the shelf for what this switch does not know, so Other is a modder's shelf again and the builder's work is in one place.
            BuildingKind.GravelRoad or BuildingKind.CobbledRoad => BuildCategory.Works,

            // The mill and the bakery beside the farm they turn the wheat of (D522).
            // The barn with them (D596): a herd is meat, kept on its pasture as a field is.
            BuildingKind.GathererHut or BuildingKind.Farmhouse
                or BuildingKind.FishingHut or BuildingKind.HunterLodge
                or BuildingKind.Mill or BuildingKind.Bakery or BuildingKind.Barn => BuildCategory.Food,

            // ⭐ The holding pen beside the barn (`holding-pen.md §5.10`): where beasts wait for one.
            BuildingKind.Pen => BuildCategory.Food,

            // ⭐ The orchard and the apiary beside the farm (7C): fruit and honey are food, and the bees are the fields'.
            BuildingKind.Orchard or BuildingKind.Apiary => BuildCategory.Food,

            // ⭐ The brewery beside the mill and the oven (W3): barley in, ale out — a food chain's workshop.
            BuildingKind.Brewery => BuildCategory.Food,

            // ⭐ The kitchen beside them (7G): milk to cheese, meat and fish smoked — the food chain's workshops.
            BuildingKind.Creamery or BuildingKind.Smokehouse => BuildCategory.Food,

            BuildingKind.ForesterHut or BuildingKind.WoodcutterHut
                or BuildingKind.Quarry or BuildingKind.Mine => BuildCategory.Resources,

            // The pile leads its group because it leads the game (D76): it costs nothing but
            // the ground, and a village with nowhere to put things cannot begin.
            // ⭐ And the post beside the market (D596): both are where goods go to leave the stores.
            BuildingKind.Pile or BuildingKind.Granary or BuildingKind.Warehouse
                or BuildingKind.Market or BuildingKind.MarketStall or BuildingKind.TradingPost => BuildCategory.Storage,

            // ⭐ ITS OWN GROUP, BECAUSE IT IS ITS OWN KIND OF DECISION (Phase 4). Everything else
            // here is about producing or keeping goods; a library keeps *techniques*, and it is
            // the first building the village raises for a reason other than eating.
            BuildingKind.Library => BuildCategory.Knowledge,
            BuildingKind.GreatLibrary => BuildCategory.Knowledge,

            // The school beside the library that teaches it (D755): what it keeps is what the young know.
            BuildingKind.School => BuildCategory.Knowledge,

            // The hall is not a knowledge building with extras, and putting it under Knowledge
            // would say the opposite of what D251 settled.
            BuildingKind.TownHall => BuildCategory.Civic,

            // ⭐ The tavern with the hall (W3): where the village spends an evening — a civic building, not a trade's.
            BuildingKind.Tavern => BuildCategory.Civic,

            // ⭐ The chapel and the church with the hall (7B): where the village mourns its dead, as the cemetery keeps them.
            BuildingKind.Chapel or BuildingKind.Church => BuildCategory.Civic,

            // ⭐ The herbalist's hut with the hall (W6 piece 2): the village's care for its sick, as the cemetery is its memory.
            BuildingKind.HerbalistsHut => BuildCategory.Civic,

            // ⭐ And the infirmary beside it (W6 piece 3): the village's care for its sick, a bigger house of it.
            BuildingKind.Infirmary => BuildCategory.Civic,

            // ⭐ The cemeteries with the hall (W4, `cemetery.md §5.2`): the village's memory, not a trade's building.
            BuildingKind.CemeterySmall or BuildingKind.CemeteryMedium or BuildingKind.CemeteryLarge => BuildCategory.Civic,

            // ⭐ The well with the hall (A376, Joe: "Yes, Civic"): it sat with the homes (D427), but since drought (W8) it waters
            // the fields as well as the households — the village's shared water, as the hall is its shared roof. So Civic is
            // shown from the founding, the well alone in it until the hall, the tavern, the herbalist or a cemetery joins it.
            BuildingKind.Well => BuildCategory.Civic,

            // ⭐ The tier-2 gifts with the hall (W12): the village's middle, and its monument.
            BuildingKind.Fountain or BuildingKind.ShiningRock => BuildCategory.Civic,

            _ => BuildCategory.Other,
        };

    /// <summary>
    /// Show what the tab and the chip ask for, and light what the player is holding.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>A BUILDING THE VILLAGE HAS NOT EARNED IS NOT ON THE STRIP AT ALL.</b> Joe, from play:
    /// <em>"the library is in the UI from the beginning — shouldn't it show up once gifted?"</em>
    /// <b>A button you have been looking at for eighteen years is not a surprise when it
    /// unlocks</b>, and the same is true of the hall at year sixty (D252).
    /// </remarks>
    private void RefreshTheStrip()
    {
        // ⭐ THE FLYOUT SHOWS ONE CATEGORY'S BUILDINGS, OR REMOVE'S OR HARVEST'S TOOLS (hud.md §8, D879): `_tab` and
        // `_filter` say which, `_flyoutOpen` whether it is up. Paint land and Move are the bar's own, always there.
        bool building = _tab == BuildTab.Build;
        foreach ((BuildTab Tab, BuildCategory Category, Button Button, BuildingKind? Kind, ToolMark? Mark) entry in _strip)
        {
            bool onThisTab = entry.Tab == _tab;
            bool pastTheFilter = _tab != BuildTab.Build || _filter is null || _filter == entry.Category;
            // ⭐ Take up road (W9) once a road can be staked, or one is laid — a counter, not a scan.
            bool earned = entry.Mark == ToolMark.TakeUpRoad
                ? _gravelRoadKnown || _cobbledRoadKnown || _loop.World.Paths.PavedTiles > 0
                : EarnedYet(entry.Kind);
            entry.Button.Visible = _barTools.Contains(entry.Button) || (onThisTab && pastTheFilter && earned);
        }

        // Build homes as (D721): on Build, under All and Homes, each as it is learned.
        foreach ((BuildingKind kind, Button button) in _homesAs)
        {
            button.Visible = building && (_filter is null || _filter == BuildCategory.Homes) && EarnedYet(kind);
        }

        if (_rebuildOlder is not null)
        {
            _rebuildOlder.Visible = building && (_filter is null || _filter == BuildCategory.Homes) && EarnedYet(BuildingKind.Cottage);
        }

        // The professions panel asks the same question of the same flags (D460), and so do the
        // dropdown, the stores, the stock limits and the bar's more (D502).
        ShowTheKnownTrades();
        ShowTheKnownGoods();

        // ⚠️ NO-SIGNAL, OR THIS METHOD CALLS ITSELF. Every one of these buttons is in toggle
        // mode and every one of them re-enters here when pressed, so writing `ButtonPressed`
        // directly would be a loop waiting on Godot's exact signal semantics to not close it.
        // *Not relying on that is cheaper than checking it.*
        // ⭐ A CATEGORY WITH NOTHING EARNED IN IT IS HIDDEN (A210, Joe: "hide them") — it was greyed (D396), which kept the
        // filter row's width; the categories are flyout buttons now, so nothing's width depends on them. Held in lapis while
        // its flyout is open.
        foreach ((BuildCategory category, Button button) in _categoryButtons)
        {
            button.Visible = AnythingEarnedIn(category);
            button.SetPressedNoSignal(_flyoutOpen && building && _filter == category);
        }

        _removeButton?.SetPressedNoSignal(_flyoutOpen && _tab == BuildTab.Removal);
        _harvestButton?.SetPressedNoSignal(_flyoutOpen && _tab == BuildTab.Harvest);
        _menuButton?.SetPressedNoSignal(_menuOpen);
        if (_windowsColumn is not null)
        {
            _windowsColumn.Visible = _menuOpen && _furnitureShown;
        }
        if (_flyout is not null)
        {
            _flyout.Visible = _flyoutOpen && _furnitureShown;
        }

        RelightTheStrip();
    }

    /// <summary>Whether any BUILD button the village has earned sits in this category.</summary>
    private bool AnythingEarnedIn(BuildCategory category)
    {
        foreach ((BuildTab Tab, BuildCategory Category, Button Button, BuildingKind? Kind, ToolMark? Mark) entry in _strip)
        {
            if (entry.Tab == BuildTab.Build && entry.Category == category && EarnedYet(entry.Kind) && !_barTools.Contains(entry.Button))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether the village has earned the right to see this button yet.</summary>
    private bool EarnedYet(BuildingKind? kind) => kind switch
    {
        BuildingKind.Library => _literacy,

        // ⛔ The great library's arm (W5) — without it `_ => true` offers it at the founding.
        BuildingKind.GreatLibrary => _greatLibraryKnown,
        BuildingKind.Fountain => _fountainKnown,
        BuildingKind.ShiningRock => _shiningRockKnown,
        BuildingKind.TownHall => _foundersGone,

        // ⭐ The sim's one gate (D434, `quarry.md §3.3`) — the same answer `Mark` gives, so the
        // button cannot offer what the placement would refuse.
        BuildingKind.Quarry => _quarryKnown,
        BuildingKind.Mine => _mineKnown,
        BuildingKind.Smithy => _smithyKnown,
        BuildingKind.Mill => _millKnown,
        BuildingKind.Bakery => _bakeryKnown,
        BuildingKind.TailorShop => _tailorKnown,

        // ⛔ Without this arm `_ => true` lights Works at the founding for a building nobody may place, and the probe's
        // `filters:` line goes red (D678; the barn's lesson below).
        BuildingKind.Workshop => _workshopKnown,

        // ⛔ The school's arm (D755): without it `_ => true` offers a school at the founding — the workshop's lesson again.
        BuildingKind.School => _schoolKnown,

        // ⛔ The brewery's and the tavern's arms (W3) — without them `_ => true` offers both at the founding.
        BuildingKind.Brewery => _breweryKnown,
        BuildingKind.Tavern => _tavernKnown,

        // ⛔ The chapel's and the church's arms (7B) — without them `_ => true` offers both at the founding.
        BuildingKind.Chapel => _chapelKnown,
        BuildingKind.Church => _churchKnown,

        // ⛔ The orchard's and the apiary's arms (7C) — without them `_ => true` offers both at the founding.
        BuildingKind.Orchard => _orchardKnown,
        BuildingKind.Apiary => _apiaryKnown,

        // ⛔ The herbalist's hut's arm (W6 piece 2) — without it `_ => true` offers it at the founding.
        BuildingKind.HerbalistsHut => _herbalistsHutKnown,

        // ⛔ The infirmary's arm (W6 piece 3) — without it `_ => true` offers it at the founding.
        BuildingKind.Infirmary => _infirmaryKnown,

        // ⛔ The creamery's and the smokehouse's arms (7G) — without them `_ => true` offers both at the founding.
        BuildingKind.Creamery => _creameryKnown,
        BuildingKind.Smokehouse => _smokehouseKnown,

        // ⛔ The materials' four arms (7H) — without them `_ => true` offers all four at the founding.
        BuildingKind.Sawpit => _sawpitKnown,
        BuildingKind.MasonsYard => _masonsYardKnown,
        BuildingKind.ClayPit => _clayPitKnown,
        BuildingKind.Kiln => _kilnKnown,

        // ⛔ The market stall's arm (W14) — without it `_ => true` offers a stall at the founding.
        BuildingKind.MarketStall => _marketStallKnown,

        // ⛔ The cemeteries' arm (W4) — without it `_ => true` offers all three at the founding, and the probe's `categories:`
        // and `trades:` lines go red (they did). The large on its own count since D1232; the medium on no bar.
        BuildingKind.CemeterySmall => _cemeteryKnown,
        BuildingKind.CemeteryLarge => _largeCemeteryKnown,
        BuildingKind.CemeteryMedium => false,
        BuildingKind.Bridge => _bridgeKnown,
        BuildingKind.StoneBridge => _stoneBridgeKnown,

        // ⛔ The roads' arms (W9) — without them `_ => true` offers gravel and cobbles at the founding.
        BuildingKind.GravelRoad => _gravelRoadKnown,
        BuildingKind.CobbledRoad => _cobbledRoadKnown,

        // The houses the family tree teaches (D721) — the sim's latches, through `IsUnlocked`.
        BuildingKind.Cottage => _cottageKnown,
        BuildingKind.Manor => _manorKnown,

        // ⛔ THE BARN AND THE POST WAIT FOR THE TOWN HALL (D590) — without this arm the `_ => true` below lit a tab at
        // the founding for buildings nobody may place (the probe's `filters:` line caught it). Their buttons come in
        // commit 6 of `trade.md §11`. ⛔ The barn on its own latch since D1160: the carter's beasts unlock it without a hall (D1106).
        BuildingKind.TradingPost => _hallTradeKnown,
        BuildingKind.Barn => _barnKnown,
        BuildingKind.Pen => _barnKnown, // ⭐ learned with the barn (`holding-pen.md` P2) — the sim's one latch says so
        _ => true,
    };

    /// <summary>
    /// Light the tab and the button for whatever is in the player's hand.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>This is what `VillageMap.MapTool` was built for.</b> Until it existed the seven
    /// <c>Begin*</c> methods set eight private fields that nothing could read back, so
    /// <b>no tab could light up</b> and the bar could not tell the player what they were holding
    /// — which is §1.1's first duty.
    /// </remarks>
    private void RelightTheStrip()
    {
        VillageMap.MapTool tool = _map.Tool;
        BuildTab? held = tool switch
        {
            VillageMap.MapTool.Building or VillageMap.MapTool.PaintingHomes
                or VillageMap.MapTool.Moving or VillageMap.MapTool.Paving or VillageMap.MapTool.Unpaving => BuildTab.Build,
            VillageMap.MapTool.Demolishing or VillageMap.MapTool.ErasingHomes
                or VillageMap.MapTool.Emptying or VillageMap.MapTool.Destroying
                or VillageMap.MapTool.Undestroying or VillageMap.MapTool.TakingUpRoad => BuildTab.Removal,
            VillageMap.MapTool.Harvesting or VillageMap.MapTool.Unmarking => BuildTab.Harvest,

            // ⚠️ The work-ground brush belongs to a BUILDING and is reached from that building's
            // panel (D86, D93), so it is on no tab — and while it is in hand, nothing here lights.
            _ => null,
        };

        // A held bar button is the open flyout; the tint says where your hand is — different questions, different channels.
        BuildingKind? inHand = tool == VillageMap.MapTool.Building ? _map.PendingBuilding : _map.PendingRoad;
        foreach ((BuildCategory category, Button button) in _categoryButtons)
        {
            bool holds = inHand is BuildingKind kind && CategoryOf(kind, System.Enum.IsDefined(kind)) == category;
            UiLook.Tint(button, holds ? UiLook.Held : UiLook.Text);
        }

        if (_removeButton is not null)
        {
            UiLook.Tint(_removeButton, held == BuildTab.Removal ? UiLook.Held : UiLook.Text);
            UiLook.Tint(_harvestButton, held == BuildTab.Harvest ? UiLook.Held : UiLook.Text);
        }

        BuildingKind? building = tool == VillageMap.MapTool.Building ? _map.PendingBuilding : _map.PendingRoad;
        ToolMark? mark = MarkFor(tool, _map.PendingHarvest);

        // ⭐ THE TOOL'S OWN SENTENCE IS THE LIT BUTTON'S TOOLTIP (D397) — *"Drag to mark trees to
        // take — a 3-tile round, alt+wheel resizes…"* — set on every relight because it reads the
        // brush's size and the owner's name, which change while the tool is held. A button not in
        // hand keeps its name; the sentence is what the hand is doing, not what the button is.
        string sentence = tool == VillageMap.MapTool.None ? string.Empty : _map.TheSentenceForWhatIsHeld();
        foreach ((BuildTab Tab, BuildCategory Category, Button Button, BuildingKind? Kind, ToolMark? Mark) entry in _strip)
        {
            bool lit = (entry.Kind is not null && entry.Kind == building)
                || (entry.Mark is not null && entry.Mark == mark);
            entry.Button.SetPressedNoSignal(lit);
            entry.Button.TooltipText = lit ? sentence : _restingTips.GetValueOrDefault(entry.Button, string.Empty);
        }

        // Build homes as (D721): the choice is lit, whatever is in the hand.
        BuildingKind chosen = _loop.World.HomesBuiltAs;
        foreach ((BuildingKind kind, Button button) in _homesAs)
        {
            button.SetPressedNoSignal(kind == chosen);
            button.TooltipText = HomesAsTooltip(kind);
        }

        _rebuildOlder?.SetPressedNoSignal(_loop.World.RebuildsOlderHomes);

        // ⭐ New, until clicked (D880): gold last, over the hand's tint.
        MarkWhatIsNew();
    }

    /// <summary>Which mark on the strip a tool is drawn by, or null for the buildings.</summary>
    /// <remarks>
    /// ⚠️ <b>Harvesting is one tool and four buttons</b>, which is D92's *"modes of one tool"* seen
    /// from the bar: the mode decides which tiles take the paint and is then forgotten, so
    /// <c>MapTool.Harvesting</c> alone cannot say which button to light. It needs the mode beside
    /// it, which is why <c>PendingHarvest</c> is public.
    /// </remarks>
    private static ToolMark? MarkFor(VillageMap.MapTool tool, HarvestBrush? harvest) => tool switch
    {
        VillageMap.MapTool.PaintingHomes => ToolMark.PaintLand,
        VillageMap.MapTool.ErasingHomes => ToolMark.TakeBack,
        VillageMap.MapTool.Demolishing => ToolMark.Demolish,
        VillageMap.MapTool.Moving => ToolMark.Move,
        VillageMap.MapTool.Emptying => ToolMark.Empty,
        VillageMap.MapTool.Unmarking => ToolMark.Unmark,
        VillageMap.MapTool.Destroying or VillageMap.MapTool.Undestroying => ToolMark.Destroy,
        VillageMap.MapTool.TakingUpRoad => ToolMark.TakeUpRoad,
        VillageMap.MapTool.Harvesting => harvest switch
        {
            HarvestBrush.Trees => ToolMark.HarvestTrees,
            HarvestBrush.Stone => ToolMark.HarvestStone,
            HarvestBrush.Iron => ToolMark.HarvestIron,
            HarvestBrush.Everything => ToolMark.HarvestAll,
            _ => null,
        },
        _ => null,
    };

    /// <summary>
    /// ⭐ The QA fast-forward — <b>debug builds only</b> (Joe, 2026-08-29).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE SPEED BUTTONS WERE NEVER GOING TO ANSWER HIS QUESTION, AND THE ARITHMETIC SAYS
    /// SO.</b> A year is 480 ticks at 0.75 ticks/second, so **one year is 10.7 real minutes at 1x
    /// and 64 seconds at 10x.** The 20x he asked for halves that to 32 seconds a year —
    /// <b>still half an hour to reach the town hall at year 58.</b> ⭐ Measured, the sim runs those
    /// 58 years in **1.53 seconds**. *The gap between 31 minutes and 1.5 seconds is the whole
    /// reason this control exists rather than a bigger multiplier.*
    /// </para>
    /// <para>
    /// <b>⛔ IT STOPS EARLY ON A MOMENT, AND THAT IS THE DESIGN RATHER THAN A COURTESY.</b> The
    /// thing being skipped towards is usually the thing that raises one — a gift, a discovery, the
    /// founders' hall. **A skip that ran straight past the event you were skipping to would be
    /// worse than no skip**, because you would have to do it again, more carefully, from a save
    /// you do not have.
    /// </para>
    /// <para>
    /// <b>⚠️ DEBUG BUILDS ONLY, AND THAT IS A NON-NEGOTIABLE CALL RATHER THAN CAUTION.</b>
    /// `DESIGN.md §1` makes the **meditative pace** a constraint on every feature; a button that
    /// skips a decade is a different game, and shipping one to a player would be answering the
    /// pillar with a control that opts out of it. <b>Speed is pacing; a skip is a tool.</b>
    /// `run.bat` builds debug, so Joe has it and an export never will.
    /// </para>
    /// <para>
    /// ⚠️ <b>It leaves the game paused.</b> Landing at speed on the year you wanted to inspect and
    /// immediately watching it scroll past is the same complaint one level down.
    /// </para>
    /// </remarks>
    /// <summary>
    /// ⭐ The frame rate, and the one number that explains it — <b>debug builds only</b>
    /// (D338, Joe: *"can we put an FPS counter in the UI for development purposes?"*).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Gated on <see cref="OS.IsDebugBuild"/>, the same way <see cref="AddTheSkipControls"/>
    /// is</b> — <c>run.bat</c> builds debug, so Joe has it and an export never will.
    /// </para>
    /// <para>
    /// ⛔ <b>NOT IN THE CONTROL BAR AND NOT A PANEL.</b> The bar's height is a probe invariant
    /// (161 everywhere) and every panel in <c>_docked</c> joins the stacking order — *a
    /// development readout must not be able to move furniture the player uses.* It is a bare label
    /// pinned over the top-left of the valley.
    /// </para>
    /// <para>
    /// ⭐⭐ <b>It reports the zone pass's rectangle count beside the frame rate, and that
    /// is the point of it.</b> *"The framerate feels A LOT more sluggish"* is a feeling; the thing
    /// that made it true was the painted-ground pass drawing sixteen rectangles per tile over
    /// ground with nothing on it (D338). **A frame rate says something is wrong; the rect count
    /// says what.**
    /// </para>
    /// </remarks>
    /// <summary>
    /// ⛔⛔ Every map tick in Settings agrees with the map — <b>the guard on two
    /// independent defaults</b> (D340).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A view toggle is written down twice</b>: a field on <c>VillageMap</c> and a
    /// <c>ButtonPressed</c> on a <c>CheckBox</c>. **Nothing has ever connected them** — they
    /// are wired one way, from the tick to the map, so a default changed on one side leaves the
    /// other lying and the player has to click a box twice to make it mean anything.
    /// </para>
    /// <para>
    /// ⚠️ <b>It was a live risk the moment the grid default moved</b> (Joe: *"the
    /// default setting for showing the grid should be off"*) and it is a bigger one now there are
    /// four of them. ⭐ *This is the cheapest kind of guard — the one that reads both
    /// halves of a fact that is stated twice and asks whether they match.*
    /// </para>
    /// <para>
    /// ⚠️ It only covers the toggles registered in <c>_viewToggles</c>, and a fifth
    /// toggle that forgets to register is invisible to it. *The list is one line beside the
    /// control; there is no way to make it automatic without reflection, which this project does
    /// not use.*
    /// </para>
    /// <para>
    /// ⛔⛔ <b>AND IT CHECKS THE DEFAULTS, NOT THE DRAWING — BECAUSE THE PROBE
    /// CANNOT SEE DRAWING AT ALL.</b> Measured (D340): <c>VillageMap._Draw</c> never runs under
    /// <c>--headless</c>, so the zone pass reports **zero rectangles** in the probe. *Every guard
    /// this project has for the view is about layout, geometry or state; whether a hidden layer
    /// actually stops being painted is verified by Joe looking at it and by nothing else.*
    /// </para>
    /// </remarks>
    private string EveryTickSaysWhatTheMapIsActuallyDoing()
    {
        var wrong = new System.Collections.Generic.List<string>();

        for (int i = 0; i < _viewToggles.Count; i++)
        {
            (_, string name, CheckBox box, System.Func<bool> mapSays) = _viewToggles[i];

            if (box.ButtonPressed != mapSays())
            {
                wrong.Add($"{name}: the tick says {box.ButtonPressed}, the map says {mapSays()}");
            }
        }

        return wrong.Count == 0
            ? $"[widths] map toggles: ✅ all {_viewToggles.Count} ticks match the map"
            : "[widths] map toggles: ⛔ " + string.Join("; ", wrong);
    }

    /// <summary>The bare tile the probe opened <i>What's here</i> on (B3), or null if it found none.</summary>
    private GridPos? _whatsHerePosedOn;

    /// <summary>A bare tile near the founding at least <paramref name="from"/> columns along — nothing stands on it that has a card.</summary>
    private GridPos? ABareTile(int from)
    {
        SimWorld world = _loop.World;
        for (int dx = from; dx < from + 20; dx++)
        {
            var tile = new GridPos(world.Map.FoundingSite.X + dx, world.Map.FoundingSite.Y + 5);
            if (world.StoreAt(tile) is null && world.WorkplaceCovering(tile) is null && world.HouseholdAt(tile) is null
                && world.LibraryCovering(tile) is null && !(world.TownHall is not null && world.TownHallCovers(tile))
                && world.WellCovering(tile) is null)
            {
                return tile;
            }
        }

        return null;
    }

    /// <summary>
    /// Open <i>What's here</i> on a bare tile <b>after raising the two windows Joe saw it open
    /// under</b> (B3) — the shape that makes the "on top" claim bite: by build order alone it may
    /// already be above them, and a hover is all it takes in play to put them over it.
    /// </summary>
    private GridPos? PoseWhatsHere()
    {
        foreach (string name in new[] { "The valley", "Village log" })
        {
            if (_windows.Find(w => w.Name == name) is ShellWindow window)
            {
                RaiseToTheFront(window.Panel);
            }
        }

        GridPos? tile = ABareTile(0);
        if (tile is GridPos at)
        {
            _whatsHereShut = false;
            _whatsHereWasDragged = false;
            OnBuildingClicked(at);
        }

        return tile;
    }

    /// <summary>
    /// <i>What's here</i> opens as tall as its text, on top, beside its tile; stays shut after a ✕
    /// until a right-click; and stays where it was dragged — <b>a probe line</b> (B3).
    /// </summary>
    /// <remarks>
    /// The first half reads the window eight frames after <see cref="PoseWhatsHere"/> opened it, so
    /// the fit and the placement are the game's own frames. The second half is state, asked
    /// directly. Everything posed is put back: no selection, not shut, not dragged.
    /// </remarks>
    private string WhatsHereOpensWhereItBelongs()
    {
        if (_whatsHerePosedOn is not GridPos tile)
        {
            return "[widths] what's here: ⛔ no bare tile near the founding to open it on";
        }

        var wrong = new List<string>();
        PanelContainer panel = _whatsHerePanel;

        if (!panel.Visible)
        {
            wrong.Add("it did not open on a bare tile");
        }

        float text = _inspector.GetCombinedMinimumSize().Y;
        float box = _whatsHereScroll.Size.Y;
        if (box > Mathf.Min(text, InspectorHeight) + 1f)
        {
            wrong.Add($"its box is {box:F0} tall for {text:F0} of text");
        }

        Rect2 at = _map.OnScreen(tile);
        var drawn = new Rect2(DrawnTopLeft(panel), panel.Size * _uiScale);
        bool beside = !drawn.Intersects(at)
            && (Mathf.Abs(drawn.Position.X - at.End.X) <= 30f || Mathf.Abs(at.Position.X - drawn.End.X) <= 30f);
        if (!beside)
        {
            wrong.Add($"it opened at ({drawn.Position.X:F0}, {drawn.Position.Y:F0}), not beside its tile at ({at.Position.X:F0}, {at.Position.Y:F0})");
        }

        if (drawn.Position.Y < 0f || drawn.End.Y > TopOfTheControlBar() || drawn.Position.X < 0f || drawn.End.X > Size.X)
        {
            wrong.Add($"it runs off the screen or under the control bar ({drawn.Position.X:F0}, {drawn.Position.Y:F0}, {drawn.Size.X:F0}×{drawn.Size.Y:F0})");
        }

        foreach (string name in new[] { "The valley", "Village log" })
        {
            if (_windows.Find(w => w.Name == name) is ShellWindow window && window.Panel.GetIndex() > panel.GetIndex())
            {
                wrong.Add($"it opened under {name}");
            }
        }

        // ✕, then a left-click on bare ground: it stays shut. A right-click reopens it.
        CloseTheWindow(panel);
        OnBuildingClicked(tile);
        if (panel.Visible)
        {
            wrong.Add("a left-click reopened it after its ✕");
        }

        OnWhatsHereAsked(tile);
        if (!panel.Visible)
        {
            wrong.Add("a right-click did not reopen it");
        }

        // Dragged, then another tile: it stays where it was put.
        _whatsHereWasDragged = true;
        MovePanel(panel, new Vector2(-40f, 30f));
        Vector2 parked = DrawnTopLeft(panel);
        if (ABareTile(tile.X - _loop.World.Map.FoundingSite.X + 1) is GridPos other)
        {
            OnBuildingClicked(other);
            FitWhatsHere();
            FitWhatsHere();
            if (!DrawnTopLeft(panel).IsEqualApprox(parked))
            {
                wrong.Add("it left the place it was dragged to when another tile was clicked");
            }
        }

        _whatsHereWasDragged = false;
        _whatsHereShut = false;
        _placeWhatsHereIn = 0;
        _selectedTile = null;
        _selectedVillagerId = 0;
        RefreshInspector(_loop.World);

        return wrong.Count == 0
            ? $"[widths] what's here: ✅ box {box:F0} for {text:F0} of text; beside its tile at ({drawn.Position.X:F0}, {drawn.Position.Y:F0}); above The valley and Village log; shut until a right-click; stays where it is dragged"
            : "[widths] what's here: ⛔ " + string.Join("; ", wrong);
    }

    /// <summary>
    /// ⭐ The red brush from the bar — <b>a probe line</b> (D494): the Destroy button is on Removal,
    /// pressing it puts the red brush in hand, lights Removal and itself, and says what it does;
    /// then the map's own stroke-and-trace clause (<c>VillageMap.ARedStrokeMarksAndTraces</c>).
    /// </summary>
    private string TheRedBrushIsOnTheBar()
    {
        var faults = new List<string>();
        (BuildTab Tab, BuildCategory Category, Button Button, BuildingKind? Kind, ToolMark? Mark) destroy =
            _strip.Find(e => e.Mark == ToolMark.Destroy);
        if (destroy.Button is null)
        {
            return "[widths] destroy: ⛔ no Destroy button on the bar";
        }

        if (destroy.Tab != BuildTab.Removal)
        {
            faults.Add($"Destroy is on {destroy.Tab}, not Removal");
        }

        try
        {
            destroy.Button.EmitSignal(BaseButton.SignalName.Pressed);
            RelightTheStrip();
            if (_map.Tool != VillageMap.MapTool.Destroying)
            {
                faults.Add($"pressing Destroy put {_map.Tool} in hand");
            }

            if (UiLook.TintOf(_removeButton) == UiLook.Text)
            {
                faults.Add("Remove ▴ did not light");
            }

            if (!destroy.Button.ButtonPressed)
            {
                faults.Add("the Destroy button did not light");
            }

            if (!destroy.Button.TooltipText.Contains("destroy", System.StringComparison.Ordinal))
            {
                faults.Add($"its sentence is \"{destroy.Button.TooltipText}\"");
            }
        }
        finally
        {
            _map.PutTheToolDown();
            RelightTheStrip();
        }

        string stroke = _map.ARedStrokeMarksAndTraces();
        if (stroke.Length > 0)
        {
            faults.Add(stroke);
        }

        return faults.Count == 0
            ? "[widths] destroy: ✅ on Removal; pressed, it is the red brush in hand, Removal and Destroy lit, its sentence set; a stroke marks a tree, traces red, and takes back clean"
            : "[widths] destroy: ⛔ " + string.Join("; ", faults);
    }

    /// <summary>
    /// Each view toggle: the id the settings file remembers it by (D504), its name, its tick, and what
    /// the thing it drives believes — for the probe. The map's ticks, and since D578 the alerts' one.
    /// </summary>
    private readonly System.Collections.Generic.List<(
        string Key, string Name, CheckBox Box, System.Func<bool> MapSays)> _viewToggles = new();

    /// <summary>
    /// ⭐ Write the baked valley out as a PNG — <b>the only way anything but Joe has ever
    /// looked at it</b> (D342).
    /// </summary>
    /// <remarks>
    /// ⛔ <c>VillageMap._Draw</c> never runs under <c>--headless</c> (measured, D340), so the
    /// probe cannot check a single thing that is drawn. **It can write a file**, and a session
    /// can open that file — which is how the field's warp and kernel were tuned rather than
    /// guessed. Off unless <c>KITH_PROBE_WIDTHS</c> is set, like the rest of the probe.
    /// </remarks>
    private void SaveTheValleyBake()
    {
        var bake = new ValleyTexture();
        bake.Refresh(_loop.World);

        // ⚠️ Into `logs/`, which `.gitignore` already covers — a dev
        // artefact that lands beside the source is one that gets committed by accident.
        string folder = System.IO.Path.Combine(
            System.IO.Directory.GetCurrentDirectory(), "logs");

        System.IO.Directory.CreateDirectory(folder);
        string path = System.IO.Path.Combine(folder, "valley-bake.png");

        bake.SaveTo(path);
        GD.Print($"[widths] valley bake written to {path}");
    }

    private void AddTheFrameCounter()
    {
        if (!OS.IsDebugBuild())
        {
            return;
        }

        _frameCounter = new Label
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(Edge, Edge),
        };

        _frameCounter.AddThemeFontSizeOverride("font_size", 11);
        _frameCounter.AddThemeColorOverride("font_color", UiLook.Dim);
        AddChild(_frameCounter);
    }

    private Label? _frameCounter;

    /// <summary>Refresh the debug readout. Costs nothing in an export, where it does not exist.</summary>
    /// <summary>What the last frame's stepping cost — the skip investigation's numbers (D402).</summary>
    private int _ticksThisFrame;

    private long _framesStepped;

    private long _framesThatCaughtUp;

    private int _mostTicksInAFrame;

    private double _slowestStepMs;

    private void ShowTheFrameCost()
    {
        if (_frameCounter is null)
        {
            return;
        }

        // ⭐ THE SKIP'S OWN NUMBERS, BESIDE THE FRAME'S (D402). A frame that steps more than one
        // tick is the hypothesis for *"villagers appear at the market"*; `catch-up` counts them,
        // `worst` is the most ticks one frame ever carried, and `step` is the slowest single
        // stepping — a per-day system running long is what the investigation expects to see.
        string caughtUp = _framesThatCaughtUp == 0
            ? "no catch-up"
            : $"catch-up {_framesThatCaughtUp} of {_framesStepped} ({_framesThatCaughtUp * 100.0 / _framesStepped:F1}%), worst {_mostTicksInAFrame} ticks";

        // ⭐⭐ AND THE WHOLE FRAME, ON ITS OWN ROW (D528). The row above times the sim step and a smoothed draw;
        // neither can see one long frame, which is what moves every dot at once.
        // ⭐ Short on the dev bar, whole in its tooltip (D883): the two full lines stood the bar ~900 px wide at 2560.
        string dropped = _driver.DroppedTickCount > 0 ? $"  ·  ⛔ {_driver.DroppedTickCount} dropped" : string.Empty;
        _frameCounter.Text = $"{Engine.GetFramesPerSecond()} fps  ·  {_ticksThisFrame} tick/frame{dropped}";
        _frameCounter.TooltipText =
            $"{Engine.GetFramesPerSecond()} fps  ·  {_map.ZoneTrianglesLastFrame} zone tris  ·  {_map.LastFrame}"
            + $"  ·  {_ticksThisFrame} tick/frame, {caughtUp}, slowest step {_slowestStepMs:F1}ms"
            + dropped
            + $"\n{_frameWatch.Summary}";
    }

    private void AddTheSkipControls(Container controls)
    {
        if (!OS.IsDebugBuild())
        {
            return;
        }

        controls.AddChild(new VSeparator());

        var year = new Button { Text = "Skip 1y", TooltipText = "QA only: run one year at once." };
        year.Pressed += () => SkipYears(1);
        controls.AddChild(year);

        var decade = new Button { Text = "Skip 10y", TooltipText = "QA only: run ten years at once." };
        decade.Pressed += () => SkipYears(10);
        controls.AddChild(decade);
    }

    /// <summary>Run <paramref name="years"/> of sim at once, stopping early on a moment.</summary>
    /// <remarks>
    /// <b>⚠️ IT STEPS THE SAME <c>SimLoop.Step</c> EVERYTHING ELSE DOES, ONE TICK AT A TIME.</b>
    /// Nothing here reaches past the loop or touches the driver's accumulator except to reset it,
    /// so **a village skipped through is byte-identical to one played through at 1x** — the
    /// property `FixedTimestepDriver` already guarantees, and the reason a skip is safe to hand a
    /// tester at all. ⛔ *The moment this method learns a shortcut, that stops being true and QA
    /// stops testing the game.*
    /// </remarks>
    private void SkipYears(int years)
    {
        int ticks = _loop.World.Config.TicksPerYear * years;
        int momentsBefore = _loop.World.Moments.Count;

        var watch = System.Diagnostics.Stopwatch.StartNew();
        int ran = 0;
        for (; ran < ticks; ran++)
        {
            _loop.Step(1);

            if (_loop.World.Moments.Count > momentsBefore)
            {
                ran++;
                break;
            }
        }

        watch.Stop();

        bool onAMoment = _loop.World.Moments.Count > momentsBefore;

        // ⚠️ The accumulator holds real time that has not become ticks yet. Left alone, the first
        // frame after a skip would run whatever was owed before it — a lurch on top of a jump.
        _driver.ResetAccumulator();
        SetSpeed(0.0);

        GD.Print($"[skip] ran {ran} ticks ({ran / (float)_loop.World.Config.TicksPerYear:F1} years) "
            + $"in {watch.Elapsed.TotalSeconds:F2}s, now {_loop.World.Clock}"
            + (onAMoment ? " — stopped early on a moment" : string.Empty));
    }

    /// <summary>
    /// Every <see cref="BaseButton"/> under <paramref name="under"/> refuses keyboard focus (D706) — see the note
    /// where the control bar calls it: a focused button fires on Space's release, which is what made the pause read
    /// as "held".
    /// </summary>
    private static void RefuseKeyboardFocus(Node under)
    {
        foreach (Node child in under.GetChildren())
        {
            if (child is BaseButton button)
            {
                button.FocusMode = Control.FocusModeEnum.None;
            }

            RefuseKeyboardFocus(child);
        }
    }

    private Button SpeedButton(string text, double multiplier)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(64, 0) };
        button.Pressed += () => SetSpeed(multiplier);
        return button;
    }

    // `NameThem` moved into `LabourSystem` with the alert it was written for. It listed at
    // most four idle workplaces and then said "and N more", because a sentence naming eleven
    // huts is a sentence nobody finishes — and that judgement belongs beside the sentence,
    // which is now the sim's to write.

    /// <summary>
    /// The three type sizes the shell has. <b>Smaller than they were</b> (Joe, 2026-08-09).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, playing: <em>"the font size for the village log panel is too large. small. same
    /// with the overview. and 'who they are and why'."</em></b> Heading 22 → 18 and body 16 →
    /// 13, and the two scrolling labels are given <see cref="RowSize"/> explicitly rather than
    /// inheriting Godot's default — which is 16 and is why the log and the inspector were the
    /// two panels he named.
    /// </para>
    /// <para>
    /// <b>Type size is the other half of D113's answer.</b> Panels were made see-through and
    /// tighter so they cost attention rather than area; a panel set in 16-point costs area
    /// again by being tall, and the overview grew a twelve-row goods table since. The
    /// alternative — showing less — is the one Joe has repeatedly declined.
    /// </para>
    /// </remarks>
    private const int RowSize = 13;

    /// <summary>
    /// The village log's own size — <b>one point smaller than every other panel</b>.
    /// </summary>
    /// <remarks>
    /// <b>⭐ Joe, 2026-08-29, asking for timestamps: *"smaller font to compensate for the extra
    /// text."*</b> ⚠️ **The timestamp does not actually make a line longer** — the prose date it
    /// replaces is longer than the stamp that replaces it (see <c>Stamped</c>) — but the log is
    /// the one panel that is **read rather than scanned**, and it is the only one that has to hold
    /// sixty years of prose in a fixed box. **12, not 11**: at 11 the log stops matching the
    /// column it sits in and starts looking like a different application.
    /// </remarks>
    private const int LogSize = 12;

    private static Label Heading(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 18);
        return label;
    }

    private static Label Body(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", RowSize);
        return label;
    }

    /// <summary>
    /// A muted line that <b>wraps rather than widening its column</b>.
    /// </summary>
    /// <remarks>
    /// <b>⭐ A LABEL THAT CANNOT WRAP SETS A FLOOR UNDER THE WHOLE COLUMN (D149).</b> The
    /// column is a <see cref="ScrollContainer"/> with horizontal scrolling disabled, so its
    /// minimum width is its widest child's — and one caption of forty-nine characters
    /// (*"Professions — how many people on each kind of work"*) held the panel at 325 pixels
    /// however narrow the window told it to be. Making the columns a share of the window
    /// achieved nothing for the panel that needed it most until this landed with it.
    /// </remarks>
    private static Label Caption(string text)
    {
        Label label = Muted(text);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return label;
    }

    private static Label Muted(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 12);
        UiLook.Tint(label, UiLook.Faint);
        return label;
    }
}
