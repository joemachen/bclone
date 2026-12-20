using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ One person's family, drawn around them (`chronicle.md §3.2`, piece 3, D1146): their parents and their partner's above, the couple,
/// their children below with a count of grandchildren under each, and the person's grandparents named over their parents — every name
/// a click that moves the page to them.
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>Drawn with the village tree's painted pieces</b> (A448, Joe's <i>"A, the house chart"</i>, `family-tree-art.md §3`): a ribbon a
/// name (its swallowtails in the family's colour, faded for the dead), the couple's knot, boughs of bark with sprigs — one look for this
/// tree and the Records window's, not a second invented here. The masters are 2×, drawn at half their pixels.
/// </para>
/// <para>
/// Laid out once when the page is written (once a game day, or on a click), never per frame: the boughs are <see cref="Line2D"/>s,
/// ink first and bark over, so boughs from one knot join as one tree; the ribbons, knots and words are drawn over them by one layer.
/// </para>
/// </remarks>
public partial class PersonTree : Control
{
    private const float RibbonHeight = 36f, RibbonLeast = 124f, Caps = 14f, CoupleGap = 22f, RowApart = 148f, Margin = 16f;
    private const float Middle = 16.5f, KnotWide = 20f, KnotHigh = 14f, ChildGap = 14f, SidesApart = 48f, AboveNames = 22f, NotesOnly = 44f + FaceLift;

    /// <summary>⭐ A face stands over each name (A548): its side, and how far it rises above its ribbon's top — the last of it, its border's lower curls, goes behind the ribbon, so no curl touches a name.</summary>
    private const float Face = VillagerPortraits.OnTheTree, FaceLift = 57f;

    /// <summary>How far into a face's square a bough goes, to be under its ring.</summary>
    private const float FaceIn = 8f;

    internal static readonly Color Ink = new("#1e140c"), Words = new("#2a1c10"), DeadWords = new("#7a6c5a"), FadeTo = new("#b4aa98");

    internal static Texture2D? _living, _livingEnds, _dead, _deadEnds, _knot, _bough;
    internal static Texture2D[]? _sprigs;

    private readonly List<Ribbon> _ribbons = new();
    private readonly List<Vector2> _knots = new();
    private readonly List<Note> _notes = new();
    private readonly List<(Vector2 At, float Angle, int Sprig)> _sprigsAt = new();
    private Layer? _layer;
    private Font? _bold;

    /// <summary>For the probe: the ribbons, knots and boughs laid.</summary>
    internal int RibbonCount => _ribbons.Count;

    internal int KnotCount => _knots.Count;

    /// <summary>For the probe: whose face is over their name, and whether every face ends above the words on the ribbon under it.</summary>
    internal Texture2D? PortraitOf(int id) => _ribbons.Find(r => r.Who.Id == id).Portrait;

    internal bool FacesClearOfNames => _ribbons.TrueForAll(r => r.FaceAt.End.Y <= NameAt(r).Y - (NameSize * 0.75f));

    internal int BoughCount => GetChildren().OfType<Line2D>().Count();

    private readonly record struct Ribbon(Villager Who, Rect2 At, string Name, string Years, bool Person, Texture2D Portrait)
    {
        /// <summary>Where the face stands, over the middle of the name; and the two together.</summary>
        internal Rect2 FaceAt => new(At.GetCenter().X - (Face / 2f), At.Position.Y - FaceLift, Face, Face);

        internal Rect2 Whole => At.Merge(FaceAt);
    }

    private readonly record struct Note(string Text, Vector2 At, float Wide, int Size);

    /// <summary>The layer the ribbons, knots and words are drawn on, over the boughs.</summary>
    private sealed partial class Layer : Control
    {
        public Action<Control>? Drawn { get; set; }

        public override void _Draw() => Drawn?.Invoke(this);
    }

