using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>A thing painted on the home sheet (A620, A621; <c>awaiting-paint.md §2</c>).</summary>
internal enum HomeThing
{
    Handcart,
    Privy,
    Woodshed,
    Bench,
    Step,
    WaterButt,
    Sundial,
    LinePost,
    Line,
}

/// <remarks>
/// ⭐⭐ WHAT STANDS ROUND EVERY HOUSE, AND THE GROUND OF A WORK YARD, PAINTED (A620, A621; Joe's <i>"Yes, A for all"</i> and
/// <i>"Yes, all A"</i> to the mocks of A619; <c>awaiting-paint.md §2, §3</c>): the cart in its blue boards wherever one stands — parked
/// at a door, piled in a store, new in the carpenter's yard; the privy, a manor's woodshed, the bench, the sundial, the water butt, the
/// washing line and its posts; the stone step at every building's door; the worn earth of every work yard, fading into the grass. Each
/// laid as textured quads in its building's frame with the rest of it, once, never a frame. They are drawn only with the watercolour
/// on, so there is no drawn twin to fall back to.
/// </remarks>
public partial class VillageMap
{
    internal const string HomeThingsAt = "res://textures/buildings/home_things.png";

    internal const string YardGroundAt = "res://textures/buildings/yard_ground.png";

    /// <summary>The home things' sheet, its side in pixels, and each thing's box on it.</summary>
    internal const float HomeSheet = 1024f;

    internal static Rect2 HomeThingBox(HomeThing thing) => thing switch
    {
        HomeThing.Handcart => new Rect2(0, 0, 512, 288),
        HomeThing.Privy => new Rect2(0, 288, 256, 256),
        HomeThing.Woodshed => new Rect2(768, 288, 256, 256),
        HomeThing.Bench => new Rect2(24, 552, 464, 112),
        HomeThing.Step => new Rect2(512, 544, 512, 208),
        HomeThing.WaterButt => new Rect2(0, 688, 256, 256),
        HomeThing.Sundial => new Rect2(448, 352, 128, 128), // by itself: between the butt and the step their edges showed beside it (A651)
        HomeThing.LinePost => new Rect2(512, 768, 128, 128),
        _ => new Rect2(640, 818, 384, 28),
    };

    /// <summary>How far past a yard's own edge its ground's painting is laid: the fade into the grass is painted outside the earth.</summary>
    internal const float YardGroundSpread = 1.15f;

    /// <summary>The painting's share, from each end, that is a yard's end; what lies between is its middle.</summary>
    internal const float YardGroundEnd = 0.25f;

    /// <summary>A painting (<paramref name="uv"/> in shares of its sheet) as one quad about <paramref name="at"/>, <paramref name="flip"/> turning it over left for right.</summary>
    private static void PaintedQuad(YardKit k, string part, RoofMaterial material, Rect2 uv, Vector2 at, float halfLong, float halfShort, float turn, Color tint, bool flip = false)
    {
        Vector2[] corners = { Tn(at, -halfLong, -halfShort, turn), Tn(at, halfLong, -halfShort, turn), Tn(at, halfLong, halfShort, turn), Tn(at, -halfLong, halfShort, turn) };
        (float u0, float u1) = flip ? (uv.End.X, uv.Position.X) : (uv.Position.X, uv.End.X);
        Vector2[] uvs = { new(u0, uv.Position.Y), new(u1, uv.Position.Y), new(u1, uv.End.Y), new(u0, uv.End.Y) };
        k.Pieces.Add(new RoofPiece(RoofPieceKind.Textured, part, k.On(corners), tint, material, uvs));
    }

    /// <summary>One of the home things about <paramref name="at"/>, its whole box <paramref name="halfLong"/> by <paramref name="halfShort"/>.</summary>
    private static void HomeQuad(YardKit k, string part, HomeThing thing, Vector2 at, float halfLong, float halfShort, float turn, Color? tint = null)
    {
        Rect2 box = HomeThingBox(thing);
        PaintedQuad(k, part, RoofMaterial.HomeThings, new Rect2(box.Position / HomeSheet, box.Size / HomeSheet), at, halfLong, halfShort, turn, tint ?? Colors.White);
    }

