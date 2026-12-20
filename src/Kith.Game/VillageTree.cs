using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The village tree (`chronicle.md §3.6`, calls 6–9, piece 5): the whole village as one house chart, the Records window's fifth tab —
/// founders at the top and a row a generation, a line under a banner for each founding couple, band and relative by letter, each couple
/// drawn once with the other partner a stub under their own parents, two generations open below each line's heads and a knot folding
/// or opening a couple's children, the lines with nobody alive folded to buds at the foot. Every name opens that person's page.
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>One look with the person's page</b> (A448, `family-tree-art.md §3`): the ribbons, knots, bark boughs and sprigs are drawn by
/// <see cref="PersonTree"/>'s own pieces; this adds the line's banner, the folded knot, the stub's dashed line and the bud.
/// </para>
/// <para>
/// The sim gives the lines (<see cref="SimWorld.TheVillageTree"/>); this lays them out — once when the tab is written (once a game day
/// while it shows) or a knot or bud is clicked, never per frame. Clicks and tooltips are found by where the pointer is, not by a button a
/// name, so a thousand names cost no thousand nodes.
/// </para>
/// </remarks>
public partial class VillageTree : Control
{
    private const float RibbonHeight = 36f, RibbonLeast = 124f, Caps = 14f, CoupleGap = 22f, RowApart = 100f, Middle = 16.5f;
    private const float KnotWide = 20f, KnotHigh = 14f, PlaceGap = 14f, LineGap = 56f, Gutter = 34f, Top = 58f;
    private const float BannerHigh = 30f, BannerCap = 18f, StubHigh = 30f, BudSide = 16f, Edge = 16f;

    /// <summary>How many generations below a line's heads stand open when it is first drawn (call 6: <i>"two generations deep"</i>).</summary>
    internal const int OpenDeep = 2;

    private static readonly Color BannerWords = new("#f6ecd6");
    private static Texture2D? _knotFolded, _banner, _bud;
    private static Font? _heading;

    private readonly List<Ribbon> _ribbons = new();
    private readonly List<Knot> _knots = new();
    private readonly List<Stub> _stubs = new();
    private readonly List<Banner> _banners = new();
    private readonly List<Bud> _buds = new();
    private readonly List<Note> _notes = new();
    private readonly List<(Vector2 From, Vector2 To)> _dashes = new();
    private readonly List<(Vector2 At, float Angle, int Sprig)> _sprigsAt = new();
    private readonly List<(string Numeral, float Y)> _rows = new();
    private readonly HashSet<int> _flipped = new();
    private readonly HashSet<int> _opened = new();
    private readonly Dictionary<TreePlace, int> _below = new();
    private List<TreeLine> _lines = new();
    private SimWorld? _world;
    private Action<int>? _open;
    private Layer? _layer;
    private Font? _bold;
    private int _marked;

    private readonly record struct Ribbon(Villager Who, Rect2 At, string Words);

    private readonly record struct Knot(Vector2 At, TreePlace? Folds, bool Folded, int Below);

    private readonly record struct Stub(Villager Who, Villager With, Rect2 At);

    private readonly record struct Banner(Rect2 At, string Text, Color Tint, bool Plain, string Family = "", bool AnyoneAlive = true);

    /// <summary>For the probe: the surname whose shield each banner carries, empty for a piece's plain line.</summary>
    internal IEnumerable<string> BannerShields => _banners.Select(b => b.Family);

    private readonly record struct Bud(Rect2 At, string Text, TreeLine Line);

    private readonly record struct Note(string Text, Vector2 At, float Wide);

    /// <summary>The layer the ribbons, knots and words are drawn on, over the boughs.</summary>
    private sealed partial class Layer : Control
    {
        public Action<Control>? Drawn { get; set; }

        public override void _Draw() => Drawn?.Invoke(this);
    }

    /// <summary>How far the knot last clicked moved when the tree was laid again.</summary>
    internal Vector2 Shifted { get; private set; }

