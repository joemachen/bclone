using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The carter's wares (W11, `specs/caravan.md §5.5`–§5.6, D1106): greeted — a click on him or the chip — he lays out three wares
/// and the village may take one. Each says what it is, what it does and his price from the stores, made goods first; a ware the
/// stores cannot pay for is greyed with what is short. At its head, what he recalls of his last visit (D1105, the historian).
/// </summary>
/// <remarks>
/// A small window in the post window's skin, built once and written as the village stands while it is open. 🎨 The words are the
/// systems lane's; his picture at its head is the art lane's (A542, `specs/caravan-art.md §11`).
/// </remarks>
public partial class Main
{
    private const float CarterWindowWidth = 520f;

    private sealed class CarterWindow
    {
        public required PanelContainer Panel { get; init; }

        public required Label Title { get; init; }

        public required Label Recalls { get; init; }

        /// <summary>His picture at the window's head (A542).</summary>
        public required TextureRect Picture { get; init; }

        public required List<(Label Name, Label Does, Label Price, Button Take)> Wares { get; init; }

        public required Label Foot { get; init; }
    }

    private CarterWindow? _carterWindow;

    private Button _greetTheCarter = null!;

    /// <summary>The chip beside the nomads' — while he stands waiting, or while his wares are laid out and nothing is taken.</summary>
    private Button BuildTheCartersChip()
    {
        _greetTheCarter = new Button { Visible = false, FocusMode = Control.FocusModeEnum.None };
        _greetTheCarter.AddThemeFontSizeOverride("font_size", 12);
        _greetTheCarter.Pressed += GreetTheCarterFromTheChip;
        return _greetTheCarter;
    }

    /// <summary>
    /// The chip pressed: the camera goes to him, then he is greeted (Joe's Willowdale note 6, D1165). A click on him on the map is
    /// already where he is, and leaves the camera be.
    /// </summary>
    private void GreetTheCarterFromTheChip()
    {
        if (_map.WhereTheCarterIs(_loop.World) is (Vector2 at, _))
        {
            _map.CentreOn(at);
        }

        GreetTheCarter();
    }

    /// <summary>A click on him or the chip: greet him if he waits, and open his wares.</summary>
    private void GreetTheCarter()
    {
        SimWorld world = _loop.World;
        if (world.Carter is not { Arrived: true, Leaving: false })
        {
            return;
        }

        world.GreetTheCarter();
        CarterWindow w = EnsureTheCartersWindow();
        bool opens = !w.Panel.Visible;
        w.Panel.Visible = true;
        RaiseToTheFront(w.Panel);
        RefreshTheCartersWindow(world);
        if (opens)
        {
            w.Panel.Position = WhollyOnScreen(
                new Vector2(Edge + DefaultPanelWidth + CardWidth + 32f, TopOfTheLeftColumn() + 26f),
                new Vector2(CarterWindowWidth + Edge, w.Panel.GetCombinedMinimumSize().Y + Edge),
                Size);

            // No taller than what he brought (A542): built with room for three wares, it kept the third's when he laid out two.
            Callable.From(w.Panel.ResetSize).CallDeferred();
        }

        ShowTheCarter(world);
    }

    /// <summary>The chip's words, set only when they change (the band's chip's rule — a same-text write relays the strip).</summary>
    private void ShowTheCarter(SimWorld world)
    {
        string text = world.Carter switch
        {
            { Arrived: true, Greeted: false, Leaving: false } => $"{world.CarterCalled(capital: true)} waits {world.WhereTheCarterStands} — greet him",
            { Arrived: true, Greeted: true, Leaving: false, Taken: < 0 } => $"{world.CarterCalled(capital: true)}'s wares",
            _ => string.Empty,
        };
        bool shows = text.Length > 0;
        if (_greetTheCarter.Text != text)
        {
            _greetTheCarter.Text = text;
            _greetTheCarter.TooltipText = shows
                ? "The wandering carter has drawn up his wagon and laid out what only he brings. Greet him here or with a click on him."
                : string.Empty;
        }

        if (_greetTheCarter.Visible != shows)
        {
            _greetTheCarter.Visible = shows;
        }

        RefreshTheCartersWindow(world);
    }

