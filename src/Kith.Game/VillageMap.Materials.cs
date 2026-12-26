using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ 7H'S MATERIALS DRAWN (A511, <c>specs/materials-art.md</c>; the request <c>materials.md §8</c>, D1255). Picked under Joe's overnight
/// word (<i>"power through the rest of the content packs with your best judgment"</i>), his to overrule. All four are A86's yards with the
/// roof on the door's end and <b>the yard the work</b> — the woodcutter's layout, the yard half the ground: <b>the sawpit</b> a shingled saw
/// shed over the dark pit, a log on its cross-bearers, the long pit saw down through it and sawdust in the pit while it saws, planks
/// stacked by it; <b>the mason's yard</b> an open lean-to in slate (it never burns), the banker with a block on it, dressed blocks and a
/// stack of slates, the mallet and chisel and the chips while it works; <b>the clay pit</b> a little turf shelter on the bank, the wet cut
/// into it, the spade in the clay and the cut blocks while it digs; <b>the kiln</b> a shingled potter's shed (it burns, as its row says)
/// and the squat brick kiln in its yard, smoking from its crown while it fires (A139's rule: a batch fired, its fire noted), green bricks
/// drying beside it. The mason's yard and the kiln show what they are making now — slate or cut stone, roof tiles or bricks. ⛔ The four
/// trades work indoors (A139: every building with a door), so their work is drawn as the building's look (A199's, A508's precedent).
/// </remarks>
public partial class VillageMap
{
    /// <summary>⭐ The sawpit (A511): a shingled saw shed — it burns, as its row says — over the door's end; the pit in its yard.</summary>
    internal static readonly RoofLook SawpitLook = new(RoofForm.Roof, RoofMaterial.Shingle, Yard: YardKind.Sawpit);

    /// <summary>⭐ The mason's yard (A511): an open lean-to in slate (it never burns — the one honest slate among the four), the banker in its yard.</summary>
    internal static readonly RoofLook MasonsYardLook = new(RoofForm.Roof, RoofMaterial.Slate, Yard: YardKind.MasonsYard);

    /// <summary>⭐ The clay pit (A511): a low turf shelter on the bank (it never burns); the wet cut its yard.</summary>
    internal static readonly RoofLook ClayPitLook = new(RoofForm.Roof, RoofMaterial.Turf, Yard: YardKind.ClayPit);

    /// <summary>⭐ The kiln (A511): a shingled potter's shed — it burns at its timber roof, as its row says — and no chimney: its smoke rises
    /// from the kiln's crown in the yard (<see cref="KilnVent"/>).</summary>
    internal static readonly RoofLook KilnLook = new(RoofForm.Roof, RoofMaterial.Shingle, Yard: YardKind.Kiln);

    private static readonly Color Ember = new("#e0702a");
    private static readonly Color SawnWood = new("#d6b07a"), SawnEnd = new("#e8c992"), Sawdust = new("#ecd7a6"), PitEarth = new("#6a5440");
    private static readonly Color PitDark = new("#3b2e22"), SawSteel = new("#c9ccce"), Dressed = new("#dcd6c9"), DressedShade = new("#b9b2a4");
    private static readonly Color SlateGrey = new("#56606b"), SlateEdge = new("#7d8893"), ClayWet = new("#8f6f52"), ClayDark = new("#5e4835");
    private static readonly Color ClaySheen = new("#b49a80"), BrickRed = new("#a04a32"), BrickBurnt = new("#73321f"), BrickGreen = new("#bba585");
    private static readonly Color TileRed = new("#b8623c"), TileLight = new("#d98a5c"), KilnBrick = new("#8e4630"), KilnMouth = new("#2a1d16");

    /// <summary>⭐ The kiln's shed (§2.4): weathered boards — not the potter's brick red, which on a roof reads as tile, and the kiln burns.</summary>
    internal static readonly Color KilnShedColour = new("#7d6650");

    /// <summary>⭐ The clay pit's shelter (§2.3): turf, green going brown — never the digger's clay brown, which on a roof reads as boards.</summary>
    internal static readonly Color ClayPitTurfColour = new("#76804e");

