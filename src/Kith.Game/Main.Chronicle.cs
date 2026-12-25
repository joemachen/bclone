using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The Chronicle window (`chronicle.md §3.5`, piece 4, D1150) — on the windows column from Year 1, never behind the town hall: two
/// pages, <b>People</b> (the valley's families by surname, the living families first, each name a person's page; a name to find
/// someone) and <b>The valley</b> (the run told back a year at a time, <see cref="SimWorld.TheValleysHistory"/>).
/// </summary>
/// <remarks>
/// Written when it opens and once a game day while it is open — People only when somebody has come or gone (the roster's count or the
/// living's changed), so a thousand names are not laid again for nothing; The valley each day it is shown.
/// </remarks>
public partial class Main
{
    private const float ChronicleWidth = 640f, ChronicleTallest = 520f;

    /// <summary>Inside the window's skin, and inside that its scroll bar's room.</summary>
    private const float ChronicleInside = ChronicleWidth - 48f, ChronicleText = ChronicleInside - 32f;

    private sealed class ChronicleWindow
    {
        public required PanelContainer Panel { get; init; }

        public required Button PeopleTab { get; init; }

        public required Button ValleyTab { get; init; }

        public required Control PeoplePage { get; init; }

        public required VBoxContainer Families { get; init; }

        public required LineEdit Find { get; init; }

        public required ScrollContainer ValleyPage { get; init; }

        public required VBoxContainer Years { get; init; }

        /// <summary>Each family's box and its names, with what a search matches them by.</summary>
        public List<(Control Box, List<(LinkButton Name, string Matches)> Names)> Shown { get; } = new();

        /// <summary>The roster as People was last written: how many have ever lived here, and how many live.</summary>
        public (int Ever, int Living) PeopleWrittenFor { get; set; } = (-1, -1);

        public ulong ValleyWrittenOnDay { get; set; } = ulong.MaxValue;

        /// <summary>The songs (D1324): their tab, hidden until one has been sung; their page; and how many it was last written for, and which is hummed.</summary>
        public required Button SongsTab { get; init; }

        public required ScrollContainer SongsPage { get; init; }

        public required VBoxContainer Songs { get; init; }

        public (int Sung, int Humming) SongsWrittenFor { get; set; } = (-1, -1);

        public int ValleyLines { get; set; }
    }

    private ChronicleWindow? _chronicle;

    /// <summary>Open the Chronicle — on The valley when asked (the empty valley's banner), else on whichever page it was left.</summary>
    private void OpenTheChronicle(bool onTheValley = false)
    {
        ChronicleWindow w = EnsureTheChronicle();
        bool opens = !w.Panel.Visible;
        if (onTheValley)
        {
            w.ValleyTab.ButtonPressed = true;
        }

        w.Panel.Visible = true;
        RaiseToTheFront(w.Panel);
        w.ValleyWrittenOnDay = ulong.MaxValue;
        w.SongsWrittenFor = (-1, -1);
        RefreshTheChronicle(_loop.World);
        if (opens)
        {
            OpenAt(w.Panel, new Vector2(Edge + DefaultPanelWidth + 24f, TopOfTheLeftColumn() + 12f), ChronicleTallest + 110f);
        }
    }

    private ChronicleWindow EnsureTheChronicle()
    {
        if (_chronicle is not null)
        {
            return _chronicle;
        }

        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, Visible = false, CustomMinimumSize = new Vector2(ChronicleWidth, 0) };
        panel.AddThemeStyleboxOverride("panel", PanelSkin());
        VBoxContainer column = Down(6);
        panel.AddChild(column);

        HBoxContainer head = Across(6);
        head.MouseFilter = MouseFilterEnum.Stop;
        Label grip = Muted("⋮⋮");
        grip.TooltipText = "Drag to move this window"; // the Menu's grips' words (D1290)
        grip.MouseFilter = MouseFilterEnum.Stop;
        grip.MouseDefaultCursorShape = CursorShape.Move;
        head.AddChild(grip);
        Label title = InTheHeadingFace("Chronicle", 20);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.MouseFilter = MouseFilterEnum.Stop;
        head.AddChild(title);
        var close = new Button { Text = "✕", Flat = true, TooltipText = "Close this window" }; // the Menu's windows' words (D1290)
        head.AddChild(close);
        UiLook.WindowHead(head, grip, title, close);
        column.AddChild(head);

        HBoxContainer tabs = Across(4);
        var group = new ButtonGroup();
        var peopleTab = new Button { Text = "People", ToggleMode = true, ButtonGroup = group, ButtonPressed = true, Flat = true, FocusMode = FocusModeEnum.None, TooltipText = "The valley's families, the living first — a name opens their page" };
        var valleyTab = new Button { Text = "The valley", ToggleMode = true, ButtonGroup = group, Flat = true, FocusMode = FocusModeEnum.None, TooltipText = "The valley's story, a year at a time" };
        UiLook.Header(peopleTab);
        UiLook.Header(valleyTab);
        tabs.AddChild(peopleTab);
        tabs.AddChild(valleyTab);