    /// <summary>A handcart from above, about the middle of its bed, its shafts along <paramref name="turn"/>.</summary>
    private static void Handcart(YardKit k, string part, Vector2 at, float turn, float scale = 1f) =>
        HomeQuad(k, part, HomeThing.Handcart, Tn(at, 0.1212f * scale, 0f, turn), 0.3012f * scale, 0.1694f * scale, turn);

    /// <summary>A privy: its four boarded slopes, its soft shade painted with it.</summary>
    private static void Privy(YardKit k, Vector2 at) => HomeQuad(k, "privy", HomeThing.Privy, at, 0.1858f, 0.1858f, 0f);

    /// <summary>A manor's woodshed: a boarded lean-to, the split ends showing along its open front.</summary>
    private static void Woodshed(YardKit k, Vector2 at) => HomeQuad(k, "woodshed", HomeThing.Woodshed, at, 0.22f, 0.22f, 0f);

    private static void Bench(YardKit k, Vector2 at, float turn)
    {
        k.Shade("bench shadow", Box(at, 0.33f, 0.08f, turn), 0.2f);
        HomeQuad(k, "bench", HomeThing.Bench, at, 0.1565f, 0.0378f, turn);
    }

    private static void Sundial(YardKit k, Vector2 at)
    {
        k.Shade("sundial shadow", Oval(at, 0.07f, 0.07f, 0f), 0.2f);
        HomeQuad(k, "sundial", HomeThing.Sundial, at, 0.0774f, 0.0774f, 0f);
    }

    /// <summary>An open cask of water, <paramref name="r"/> to its rim: the butt under the eave, a smith's quench, a pail.</summary>
    private static void WaterButt(YardKit k, string part, Vector2 at, float r) => HomeQuad(k, part, HomeThing.WaterButt, at, r * 1.09f, r * 1.09f, 0f);

    /// <summary>The rope of a washing line and its two posts.</summary>
    private static void LineAndPosts(YardKit k, Vector2 from, Vector2 to)
    {
        HomeQuad(k, "washing line", HomeThing.Line, (from + to) / 2f, from.DistanceTo(to) / 2f, 0.0105f, (to - from).Angle());
        HomeQuad(k, "washing line post", HomeThing.LinePost, from, 0.04f, 0.04f, 0f);
        HomeQuad(k, "washing line post", HomeThing.LinePost, to, 0.04f, 0.04f, 0f);
    }

    /// <summary>The step's stone, along the wall its door looks out of (<paramref name="half"/> its half size); faint before a door shut.</summary>
    private static void StepAt(List<RoofPiece> pieces, RoofFrame frame, Vector2 at, Vector2 half, bool shut) =>
        HomeQuad(new YardKit(pieces, frame), "step", HomeThing.Step, at, 1.016f * Mathf.Max(half.X, half.Y), 1.032f * Mathf.Min(half.X, half.Y),
            half.Y > half.X ? Mathf.Pi / 2f : 0f, Colors.White with { A = shut ? 0.3f : 1f });

    /// <summary>
    /// Pure: where along the painting a yard's ground is read, from one end to the other, for a yard <paramref name="ratio"/> times as
    /// long as it is deep (1 or more) — the painting's own scale kept, its ends whole. The middle is walked to its far side, then back
    /// and out again as many times as the length needs, so each fold meets itself and no seam shows.
    /// </summary>
    internal static List<float> YardGroundWalk(float ratio)
    {
        const float far = 1f - YardGroundEnd, middle = far - YardGroundEnd;
        var walk = new List<float> { 0f, YardGroundEnd, far };
        float over = (Mathf.Max(1f, ratio) - 1f) / 2f;
        int folds = Mathf.CeilToInt((over / middle) - 1e-4f);
        for (int i = 0; i < folds; i++)
        {
            walk.Add(far - (over / folds));
            walk.Add(far);
        }

        walk.Add(1f);
        return walk;
    }