    /// <summary>⭐ A re-roof in slate (§2.5): a dark grey, barely blue — the cottage's <see cref="SlateColour"/> washed periwinkle on a cabin.</summary>
    internal static readonly Color SlateRoofColour = new("#5d6267");

    /// <summary>⭐ A re-roof in roof tiles (§2.5): fired terracotta, the kiln's tiles on the roof — apart from the baker's ochre and the barn's.</summary>
    internal static readonly Color TileRoofColour = new("#9a4528");

    /// <summary>
    /// ⭐ Pure (§2.5): the colour a roof is painted — a building re-roofed in slate or roof tiles takes that roof's own colour, whatever its
    /// kind's (a slate texture washed in thatch's gold read as thatch); every other building, and a look that is no pitched roof, its own.
    /// </summary>
    internal static Color RoofPaintOf(Color own, RoofLook? look, Goods? roof) =>
        roof is not Goods g || look is not { Form: RoofForm.Roof } ? own : g == Goods.RoofTiles ? TileRoofColour : SlateRoofColour;

    /// <summary>
    /// The roof's colour for a building on this site (<see cref="RoofPaintOf"/>), asked of the sim's roofs only while the village has laid
    /// one — so a village that never has draws exactly as before (as <see cref="RoofedAs"/> is asked).
    /// </summary>
    private static Color RoofedColour(SimWorld world, Color own, RoofLook? look, GridPos? site, BuildingKind? kind) =>
        world.RoofsLaid.Count == 0 || site is not GridPos at || kind is not BuildingKind k ? own : RoofPaintOf(own, look, world.RoofAt(at, k));

    /// <summary>What a mason's yard or a kiln is making now, for its yard — <c>YardState.Stock2</c>: its row's own good (1), or its second (2).</summary>
    internal const byte MakingFirst = 1, MakingSecond = 2;

    /// <summary>A two-good hut's making as last asked, by workplace id, with the sim tick it was asked at.</summary>
    private readonly Dictionary<int, (ulong Tick, byte Making)> _making = new();

    /// <summary>
    /// ⭐ Pure (§2.2, §2.4): which of its two a hut is making — 1 its row's own good (cut stone, bricks), 2 its second (slate, roof tiles),
    /// 0 none (no second good, or a good that is neither).
    /// </summary>
    internal static byte MakingOf(Goods? making, Goods first, Goods? second) =>
        making is not Goods g ? (byte)0 : g == first ? MakingFirst : g == second ? MakingSecond : (byte)0;

    /// <summary>
    /// A mason's yard's or a kiln's yard state: working as every batch trade, and what it makes now. ⚠️ The sim's choice counts the whole
    /// village's holding (<c>HeldAgainstItsLimit</c>, every store and carrier), so it is asked once a sim tick per hut and kept — never per
    /// frame (CLAUDE.md's rule). It can only change on a tick.
    /// </summary>
    private YardState TwoGoodYardOf(SimWorld world, Workplace workplace)
    {
        bool working = world.IdleNote(workplace, world.KeptPlan) is null;
        if (!_making.TryGetValue(workplace.Id, out var kept) || kept.Tick != world.Tick)
        {
            byte making = world.Batches.For(workplace.Kind) is BatchRow row ? MakingOf(world.BatchAt(workplace)?.Output, row.Output, row.OrOutput) : (byte)0;
            kept = (world.Tick, making);
            _making[workplace.Id] = kept;
        }

        return new YardState(Working: working, Stock2: kept.Making);
    }

    // ------------------------------------------------------------------ the yards (§2)

