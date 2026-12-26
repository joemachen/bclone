using System.Globalization;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ What a frame sample can be posed as (D1399, <c>specs/big-village.md §6</c>): a save by its path, a zoom, the panels open, a large
/// area being painted, an autosave, the big windows opening one by one.
/// </summary>
/// <remarks>
/// ⛔ <b>Diagnostic only.</b> Every setting is read only while <c>KITH_FRAME_SAMPLE</c> is set; without it each is null and none of this
/// runs. A sample reads and writes no settings file and no player's save: the one folder it may write to is the one it is given, and
/// never one inside the player's own.
/// </remarks>
public partial class Main
{
    /// <summary><c>KITH_FRAME_SAMPLE_</c><paramref name="name"/>, or null when it is unset or no sample runs.</summary>
    private static string? SampleSetting(string name) =>
        FrameSampleSeconds > 0d && System.Environment.GetEnvironmentVariable($"KITH_FRAME_SAMPLE_{name}") is { Length: > 0 } said ? said : null;

    /// <summary>
    /// A scratch folder for the sample's autosaves, or null. Refused under this run's own data and under anybody's Godot data: a sample
    /// is run on a private <c>APPDATA</c>, so <c>user://</c> alone would not know the player's real folder.
    /// </summary>
    private static string? SampleSaveFolder
    {
        get
        {
            if (SampleSetting("AUTOSAVE") is not string asked)
            {
                return null;
            }

            string folder = System.IO.Path.GetFullPath(asked);
            string players = System.IO.Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
            return folder.StartsWith(players, System.StringComparison.OrdinalIgnoreCase)
                || folder.Contains("app_userdata", System.StringComparison.OrdinalIgnoreCase) ? null : folder;
        }
    }

    /// <summary>The speed asked for, 1 if unset.</summary>
    private static double SampleSpeed =>
        double.TryParse(SampleSetting("SPEED"), NumberStyles.Float, CultureInfo.InvariantCulture, out double asked) && asked > 0d ? asked : 1d;

    /// <summary>The engine's own reading beside each kept frame: its CPU and GPU render time and what it drew, as of the frame before.</summary>
    private List<(double CpuMs, double GpuMs, long DrawCalls)>? _enginesTimes;

    private double _nextWindowAtMs;
    private int _windowsOpened;
    private int _strokes;
    private readonly List<double> _strokeMs = new();

    /// <summary>The camera, the panels, the brush and the wait for the screen, before the first frame.</summary>
    private void PoseTheSample()
    {
        if (SampleSetting("VSYNC") == "0")
        {
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = 0;
        }

        // Room for a minute at a thousand frames a second, taken now, so neither list grows inside a measured frame.
        int room = (int)(FrameSampleSeconds * 1000d) + 1000;
        _frameWatch.KeepEveryFrame(room);
        _enginesTimes = new List<(double CpuMs, double GpuMs, long DrawCalls)>(room);
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);

        if (SampleSetting("PANELS") == "open")
        {
            // Every window of the shell's own: the log, the people, the stores, the limits, the work.
            foreach (ShellWindow window in _windows)
            {
                if (window.Panel != _settingsPanel && window.Panel != _treePanel && window.Panel != _whatsHerePanel)
                {
                    SetShown(window, true);
                }
            }
        }
        else if (SampleSetting("PANELS") == "closed")
        {
            foreach (ShellWindow window in _windows)
            {
                SetShown(window, false);
            }
        }

