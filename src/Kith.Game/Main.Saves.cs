using System.Globalization;
using System.Text;
using Kith.Sim.Config;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ Save and load, the view's half (D507–D508, `specs/save-load.md §7–§8`): <b>the village keeps</b>.
/// </summary>
/// <remarks>
/// <para>
/// The sim does the saving (<see cref="SaveGame"/>, <see cref="SaveFile"/>); this file decides <em>when</em>
/// and <em>where</em>: an autosave at every Spring, Day 1 and on quit, three kept (Joe, D508); a named save
/// from the pause screen; <i>Continue</i> and <i>Load…</i> on the title and the pause screen; and the ways out of a
/// village, which reload the scene (D516, `title-and-pause.md §6`).
/// </para>
/// <para>
/// ⛔ <b>The probe never touches the player's saves</b> — the same rule as their settings
/// (`settings-persistence.md §7`): under it the folder is <c>null</c>, nothing is listed, nothing is
/// autosaved, and the <c>save:</c> line works in a scratch folder it deletes.
/// </para>
/// </remarks>
public partial class Main
{
    /// <summary>How many autosaves a village keeps (Joe, D508). ⏸️ The player chooses the cadence in a later full settings screen.</summary>
    private const int AutosavesKept = 3;

    /// <summary>This village's folder of saves, or <c>null</c> under the probe — then nothing is saved.</summary>
    private string? _saveFolder;

    /// <summary>Where every village's saves live: <c>user://saves</c>, beside the settings file.</summary>
    private static string SavesRoot => ProjectSettings.GlobalizePath("user://saves");

    /// <summary>For the probe's <c>pause:</c> line: how many times the save list has been read from disk (D805).</summary>
    private int _saveListsRead;

    /// <summary>Every save on disk, newest first, as the new-game screen lists them — none under the probe.</summary>
    /// <remarks>
    /// ⚠️ Each save's head is read (<see cref="SaveFile.ReadHeader"/>, D805) — 40 ms for Joe's 439 — but it is still
    /// a walk of the disk: the pause screen calls this only when its Load… opens, never to open itself.
    /// </remarks>
    private List<TitleScreen.SaveListing> TheSavesOnDisk(SimConfig data)
    {
        _saveListsRead++;
        var listed = new List<TitleScreen.SaveListing>();
        if (TheProbeIsRunning || !System.IO.Directory.Exists(SavesRoot))
        {
            return listed;
        }

        IEnumerable<string> files = System.IO.Directory
            .EnumerateFiles(SavesRoot, "*" + SaveFile.Extension, System.IO.SearchOption.AllDirectories)
            .OrderByDescending(System.IO.File.GetLastWriteTimeUtc);
        foreach (string path in files)
        {
            SaveOpened read = SaveFile.ReadHeader(path);
            string stem = System.IO.Path.GetFileNameWithoutExtension(path);
            string line = read.Header is SaveHeader header
                ? $"{VillageOf(read, data)} — {SimClock.FromTick(header.Tick, data).SeasonAndYear()} · {stem} · {header.Build}"
                : $"{System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(path))} · {stem}";
            listed.Add(new TitleScreen.SaveListing(path, line, read.Refusal, VillageOf(read, data)));
            if (read.Detail is not null)
            {
                GD.Print($"[Kith] {read.Detail}");
            }
        }

        return listed;
    }

    /// <summary>What the load list calls a save's village, or null where its header could not be read.</summary>
    private static string? VillageOf(SaveOpened read, SimConfig data) => read.Header is SaveHeader header ? SaveGame.VillageNameOf(header, data) : null;

