using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE OAK'S FOUR BOARDS (<c>alternate-ui.md §2</c> rows 7–8, the build's step 2; Joe's call 2, A576: <i>"All as
/// recommended"</i> — four boards as pictured). In the oak look the strip's four groups are moved onto four boards, each capped in
/// bronze: the name on a signboard with the date on a plate across its foot; the year's dial and the speeds on paper (on dark wood until pass 7, A596); the
/// goods, each its icon and figure over its word; the people, the counts over their breakdown, the nomads' switch beside them.
/// ⚠️ <b>The same nodes, moved, never rebuilt:</b> every label, button and tick the strip's code sets, the probe asks and the
/// keyboard reaches is the one it was, so nothing in <c>Main.Strip.cs</c> or <c>Refresh</c> knows the look. The boards are the
/// flow's children in the groups' place, so the strip's own rules — its width, its wrapping a whole board onto a second line only
/// when one would reach the right column (D877), its tallest kept (D998) — hold for them as they did for the groups.
/// ⭐ <b>The oak's next pass</b> (A581, Joe: <i>"do 1-4 (top bar)"</i>, comparing step 2 with his picture): the four boards on one
/// row at his size, the people's on the right; the goods compact — each a larger icon with its figure beside it and no word, the
/// wax badge on the icon's shoulder, a <i>+</i> for <i>more ▾</i>; the dial a medallion; the name larger, in capitals, the date on
/// a ribbon. The people stand in columns, the counts over their partners, so their board is as short as the goods'.
/// </remarks>
public partial class Main
{
    /// <summary>The name's sign, the dial and the boards, as dressed — null in the parchment, for the probe.</summary>
    private (OakSign Sign, OakDial Dial, PanelContainer Speeds, PanelContainer Goods, PanelContainer People)? _oakBoards;

    /// <summary>
    /// The oak's boards and dial in the strip's place — nothing in a look without <c>top_boards</c>. Called once, where the strip is
    /// built (<c>BuildTopBars</c>), after its four groups.
    /// </summary>
    private void DressTheTopBoards()
    {
        if (!UiLook.TopBoards || _topStrip.GetChildCount() != 4
            || UiLook.BoardPart("board") is not { } paper
            || UiLook.BoardPart("sign_body") is not { } body || UiLook.BoardPart("sign_ribbon") is not { } ribbon
            || UiLook.NamedIcon("sign_crest") is not { } crest || UiLook.NamedIcon("dial") is not { } face
            || UiLook.NamedIcon("dial_pointer") is not { } hand)
        {
            return;
        }

        var nameAndTime = _topStrip.GetChild<HBoxContainer>(0);
        var goods = _topStrip.GetChild<HBoxContainer>(1);
        var people = _topStrip.GetChild<HBoxContainer>(2);
        var nomads = _topStrip.GetChild<HBoxContainer>(3);

        // No slip under the boards: they are the strip.
        _stripSlip.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());

        // ---- 1. the name on its signboard, larger and in capitals; the date on its ribbon ----
        Label name = nameAndTime.GetChildren().OfType<Label>().First(l => l != _clockLabel && l != _speedLabel);
        nameAndTime.RemoveChild(name);
        nameAndTime.RemoveChild(_clockLabel);
        name.AddThemeFontSizeOverride("font_size", OakBoards.NameSize);
        name.Uppercase = true; // shown so; its text is the village's name, as the strip's code and the probe read it
        UiLook.Tint(name, UiLook.BoardColour("sign_text", UiLook.Text));
        // ⭐ A593: gilt capitals in the reading face, bolder, with a dark edge and a drop of shadow — his Fernhollow's carved name
        if (UiLook.ReadingFace is { } reading)
        {
            name.AddThemeFontOverride("font", new FontVariation { BaseFont = reading, VariationEmbolden = OakBoards.NameEmbolden });
        }

        Color edge = UiLook.BoardColour("sign_edge", UiLook.Text);
        name.AddThemeColorOverride("font_outline_color", edge);
        name.AddThemeConstantOverride("outline_size", OakBoards.NameEdge);
        name.AddThemeColorOverride("font_shadow_color", edge with { A = 0.66f });
        name.AddThemeConstantOverride("shadow_offset_x", (int)OakBoards.NameDrop.X);
        name.AddThemeConstantOverride("shadow_offset_y", (int)OakBoards.NameDrop.Y);
        var sign = new OakSign(body, crest, ribbon, name, _clockLabel);