    // ── For the probe: what is laid.
    internal int RibbonCount => _ribbons.Count;

    internal int KnotCount => _knots.Count;

    internal int FoldedCount => _knots.Count(k => k.Folded);

    internal int StubCount => _stubs.Count;

    internal int BudCount => _buds.Count;

    internal int BannerCount => _banners.Count(b => !b.Plain);

    internal int PieceCount => _banners.Count(b => b.Plain);

    internal int BoughCount => GetChildren().OfType<Line2D>().Count() / 2;

    internal IEnumerable<(Villager Who, Rect2 At)> Ribbons => _ribbons.Select(r => (r.Who, r.At));

    internal IEnumerable<string> FoldNotes => _notes.Select(n => n.Text);

    internal IEnumerable<(Vector2 At, bool Folded)> Knots => _knots.Where(k => k.Folds is not null).Select(k => (k.At, k.Folded));

    internal IEnumerable<Rect2> Stubs => _stubs.Select(s => s.At);

    internal IEnumerable<Rect2> Banners => _banners.Select(b => b.At);

    internal IEnumerable<Rect2> BudsAt => _buds.Select(b => b.At);

    internal IEnumerable<string> BudWords => _buds.Select(b => b.Text);

    /// <summary>The y of a generation's row — where a ribbon of that generation stands.</summary>
    internal static float RowOf(int generation) => Top + ((Mathf.Max(1, generation) - 1) * RowApart);

    /// <summary>Lay the village's lines out and draw them; <paramref name="open"/> opens the page of a name clicked.</summary>
    public void Lay(List<TreeLine> lines, SimWorld world, Action<int> open)
    {
        _lines = lines;
        _world = world;
        _open = open;
        Relay();
    }

    /// <summary>
    /// <i>"Find in the village tree"</i> (call 8): every knot above the person opened, their line too if it was a bud, the tree laid
    /// again with their ribbon outlined — and where it stands, for the scroll to centre on; null if they are not on it.
    /// </summary>
    public Vector2? Reveal(int villagerId)
    {
        foreach (TreeLine line in _lines)
        {
            var path = new List<TreePlace>();
            if (!PathTo(line.Heads, villagerId, path))
            {
                continue;
            }

            if (!line.AnyoneAlive)
            {
                _opened.Add(KeyOf(line));
            }

            for (int depth = 0; depth < path.Count - 1; depth++)
            {
                if (!IsOpen(path[depth], depth))
                {
                    Flip(path[depth]);
                }
            }

            _marked = villagerId;
            Relay();
            return _ribbons.Where(r => r.Who.Id == villagerId).Select(r => (Vector2?)r.At.GetCenter()).FirstOrDefault();
        }

        return null;
    }

    private static bool PathTo(IReadOnlyList<TreePlace> places, int id, List<TreePlace> path)
    {
        foreach (TreePlace p in places)
        {
            path.Add(p);
            if ((p.StubWith is null && (p.Person.Id == id || p.Partner?.Id == id)) || PathTo(p.Children, id, path))
            {
                return true;
            }

            path.RemoveAt(path.Count - 1);
        }

        return false;
    }