        // ⭐ The songs sung here (D1324) — the tab shows once there is one, so it gives nothing away before.
        var songsTab = new Button { Text = "Songs", ToggleMode = true, ButtonGroup = group, Flat = true, FocusMode = FocusModeEnum.None, Visible = false, TooltipText = "Every song the minstrel has sung of this village" };
        UiLook.Header(songsTab);
        foreach (Button tab in new[] { peopleTab, valleyTab, songsTab })
        {
            UiLook.Tab(tab); // the oak's tabs (alternate-ui.md §2 row 4, A577)
        }

        tabs.AddChild(songsTab);
        column.AddChild(tabs);

        // People: a name to find someone, then the families.
        VBoxContainer people = Down(6);
        var find = new LineEdit { PlaceholderText = "Find a name", ClearButtonEnabled = true, CustomMinimumSize = new Vector2(240f, 0) };
        people.AddChild(find);
        var peopleScroll = new ScrollContainer { CustomMinimumSize = new Vector2(ChronicleInside, ChronicleTallest), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        VBoxContainer families = Down(10);
        families.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        peopleScroll.AddChild(families);
        people.AddChild(peopleScroll);
        column.AddChild(people);

        // The valley: the run, a year at a time.
        var valleyScroll = new ScrollContainer { CustomMinimumSize = new Vector2(ChronicleInside, ChronicleTallest + 34f), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, Visible = false };
        VBoxContainer years = Down(6);
        years.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        valleyScroll.AddChild(years);
        column.AddChild(valleyScroll);

        // The songs: newest first, in the words they were sung in.
        var songsScroll = new ScrollContainer { CustomMinimumSize = new Vector2(ChronicleInside, ChronicleTallest + 34f), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, Visible = false };
        VBoxContainer songs = Down(14);
        songs.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        songsScroll.AddChild(songs);
        column.AddChild(songsScroll);

        var w = new ChronicleWindow
        {
            Panel = panel, PeopleTab = peopleTab, ValleyTab = valleyTab, PeoplePage = people, Families = families, Find = find,
            ValleyPage = valleyScroll, Years = years, SongsTab = songsTab, SongsPage = songsScroll, Songs = songs,
        };
        foreach (Button tab in new[] { peopleTab, valleyTab, songsTab })
        {
            tab.Toggled += on =>
            {
                if (on)
                {
                    people.Visible = peopleTab.ButtonPressed;
                    valleyScroll.Visible = valleyTab.ButtonPressed;
                    songsScroll.Visible = songsTab.ButtonPressed;
                    RefreshTheChronicle(_loop.World);
                }
            };
        }

        find.TextChanged += text => FindInTheChronicle(w, text);
        MakeDraggable(grip, panel);
        MakeDraggable(title, panel);
        close.Pressed += () => panel.Visible = false;
        panel.MouseEntered += () => RaiseToTheFront(panel);
        AddChild(panel);
        FitBelowTheHead(panel, column, "the chronicle", dialed: false); // D1262: never taller than the game's window
        foreach (ScrollContainer page in new[] { peopleScroll, valleyScroll, songsScroll })
        {
            LetTheListGive(panel, page);
        }

        _chronicle = w;
        return w;
    }

    /// <summary>Write the shown page — People when somebody has come or gone, The valley once a game day.</summary>
    private void RefreshTheChronicle(SimWorld world)
    {
        if (_chronicle is not { Panel.Visible: true } w)
        {
            return;
        }

        // ⭐ D1324: no songs — a village that has had none, or another one loaded — no tab, and never left standing on its page.
        w.SongsTab.Visible = world.Songs.Count > 0;
        if (!w.SongsTab.Visible && w.SongsPage.Visible)
        {
            w.PeopleTab.ButtonPressed = true;
        }

        if (w.SongsPage.Visible)
        {
            (int, int) sung = (world.Songs.Count, world.Minstrel?.Humming ?? -1);
            if (sung != w.SongsWrittenFor)
            {
                w.SongsWrittenFor = sung;
                WriteTheSongs(w, world);
            }
        }
        else if (w.PeoplePage.Visible)
        {
            (int, int) roster = (world.Villagers.Count, world.Population);
            if (roster != w.PeopleWrittenFor)
            {
                w.PeopleWrittenFor = roster;
                WriteTheFamilies(w, world);
            }
        }
        else
        {
            ulong day = world.Tick / (ulong)Mathf.Max(1, world.Config.TicksPerDay);
            if (day != w.ValleyWrittenOnDay)
            {
                w.ValleyWrittenOnDay = day;
                WriteTheValley(w, world);
            }
        }
    }