    /// <summary>Lay the family out and draw it, each with the face <paramref name="faceOf"/> gives; <paramref name="open"/> moves the page to a name or a face clicked.</summary>
    internal void Lay(FamilyOnThePage family, SimWorld world, Func<Villager, Texture2D> faceOf, Action<int> open)
    {
        LoadThePieces();
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        _ribbons.Clear();
        _knots.Clear();
        _notes.Clear();
        _sprigsAt.Clear();
        Font font = GetThemeDefaultFont();
        _bold ??= Bolder(font);

        // ── Across: the person's parents on the left, the partner's on the right; the couple under them; the children under the couple.
        Villager person = family.Person;
        // Where neither side's parents were kept there is no bough to draw down and no grandparent to name: the notes sit just above
        // the couple, not a whole row up.
        bool anyPair = family.Parents.Count == 2 || (family.Partner is not null && family.PartnersParents.Count == 2);
        float y0 = anyPair ? Margin + FaceLift + (family.Grandparents.Count > 0 ? AboveNames : 0f) : 0f, y1 = y0 + (anyPair ? RowApart : NotesOnly), y2 = y1 + RowApart;
        (float leftWide, float leftKnot) = Pair(family.Parents, font);
        float rightAt = leftWide + SidesApart;
        (float rightWide, float rightKnot) = family.Partner is null ? (0f, 0f) : Pair(family.PartnersParents, font);
        float personWide = WidthOf(person.FullName, font);
        float partnerWide = family.Partner is null ? 0f : WidthOf(family.Partner.FullName, font);
        float personX = leftKnot - (personWide / 2f);
        if (family.Partner is not null)
        {
            // The couple must not touch: the right side moves out until the partner stands clear of the person.
            float partnerX = rightAt + rightKnot - (partnerWide / 2f);
            float shortBy = personX + personWide + SidesApart - partnerX;
            if (shortBy > 0f)
            {
                rightAt += shortBy;
            }
        }

        float coupleKnotX = family.Partner is null
            ? leftKnot
            : ((personX + personWide) + (rightAt + rightKnot - (partnerWide / 2f))) / 2f;
        float childrenWide = 0f;
        var childWides = new List<float>();
        foreach (ChildOnThePage c in family.Children)
        {
            float w = WidthOf(c.Child.Name, font);
            childWides.Add(w);
            childrenWide += w;
        }

        childrenWide += Mathf.Max(0, family.Children.Count - 1) * ChildGap;
        float left = Mathf.Min(0f, Mathf.Min(personX, coupleKnotX - (childrenWide / 2f)));
        float shift = Margin - left;

        // ── The top row: each side's parents with their knot, or a note where they were not recorded.
        PlaceThePair(family.Parents, shift, y0, person, font, faceOf);
        if (family.Partner is not null)
        {
            PlaceThePair(family.PartnersParents, shift + rightAt, y0, family.Partner, font, faceOf);
        }

        // ── The couple.
        var personAt = new Rect2(shift + personX, y1, personWide, RibbonHeight);
        _ribbons.Add(new Ribbon(person, personAt, person.FullName, YearsOf(person), Person: true, faceOf(person)));
        var boughs = new List<(Vector2 From, Vector2 To)>();
        if (family.Parents.Count == 2)
        {
            boughs.Add((new Vector2(shift + leftKnot, y0 + Middle), new Vector2(personAt.GetCenter().X, y1 - FaceLift + FaceIn)));
        }

        float knotX = shift + coupleKnotX;
        if (family.Partner is Villager partner)
        {
            var partnerAt = new Rect2(shift + rightAt + rightKnot - (partnerWide / 2f), y1, partnerWide, RibbonHeight);
            _ribbons.Add(new Ribbon(partner, partnerAt, partner.FullName, YearsOf(partner), Person: false, faceOf(partner)));
            _knots.Add(new Vector2(knotX, y1 + Middle));
            if (family.PartnersParents.Count == 2)
            {
                boughs.Add((new Vector2(shift + rightAt + rightKnot, y0 + Middle), new Vector2(partnerAt.GetCenter().X, y1 - FaceLift + FaceIn)));
            }
        }

        // ── The children, eldest first, a count of their own children under each.
        float x = knotX - (childrenWide / 2f);
        for (int i = 0; i < family.Children.Count; i++)
        {
            ChildOnThePage c = family.Children[i];
            var at = new Rect2(x, y2, childWides[i], RibbonHeight);
            _ribbons.Add(new Ribbon(c.Child, at, c.Child.Name, YearsOf(c.Child), Person: false, faceOf(c.Child)));
            boughs.Add((new Vector2(knotX, y1 + Middle), new Vector2(at.GetCenter().X, y2 - FaceLift + FaceIn)));
            if (c.Grandchildren > 0)
            {
                _notes.Add(new Note(c.Grandchildren == 1 ? "+1 grandchild" : $"+{c.Grandchildren} grandchildren", new Vector2(x, y2 + RibbonHeight + 13f), childWides[i], 11));
            }

            x += childWides[i] + ChildGap;
        }

        float right = 0f, bottom = family.Children.Count > 0 ? y2 + RibbonHeight + 20f : y1 + RibbonHeight;
        foreach (Ribbon r in _ribbons)
        {
            right = Mathf.Max(right, r.At.End.X);
        }

        foreach (Note n in _notes)
        {
            right = Mathf.Max(right, n.At.X + n.Wide);
        }

        CustomMinimumSize = new Vector2(right + Margin, bottom + Margin);
        LayTheBoughs(this, boughs, _sprigsAt);
        _layer = new Layer { MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps, Size = CustomMinimumSize, Drawn = DrawOver };
        AddChild(_layer);

        // ── Every name a click (but the person's own, whose page this is).
        foreach (Ribbon r in _ribbons)
        {
            if (!r.Person)
            {
                AddAClick(r.Whole, r.Who, world, open);
            }
        }

        AddTheGrandparents(family, world, font, open);
    }