        // ---- 2. the dial and the speeds on paper (the strip's season icon gives way to the dial) — ⭐ pass 7 (A596), Joe: "the time bar
        // background should be white paper texture like everything else. leave the village name as the only thing without paper background" ----
        var dial = new OakDial(face, hand, () => DayOfTheYear(_loop.World));
        var speeds = (HBoxContainer)_speedButtons[0].Button.GetParent();
        speeds.AddThemeConstantOverride("separation", 2);
        nameAndTime.RemoveChild(speeds);
        nameAndTime.RemoveChild(_speedLabel);
        UiLook.Tint(_speedLabel, UiLook.Stopped); // the rubric on the paper, as every board's words
        PauseAsBars(_speedButtons[0].Button);
        EvenTheSpeeds(_speedButtons.Select(s => s.Button).Where(s => s.GetParent() == speeds).ToArray());
        var time = new HBoxContainer { Name = "OakTime" };
        time.AddThemeConstantOverride("separation", 6);
        time.AddChild(dial);
        time.AddChild(speeds);
        time.AddChild(_speedLabel);
        speeds.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;

        // ---- 3. the goods, compact: each a larger icon, its figure beside it, no word; more ▾ a + ----
        goods.AddThemeConstantOverride("separation", 5);
        float figures = FiguresRoom(_foodFigure);
        foreach (Node cell in goods.GetChildren())
        {
            if (cell is HBoxContainer row && row.GetChildCount() >= 3)
            {
                CompactTheCell(row, food: row.IsAncestorOf(_foodFigure), figures);
            }
        }

        if (goods.GetChildren().OfType<Button>().LastOrDefault() is { } more)
        {
            MoreAsAPlus(more);
        }

        // ---- 4. the people, in columns — each count over its partner — and the nomads' switch beside them ----
        var counts = new HBoxContainer { Name = "OakCounts" };
        counts.AddThemeConstantOverride("separation", 10);
        Node[] warnings = { _unhousedLabel, _runDownLabel };
        Node[] dryYear = { _dryYearDot, _dryYearIcon, _dryYearLabel };
        foreach (Node[] column in new[]
        {
            new Node[] { _populationCell.GetParent(), _householdsLabel },
            new Node[] { _adultsCell.GetParent(), _childrenCell.GetParent() },
            new Node[] { _inSchoolCell.GetParent(), _eldersCell.GetParent() },
        })
        {
            var stack = new VBoxContainer();
            stack.AddThemeConstantOverride("separation", 0);
            foreach (Node child in column)
            {
                people.RemoveChild(child);
                stack.AddChild(child);
            }

            counts.AddChild(stack);
        }

