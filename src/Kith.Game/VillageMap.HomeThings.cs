using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE HANDCART, THE PRIVY AND THE GROUND OF A WORK YARD, PAINTED (A620; Joe's <i>"Yes, A for all"</i> to the mocks of A619;
/// <c>awaiting-paint.md §2, §3</c>): the cart in its blue boards wherever one stands — parked at a door, piled in a store, new in the
/// carpenter's yard; a cabin's and a cottage's privy under four boarded slopes; the worn earth of every work yard, fading into the
/// grass. Each laid as textured quads in its building's frame with the rest of the yard, once, never a frame. Yards are drawn only
/// with the watercolour on, so there is no drawn twin to fall back to.
/// </remarks>
public partial class VillageMap
{
    internal const string HomeThingsAt = "res://textures/buildings/home_things.png";

    internal const string YardGroundAt = "res://textures/buildings/yard_ground.png";

    /// <summary>The sheet the cart and the privy are on, in pixels, and the box of each.</summary>
    internal static readonly Vector2 HomeSheet = new(512f, 544f);

    internal static readonly Rect2 HandcartBox = new(0f, 0f, 512f, 288f), PrivyBox = new(0f, 288f, 256f, 256f);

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

    /// <summary>A handcart from above, about the middle of its bed, its shafts along <paramref name="turn"/>.</summary>
    private static void Handcart(YardKit k, string part, Vector2 at, float turn, float scale = 1f) =>
        PaintedQuad(k, part, RoofMaterial.HomeThings, new Rect2(HandcartBox.Position / HomeSheet, HandcartBox.Size / HomeSheet),
            Tn(at, 0.1212f * scale, 0f, turn), 0.3012f * scale, 0.1694f * scale, turn, Colors.White);

    /// <summary>A privy: its four boarded slopes, its soft shade painted with it.</summary>
    private static void Privy(YardKit k, Vector2 at) =>
        PaintedQuad(k, "privy", RoofMaterial.HomeThings, new Rect2(PrivyBox.Position / HomeSheet, PrivyBox.Size / HomeSheet), at, 0.1858f, 0.1858f, 0f, Colors.White);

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

        Image? home = Sheet(RoofMaterial.HomeThings, HomeThingsAt, 512, 544), earth = Sheet(RoofMaterial.YardGround, YardGroundAt, 512, 512);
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
            return home?.GetPixel((int)(uv.X * 511f), (int)(uv.Y * 543f)) ?? default;
        }

        Color bed = Read(cart[0], 0.3f, 0.5f), boards = Read(privy[0], 0.5f, 0.2f);
        Want(bed.A > 0.9f && bed.B > bed.R + 0.15f, $"the handcart's bed is {bed.ToHtml()} (want its blue boards)");
        Want(boards.A > 0.9f && boards.R > boards.B + 0.12f && boards.R < 0.85f, $"the privy's slope is {boards.ToHtml()} (want boards)");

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
        Want(cabin.Count(p => p.Part == "privy" && p.Material == RoofMaterial.HomeThings) == 1, "a cabin's yard has no painted privy");
        Want(cutter.Any(p => p.Material == RoofMaterial.YardGround && p.Part == "ground") && !cutter.Any(p => p.Part.StartsWith("ground ", System.StringComparison.Ordinal)), "a woodcutter's yard is not on its painted ground alone");
        Want(parked.Count(p => p.Part == "cart") == 1 && parked.Any(p => p.Part == "cart" && p.Material == RoofMaterial.HomeThings), "a parked cart is not its painting");

        return faults.Count == 0
            ? "[widths] home things: ✅ both sheets there and mipmapped; a handcart one blue painting the size it was, a privy one of boards; a yard's ground painted end to end at one scale however long, no gap and no jump, its ends whole, fading past its edge; each yard's own earth and faintness kept, neighbours turned over; a cabin's privy, a woodcutter's ground and a parked cart all painted"
            : "[widths] home things: ⛔ " + string.Join("; ", faults);
    }
}
