using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ Lore (`tech-tree-map.md`, D440; its lanes `lore-panel.md`, D976–) — <b>what the village may yet learn, and what it
/// takes</b>, read off the sim's own gates. One lane per trunk, techniques as chips left to right by prerequisite, and one
/// band at the foot that says the hovered technique in full.
/// </summary>
/// <remarks>
/// <para>
/// ⛔ <b>Built when asked, never per frame</b>: <see cref="Show(SimWorld)"/> rebuilds the chips from
/// <see cref="TechTree.StateOf"/>; the window calls it when it opens and once a season while open. A hover only rewrites the
/// band. <see cref="Fit"/> is asked when the panel opens, when it is rebuilt, and when the screen or the UI dial changes.
/// ⛔ Nothing here unlocks anything — a chip has a hover, never a press (§2.7).
/// </para>
/// <para>
/// Everything is laid out at full size on <see cref="_canvas"/>, which is then scaled to fit (§3.5); the lines and lanes'
/// rules are drawn under the chips, the ticks, rings, brackets and the band's ring over them (<see cref="_marks"/>).
/// </para>
/// </remarks>
public partial class TechTreeView : Control
{
    /// <summary>A chip's width — the longest name at its size, and its margins.</summary>
    public const float ChipWidth = 150f;

    /// <summary>A chip's height — a name, and a bar or a tick beneath it.</summary>
    public const float ChipHeight = 40f;

    /// <summary>The trunks' names' column: <i>"Building and / ground works"</i> in two lines.</summary>
    public const float LabelWidth = 136f;

    /// <summary>The band's height, fixed: the lanes never take it and it never moves (§3.5).</summary>
    public const float BandHeight = 96f;

    /// <summary>⭐ The legibility floor (Joe's call 3, D978): Lore may be drawn this small against what the UI dial draws, and no smaller.</summary>
    public const float Floor = 0.8f;

    /// <summary>The minstrel's picture at the band's right (A541): what the band's frame leaves.</summary>
    private const float PictureHigh = 76f;

    private const float ColumnGap = 26f;
    private const float RowGap = 8f;
    private const float LaneGap = 10f;
    private const float Margin = 6f;

    /// <summary>The narrowest the panel lays out, so the band's sentence has a line's room in a small tree.</summary>
    private const float NarrowestWidth = 560f;

    /// <summary>The four looks a chip has (`lore-panel.md §3.2`) — the sim's three states, with in sight split by its bar.</summary>
    public enum Look
    {
        /// <summary>Learned: the lit card and a tick.</summary>
        Known,

        /// <summary>In sight and on its way: the plain card and a bar.</summary>
        InProgress,

        /// <summary>In sight with nothing done toward it, or on the horizon: the plain card, faded, nothing beneath.</summary>
        NotYet,

        /// <summary>Not yet seen: the grey card and a question mark.</summary>
        Unseen,
    }

    /// <summary>One chip. ⭐ <c>AtRisk</c>: known only in living people — no library has it — so its tick is drawn in the warning ink (D1210).</summary>
    private sealed record Chip(TechNodeRow Node, Look Look, int Progress, int Of, PanelContainer Card, Vector2 At, bool AtRisk = false);

    private readonly Control _canvas = new() { MouseFilter = MouseFilterEnum.Pass };
    private readonly Control _marks = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly List<Chip> _chips = new();
    private readonly List<Label> _laneNames = new();
    private readonly List<(string Trunk, Rect2 Rect)> _lanes = new();
    private readonly List<(Chip From, Chip To)> _edges = new();
    private readonly Dictionary<Chip, IReadOnlyList<Chip>> _with = new();
    private readonly PanelContainer _band = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly VBoxContainer _bandBox = new();
    private readonly TextureRect _bandPicture = VisitorPortrait.Slot(VisitorPortrait.Minstrel, PictureHigh);
    private readonly Label _bandName = Line(string.Empty, 17, header: true);
    private readonly Label _bandSays = Line(string.Empty, SaysSize);
    private readonly Label _bandFar = Line(string.Empty, FarSize);
    private readonly ProgressBar _bandBar = new()
    {
        ShowPercentage = false,
        CustomMinimumSize = new Vector2(0f, 6f),
        MouseFilter = MouseFilterEnum.Ignore,
    };