        GD.Print($"[frame] sample opens {SampleSetting("SAVE") ?? "the config's own valley"}: {_loop.World.Name}, {_loop.World.Population} people, "
            + $"{_loop.World.Clock.SeasonAndYear()}, zoom {SampleSetting("ZOOM") ?? "as opened"}, panels {SampleSetting("PANELS") ?? "as opened"}, "
            + $"painting {SampleSetting("PAINT") == "1"}, state {Kith.Sim.Determinism.StateHash.Compute(_loop.World)}");
    }

    /// <summary>What the sample does this frame, called every frame and doing nothing without one.</summary>
    private void DriveTheSample()
    {
        if (_enginesTimes is null || double.IsNaN(_sampleStartedMs))
        {
            return;
        }

        // An alert slows the village and a gift stops it, each waiting for a hand that is not here: put down as a player would, and the
        // speed asked for kept, or a sample at 10x is a sample at 1x from the first alert on. Its frame is counted apart.
        if (_momentPanel is { Visible: true })
        {
            DismissTheMoment();
            _frameWatch.Hitched("an alert");
        }

        if (_passingPanel is { Visible: true })
        {
            _passingPanel.Visible = false;
            _frameWatch.Hitched("an alert");
        }

        if (_driver.SpeedMultiplier != SampleSpeed)
        {
            SetSpeed(SampleSpeed);
        }

        // Held every frame: the map frames the village itself on its first one, and its size is not known before that.
        if (SampleSetting("ZOOM") is string zoom)
        {
            _map.LookFromTheSample(zoom);
        }

        if (SampleSetting("PAINT") == "1")
        {
            long stroked = System.Diagnostics.Stopwatch.GetTimestamp();
            _map.StrokeForTheSample(_strokes++);
            _strokeMs.Add(System.Diagnostics.Stopwatch.GetElapsedTime(stroked).TotalMilliseconds);
            _handsOn = HandsOnFrames; // a drag keeps the panels read every frame, and this is one
        }

        double nowMs = System.Diagnostics.Stopwatch.GetTimestamp() * 1000d / System.Diagnostics.Stopwatch.Frequency;
        if (SampleSetting("WINDOWS") == "1" && nowMs - _sampleStartedMs > 10_000d && nowMs > _nextWindowAtMs)
        {
            OpenTheNextBigWindow();
            _nextWindowAtMs = nowMs + 1000d;
        }
    }

    /// <summary>One big window a second, in turn: what each costs in the frame that opens it.</summary>
    private void OpenTheNextBigWindow()
    {
        (string Name, System.Action Open)[] windows =
        {
            ("the chronicle opening", () => OpenTheChronicle()),
            ("the records opening", OpenTheRecords),
            ("a person's page opening", () => OpenThePersonPage(_loop.World.Villagers.Last(v => v.Alive).Id)),
            ("the tree opening", OpenTheTree),
            ("the region opening", OpenTheRegionWindow),
        };
        if (_windowsOpened >= windows.Length)
        {
            return;
        }

        (string name, System.Action open) = windows[_windowsOpened++];
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        open();
        _frameWatch.Hitched(name);
        GD.Print($"[frame] {name}: {System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds:F1} ms to build, before it is drawn");
    }

    /// <summary>What the ticks just stepped did that a player waits for: the year turned, or a house was sited.</summary>
    private void NameTheHitchesOf(ulong firstTick, int ticks, int sitesWere)
    {
        ulong perYear = (ulong)_loop.World.Config.TicksPerYear;
        for (ulong t = firstTick; t < firstTick + (ulong)ticks; t++)
        {
            if (t % perYear == 0UL)
            {
                _frameWatch.Hitched("the year's turn");
            }
        }

        if (NewestHouseSite() > sitesWere)
        {
            _frameWatch.Hitched("a house sited");
        }
    }

    /// <summary>The newest house site's number, or 0: a sample asks before and after a step, so a house sited in it is told apart.</summary>
    private int NewestHouseSite()
    {
        int marked = 0;
        for (int i = 0; i < _loop.World.Workplaces.Count; i++)
        {
            if (_loop.World.Workplaces[i].Construction is { ForHouseholdId: not 0, Repairing: false })
            {
                marked = System.Math.Max(marked, _loop.World.Workplaces[i].Id);
            }
        }

        return marked;
    }

    /// <summary>
    /// The probe's <c>sample:</c> line — a played village reads none of a sample's settings and keeps no frames, and a sample's autosaves are
    /// refused a folder in anybody's game data. The settings are put in this process's environment for the asking and taken out again.
    /// </summary>
    private string ASampleKeepsToItself()
    {
        var faults = new List<string>();
        string[] names = { "KITH_FRAME_SAMPLE", "KITH_FRAME_SAMPLE_AUTOSAVE" };
        string?[] were = names.Select(System.Environment.GetEnvironmentVariable).ToArray();
        string? Asked(string? seconds, string folder)
        {
            System.Environment.SetEnvironmentVariable(names[0], seconds);
            System.Environment.SetEnvironmentVariable(names[1], folder);
            return SampleSaveFolder;
        }

        try
        {
            string scratch = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kith-sample"));
            if (Asked(null, scratch) is string unasked)
            {
                faults.Add($"with no sample running it would save to {unasked}");
            }

            if (Asked("30", scratch) != scratch)
            {
                faults.Add($"a sample was refused a scratch folder ({SampleSaveFolder ?? "none"})");
            }

            string elsewhere = System.IO.Path.Combine(scratch, "Godot", "app_userdata", "bclone", "saves");
            foreach (string theirs in new[] { ProjectSettings.GlobalizePath("user://saves"), elsewhere })
            {
                if (Asked("30", theirs) is not null)
                {
                    faults.Add($"a sample may save into {theirs}");
                }
            }
        }
        finally
        {
            for (int i = 0; i < names.Length; i++)
            {
                System.Environment.SetEnvironmentVariable(names[i], were[i]);
            }
        }

        if (_frameWatch.Kept is not null || _enginesTimes is not null)
        {
            faults.Add("a village with no sample is keeping its frames");
        }

        return faults.Count == 0
            ? "[widths] sample: ✅ a played village reads none of a sample's settings and keeps no frames, and a sample may not save into anybody's game data"
            : $"[widths] sample: ❌ {string.Join("; ", faults)}";
    }

    private void NoteTheEnginesOwnTimes()
    {
        if (_enginesTimes is null || _frameWatch.Kept!.Count == _enginesTimes.Count)
        {
            return;
        }

        Rid view = GetViewport().GetViewportRid();
        _enginesTimes.Add((
            RenderingServer.ViewportGetMeasuredRenderTimeCpu(view) + RenderingServer.GetFrameSetupTimeCpu(),
            RenderingServer.ViewportGetMeasuredRenderTimeGpu(view),
            (long)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)));
    }

    /// <summary>The sample's numbers, printed, and one row a frame where it was asked for one.</summary>
    private void TellTheSample()
    {
        if (_enginesTimes is null || _frameWatch.Kept is not { Count: > 0 } kept)
        {
            return;
        }

        foreach (string line in _frameWatch.Percentiles())
        {
            GD.Print($"[frame] {line}");
        }

        string Three(IEnumerable<double> all)
        {
            List<double> values = all.ToList();
            return $"{FrameWatch.At(values, 0.5):F2} / {FrameWatch.At(values, 0.95):F2} / {FrameWatch.At(values, 0.99):F2}";
        }

        GD.Print($"[frame] engine, median / 95th / 99th: render cpu {Three(_enginesTimes.Select(t => t.CpuMs))} ms · gpu {Three(_enginesTimes.Select(t => t.GpuMs))} ms · "
            + $"draw calls {Three(_enginesTimes.Select(t => (double)t.DrawCalls))} · {_strokes} strokes, {(_strokes == 0 ? "–" : Three(_strokeMs))} ms each");
        GD.Print($"[frame] memory: managed {System.GC.GetTotalMemory(false) / 1048576d:F0} MB · working set {System.Environment.WorkingSet / 1048576d:F0} MB · "
            + $"engine {Performance.GetMonitor(Performance.Monitor.MemoryStatic) / 1048576d:F0} MB · video {Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1048576d:F0} MB");

        if (SampleSetting("OUT") is not string path)
        {
            return;
        }

        CultureInfo plain = CultureInfo.InvariantCulture;
        var rows = new List<string>(kept.Count + 1) { "gap_ms,ticks,first_tick,day,season,step_ms,refresh_ms,draw_ms,other_ms,gen0,gen2,render_cpu_ms,gpu_ms,draw_calls,hitch" };
        for (int i = 0; i < kept.Count; i++)
        {
            FrameWatch.Frame f = kept[i];
            (double cpu, double gpu, long calls) = i < _enginesTimes.Count ? _enginesTimes[i] : default;
            rows.Add(string.Create(plain, $"{f.GapMs:F3},{f.Ticks},{(f.Ticks > 0 ? f.FirstTick : 0UL)},{(f.DayStart ? 1 : 0)},{(f.SeasonTurn ? 1 : 0)},{f.StepMs:F3},{f.RefreshMs:F3},{f.DrawMs:F3},{f.OtherMs:F3},{f.Gen0},{f.Gen2},{cpu:F3},{gpu:F3},{calls},{f.Hitch}"));
        }

        System.IO.File.WriteAllLines(path, rows);
    }
}