        // The passing counts — the unhoused and the run-down over the dry year — in a fourth column, shown while any are; the dry
        // year's dot, a separator on the strip's one line, says nothing at a column's head and is left empty.
        _dryYearDot.Text = string.Empty;
        var passing = new VBoxContainer();
        passing.AddThemeConstantOverride("separation", 0);
        foreach (Node[] line in new[] { warnings, dryYear })
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 4);
            foreach (Node child in line)
            {
                people.RemoveChild(child);
                row.AddChild(child);
            }

            passing.AddChild(row);
        }

        counts.AddChild(passing);
        if (people.GetChildCount() != 0)
        {
            GD.PushError($"the oak's people board left {people.GetChildCount()} of the strip's pieces behind");
        }

        // The headcounts as wide as their figures: the people's board ends the row, so nothing moves when one grows.
        foreach (Label figure in new[] { _populationCell, _adultsCell, _childrenCell, _inSchoolCell, _eldersCell })
        {
            AsWideAsItsFigure(figure);
        }

        // The nomads' switch: its tick and the painted nomads, its words in its tooltip; the visitors' chips hung under the board.
        _topStrip.RemoveChild(nomads);
        nomads.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        NomadsAsTheirIcon(_nomadsTick);
        var chips = new HBoxContainer { Name = "OakVisitors" };
        chips.AddThemeConstantOverride("separation", 6);
        foreach (Button chip in nomads.GetChildren().OfType<Button>().Where(b => b != _nomadsTick).ToArray())
        {
            nomads.RemoveChild(chip);
            chips.AddChild(chip);
        }

        var standing = new HBoxContainer();
        standing.AddThemeConstantOverride("separation", 10);
        standing.AddChild(counts);
        standing.AddChild(nomads);
        people.AddChild(new OakHang(standing, chips, OakBoards.BoardRoom.W + 4f));

        // ---- the four boards in the groups' place; the season icon and the rule parked, hidden ----
        var parked = new Control { Name = "OakParked", Visible = false };
        foreach (Node rest in nameAndTime.GetChildren())
        {
            nameAndTime.RemoveChild(rest);
            parked.AddChild(rest);
        }

        _topStrip.RemoveChild(nameAndTime);
        nameAndTime.QueueFree();
        _topStrip.RemoveChild(goods);
        _topStrip.RemoveChild(people);

        PanelContainer speedsBoard = OakBoards.Board(paper, time);
        speedsBoard.AddChild(parked);
        PanelContainer goodsBoard = OakBoards.Board(paper, goods);
        PanelContainer peopleBoard = OakBoards.Board(paper, people);
        foreach (Control board in new Control[] { sign, speedsBoard, goodsBoard, peopleBoard })
        {
            _topStrip.AddChild(board);
        }

        _oakBoards = (sign, dial, speedsBoard, goodsBoard, peopleBoard);
    }

    /// <summary>The day of the year (from 0) and the year's days — the dial's hand.</summary>
    private static (int Day, int Days) DayOfTheYear(SimWorld world)
    {
        int days = world.Config.DaysPerSeason;
        return (((int)world.Clock.Season * days) + world.Clock.DayOfSeason - 1, days * 4);
    }

    /// <summary>The room a compact figure keeps, logical px: five figures and a comma (<i>88,888</i>) in its own face and size.</summary>
    private static float FiguresRoom(Label figure) =>
        Mathf.Ceil(figure.GetThemeFont("font").GetStringSize(OakBoards.WidestFigure, HorizontalAlignment.Left, -1, figure.GetThemeFontSize("font_size")).X) + 1f;

    /// <summary>
    /// ⭐ A goods cell, compact (A581, Joe: <i>"Each good is a big icon with its number beside it and no word under it. Keep the red
    /// badge."</i>) — its icon larger, its figure beside it, the word hidden (the figure's tooltip names the good), the wax badge on
    /// the icon's shoulder; the food's runway under its figure. The same nodes, the cell the same node, so its showing and hiding
    /// (A208) are unchanged; the figure one width (D367) up to <i>88,888</i>.
    /// </summary>
    private static void CompactTheCell(HBoxContainer cell, bool food, float figures)
    {
        // A good: [icon, figure, word, mark]. The food: [icon, figure, word, runway].
        Node[] parts = cell.GetChildren().ToArray();
        if (parts.Length < 4 || parts[0] is not Control icon || parts[1] is not Label figure || parts[2] is not Label word || parts[3] is not Label last)
        {
            return;
        }

        foreach (Node part in parts)
        {
            cell.RemoveChild(part);
        }

        figure.HorizontalAlignment = HorizontalAlignment.Left;
        figure.ClipText = false;
        figure.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming; // a trimmed label counts no words toward its width
        figure.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        figure.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        figure.CustomMinimumSize = new Vector2(figures, 0f);
        word.Visible = false;

        // The icon larger, on a seat of its own size, the badge on its shoulder.
        var seat = new Control { Name = "OakIconSeat", CustomMinimumSize = new Vector2(OakBoards.GoodsIcon, OakBoards.GoodsIcon), MouseFilter = Control.MouseFilterEnum.Pass };
        seat.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        icon.CustomMinimumSize = Vector2.Zero;
        icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        seat.AddChild(icon);
        cell.AddChild(seat);
        if (food)
        {
            var stack = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            stack.AddThemeConstantOverride("separation", -3);
            stack.AddChild(figure);
            stack.AddChild(last);
            cell.AddChild(stack);
        }
        else
        {
            cell.AddChild(figure);
            last.CustomMinimumSize = new Vector2(OakBoards.BadgeSide, OakBoards.BadgeSide);
            last.Position = new Vector2(OakBoards.GoodsIcon - (OakBoards.BadgeSide * 0.6f), -OakBoards.BadgeSide * 0.35f);
            last.Size = last.CustomMinimumSize;
            seat.AddChild(last);
        }

        cell.AddChild(word);
        cell.AddThemeConstantOverride("separation", 3);
    }

    /// <summary>A headcount as wide as its figure, not the strip's fixed room (D367's room is for a row that goes on after it).</summary>
    private static void AsWideAsItsFigure(Label figure)
    {
        figure.ClipText = false;
        figure.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
        figure.CustomMinimumSize = Vector2.Zero;
    }

    /// <summary>
    /// The nomads' switch in the oak: its tick and the painted nomads (<c>moments/nomads.png</c>) where its words were — the words
    /// its text still, for the probe, unseen, and the first line of its tooltip. Its words where nothing is painted.
    /// </summary>
    private static void NomadsAsTheirIcon(CheckBox tick)
    {
        if (UiIcons.Find("moments", "nomads") is not { } nomads)
        {
            return;
        }

        tick.Icon = nomads;
        tick.AddThemeConstantOverride("icon_max_width", (int)OakBoards.NomadsIcon);
        tick.ClipText = true;
        tick.CustomMinimumSize = new Vector2(0f, OakBoards.NomadsIcon);
        foreach (string state in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color", "font_hover_pressed_color" })
        {
            tick.AddThemeColorOverride(state, Colors.Transparent);
        }

        if (!tick.TooltipText.StartsWith(tick.Text, StringComparison.OrdinalIgnoreCase))
        {
            tick.TooltipText = $"{char.ToUpperInvariant(tick.Text[0])}{tick.Text[1..]}. {tick.TooltipText}";
        }
    }

    /// <summary><c>more ▾</c> as the picture's <i>+</i> on a dark square (A581) — its popup, tooltip and press unchanged.</summary>
    private static void MoreAsAPlus(Button more)
    {
        more.Text = "+";
        more.AddThemeFontSizeOverride("font_size", 16);
        more.CustomMinimumSize = new Vector2(OakBoards.PlusSide, OakBoards.PlusSide);
        more.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        UiLook.Square(more);
        if (more.ThemeTypeVariation == OakLook.SquareVariation)
        {
            more.ThemeTypeVariation = OakLook.SpeedVariation; // its mark on the speeds' line (A622)
        }
    }

    /// <summary>Joe's game window in logical px (his 2560 × 1440) and his UI size — the size his row is held to (A581).</summary>
    private const float JoesWidth = 1422f, JoesUiScale = 0.75f;

    /// <summary>
    /// ⭐ The next pass's boards, worn (A581): every good compact — its icon on a seat, the badge on the seat, the figure beside it, no
    /// word shown — and <i>more ▾</i> a <i>+</i>; the visitors' chips hung under the people's board, adding nothing to the row; the
    /// nomads' switch its painted icon; and <b>the four boards on one row at Joe's size</b> (1,422 logical at 75 %), posed as a busy
    /// village of 199 — every good shown at <i>88,888</i>, the headcounts at 199, 130, 49, 15 and 20, 49 households, a blight year,
    /// a band waiting — and put back as it was.
    /// </summary>
    private string TheCompactBoardsStand((OakSign Sign, OakDial Dial, PanelContainer Speeds, PanelContainer Goods, PanelContainer People) dressed, List<string> faults)
    {
        foreach ((Goods goods, Control cell, Label held, Label mark) in _frontCells)
        {
            bool seated = cell.GetChildCount() > 0 && cell.GetChild(0) is Control { Name: var seat } && seat == "OakIconSeat" && cell.GetChild(0).IsAncestorOf(mark);
            bool beside = held.GetParent() == cell;
            bool wordless = !cell.GetChildren().OfType<Label>().Any(l => l != held && l.Visible);
            if (!seated || !beside || !wordless)
            {
                faults.Add($"the {goods} cell is not compact (the badge on the icon's seat {seated}, the figure beside it {beside}, no word shown {wordless})");
            }
        }

        if (_foodFigure.GetParent()?.GetParent() is not HBoxContainer food || food.GetChildren().OfType<Label>().Any(l => l.Visible)
            || _runwayLabel.GetParent() != _foodFigure.GetParent())
        {
            faults.Add("the food is not its icon and its figure over its runway, no word shown");
        }

        Button? more = dressed.Goods.GetChild(0).GetChildren().OfType<Button>().LastOrDefault();
        if (more is null || more.Text != "+" || more.ThemeTypeVariation != OakLook.SpeedVariation)
        {
            faults.Add($"more ▾ is {(more is null ? "gone" : $"\"{more.Text}\"")}, not a + on a dark square");
        }

        OakHang? hang = dressed.People.FindChildren("OakHang", nameof(Container), true, false).OfType<OakHang>().FirstOrDefault();
        if (hang is null || !hang.Chips.IsAncestorOf(_welcomeTheBand) || hang.Chips.GetChildCount() != 3
            || !hang.GetCombinedMinimumSize().IsEqualApprox(hang.Counts.GetCombinedMinimumSize())
            || !hang.Counts.IsAncestorOf(_nomadsTick) || _nomadsTick.Icon is null || !_nomadsTick.ClipText)
        {
            faults.Add("the visitors' chips do not hang under the people's board, or add to its width, or the nomads' switch is not its painted icon");
        }

        // ---- one row at Joe's size, posed as a busy village and put back ----
        var texts = new List<(Label Label, string Was)>();
        var shown = new List<(Control Control, bool Was)>();
        void Say(Label label, string text)
        {
            texts.Add((label, label.Text));
            label.Text = text;
        }

        void Show(Control control, bool on = true)
        {
            shown.Add((control, control.Visible));
            control.Visible = on;
        }

        foreach ((Goods _, Control cell, Label held, Label _) in _frontCells)
        {
            Show(cell);
            Say(held, OakBoards.WidestFigure);
        }

        Say(_foodFigure, OakBoards.WidestFigure);
        Say(_runwayLabel, "lasts 8 seasons");
        foreach ((Label count, string text) in new[] { (_populationCell, "199"), (_adultsCell, "130"), (_childrenCell, "49"), (_inSchoolCell, "15"), (_eldersCell, "20") })
        {
            Show(count.GetParent<Control>());
            Say(count, text);
        }

        Say(_householdsLabel, "·  49 households");
        Say(_dryYearLabel, "A blight year");
        Show(_dryYearLabel);
        Show(_unhousedLabel, false);
        Show(_runDownLabel, false);
        string bandWas = _welcomeTheBand.Text;
        _welcomeTheBand.Text = "Nomads wait at the old ford below the hill — welcome them";
        Show(_welcomeTheBand);

        float busy = StripOnOneLine();
        if (hang is not null && !hang.GetCombinedMinimumSize().IsEqualApprox(hang.Counts.GetCombinedMinimumSize()))
        {
            faults.Add($"with a band waiting the people's board is {hang.GetCombinedMinimumSize().X:F0} wide, its counts {hang.Counts.GetCombinedMinimumSize().X:F0}: the visitors' chips do not hang");
        }

        float was = _uiScale;
        _uiScale = JoesUiScale;
        float room = StripRoom(JoesWidth);
        _uiScale = was;

        for (int i = shown.Count - 1; i >= 0; i--)
        {
            shown[i].Control.Visible = shown[i].Was;
        }

        for (int i = texts.Count - 1; i >= 0; i--)
        {
            texts[i].Label.Text = texts[i].Was;
        }

        _welcomeTheBand.Text = bandWas;

        if (busy > room)
        {
            faults.Add($"a busy village's boards want {busy:F0} on one line, more than the {room:F0} of room at Joe's size (1,422 at {JoesUiScale * 100:F0}%)");
        }

        return $"the goods compact, more ▾ a +, the visitors hung, the nomads their icon; a busy village's row {busy:F0} of {room:F0} at Joe's size";
    }

    /// <summary>
    /// Every square on the speeds' board as wide as the widest (pass 6, A590, Joe: <i>"give each speed button the same width"</i>) — the
    /// pause and 1× were 26, 10× 35; the sky's sun beside them is not one. Measured once, here: their words are fixed (the pause's
    /// clipped), so the widest stays the widest.
    /// </summary>
    private static void EvenTheSpeeds(Button[] squares)
    {
        // Each on the speeds' own squares — the dark square with a slimmer room each side of its word — then all as wide as the widest.
        foreach (Button square in squares)
        {
            square.ThemeTypeVariation = OakLook.SpeedVariation;
        }

        // From the words themselves, not the squares' minimums: a variation just set is not yet in their theme's cache. The pause is
        // two drawn bars, its words clipped: its own floor (26) stands.
        float side = 0f;
        foreach (Button square in squares)
        {
            float word = square.ClipText ? 0f
                : square.GetThemeFont("font").GetStringSize(square.Text, HorizontalAlignment.Left, -1, square.GetThemeFontSize("font_size")).X;
            side = Mathf.Max(side, Mathf.Max(square.CustomMinimumSize.X, Mathf.Ceil(word + (2f * OakLook.SpeedRoom))));
        }

        foreach (Button square in squares)
        {
            square.CustomMinimumSize = new Vector2(side, square.CustomMinimumSize.Y);
        }
    }

    /// <summary>The pause bars' middle on their square: 2 px over it, level with the figures beside them (A622).</summary>
    private static Vector2 PauseMiddle(Button pause) => (pause.Size / 2f) - new Vector2(0f, 2f);

    /// <summary>
    /// Pause on its dark square as two bars, as the mocks draw it, cream or (held) lapis: its words <i>Pause</i> and <i>Paused</i>
    /// stay its text, for the probe and the keyboard, unseen; the tooltip says which.
    /// </summary>
    private static void PauseAsBars(Button pause)
    {
        pause.ClipText = true;
        pause.CustomMinimumSize = new Vector2(26f, 0f);
        foreach (string state in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color", "font_hover_pressed_color" })
        {
            pause.AddThemeColorOverride(state, Colors.Transparent);
        }

        pause.Draw += () =>
        {
            Color ink = pause.ButtonPressed ? ParchmentLook.Lapis : OakLook.Cream;
            Vector2 c = PauseMiddle(pause);
            float tall = Mathf.Round(pause.Size.Y * 0.42f);
            float wide = Mathf.Max(2f, Mathf.Round(pause.Size.X * 0.11f));
            pause.DrawRect(new Rect2(c.X - wide - 2f, c.Y - (tall / 2f), wide, tall), ink);
            pause.DrawRect(new Rect2(c.X + 2f, c.Y - (tall / 2f), wide, tall), ink);
        };
    }

    /// <summary>
    /// ⭐ The <c>oak look:</c> line's step 2 (rows 7–8): the boards' and the dial's parts are the oak's and the parchment has none, so
    /// its strip is today's; the hand stands in the season of its day, clockwise from spring at the top; the four season icons are
    /// painted; the name's cream reads on the sign's wood, every ink at the boards' paper edges and on the date's plate, and the
    /// lit red on the speeds' wood. Then the strip as it stands: in the parchment its four groups, no board; worn in the oak
    /// (<c>KITH_LOOK=oak</c>), the four boards in their order, each holding its pieces — the same nodes the strip's code sets — the
    /// hand at today, and the boards at most two lines at 1,280 and 1,422 wide, ending left of the right column.
    /// </summary>
    private string TheOakBoardsStand(Theme parchment, Theme oak, List<string> faults)
    {
        string t = UiLook.Type;
        static string FileOf(Resource? r) => (r is PaintedPatch p ? p.Texture : r as Texture2D)?.ResourcePath.GetFile() ?? "nothing";

        // ---- the parts: the oak's; none in the parchment ----
        if (parchment.HasConstant("top_boards", t) || oak.GetConstant("top_boards", t) != 1)
        {
            faults.Add("top_boards is not 1 in the oak alone");
        }

        foreach (string role in new[] { "board", "sign_body", "sign_ribbon" })
        {
            string o = oak.HasStylebox(role, t) ? FileOf(oak.GetStylebox(role, t)) : "nothing";
            if (parchment.HasStylebox(role, t) || o != role + ".png")
            {
                faults.Add($"{role} is {o} in the oak and {(parchment.HasStylebox(role, t) ? "something" : "nothing")} in the parchment");
            }
        }

        foreach (string icon in new[] { "sign_crest", "dial", "dial_pointer" })
        {
            string o = oak.HasIcon(icon, t) ? FileOf(oak.GetIcon(icon, t)) : "nothing";
            if (parchment.HasIcon(icon, t) || o != icon + ".png")
            {
                faults.Add($"{icon} is {o} in the oak, or the parchment has one");
            }
        }

        // ---- the dial: the hand in its day's season, clockwise from spring at the top right; the season icons painted ----
        const int perSeason = 30;
        foreach (int season in new[] { 0, 1, 2, 3 })
        {
            foreach (int day in new[] { season * perSeason, ((season + 1) * perSeason) - 1 })
            {
                float angle = OakBoards.HandAngle(day, perSeason * 4);
                if ((int)(angle / 90f) != season || angle <= 0f || angle >= 360f)
                {
                    faults.Add($"day {day} of the year turns the hand to {angle:F1}°, not into season {season}'s quarter");
                }
            }
        }

        // Each quarter's icon is its season's, in the calendar's order (the washes are painted spring, summer, autumn, winter clockwise).
        for (int q = 0; q < 4; q++)
        {
            if (OakBoards.SeasonIcons[q] != Kith.Sim.World.SeasonRules.Named((Kith.Sim.World.Season)q).ToLowerInvariant())
            {
                faults.Add($"the dial's quarter {q + 1} holds {OakBoards.SeasonIcons[q]}, not {Kith.Sim.World.SeasonRules.Named((Kith.Sim.World.Season)q)}");
            }
        }

        int painted = OakBoards.SeasonIcons.Count(s => UiIcons.Find("time", s) is not null);
        if (painted != 4)
        {
            faults.Add($"{painted} of the four season icons are painted");
        }

        // ---- the words: gilt on the sign's wood; every ink on the boards' paper (STOPPED's rubric among them, A596) and the ribbon ----
        double Worst(string part, Rect2I where, IEnumerable<Color> inks, int step = 6)
        {
            Texture2D? texture = oak.HasStylebox(part, t) ? (oak.GetStylebox(part, t) as PaintedPatch)?.Texture : null;
            if (OakPixels(texture) is not { } image)
            {
                faults.Add($"no painted {part} to read");
                return 0d;
            }

            double worst = double.MaxValue;
            for (int x = where.Position.X; x <= where.End.X; x += step)
            {
                for (int y = where.Position.Y; y <= where.End.Y; y += step)
                {
                    Color under = image.GetPixel(x, y) with { A = 1f };
                    foreach (Color ink in inks)
                    {
                        worst = System.Math.Min(worst, OakRatio(ink, under));
                    }
                }
            }

            return worst;
        }

        // Inside a part's room, in its master's pixels: where the game sets words on it.
        Rect2I Inside(string part)
        {
            var patch = (PaintedPatch)oak.GetStylebox(part, t);
            Vector2 size = patch.Texture!.GetSize();
            float s = 1f / patch.Scale;
            int l = Mathf.CeilToInt(patch.ContentMarginLeft * s);
            int top = Mathf.CeilToInt(patch.ContentMarginTop * s);
            return new Rect2I(l, top, (int)size.X - 1 - l - Mathf.CeilToInt(patch.ContentMarginRight * s), (int)size.Y - 1 - top - Mathf.CeilToInt(patch.ContentMarginBottom * s));
        }

        Color[] words = ParchmentLook.Words.Select(w => w.Colour).ToArray();
        double name = Worst("sign_body", new Rect2I(130, 62, 540, 60), new[] { OakLook.Gilt });
        // The ribbon read where the date's letters stand (A593): the band's middle, y 24–58 of its master, across its room — its inked
        // edges and the shade at its foot lie above and below them, under no letter (read from the room's edge they gave 1.94 : 1).
        Rect2I room = Inside("sign_ribbon");
        double date = Worst("sign_ribbon", new Rect2I(room.Position.X, 24, room.Size.X, 34), words, 2);
        double paper = Worst("board", Inside("board"), words, 4);
        foreach ((string what, double ratio) in new[] { ("the name's gilt on the sign", name), ("an ink on the date's ribbon", date), ("an ink at the boards' paper edges", paper) })
        {
            if (ratio < 4.5)
            {
                faults.Add($"{what} reads at {ratio:F2}:1");
            }
        }

        // ---- the strip as it stands ----
        string standing;
        string standingCompact = "the parchment's cells";
        if (!UiLook.TopBoards)
        {
            bool groups = _oakBoards is null && _topStrip.GetChildCount() == 4 && _topStrip.GetChildren().All(c => c is HBoxContainer)
                && _stripSlip.GetThemeStylebox("panel") is not StyleBoxEmpty;
            if (!groups)
            {
                faults.Add("in the parchment the strip is not its four groups on its slip");
            }

            standing = "the parchment's strip its four groups";
        }
        else if (_oakBoards is not { } dressed)
        {
            faults.Add("worn in the oak, the strip was never dressed in boards");
            standing = "no boards";
        }
        else
        {
            Control[] order = { dressed.Sign, dressed.Speeds, dressed.Goods, dressed.People };
            if (!_topStrip.GetChildren().Cast<Node>().SequenceEqual(order) || _stripSlip.GetThemeStylebox("panel") is not StyleBoxEmpty)
            {
                faults.Add("the boards are not the strip's four children in order, on no slip");
            }

            bool Holds(Control board, params Node[] pieces) => pieces.All(board.IsAncestorOf);
            if (dressed.Sign.TheName.Text != _loop.World.Name || dressed.Sign.TheDate != _clockLabel || !dressed.Sign.IsAncestorOf(_clockLabel)
                || !Holds(dressed.Speeds, dressed.Dial, _speedButtons[0].Button, _speedButtons[4].Button, _skyButton, _speedLabel)
                || !Holds(dressed.Goods, _frontCells.Select(c => (Node)c.Cell).Append(_foodFigure).Append(_runwayLabel).ToArray())
                || !Holds(dressed.People, _populationCell, _adultsCell, _childrenCell, _inSchoolCell, _eldersCell, _householdsLabel, _nomadsTick))
            {
                faults.Add("a board does not hold its pieces (the name and date; the dial, speeds and sky; the goods; the people and the nomads)");
            }

            if (!UiLook.TintOf(dressed.Sign.TheName).IsEqualApprox(OakLook.Gilt))
            {
                faults.Add($"the name is not in gilt on the sign but {UiLook.TintOf(dressed.Sign.TheName).ToHtml(false)}");
            }

            // ⭐ A593, his Fernhollow: the name in the reading face with its dark edge; the date drawn dotted over its own label, unseen
            bool reading = dressed.Sign.TheName.GetThemeFont("font") is FontVariation v && v.BaseFont == UiLook.ReadingFace && UiLook.ReadingFace is not null;
            if (!reading || dressed.Sign.TheName.GetThemeConstant("outline_size") != OakBoards.NameEdge)
            {
                faults.Add($"the sign's name is not the reading face made bolder (it is {dressed.Sign.TheName.GetThemeFont("font")?.ResourceName ?? "?"}) with its {OakBoards.NameEdge} px edge (it has {dressed.Sign.TheName.GetThemeConstant("outline_size")})");
            }

            string dotted = dressed.Sign.DateFace.Shows;
            if (dotted != OakBoards.Dotted(_clockLabel.Text) || !dotted.Contains(" • ", StringComparison.Ordinal) || dotted.Contains(", Spring, ", StringComparison.Ordinal)
                || _clockLabel.SelfModulate.A != 0f || !dressed.Sign.Ribbon.IsAncestorOf(dressed.Sign.DateFace))
            {
                faults.Add($"the sign's date shows \"{dotted}\" for \"{_clockLabel.Text}\" (the dot after the day), or its own label is seen under it");
            }

            // ⭐ The next pass (A581): the name larger and in capitals, the date on its ribbon.
            if (!dressed.Sign.TheName.Uppercase || dressed.Sign.TheName.GetThemeFontSize("font_size") != OakBoards.NameSize || !dressed.Sign.Ribbon.IsAncestorOf(_clockLabel))
            {
                faults.Add($"the name is not in capitals at {OakBoards.NameSize} (capitals {dressed.Sign.TheName.Uppercase}, size {dressed.Sign.TheName.GetThemeFontSize("font_size")}), or the date is off its ribbon");
            }

            standingCompact = TheCompactBoardsStand(dressed, faults);

            // Today read off the date the plate shows ("Day 1, Spring, Year 1"), not off the sum that turns the hand —
            // the same sum on both sides scored zero against a hand a day on (A579).
            dressed.Dial._Process(0d);
            string[] said = dressed.Sign.TheDate.Text.Split(", ");
            int ofSeason = _loop.World.Config.DaysPerSeason;
            int quarter = said.Length > 1 ? Array.FindIndex(new[] { 0, 1, 2, 3 }, q => Kith.Sim.World.SeasonRules.Named((Kith.Sim.World.Season)q) == said[1]) : -1;
            int today = said.Length > 1 && said[0].StartsWith("Day ", StringComparison.Ordinal)
                && int.TryParse(said[0][4..], out int n) && quarter >= 0 ? (quarter * ofSeason) + n - 1 : -1;
            if (dressed.Dial.Shown != (today, ofSeason * 4))
            {
                faults.Add($"the hand shows day {dressed.Dial.Shown.Day} of {dressed.Dial.Shown.Days}, not the plate's \"{dressed.Sign.TheDate.Text}\" (day {today})");
            }

            float one = StripOnOneLine();
            var widths = new List<string>();
            foreach (float window in new[] { 1280f, 1422f })
            {
                float roomAt = StripRoom(window);
                float slip = Mathf.Min(one, roomAt);
                int lines = StripLinesAt(slip);
                float ends = Edge + (slip * _uiScale);
                float widest = order.Max(c => c.GetCombinedMinimumSize().X);
                widths.Add($"{window:F0}: {lines} line(s)");
                if (lines > 2 || widest > roomAt || ends > RightColumnBegins(window))
                {
                    faults.Add($"at {window:F0} wide the boards ({one:F0} on one line, the widest {widest:F0}, room {roomAt:F0}) take {lines} line(s) and end at {ends:F0}, the right column at {RightColumnBegins(window):F0}");
                }
            }

            standing = $"worn: the four boards in order, holding the strip's own pieces, the hand at day {dressed.Dial.Shown.Day + 1} of {dressed.Dial.Shown.Days}, {one:F0} on one line, {string.Join(", ", widths)}";
        }

        return $"the boards and dial ({standing}; {standingCompact}; the hand in its season's quarter at each season's first and last day; {painted} season icons; "
            + $"the name's gilt {name:F2}:1 on the sign, the ribbon's inks {date:F2}:1, the boards' paper {paper:F2}:1)";
    }
}