    /// <summary>
    /// ⭐ THE ONE DOOR A VILLAGE COMES IN BY FROM DISK. Opened whole on today's data, or refused in words on
    /// the title, which stays (§7: never a half-loaded village).
    /// </summary>
    /// <remarks>
    /// <paramref name="chosen"/> is the file the player picked when <paramref name="path"/> is the copy set aside
    /// before a pause-screen load (`title-and-pause.md §6`) — the log names the pick, and the copy is deleted.
    /// </remarks>
    private void OpenTheVillage(SimConfig data, string path, string? chosen = null)
    {
        CompositeLogSink sinks = OpenTheLogs();
        SaveOpened opened = SaveFile.Open(path, data, sinks);
        if (chosen is not null)
        {
            DeleteTheCopy(path);
        }

        string named = chosen ?? path;
        if (opened.Loop is null)
        {
            // ⚠️ Never swallowed (METHODOLOGY §4): the sentence on the screen, the detail in the audit file.
            _audit.Log(0UL, LogLevel.Error, "shell", $"{opened.Refusal} ({opened.Detail}) — {named}");
            GD.PushError($"[Kith] {opened.Refusal} ({opened.Detail}) — {named}");
            if (_title is null)
            {
                ShowTheTitle(data);
            }

            _title!.RefuseTheLoad(opened.Refusal ?? "That save could not be opened.");
            return;
        }

        _loop = opened.Loop;
        _viewToRestore = opened.View;
        _shareCode = opened.Header!.ShareCode;
        TitleScreen? title = _title; // kept over the village until its paint has lifted (A236)
        _title = null;
        _loop.World.Log(LogLevel.Info, "shell", $"Opened {named}, saved by build {opened.Header.Build} at {opened.Header.SavedAt}: {_shareCode}.");
        TellTheLogAboutTheSettings();
        StartTheVillage(sinks);

        // ⭐ A LOADED VILLAGE'S LOG SAYS WHY IT IS EMPTY (the screens review, finding 12, D1286): the log is not saved
        // (`town-hall.md §12`), and Ravenscar opened on a blank one with nothing on screen to say so.
        _villageLog?.AppendText(
            $"[color=#{UiLook.Faint.ToRgba32():x8}]Opened from the save at {_loop.World.Clock.SeasonAndYear()} — what came before is in the Chronicle.[/color]\n");
        if (title is not null)
        {
            LiftTheTitle(title, named);
        }
    }

    // ---------------------------------------------------------------
    //  Leaving a village (`title-and-pause.md §6`): the scene is reloaded, never torn down
    // ---------------------------------------------------------------

    /// <summary>
    /// The one thing that crosses a reload: the copy of the save to open, and the file the player chose — or
    /// null. Set just before the reload; read and cleared by <c>_Ready</c>.
    /// </summary>
    /// <remarks>
    /// ⭐ The view's only mutable static, and the reason it is safe to reload at all: nothing else survives.
    /// </remarks>
    private static (string Copy, string Chosen)? _saveToOpen;

    /// <summary>Where a pick is set aside — beside the saves' folder, never in it, so no list ever shows it.</summary>
    private static string CopyAside => ProjectSettings.GlobalizePath("user://opening" + SaveFile.Extension);

    private static (string Copy, string Chosen)? TakeTheSaveToOpen()
    {
        (string Copy, string Chosen)? taken = _saveToOpen;
        _saveToOpen = null;
        return taken;
    }

    /// <summary>The copy, and the <c>.bad</c> a refused open may have left beside it.</summary>
    private static void DeleteTheCopy(string copy)
    {
        foreach (string file in new[] { copy, copy + SaveFile.BrokenSuffix })
        {
            if (System.IO.File.Exists(file))
            {
                System.IO.File.Delete(file);
            }
        }
    }

    /// <summary><i>Quit to title</i>: autosave, the village's picture (A236), then a fresh scene opens on the title.</summary>
    private void QuitToTheTitle()
    {
        Autosave("on quit to title", leaving: true);
        LeaveOncePictured(() => GetTree().ReloadCurrentScene());
    }

    /// <summary>
    /// <i>Quit to desktop</i>: autosave, then close. ⚠️ <c>GetTree().Quit()</c> raises no
    /// <c>NotificationWMCloseRequest</c>, so the ✕'s autosave would never run — it is said here.
    /// </summary>
    private void QuitToTheDesktop()
    {
        Autosave("on quit", leaving: true);
        LeaveOncePictured(() => GetTree().Quit());
    }

    /// <summary>
    /// <i>Load…</i> from the pause screen: <b>set the pick aside, then autosave this village, then reload</b> and
    /// open the copy (§6).
    /// </summary>
    /// <remarks>
    /// ⛔⛔ <b>The order is the whole method.</b> Autosaves rotate by renaming (<see cref="SaveFile.WriteAutosave"/>:
    /// 1 → 2 → 3, the oldest deleted), so autosaving first and then opening the path the player picked opens a
    /// different file when the pick is one of this village's own autosaves — and a deleted one when it was the
    /// oldest.
    /// </remarks>
    private void LoadFromThePause(string chosen)
    {
        if (_paintingWords is not null)
        {
            return; // one is already opening
        }

        try
        {
            System.IO.File.Copy(chosen, CopyAside, overwrite: true);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            string sentence = $"That save could not be read ({ex.Message}). Nothing has changed.";
            SayInTheLog(sentence);
            _audit.Log(_loop.World.Tick, LogLevel.Error, "shell", $"{sentence} {chosen} {ex}");
            return;
        }

        // ⭐ "Painting Ravenscar…" first (A239, A608), on screen before the load freezes it: the village picked, by the load list's own
        // reading of its header, not the one being left.
        SayItIsPainting(VillageOf(SaveFile.ReadHeader(CopyAside), _loop.World.Config), () =>
        {
            Autosave("before loading another", leaving: true);
            LeaveOncePictured(() =>
            {
                _saveToOpen = (CopyAside, chosen);
                GetTree().ReloadCurrentScene();
            });
        });
    }

