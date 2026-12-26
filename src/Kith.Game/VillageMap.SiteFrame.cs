using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ A BUILDING GOING UP IS ITS FRAME (A565; Joe's Larkspur pick 7, <i>"All as recommended"</i>: option (a), the frame built from each
/// building's own footprint and roof shape, in five stages, from one painted set of timbers, posts and footing stones;
/// <c>larkspur-art.md §6</c>). With the watercolour on, a site whose ground is clear is drawn as it is raised: (1) the ground cleared
/// and strung, the footing stones laid round the walls; (2) a post on each; (3) the wall plates along the walls, braced at the
/// corners; (4) the roof's frame — its ridge, its hips, its rafters, as the building's own roof will run (a gable along the long side,
/// a hip otherwise, <see cref="RoofFaces"/>'s rule); (5) roofed from the eaves up in the building's own material and colour, until it
/// stands. Each stage fills piece by piece by <see cref="SiteShown"/>, so it rises with every load and every hour of work. Only a new
/// building's site (<see cref="RaisesANewBuilding"/>): a pull-down, a repair, a re-roofing or a rebuild keeps its box, the building it
/// works on standing under it, and so does a site whose ground still has trees or rubble on it (the orange box says it is being cleared). A yarded building's frame stands on its roof's own part of the ground, its
/// yard the cleared earth. The painting is one sheet (<c>textures/buildings/site_frame.png</c>): a timber stretched to every beam and
/// rafter, a post's end grain, two footing stones. Laid once per site and stage, never a frame. With the watercolour off, the box
/// filling from its bottom edge, as before.
/// </remarks>
public partial class VillageMap
{
    internal const string SiteFrameAt = "res://textures/buildings/site_frame.png";

    internal enum FramePart
    {
        Timber,
        Post,
        Stone,
        StoneB,
    }

    internal const float FrameSheetWide = 1024f, FrameSheetTall = 256f;

    /// <summary>Where each piece is on the sheet, in pixels: its box.</summary>
    internal static Rect2 FrameBox(FramePart part) => part switch
    {
        FramePart.Timber => new Rect2(0, 0, 1024, 96),
        FramePart.Post => new Rect2(0, 96, 128, 128),
        FramePart.Stone => new Rect2(128, 96, 128, 128),
        _ => new Rect2(256, 96, 128, 128),
    };

    /// <summary>The painted part of each box: the timber's hewn length (no ends, so it stretches), a square's box less its margin.</summary>
    internal static Rect2 FramePainted(FramePart part) => part == FramePart.Timber
        ? new Rect2(8, 11, 1008, 74)
        : FrameBox(part).Grow(-8f);

    /// <summary>The stages' ends, as shares of the site shown: footings, posts, wall plates, the roof's frame; the roof to the end.</summary>
    internal const float FootingsBy = 0.15f, PostsBy = 0.3f, PlatesBy = 0.42f, RaftersBy = 0.62f;

    /// <summary>Sizes in tiles: a beam's half width, a rafter's, a post's half side, a footing stone's, the most between footings.</summary>
    internal const float BeamHalf = 0.05f, RafterHalf = 0.034f, PostHalf = 0.065f, StoneHalf = 0.085f, FootingsApart = 0.6f, RaftersApart = 0.3f;

    private static readonly Color SiteEarth = new("#c9b48e");
    private static readonly Color SiteString = new(0.96f, 0.93f, 0.86f, 0.85f);

    /// <summary>A site's frame, kept per site until it moves, turns or shows another piece (CLAUDE.md: nothing rebuilt per frame).</summary>
    private readonly Dictionary<int, (SiteFrameSignature Signature, List<RoofRun> Runs, ulong LastSeen)> _siteFrames = new();

    private int _siteFrameGeneration = -1;

    /// <summary>How many times a site's frame was laid (the probe asks; never hashed).</summary>
    internal int SiteFrameLayings { get; private set; }

    /// <summary>Everything a site's frame depends on; <paramref name="Step"/> is the share shown, in hundredths.</summary>
    internal readonly record struct SiteFrameSignature(
        RoofLook Look, Vector2 At, float Wide, float Deep, ushort Facing, Color Colour, Door? Door, Vector2 DoorAt, int Seed, int Step, GridPos? Ground = null,
        Door? LaidBy = null);

    /// <summary>Pure: how many of <paramref name="count"/> pieces show by <paramref name="shown"/>, the stage running <paramref name="from"/> → <paramref name="to"/>.</summary>
    internal static int PiecesShown(int count, float shown, float from, float to) =>
        shown >= to ? count : shown <= from ? 0 : Math.Clamp((int)Mathf.Ceil(count * (shown - from) / (to - from)), 0, count);

    /// <summary>The forms a frame is raised for: a pitched roof over walls. A yard, a well, a cemetery, a stall or a stand of hives keep the box.</summary>
    internal static bool RaisedAsAFrame(RoofForm form) =>
        form is RoofForm.Roof or RoofForm.Mill or RoofForm.Market or RoofForm.Chapel or RoofForm.Church or RoofForm.Cloister;

    /// <summary>
    /// What a new building's site will stand as — its trade's own building, a store, or a house, a library or the hall by its kind —
    /// or null for any other kind (a fence, a field, a cemetery), which keeps the box.
    /// </summary>
    internal (RoofLook Look, Color Colour)? SiteRoofOf(SimWorld world, Workplace workplace) => StandsAs(world, workplace.Construction!.Kind);

    /// <summary><see cref="SiteRoofOf"/>, asked of the kind itself.</summary>
    internal (RoofLook Look, Color Colour)? StandsAs(SimWorld world, BuildingKind kind)
    {
        // ⚠️ The trade the BUILDING will employ, never the site's own (A622): a site's trade is the builders' until it stands, so asked for
        // its own no trade's building ever went up as its frame — 26 kinds kept the plain box, the infirmary, the church and the orchard too.
        if (world.BuildingsCatalog.EmployedBy(kind) is JobKind trade)
        {
            RoofLook look = kind switch
            {
                BuildingKind.Church => ChurchLook,
                BuildingKind.Orchard => OrchardLook,
                _ => WorkplaceLookOf(trade, kind == BuildingKind.Infirmary),
            };
            if (look.Form != RoofForm.ByItsStore)
            {
                return (look, kind == BuildingKind.Orchard ? OrchardRoof : ColourOf(trade));
            }
        }

        if (world.BuildingsCatalog.StoresAs(kind) is StoreKind store && StoreLookOf(store, kind) is RoofLook storeLook)
        {
            return (storeLook, ColourOf(store));
        }

        return kind is BuildingKind.Home or BuildingKind.Cottage or BuildingKind.Manor or BuildingKind.Library or BuildingKind.GreatLibrary or BuildingKind.TownHall
            ? (RoofOf(kind), DwellingRoofColourOf(kind))
            : null;
    }

    /// <summary>What a site goes up as, in its frame's stages — or null for one that keeps the box.</summary>
    internal (RoofLook Look, Color Colour)? FramedAs(SimWorld world, Workplace workplace) =>
        workplace.Construction is { } site && RaisesANewBuilding(site) && SiteRoofOf(world, workplace) is { } made && RaisedAsAFrame(made.Look.Form) ? made : null;

    /// <summary>
    /// A site that raises a new building: not a pull-down, a repair, a re-roofing, a hearth, a paving, a fence, a bridge or a rebuild of
    /// what stands (a burnt building, a house, a chapel into a church) — each of those has its building, or none, under the box.
    /// </summary>
    internal static bool RaisesANewBuilding(ConstructionSite site) =>
        !site.Demolishing && !site.Repairing && !site.AfterAFire && site.RoofsIn is null && !site.BuildsAHearth && site.PavesTiles is null
        && site.FencesBarnId == 0 && site.BridgeTo is null && !site.RebuildsBridge && !site.RebuildsHome && !site.RebuildsChapel;

    /// <summary>
    /// ⭐⭐ The pieces a site's frame is drawn with, in the view's tiles, in order — pure, so the map and the probe read the same
    /// list. <paramref name="shown"/> is <see cref="SiteShown"/>; <paramref name="colour"/> the finished roof's.
    /// </summary>
    internal static List<RoofPiece> SiteFrameDrawing(
        RoofLook look, Vector2 centre, float wide, float deep, ushort facing, Color colour, Door? door, Vector2 doorAt, int seed, float shown,
        GridPos? ground = null, Door? laidBy = null)
    {
        var pieces = new List<RoofPiece>();
        var frame = new RoofFrame(centre, facing, 1f);
        float hw = wide / 2f, hd = deep / 2f;

        // Where the walls stand: a yarded building's roof on its own part of the ground, its yard the cleared earth (A86).
        bool home = look.Yard is YardKind.Cabin or YardKind.Cottage or YardKind.Manor;
        bool yarded = look.Form == RoofForm.Roof && look.Yard != YardKind.None && !home;
        Vector2 at = Vector2.Zero;
        float rw = hw, rd = hd;
        (Vector2 Out, Vector2 Middle) doorIn = LaidDoorIn(frame, wide, deep, facing, door, doorAt, laidBy, 1f);
        YardLayout layout = LayoutOf(look.Yard, hw, hd, doorIn.Out, doorIn.Middle, seed);
        if (yarded)
        {
            (at, rw, rd) = (layout.RoofAt, layout.RoofHw, layout.RoofHd);
        }

        // (1) The ground cleared, the walls strung.
        pieces.Add(new RoofPiece(RoofPieceKind.Fill, "site earth", frame.Box(Vector2.Zero, hw, hd), SiteEarth with { A = 0.6f }));
        if (look.Yard == YardKind.Herbalist)
        {
            HerbGardenGoingUp(new YardKit(pieces, frame), layout, seed, shown);
        }

        // ⭐ A609: a kind painted in versions goes up in the shape it will stand in.
        if (PlacedOn(look, ground, hw, hd, doorIn.Out, layout) is PlacedShape shape)
        {
            ShapeFrameDrawing(pieces, frame, shape, look.Form is RoofForm.Chapel or RoofForm.Church ? ChapelRoofColour(look.Form == RoofForm.Church, colour) : colour, shown);
            return pieces;
        }

        if (shown < PlatesBy)
        {
            pieces.Add(new RoofPiece(RoofPieceKind.Line, "site string", frame.Box(at, rw, rd), SiteString, Width: 1f, Closed: true));
        }

        // The footings round the walls, from the corner nearest the light, a stone at each corner and none more than FootingsApart.
        List<Vector2> footings = FootingsRound(at, rw, rd);
        int stones = PiecesShown(footings.Count, shown, 0f, FootingsBy);
        for (int i = 0; i < stones; i++)
        {
            Square(pieces, frame, "site footing", i % 3 == 1 ? FramePart.StoneB : FramePart.Stone, footings[i], StoneHalf);
        }

        // (2) A post on each.
        int posts = PiecesShown(footings.Count, shown, FootingsBy, PostsBy);
        for (int i = 0; i < posts; i++)
        {
            Square(pieces, frame, "site post", FramePart.Post, footings[i], PostHalf);
        }

        // (3) The wall plates, side by side, each braced at its corners as it is laid.
        Vector2[] corners = { at + new Vector2(-rw, -rd), at + new Vector2(rw, -rd), at + new Vector2(rw, rd), at + new Vector2(-rw, rd) };
        int plates = PiecesShown(4, shown, PostsBy, PlatesBy);
        for (int i = 0; i < plates; i++)
        {
            Vector2 a = corners[i], b = corners[(i + 1) % 4];
            Beam(pieces, frame, "site plate", a, b, BeamHalf, BeamHalf);
            Vector2 along = (b - a).Normalized(), back = (corners[(i + 3) % 4] - a).Normalized();
            float brace = Mathf.Min(0.28f, Mathf.Min(rw, rd) * 0.5f);
            Beam(pieces, frame, "site brace", a + (along * brace), a + (back * brace), RafterHalf, 0f);
        }

        // (4) The roof's frame, as its roof will run: the ridge and the hips first, then the rafters from the middle out.
        float ew = rw + RoofEaves, ed = rd + RoofEaves;
        List<(Vector2 From, Vector2 To, float Half)> timbers = RoofTimbers(at, ew, ed);
        int raised = PiecesShown(timbers.Count, shown, PlatesBy, RaftersBy);
        for (int i = 0; i < raised; i++)
        {
            Beam(pieces, frame, timbers[i].Half >= BeamHalf ? "site ridge" : "site rafter", timbers[i].From, timbers[i].To, timbers[i].Half, 0f);
        }

        // (5) Roofed from the eaves up, in its own material and colour.
        float roofed = shown <= RaftersBy ? 0f : Mathf.Clamp((shown - RaftersBy) / (1f - RaftersBy), 0f, 1f);
        if (roofed > 0f)
        {
            RoofBand(pieces, frame, at, ew, ed, Washed(colour), look.Material, (seed & 1) == 1, roofed);
            pieces.Add(new RoofPiece(RoofPieceKind.Line, "site eave", frame.Box(at, ew, ed), Ink, Width: 2f, Closed: true));
        }

        return pieces;
    }

    /// <summary>Pure: the footings round a rectangle — its corners and as many between as keep them within <see cref="FootingsApart"/>, clockwise from the upper left.</summary>
    internal static List<Vector2> FootingsRound(Vector2 at, float hw, float hd)
    {
        return FootingsRound(new[] { at + new Vector2(-hw, -hd), at + new Vector2(hw, -hd), at + new Vector2(hw, hd), at + new Vector2(-hw, hd) });
    }

    /// <summary>Pure: the footings round any walls' ring, as round a rectangle's.</summary>
    internal static List<Vector2> FootingsRound(Vector2[] corners)
    {
        var footings = new List<Vector2>();
        for (int side = 0; side < corners.Length; side++)
        {
            Vector2 a = corners[side], b = corners[(side + 1) % corners.Length];
            int gaps = Math.Max(1, (int)Mathf.Ceil(a.DistanceTo(b) / FootingsApart));
            for (int k = 0; k < gaps; k++)
            {
                footings.Add(a.Lerp(b, k / (float)gaps));
            }
        }

        return footings;
    }

    /// <summary>
    /// Pure: a roof's timbers over its eaves' rectangle, in the order they go up — the ridge (and a hip's four hips), then the
    /// rafters from the middle out, a hip's jack rafters on its ends among them. Its shape is <see cref="RoofFaces"/>'s rule.
    /// </summary>
    internal static List<(Vector2 From, Vector2 To, float Half)> RoofTimbers(Vector2 at, float hw, float hd)
    {
        bool alongX = hw >= hd;
        float longHalf = alongX ? hw : hd, shortHalf = alongX ? hd : hw;
        bool gable = longHalf >= RoofGableRatio * shortHalf;
        float r = gable ? longHalf : longHalf - shortHalf;
        Vector2 L(float x, float y) => alongX ? at + new Vector2(x, y) : at + new Vector2(y, x);

        var timbers = new List<(Vector2 From, Vector2 To, float Half)>();
        if (r > 0.001f)
        {
            timbers.Add((L(-r, 0f), L(r, 0f), BeamHalf));
        }

        if (!gable)
        {
            foreach ((float sx, float sy) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
            {
                timbers.Add((L(sx * longHalf, sy * shortHalf), L(sx * r, 0f), BeamHalf));
            }
        }

        // The common rafters, eave to eave across the ridge, from the middle out; on a hip's ends, the jacks from the eave to the hip.
        var rafters = new List<(float Order, Vector2 From, Vector2 To)>();
        int across = Math.Max(1, (int)Mathf.Ceil(2f * longHalf / RaftersApart));
        for (int k = 1; k < across; k++)
        {
            float x = -longHalf + (2f * longHalf * k / across);
            if (Mathf.Abs(x) <= r + 0.001f)
            {
                rafters.Add((Mathf.Abs(x), L(x, -shortHalf), L(x, shortHalf)));
            }
            else
            {
                float toHip = shortHalf * (longHalf - Mathf.Abs(x)) / Mathf.Max(longHalf - r, 0.001f);
                rafters.Add((Mathf.Abs(x), L(x, -shortHalf), L(x, -toHip)));
                rafters.Add((Mathf.Abs(x), L(x, shortHalf), L(x, toHip)));
            }
        }

        if (!gable)
        {
            int jacks = Math.Max(1, (int)Mathf.Ceil(2f * shortHalf / RaftersApart));
            for (int k = 1; k < jacks; k++)
            {
                float y = -shortHalf + (2f * shortHalf * k / jacks);
                float toHip = r + ((longHalf - r) * Mathf.Abs(y) / shortHalf);
                rafters.Add((longHalf, L(longHalf, y), L(toHip, y)));
                rafters.Add((longHalf, L(-longHalf, y), L(-toHip, y)));
            }
        }

        foreach ((float _, Vector2 from, Vector2 to) in rafters.OrderBy(t => t.Order))
        {
            if (from.DistanceTo(to) > 0.02f)
            {
                timbers.Add((from, to, RafterHalf));
            }
        }

        return timbers;
    }

    /// <summary>
    /// The roof's faces over the eaves' rectangle as <see cref="RoofFaces"/> lays them — a gable along the long side, or a hip — each cut
    /// at <paramref name="roofed"/> of the way from its eave to its ridge: the courses laid from the eaves up. Lit as the finished roof is.
    /// </summary>
    private static void RoofBand(List<RoofPiece> pieces, RoofFrame frame, Vector2 at, float hw, float hd, Color colour, RoofMaterial material, bool mirrored, float roofed)
    {
        bool alongX = hw >= hd;
        float longHalf = alongX ? hw : hd, shortHalf = alongX ? hd : hw;
        bool gable = longHalf >= RoofGableRatio * shortHalf;
        float r = gable ? longHalf : longHalf - shortHalf;
        Vector2 L(float x, float y) => alongX ? at + new Vector2(x, y) : at + new Vector2(y, x);
        Vector2 Out(Vector2 v) => alongX ? v : new Vector2(v.Y, v.X);
        float flip = mirrored ? -1f : 1f;

        void Face(Vector2[] c, Vector2[] e, Vector2 outward)
        {
            // The eave is corners 0 → 1; the ridge 2 (→ 3). Cut each side the same share of the way up.
            Vector2 ridgeA = c.Length == 4 ? c[3] : c[2], ridgeAlongA = e.Length == 4 ? e[3] : e[2];
            Vector2[] points = { c[0], c[1], c[1].Lerp(c[2], roofed), c[0].Lerp(ridgeA, roofed) };
            Vector2[] along = { e[0], e[1], e[1].Lerp(e[2], roofed), e[0].Lerp(ridgeAlongA, roofed) };
            var screen = new Vector2[4];
            var uvs = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                screen[i] = frame.At(points[i]);
                uvs[i] = new Vector2(((along[i].X * flip) + 1.5f) / 3f, along[i].Y);
            }

            float light = FaceLight(frame.Turn(Out(outward)));
            var lit = new Color(colour.R * light / RoofTextureMean, colour.G * light / RoofTextureMean, colour.B * light / RoofTextureMean, colour.A);
            pieces.Add(new RoofPiece(RoofPieceKind.Textured, "site roof", screen, lit, material, uvs));
        }

        Vector2[] longFace = { new(-longHalf, 0), new(longHalf, 0), new(r, shortHalf), new(-r, shortHalf) };
        Face(new[] { L(-longHalf, -shortHalf), L(longHalf, -shortHalf), L(r, 0), L(-r, 0) }, longFace, new Vector2(0, -1));
        Face(new[] { L(longHalf, shortHalf), L(-longHalf, shortHalf), L(-r, 0), L(r, 0) }, longFace, new Vector2(0, 1));
        if (!gable)
        {
            Vector2[] endFace = { new(-shortHalf, 0), new(shortHalf, 0), new(0, shortHalf) };
            Face(new[] { L(longHalf, -shortHalf), L(longHalf, shortHalf), L(r, 0) }, endFace, new Vector2(1, 0));
            Face(new[] { L(-longHalf, shortHalf), L(-longHalf, -shortHalf), L(-r, 0) }, endFace, new Vector2(-1, 0));
        }
    }

    /// <summary>A beam from <paramref name="a"/> to <paramref name="b"/> (local tiles), <paramref name="half"/> wide each side, run on past each end by <paramref name="over"/>: the timber stretched along it.</summary>
    private static void Beam(List<RoofPiece> pieces, RoofFrame frame, string part, Vector2 a, Vector2 b, float half, float over)
    {
        Vector2 along = (b - a).Normalized(), n = new Vector2(-along.Y, along.X) * half;
        a -= along * over;
        b += along * over;
        Rect2 uv = FramePainted(FramePart.Timber);
        float u0 = uv.Position.X / FrameSheetWide, u1 = uv.End.X / FrameSheetWide, v0 = uv.Position.Y / FrameSheetTall, v1 = uv.End.Y / FrameSheetTall;
        pieces.Add(new RoofPiece(RoofPieceKind.Textured, part, new[] { frame.At(a - n), frame.At(b - n), frame.At(b + n), frame.At(a + n) }, Colors.White, RoofMaterial.SiteFrame,
            new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) }));
    }

    /// <summary>A square piece of the sheet — a post's end, a footing stone — <paramref name="half"/> each way about <paramref name="at"/>.</summary>
    private static void Square(List<RoofPiece> pieces, RoofFrame frame, string part, FramePart what, Vector2 at, float half)
    {
        Rect2 uv = FramePainted(what);
        float u0 = uv.Position.X / FrameSheetWide, u1 = uv.End.X / FrameSheetWide, v0 = uv.Position.Y / FrameSheetTall, v1 = uv.End.Y / FrameSheetTall;
        pieces.Add(new RoofPiece(RoofPieceKind.Textured, part, frame.Box(at, half, half), Colors.White, RoofMaterial.SiteFrame,
            new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) }));
    }

    /// <summary>
    /// The site's frame drawn, if the watercolour is on and the site is one raised as a frame on cleared ground — <b>false means
    /// "draw the box as before"</b>, and the caller does.
    /// </summary>
    internal bool DrawTheSiteFrame(SimWorld world, Workplace workplace, ConstructionSite site, float wide, float deep, ushort facing, bool clearing, float alpha)
    {
        if (!PaintsBuildings || clearing || FramedAs(world, workplace) is not (RoofLook look, Color colour))
        {
            return false;
        }

        if (world.BuildingGeneration != _siteFrameGeneration)
        {
            _siteFrameGeneration = world.BuildingGeneration;
            ulong now = Engine.GetProcessFrames();
            foreach (int gone in _siteFrames.Where(e => e.Value.LastSeen + 2 < now).Select(e => e.Key).ToList())
            {
                _siteFrames.Remove(gone);
            }
        }

        Door? door = world.DoorOf(workplace);
        Vector2 at = RoofRounded(InViewTiles(workplace.Position));
        Vector2 doorAt = door is Door d ? RoofRounded(new Vector2(d.Tile.X, d.Tile.Y)) : at;
        int step = (int)Mathf.Round(Mathf.Clamp(SiteShown(site), 0f, 1f) * 100f);
        Door? laidBy = LaidBy(look.Yard, door, workplace.DoorAsRaised); // it goes up as it was marked out (D1392)
        var signature = new SiteFrameSignature(look, at, wide, deep, facing, colour, door, doorAt, workplace.Id, step, workplace.Tile, laidBy);
        if (!_siteFrames.TryGetValue(workplace.Id, out var held) || held.Signature != signature)
        {
            SiteFrameLayings++;
            held = (signature, RoofRuns(SiteFrameDrawing(look, at, wide, deep, facing, colour, door, doorAt, workplace.Id, step / 100f, workplace.Tile, laidBy), _pixelsPerTile), 0UL);
        }

        _siteFrames[workplace.Id] = held with { LastSeen = Engine.GetProcessFrames() };
        DrawSiteFrameRuns(held.Runs, alpha);
        return true;
    }

    private void DrawSiteFrameRuns(List<RoofRun> runs, float alpha)
    {
        Transform2D toScreen = TileToScreen();
        Rid canvas = GetCanvasItem();
        for (int i = 0; i < runs.Count; i++)
        {
            RoofRun run = runs[i];
            if (run.Lines is { } lines && run.LinePpt != _pixelsPerTile)
            {
                run = runs[i] = RelaidForTheZoom(run, lines, _pixelsPerTile);
            }

            if (run.Mesh.GetSurfaceCount() == 0)
            {
                continue;
            }

            if (run.Material is RoofMaterial material)
            {
                float lift = 1f / RoofTextureMean;
                RenderingServer.CanvasItemAddMesh(canvas, run.Mesh.GetRid(), toScreen, new Color(lift, lift, lift, alpha),
                    (run.Sheet is string sheet ? ShapeSheetOf(sheet) : RoofTextureOf(material))?.GetRid() ?? default);
            }
            else
            {
                RenderingServer.CanvasItemAddMesh(canvas, run.Mesh.GetRid(), toScreen, new Color(1f, 1f, 1f, alpha));
            }
        }
    }
    /// <summary>
    /// The probe's look at the site's frame (A565): the sheet painted and mipmapped, its boxes apart; footings at every corner and
    /// never further apart than they may be; each stage at its share — nothing at the start, every footing and no post at the
    /// footings' end, a post on each and no plate at the posts', four plates and their braces and no rafter at the plates', every
    /// timber and no roof at the rafters', the roof half up its slope halfway through the roofing and at its ridge at the end; more
    /// shown never less; a hip's four hips; the forms that raise a frame.
    /// </summary>
    internal string TheSiteFrameHolds()
    {
        var faults = new List<string>();
        Texture2D? sheet = RoofTextureOf(RoofMaterial.SiteFrame)?.DiffuseTexture;
        if (sheet is null || sheet.ResourcePath != SiteFrameAt || sheet.GetWidth() != 1024 || sheet.GetHeight() != 256 || sheet.GetImage() is not Image { } image || !image.HasMipmaps())
        {
            faults.Add($"the sheet is {(sheet is null ? "missing" : $"{sheet.ResourcePath}, {sheet.GetWidth()} × {sheet.GetHeight()}, mipmaps {sheet.GetImage()?.HasMipmaps()}")}, want {SiteFrameAt}, 1024 × 256, mipmapped");
        }

        FramePart[] parts = Enum.GetValues<FramePart>();
        var whole = new Rect2(0, 0, FrameSheetWide, FrameSheetTall);
        foreach (FramePart a in parts)
        {
            if (!whole.Encloses(FrameBox(a)) || !FrameBox(a).Encloses(FramePainted(a)))
            {
                faults.Add($"the {a}'s box runs off the sheet or its painting off its box");
            }

            foreach (FramePart b in parts.Where(b => b > a))
            {
                if (FrameBox(a).Intersects(FrameBox(b)))
                {
                    faults.Add($"the {a}'s box and the {b}'s overlap");
                }
            }
        }

        List<Vector2> footings = FootingsRound(Vector2.Zero, 1.2f, 0.5f);
        float widest = 0f;
        for (int i = 0; i < footings.Count; i++)
        {
            widest = Mathf.Max(widest, footings[i].DistanceTo(footings[(i + 1) % footings.Count]));
        }

        foreach (Vector2 corner in new[] { new Vector2(-1.2f, -0.5f), new Vector2(1.2f, -0.5f), new Vector2(1.2f, 0.5f), new Vector2(-1.2f, 0.5f) })
        {
            if (!footings.Any(f => f.DistanceTo(corner) < 1e-4f))
            {
                faults.Add($"no footing at the corner {corner}");
            }
        }

        if (widest > FootingsApart + 1e-4f)
        {
            faults.Add($"footings {widest} apart (want at most {FootingsApart})");
        }

        var centre = new Vector2(10f, 10f);
        RoofLook cabin = RoofOf(BuildingKind.Home);
        const float wide = 2.4f, deep = 1.2f; // a gable: 1.24 by 0.64 at the eaves
        List<RoofPiece> At(float shown) => SiteFrameDrawing(cabin, centre, wide, deep, 0, HomeColour, null, centre, 4, shown);
        int Count(List<RoofPiece> drawn, string part) => drawn.Count(p => p.Part == part);
        int n = FootingsRound(Vector2.Zero, wide / 2f, deep / 2f).Count;
        int timbers = RoofTimbers(Vector2.Zero, (wide / 2f) + RoofEaves, (deep / 2f) + RoofEaves).Count;
        (float Shown, int Footings, int Posts, int Plates, int Braces, int Timbers, int Roof)[] want =
        {
            (0f, 0, 0, 0, 0, 0, 0),
            (FootingsBy, n, 0, 0, 0, 0, 0),
            (PostsBy, n, n, 0, 0, 0, 0),
            (PlatesBy, n, n, 4, 4, 0, 0),
            (RaftersBy, n, n, 4, 4, timbers, 0),
            (1f, n, n, 4, 4, timbers, 2),
        };
        foreach ((float shown, int f, int po, int pl, int br, int ti, int ro) in want)
        {
            List<RoofPiece> drawn = At(shown);
            var got = (Count(drawn, "site footing"), Count(drawn, "site post"), Count(drawn, "site plate"), Count(drawn, "site brace"),
                Count(drawn, "site ridge") + Count(drawn, "site rafter"), Count(drawn, "site roof"));
            if (got != (f, po, pl, br, ti, ro))
            {
                faults.Add($"at {shown:F2}: {got} footings, posts, plates, braces, timbers, roof faces (want {(f, po, pl, br, ti, ro)})");
            }
        }

        // The roof half up its slope halfway through the roofing, at its ridge at the end: the upper face's cut edge in y.
        foreach ((float roofed, float wantY) in new[] { (0.5f, centre.Y - (((deep / 2f) + RoofEaves) / 2f)), (1f, centre.Y) })
        {
            RoofPiece? upper = At(RaftersBy + (roofed * (1f - RaftersBy))).FirstOrDefault(p => p.Part == "site roof");
            if (upper is null || Mathf.Abs(upper.Points[2].Y - wantY) > 1e-3f || Mathf.Abs(upper.Points[3].Y - wantY) > 1e-3f || upper.Material != cabin.Material)
            {
                faults.Add($"roofed {roofed}: the upper face cut at {upper?.Points[2].Y}, {upper?.Points[3].Y} in {upper?.Material} (want {wantY} in {cabin.Material})");
            }
        }

        int last = -1;
        for (int i = 0; i <= 20; i++)
        {
            int count = At(i / 20f).Count(p => p.Kind == RoofPieceKind.Textured);
            if (count < last)
            {
                faults.Add($"{count} painted pieces at {i / 20f:F2}, fewer than {last} before");
            }

            last = count;
        }

        List<(Vector2 From, Vector2 To, float Half)> hip = RoofTimbers(Vector2.Zero, 0.84f, 0.84f);
        if (hip.Take(4).Count(t => t.Half == BeamHalf && t.To.Length() < 1e-3f) != 4 || hip.Any(t => Mathf.Abs(t.From.X) > 0.8401f || Mathf.Abs(t.From.Y) > 0.8401f))
        {
            faults.Add($"a square roof's timbers start {string.Join(", ", hip.Take(4).Select(t => $"{t.From}→{t.To}"))} (want its four hips to the middle first, every timber inside its eaves)");
        }

        if (!RaisedAsAFrame(RoofForm.Roof) || !RaisedAsAFrame(RoofForm.Chapel) || RaisedAsAFrame(RoofForm.Cemetery) || RaisedAsAFrame(RoofForm.Yard) || RaisedAsAFrame(RoofForm.Well))
        {
            faults.Add("the wrong forms raise a frame (want a roof, a chapel; not a cemetery, a yard or a well)");
        }

        ConstructionSite Site(bool down = false, bool mend = false, bool fire = false, bool house = false) =>
            new(new BuildingRecipe(10)) { Kind = BuildingKind.Home, Name = "a site", Demolishing = down, Repairing = mend, AfterAFire = fire, RebuildsHome = house };
        if (!RaisesANewBuilding(Site()) || RaisesANewBuilding(Site(down: true)) || RaisesANewBuilding(Site(mend: true)) || RaisesANewBuilding(Site(fire: true)) || RaisesANewBuilding(Site(house: true)))
        {
            faults.Add("the wrong sites raise a frame (want a new building's; not a pull-down, a repair, a rebuild after a fire or a house's rebuild)");
        }

        // The herbalist's garden laid out with its hut (A622): each piece at its share, every bed where the finished garden has it.
        RoofLook hut = RoofOf(JobKind.Herbalist);
        List<RoofPiece> Garden(float shown) => SiteFrameDrawing(hut, centre, 2f, 2f, 0, ColourOf(JobKind.Herbalist), null, centre, 4, shown);
        int all = HerbSlots - 1;
        // How much of a part is laid, in whole beds or paths of it: the width each piece shows of its painting, over the whole's.
        static float Laid(List<RoofPiece> pieces, string part, WorkshopThing whole) =>
            pieces.Where(p => p.Part == part && p.Kind == RoofPieceKind.Textured).Sum(p => (p.Uvs![1].X - p.Uvs[0].X) * 1024f / WorkshopThingBox(whole).Size.X);
        float seedlings = Laid(Garden(1f), "seedlings", WorkshopThing.SeededBed);
        int panels = Count(Garden(1f), "wattle");
        foreach ((float shown, bool cord, int beds, bool path, bool wattle, int plants, bool rack) in new[]
                 {
                     (0f, true, 0, false, false, 0, false), (FootingsBy, true, 0, true, false, 0, false), (PlatesBy, false, all, true, true, 0, false),
                     (0.8f, false, all, true, true, -1, false), (1f, false, all, true, true, all, true),
                 })
        {
            List<RoofPiece> drawn = Garden(shown);
            float planted = Laid(drawn, "seedlings", WorkshopThing.SeededBed);
            var got = (Count(drawn, "garden cord") > 0, drawn.Count(p => p.Part == "herb bed" && p.Kind == RoofPieceKind.Textured), Count(drawn, "garden path") > 0, Count(drawn, "wattle") > 0, Count(drawn, "drying rack") > 0);
            if (got != (cord, beds, path, wattle, rack) || (plants < 0 ? planted <= 0f || planted >= seedlings : Mathf.Abs(planted - plants) > 1e-3f))
            {
                faults.Add($"the herbalist's garden at {shown:F2}: cord, beds, path, wattle, rack {got}, {planted:F2} beds of seedlings of {seedlings:F2} (want {(cord, beds, path, wattle, rack)}, {(plants < 0 ? "some" : plants)})");
            }
        }

        List<RoofPiece> finished = RoofDrawing(hut, centre, 2f, 2f, 0, ColourOf(JobKind.Herbalist), 1f, null, centre, 4, false, default);
        foreach (string part in new[] { "herb bed", "drying rack", "garden path", "wattle" })
        {
            List<RoofPiece> was = Garden(1f).Where(p => p.Part == part).ToList(), stands = finished.Where(p => p.Part == part || p.Part == part + " hung").ToList();
            if (was.Count != stands.Count || was.Count == 0 || was.Zip(stands).Any(z => (z.First.Points[0] + z.First.Points[2]).DistanceTo(z.Second.Points[0] + z.Second.Points[2]) > 1e-3f))
            {
                faults.Add($"the garden's {part} moves the day the hut stands ({was.Count} laid out, {stands.Count} standing)");
            }
        }

        // Laid from the gate, a stone and a panel at a time: never less for more shown, and a half-laid path at the gate's end of the whole one.
        float stonesWere = 0f;
        int panelsWere = 0;
        for (int i = 0; i <= 20; i++)
        {
            List<RoofPiece> drawn = Garden(i / 20f);
            float stones = Laid(drawn, "garden path", WorkshopThing.SteppingStones);
            int up = Count(drawn, "wattle");
            RoofPiece laidWhole = finished.First(p => p.Part == "garden path");
            if (stones < stonesWere || up < panelsWere || (stones > 0f && drawn.First(p => p.Part == "garden path").Points[0].DistanceTo(laidWhole.Points[0]) > 1e-3f))
            {
                faults.Add($"the herbalist's garden at {i / 20f:F2}: {stones:F2} of its path after {stonesWere:F2}, {up} panels after {panelsWere}, or its path not laid from the gate");
            }

            (stonesWere, panelsWere) = (stones, up);
        }

        if (seedlings < all || panels < 6 || At(0.8f).Any(p => p.Part is "herb bed" or "garden path"))
        {
            faults.Add($"{seedlings:F2} beds of seedlings and {panels} panels in the herbalist's garden, or a cabin has one");
        }

        return faults.Count == 0
            ? $"[widths] site frame: ✅ the sheet painted, 1024 × 256, mipmapped, its boxes apart; footings at the corners, at most {FootingsApart} apart; each stage at its share ({n} footings, {n} posts, 4 plates and braces, {timbers} timbers, 2 faces); the roof half up its slope halfway, at its ridge at the end; never fewer pieces for more shown; a hip's four hips first; a roof and a chapel raised as frames, a cemetery, a yard and a well not; a new building's site framed, a pull-down, a repair and a rebuild not; the herbalist's garden corded, its {all} beds dug, fenced with {panels} panels and planted as the hut goes up, each bed where it will stand"
            : "[widths] site frame: ⛔ " + string.Join("; ", faults);
    }
}