    /// <summary>A click where the pointer is (the probe's door too): a knot folds or opens, a name opens their page, a bud its line.</summary>
    internal bool ClickAt(Vector2 at)
    {
        foreach (Knot k in _knots)
        {
            if (k.Folds is TreePlace place && KnotRect(k.At).Grow(4f).HasPoint(at))
            {
                Flip(place);
                Relay();
                Shifted = _knots.Where(n => n.Folds == place).Select(n => n.At - k.At).FirstOrDefault();
                return true;
            }
        }

        if (WhoIsAt(at) is Villager who)
        {
            _open?.Invoke(who.Id);
            return true;
        }

        foreach (Bud b in _buds)
        {
            if (b.At.HasPoint(at))
            {
                _opened.Add(KeyOf(b.Line));
                Relay();
                return true;
            }
        }

        return false;
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
        {
            Shifted = Vector2.Zero;
            if (!ClickAt(click.Position))
            {
                return;
            }

            AcceptEvent();

            // A knot opened or folded widens or narrows its line, and the knot moves: the scroll follows it, so it stays under the pointer.
            Vector2 by = Shifted;
            if (by != Vector2.Zero && GetParent() is ScrollContainer scroll)
            {
                Callable.From(() =>
                {
                    scroll.ScrollHorizontal += Mathf.RoundToInt(by.X);
                    scroll.ScrollVertical += Mathf.RoundToInt(by.Y);
                }).CallDeferred();
            }
        }
        else if (@event is InputEventMouseMotion move)
        {
            MouseDefaultCursorShape = IsAClick(move.Position) ? CursorShape.PointingHand : CursorShape.Arrow;
        }
    }

    public override string _GetTooltip(Vector2 atPosition)
    {
        foreach (Knot k in _knots)
        {
            if (k.Folds is not null && KnotRect(k.At).Grow(4f).HasPoint(atPosition))
            {
                return k.Folded ? $"Open their family — {BelowWords(k.Below)}" : "Fold their family away";
            }
        }

        if (WhoIsAt(atPosition) is Villager who && _world is not null)
        {
            return _world.LifeHeading(who);
        }

        return _buds.Any(b => b.At.HasPoint(atPosition)) ? "Open this line" : string.Empty;
    }

    private bool IsAClick(Vector2 at) =>
        _knots.Any(k => k.Folds is not null && KnotRect(k.At).Grow(4f).HasPoint(at)) || WhoIsAt(at) is not null || _buds.Any(b => b.At.HasPoint(at));

    private Villager? WhoIsAt(Vector2 at)
    {
        foreach (Ribbon r in _ribbons)
        {
            if (r.At.HasPoint(at))
            {
                return r.Who;
            }
        }

        foreach (Stub s in _stubs)
        {
            if (s.At.HasPoint(at))
            {
                return s.Who;
            }
        }

        return null;
    }

    private static Rect2 KnotRect(Vector2 at) => new(at.X - (KnotWide / 2f), at.Y - (KnotHigh / 2f), KnotWide, KnotHigh);

    private bool IsOpen(TreePlace p, int depth) => p.Partner is null || ((depth < OpenDeep) ^ _flipped.Contains(p.Person.Id));

    private void Flip(TreePlace p)
    {
        if (!_flipped.Remove(p.Person.Id))
        {
            _flipped.Add(p.Person.Id);
        }
    }

    private static int KeyOf(TreeLine line) => line.Heads[0].Person.Id;

    private static string BelowWords(int n) => $"+{n} below";

    // ---------------------------------------------------------------
    //  Laying it out
    // ---------------------------------------------------------------

