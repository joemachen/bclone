using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The minstrel's songs (D1324, `specs/minstrels-and-bonfire.md §5, §6`): a click on them at the tavern, or the chip, opens the three
/// songs of this visit — the words, and the trade each would quicken — and the village hums the one the player chooses for a year.
/// </summary>
/// <remarks>
/// The carter's window's shape, built once and written as the village stands while it is open. ⛔ It never opens of itself and nothing
/// waits on it: with nobody choosing, the village hums the first. 🎨 The words are the systems lane's; the page's look is the art lane's.
/// </remarks>
public partial class Main
{
    private const float MinstrelWindowWidth = 520f;

    /// <summary>The minstrel's picture at the window's head (A541).</summary>
    private const float MinstrelPictureHigh = 112f;

    private sealed class MinstrelWindow
    {
        public required PanelContainer Panel { get; init; }

        public required Label Title { get; init; }

        public required Label Drawn { get; init; }

        public required TextureRect Picture { get; init; }

        public required List<(Label Name, Label Words, Label Does, Button Choose)> Songs { get; init; }

        public required Label Foot { get; init; }
    }

    private MinstrelWindow? _minstrelWindow;

    private Button _hearTheMinstrel = null!;

    /// <summary>The chip beside the carter's — while the minstrel sings and no song is chosen.</summary>
    private Button BuildTheMinstrelsChip()
    {
        _hearTheMinstrel = new Button { Visible = false, FocusMode = Control.FocusModeEnum.None };
        _hearTheMinstrel.AddThemeFontSizeOverride("font_size", 12);
        _hearTheMinstrel.Pressed += () =>
        {
            if (_map.WhereTheMinstrelIs(_loop.World) is Vector2 at)
            {
                _map.CentreOn(at);
            }

            HearTheMinstrel();
        };
        return _hearTheMinstrel;
    }

    /// <summary>A click on them or the chip: open their songs.</summary>
    private void HearTheMinstrel()
    {
        SimWorld world = _loop.World;
        if (!world.MinstrelWaitsForAChoice)
        {
            return;
        }

        MinstrelWindow w = EnsureTheMinstrelsWindow();
        bool opens = !w.Panel.Visible;
        w.Panel.Visible = true;
        RaiseToTheFront(w.Panel);
        RefreshTheMinstrelsWindow(world);
        if (opens)
        {
            w.Panel.Position = WhollyOnScreen(
                new Vector2(Edge + DefaultPanelWidth + CardWidth + 32f, TopOfTheLeftColumn() + 26f),
                new Vector2(MinstrelWindowWidth + Edge, w.Panel.GetCombinedMinimumSize().Y + Edge),
                Size);
        }
    }

    /// <summary>The chip's words, set only when they change, and the window while it is open.</summary>
    private void ShowTheMinstrel(SimWorld world)
    {
        bool shows = world.MinstrelWaitsForAChoice;
        string text = shows ? $"{world.Config.MinstrelName} is singing at the tavern — choose a song" : string.Empty;
        if (_hearTheMinstrel.Text != text)
        {
            _hearTheMinstrel.Text = text;
            _hearTheMinstrel.TooltipText = shows
                ? $"Three songs about this village. The one you choose is hummed for a year, and the trade in it works {world.FasterInWords()} faster."
                : string.Empty;
        }

        if (_hearTheMinstrel.Visible != shows)
        {
            _hearTheMinstrel.Visible = shows;
        }

        RefreshTheMinstrelsWindow(world);
    }

    private MinstrelWindow EnsureTheMinstrelsWindow()
    {
        if (_minstrelWindow is not null)
        {
            return _minstrelWindow;
        }

        const float inside = MinstrelWindowWidth - 40f;
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, Visible = false, CustomMinimumSize = new Vector2(MinstrelWindowWidth, 0) };
        panel.AddThemeStyleboxOverride("panel", CardSkin(true));
        VBoxContainer column = Down(8);
        panel.AddChild(column);

        HBoxContainer head = Across(6);
        head.MouseFilter = MouseFilterEnum.Stop;
        Label grip = Muted("⋮⋮");
        grip.TooltipText = "Drag to move this window"; // the Menu's grips' words (D1290)
        grip.MouseFilter = MouseFilterEnum.Stop;
        grip.MouseDefaultCursorShape = CursorShape.Move;
        head.AddChild(grip);
        Label title = Body(string.Empty);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.MouseFilter = MouseFilterEnum.Stop;
        head.AddChild(title);
        var close = new Button { Text = "✕", Flat = true, TooltipText = "Close this window" }; // the Menu's windows' words (D1290)
        head.AddChild(close);
        column.AddChild(head);