    /// <summary>A pair of parents' width and where their knot falls; a note's width where they were not recorded.</summary>
    private (float Wide, float Knot) Pair(IReadOnlyList<Villager> parents, Font font)
    {
        if (parents.Count < 2)
        {
            return (150f, 75f);
        }

        float a = WidthOf(parents[0].FullName, font), b = WidthOf(parents[1].FullName, font);
        return (a + CoupleGap + b, a + (CoupleGap / 2f));
    }

    private void PlaceThePair(IReadOnlyList<Villager> parents, float at, float y, Villager child, Font font, Func<Villager, Texture2D> faceOf)
    {
        if (parents.Count < 2)
        {
            string why = child.Founder || child.ArrivedAtTick != 0 || child.CameByLetterOf != 0
                ? "came from outside the valley"
                : "parents not recorded";
            _notes.Add(new Note(why, new Vector2(at, y + Middle + 4f), 150f, 12));
            return;
        }

        float a = WidthOf(parents[0].FullName, font), b = WidthOf(parents[1].FullName, font);
        _ribbons.Add(new Ribbon(parents[0], new Rect2(at, y, a, RibbonHeight), parents[0].FullName, YearsOf(parents[0]), Person: false, faceOf(parents[0])));
        _ribbons.Add(new Ribbon(parents[1], new Rect2(at + a + CoupleGap, y, b, RibbonHeight), parents[1].FullName, YearsOf(parents[1]), Person: false, faceOf(parents[1])));
        _knots.Add(new Vector2(at + a + (CoupleGap / 2f), y + Middle));
    }

    /// <summary>The person's grandparents, named small over their parents' faces — each a click (§3.2).</summary>
    private void AddTheGrandparents(FamilyOnThePage family, SimWorld world, Font font, Action<int> open)
    {
        foreach (Ribbon parent in _ribbons.Where(r => family.Parents.Contains(r.Who)))
        {
            List<Villager> theirs = family.Grandparents.Where(g => g.Id == parent.Who.ParentIds.First || g.Id == parent.Who.ParentIds.Second).ToList();
            if (theirs.Count == 0)
            {
                continue;
            }

            const int size = 12;
            const string between = " · ";
            float wide = theirs.Sum(g => font.GetStringSize(g.Name, HorizontalAlignment.Left, -1, size).X)
                + ((theirs.Count - 1) * font.GetStringSize(between, HorizontalAlignment.Left, -1, size).X);
            float x = parent.At.GetCenter().X - (wide / 2f);
            float y = parent.FaceAt.Position.Y - 5f;
            for (int i = 0; i < theirs.Count; i++)
            {
                float w = font.GetStringSize(theirs[i].Name, HorizontalAlignment.Left, -1, size).X;
                _notes.Add(new Note(theirs[i].Name, new Vector2(x, y), w, size));
                AddAClick(new Rect2(x, y - 13f, w, 17f), theirs[i], world, open);
                x += w;
                if (i < theirs.Count - 1)
                {
                    float gap = font.GetStringSize(between, HorizontalAlignment.Left, -1, size).X;
                    _notes.Add(new Note(between, new Vector2(x, y), gap, size));
                    x += gap;
                }
            }
        }

        _layer?.QueueRedraw();
    }

    private void AddAClick(Rect2 at, Villager who, SimWorld world, Action<int> open)
    {
        var click = new Button
        {
            Flat = true,
            Position = at.Position,
            Size = at.Size,
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand,
            TooltipText = world.LifeHeading(who),
        };
        var none = new StyleBoxEmpty();
        foreach (string state in new[] { "normal", "hover", "pressed", "focus", "hover_pressed" })
        {
            click.AddThemeStyleboxOverride(state, none);
        }

        int id = who.Id;
        click.Pressed += () => open(id);
        AddChild(click);
    }