    /// <summary>
    /// ⭐ The trodden ground of a yard (§5): worn earth fading into the grass, tinted by the yard's own <paramref name="earth"/>
    /// (a mason's pale, a clay pit's red); a yard faintly worn (<paramref name="alpha"/> under a half) lets more grass through.
    /// Laid along the yard's longer side, turned over by its seed so two neighbours are not one picture.
    /// </summary>
    private static void YardGround(YardKit k, Vector2 at, float halfLong, float halfShort, float turn, int seed, Color? earth = null, float alpha = 0.5f)
    {
        Color own = earth ?? TroddenEarth;
        static float Share(float a, float b) => Mathf.Clamp(a / b, 0.6f, 1.25f);
        var tint = new Color(Share(own.R, TroddenEarth.R), Share(own.G, TroddenEarth.G), Share(own.B, TroddenEarth.B), Mathf.Min(1f, alpha / 0.5f));
        if (halfShort > halfLong)
        {
            (halfLong, halfShort, turn) = (halfShort, halfLong, turn + (Mathf.Pi / 2f));
        }

        float x = halfLong * YardGroundSpread, y = halfShort * YardGroundSpread;
        List<float> walk = YardGroundWalk(x / y);
        bool flip = (seed & 1) == 1;
        float from = -x;
        for (int i = 0; i + 1 < walk.Count; i++)
        {
            // A share of the painting is that share of the yard's depth: the scale is one, along and across.
            float to = from + (Mathf.Abs(walk[i + 1] - walk[i]) * 2f * y);
            (float u0, float u1) = flip ? (1f - walk[i], 1f - walk[i + 1]) : (walk[i], walk[i + 1]);
            PaintedQuad(k, "ground", RoofMaterial.YardGround, new Rect2(u0, 0f, u1 - u0, 1f), Tn(at, (from + to) / 2f, 0f, turn), (to - from) / 2f, y, turn, tint);
            from = to;
        }
    }