    private SimWorld? _world;

    /// <summary>
    /// ⭐ Who holds what a node waits on (D1210, `paving.md §11.5`) — <see cref="TechTree.HoldingOf"/>, or the probe's pose. Where it
    /// names something, the band says it in place of how far: a technique's progress is work toward mastery, never a number shown.
    /// </summary>
    private Func<TechNodeRow, string?> _holdingOf = _ => null;
    private Vector2 _natural;
    private float _scale = 1f;
    private Chip? _closest;
    private Chip? _shown;

    public TechTreeView()
    {
        AddChild(_canvas);
        _canvas.Draw += DrawUnder;
        _marks.Draw += DrawOver;
        if (UiLook.TechCard("insight") is { } frame)
        {
            _band.AddThemeStyleboxOverride("panel", frame);
        }

        _bandBox.AddThemeConstantOverride("separation", 2);
        _bandBox.AddChild(_bandName);
        _bandBox.AddChild(_bandSays);
        _bandBox.AddChild(_bandBar);
        _bandBox.AddChild(_bandFar);
        var across = new HBoxContainer();
        across.AddThemeConstantOverride("separation", 10);
        across.AddChild(_bandBox);
        across.AddChild(_bandPicture);
        _band.AddChild(across);
        _canvas.AddChild(_band);
        _canvas.AddChild(_marks);
    }

    /// <summary>Every label in the panel, for the probe's trimming check.</summary>
    public IEnumerable<Label> Labels() => Every<Label>(_canvas);

    /// <summary>The panel's size at full scale, in its own units.</summary>
    public Vector2 Natural => _natural;

    /// <summary>What it is drawn at now: 1, or down to <see cref="Floor"/> (§3.5).</summary>
    public float DrawnAt => _scale;

    /// <summary>The lanes shown, top to bottom, and where each lies at full scale — the probe's.</summary>
    public IReadOnlyList<(string Trunk, Rect2 Rect)> Lanes => _lanes;

    /// <summary>The chips, each with its look and where it lies at full scale — the probe's.</summary>
    public IEnumerable<(string Id, Look Look, Rect2 Rect)> Chips() =>
        _chips.Select(c => (c.Node.Id, c.Look, new Rect2(c.At, new Vector2(ChipWidth, ChipHeight))));

    /// <summary>What each chip's words want, against <see cref="ChipWidth"/> × <see cref="ChipHeight"/> — the probe's.</summary>
    public IEnumerable<Vector2> ChipsNeed() => _chips.Select(c => c.Card.GetCombinedMinimumSize());

    /// <summary>Where the band lies at full scale — the probe's.</summary>
    public Rect2 BandRect => new(_band.Position, _band.Size);

    /// <summary>How tall the band's words want to be for what it shows now — the probe holds it under <see cref="BandHeight"/>.</summary>
    public float BandWants =>
        Math.Max(_bandBox.GetCombinedMinimumSize().Y, _bandPicture.Visible ? PictureHigh : 0f)
        + (_band.GetThemeStylebox("panel") is { } box ? box.GetMargin(Side.Top) + box.GetMargin(Side.Bottom) : 0f);

    /// <summary>Whether the band shows the minstrel's picture now — the probe's (A541).</summary>
    public bool BandPictured => _bandPicture.Visible;

    /// <summary>The size the band's sentence is set at now — the probe's (A541).</summary>
    public int BandSaysAt => _bandSays.GetThemeFontSize("font_size");

    /// <summary>The ink of a known chip's tick — the warning ink where it is known only in people (D1210) — or null: the probe's.</summary>
    public Color? TickInkOf(string id) =>
        _chips.FirstOrDefault(c => c.Node.Id == id) is { Look: Look.Known } chip ? TickInk(chip) : null;

    /// <summary>The band's last line as it reads now — the probe's (D1210: a road says who holds it).</summary>
    public string BandFar => _bandFar.Text;

    /// <summary>A known chip's tick: the warning ink while only living people hold it (D1210), the known ink otherwise — drawn and probed alike.</summary>
    private static Color TickInk(Chip chip) => chip.AtRisk ? UiLook.Warned : UiLook.Known;

    /// <summary>The technique the band is saying, or null — the probe's.</summary>
    public string? Shown => _shown?.Node.Id;