    private void Relay()
    {
        LoadThePieces();
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        _ribbons.Clear();
        _knots.Clear();
        _stubs.Clear();
        _banners.Clear();
        _buds.Clear();
        _notes.Clear();
        _dashes.Clear();
        _sprigsAt.Clear();
        _rows.Clear();
        _below.Clear();
        Font font = GetThemeDefaultFont();
        _bold ??= PersonTree.Bolder(font);
        var boughs = new List<(Vector2 From, Vector2 To)>();
        var spans = new Dictionary<(TreePlace, int), float>();

        // ── The lines side by side, each its banner over its heads; the living first, then any bud opened.
        float x = Gutter + Edge, deepest = 1f;
        foreach (TreeLine line in _lines.Where(l => l.AnyoneAlive || _opened.Contains(KeyOf(l))))
        {
            float heads = line.Heads.Sum(h => Span(h, 0, font, spans)) + ((line.Heads.Count - 1) * PlaceGap);
            bool plain = line.Kind == TreeLineKind.NotRecorded;
            float bannerWide = plain
                ? font.GetStringSize(line.Banner, HorizontalAlignment.Left, -1, 12).X + 8f
                : _heading!.GetStringSize(line.Banner, HorizontalAlignment.Left, -1, 12).X + (2f * BannerCap) + 16f;
            float wide = Mathf.Max(heads, bannerWide);
            float rowY = RowOf(line.Row);
            _banners.Add(plain
                ? new Banner(new Rect2(x + ((wide - bannerWide) / 2f), rowY - 22f, bannerWide, 16f), line.Banner, PersonTree.DeadWords, Plain: true)
                : new Banner(new Rect2(x + ((wide - bannerWide) / 2f), rowY - BannerHigh - 14f, bannerWide, BannerHigh), line.Banner,
                    FamilyShields.ColourOf(line.Heads[0].Person.Surname), Plain: false, line.Heads[0].Person.Surname, line.AnyoneAlive));
            float hx = x + ((wide - heads) / 2f);
            foreach (TreePlace head in line.Heads)
            {
                deepest = Mathf.Max(deepest, Place(head, 0, hx, null, 0, font, spans, boughs));
                hx += Span(head, 0, font, spans) + PlaceGap;
            }

            x += wide + LineGap;
        }

        float right = Mathf.Max(x - LineGap + Edge, 640f);
        float bottom = RowOf((int)deepest) + RibbonHeight + 24f;
        for (int g = 1; g <= (int)deepest; g++)
        {
            _rows.Add((Numeral(g), RowOf(g) + Middle + 4f));
        }

        // ── At the foot: a bud a line with nobody left alive, folded (call 6) — a click opens it in its place.
        float bx = Gutter + Edge, by = bottom + 8f;
        foreach (TreeLine line in _lines.Where(l => !l.AnyoneAlive && !_opened.Contains(KeyOf(l))))
        {
            string words = $"{line.Banner} — +{line.People}, nobody left";
            float wide = BudSide + 6f + font.GetStringSize(words, HorizontalAlignment.Left, -1, 12).X + 4f;
            if (bx + wide > right && bx > Gutter + Edge)
            {
                bx = Gutter + Edge;
                by += 24f;
            }

            _buds.Add(new Bud(new Rect2(bx, by, wide, 20f), words, line));
            bx += wide + 24f;
        }

        if (_buds.Count > 0)
        {
            bottom = by + 28f;
        }

        CustomMinimumSize = new Vector2(right, bottom + Edge);
        PersonTree.LayTheBoughs(this, boughs, _sprigsAt);
        _layer = new Layer { MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps, Size = CustomMinimumSize, Drawn = DrawOver };
        AddChild(_layer);
    }

    /// <summary>A place's own width — a couple's two ribbons and the gap, one ribbon, or a stub's two small lines.</summary>
    private float Own(TreePlace p, Font font)
    {
        if (p.StubWith is Villager with)
        {
            return Mathf.Max(font.GetStringSize(p.Person.FullName, HorizontalAlignment.Left, -1, 12).X,
                font.GetStringSize(SimWorld.WithTheFamily(with), HorizontalAlignment.Left, -1, 11).X) + 8f;
        }

        float own = WidthOf(p.Person, font);
        return p.Partner is null ? own : own + CoupleGap + WidthOf(p.Partner, font);
    }

    /// <summary>The width a place and everything open below it takes.</summary>
    private float Span(TreePlace p, int depth, Font font, Dictionary<(TreePlace, int), float> spans)
    {
        if (spans.TryGetValue((p, depth), out float known))
        {
            return known;
        }

        float span = Own(p, font);
        if (p.Children.Count > 0 && IsOpen(p, depth))
        {
            float kids = p.Children.Sum(c => Span(c, depth + 1, font, spans)) + ((p.Children.Count - 1) * PlaceGap);
            span = Mathf.Max(span, kids);
        }

        spans[(p, depth)] = span;
        return span;
    }