    /// <summary>
    /// The boughs (`family-tree-art.md §3`): from a knot (7 below its centre) straight down 23, then a curve to a ribbon's top — every
    /// one first as an ink line, then every one in bark, tapering, so boughs from one knot join clean; sprigs set along each.
    /// One way for both trees — this page's and the village tree's (piece 5).
    /// </summary>
    internal static void LayTheBoughs(Node on, List<(Vector2 From, Vector2 To)> boughs, List<(Vector2 At, float Angle, int Sprig)> sprigs)
    {
        var paths = new List<Vector2[]>();
        foreach ((Vector2 from, Vector2 to) in boughs)
        {
            Vector2 start = from + new Vector2(0f, 7f), bend = start + new Vector2(0f, 23f);
            var points = new List<Vector2> { start };
            const int steps = 16;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                points.Add(bend.BezierInterpolate(bend + new Vector2(0f, 28f), to - new Vector2(0f, 42f), to, t));
            }

            paths.Add(points.ToArray());
        }

        var taper = new Curve();
        taper.AddPoint(new Vector2(0f, 1f));
        taper.AddPoint(new Vector2(1f, 3.4f / 5.4f));
        foreach (Vector2[] path in paths)
        {
            on.AddChild(new Line2D { Points = path, Width = 5.4f + 1.6f, WidthCurve = taper, DefaultColor = Ink, JointMode = Line2D.LineJointMode.Round, BeginCapMode = Line2D.LineCapMode.Round });
        }