    /// <summary>Rebuild every chip from the village's state now.</summary>
    public void Show(SimWorld world) =>
        Show(world, node => TechTree.StateOf(world, node), node => TechTree.HeldOnlyInPeople(world, node), node => TechTree.HoldingOf(world, node));

    /// <summary>
    /// Rebuild every chip from a given state — the probe's door, posing the fullest chips without writing the sim's
    /// state (the view may not).
    /// </summary>
    /// <remarks>
    /// D1210: <c>atRisk</c> says whether a known node is held only in people (<see cref="TechTree.HeldOnlyInPeople"/>, or posed), and
    /// <c>holdingOf</c> who holds what a node waits on (<see cref="TechTree.HoldingOf"/>, or posed).
    /// </remarks>
    public void Show(
        SimWorld world,
        Func<TechNodeRow, (TechState State, int Progress, int Of)> stateOf,
        Func<TechNodeRow, bool> atRisk,
        Func<TechNodeRow, string?> holdingOf)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(stateOf);
        ArgumentNullException.ThrowIfNull(atRisk);
        ArgumentNullException.ThrowIfNull(holdingOf);
        _world = world;
        _holdingOf = holdingOf;

        foreach (Chip chip in _chips)
        {
            chip.Card.QueueFree();
        }

        foreach (Label name in _laneNames)
        {
            name.QueueFree();
        }

        _chips.Clear();
        _laneNames.Clear();
        _lanes.Clear();
        _edges.Clear();
        _with.Clear();

        IReadOnlyList<TechNodeRow> nodes = world.Config.TechNodeRows;
        var trunkOf = nodes.ToDictionary(n => n.Id, n => TechTree.TrunkOf(nodes, n), StringComparer.Ordinal);
        var colOf = new Dictionary<string, int>(StringComparer.Ordinal);
        var byId = new Dictionary<string, Chip>(StringComparer.Ordinal);
        float y = Margin;
        float widest = 0f;

        foreach (TechTrunkRow trunk in world.Config.TechTrunkRows)
        {
            var members = nodes.Where(n => trunkOf[n.Id] == trunk.Id).ToList();

            // ⭐ Joe's call 1 (D978): an empty trunk is hidden until the data puts a technique in it.
            if (members.Count == 0)
            {
                continue;
            }

            (int Rows, Dictionary<string, (int Col, int Row)> Place) laid = LayOut(members, colOf);
            var label = Line(trunk.Name, 14, header: true);
            label.CustomMinimumSize = new Vector2(LabelWidth - 12f, 0f);
            label.VerticalAlignment = VerticalAlignment.Center;
            _canvas.AddChild(label);
            _laneNames.Add(label);

            // ⚠️ Sized before it is measured: a wrapping label measures at the width it has, not the one it will get.
            label.Size = new Vector2(LabelWidth - 12f, 0f);
            float height = Math.Max((laid.Rows * ChipHeight) + ((laid.Rows - 1) * RowGap), label.GetCombinedMinimumSize().Y);
            label.Position = new Vector2(Margin, y);
            label.Size = new Vector2(LabelWidth - 12f, height);

            foreach (TechNodeRow node in members)
            {
                (int col, int row) = laid.Place[node.Id];
                var at = new Vector2(
                    Margin + LabelWidth + (col * (ChipWidth + ColumnGap)),
                    y + (row * (ChipHeight + RowGap)));
                (TechState state, int progress, int of) = stateOf(node);
                Look look = LookOf(node, state, progress);
                PanelContainer card = CardFor(node, look, progress, of);
                card.Position = at;
                card.Size = new Vector2(ChipWidth, ChipHeight);
                _canvas.AddChild(card);
                var chip = new Chip(node, look, progress, of, card, at, look == Look.Known && atRisk(node));
                card.MouseEntered += () => ShowInBand(chip);
                card.MouseExited += () => ShowInBand(_closest);
                _chips.Add(chip);
                byId[node.Id] = chip;
                widest = Math.Max(widest, at.X + ChipWidth);
            }

            _lanes.Add((trunk.Id, new Rect2(Margin, y, 0f, height)));
            y += height + LaneGap;
        }