        Label drawn = Wrapped(Muted(string.Empty));
        drawn.CustomMinimumSize = new Vector2(inside - MinstrelPictureHigh - 12f, 0);
        drawn.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        TextureRect picture = MinstrelPortrait.Slot(MinstrelPictureHigh);
        HBoxContainer who = Across(12);
        who.AddChild(picture);
        who.AddChild(drawn);
        column.AddChild(who);

        var songs = new List<(Label, Label, Label, Button)>();
        for (int i = 0; i < 3; i++)
        {
            VBoxContainer row = Down(2);
            Label name = InTheHeadingFace(string.Empty, 16);
            Label words = Wrapped(Body(string.Empty));
            words.CustomMinimumSize = new Vector2(inside, 0);
            Label does = Wrapped(Muted(string.Empty));
            does.CustomMinimumSize = new Vector2(inside, 0);
            var choose = new Button { Text = "Hum this one", SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
            int at = i;
            choose.Pressed += () =>
            {
                _loop.World.ChooseTheSong(at);
                ShowTheMinstrel(_loop.World);
            };
            row.AddChild(name);
            row.AddChild(words);
            row.AddChild(does);
            row.AddChild(choose);
            column.AddChild(row);
            songs.Add((name, words, does, choose));
        }

        Label foot = Wrapped(Muted(string.Empty));
        foot.CustomMinimumSize = new Vector2(inside, 0);
        column.AddChild(foot);

        MakeDraggable(grip, panel);
        MakeDraggable(title, panel);
        close.Pressed += () => panel.Visible = false;
        panel.MouseEntered += () => RaiseToTheFront(panel);
        AddChild(panel);
        FitBelowTheHead(panel, column, "the minstrel's songs", dialed: false); // D1262: never taller than the game's window
        _minstrelWindow = new MinstrelWindow { Panel = panel, Title = title, Drawn = drawn, Picture = picture, Songs = songs, Foot = foot };
        return _minstrelWindow;
    }

    /// <summary>Write the window as the village stands, if it is open; close it once they have gone.</summary>
    private void RefreshTheMinstrelsWindow(SimWorld world)
    {
        if (_minstrelWindow is not { Panel.Visible: true } w)
        {
            return;
        }

        if (world.Minstrel is not { Visit: { Arrived: true, Leaving: false, Songs.Count: > 0 } visit } minstrel)
        {
            w.Panel.Visible = false;
            return;
        }

        string name = world.Config.MinstrelName;
        SetText(w.Title, $"{name} sings of {world.Name}");
        SetText(w.Drawn, (minstrel.Visits == 1 ? world.WhoDrewTheMinstrel(minstrel) : "Three new ones. The old ones are in the chronicle.")
            + (world.WhatTheSongsDo is string doing ? $"\n{doing}" : string.Empty));
        for (int i = 0; i < w.Songs.Count; i++)
        {
            (Label title, Label words, Label does, Button choose) = w.Songs[i];
            bool shown = i < visit.Songs.Count;
            title.GetParent<Control>().Visible = shown;
            if (!shown)
            {
                continue;
            }

            SungSong song = world.Songs[visit.Songs[i]];
            bool hummed = visit.Chosen && song == world.TheSongHummed;
            SetText(title, song.Title);
            SetText(words, string.Join("\n", song.Lines));
            SetText(does, hummed
                ? $"The village is humming it: {SkillNameOf(world, song)} goes {world.FasterInWords()} faster for a year."
                : $"Hummed for a year, {SkillNameOf(world, song)} goes {world.FasterInWords()} faster.");
            does.Visible = hummed || !visit.Chosen;
            choose.Visible = !visit.Chosen;
        }

        ulong leaves = visit.ArrivedAt + (ulong)(world.Config.MinstrelStaysDays * world.Config.TicksPerDay);
        int days = (int)Math.Max(0L, ((long)leaves - (long)world.Tick + world.Config.TicksPerDay - 1) / world.Config.TicksPerDay);
        string stays = $"{name} moves on in {days} {(days == 1 ? "day" : "days")}.";
        SetText(w.Foot, visit.Chosen ? stays : $"{stays} If you choose none, the village hums the first, {name}'s own favourite.");

        static void SetText(Label label, string text)
        {
            if (label.Text != text)
            {
                label.Text = text;
            }
        }
    }

    private static string SkillNameOf(SimWorld world, SungSong song) => world.Config.SkillWithId(song.Skill)?.Name ?? "the work";
}
