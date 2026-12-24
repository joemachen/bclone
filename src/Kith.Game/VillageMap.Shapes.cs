using System.Text.Json;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>One face of a painted roof: the way it looks (the painting's own frame, its front −y) and its ground, as triangles in tiles.</summary>
internal sealed record ShapeFace(Vector2 Out, Vector2[] Triangles);

/// <summary>
/// One level of a painted roof — the roof itself, or what stands on it (a manor's upper storey, a cottage's dormers): where its painting
/// lies on the sheet, its faces, its outline, its shadow's three washes. <paramref name="Stands"/>: what is on the roof also stands on the
/// ground (the library's tall hall). The roof itself alone carries the whole building's <paramref name="Ring"/> of eaves, its ground, walls and timbers.
/// </summary>
internal sealed record ShapeLevel(
    Vector2 At, Rect2 Paint, float Lift, ShapeFace[] Faces, Vector2[][] Outline, Vector2[][] Shade, bool Stands, Vector2[][] Ring, Vector2[] Ground, Vector2[][] Walls,
    (Vector2 From, Vector2 To, int Kind)[] Beams, (Vector2 From, Vector2 To)[] Rafters);

/// <summary>One version of a building as painted in Photoshop: its sheet, and the shape the game lights, shades and fits things to.</summary>
internal sealed record BuildingShape(
    string Sheet, Vector2 SheetSize, Color Colour, Vector2 Half, ShapeLevel[] Levels, Vector2 Hatch, Vector2 White,
    Vector2[] Chimneys, Rect2 Stack, float StackSize, Vector2[] Vents, Rect2 Vent, float VentSize)
{
    /// <summary>A market's or a stall's own trodden ground (A615, `VillageMap.OpenShapes.cs`); null for a building with a yard.</summary>
    public ShapeLevel? Floor { get; init; }

    /// <summary>What stands on that ground with no roof of its own: the counters, a well's kerb, a post mill's mound.</summary>
    public ShapeLevel? Under { get; init; }

    /// <summary>A mill's sail on the sheet, px; nothing for any other kind.</summary>
    public Rect2 Sail { get; init; }

    /// <summary>A stall's counters in the painting's plan, tiles: from, to, across.</summary>
    public float[][] Counters { get; init; } = Array.Empty<float[]>();

    /// <summary>The places a market's goods (a well's pail) lie in, in the painting's plan, tiles: x, y, half width, half depth.</summary>
    public float[][] Bays { get; init; } = Array.Empty<float[]>();

    /// <summary>A chapel's or church's bell (A617): what it hangs in, in the painting's plan — x, y, half width, half depth, tiles — and its size; empty for any other kind.</summary>
    public float[] Bell { get; init; } = Array.Empty<float>();

    /// <summary>The mouth of a chapel's or church's porch, in the painting's plan: its step lies before it.</summary>
    public Vector2 Porch { get; init; }
}

/// <remarks>
/// ⭐⭐ THREE PAINTED VERSIONS OF A BUILDING (A609, `specs/building-versions.md`; Joe: <i>"i love them all. yes, use all three
/// versions"</i>). Each version is a painting made in Photoshop from a roof plan, and that plan's shape as data. Which one a building
/// wears comes from the ground it stands on, so it is the same for life, whoever lives there, across a save and from the site to the
/// ruin; nothing is saved and nothing is hashed. It is worked out as the building is laid and kept with it (<see cref="CachedRoof"/>).
/// </remarks>
public partial class VillageMap
{
    /// <summary>Where the versions live: <c>&lt;kind&gt;.json</c>, and a sheet a version — <c>cabin_a.png</c>, and re-roofed <c>cabin_a_slate.png</c>, <c>cabin_a_tile.png</c>.</summary>
    internal const string VersionsAt = "res://textures/buildings/versions/";

    /// <summary>The sheets' scale: pixels a tile (the closest look is <see cref="MaxPixelsPerTile"/>).</summary>
    internal const float ShapePixels = 128f;

    /// <summary>How many versions a kind is painted in.</summary>
    internal const int VersionsOfAKind = 3;

    private static readonly Dictionary<string, Dictionary<string, BuildingShape>?> _shapes = new();
    private static readonly Dictionary<string, CanvasTexture?> _shapeSheets = new();

    /// <summary>The kinds painted in versions, by their yard: the painting's name, and the material that is the kind's own.</summary>
    internal static readonly Dictionary<YardKind, (string Name, RoofMaterial Own)> PaintedInVersions = new()
    {
        [YardKind.Cabin] = ("cabin", RoofMaterial.Thatch),
        [YardKind.Cottage] = ("cottage", RoofMaterial.Shingle),
        [YardKind.Manor] = ("manor", RoofMaterial.Slate),
        [YardKind.Woodcutter] = ("woodcutter", RoofMaterial.Shingle),
        [YardKind.Library] = ("library", RoofMaterial.Slate),
        [YardKind.Builder] = ("builder", RoofMaterial.Shingle),
        [YardKind.Granary] = ("granary", RoofMaterial.Thatch),
        [YardKind.Warehouse] = ("warehouse", RoofMaterial.Shingle),
        [YardKind.Forager] = ("forager", RoofMaterial.Turf),
        [YardKind.Forester] = ("forester", RoofMaterial.Turf),
        [YardKind.Farmhouse] = ("farmhouse", RoofMaterial.Thatch),
        [YardKind.Fisher] = ("fisher", RoofMaterial.Boards),
        [YardKind.Hunter] = ("hunter", RoofMaterial.Shingle),
        [YardKind.School] = ("school", RoofMaterial.Shingle),
        [YardKind.Smith] = ("smith", RoofMaterial.Slate),
        [YardKind.Tailor] = ("tailor", RoofMaterial.Tile),
        [YardKind.Workshop] = ("workshop", RoofMaterial.Shingle),
        [YardKind.Herbalist] = ("herbalist", RoofMaterial.Thatch),
        [YardKind.Bakery] = ("bakery", RoofMaterial.Tile),
        [YardKind.TradingPost] = ("tradingpost", RoofMaterial.Slate),
        [YardKind.Barn] = ("barn", RoofMaterial.Tile),
        [YardKind.Brewery] = ("brewery", RoofMaterial.Shingle),
        [YardKind.Tavern] = ("tavern", RoofMaterial.Thatch),
        [YardKind.Sawpit] = ("sawpit", RoofMaterial.Shingle),
        [YardKind.MasonsYard] = ("masonsyard", RoofMaterial.Slate),
        [YardKind.ClayPit] = ("claypit", RoofMaterial.Turf),
        [YardKind.Kiln] = ("kiln", RoofMaterial.Shingle),
        [YardKind.Creamery] = ("creamery", RoofMaterial.StoneSlab),
        [YardKind.Orchard] = ("orchard", RoofMaterial.Shingle),
        [YardKind.Smokehouse] = ("smokehouse", RoofMaterial.Boards),
        [YardKind.Infirmary] = ("infirmary", RoofMaterial.Shingle),
    };

    /// <summary>The kinds whose yard is a strip before their door (<see cref="LayoutOf"/>): the plan's front turns to the door's side with it.</summary>
    private static bool YardBeforeTheDoor(YardKind yard) =>
        yard is YardKind.Library or YardKind.Granary or YardKind.Warehouse or YardKind.Farmhouse or YardKind.Forager or YardKind.Forester
            or YardKind.Fisher or YardKind.School or YardKind.Herbalist or YardKind.Tavern or YardKind.Infirmary;

    /// <summary>
    /// ⭐ Pure: the version a building wears — 0, 1 or 2 — from the ground it stands on. Not its number in the sim: a house's is its
    /// family's, and a house outlives a family; the ground is the one thing a building never changes.
    /// </summary>
    internal static int VersionOf(GridPos ground) => Math.Min(VersionsOfAKind - 1, (int)(Hash01(ground.X, ground.Y, 877) * VersionsOfAKind));

    /// <summary>Pure: whether a home is laid the other way round, left for right — from its ground, as its version is.</summary>
    internal static bool LaidMirrored(GridPos ground) => Hash01(ground.Y, ground.X, 431) < 0.5f;

    /// <summary>The painted shape a building of this look wears on this ground, or null: a kind not painted in versions yet, or no ground given.</summary>
    internal static BuildingShape? ShapeOf(RoofLook look, GridPos? ground) =>
        ground is GridPos at
            && (look.Form == RoofForm.Roof ? PaintedInVersions.TryGetValue(look.Yard, out (string Name, RoofMaterial Own) kind) : OpenInVersions.TryGetValue(look.Form, out kind))
            ? ShapeNamed(kind.Name, VersionOf(at), look.Material == kind.Own && !look.Relaid ? null : look.Material)
            : null;

    /// <summary>One kind's version by its name, in its own roof (<paramref name="reroofed"/> null) or in slate or tile (7H).</summary>
    internal static BuildingShape? ShapeNamed(string kind, int version, RoofMaterial? reroofed)
    {
        if (!_shapes.TryGetValue(kind, out Dictionary<string, BuildingShape>? versions))
        {
            _shapes[kind] = versions = ReadShapes(kind);
        }

        if (versions is null)
        {
            return null;
        }

        string letter = ((char)('a' + version)).ToString();
        string roof = reroofed switch { RoofMaterial.Slate => "_slate", RoofMaterial.Tile => "_tile", _ => string.Empty };
        return versions.TryGetValue(letter + roof, out BuildingShape? shape) || versions.TryGetValue(letter, out shape) ? shape : null;
    }

    private static Dictionary<string, BuildingShape>? ReadShapes(string kind)
    {
        string path = VersionsAt + kind + ".json";
        string text = Godot.FileAccess.FileExists(path) ? Godot.FileAccess.GetFileAsString(path) : string.Empty;
        if (text.Length == 0)
        {
            GD.PushError($"[Kith] the {kind}'s painted versions are missing at {path}: it draws as it did before them");
            return null;
        }

        using JsonDocument file = JsonDocument.Parse(text);
        JsonElement root = file.RootElement;
        Vector2 half = PointIn(root.GetProperty("half"));
        var versions = new Dictionary<string, BuildingShape>();
        foreach (JsonProperty version in root.GetProperty("versions").EnumerateObject())
        {
            JsonElement v = version.Value;
            Rect2 Square(string name, out float size)
            {
                size = 0f;
                if (!v.TryGetProperty(name, out JsonElement at))
                {
                    return default;
                }

                float[] n = Numbers(at);
                size = n[3];
                return new Rect2(n[0], n[1], n[2], n[2]);
            }

            float[][] Lists(string name) => v.TryGetProperty(name, out JsonElement lists) ? lists.EnumerateArray().Select(Numbers).ToArray() : Array.Empty<float[]>();
            ShapeLevel? Layer(string name) => v.TryGetProperty(name, out JsonElement layer) ? LevelIn(layer) : null;
            float[] sail = v.TryGetProperty("sail", out JsonElement cloth) ? Numbers(cloth) : new float[4];
            Rect2 stack = Square("stack", out float stackSize), vent = Square("vent", out float ventSize);
            versions[version.Name] = new BuildingShape(
                $"{VersionsAt}{kind}_{version.Name}.png", PointIn(v.GetProperty("sheet")), new Color(v.GetProperty("colour").GetString()!), half,
                v.GetProperty("levels").EnumerateArray().Select(LevelIn).ToArray(), PointIn(v.GetProperty("hatch")), PointIn(v.GetProperty("white")),
                v.GetProperty("chimneys").EnumerateArray().Select(PointIn).ToArray(), stack, stackSize,
                v.GetProperty("vents").EnumerateArray().Select(PointIn).ToArray(), vent, ventSize)
            {
                Floor = Layer("floor"), Under = Layer("under"), Sail = new Rect2(sail[0], sail[1], sail[2], sail[3]), Counters = Lists("counters"), Bays = Lists("bays"),
                Bell = v.TryGetProperty("bell", out JsonElement bell) ? Numbers(bell) : Array.Empty<float>(),
                Porch = v.TryGetProperty("porch", out JsonElement porch) ? PointIn(porch) : default,
            };
        }

        return versions;
    }

    private static float[] Numbers(JsonElement list) => list.EnumerateArray().Select(n => n.GetSingle()).ToArray();

    private static Vector2 PointIn(JsonElement pair) => new(pair[0].GetSingle(), pair[1].GetSingle());

    private static Vector2[] Points(JsonElement flat)
    {
        float[] n = Numbers(flat);
        var points = new Vector2[n.Length / 2];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new Vector2(n[2 * i], n[(2 * i) + 1]);
        }

        return points;
    }

    private static ShapeLevel LevelIn(JsonElement level)
    {
        Vector2[][] Rings(string name) => level.TryGetProperty(name, out JsonElement rings)
            ? rings.EnumerateArray().Select(ring => ring.EnumerateArray().Select(PointIn).ToArray()).ToArray()
            : Array.Empty<Vector2[]>();
        float[][] Rows(string name) => level.TryGetProperty(name, out JsonElement rows) ? rows.EnumerateArray().Select(Numbers).ToArray() : Array.Empty<float[]>();
        float[] paint = Numbers(level.GetProperty("paint"));
        return new ShapeLevel(
            PointIn(level.GetProperty("at")), new Rect2(paint[0], paint[1], paint[2] - paint[0], paint[3] - paint[1]),
            level.GetProperty("lift").GetSingle(),
            level.GetProperty("faces").EnumerateArray().Select(f => new ShapeFace(PointIn(f.GetProperty("out")), Points(f.GetProperty("tris")))).ToArray(),
            Rings("outline"), level.GetProperty("shade").EnumerateArray().Select(Points).ToArray(),
            level.TryGetProperty("stands", out JsonElement stands) && stands.GetBoolean(), Rings("ring"),
            level.TryGetProperty("ground", out JsonElement ground) ? Points(ground) : Array.Empty<Vector2>(), Rings("walls"),
            Rows("beams").Select(b => (new Vector2(b[0], b[1]), new Vector2(b[2], b[3]), (int)b[4])).ToArray(),
            Rows("rafters").Select(r => (new Vector2(r[0], r[1]), new Vector2(r[2], r[3]))).ToArray());
    }

    /// <summary>A version's sheet, loaded the first time one is drawn and kept.</summary>
    private static CanvasTexture? ShapeSheetOf(string path)
    {
        if (!_shapeSheets.TryGetValue(path, out CanvasTexture? held))
        {
            Texture2D? painting = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            if (painting is null)
            {
                GD.PushError($"[Kith] a building's painting is missing at {path}: that building draws flat");
            }

            _shapeSheets[path] = held = painting is null ? null : new CanvasTexture { DiffuseTexture = painting, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        }

        return held;
    }

    // ------------------------------------------------------------------ the shape on its ground

    /// <summary>
    /// A shape laid on one building's ground, in the building's own frame (tiles from its middle, before it is turned to its facing): its
    /// front to the building's, its yard side to the yard, stretched to the ground where a mod has given the kind another size.
    /// </summary>
    internal sealed class PlacedShape
    {
        private readonly Vector2 _roofAt;
        private readonly Vector2 _fit;
        private readonly int _quarter;
        private readonly bool _mirrored;

        public PlacedShape(BuildingShape shape, Vector2 roofAt, float eavesWide, float eavesDeep, int quarter, bool mirrored)
        {
            Shape = shape;
            _roofAt = roofAt;
            _quarter = quarter & 3;
            _mirrored = mirrored;
            bool across = (_quarter & 1) == 1;
            _fit = new Vector2((across ? eavesDeep : eavesWide) / shape.Half.X, (across ? eavesWide : eavesDeep) / shape.Half.Y);
            Outline = shape.Levels[0].Ring.Select(ring => ring.Select(On).ToArray()).ToArray();
        }

        public BuildingShape Shape { get; }

        /// <summary>The whole building's outline — its eaves — on this ground.</summary>
        public Vector2[][] Outline { get; }

        private Vector2 Quartered(Vector2 v) => _quarter switch { 1 => new Vector2(-v.Y, v.X), 2 => -v, 3 => new Vector2(v.Y, -v.X), _ => v };

        /// <summary>A point of the painting's plan on this ground.</summary>
        public Vector2 On(Vector2 plan) => _roofAt + Quartered(new Vector2((_mirrored ? -plan.X : plan.X) * _fit.X, plan.Y * _fit.Y));

        /// <summary>A thing's half sizes in the painting's plan, on this ground.</summary>
        public Vector2 Half(Vector2 plan) => Quartered(plan * _fit).Abs();

        /// <summary>A way in the painting's plan, on this ground.</summary>
        public Vector2 Way(Vector2 plan) => Quartered(new Vector2(_mirrored ? -plan.X : plan.X, plan.Y));

        /// <summary>The pen's hatching runs one way however the plan is mirrored: the hatch's own place for a plan's point.</summary>
        public Vector2 HatchOf(Vector2 plan) => new(_mirrored ? -plan.X : plan.X, plan.Y);

        /// <summary>How far from <paramref name="through"/> the roof reaches, the way <paramref name="way"/> — its farthest eave on that line — or null where the line misses it.</summary>
        public float? Reach(Vector2 through, Vector2 way)
        {
            float? far = null;
            var across = new Vector2(-way.Y, way.X);
            foreach (Vector2[] ring in Outline)
            {
                for (int i = 0; i < ring.Length; i++)
                {
                    Vector2 a = ring[i] - through, b = ring[(i + 1) % ring.Length] - through;
                    float sa = a.Dot(across), sb = b.Dot(across);
                    if ((sa < 0f) == (sb < 0f))
                    {
                        continue;
                    }

                    float t = a.Lerp(b, sa / (sa - sb)).Dot(way);
                    far = far is float f ? Mathf.Max(f, t) : t;
                }
            }

            return far;
        }

        /// <summary>The point <paramref name="t"/> (0 … 1) of the way along its ridges — the upper half of its hips, where its roof comes to a point.</summary>
        public Vector2 AlongTheRidge(float t)
        {
            (Vector2 From, Vector2 To, int Kind)[] beams = Shape.Levels[0].Beams;
            if (Outline.Length == 1)
            {
                return AlongRidges(t, Ridges(beams, _roofAt));
            }

            // Roofs that stand apart — a market's tents (A615) — each along its own.
            var each = new List<(Vector2 From, Vector2 To)>();
            foreach (Vector2[] ring in Outline)
            {
                Vector2 middle = ring.Aggregate(Vector2.Zero, (a, b) => a + b) / ring.Length;
                each.AddRange(Ridges(beams.Where(b => Geometry2D.IsPointInPolygon((On(b.From) + On(b.To)) / 2f, ring)).ToArray(), middle));
            }

            return AlongRidges(t, each.ToArray());
        }

        private (Vector2 From, Vector2 To)[] Ridges((Vector2 From, Vector2 To, int Kind)[] beams, Vector2 middle)
        {
            int kind = beams.Any(b => b.Kind == 0) ? 0 : 1;
            var ridges = beams.Where(b => b.Kind == kind).Select(b => (From: On(b.From), To: On(b.To)));

            // A hip runs down to the eaves' corner: nothing stands out there.
            return (kind == 1 ? ridges.Select(r => (middle.Lerp(r.From, 0.5f), middle.Lerp(r.To, 0.5f))) : ridges).ToArray();
        }

        private Vector2 AlongRidges(float t, (Vector2 From, Vector2 To)[] ridges)
        {

            float left = Mathf.Clamp(t, 0f, 1f) * ridges.Sum(r => r.From.DistanceTo(r.To));
            foreach ((Vector2 from, Vector2 to) in ridges)
            {
                float length = from.DistanceTo(to);
                if (left <= length)
                {
                    return length < 1e-4f ? from : from.Lerp(to, left / length);
                }

                left -= length;
            }

            return ridges.Length == 0 ? _roofAt : ridges[^1].To;
        }
    }

    /// <summary>
    /// A building's painted shape on its ground (<see cref="ShapeOf"/>), or null. A home's front is the plan's front whatever wall its door
    /// is on, so a door moved to the back turns no roof; a building with its yard before its door turns with its yard (`building-yards.md §3`).
    /// </summary>
    internal static PlacedShape? PlacedOn(RoofLook look, GridPos? ground, float hw, float hd, Vector2 doorOut, YardLayout layout)
    {
        if (ShapeOf(look, ground) is not BuildingShape shape)
        {
            return null;
        }

        if (look.Form != RoofForm.Roof)
        {
            return PlacedInTheOpen(look.Form, shape, LaidMirrored(ground!.Value), hw, hd, doorOut);
        }

        bool home = IsAHome(look.Yard);
        Vector2 roofAt = home ? Vector2.Zero : layout.RoofAt;
        int quarter = 0;
        bool mirrored = LaidMirrored(ground!.Value);
        Vector2 toYard = layout.YardAt - layout.RoofAt;
        if (YardBeforeTheDoor(look.Yard))
        {
            Vector2 way = DominantAxis(doorOut);
            quarter = way.X > 0.5f ? 1 : way.X < -0.5f ? 3 : way.Y > 0.5f ? 2 : 0;
            if (look.Yard == YardKind.Infirmary && ((quarter & 1) == 1) == (layout.RoofHw >= layout.RoofHd))
            {
                quarter--; // a ward lies along its ground whichever wall its door is on (InfirmaryLayout): six beds in two rows
            }
        }
        else if (!home)
        {
            // The plan's yard is on its +x: along the ground's long side, or a quarter turned where that runs the other way.
            bool alongX = Mathf.Abs(toYard.X) >= Mathf.Abs(toYard.Y);
            quarter = alongX ? 0 : 1;
            mirrored = (alongX ? toYard.X : toYard.Y) < 0f;
        }

        return new PlacedShape(shape, roofAt, (home ? hw : layout.RoofHw) + RoofEaves, (home ? hd : layout.RoofHd) + RoofEaves, quarter, mirrored);
    }

    // ------------------------------------------------------------------ the drawing

    /// <summary>A colour's share of the colour a painting was made in — 1 where they are the same, less as the building wears.</summary>
    internal static Color TintOf(Color colour, Color paintedIn)
    {
        Color want = Washed(colour), was = Washed(paintedIn);
        var tint = new Color(want.R / Mathf.Max(was.R, 0.01f), want.G / Mathf.Max(was.G, 0.01f), want.B / Mathf.Max(was.B, 0.01f));

        // Straw and shakes dulled with age keep half their warmth: the silver among them would turn blue, and blue is slate, the roof
        // that does not burn. A strong colour is dulled by a wash instead (<see cref="WearOver"/>): tinted, the boards beside turf would turn pink.
        float dulled = want.Luminance / Mathf.Max(was.Luminance, 0.01f);
        float kept = IsStrong(paintedIn) ? 1f : paintedIn.R > paintedIn.B ? 0.55f : 0f;
        return tint.Lerp(new Color(dulled, dulled, dulled), kept);
    }

    /// <summary>
    /// Whether a roof's colour is one no straw, shake or slate has by itself — a green, the tavern's crimson, the herbalist's violet, the
    /// brewery's deep gold. Those lie off the line from brown to blue-grey that wear and weather move along, so a tint cannot dull them.
    /// </summary>
    private static bool IsStrong(Color paintedIn) =>
        paintedIn.G > Mathf.Max(paintedIn.R, paintedIn.B) || paintedIn.G < Mathf.Min(paintedIn.R, paintedIn.B) - 0.03f || paintedIn.S > 0.8f; // a church's slate is a hair from grey

    /// <summary>
    /// What a worn roof of a strong colour (<see cref="IsStrong"/>) is washed over with: its worn colour, thicker the more of its own it has
    /// lost — none on a sound one. A tint can only darken a green or a crimson, and dull is how a player reads wear (D556).
    /// </summary>
    internal static Color WearOver(Color colour, Color paintedIn)
    {
        static float Strength(Color c) => Mathf.Max(c.R, Mathf.Max(c.G, c.B)) - Mathf.Min(c.R, Mathf.Min(c.G, c.B));
        return Washed(colour) with { A = IsStrong(paintedIn) ? 0.75f * Mathf.Clamp(1f - (Strength(colour) / Mathf.Max(Strength(paintedIn), 0.01f)), 0f, 1f) : 0f };
    }

    private static Color Lit(Color tint, float light) => new(tint.R * light, tint.G * light, tint.B * light);

    /// <summary>Triangles of a plan as pieces of its sheet: <paramref name="to"/> puts a point on screen, <paramref name="uv"/> finds it on the sheet (px).</summary>
    private static void ShapeTriangles(List<RoofPiece> pieces, string part, BuildingShape shape, Vector2[] triangles, Func<Vector2, Vector2> to, Func<Vector2, Vector2> uv, Color colour)
    {
        for (int i = 0; i + 2 < triangles.Length; i += 3)
        {
            var points = new Vector2[3];
            var uvs = new Vector2[3];
            for (int k = 0; k < 3; k++)
            {
                points[k] = to(triangles[i + k]);
                uvs[k] = uv(triangles[i + k]) / shape.SheetSize;
            }

            pieces.Add(new RoofPiece(RoofPieceKind.Textured, part, points, colour, Uvs: uvs, Sheet: shape.Sheet));
        }
    }

    /// <summary>A level's shadow to the lower right: the game's three nested washes in the roof's own shape, and the pen's hatching (<see cref="Shadow"/>).</summary>
    private static void ShapeShadow(List<RoofPiece> pieces, RoofFrame frame, PlacedShape placed, ShapeLevel level)
    {
        BuildingShape shape = placed.Shape;
        Vector2 off = frame.Local(new Vector2(0.13f, 0.17f) * level.Lift);
        Vector2 To(Vector2 p) => frame.At(placed.On(p) + off);
        foreach (Vector2[] wash in level.Shade)
        {
            ShapeTriangles(pieces, "shadow", shape, wash, To, _ => shape.White, RoofShadow);
        }

        ShapeTriangles(pieces, "shadow hatch", shape, level.Shade[1], To, p => shape.Hatch + (placed.HatchOf(p) * ShapePixels), new Color(1f, 1f, 1f, 0.42f));
    }

    /// <summary>
    /// ⭐⭐ A level of a roof as it was painted: the painting laid whole, for its inked eave, then each face over it lit by the way it looks,
    /// hatched where it is in shade. A ruin's is without the inked eave, and a broken pen line runs where it was (D556).
    /// </summary>
    private static void ShapeRoof(List<RoofPiece> pieces, RoofFrame frame, PlacedShape placed, ShapeLevel level, Color tint, Color wear, bool fallenIn, string part)
    {
        BuildingShape shape = placed.Shape;
        Vector2 To(Vector2 p) => frame.At(placed.On(p));
        Vector2 Painted(Vector2 p) => level.At + (p * ShapePixels);
        if (!fallenIn)
        {
            Vector2 a = level.Paint.Position, b = level.Paint.End;
            Vector2[] box = { a, new(b.X, a.Y), b, new(a.X, b.Y) };
            pieces.Add(new RoofPiece(RoofPieceKind.Textured, part + " eave", box.Select(To).ToArray(), tint, Uvs: box.Select(p => Painted(p) / shape.SheetSize).ToArray(), Sheet: shape.Sheet));
        }

        foreach (ShapeFace face in level.Faces)
        {
            float light = face.Out == Vector2.Zero ? 1f : FaceLight(frame.Turn(placed.Way(face.Out)));
            ShapeTriangles(pieces, part, shape, face.Triangles, To, Painted, Lit(tint, light));
            if (wear.A > 0.01f)
            {
                ShapeTriangles(pieces, part + " wear", shape, face.Triangles, To, _ => shape.White, Lit(wear, light) with { A = wear.A });
            }

            float dark = (1f - light) / RoofLitStrength;
            if (dark > 0.01f)
            {
                ShapeTriangles(pieces, part + " hatch", shape, face.Triangles, To, p => shape.Hatch + (placed.HatchOf(p) * ShapePixels), new Color(1f, 1f, 1f, Mathf.Min(0.42f, dark * 0.42f)));
            }
        }

        if (fallenIn)
        {
            foreach (Vector2[] ring in level.Outline)
            {
                pieces.Add(new RoofPiece(RoofPieceKind.Line, part + " eave", ring.Select(To).ToArray(), Ink, Width: 2f, Closed: true, Dashed: true, Sheet: shape.Sheet));
            }
        }
    }

    /// <summary>What stands on a painted roof by itself, drawn square to the building: a chimney, a vent. Its smoke rises from its middle (<see cref="FluesOf"/>).</summary>
    private static void ShapeStack(List<RoofPiece> pieces, RoofFrame frame, PlacedShape placed, Vector2 plan, Rect2 on, float size, bool shaded)
    {
        BuildingShape shape = placed.Shape;
        Vector2 at = placed.On(plan);
        if (shaded)
        {
            Vector2[] cast = frame.Box(at + frame.Local(new Vector2(0.1f, 0.12f)), size * 0.36f, size * 0.36f);
            Vector2 white = shape.White / shape.SheetSize;
            pieces.Add(new RoofPiece(RoofPieceKind.Textured, "chimney shadow", cast, RoofShadow with { A = 0.3f }, Uvs: new[] { white, white, white, white }, Sheet: shape.Sheet));
        }

        Vector2 a = on.Position / shape.SheetSize, b = on.End / shape.SheetSize;
        pieces.Add(new RoofPiece(RoofPieceKind.Textured, "chimney", frame.Box(at, size / 2f, size / 2f), Colors.White,
            Uvs: new[] { a, new Vector2(b.X, a.Y), b, new Vector2(a.X, b.Y) }, Sheet: shape.Sheet));
    }

    /// <summary>
    /// A finished building's roof in its painted version, after its yard: the shadow, the step at the wall the shape really has there, the
    /// roof, what stands on it. <paramref name="opened"/>: the roof taken off over what it draws (an infirmary's beds), and what stood on it with it, all but the chimney.
    /// </summary>
    private static void PaintedVersion(List<RoofPiece> pieces, RoofFrame frame, PlacedShape placed, Color colour, bool fallenIn, Action step, Action? opened = null)
    {
        BuildingShape shape = placed.Shape;
        Color tint = TintOf(colour, shape.Colour);
        for (int i = 0; i < (opened is null ? shape.Levels.Length : 1); i++)
        {
            ShapeShadow(pieces, frame, placed, shape.Levels[i]);
            if (i == 0)
            {
                step();
            }

            ShapeRoof(pieces, frame, placed, shape.Levels[i], tint, WearOver(colour, shape.Colour), fallenIn && i == 0, i == 0 ? "face" : "storey");
        }

        opened?.Invoke();
        foreach (Vector2 at in shape.Chimneys)
        {
            ShapeStack(pieces, frame, placed, at, shape.Stack, shape.StackSize, shaded: true);
        }

        foreach (Vector2 at in shape.Vents)
        {
            ShapeStack(pieces, frame, placed, at, shape.Vent, shape.VentSize, shaded: false);
        }
    }

    // ------------------------------------------------------------------ the building going up (A565, in its own shape)

    /// <summary>
    /// A site's frame in the shape that will stand there (<see cref="SiteFrameDrawing"/>'s five stages): footings and posts round its own
    /// walls, a plate along each, its ridges, hips and valleys and its rafters, then roofed from every eave up in its own painting.
    /// </summary>
    private static void ShapeFrameDrawing(List<RoofPiece> pieces, RoofFrame frame, PlacedShape placed, Color colour, float shown)
    {
        ShapeLevel roof = placed.Shape.Levels[0];
        Vector2[][] walls = roof.Walls.Select(ring => ring.Select(placed.On).ToArray()).ToArray();
        if (shown < PlatesBy)
        {
            foreach (Vector2[] ring in walls)
            {
                pieces.Add(new RoofPiece(RoofPieceKind.Line, "site string", ring.Select(frame.At).ToArray(), SiteString, Width: 1f, Closed: true));
            }
        }

        // A post mill's stone mound is there before its post (A615).
        if (placed.Shape.Sail.HasArea() && placed.Shape.Under is ShapeLevel mound && shown >= FootingsBy)
        {
            ShapePainting(pieces, frame, placed, mound, Colors.White, "site mound");
        }

        List<Vector2> footings = walls.SelectMany(FootingsRound).ToList();
        int stones = PiecesShown(footings.Count, shown, 0f, FootingsBy);
        for (int i = 0; i < stones; i++)
        {
            Square(pieces, frame, "site footing", i % 3 == 1 ? FramePart.StoneB : FramePart.Stone, footings[i], StoneHalf);
        }

        int posts = PiecesShown(footings.Count, shown, FootingsBy, PostsBy);
        for (int i = 0; i < posts; i++)
        {
            Square(pieces, frame, "site post", FramePart.Post, footings[i], PostHalf);
        }

        var sides = walls.SelectMany(ring => ring.Select((a, i) => (Before: ring[(i + ring.Length - 1) % ring.Length], A: a, B: ring[(i + 1) % ring.Length]))).ToList();
        int plates = PiecesShown(sides.Count, shown, PostsBy, PlatesBy);
        for (int i = 0; i < plates; i++)
        {
            (Vector2 before, Vector2 a, Vector2 b) = sides[i];
            Beam(pieces, frame, "site plate", a, b, BeamHalf, BeamHalf);
            Vector2 along = (b - a).Normalized(), back = (before - a).Normalized();
            float brace = Mathf.Min(0.28f, Mathf.Min(a.DistanceTo(b), a.DistanceTo(before)) * 0.5f);
            if (brace > 0.12f && Mathf.Abs(along.Dot(back)) < 0.3f)
            {
                Beam(pieces, frame, "site brace", a + (along * brace), a + (back * brace), RafterHalf, 0f);
            }
        }

        int raised = PiecesShown(roof.Beams.Length + roof.Rafters.Length, shown, PlatesBy, RaftersBy);
        for (int i = 0; i < raised; i++)
        {
            bool beam = i < roof.Beams.Length;
            (Vector2 from, Vector2 to) = beam ? (roof.Beams[i].From, roof.Beams[i].To) : roof.Rafters[i - roof.Beams.Length];
            Beam(pieces, frame, beam ? "site ridge" : "site rafter", placed.On(from), placed.On(to), beam ? BeamHalf : RafterHalf, 0f);
        }

        float roofed = shown <= RaftersBy ? 0f : Mathf.Clamp((shown - RaftersBy) / (1f - RaftersBy), 0f, 1f);
        if (roofed > 0f)
        {
            ShapeRoofed(pieces, frame, placed, colour, roofed);
        }
    }

    /// <summary>A shaped roof laid <paramref name="roofed"/> of the way up from every eave, in its own painting, its eave inked.</summary>
    private static void ShapeRoofed(List<RoofPiece> pieces, RoofFrame frame, PlacedShape placed, Color colour, float roofed)
    {
        Color tint = TintOf(colour, placed.Shape.Colour);
        foreach (ShapeLevel roof in placed.Shape.Levels.Where((level, i) => i == 0 || level.Stands))
        {
            foreach (ShapeFace face in roof.Faces)
            {
                float light = face.Out == Vector2.Zero ? 1f : FaceLight(frame.Turn(placed.Way(face.Out)));
                ShapeTriangles(pieces, "site roof", placed.Shape, RoofedUpTo(face, roofed), p => frame.At(placed.On(p)), p => roof.At + (p * ShapePixels), Lit(tint, light));
            }
        }

        foreach (Vector2[] ring in placed.Outline)
        {
            pieces.Add(new RoofPiece(RoofPieceKind.Line, "site eave", ring.Select(frame.At).ToArray(), Ink, Width: 2f, Closed: true));
        }
    }

    /// <summary>
    /// A house being raised into its next kind (D722): the new roof laid over the old from its eaves up, in its own version's painting, as
    /// far as the card says it is done — <b>false means "draw the band as before"</b>. Kept with the sites' frames, laid again as it climbs.
    /// </summary>
    private bool DrawTheNewRoofRising(Workplace site, BuildingKind kind, Door? door, Vector2 centre, float wide, float deep, ushort facing, float done)
    {
        RoofLook look = RoofOf(kind);
        if (!PaintsBuildings || ShapeOf(look, site.Tile) is null)
        {
            return false;
        }

        Vector2 at = RoofRounded(((centre - (Size / 2f)) / _pixelsPerTile) + _centreTile);
        var signature = new SiteFrameSignature(look, at, wide, deep, facing, DwellingRoofColourOf(kind), door, at, site.Id, 1000 + (int)Mathf.Round(done * 100f), site.Tile);
        if (!_siteFrames.TryGetValue(site.Id, out var held) || held.Signature != signature)
        {
            SiteFrameLayings++;
            var pieces = new List<RoofPiece>();
            float hw = wide / 2f, hd = deep / 2f;
            PlacedShape placed = PlacedOn(look, site.Tile, hw, hd, new Vector2(0f, -1f), LayoutOf(look.Yard, hw, hd, new Vector2(0f, -1f), new Vector2(0f, -hd), site.Id))!;
            ShapeRoofed(pieces, new RoofFrame(at, facing, 1f), placed, signature.Colour, Mathf.Clamp(done, 0f, 1f));
            held = (signature, RoofRuns(pieces, _pixelsPerTile), 0UL);
        }

        _siteFrames[site.Id] = held with { LastSeen = Engine.GetProcessFrames() };
        DrawSiteFrameRuns(held.Runs, 1f);
        return true;
    }

    /// <summary>Pure: a face's triangles cut at <paramref name="roofed"/> of the way from its eave to its ridge; a flat roof whole once half of the rest is on.</summary>
    internal static Vector2[] RoofedUpTo(ShapeFace face, float roofed)
    {
        if (roofed >= 1f || face.Triangles.Length == 0)
        {
            return face.Triangles;
        }

        if (face.Out == Vector2.Zero)
        {
            return roofed >= 0.5f ? face.Triangles : Array.Empty<Vector2>();
        }

        float eave = face.Triangles.Max(p => p.Dot(face.Out)), ridge = face.Triangles.Min(p => p.Dot(face.Out));
        float line = Mathf.Lerp(eave, ridge, roofed);
        var kept = new List<Vector2>();
        for (int i = 0; i + 2 < face.Triangles.Length; i += 3)
        {
            var cut = new List<Vector2>(4);
            for (int k = 0; k < 3; k++)
            {
                Vector2 a = face.Triangles[i + k], b = face.Triangles[i + ((k + 1) % 3)];
                float da = a.Dot(face.Out) - line, db = b.Dot(face.Out) - line;
                if (da >= 0f)
                {
                    cut.Add(a);
                }

                if ((da >= 0f) != (db >= 0f))
                {
                    cut.Add(a.Lerp(b, da / (da - db)));
                }
            }

            for (int k = 1; k + 1 < cut.Count; k++)
            {
                kept.AddRange(new[] { cut[0], cut[k], cut[k + 1] });
            }
        }

        return kept.ToArray();
    }

    // ------------------------------------------------------------------ the fire on it (A385, in its own shape)

    /// <summary>What a fire on a shaped building is drawn over: its burnt ground, soft at its edge, and its roof, in the view's tiles.</summary>
    internal sealed record FireShape(RoofSignature Of, PlacedShape Placed, ArrayMesh Burnt, ArrayMesh Roof, Vector2[] Ridge);

    /// <summary>The burning buildings' shapes, kept while they burn — there is a fire or two in a village's life, and nothing here without one.</summary>
    private readonly Dictionary<Vector2, FireShape> _fireShapes = new();

    /// <summary>How many times a burning building's shape was laid (the probe asks; never hashed).</summary>
    internal int FireShapeLayings { get; private set; }

    /// <summary>A burning building's shape, laid once and kept; null for a kind with one shape, which burns as its whole footprint.</summary>
    internal FireShape? FireShapeOf(RoofSignature signature)
    {
        RoofSignature of = signature with { Colour = default, FallenIn = false, Yard = default };
        if (_fireShapes.TryGetValue(of.At, out FireShape? held) && held.Of == of)
        {
            return held;
        }

        if (ShapeOf(of.Look, of.Ground) is null)
        {
            return null;
        }

        var frame = new RoofFrame(of.At, of.Facing, 1f);
        float hw = of.Wide / 2f, hd = of.Deep / 2f;
        (Vector2 way, Vector2 middle) = of.Door is Door d ? DoorInFrame(frame, of.Wide, of.Deep, of.Facing, d, of.DoorAt, 1f) : (new Vector2(0, 1), new Vector2(0, hd));
        PlacedShape placed = PlacedOn(of.Look, of.Ground, hw, hd, way, LayoutOf(of.Look.Yard, hw, hd, way, middle, of.Seed))!;
        FireShapeLayings++;
        ArrayMesh Mesh(float share, float soft)
        {
            // A fire's painting is laid over the footprint, its long side along the building's (`DrawFireQuad`); this is the part of it under the roof.
            Vector2 Uv(Vector2 p)
            {
                float x = (p.X / (of.Wide * share)) + 0.5f, y = (p.Y / (of.Deep * share)) + 0.5f;
                return of.Deep > of.Wide ? new Vector2(y, 1f - x) : new Vector2(x, y);
            }

            var points = new List<Vector2>();
            var colours = new List<Color>();
            var uvs = new List<Vector2>();
            void Corner(Vector2 p, float alpha)
            {
                points.Add(frame.At(p));
                colours.Add(new Color(1f, 1f, 1f, alpha));
                uvs.Add(Uv(p));
            }

            foreach (Vector2 p in placed.Shape.Levels[0].Ground)
            {
                Corner(placed.On(p), 1f);
            }

            if (soft > 0f)
            {
                foreach ((Vector2 a, Vector2 b, Vector2 outA, Vector2 outB) in SoftEdge(placed.Outline, soft, of.Seed))
                {
                    Corner(a, 1f);
                    Corner(b, 1f);
                    Corner(outB, 0f);
                    Corner(a, 1f);
                    Corner(outB, 0f);
                    Corner(outA, 0f);
                }
            }

            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Godot.Mesh.ArrayType.Max);
            arrays[(int)Godot.Mesh.ArrayType.Vertex] = points.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.Color] = colours.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.TexUV] = uvs.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }

        var ridge = Enumerable.Range(0, 33).Select(i => frame.At(placed.AlongTheRidge(i / 32f))).ToArray();
        return _fireShapes[of.At] = new FireShape(of, placed, Mesh(1f / 0.8f * 0.96f, 0.1f), Mesh(1.04f, 0f), ridge);
    }

    /// <summary>Pure: a ring's soft edge — each side in short lengths, carried out unevenly to nothing — as the burnt ground frays into the grass.</summary>
    internal static List<(Vector2 A, Vector2 B, Vector2 OutA, Vector2 OutB)> SoftEdge(Vector2[][] rings, float soft, int seed)
    {
        var edge = new List<(Vector2, Vector2, Vector2, Vector2)>();
        foreach (Vector2[] ring in rings)
        {
            float area = 0f;
            for (int i = 0; i < ring.Length; i++)
            {
                area += ring[i].Cross(ring[(i + 1) % ring.Length]);
            }

            // The points round it, no two farther apart than a tenth of a tile, each with its way out.
            var round = new List<(Vector2 At, Vector2 Out)>();
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Length], z = ring[(i + ring.Length - 1) % ring.Length];
                Vector2 outOf(Vector2 from, Vector2 to) => new Vector2((to - from).Y, -(to - from).X).Normalized() * Mathf.Sign(area);
                Vector2 here = outOf(a, b), corner = (outOf(z, a) + here).Normalized();
                int steps = Math.Max(1, Mathf.CeilToInt(a.DistanceTo(b) / 0.1f));
                for (int k = 0; k < steps; k++)
                {
                    round.Add((a.Lerp(b, k / (float)steps), k == 0 ? corner : here));
                }
            }

            for (int i = 0; i < round.Count; i++)
            {
                int j = (i + 1) % round.Count;
                Vector2 Far(int n) => round[n].At + (round[n].Out * soft * (0.4f + (0.8f * Hash01(seed, n, 661))));
                edge.Add((round[i].At, round[j].At, Far(i), Far(j)));
            }
        }

        return edge;
    }

    /// <summary>A fire's painting (or a plain wash, null) over a shaped building's ground or roof.</summary>
    private void DrawOverTheShape(Texture2D? painting, ArrayMesh mesh, Color modulate) =>
        RenderingServer.CanvasItemAddMesh(GetCanvasItem(), mesh.GetRid(), TileToScreen(), modulate, painting?.GetRid() ?? default);

    // ------------------------------------------------------------------ what stands against its walls

    /// <summary>
    /// Where a water butt stands against a shaped house: at the side it was given, under the eave, as near the back as that side has a wall
    /// — a wing's far side has none beside its court. <paramref name="across"/> points out of that side.
    /// </summary>
    internal static Vector2 ButtBeside(PlacedShape shape, Vector2 across, Vector2 back, float hw, float hd)
    {
        foreach (float share in new[] { 0.6f, 0.3f, 0f, -0.3f, -0.6f })
        {
            Vector2 through = back * hd * share;
            if (shape.Reach(through, across) is float reach && reach > hw * 0.8f)
            {
                return through + (across * (reach + 0.06f));
            }
        }

        return (across * (hw + 0.1f)) + (back * hd * 0.6f);
    }

    /// <summary>How far a yard's things step back from a version that reaches out into the yard — a lean-to, a porch — and never more than <paramref name="room"/>.</summary>
    private static Vector2 ClearOfTheRoof(PlacedShape? shape, YardLayout l, float room)
    {
        Vector2 way = (l.YardAt - l.RoofAt).Normalized();
        float eave = (Mathf.Abs(way.X) > 0.5f ? l.RoofHw : l.RoofHd) + RoofEaves;
        float over = shape is null ? 0f : shape.Outline.SelectMany(ring => ring).Max(p => (p - l.RoofAt).Dot(way)) - eave;
        return way * Mathf.Clamp(over, 0f, room);
    }

    /// <summary>
    /// Where the larder's four places stand against a shaped house's back wall: on the side, and running the way, where the wall is
    /// straightest behind them, the first choice as it always was.
    /// </summary>
    internal static Vector2[] LarderAgainst(PlacedShape shape, Vector2 back, float side, float hw, float hd)
    {
        var along = new Vector2(-back.Y, back.X);
        Vector2[]? best = null;
        float straightest = float.MaxValue;
        foreach ((float s, float run) in new[] { (side, 1f), (side, -1f), (-side, 1f), (-side, -1f) })
        {
            float[] at = Enumerable.Range(0, 4).Select(i => (s * hw * 0.55f) + (run * i * 0.15f)).ToArray();
            float[] reach = at.Select(a => shape.Reach(along * a, back) ?? -hd).ToArray();
            float wall = reach.Max(), bend = wall - reach.Min();
            if (bend < straightest - 0.02f)
            {
                straightest = bend;
                best = at.Select((a, i) => (along * a) + (back * (wall + 0.1f + ((i & 1) * 0.07f)))).ToArray();
            }
        }

        return best!;
    }
}