    /// <summary>A family's heading in the chronicle: its shield, faded when nobody of the name is left (`family-sigils.md §6`), its name and its count.</summary>
    private static HBoxContainer FamilyHeading(FamilyLine family)
    {
        HBoxContainer heading = Across(8);
        heading.AddChild(FamilyShields.Put(FamilyShields.Slot(30f), family.Surname, gone: family.Living.Count == 0));
        heading.AddChild(InTheHeadingFace(family.Surname.Length > 0 ? family.Surname : "Without a family name", 17));
        string count = family.Living.Count == 0 ? $"none living · {family.Gone.Count} gone"
            : family.Gone.Count == 0 ? $"{family.Living.Count} living"
            : $"{family.Living.Count} living · {family.Gone.Count} gone";
        heading.AddChild(Muted(count));
        return heading;
    }

    /// <summary>People: a box a family — its name and how many live and are gone, then its names, the living inked and the gone faded.</summary>
    private void WriteTheFamilies(ChronicleWindow w, SimWorld world)
    {
        EmptyOut(w.Families);
        w.Shown.Clear();
        foreach (FamilyLine family in world.TheFamilies())
        {
            VBoxContainer box = Down(2);
            box.AddChild(FamilyHeading(family));
            var row = new HFlowContainer();
            row.AddThemeConstantOverride("h_separation", 14);
            var names = new List<(LinkButton, string)>();
            foreach (Villager v in family.Living.Concat(family.Gone))
            {
                string said = v.Alive ? $"{v.Name} {v.AgeYears}" : v.LeftAtTick is not null ? $"{v.Name}, left" : $"{v.Name} † {v.AgeYears}";
                var link = new LinkButton { Text = said, Underline = LinkButton.UnderlineMode.OnHover, TooltipText = world.LifeHeading(v), FocusMode = FocusModeEnum.None };
                if (!v.Alive)
                {
                    link.AddThemeColorOverride("font_color", UiLook.Ghost);
                }

                int id = v.Id;
                link.Pressed += () => OpenThePersonPage(id);
                row.AddChild(link);
                names.Add((link, v.FullName));
            }

            box.AddChild(row);
            w.Families.AddChild(box);
            w.Shown.Add((box, names));
        }

        FindInTheChronicle(w, w.Find.Text);
    }

    /// <summary>A name to find someone: only the names that hold it, and only the families with one; empty, everyone.</summary>
    private static void FindInTheChronicle(ChronicleWindow w, string text)
    {
        string wanted = text.Trim();
        foreach ((Control box, List<(LinkButton Name, string Matches)> names) in w.Shown)
        {
            bool any = false;
            foreach ((LinkButton name, string matches) in names)
            {
                name.Visible = wanted.Length == 0 || matches.Contains(wanted, StringComparison.OrdinalIgnoreCase);
                any |= name.Visible;
            }

            box.Visible = any;
        }
    }

    /// <summary>The songs (D1324): newest first — the title, the year, and the words as they were sung.</summary>
    private static void WriteTheSongs(ChronicleWindow w, SimWorld world)
    {
        EmptyOut(w.Songs);
        for (int i = world.Songs.Count - 1; i >= 0; i--)
        {
            SungSong song = world.Songs[i];
            VBoxContainer box = Down(2);
            HBoxContainer head = Across(10);
            head.AddChild(InTheHeadingFace(song.Title, 16));
            head.AddChild(Muted(song.Hummed ? $"Year {song.Year} · hummed for a year" : $"Year {song.Year}"));
            box.AddChild(head);
            Label words = Wrapped(Body(string.Join("\n", song.Lines)));
            words.CustomMinimumSize = new Vector2(ChronicleText, 0);
            box.AddChild(words);
            w.Songs.AddChild(box);
        }
    }

    /// <summary>The valley: each year something happened, its number once and its sentences beside it.</summary>
    private static void WriteTheValley(ChronicleWindow w, SimWorld world)
    {
        EmptyOut(w.Years);
        List<HistoryLine> lines = world.TheValleysHistory();
        w.ValleyLines = lines.Count;
        if (lines.Count == 0)
        {
            w.Years.AddChild(Muted("Nothing the valley keeps has happened yet."));
            return;
        }

        int shown = int.MinValue;
        foreach (HistoryLine line in lines)
        {
            HBoxContainer row = Across(12);
            Label year = InTheHeadingFace(line.Year == shown ? string.Empty : $"Year {line.Year}", 16);
            year.CustomMinimumSize = new Vector2(84f, 0);
            row.AddChild(year);
            Label said = Wrapped(Body(line.Text));
            said.CustomMinimumSize = new Vector2(ChronicleText - 96f, 0);
            row.AddChild(said);
            w.Years.AddChild(row);
            shown = line.Year;
        }
    }
}