    /// <summary>
    /// Lay one place inside its span from <paramref name="left"/>, its children under it; the deepest row it reached. A place stands in
    /// its generation's row — and never level with or above its parents' (a save from before generations were kept, D718, reads 1 for all).
    /// </summary>
    private float Place(TreePlace p, int depth, float left, Vector2? from, int parentRow, Font font, Dictionary<(TreePlace, int), float> spans, List<(Vector2, Vector2)> boughs)
    {
        int row = Mathf.Max(p.Person.Generation, parentRow + 1);
        float span = Span(p, depth, font, spans), centre = left + (span / 2f), y = RowOf(row);
        float own = Own(p, font);
        if (p.StubWith is Villager with)
        {
            var at = new Rect2(centre - (own / 2f), y + 3f, own, StubHigh);
            _stubs.Add(new Stub(p.Person, with, at));
            if (from is Vector2 f)
            {
                _dashes.Add((f, new Vector2(centre, y)));
            }

            return row;
        }

        Vector2 top, origin;
        Vector2? knot = null;
        float a = WidthOf(p.Person, font);
        var first = new Rect2(centre - (own / 2f), y, a, RibbonHeight);
        _ribbons.Add(new Ribbon(p.Person, first, WordsOf(p.Person)));
        if (p.Partner is Villager partner)
        {
            _ribbons.Add(new Ribbon(partner, new Rect2(first.End.X + CoupleGap, y, WidthOf(partner, font), RibbonHeight), WordsOf(partner)));
            knot = new Vector2(first.End.X + (CoupleGap / 2f), y + Middle);
            top = new Vector2(knot.Value.X, y + Middle - 12f);
            origin = knot.Value;
        }
        else
        {
            top = new Vector2(centre, y + Middle - 12f);
            origin = new Vector2(centre, y + RibbonHeight - 7f);
        }

        if (from is Vector2 parent)
        {
            boughs.Add((parent, top));
        }

        float deepest = row;
        bool open = IsOpen(p, depth);
        if (knot is Vector2 k)
        {
            int below = Below(p);
            _knots.Add(new Knot(k, p.Children.Count > 0 ? p : null, p.Children.Count > 0 && !open, below));
            if (p.Children.Count > 0 && !open)
            {
                _notes.Add(new Note(BelowWords(below), new Vector2(k.X - 40f, y + RibbonHeight + 14f), 80f));
            }
        }

        if (p.Children.Count > 0 && open)
        {
            float kids = p.Children.Sum(c => Span(c, depth + 1, font, spans)) + ((p.Children.Count - 1) * PlaceGap);
            float kx = left + ((span - kids) / 2f);
            foreach (TreePlace c in p.Children)
            {
                deepest = Mathf.Max(deepest, Place(c, depth + 1, kx, origin, row, font, spans, boughs));
                kx += Span(c, depth + 1, font, spans) + PlaceGap;
            }
        }

        return deepest;
    }

    /// <summary>Everyone drawn in full below a place — a couple two, a stub none (they are drawn in full elsewhere).</summary>
    private int Below(TreePlace p)
    {
        if (_below.TryGetValue(p, out int known))
        {
            return known;
        }

        int n = 0;
        foreach (TreePlace c in p.Children)
        {
            n += (c.StubWith is not null ? 0 : c.Partner is null ? 1 : 2) + Below(c);
        }

        _below[p] = n;
        return n;
    }

    private float WidthOf(Villager v, Font font) =>
        Mathf.Max(RibbonLeast, Mathf.Max(
            _bold!.GetStringSize(v.FullName, HorizontalAlignment.Left, -1, 14).X,
            font.GetStringSize(WordsOf(v), HorizontalAlignment.Left, -1, 10).X) + (2f * Caps) + 8f);