    /// <summary>
    /// The probe's <c>home things:</c> line (A620): both sheets there, their size, mipmapped; a handcart one quad the size it was drawn
    /// (its shafts 0.4 of a tile out, its wheels 0.15 aside), blue; a privy one quad, boards; a yard's ground its painting alone, end to
    /// end with no gap and no jump in what it reads, at one scale however long the yard, its ends whole, its fade past the yard's edge;
    /// a pale yard paler, a faint one fainter, neighbours turned over; no home, yard or cart still drawing the old ones.
    /// </summary>
    internal string TheHomeThingsHold()
    {
        var faults = new List<string>();
        void Want(bool ok, string what)
        {
            if (!ok)
            {
                faults.Add(what);
            }
        }

        Image? Sheet(RoofMaterial material, string path, int wide, int tall)
        {
            Texture2D? texture = RoofTextureOf(material)?.DiffuseTexture;
            Image? image = texture?.GetImage();
            Want(texture?.ResourcePath == path && image is not null && image.GetWidth() == wide && image.GetHeight() == tall && image.HasMipmaps(),
                $"{path} is {(image is null ? "missing" : $"{texture!.ResourcePath}, {image.GetWidth()} × {image.GetHeight()}, mipmaps {image.HasMipmaps()}")} (want {wide} × {tall}, mipmapped)");
            if (image is not null && image.IsCompressed())
            {
                image.Decompress();
            }

            return image;
        }

        Image? home = Sheet(RoofMaterial.HomeThings, HomeThingsAt, 1024, 1024), earth = Sheet(RoofMaterial.YardGround, YardGroundAt, 512, 512);
        Color middle = earth?.GetPixel(256, 256) ?? default, corner = earth?.GetPixel(4, 4) ?? default;
        Want(middle.A > 0.7f && middle.R > middle.B + 0.12f && corner.A < 0.05f, $"the yard's painting is {middle.ToHtml()} in the middle, {corner.ToHtml()} at its corner (want earth fading out)");

        var frame = new RoofFrame(Vector2.Zero, 0, 1f);
        List<RoofPiece> Laid(System.Action<YardKit> draw)
        {
            var pieces = new List<RoofPiece>();
            draw(new YardKit(pieces, frame));
            return pieces;
        }

        List<RoofPiece> cart = Laid(k => Handcart(k, "cart", Vector2.Zero, 0f)), privy = Laid(k => Privy(k, Vector2.Zero));
        bool One(List<RoofPiece> pieces) => pieces.Count == 1 && pieces[0].Kind == RoofPieceKind.Textured && pieces[0].Material == RoofMaterial.HomeThings;
        Want(One(cart) && Mathf.Abs(cart[0].Points.Max(p => p.X) - 0.42f) < 0.02f && Mathf.Abs(cart[0].Points.Min(p => p.X) + 0.18f) < 0.02f && Mathf.Abs(cart[0].Points.Max(p => p.Y) - 0.16f) < 0.02f,
            $"a handcart is {cart.Count} pieces reaching {cart.SelectMany(p => p.Points).Max(p => p.X):F2} ahead (want its one painting, from 0.18 behind to 0.42 ahead)");
        Want(One(privy) && Mathf.Abs(privy[0].Points.Max(p => p.X) - 0.19f) < 0.01f, $"a privy is {privy.Count} pieces (want its one painting, 0.19 of a tile each way)");

        // What each quad reads, not where the sheet has it: a third along the cart is its bed, a fifth down the privy its far slope.
        Color Read(RoofPiece piece, float along, float down)
        {
            Vector2 uv = piece.Uvs![0].Lerp(piece.Uvs[1], along) + (piece.Uvs[3] - piece.Uvs[0]) * down;
            return home?.GetPixel((int)(uv.X * 1023f), (int)(uv.Y * 1023f)) ?? default;
        }

        Color bed = Read(cart[0], 0.3f, 0.5f), boards = Read(privy[0], 0.5f, 0.2f);
        Want(bed.A > 0.9f && bed.B > bed.R + 0.15f, $"the handcart's bed is {bed.ToHtml()} (want its blue boards)");
        Want(boards.A > 0.9f && boards.R > boards.B + 0.12f && boards.R < 0.85f, $"the privy's slope is {boards.ToHtml()} (want boards)");

        // The small things: each one painting, its size what it was drawn at, showing its own thing.
        bool Wood(Color c) => c.A > 0.9f && c.R > c.B + 0.08f;
        bool Stone(Color c) => c.A > 0.9f && c.R > 0.5f && c.R - c.B < 0.17f;
        bool Water(Color c) => c.A > 0.9f && c.B > c.R + 0.12f;
        var pieced = new List<RoofPiece>();
        StepAt(pieced, frame, Vector2.Zero, new Vector2(0.15f, 0.06f), false);
        var aside = new List<RoofPiece>();
        StepAt(aside, frame, Vector2.Zero, new Vector2(0.06f, 0.15f), true);
        (string What, List<RoofPiece> Laid, float Wide, float Deep, System.Func<Color, bool> Shows, float Along, float Down)[] small =
        {
            ("a woodshed", Laid(k => Woodshed(k, Vector2.Zero)), 0.22f, 0.22f, Wood, 0.45f, 0.4f),
            ("a bench", Laid(k => Bench(k, Vector2.Zero, 0f)), 0.157f, 0.038f, Wood, 0.5f, 0.4f),
            ("a sundial", Laid(k => Sundial(k, Vector2.Zero)), 0.077f, 0.077f, Stone, 0.3f, 0.35f),
            ("a water butt", Laid(k => Barrel(k, "water butt", Vector2.Zero, 0.08f, YardWater)), 0.087f, 0.087f, Water, 0.5f, 0.55f),
            ("a doorstep", pieced, 0.152f, 0.062f, Stone, 0.4f, 0.6f),
            ("a doorstep on a side wall", aside, 0.062f, 0.152f, Stone, 0.4f, 0.6f),
        };
        foreach ((string what, List<RoofPiece> laid, float wide, float deep, System.Func<Color, bool> shows, float along, float down) in small)
        {
            RoofPiece[] painted = laid.Where(p => p.Material == RoofMaterial.HomeThings && p.Kind == RoofPieceKind.Textured).ToArray();
            Color seen = painted.Length == 1 ? Read(painted[0], along, down) : default;
            Want(painted.Length == 1 && laid.All(p => p == painted[0] || p.Part.EndsWith(" shadow", System.StringComparison.Ordinal))
                && Mathf.Abs(painted[0].Points.Max(p => p.X) - wide) < 0.006f && Mathf.Abs(painted[0].Points.Max(p => p.Y) - deep) < 0.006f && shows(seen),
                $"{what} is {painted.Length} paintings among {laid.Count} pieces, showing {seen.ToHtml()} (want its one painting, {wide} by {deep} from its middle)");
        }

        Want(pieced[0].Colour.A == 1f && aside[0].Colour.A == 0.3f, "a shut door's step is not faint, or an open one's is");
        List<RoofPiece> line = Laid(k => WashingLine(k, new Vector2(-0.38f, 0f), new Vector2(0.38f, 0f), 5));
        RoofPiece[] posts = line.Where(p => p.Part == "washing line post").ToArray();
        RoofPiece? rope = line.SingleOrDefault(p => p.Part == "washing line");
        Want(posts.Length == 2 && posts.All(p => p.Material == RoofMaterial.HomeThings && Wood(Read(p, 0.5f, 0.2f))) && rope?.Material == RoofMaterial.HomeThings
            && Mathf.Abs(rope.Points.Max(p => p.X) - 0.38f) < 1e-3f && Read(rope, 0.5f, 0.5f) is { A: > 0.9f, G: > 0.6f } && line.Count(p => p.Part == "washing") >= 3
            && line.TakeWhile(p => p.Part != "washing").Count() == 3,
            "a washing line is not its painted rope between two painted posts, the cloths over it");
        Want(Laid(k => Barrel(k, "barrel", Vector2.Zero, 0.08f, CutStone)).Count == 2, "a barrel of something else is drawn as water");

        HomeThing[] all9 = System.Enum.GetValues<HomeThing>();
        foreach (HomeThing a in all9)
        {
            Want(new Rect2(0, 0, 1024, 1024).Encloses(HomeThingBox(a)) && !all9.Any(b => b > a && HomeThingBox(a).Intersects(HomeThingBox(b))), $"the {a}'s box runs off the sheet or over another");
        }

        foreach ((float hl, float hs) in new[] { (0.4f, 0.4f), (0.8f, 0.4f), (1.1f, 0.35f), (0.62f, 0.3f), (0.3f, 0.9f) })
        {
            List<RoofPiece> ground = Laid(k => YardGround(k, Vector2.Zero, hl, hs, 0f, 2));
            float deep = 2f * 1.15f * Mathf.Min(hl, hs);
            bool painted = ground.Count > 0 && ground.All(p => p.Part == "ground" && p.Kind == RoofPieceKind.Textured && p.Material == RoofMaterial.YardGround);
            float worst = 0f, jump = 0f;
            for (int i = 0; painted && i < ground.Count; i++)
            {
                float across = ground[i].Points[0].DistanceTo(ground[i].Points[1]);
                worst = Mathf.Max(worst, Mathf.Abs((across / deep) - Mathf.Abs(ground[i].Uvs![1].X - ground[i].Uvs![0].X)));
                if (i > 0)
                {
                    jump = Mathf.Max(jump, ground[i].Points[0].DistanceTo(ground[i - 1].Points[1]) + Mathf.Abs(ground[i].Uvs![0].X - ground[i - 1].Uvs![1].X));
                }
            }

            Vector2[] all = ground.SelectMany(p => p.Points).ToArray();
            bool covers = painted && Mathf.Abs(all.Max(p => p.X) - (1.15f * hl)) < 1e-3f && Mathf.Abs(all.Min(p => p.X) + (1.15f * hl)) < 1e-3f
                && Mathf.Abs(all.Max(p => p.Y) - (1.15f * hs)) < 1e-3f && Mathf.Abs(all.Min(p => p.Y) + (1.15f * hs)) < 1e-3f;
            bool ends = painted && ground[0].Uvs![0].X == 0f && ground[0].Uvs![1].X >= 0.25f && ground[^1].Uvs![1].X == 1f && ground[^1].Uvs![0].X <= 0.75f;
            Want(painted && covers && ends && worst < 1e-3f && jump < 1e-3f,
                $"a yard {2f * hl:F1} by {2f * hs:F1}: painted {painted}, over its ground {covers}, both ends whole {ends}, off its scale by {worst:F3}, a jump of {jump:F3}");
        }

        Color Tint(Color? own, float alpha = 0.5f) => Laid(k => YardGround(k, Vector2.Zero, 0.8f, 0.4f, 0f, 2, own, alpha))[0].Colour;
        Want(Tint(null) == Colors.White && Tint(new Color("#d3cbb8")).B > 1.1f && Tint(new Color("#a8916f")).R < 0.95f && Tint(null, 0.35f).A is > 0.6f and < 0.8f,
            "a yard's own earth or its faintness is lost");
        Want(Laid(k => YardGround(k, Vector2.Zero, 0.8f, 0.4f, 0f, 3))[0].Uvs![0].X == 1f, "a yard's neighbour is not turned over");

        // Where they stand: a cabin's yard with its privy, a woodcutter's on its ground, a parked cart.
        var full = new YardState(Working: true, Stock: 4, Stock2: 3);
        List<RoofPiece> cabin = RoofDrawing(RoofOf(BuildingKind.Home), Vector2.Zero, 0.8f, 0.8f, 0, Colors.White, 1f, null, Vector2.Zero, 2, false, full, new[] { new Vector2(0f, -1f), new Vector2(1f, -1f) });
        List<RoofPiece> cutter = RoofDrawing(RoofOf(JobKind.Woodcutter), Vector2.Zero, 1.6f, 0.8f, 0, Colors.White, 1f, null, Vector2.Zero, 2, false, full);
        List<RoofPiece> parked = RoofDrawing(new RoofLook(RoofForm.Cart, RoofMaterial.Boards), Vector2.Zero, 0.34f, 0.22f, 0, Colors.White, 1f, null, Vector2.Zero, 2, false);
        List<RoofPiece> manor = RoofDrawing(RoofOf(BuildingKind.Manor), Vector2.Zero, 1.6f, 0.8f, 0, Colors.White, 1f, null, Vector2.Zero, 2, false, full, new[] { new Vector2(-0.5f, -1f), new Vector2(0.5f, -1f) });
        Want(manor.Count(p => p.Part == "woodshed" && p.Material == RoofMaterial.HomeThings) == 1 && !manor.Any(p => p.Part == "privy"), "a manor's yard has no painted woodshed, or a privy");
        Want(cabin.Count(p => p.Part == "privy" && p.Material == RoofMaterial.HomeThings) == 1, "a cabin's yard has no painted privy");
        Want(cutter.Any(p => p.Material == RoofMaterial.YardGround && p.Part == "ground") && !cutter.Any(p => p.Part.StartsWith("ground ", System.StringComparison.Ordinal)), "a woodcutter's yard is not on its painted ground alone");
        Want(parked.Count(p => p.Part == "cart") == 1 && parked.Any(p => p.Part == "cart" && p.Material == RoofMaterial.HomeThings), "a parked cart is not its painting");

        return faults.Count == 0
            ? "[widths] home things: ✅ both sheets there and mipmapped, the nine boxes apart; a handcart one blue painting the size it was, a privy one of boards; a woodshed, a bench, a sundial, a water butt and a doorstep each its own painting at its own size, a shut door's step faint; a washing line's rope between its posts, the cloths over it; a yard's ground painted end to end at one scale however long, no gap and no jump, its ends whole, fading past its edge; each yard's own earth and faintness kept, neighbours turned over; a cabin's privy, a manor's woodshed, a woodcutter's ground and a parked cart all painted"
            : "[widths] home things: ⛔ " + string.Join("; ", faults);
    }
}