    /// <summary>
    /// ⭐ The sawpit's yard (§2.1): the pit, dark, across the yard; a log over it on two cross-bearers always; while it saws, the long pit
    /// saw down through the log with its tiller across the top, a plank sawn off beside it and sawdust heaped in the pit; the planks stacked
    /// on bearers by the side (more while it works), a log or two waiting.
    /// </summary>
    private static void SawpitYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        float across = t + (Mathf.Pi / 2f);
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed, new Color("#c9b08a"));
        Vector2 pit = l.P(-0.08f, -0.06f);
        k.Thing("saw pit", Box(pit, l.YardShort * 1.4f, 0.2f, across), PitEarth, 0.9f);
        k.Fill("saw pit floor", Box(pit, l.YardShort * 1.2f, 0.13f, across), PitDark);
        if (s.Working)
        {
            k.Fill("sawdust", Oval(Tn(pit, 0.04f, 0f, across), 0.09f, 0.05f, across, 12), Sawdust with { A = 0.9f });
        }

        foreach (float b in new[] { -0.2f, 0.2f })
        {
            k.Thing("pit bearer", Box(Tn(pit, b, 0f, across), 0.04f, 0.3f, across), TimberDark, 0.8f);
        }

        Log(k, "pit log", pit, across, 0.6f, 0.055f);
        if (s.Working)
        {
            // The pit saw from above: the blade's bright edge down the log's middle, the tiller across its top end, the box at the pit's.
            k.Line("pit saw", Tn(pit, -0.12f, 0f, across), Tn(pit, 0.16f, 0f, across), SawSteel, 2.2f);
            k.Line("pit saw tiller", Tn(pit, -0.12f, -0.07f, across), Tn(pit, -0.12f, 0.07f, across), TimberDark, 2.4f);
            k.Line("pit saw box", Tn(pit, 0.16f, -0.05f, across), Tn(pit, 0.16f, 0.05f, across), TimberDark, 1.8f);
            k.Thing("sawn plank", Box(Tn(pit, 0.02f, -0.1f, across), 0.42f, 0.05f, across), SawnWood, 0.75f);
        }

        SawnStack(k, l.P(0.62f, 0.05f), across, s.Working ? 4 : 2);
        Log(k, "waiting log", l.P(-0.72f, 0.12f), across, 0.5f, 0.05f);
        if (s.Working)
        {
            Log(k, "waiting log", l.P(-0.72f, -0.18f), across + 0.08f, 0.46f, 0.048f);
        }
    }

    /// <summary>
    /// ⭐ The mason's yard (§2.2): the banker — a squared stone bench — with a block on it; rough stone waiting; the dressed blocks stacked
    /// and the slates stood on edge in their rack, the one it is making the fuller. While it works, the block half dressed (a tooled face),
    /// the mallet and chisel by it and the chips about — split slates fanned on the banker when it is splitting slate.
    /// </summary>
    private static void MasonsYardYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed, new Color("#d3cbb8"));
        Vector2 banker = l.P(-0.05f, -0.2f);
        if (s.Working)
        {
            Stones(k, "stone chips", banker + new Vector2(0.04f, 0.06f), 9, seed + 3, 0.026f, Dressed, 0.17f);
        }

        k.Shade("banker shadow", Box(banker, 0.24f, 0.2f, t), 0.5f);
        k.Thing("banker", Box(banker, 0.22f, 0.18f, t), DressedShade, 0.9f);
        bool slate = s.Working && s.Stock2 == MakingSecond;
        if (slate)
        {
            // Splitting: a thick slab on the banker, three slates split off it fanned to one side.
            k.Thing("slate slab", Box(banker, 0.16f, 0.12f, t), SlateGrey, 0.85f);
            for (int i = 0; i < 3; i++)
            {
                k.Thing("split slate", Box(Tn(banker, 0.12f + (i * 0.025f), 0.06f + (i * 0.02f), t), 0.1f, 0.07f, t + 0.3f + (i * 0.15f)), SlateEdge, 0.7f);
            }
        }
        else
        {
            k.Thing("block on the banker", Box(banker, 0.15f, 0.12f, t), Dressed, 0.85f);
            if (s.Working)
            {
                var tooled = new List<Vector2>();
                for (int i = 0; i < 4; i++)
                {
                    float x = -0.06f + (i * 0.035f);
                    tooled.Add(Tn(banker, x, -0.05f, t));
                    tooled.Add(Tn(banker, x + 0.01f, 0.05f, t));
                }

                k.Strokes("tooled face", tooled, Ink with { A = 0.45f });
            }
        }

        if (s.Working)
        {
            // The mallet (a round wooden head on its haft) and the chisel, laid by the banker.
            Vector2 m = Tn(banker, -0.02f, 0.16f, t);
            k.Line("mallet haft", m, Tn(m, 0.12f, 0.03f, t), Timber, 1.8f);
            k.Thing("mallet", Oval(m, 0.035f, 0.035f, 0f, 10), TimberLight, 0.85f);
            k.Line("chisel", Tn(banker, 0.12f, -0.14f, t), Tn(banker, 0.2f, -0.1f, t), YardIron, 1.6f);
        }

        // Rough stone waiting by the gate, the dressed blocks stacked and the slates racked.
        Stones(k, "rough stone", l.P(-0.72f, 0.4f), 4, seed + 1, 0.09f, YardStone, 0.08f);
        BlockStack(k, l.P(0.6f, -0.35f), t, s.Working && !slate ? 6 : 4);
        SlateRack(k, l.P(0.55f, 0.45f), t, slate ? 7 : 4);
    }

    /// <summary>
    /// ⭐ The clay pit (§2.3): the wet cut into the bank — a dark hollow, stepped at its edge where the spits were cut, water lying in its
    /// lowest corner; while it digs, the spade stood in the clay, the cut blocks stacked on the lip (wet, a sheen on each) and a plank across
    /// the wet. Idle, the water stands wider and the lip is bare.
    /// </summary>
    private static void ClayPitYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed, new Color("#a8916f"));
        Vector2 cut = l.P(0f, -0.1f);
        float rl = l.YardLong * 0.85f, rs = l.YardShort * 0.62f;
        k.Thing("clay cut", Blob(cut, rl, rs, t, seed + 5, 0.12f), ClayWet, 0.9f);
        k.Fill("clay cut floor", Blob(Tn(cut, 0.02f, 0.04f, t), rl * 0.72f, rs * 0.68f, t, seed + 6, 0.1f), ClayDark);
        var steps = new List<Vector2>();
        for (int i = 0; i < 4; i++)
        {
            float a = -0.6f + (i * 0.4f);
            steps.Add(Tn(cut, a * rl, -rs * 0.78f, t));
            steps.Add(Tn(cut, (a + 0.22f) * rl, -rs * 0.62f, t));
        }

        k.Strokes("clay spits", steps, Ink with { A = 0.5f });
        k.Fill("clay water", Oval(Tn(cut, 0.25f * rl, 0.3f * rs, t), s.Working ? 0.05f : 0.08f, s.Working ? 0.035f : 0.05f, t, 12), YardWater with { A = 0.8f });
        if (s.Working)
        {
            // The spade stood in the clay: the haft's line up out of it, the blade's grey square at its foot.
            Vector2 foot = Tn(cut, -0.25f * rl, 0.05f, t);
            k.Thing("clay spade", Box(foot, 0.04f, 0.035f, t), YardIron, 0.8f);
            k.Line("clay spade haft", foot, Tn(foot, 0.04f, -0.14f, t), Timber, 1.8f);
            k.Thing("clay spade grip", Box(Tn(foot, 0.045f, -0.15f, t), 0.05f, 0.016f, t), TimberDark, 0.6f);
            for (int i = 0; i < 4; i++)
            {
                Vector2 b = l.P(-0.55f + ((i % 2) * 0.32f), 0.55f + ((i / 2) * 0.22f));
                k.Thing("cut clay", Box(b, 0.075f, 0.055f, t + (Hash01(seed, i, 71) * 0.3f)), ClayWet, 0.8f);
                k.Fill("cut clay sheen", Box(b + new Vector2(-0.01f, -0.01f), 0.04f, 0.018f, t), ClaySheen with { A = 0.8f });
            }

            k.Thing("clay plank", Box(Tn(cut, 0.1f * rl, 0f, t), 0.05f, rs * 1.3f, t), PlankColour, 0.7f);
        }
    }

    /// <summary>
    /// ⭐ The kiln's yard (§2.4): the kiln itself — a squat round brick dome, its courses ringed, the firing mouth dark on the door's side and
    /// glowing while it fires, the vent in its crown (<see cref="KilnVent"/>, where the smoke rises); the wood for its fire stacked by the
    /// mouth while it fires; green bricks set in a hack to dry; what it has fired stacked — red bricks, or roof tiles in rows — by what it is
    /// making now.
    /// </summary>
    private static void KilnYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed, new Color("#b59a78"));
        float r = Mathf.Min(l.YardLong, l.YardShort) * 0.8f;
        Vector2 at = l.P(0f, -0.42f);
        k.Shade("kiln shadow", Oval(at, r * 1.05f, r * 1.05f, 0f, 20), 0.8f);
        k.Thing("kiln", Oval(at, r, r, 0f, 22), KilnBrick, 1f);
        foreach (float ring in new[] { 0.78f, 0.55f })
        {
            k.Pieces.Add(new RoofPiece(RoofPieceKind.Line, "kiln course", k.On(Oval(at, r * ring, r * ring, 0f, 18)), BrickBurnt with { A = 0.8f }, Closed: true));
        }

        var joints = new List<Vector2>();
        for (int i = 0; i < 14; i++)
        {
            float a = (i + (0.5f * (i & 1))) * Mathf.Tau / 14f;
            Vector2 way = new(Mathf.Cos(a), Mathf.Sin(a));
            joints.Add(at + (way * r * ((i & 1) == 0 ? 0.55f : 0.78f)));
            joints.Add(at + (way * r * ((i & 1) == 0 ? 0.78f : 0.97f)));
        }

        k.Strokes("kiln joints", joints, BrickBurnt with { A = 0.7f });
        k.Fill("kiln crown", Oval(at, r * 0.32f, r * 0.32f, 0f, 14), BrickRed.Lightened(0.08f));
        Vector2 mouth = Tn(at, -r * 0.92f, 0f, t);
        k.Thing("kiln mouth", Box(mouth, r * 0.36f, r * 0.42f, t), KilnMouth, 0.9f);
        if (s.Working)
        {
            k.Fill("kiln fire", Box(mouth, r * 0.24f, r * 0.28f, t), Ember with { A = 0.9f });
            Firewood(k, "kiln wood", l.P(0.5f, 0.78f), t + (Mathf.Pi / 2f), 0.26f, 3);
        }

        // The vent: a flue, as a chimney's mouth is, so A139's smoke rises from it while the kiln is lit (<see cref="FluesOf"/>).
        k.Pieces.Add(new RoofPiece(RoofPieceKind.Fill, KilnVent, k.On(Oval(at, r * 0.14f, r * 0.14f, 0f, 10)), ChimneyFlue));

        // Green bricks in a hack, drying: two rows of pale unfired bricks on edge.
        for (int row = 0; row < 2; row++)
        {
            for (int i = 0; i < 4; i++)
            {
                k.Thing("green brick", Box(l.P(-0.6f + (i * 0.4f), 0.2f + (row * 0.17f)), 0.045f, 0.075f, t), BrickGreen, 0.75f);
            }
        }

        // What it has fired, stacked by the gate: tiles in rows when it makes roof tiles, else bricks in a square stack.
        Vector2 stack = l.P(-0.45f, 0.78f);
        if (s.Stock2 == MakingSecond)
        {
            TileStack(k, stack, t, s.Working ? 4 : 2);
        }
        else
        {
            BrickStack(k, stack, t, s.Working ? 4 : 2);
        }
    }

    /// <summary>The kiln's vent in its crown — a flue, as a chimney's mouth is (A139's smoke rises from it).</summary>
    internal const string KilnVent = "kiln vent";

    // ------------------------------------------------------------------ the things

    /// <summary>Sawn planks stacked on two bearers, <paramref name="layers"/> deep — the top layer laid, its board ends pale.</summary>
    private static void SawnStack(YardKit k, Vector2 at, float turn, int layers)
    {
        const float length = 0.52f;
        float depth = 0.05f * 4f;
        k.Shade("sawn stack shadow", Box(at, length, depth, turn), 0.3f + (layers * 0.1f));
        foreach (float b in new[] { -0.18f, 0.18f })
        {
            k.Fill("sawn stack bearer", Box(Tn(at, b, 0f, turn), 0.04f, depth + 0.04f, turn), TimberDark);
        }

        for (int i = 0; i < 4; i++)
        {
            Vector2 p = Tn(at, 0f, (i - 1.5f) * 0.05f, turn);
            k.Thing("sawn plank", Box(p, length, 0.045f, turn), layers > 2 && (i & 1) == 0 ? SawnWood : SawnWood.Darkened(0.06f), 0.7f);
            k.Fill("sawn plank end", Box(Tn(p, length / 2f, 0f, turn), 0.016f, 0.04f, turn), SawnEnd);
        }

        if (layers > 2)
        {
            k.Line("sawn stack sticker", Tn(at, -0.12f, -depth / 2f, turn), Tn(at, -0.12f, depth / 2f, turn), TimberDark with { A = 0.7f }, 1.4f);
            k.Line("sawn stack sticker", Tn(at, 0.12f, -depth / 2f, turn), Tn(at, 0.12f, depth / 2f, turn), TimberDark with { A = 0.7f }, 1.4f);
        }
    }

    /// <summary>Dressed blocks stacked square, pale, a tooled line across each — <paramref name="count"/> of them.</summary>
    private static void BlockStack(YardKit k, Vector2 at, float turn, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 p = Tn(at, ((i % 3) - 1) * 0.1f, ((i / 3) - 0.5f) * 0.09f, turn);
            k.Shade("block shadow", Box(p, 0.09f, 0.08f, turn), 0.4f);
            k.Thing("dressed block", Box(p, 0.085f, 0.075f, turn), Dressed, 0.85f);
            k.Line("dressed block tooling", Tn(p, -0.03f, -0.02f, turn), Tn(p, 0.03f, -0.02f, turn), DressedShade, 1f);
        }
    }

    /// <summary>Slates stood on edge in a rack — thin dark blue-grey leaves, their edges catching the light — <paramref name="count"/> of them.</summary>
    private static void SlateRack(YardKit k, Vector2 at, float turn, int count)
    {
        float half = (count - 1) * 0.018f;
        k.Fill("slate rack", Box(at, (half * 2f) + 0.06f, 0.15f, turn), TimberDark with { A = 0.6f });
        for (int i = 0; i < count; i++)
        {
            Vector2 p = Tn(at, -half + (i * 0.036f), 0f, turn);
            k.Thing("slate", Box(p, 0.022f, 0.13f, turn), SlateGrey, 0.75f);
            k.Line("slate edge", Tn(p, 0.009f, -0.06f, turn), Tn(p, 0.009f, 0.06f, turn), SlateEdge, 1f);
        }
    }

    /// <summary>Fired bricks stacked in a square hack, red, their courses lined — <paramref name="levels"/> fuller with each.</summary>
    private static void BrickStack(YardKit k, Vector2 at, float turn, int levels)
    {
        float s = 0.1f + (levels * 0.02f);
        k.Shade("brick stack shadow", Box(at, s, s, turn), 0.3f + (levels * 0.12f));
        k.Thing("brick stack", Box(at, s, s, turn), BrickRed, 0.9f);
        var courses = new List<Vector2>();
        for (int i = 1; i < 4; i++)
        {
            float y = (-s / 2f) + (i * s / 4f);
            courses.Add(Tn(at, -s / 2f, y, turn));
            courses.Add(Tn(at, s / 2f, y, turn));
            float x = ((i & 1) == 0 ? -0.25f : 0.25f) * s;
            courses.Add(Tn(at, x, y - (s / 4f), turn));
            courses.Add(Tn(at, x, y, turn));
        }

        k.Strokes("brick courses", courses, BrickBurnt with { A = 0.85f });
    }

    /// <summary>Roof tiles stacked in rows on edge — each row a run of curved orange tiles, the curve's light side catching — <paramref name="rows"/>.</summary>
    private static void TileStack(YardKit k, Vector2 at, float turn, int rows)
    {
        for (int row = 0; row < rows; row++)
        {
            Vector2 c = Tn(at, 0f, (row - ((rows - 1) / 2f)) * 0.05f, turn);
            k.Thing("tile row", Box(c, 0.2f, 0.042f, turn), TileRed, 0.75f);
            var curves = new List<Vector2>();
            for (int i = 0; i < 5; i++)
            {
                float x = -0.08f + (i * 0.04f);
                curves.Add(Tn(c, x - 0.012f, 0.012f, turn));
                curves.Add(Tn(c, x, -0.014f, turn));
            }

            k.Strokes("tile curves", curves, TileLight, 0f, 1.2f);
        }
    }
}