    /// <summary>The quicksave's name — one a village, in its folder beside its autosaves and named saves (D816).</summary>
    internal const string QuickSaveName = "quicksave";

    /// <summary>What F7 says when this village has no quicksave to go back to.</summary>
    internal const string NoQuickSave = "There is no quicksave of this village yet — F5 makes one.";

    /// <summary>
    /// ⭐ F5 (Joe's play note 2, D816): the village saved as its quicksave, the last one replaced — the pause screen's own
    /// named save, so the refusals (a village stopped on an error) and the log's sentence are its.
    /// </summary>
    private void QuickSave() => SaveUnderAName(QuickSaveName);

    /// <summary>
    /// ⭐ F7 (D816): back to this village's quicksave, through the pause screen's own load — so the village as it stands is
    /// autosaved first, and an F7 pressed by mistake costs nothing the autosaves do not keep.
    /// </summary>
    private void QuickLoad()
    {
        string? path = _saveFolder is null ? null : System.IO.Path.Combine(_saveFolder, QuickSaveName + SaveFile.Extension);
        if (path is null || !System.IO.File.Exists(path))
        {
            SayInTheLog(NoQuickSave);
            return;
        }

        LoadFromThePause(path);
    }

    /// <summary>
    /// ⭐ F5 and F7 (D816) — <b>a probe line</b>: F5 writes this village's quicksave (into a scratch folder the probe sets,
    /// then deletes), and F7 with no quicksave says so and loads nothing. F7 with one reloads the scene, which a probe
    /// cannot survive — that half is Joe's to play.
    /// </summary>
    private string F5SavesAndF7SaysWhenThereIsNothing()
    {
        var faults = new List<string>();
        string? folderWas = _saveFolder;
        string scratch = ProjectSettings.GlobalizePath("user://probe-quicksave");
        System.IO.Directory.CreateDirectory(scratch);
        string quick = System.IO.Path.Combine(scratch, QuickSaveName + SaveFile.Extension);
        try
        {
            _saveFolder = scratch;
            _UnhandledKeyInput(new InputEventKey { Keycode = Key.F5, Pressed = true });

            // ⭐ Every F5 says its line (Joe's play note 8, D894) — the second and the third say the same sentence, and both
            // are in the log; a brush's repeat is still said once.
            int TimesSaid(string line) => _villageLog.GetParsedText().Split(line).Length - 1;
            string again = $"Saved as {QuickSaveName}, replacing the earlier save of that name. {_loop.World.Clock.SeasonAndYear()}.";
            int before = TimesSaid(again);
            _UnhandledKeyInput(new InputEventKey { Keycode = Key.F5, Pressed = true });
            _UnhandledKeyInput(new InputEventKey { Keycode = Key.F5, Pressed = true });
            if (TimesSaid(again) - before != 2)
            {
                faults.Add($"two more F5s said \"{again}\" {TimesSaid(again) - before} times, not twice");
            }

            const string Stroke = "A posed refusal, the probe's.";
            SayInTheLog(Stroke);
            SayInTheLog(Stroke);
            if (TimesSaid(Stroke) != 1)
            {
                faults.Add($"a stroke's repeated refusal was said {TimesSaid(Stroke)} times, not once");
            }

            if (!System.IO.File.Exists(quick))
            {
                faults.Add("F5 wrote no quicksave");
            }
            else if (SaveFile.ReadHeader(quick).Refusal is string refused)
            {
                faults.Add($"the quicksave does not read back: {refused}");
            }

            System.IO.File.Delete(quick);
            string saidBefore = _lastSaidInTheLog;
            _UnhandledKeyInput(new InputEventKey { Keycode = Key.F7, Pressed = true });
            if (_lastSaidInTheLog != NoQuickSave || _saveToOpen is not null)
            {
                faults.Add($"F7 with no quicksave said '{(_lastSaidInTheLog == saidBefore ? "nothing" : _lastSaidInTheLog)}'{(_saveToOpen is null ? string.Empty : " and set a load going")}");
            }
        }
        finally
        {
            _saveFolder = folderWas;
            System.IO.Directory.Delete(scratch, recursive: true);
        }

        return faults.Count == 0
            ? "[widths] quicksave: ✅ F5 writes the village's quicksave and it reads back, and every F5 says its line; F7 with none says so and loads nothing"
            : $"[widths] quicksave: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>This village's folder: its name and its seed, so two Ashfords are two folders (§7).</summary>
    private void BeginSaving() =>
        _saveFolder = SampleSaveFolder is string scratch ? scratch : NothingIsWritten ? null : System.IO.Path.Combine(SavesRoot, FolderFor(_loop.World.Name, _shareCode));

    /// <summary>A folder name from the village's name and its seed's words — lower case, letters and digits and dashes.</summary>
    internal static string FolderFor(string villageName, string shareCode)
    {
        int mark = shareCode.IndexOf(SeedText.SettingsMark, StringComparison.Ordinal);
        string seed = mark < 0 ? shareCode : shareCode[..mark];
        return $"{Slug(villageName)}-{Slug(seed)}".Trim('-');
    }

    private static string Slug(string text)
    {
        var slug = new StringBuilder();
        foreach (char c in text.Trim().ToLowerInvariant())
        {
            slug.Append(char.IsAsciiLetterOrDigit(c) ? c : '-');
        }

        string once = slug.ToString();
        while (once.Contains("--", StringComparison.Ordinal))
        {
            once = once.Replace("--", "-", StringComparison.Ordinal);
        }

        return once.Trim('-');
    }

    /// <summary>The village as a save, stamped with this build and the real time — the view's, never the sim's.</summary>
    private System.Text.Json.Nodes.JsonObject CaptureTheVillage()
    {
        System.Text.Json.Nodes.JsonObject document =
            SaveGame.Capture(_loop, BuildVersion, DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), _shareCode);

        // ⭐ The view's own section (hud.md §8.3, D880): what the player has looked at, beside the village, never hashed.
        document["view"] = TheViewSection();
        return document;
    }