    /// <summary>Under a name (the mock's line): their age and trade — <i>"45 · farmer"</i>, <i>"† 63 · woodcutter"</i>, <i>"left at 30"</i>.</summary>
    private string WordsOf(Villager v)
    {
        string age = v.Alive ? $"{v.AgeYears}" : v.LeftAtTick is not null ? $"left at {v.AgeYears}" : $"† {v.AgeYears}";
        return _world is not null && KnewBest(_world, v) is JobKind trade ? $"{age} · {_world.JobsCatalog.NameOf(trade)}" : age;
    }

    /// <summary>The trade a person has practised longest, or null for none.</summary>
    internal static JobKind? KnewBest(SimWorld world, Villager v)
    {
        SkillProgress? most = null;
        foreach (SkillProgress s in v.Skills)
        {
            if (most is null || s.Ticks > most.Ticks)
            {
                most = s;
            }
        }

        return most is { Ticks: > 0 } ? world.Config.SkillWithId(most.SkillId)?.GrownBy : null;
    }

    private static string Numeral(int n)
    {
        (int Value, string Letters)[] numerals = { (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") };
        var s = new System.Text.StringBuilder();
        foreach ((int value, string letters) in numerals)
        {
            while (n >= value)
            {
                s.Append(letters);
                n -= value;
            }
        }

        return s.ToString();
    }

    // ---------------------------------------------------------------
    //  Drawing it
    // ---------------------------------------------------------------

    /// <summary>Over the boughs: the row numerals, the stubs' dashed lines, the sprigs, the banners, the ribbons, the knots, the words, the buds.</summary>
    private void DrawOver(Control on)
    {
        Font font = GetThemeDefaultFont();
        foreach ((string numeral, float y) in _rows)
        {
            on.DrawString(font, new Vector2(Edge - 4f, y), numeral, HorizontalAlignment.Left, -1, 12, PersonTree.DeadWords);
        }

        foreach ((Vector2 from, Vector2 to) in _dashes)
        {
            DashedBough(on, from, to);
        }

        PersonTree.DrawTheSprigs(on, _sprigsAt);
        foreach (Banner b in _banners)
        {
            if (b.Plain)
            {
                on.DrawString(font, new Vector2(b.At.Position.X, b.At.End.Y - 3f), b.Text, HorizontalAlignment.Center, b.At.Size.X, 12, b.Tint);
                continue;
            }

            SliceBanner(on, b.At, b.Tint);
            on.DrawString(_heading!, new Vector2(b.At.Position.X + BannerCap, b.At.Position.Y + 18.5f), b.Text, HorizontalAlignment.Center,
                b.At.Size.X - (2f * BannerCap), 12, BannerWords);
            if (b.Family.Length > 0)
            {
                FamilyShields.Draw(on, b.Family, new Vector2(b.At.Position.X - 13f, b.At.Position.Y - 5f), 38.4f, gone: !b.AnyoneAlive);
            }
        }

        foreach (Ribbon r in _ribbons)
        {
            bool alive = r.Who.Alive;
            Color line = FamilyShields.ColourOf(r.Who.Surname);
            PersonTree.Slice(on, alive ? PersonTree._livingEnds! : PersonTree._deadEnds!, r.At, alive ? line : line.Lerp(PersonTree.FadeTo, 0.75f));
            PersonTree.Slice(on, alive ? PersonTree._living! : PersonTree._dead!, r.At, Colors.White);
            Color words = alive ? PersonTree.Words : PersonTree.DeadWords;
            float mid = r.At.Position.Y + Middle;
            on.DrawString(_bold!, new Vector2(r.At.Position.X + Caps, mid - 1.5f), r.Who.FullName, HorizontalAlignment.Center, r.At.Size.X - (2f * Caps), 14, words);
            on.DrawString(font, new Vector2(r.At.Position.X + Caps, mid + 9.5f), r.Words, HorizontalAlignment.Center, r.At.Size.X - (2f * Caps), 10, words);
            PersonTree.ShieldOn(on, r.At, r.Who);
            if (r.Who.Id == _marked)
            {
                on.DrawRect(r.At.Grow(3f), PersonTree.Ink with { A = 0.55f }, filled: false, width: 1.4f);
            }
        }

        foreach (Knot k in _knots)
        {
            on.DrawTextureRect(k.Folded ? _knotFolded! : PersonTree._knot!, KnotRect(k.At), false);
        }

        foreach (Stub s in _stubs)
        {
            Color words = s.Who.Alive ? PersonTree.Words : PersonTree.DeadWords;
            on.DrawString(font, new Vector2(s.At.Position.X, s.At.Position.Y + 12f), s.Who.FullName, HorizontalAlignment.Center, s.At.Size.X, 12, words);
            on.DrawString(font, new Vector2(s.At.Position.X, s.At.Position.Y + 26f), SimWorld.WithTheFamily(s.With), HorizontalAlignment.Center, s.At.Size.X, 11, PersonTree.DeadWords);
        }

        foreach (Note n in _notes)
        {
            on.DrawString(font, n.At, n.Text, HorizontalAlignment.Center, n.Wide, 12, PersonTree.DeadWords);
        }

        foreach (Bud b in _buds)
        {
            on.DrawTextureRect(_bud!, new Rect2(b.At.Position.X, b.At.Position.Y + 2f, BudSide, BudSide), false);
            on.DrawString(font, new Vector2(b.At.Position.X + BudSide + 6f, b.At.Position.Y + 15f), b.Text, HorizontalAlignment.Left, -1, 12, PersonTree.DeadWords);
        }
    }

    /// <summary>A stub's line (`family-tree-art.md §3`): dashed ink, 1.4 wide at 70 %, along the bough's own curve.</summary>
    private static void DashedBough(Control on, Vector2 from, Vector2 to)
    {
        Vector2 start = from + new Vector2(0f, 7f), bend = start + new Vector2(0f, 23f);
        Color ink = PersonTree.Ink with { A = 0.7f };
        Vector2 last = start;
        const int steps = 24;
        for (int s = 0; s <= steps; s++)
        {
            Vector2 next = bend.BezierInterpolate(bend + new Vector2(0f, 28f), to - new Vector2(0f, 42f), to, s / (float)steps);
            if (s % 2 == 0)
            {
                on.DrawLine(last, next, ink, 1.4f, true);
            }

            last = next;
        }
    }

    /// <summary>The banner's nine-slice along x: 36 master pixels a tail (18 drawn), the middle stretched, tinted with the line's colour.</summary>
    private static void SliceBanner(Control on, Rect2 at, Color tint)
    {
        Vector2 size = _banner!.GetSize();
        const float cap = 36f;
        on.DrawTextureRectRegion(_banner, new Rect2(at.Position, new Vector2(BannerCap, at.Size.Y)), new Rect2(0f, 0f, cap, size.Y), tint);
        on.DrawTextureRectRegion(_banner, new Rect2(at.Position + new Vector2(BannerCap, 0f), new Vector2(at.Size.X - (2f * BannerCap), at.Size.Y)),
            new Rect2(cap, 0f, size.X - (2f * cap), size.Y), tint);
        on.DrawTextureRectRegion(_banner, new Rect2(at.Position + new Vector2(at.Size.X - BannerCap, 0f), new Vector2(BannerCap, at.Size.Y)),
            new Rect2(size.X - cap, 0f, cap, size.Y), tint);
    }

    private static void LoadThePieces()
    {
        PersonTree.LoadThePieces();
        if (_banner is not null)
        {
            return;
        }

        const string at = "res://textures/ui/tree/";
        _knotFolded = GD.Load<Texture2D>(at + "knot-folded.png");
        _banner = GD.Load<Texture2D>(at + "banner.png");
        _bud = GD.Load<Texture2D>(at + "bud.png");
        _heading = GD.Load<FontFile>("res://fonts/Metamorphous/Metamorphous-Regular.ttf");
    }
}