    private CarterWindow EnsureTheCartersWindow()
    {
        if (_carterWindow is not null)
        {
            return _carterWindow;
        }

        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, Visible = false, CustomMinimumSize = new Vector2(CarterWindowWidth, 0) };
        panel.AddThemeStyleboxOverride("panel", PanelSkin());
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        panel.AddChild(column);

        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop };
        head.AddThemeConstantOverride("separation", 6);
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
        UiLook.WindowHead(head, grip, title, close);
        column.AddChild(head);

        Label recalls = Wrapped(Muted(string.Empty));
        (HBoxContainer who, TextureRect picture) = VisitorPortrait.Beside(VisitorPortrait.Carter, recalls, CarterWindowWidth - 40f);
        column.AddChild(who);

        var wares = new List<(Label, Label, Label, Button)>();
        for (int i = 0; i < 3; i++)
        {
            var row = new VBoxContainer();
            row.AddThemeConstantOverride("separation", 2);
            Label name = Body(string.Empty);
            Label does = Wrapped(Muted(string.Empty));
            does.CustomMinimumSize = new Vector2(CarterWindowWidth - 40f, 0);
            Label price = Wrapped(Muted(string.Empty));
            price.CustomMinimumSize = new Vector2(CarterWindowWidth - 40f, 0);
            var take = new Button { Text = "Take it", SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
            int at = i;
            take.Pressed += () =>
            {
                if (_loop.World.TakeFromTheCarter(at) is string why)
                {
                    _carterWindow!.Foot.Text = why;
                }

                ShowTheCarter(_loop.World);
            };
            row.AddChild(name);
            row.AddChild(does);
            row.AddChild(price);
            row.AddChild(take);
            column.AddChild(row);
            wares.Add((name, does, price, take));
        }

        Label foot = Wrapped(Muted(string.Empty));
        foot.CustomMinimumSize = new Vector2(CarterWindowWidth - 40f, 0);
        column.AddChild(foot);

        MakeDraggable(grip, panel);
        MakeDraggable(title, panel);
        close.Pressed += () => panel.Visible = false;
        panel.MouseEntered += () => RaiseToTheFront(panel);
        AddChild(panel);
        FitBelowTheHead(panel, column, "the carter", dialed: false); // D1262: never taller than the game's window
        _carterWindow = new CarterWindow { Panel = panel, Title = title, Recalls = recalls, Picture = picture, Wares = wares, Foot = foot };
        return _carterWindow;
    }

    /// <summary>Write the window as the village stands, if it is open; close it once he has set off.</summary>
    private void RefreshTheCartersWindow(SimWorld world)
    {
        if (_carterWindow is not { Panel.Visible: true } w)
        {
            return;
        }

        if (world.Carter is not { Arrived: true, Greeted: true, Leaving: false } visit)
        {
            w.Panel.Visible = false;
            return;
        }

        SetText(w.Title, $"{world.CarterCalled(capital: true)}'s wares");
        CarterMemory? last = world.CarterRecord.Count >= 2 ? world.CarterRecord[^2] : null;
        string recalled = last is null ? string.Empty : world.WhatHeRecalls(last);
        SetText(w.Recalls, recalled.Length > 0 ? $"“{recalled}”" : "He has not been this way before.");
        for (int i = 0; i < w.Wares.Count; i++)
        {
            (Label name, Label does, Label price, Button take) = w.Wares[i];
            bool shown = i < visit.Wares.Count;
            name.GetParent<Control>().Visible = shown;
            if (!shown)
            {
                continue;
            }

            CarterWare ware = visit.Wares[i];
            (List<(Goods Goods, int Units)> paid, int shortBy) = world.CarterPriceOf(ware);
            string wareName = world.WareName(ware);
            SetText(name, char.ToUpperInvariant(wareName[0]) + wareName[1..] + (visit.Taken == i ? " — taken" : string.Empty));
            SetText(does, world.WhatTheWareDoes(ware));
            SetText(price, shortBy > 0
                ? $"His price is {world.Config.CarterWares[ware.Row].Worth} in trade; the stores are short by {shortBy}."
                : $"For {world.PriceInWords(paid)}, from the stores.");
            take.Disabled = visit.Taken >= 0 || shortBy > 0;
            take.Visible = visit.Taken < 0;
        }

        ulong leaves = visit.GreetedAt + (ulong)(world.Config.CarterStaysDays * world.Config.TicksPerDay);
        int days = (int)Math.Max(0L, ((long)leaves - (long)world.Tick + world.Config.TicksPerDay - 1) / world.Config.TicksPerDay);
        if (w.Foot.Text.Length == 0 || visit.Taken >= 0 || !w.Foot.Text.StartsWith("The ", StringComparison.Ordinal))
        {
            SetText(w.Foot, visit.Taken >= 0
                ? $"Taken. He moves on in {days} {(days == 1 ? "day" : "days")}."
                : $"The village may take one. He moves on in {days} {(days == 1 ? "day" : "days")}.");
        }

        static void SetText(Label label, string text)
        {
            if (label.Text != text)
            {
                label.Text = text;
            }
        }
    }
}
