using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ 7C'S APIARY AND ORCHARD SHED, PAINTED (<c>specs/orchard-art.md</c>). The apiary is ground, not a roofed building (the cemetery's
/// shape): a plank bench across its back, straw skeps on it — coiled straw seen from above, a dark mouth on the front edge — a trodden
/// patch before it and a little clover round it; the honey kept there as crocks by the bench, by level (`building-yards.md §2`: stock
/// only while held). Worn, the straw greys, one skep's crown fallen through, grass up through the patch; a ruin, the bench broken and
/// the skeps tipped over. The bees are in the air, not the picture (<see cref="DrawTheBees"/>).
/// The orchard is a farmer's seat raised as one (<see cref="SimWorld.IsOrchard"/>): a small shingled packing shed at one end of its
/// ground and a yard at the other — the picking ladder, stacked fruit crates, and the fruit in baskets while the shed holds any.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The orchard's look: a small shingled shed, its yard (<see cref="YardKind.Orchard"/>).</summary>
    internal static readonly RoofLook OrchardLook = new(RoofForm.Roof, RoofMaterial.Shingle, Yard: YardKind.Orchard);

    /// <summary>The orchard shed's roof: oak shingle, a quarter toward the fruit trees' green (the chapel's rule, A493).</summary>
    internal static readonly Color OrchardRoof = new("#87805e");

    /// <summary>The apiary's look: its bench and skeps (<see cref="RoofForm.Apiary"/>).</summary>
    internal static readonly RoofLook ApiaryLook = new(RoofForm.Apiary, RoofMaterial.Thatch);

    private static readonly Color SkepStraw = new("#d7b45e");
    private static readonly Color SkepMouth = new("#3a2a1c");
    private static readonly Color CrockGlaze = new("#8a5a2e");
    private static readonly Color CrockCloth = new("#efe4c8");
    private static readonly Color Clover = new("#f2eee6");
    private static readonly Color CloverPink = new("#d9a3b4");
    private static readonly Color BeeBody = new("#2e2418");
    private static readonly Color BeeWing = new("#f6f2e6");

    /// <summary>The fruit an orchard's yard shows, by its crop: apples, pears, cherries.</summary>
    private static readonly Color[] FruitInTheYard = { new("#b8402e"), new("#c4b44a"), new("#7a1f2b") };

    /// <summary>An orchard's yard (§2): its fruit by level, which fruit it grows, the season on screen.</summary>
    private YardState OrchardYardOf(SimWorld world, Workplace orchard)
    {
        int fruit = orchard.Store[Goods.Apples] + orchard.Store[Goods.Pears] + orchard.Store[Goods.Cherries];
        string name = world.Crops[orchard.Grows]?.Name ?? string.Empty;
        byte which = name switch { "pears" => 1, "cherries" => 2, _ => 0 };
        return new YardState(Stock: YardLevel(fruit), Stock2: which);
    }

    /// <summary>An apiary's yard (§2): its honey by level, and whether it is worn (<see cref="YardState.Stock2"/> 1).</summary>
    private static YardState ApiaryYardOf(SimWorld world, Workplace apiary) =>
        new(Stock: YardLevel(apiary.Store[Goods.Honey]), Stock2: (byte)(world.ConditionOf(apiary) >= Condition.Worn ? 1 : 0));

    /// <summary>The orchard's yard: the ladder, the crates, the fruit while held.</summary>
    private static void OrchardYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed);
        Color fruit = FruitInTheYard[Math.Clamp((int)s.Stock2, 0, 2)];

        // The picking ladder laid along the yard's back, tapering to its top.
        var rails = new List<Vector2>();
        foreach (float y in new[] { -1f, 1f })
        {
            rails.Add(l.P(-0.85f, -0.62f + (y * 0.13f)));
            rails.Add(l.P(0.75f, -0.62f + (y * 0.06f)));
        }

        for (int i = 0; i < 7; i++)
        {
            float a = -0.78f + (i * 0.24f);
            float w = 0.13f - ((a + 0.85f) / 1.6f * 0.07f);
            rails.Add(l.P(a, -0.62f - w));
            rails.Add(l.P(a, -0.62f + w));
        }

        k.Strokes("ladder", rails, Timber, 0f, 1.2f);

        // Crates stacked by the shed, empty or full; the fruit in baskets before it while the shed holds any.
        int crates = 2 + Math.Min(2, (int)s.Stock);
        for (int i = 0; i < crates; i++)
        {
            Vector2 at = l.P(-0.55f + (i * 0.3f), 0.35f);
            Crate(k, "crate", at, t + ((Hash01(seed, i, 501) - 0.5f) * 0.2f), 0.15f);
            if (i < s.Stock)
            {
                FruitIn(k, at, 0.05f, fruit, seed + i);
            }
        }

        for (int i = 0; i < Math.Min(3, (int)s.Stock); i++)
        {
            Basket(k, l.P(0.45f + (i * 0.17f), -0.1f + (i * 0.15f)), null, seed + 7 + i);
            FruitIn(k, l.P(0.45f + (i * 0.17f), -0.1f + (i * 0.15f)), 0.058f, fruit, seed + 11 + i);
        }
    }

    /// <summary>Fruit heaped in a crate or basket: round dots of the fruit's colour, each with its lit side.</summary>
    private static void FruitIn(YardKit k, Vector2 at, float r, Color fruit, int seed)
    {
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.07f + Hash01(seed, i, 503);
            float d = r * 0.55f * Mathf.Sqrt(Hash01(seed, i, 504));
            Vector2 p = at + new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d);
            k.Thing("fruit", Oval(p, 0.022f, 0.022f, 0f, 8), fruit, 0.5f);
            k.Fill("fruit light", Oval(p + new Vector2(-0.007f, -0.007f), 0.008f, 0.008f, 0f, 6), fruit.Lightened(0.4f));
        }
    }

    /// <summary>
    /// ⭐ The apiary (its whole ground, the door's side its front): a trodden patch and clover, the bench along the back, the skeps
    /// on it, the honey's crocks at the bench's end. A ruin: the bench in two, the skeps tipped, the patch's edge dashed.
    /// </summary>
    private static void Apiary(List<RoofPiece> pieces, RoofFrame frame, float hw, float hd, Color colour, bool fallenIn, YardState s, int seed, Vector2 doorOut)
    {
        var k = new YardKit(pieces, frame);
        Vector2 way = DominantAxis(doorOut);
        Vector2 across = new(-way.Y, way.X);
        float h = Mathf.Min(hw, hd);
        Vector2 P(float a, float f) => ((across * a) + (way * f)) * (h / 0.4f);

        // The ground: a trodden patch before the bench, clover dabs round the edge.
        Vector2[] patch = Blob(P(0f, 0.12f), 0.36f * h / 0.4f, 0.22f * h / 0.4f, across.Angle(), seed, 0.18f);
        pieces.Add(new RoofPiece(RoofPieceKind.Fill, "apiary ground", k.On(patch), TroddenEarth with { A = 0.45f }));
        if (fallenIn)
        {
            pieces.Add(new RoofPiece(RoofPieceKind.Line, "apiary ground", k.On(patch), Ink with { A = 0.45f }, Width: 1.2f, Closed: true, Dashed: true));
        }

        for (int i = 0; i < 14; i++)
        {
            float a = (i * 0.45f) + Hash01(seed, i, 511);
            float r = (0.34f + (0.06f * Hash01(seed, i, 512))) * h / 0.4f;
            Vector2 at = P(0f, -0.02f) + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.85f);
            k.Fill("clover", Oval(at, 0.016f, 0.016f, 0f, 6), (i % 3 == 0) ? CloverPink : Clover);
        }

        bool worn = s.Stock2 > 0 && !fallenIn;
        Color straw = SkepStraw.Lerp(colour, 0.22f);
        if (worn)
        {
            // Worn (the condition's first step): the straw gone grey, grass up through the trodden ground.
            straw = straw.Lerp(new Color("#8f8a78"), 0.45f);
            for (int i = 0; i < 9; i++)
            {
                Vector2 at = P(-0.3f + (0.6f * Hash01(seed, i, 531)), 0.02f + (0.22f * Hash01(seed, i, 532)));
                k.Line("grass", at, at + new Vector2(-0.012f, -0.04f), Clover.Darkened(0.2f));
                k.Line("grass", at, at + new Vector2(0.014f, -0.035f), Clover.Darkened(0.2f));
            }
        }

        if (fallenIn)
        {
            // The bench broken in two, the skeps over on their sides.
            foreach ((float a0, float a1, float tilt) in new[] { (-0.44f, -0.04f, 0.18f), (0.02f, 0.42f, -0.24f) })
            {
                Vector2 mid = P((a0 + a1) / 2f, -0.2f);
                Vector2[] plank = Box(mid, (a1 - a0) * h / 0.4f, 0.1f * h / 0.4f, across.Angle() + tilt);
                k.Shade("bench shadow", plank, 0.3f);
                k.Thing("bench", plank, TimberLight.Darkened(0.2f), 0.8f);
            }

            for (int i = 0; i < 3; i++)
            {
                Vector2 at = P(-0.3f + (i * 0.3f), 0.05f + (0.12f * Hash01(seed, i, 515)));
                float turn = Hash01(seed, i, 516) * Mathf.Tau;
                Vector2[] side = Oval(at, 0.13f * h / 0.4f, 0.085f * h / 0.4f, turn, 14);
                k.Shade("skep shadow", side, 0.25f);
                k.Thing("skep", side, straw.Darkened(0.15f), 0.85f);
                k.Fill("skep mouth", Oval(at + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * 0.1f * h / 0.4f, 0.03f * h / 0.4f, 0.06f * h / 0.4f, turn, 8), SkepMouth);
            }

            return;
        }

        // The bench: one plank across the back on its two trestles.
        Vector2[] bench = Box(P(0f, -0.22f), 0.86f * h / 0.4f, 0.16f * h / 0.4f, across.Angle());
        k.Shade("bench shadow", bench, 0.35f);
        k.Thing("bench", bench, worn ? TimberLight.Darkened(0.18f) : TimberLight, 0.85f);
        k.Line("bench", P(-0.43f, -0.22f), P(0.43f, -0.22f), TimberDark with { A = 0.4f });

        // The skeps: coiled straw domes, their rings, a dark knob on top and the mouth on the front edge.
        int skeps = 3;
        for (int i = 0; i < skeps; i++)
        {
            Vector2 at = P(-0.27f + (i * 0.27f), -0.22f);
            float r = 0.118f * h / 0.4f;
            Vector2[] dome = Oval(at, r, r, 0f, 18);
            k.Shade("skep shadow", dome, 0.6f);
            k.Thing("skep", dome, straw, 0.9f);
            k.Fill("skep lit", Oval(at + new Vector2(-0.3f, -0.3f) * r, r * 0.55f, r * 0.55f, 0f, 12), straw.Lightened(0.22f));
            foreach (float ring in new[] { 0.72f, 0.46f })
            {
                pieces.Add(new RoofPiece(RoofPieceKind.Line, "skep coil", k.On(Oval(at, r * ring, r * ring, 0f, 16)), straw.Darkened(0.35f) with { A = 0.8f }, Width: 1f, Closed: true));
            }

            k.Fill("skep knob", Oval(at, r * 0.16f, r * 0.16f, 0f, 8), straw.Darkened(0.4f));
            k.Fill("skep mouth", Oval(at + (way * r * 0.9f), r * 0.26f, r * 0.12f, across.Angle(), 8), SkepMouth);
            if (worn && i == 1)
            {
                // one skep's crown fallen through: a ragged dark hole off the knob
                k.Fill("skep hole", Blob(at + (new Vector2(0.25f, 0.2f) * r), r * 0.36f, r * 0.26f, 0.4f, seed, 0.3f), SkepMouth);
            }
        }

        // The honey: crocks at the bench's end, a cloth tied over each — one a level.
        for (int i = 0; i < Math.Min(4, (int)s.Stock); i++)
        {
            Vector2 at = P(0.36f - ((i % 2) * 0.12f), 0.1f + ((i / 2) * 0.12f));
            HoneyCrock(k, at, 0.05f * h / 0.4f);
        }
    }

    /// <summary>A crock of honey from above, a cloth tied over it.</summary>
    private static void HoneyCrock(YardKit k, Vector2 at, float r)
    {
        Vector2[] crock = Oval(at, r, r, 0f, 10);
        k.Shade("crock shadow", crock, 0.3f);
        k.Thing("honey crock", crock, CrockGlaze, 0.85f);
        k.Fill("crock cloth", Oval(at, r * 0.48f, r * 0.48f, 0f, 8), CrockCloth);
    }

    /// <summary>Pure: a painted version's straw (A617) — the drawn skeps' own, a little of the beekeeper's in it — as weathered as <paramref name="weathered"/> is.</summary>
    internal static Color HiveStraw(Color weathered)
    {
        Color trade = TradeGlyph.ColourOf(JobKind.Beekeeper);
        return Weathered(SkepStraw.Lerp(trade, 0.22f), WornAs(trade, weathered));
    }

    // ---- ⭐ THE BEES IN THE AIR — Joe, mid-mock (A496): *"maybe at the 2 lowest zoom levels, there are bees flying in the air near the
    // apiaries?"* Nine bees about each open apiary while the hives are tended (spring and summer), only at the two closest zoom steps,
    // each on a loop of its own; a frame's few circles, drawn after the people, still while the game is paused (the people's clock).
    // ⛔ The apiaries kept in a list made again only when the buildings change (<c>BuildingGeneration</c>), never a frame.
    private double _beeClock;
    private readonly List<Workplace> _apiaries = new();
    private int _apiariesAt = -1;

    /// <summary>How many bees fly about one apiary, and how far out they go, in tiles.</summary>
    internal const int BeesInTheAir = 9;
    internal const float BeeReachTiles = 1.6f;

    /// <summary>
    /// Pure: where bee <paramref name="i"/> of an apiary is at <paramref name="t"/> seconds, in tiles from its skeps — a loop of
    /// its own (two sines a little out of step, so no two bees trace the same path), out and back.
    /// </summary>
    internal static Vector2 BeeAt(int seed, int i, double t)
    {
        float a = Hash01(seed, i, 601) * Mathf.Tau, b = Hash01(seed, i, 602) * Mathf.Tau;
        float fx = 1.1f + (0.8f * Hash01(seed, i, 603)), fy = 1.5f + (1.0f * Hash01(seed, i, 604));
        float r = BeeReachTiles * (0.35f + (0.65f * Hash01(seed, i, 605)));
        return new Vector2(Mathf.Sin((float)(t * fx) + a) * r, Mathf.Sin((float)(t * fy) + b) * r * 0.7f);
    }

    /// <summary>Pure: whether the bees show at a zoom — the closest two steps only (48 and 43 px a tile), a little give for rounding.</summary>
    internal static bool BeesShowAt(float pixelsPerTile) => pixelsPerTile >= (MaxPixelsPerTile / ZoomStep) - 0.5f;

    private static readonly Color BeeGold = new("#c8901e");

    /// <summary>Pure: whether bees fly about an apiary — open (a beekeeper seated) and standing; never about a ruin (seen, A497).</summary>
    internal static bool BeesFlyAbout(bool open, Condition condition) => open && condition != Condition.Ruin;

    private void DrawTheBees(SimWorld world)
    {
        _beeClock += _peopleFrameSeconds;
        if (!BeesShowAt(_pixelsPerTile) || !world.HivesAreTended)
        {
            return;
        }

        if (_apiariesAt != world.BuildingGeneration)
        {
            _apiariesAt = world.BuildingGeneration;
            _apiaries.Clear();
            _apiaries.AddRange(world.Workplaces.Where(w => !w.IsSite && w.Kind == JobKind.Beekeeper));
        }

        float s = _pixelsPerTile / MaxPixelsPerTile;
        foreach (Workplace apiary in _apiaries)
        {
            if (!BeesFlyAbout(SimWorld.ApiaryIsOpen(apiary), world.ConditionOf(apiary)))
            {
                continue;
            }

            Vector2 home = InViewTiles(apiary.Position);
            for (int i = 0; i < BeesInTheAir; i++)
            {
                Vector2 at = ToScreen(home + BeeAt(apiary.Id, i, _beeClock));
                float flap = (float)((_beeClock * 30.0) + i) % 2f < 1f ? 1f : 0.6f;
                DrawSetTransform(at, 0f, Vector2.One);
                DrawCircle(new Vector2(2f, 3.2f) * s, 2.1f * s, new Color(0f, 0f, 0f, 0.18f));
                DrawCircle(new Vector2(-2.1f, -1.8f) * s, 2f * s * flap, AtNight(BeeWing));
                DrawCircle(new Vector2(2.1f, -1.8f) * s, 2f * s * flap, AtNight(BeeWing));
                DrawCircle(Vector2.Zero, 2.3f * s, AtNight(BeeGold));
                DrawCircle(new Vector2(0.5f, 0f) * s, 1.2f * s, AtNight(BeeBody));
            }
        }

        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