    /// <summary>
    /// Step <paramref name="ticks"/>, stopping at the turn of a year to autosave — <b>after the tick that turns
    /// it, before the next</b> (§7), however many ticks a frame carries at 10×.
    /// </summary>
    private void StepAndAutosave(int ticks)
    {
        int perYear = _loop.World.Config.TicksPerYear;
        while (ticks > 0)
        {
            int toTheTurn = perYear - (int)(_loop.World.Tick % (ulong)perYear);
            int now = Math.Min(ticks, toTheTurn);
            _loop.Step(now);
            ticks -= now;
            if (_loop.World.Tick % (ulong)perYear == 0)
            {
                Autosave($"Spring, Year {_loop.World.Clock.Year}");
            }
        }
    }

    /// <summary>An autosave, rotated (§7). A disk that says no is said in the log; the older autosaves stand.</summary>
    private void Autosave(string when, bool leaving = false)
    {
        if (_saveFolder is null || _halted)
        {
            return;
        }

        try
        {
            _frameWatch.Hitched("an autosave");
            string written = SaveFile.WriteAutosave(_saveFolder, CaptureTheVillage(), AutosavesKept);
            _loop.World.Log(LogLevel.Info, "shell", $"Autosaved ({when}) to {written}.");
            PictureTheVillage(leaving);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            CouldNotSave(ex);
        }
    }

    /// <summary>
    /// A named save from the pause screen — or, on a village that stopped on an error, the refusal (§7): there is
    /// nothing sound to save, and the last autosave is the way back.
    /// </summary>
    /// <returns>
    /// ⭐ The sentence the player reads, and whether it saved (D518). It used to say <i>"Saved as …"</i> only to the
    /// audit file: the village log on screen shows <c>"life"</c> entries and nothing else, so the player never saw it.
    /// </returns>
    private (string Said, bool Saved) SaveUnderAName(string name)
    {
        if (_halted)
        {
            SimClock last = SimClock.FromTick(_loop.World.Tick - (_loop.World.Tick % (ulong)_loop.World.Config.TicksPerYear), _loop.World.Config);
            string refused = $"The village stopped on an error, so it can't be saved. The last autosave is from Year {last.Year}.";
            SayInTheLog(refused, everyTime: true);
            return (refused, false);
        }

        if (_saveFolder is null)
        {
            return ("Nothing is saved while the probe runs.", false);
        }

        string stem = Slug(name);
        if (stem.Length == 0)
        {
            stem = $"year-{_loop.World.Clock.Year}";
        }

        string path = System.IO.Path.Combine(_saveFolder, stem + SaveFile.Extension);
        bool replacing = System.IO.File.Exists(path);
        try
        {
            SaveFile.Write(path, CaptureTheVillage());
            _loop.World.Log(LogLevel.Info, "shell", $"Saved as {stem} — {path}.");
            PictureTheVillage(leaving: false);
            string said = $"Saved as {stem}{(replacing ? ", replacing the earlier save of that name" : string.Empty)}. {_loop.World.Clock.SeasonAndYear()}.";
            SayInTheLog(said, everyTime: true);
            return (said, true);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            return (CouldNotSave(ex), false);
        }
    }