        foreach (Vector2[] path in paths)
        {
            on.AddChild(new Line2D
            {
                Points = path,
                Width = 5.4f,
                WidthCurve = taper,
                Texture = _bough,
                TextureMode = Line2D.LineTextureMode.Tile,
                TextureRepeat = TextureRepeatEnum.Enabled,
                JointMode = Line2D.LineJointMode.Round,
            });
            SetTheSprigs(path, sprigs);
        }
    }

    /// <summary>One sprig every 26–40 px from 22 in, alternating sides, 50–70° off the bough — chosen by a hash of the bough, never at random.</summary>
    private static void SetTheSprigs(Vector2[] path, List<(Vector2 At, float Angle, int Sprig)> sprigs)
    {
        int seed = (int)(path[0].X * 31f) ^ (int)(path[^1].X * 17f) ^ (int)(path[^1].Y * 7f);
        float along = 0f, next = 22f;
        int side = 1, n = 0;
        for (int i = 1; i < path.Length; i++)
        {
            Vector2 a = path[i - 1], b = path[i];
            float length = a.DistanceTo(b);
            while (along + length >= next && next < PathLength(path) - 14f)
            {
                Vector2 at = a.Lerp(b, (next - along) / length);
                float turn = Mathf.DegToRad(50f + (Hash(seed, n, 1) * 20f)) * side;
                sprigs.Add((at, (b - a).Angle() + turn, (int)(Hash(seed, n, 2) * 4f) % 4));
                next += 26f + (Hash(seed, n, 3) * 14f);
                side = -side;
                n++;
            }

            along += length;
        }
    }

    private static float PathLength(Vector2[] path)
    {
        float length = 0f;
        for (int i = 1; i < path.Length; i++)
        {
            length += path[i - 1].DistanceTo(path[i]);
        }

        return length;
    }

    private static float Hash(int seed, int i, int salt)
    {
        uint h = (uint)(seed * 73856093) ^ (uint)(i * 19349663) ^ (uint)(salt * 83492791);
        h ^= h >> 13;
        h *= 0x5bd1e995;
        h ^= h >> 15;
        return (h & 0xFFFFFF) / (float)0x1000000;
    }

    private const int NameSize = 14;

    /// <summary>Where a ribbon's name is written: the left end of its baseline.</summary>
    private static Vector2 NameAt(Ribbon r) => r.At.Position + new Vector2(Caps, Middle - 1.5f);

    /// <summary>Over the boughs: the faces, the sprigs, the ribbons (ends in the family's colour), the knots, every word.</summary>
    private void DrawOver(Control on)
    {
        Font font = GetThemeDefaultFont();
        DrawTheSprigs(on, _sprigsAt);
        foreach (Ribbon r in _ribbons)
        {
            bool alive = r.Who.Alive;
            Color line = FamilyShields.ColourOf(r.Who.Surname);
            on.DrawTextureRect(r.Portrait, r.FaceAt, false); // before the ribbon, which covers its lower curls
            Slice(on, alive ? _livingEnds! : _deadEnds!, r.At, alive ? line : line.Lerp(FadeTo, 0.75f));
            Slice(on, alive ? _living! : _dead!, r.At, Colors.White);
            Color words = alive ? Words : DeadWords;
            on.DrawString(_bold!, NameAt(r), r.Name, HorizontalAlignment.Center, r.At.Size.X - (2f * Caps), NameSize, words);
            on.DrawString(font, NameAt(r) + new Vector2(0f, 11f), r.Years, HorizontalAlignment.Center, r.At.Size.X - (2f * Caps), 10, words);
            ShieldOn(on, r.At, r.Who);
            if (r.Person)
            {
                on.DrawRect(r.Whole.Grow(3f), Ink with { A = 0.55f }, filled: false, width: 1.4f);
            }
        }

        foreach (Vector2 k in _knots)
        {
            on.DrawTextureRect(_knot!, new Rect2(k.X - (KnotWide / 2f), k.Y - (KnotHigh / 2f), KnotWide, KnotHigh), false);
        }

        foreach (Note n in _notes)
        {
            on.DrawString(font, n.At, n.Text, HorizontalAlignment.Center, n.Wide, n.Size, DeadWords);
        }
    }

    /// <summary>The sprigs set along the boughs: each stem starts at (2, 12) of its 14 × 14 and points up and right (−45°), turned along its angle.</summary>
    internal static void DrawTheSprigs(Control on, List<(Vector2 At, float Angle, int Sprig)> sprigs)
    {
        foreach ((Vector2 at, float angle, int sprig) in sprigs)
        {
            on.DrawSetTransform(at, angle + (Mathf.Pi / 4f), Vector2.One);
            on.DrawTextureRect(_sprigs![sprig], new Rect2(-2f, -12f, 14f, 14f), false);
        }

        on.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    /// <summary>⭐ The family's shield over a ribbon's left tail (`family-sigils.md §6`), faded with the ribbon when they are gone. Both trees'.</summary>
    internal static void ShieldOn(Control on, Rect2 ribbon, Villager who)
    {
        if (who.Surname.Length > 0)
        {
            FamilyShields.Draw(on, who.Surname, new Vector2(ribbon.Position.X - 6f, ribbon.Position.Y + Middle - 13f), 24f, gone: !who.Alive);
        }
    }

    /// <summary>A ribbon's nine-slice, along x only: 28 master pixels a cap (14 drawn), the middle stretched.</summary>
    internal static void Slice(Control on, Texture2D texture, Rect2 at, Color tint)
    {
        Vector2 size = texture.GetSize();
        float cap = 28f;
        on.DrawTextureRectRegion(texture, new Rect2(at.Position, new Vector2(Caps, at.Size.Y)), new Rect2(0f, 0f, cap, size.Y), tint);
        on.DrawTextureRectRegion(texture, new Rect2(at.Position + new Vector2(Caps, 0f), new Vector2(at.Size.X - (2f * Caps), at.Size.Y)), new Rect2(cap, 0f, size.X - (2f * cap), size.Y), tint);
        on.DrawTextureRectRegion(texture, new Rect2(at.Position + new Vector2(at.Size.X - Caps, 0f), new Vector2(Caps, at.Size.Y)), new Rect2(size.X - cap, 0f, cap, size.Y), tint);
    }

    private float WidthOf(string name, Font font) =>
        Mathf.Max(RibbonLeast, (_bold ?? font).GetStringSize(name, HorizontalAlignment.Left, -1, 14).X + (2f * Caps) + 8f);

    /// <summary>Under a name: their age, or the age they died at.</summary>
    private static string YearsOf(Villager v) => v.Alive ? $"{v.AgeYears}" : $"† {v.AgeYears}";

    internal static Font Bolder(Font font)
    {
        var bold = new FontVariation { BaseFont = font };
        bold.VariationOpentype = new Godot.Collections.Dictionary { { TextServerManager.GetPrimaryInterface().NameToTag("wght"), 600 } };
        return bold;
    }

    internal static void LoadThePieces()
    {
        if (_living is not null)
        {
            return;
        }

        const string at = "res://textures/ui/tree/";
        _living = GD.Load<Texture2D>(at + "ribbon-living.png");
        _livingEnds = GD.Load<Texture2D>(at + "ribbon-ends.png");
        _dead = GD.Load<Texture2D>(at + "ribbon-dead.png");
        _deadEnds = GD.Load<Texture2D>(at + "ribbon-ends-dead.png");
        _knot = GD.Load<Texture2D>(at + "knot-open.png");
        _bough = GD.Load<Texture2D>(at + "bough.png");
        _sprigs = new[] { GD.Load<Texture2D>(at + "sprig-1.png"), GD.Load<Texture2D>(at + "sprig-2.png"), GD.Load<Texture2D>(at + "sprig-3.png"), GD.Load<Texture2D>(at + "sprig-4.png") };
    }
}