        foreach (Chip chip in _chips)
        {
            foreach (string parent in chip.Node.Requires)
            {
                if (byId.TryGetValue(parent, out Chip? from))
                {
                    _edges.Add((from, chip));
                }
            }

            IReadOnlyList<TechNodeRow> with = TechTree.LearnedWith(nodes, chip.Node);
            if (with.Count > 0)
            {
                _with[chip] = with.Where(n => byId.ContainsKey(n.Id)).Select(n => byId[n.Id]).ToList();
            }
        }

        float wide = Math.Max(widest + Margin, NarrowestWidth);
        for (int i = 0; i < _lanes.Count; i++)
        {
            _lanes[i] = (_lanes[i].Trunk, new Rect2(_lanes[i].Rect.Position, new Vector2(wide - (2f * Margin), _lanes[i].Rect.Size.Y)));
        }

        y -= LaneGap;
        y += Margin * 2f;
        _band.Position = new Vector2(Margin, y);
        _band.Size = new Vector2(wide - (2f * Margin), BandHeight);
        _band.CustomMinimumSize = _band.Size;
        _natural = new Vector2(wide, y + BandHeight + Margin);
        _marks.Size = _natural;
        _canvas.MoveChild(_band, -1);
        _canvas.MoveChild(_marks, -1);
        _closest = Closest();
        ShowInBand(_closest);
        Fit(_room);
    }

    private Vector2 _room = new(float.MaxValue, float.MaxValue);

    /// <summary>
    /// ⭐ Fit the room the screen gives, in the panel's units at the UI dial's scale (§3.5): drawn whole when it fits,
    /// smaller when it does not, never below <see cref="Floor"/>. Returns what it is drawn at.
    /// </summary>
    public float Fit(Vector2 room)
    {
        _room = room;
        float k = Math.Min(1f, Math.Min(room.X / Math.Max(1f, _natural.X), room.Y / Math.Max(1f, _natural.Y)));
        _scale = Math.Max(Floor, k);
        _canvas.Scale = new Vector2(_scale, _scale);
        CustomMinimumSize = _natural * _scale;
        _canvas.QueueRedraw();
        _marks.QueueRedraw();
        return _scale;
    }

    /// <summary>Show a technique in the band as a hover would — the probe's door.</summary>
    public void Hover(string? id) => ShowInBand(id is null ? _closest : _chips.FirstOrDefault(c => c.Node.Id == id));

    /// <summary>
    /// Lay a trunk's techniques out (§3.3): chains side by side on the shared column grid, a first child beside its parent, a
    /// second child a row down; a chain hung from another lane's node after the lane's own, right of its parent.
    /// </summary>
    private static (int Rows, Dictionary<string, (int Col, int Row)> Place) LayOut(List<TechNodeRow> members, Dictionary<string, int> colOf)
    {
        TechNodeRow? ParentIn(TechNodeRow n)
        {
            foreach (string r in n.Requires)
            {
                if (members.FirstOrDefault(m => m.Id == r) is { } parent)
                {
                    return parent;
                }
            }

            return null;
        }

        int After(TechNodeRow n) => n.Requires.Where(colOf.ContainsKey).Select(r => colOf[r] + 1).DefaultIfEmpty(0).Max();

        var place = new Dictionary<string, (int Col, int Row)>(StringComparer.Ordinal);
        int nextCol = 0;
        int rows = 1;
        foreach (TechNodeRow root in members.Where(m => ParentIn(m) is null).OrderBy(m => After(m) > 0 ? 1 : 0))
        {
            nextCol = Math.Max(nextCol, After(root));
            int deepest = nextCol;
            rows = Math.Max(rows, Place(root, nextCol, 0) + 1);
            nextCol = deepest + 1;

            int Place(TechNodeRow n, int col, int row)
            {
                place[n.Id] = (col, row);
                colOf[n.Id] = col;
                deepest = Math.Max(deepest, col);
                int lowest = row;
                bool first = true;
                foreach (TechNodeRow child in members.Where(m => ParentIn(m) == n))
                {
                    lowest = Place(child, col + 1, first ? row : lowest + 1);
                    first = false;
                }

                return lowest;
            }
        }

        return (rows, place);
    }

    private static Look LookOf(TechNodeRow node, TechState state, int progress) => state switch
    {
        TechState.Known => Look.Known,
        TechState.Fogged => Look.Unseen,
        _ when node.Condition == TechCondition.NotYet || progress <= 0 => Look.NotYet, // a hidden gift too (D1324): its "?" is the card's
        _ => Look.InProgress,
    };

    /// <summary>
    /// The band's subject with nothing hovered (§3.5): of those in progress, the fullest bar, the data's order breaking a tie;
    /// with none, the first not yet known; with neither, nothing.
    /// </summary>
    private Chip? Closest()
    {
        Chip? best = null;
        foreach (Chip chip in _chips)
        {
            if (chip.Look == Look.InProgress && chip.Of > 0
                && (best is null || (long)chip.Progress * best.Of > (long)best.Progress * chip.Of))
            {
                best = chip;
            }
        }

        return best ?? _chips.FirstOrDefault(c => c.Look == Look.NotYet);
    }

    /// <summary>A node's name as Lore may say it: a hidden gift is <i>?</i> until it has happened (D1324, `minstrels-and-bonfire.md §3.4`).</summary>
    private static string NameOn(TechNodeRow node, Look look) => TechTree.IsHidden(node.Condition) && look != Look.Known ? "?" : node.Name;

    /// <summary>
    /// ⛔ The minstrel's picture stands by their entry <b>only once they have come</b> (A541): until then the entry is a riddle marked
    /// <i>?</i>, and a picture would answer it. The words give it room, and take it back for every other entry.
    /// </summary>
    private void PutThePictureInTheBand(Chip? chip)
    {
        _bandPicture.Visible = _bandPicture.Texture is not null && chip is { Look: Look.Known, Node.Condition: TechCondition.NameThatFitsTheWork };
        float words = _band.Size.X - 20f - (_bandPicture.Visible ? PictureHigh + 10f : 0f);
        foreach (Label label in new[] { _bandName, _bandSays, _bandFar })
        {
            // ⚠️ Sized as well as floored, so the band measures its words at the width they will have (the probe's first
            // run read 264 for the mill's, wrapped at the constructor's 134).
            label.CustomMinimumSize = new Vector2(words, 0f);
            label.Size = new Vector2(words, label.Size.Y);
        }

        SayItAt(0);
    }

    private const int SaysSize = 15, FarSize = 14, SmallestBy = 2;

    /// <summary>The band's two lines of words, this many points under their own size.</summary>
    private void SayItAt(int under)
    {
        _bandSays.AddThemeFontSizeOverride("font_size", SaysSize - under);
        _bandFar.AddThemeFontSizeOverride("font_size", FarSize - under);
    }

    /// <summary>
    /// Beside the picture the longest the entry can say — a long name that was a trade, in the season the songs last — would want a line
    /// the band has not got: then, and only then, the words are a point or two smaller. The band never grows (§3.5).
    /// </summary>
    private void KeepTheWordsInTheBand()
    {
        for (int under = 1; _bandPicture.Visible && under <= SmallestBy && BandWants > BandHeight; under++)
        {
            SayItAt(under);
        }
    }

    private void ShowInBand(Chip? chip)
    {
        _shown = chip;
        PutThePictureInTheBand(chip);
        _marks.QueueRedraw();
        _bandBar.Visible = false;
        _bandFar.Visible = true;
        if (chip is null || _world is null)
        {
            _bandName.Text = "Nothing in sight yet";
            _bandSays.Text = "What the village may learn shows here as it comes into sight.";
            _bandFar.Visible = false;
            return;
        }

        if (chip.Look == Look.Unseen)
        {
            _bandName.Text = "Not yet seen";
            _bandSays.Text = "Something the village may learn, once what comes before it is known.";
            _bandFar.Visible = false;
            return;
        }

        TechNodeRow node = chip.Node;
        string with = _with.TryGetValue(chip, out IReadOnlyList<Chip>? others) && others.Count > 0
            ? " Learned with " + string.Join(" and ", others.Select(o => o.Look == Look.Unseen ? "something not yet seen" : Lower(o.Node.Name))) + "."
            : string.Empty;

        _bandName.Text = (chip == _closest && chip.Look == Look.InProgress ? "Closest: " : string.Empty) + NameOn(node, chip.Look);
        _bandSays.Text = chip.Look == Look.Known ? TechTree.SaysOf(_world, node) : node.Says;
        if (chip.Look == Look.InProgress)
        {
            _bandBar.Visible = true;
            _bandBar.MaxValue = Math.Max(1, chip.Of);
            _bandBar.Value = Math.Min(chip.Progress, chip.Of);
        }

        // ⭐ D1210: a node about who holds it — the roads — says that, known or not (`paving.md §11.5`).
        string? held = _holdingOf(node);
        _bandFar.Text = chip.Look switch
        {
            _ when held is not null => held + with,
            Look.Known => (node.Unlocks is not null ? "Known — it is in the build menu."
                : node.UnlocksCrop is not null ? "Known — a farm's card can sow it."
                : "Known.") + with,
            _ when node.Condition == TechCondition.NotYet => "Nobody in this valley knows how yet.",

            // ⭐ A tier-2 gift's checklist (W12, `gifts.md §5.5`): every box its own line, each saying how far, ticked once for good.
            _ when node.All.Count > 0 => Checklist(node) + with,
            _ => (node.Condition is TechCondition.CottageFamilyTree or TechCondition.ManorFamilyTree
                ? FamilyTreeHowFar(TechTree.FamilyTreeOf(_world, node.Condition))
                : HowFar(node.Condition, chip.Progress, chip.Of)) + "." + with,
        };
        KeepTheWordsInTheBand();
    }

    /// <summary><i>"The bakery"</i> inside a sentence: <i>"the bakery"</i>; <i>"Barley"</i>: <i>"barley"</i>.</summary>
    private static string Lower(string name) =>
        name.StartsWith("The ", StringComparison.Ordinal) ? "the " + name[4..] : name.ToLowerInvariant();

    /// <summary>Under the chips: the rules between lanes and the lines between techniques (§3.3).</summary>
    private void DrawUnder()
    {
        Color ink = UiLook.TreeEdge;
        for (int i = 1; i < _lanes.Count; i++)
        {
            float at = _lanes[i].Rect.Position.Y - (LaneGap / 2f);
            _canvas.DrawLine(new Vector2(Margin, at), new Vector2(_natural.X - Margin, at), UiLook.Empty, 1f);
        }

        foreach ((Chip from, Chip to) in _edges)
        {
            Vector2 a = from.At + new Vector2(ChipWidth, ChipHeight / 2f);
            Vector2 b = to.At + new Vector2(0f, ChipHeight / 2f);
            if (Mathf.IsEqualApprox(a.Y, b.Y))
            {
                _canvas.DrawLine(a, b, ink, 2f);
                continue;
            }

            float down = b.X - (ColumnGap / 2f);
            Rect2? fromLane = LaneAt(from.At.Y);
            Rect2? toLane = LaneAt(to.At.Y);
            if (fromLane is Rect2 above && toLane is Rect2 below && above != below)
            {
                // ⭐ A lane crossed (D1210, the quarry's line to *Gravel roads*): out into the column gap, into the gap between
                // the lanes beside the child's, along it, and in — run along the parent's row, it passed under the chips after
                // the parent and read as a chain through them (seen in a window on Joe's Willowdale).
                float gap = below.Position.Y > above.Position.Y ? below.Position.Y - (LaneGap / 2f) : below.End.Y + (LaneGap / 2f);
                float outX = a.X + (ColumnGap / 2f);
                _canvas.DrawPolyline(
                    new[] { a, new Vector2(outX, a.Y), new Vector2(outX, gap), new Vector2(down, gap), new Vector2(down, b.Y), b }, ink, 2f);
                continue;
            }

            // A branch: out, along the gap just left of the child, and in.
            _canvas.DrawPolyline(new[] { a, new Vector2(down, a.Y), new Vector2(down, b.Y), b }, ink, 2f);
        }
    }

    /// <summary>The lane a chip at this height sits in, or null.</summary>
    private Rect2? LaneAt(float y)
    {
        foreach ((string _, Rect2 rect) in _lanes)
        {
            if (y >= rect.Position.Y - 0.5f && y <= rect.End.Y + 0.5f)
            {
                return rect;
            }
        }

        return null;
    }

    /// <summary>Over the chips: the ticks, the learned-with rings and brackets (§3.4), and the ring on the band's chip.</summary>
    private void DrawOver()
    {
        Color ink = UiLook.TreeEdge;
        foreach ((Chip chip, IReadOnlyList<Chip> others) in _with)
        {
            if (chip.Look == Look.Unseen)
            {
                continue;
            }

            Vector2 c = chip.At + new Vector2(ChipWidth - 14f, 10f);
            _marks.DrawArc(c - new Vector2(3f, 0f), 4f, 0f, Mathf.Tau, 16, ink, 1.5f);
            _marks.DrawArc(c + new Vector2(3f, 0f), 4f, 0f, Mathf.Tau, 16, ink, 1.5f);

            // A bracket only to the next of its moment beside it in the row, where no line already joins them.
            foreach (Chip other in others)
            {
                bool beside = Mathf.IsEqualApprox(other.At.Y, chip.At.Y)
                    && Mathf.IsEqualApprox(other.At.X - chip.At.X, ChipWidth + ColumnGap);
                bool joined = _edges.Any(e => (e.From == chip && e.To == other) || (e.From == other && e.To == chip));
                if (beside && !joined && other.Look != Look.Unseen)
                {
                    float under = chip.At.Y + ChipHeight + 3f;
                    float l = chip.At.X + 10f;
                    float r = other.At.X + ChipWidth - 10f;
                    _marks.DrawPolyline(new[] { new Vector2(l, under - 3f), new Vector2(l, under), new Vector2(r, under), new Vector2(r, under - 3f) }, ink, 1.5f);
                }
            }
        }

        foreach (Chip chip in _chips)
        {
            if (chip.Look == Look.Known)
            {
                Vector2 o = chip.At + new Vector2(ChipWidth - 22f, ChipHeight - 14f);
                _marks.DrawPolyline(new[] { o, o + new Vector2(4f, 5f), o + new Vector2(12f, -5f) }, TickInk(chip), 2.5f);
            }
        }

        if (_shown is not null)
        {
            _marks.DrawRect(new Rect2(_shown.At - new Vector2(2f, 2f), new Vector2(ChipWidth + 4f, ChipHeight + 4f)), UiLook.SelectedEdge, false, 2f);
        }
    }

    private static PanelContainer CardFor(TechNodeRow node, Look look, int progress, int of)
    {
        var card = new PanelContainer { CustomMinimumSize = new Vector2(ChipWidth, ChipHeight), MouseFilter = MouseFilterEnum.Stop };
        string skin = look switch { Look.Known => "known", Look.Unseen => "fogged", _ => "insight" };
        if (UiLook.TechCard(skin) is { } painted)
        {
            card.AddThemeStyleboxOverride("panel", painted);
        }

        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 3);
        card.AddChild(box);

        if (look == Look.Unseen)
        {
            card.Modulate = UiLook.Fade;
            box.AddChild(Line("?", 16));
            return card;
        }

        Label name = Line(NameOn(node, look), 16);
        if (look == Look.Known)
        {
            UiLook.Tint(name, UiLook.Known);
        }
        else if (look == Look.NotYet)
        {
            // Faded by its ink, in the colours the look already has (`UiLook.cs` is the art lane's).
            UiLook.Tint(name, UiLook.Faint);
        }

        box.AddChild(name);
        if (look == Look.InProgress)
        {
            box.AddChild(new ProgressBar
            {
                MaxValue = Math.Max(1, of),
                Value = Math.Min(progress, of),
                ShowPercentage = false,
                CustomMinimumSize = new Vector2(ChipWidth - 24f, 5f),
                MouseFilter = MouseFilterEnum.Ignore,
            });
        }

        return card;
    }

    /// <summary>
    /// A checklist's boxes on one line (W12, `gifts.md §5.5`): each box's short name and how far, or <i>done</i> — the band is
    /// 96 tall, and the Rock's three full sentences wanted 185 (the probe's first run).
    /// </summary>
    private string Checklist(TechNodeRow node)
    {
        SimWorld world = _world!;
        SimConfig config = world.Config;
        var boxes = new List<string>(node.All.Count);
        foreach (TechCondition box in node.All)
        {
            bool ticked = TechTree.BoxOf(world, box).Ticked;
            int dry = box == TechCondition.TownWithWater ? world.HomesWithoutWater() : 0;
            boxes.Add(box switch
            {
                TechCondition.TownSquare => "Square: " + (ticked ? "done"
                    : world.TheSquaresWidestWalk() is int widest ? $"{widest} tiles apart, {config.FountainSquareTiles} wanted"
                    : "no hall, market and tavern yet"),
                TechCondition.TownWithWater => "Water: " + (ticked ? "done"
                    : $"{world.Population} of {config.FountainTownPeople} people, " + (dry == 0 ? "every home watered" : $"{dry} {(dry == 1 ? "home" : "homes")} dry")),
                TechCondition.IronMined => "Iron: " + (ticked ? "done" : $"{Math.Min(world.IronEverMined, config.ShiningRockIron)} of {config.ShiningRockIron}"),
                TechCondition.HallStands => "Hall: " + (ticked ? "done" : "not yet"),
                TechCondition.MasterMinerDig => "A master's dig: " + (ticked ? "done" : "not yet"),
                _ => ticked ? "done" : "not yet",
            });
        }

        return string.Join(" · ", boxes);
    }

    /// <summary>The gate's number in words.</summary>
    private static string HowFar(TechCondition condition, int progress, int of) => condition switch
    {
        TechCondition.StoneDug => $"{progress} of {of} stone dug by hand",
        TechCondition.IronDug => $"{progress} of {of} iron dug by hand",
        TechCondition.KeptGranaryYears => $"{progress} of {of} years of a kept granary",
        TechCondition.FoundersGone => $"{progress} of {of} founders gone",
        TechCondition.LeatherHeld => $"{progress} of {of} leather handled",
        TechCondition.LogsFelled => $"{progress} of {of} logs felled",
        TechCondition.ForageGathered => $"{progress} of {of} gathered from the wild",
        TechCondition.OrchardForage => $"{progress} of {of} gathered from the wild", // 7C: the orchard's find, barley's words
        TechCondition.DryYearTold => "Not yet — no dry year has been told", // 7D: rye, remembered at the first warning
        TechCondition.MilkBeastsKept => "Not yet — no barn has kept cattle or goats with a herder into a spring", // 7G
        TechCondition.MeatAndFishBrought => $"{progress} of {of} meat and fish brought in", // 7G: the smokehouse
        TechCondition.SawpitLogs => $"{progress} of {of} logs felled", // 7H: the sawpit
        TechCondition.StoneLaid => $"{progress} of {of} stone laid in buildings", // D1266: the mason's yard
        TechCondition.BreadBaked => $"{progress} of {of} bread baked", // 7H: the clay pit and the kiln
        TechCondition.WheatReaped => $"{progress} of {of} wheat reaped",
        TechCondition.IronToolsForged => $"{progress} of {of} iron tools forged",
        TechCondition.VillageSize => $"{progress} of {of} people at once",
        TechCondition.CrossingsWalked => $"{progress} of {of} crossings walked over the bridges",
        TechCondition.LongWalk => $"{progress} of {of} households walking far to shop",
        TechCondition.SomebodyDied => "Not yet — nobody of the village has died",
        TechCondition.EveryTechniqueKnown => $"{progress} of {of} techniques known",
        _ => $"{progress} of {of}",
    };

    /// <summary>The family tree's two factors in words (`house-tiers.md §6`, D721) — both numbers, never a percentage.</summary>
    private static string FamilyTreeHowFar((int Generation, int OfGeneration, int People, int OfPeople) far) =>
        $"{Math.Min(far.Generation, far.OfGeneration)} of {far.OfGeneration} generations · "
        + $"{Math.Min(far.People, far.OfPeople)} of {far.OfPeople} people";

    private static Label Line(string text, int size, bool header = false)
    {
        var label = new Label
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming,
            CustomMinimumSize = new Vector2(ChipWidth - 16f, 0f),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", size);
        if (header)
        {
            UiLook.Header(label);
        }
        else
        {
            UiLook.Tint(label, UiLook.Strong);
        }

        return label;
    }

    private static IEnumerable<T> Every<T>(Node node)
        where T : Node
    {
        if (node is T found)
        {
            yield return found;
        }

        foreach (Node child in node.GetChildren())
        {
            foreach (T inner in Every<T>(child))
            {
                yield return inner;
            }
        }
    }
}