    private string CouldNotSave(Exception ex)
    {
        string sentence = $"The village could not be saved ({ex.Message}). The last save still stands.";
        SayInTheLog(sentence, everyTime: true);
        _audit.Log(_loop.World.Tick, LogLevel.Error, "shell", $"{sentence} {ex}");
        GD.PushError($"[Kith] {sentence}");
        return sentence;
    }

    /// <summary>⭐ Quitting writes the autosave (§7) — a village is never lost to the window's ✕ — and its picture (A236).</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            TheWindowIsClosing();
        }
        else if (what == NotificationEnterTree)
        {
            GetTree().AutoAcceptQuit = false; // the ✕ is answered above, once the picture is written
        }
    }

    /// <summary>
    /// A name and <i>Save</i> — on the pause screen since D516 (Joe, D508: in Settings <i>"until the pause screen
    /// exists"</i>) — and, under them, the line that says what happened (D518). Enter in the box saves too.
    /// </summary>
    /// <param name="body">Where the rows go.</param>
    /// <remarks>
    /// ⚠️ D518's refill after a save is gone (D805): the pause screen's Load… reads the list each time it opens, so a
    /// save just made is on it without being told.
    /// </remarks>
    private (Button Save, Label Said) AddTheSaveRow(VBoxContainer body)
    {
        var row = new HBoxContainer();
        var name = new LineEdit
        {
            PlaceholderText = $"a name, or year-{_loop.World.Clock.Year}",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        name.AddThemeFontSizeOverride("font_size", 12);
        row.AddChild(name);
        var save = new Button { Text = "Save", TooltipText = "Save the village under this name" };
        save.AddThemeFontSizeOverride("font_size", 12);
        row.AddChild(save);
        body.AddChild(row);

        var said = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Visible = false,
            CustomMinimumSize = new Vector2(260, 0),
        };
        said.AddThemeFontSizeOverride("font_size", 12);
        body.AddChild(said);
        body.AddChild(Caption($"It also saves itself every spring and when you quit — the last {AutosavesKept} are kept."));

        void Saving()
        {
            (string sentence, bool saved) = SaveUnderAName(name.Text);
            said.Text = sentence;
            UiLook.Tint(said, saved ? UiLook.Saved : UiLook.Refused);
            said.Visible = true;
        }

        save.Pressed += Saving;
        name.TextSubmitted += _ => Saving();
        return (save, said);
    }

    // ---------------------------------------------------------------
    //  The probe's `save:` line (§9)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The village saved to a scratch folder, opened again through the game's own door, and compared:
    /// the hash, the tick, and the list line that would offer it. Never the player's folder (§9).
    /// </summary>
    private string TheVillageSavesAndLoads()
    {
        string scratch = ProjectSettings.GlobalizePath("user://probe-saves");
        try
        {
            string path = System.IO.Path.Combine(scratch, "probe" + SaveFile.Extension);
            SaveFile.Write(path, CaptureTheVillage());
            SaveOpened opened = SaveFile.Open(path, _loop.World.Config);
            if (opened.Loop is null)
            {
                return $"[widths] save: ❌ the probe's own save was refused — {opened.Refusal} ({opened.Detail})";
            }

            ulong live = StateHash.Compute(_loop.World);
            ulong loaded = StateHash.Compute(opened.Loop.World);
            SaveOpened header = SaveFile.ReadHeader(path);
            long bytes = new System.IO.FileInfo(path).Length;
            bool ok = live == loaded && opened.Loop.World.Tick == _loop.World.Tick && header.Header?.Build == BuildVersion;
            return ok
                ? $"[widths] save: ✅ tick {_loop.World.Tick:N0} saved ({bytes / 1024} KB) and opened again, hash {loaded}; the list reads it as built by {BuildVersion}"
                : $"[widths] save: ❌ saved hash {live} tick {_loop.World.Tick}, opened hash {loaded} tick {opened.Loop.World.Tick}, build {header.Header?.Build}";
        }
        finally
        {
            if (System.IO.Directory.Exists(scratch))
            {
                System.IO.Directory.Delete(scratch, recursive: true);
            }
        }
    }
}
