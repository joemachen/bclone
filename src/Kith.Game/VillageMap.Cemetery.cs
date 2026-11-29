using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ W4's view (`specs/cemetery.md §5.2–§6.3`, step 7, D912) — a cemetery drawn as fenced, mown ground with its graves, not as a roofed
/// building; and the dead who wait for a grave, small and plain under a cloth. ⏳ Stand-ins drawn in code until the art lane's pictures
/// land (§11, `Main.UiIconsProbe.ArtAwaited`). ⚠️ Cozy, never grim: Joe's eyes before it ships.
/// </summary>
public partial class VillageMap
{
    private static readonly Color CemeteryGrass = new("#a7b682");
    private static readonly Color CemeteryRough = new("#8fa069");
    private static readonly Color CemeteryWild = new("#748a55");
    private static readonly Color CemeteryTuft = new("#5f7444");
    private static readonly Color Headstone = new("#c9c4b8");
    private static readonly Color FreshEarth = new("#a98d68");
    private static readonly Color Shroud = new("#ece4d0");

    // ⭐ The art lane's pictures (A287, `cemetery-art.md`; Joe: "All as recommended" — the hedge, three stone shapes, plain linen).
    private static readonly Color Hedge = new("#4e683a"), HedgeLight = new("#5f7a44"), HedgeDark = new("#44592f");
    private static readonly Color GraveGrass = new("#8ea468"), GraveGrassLight = new("#9fb878"), FreshEarthLight = new("#b2926c");
    private static readonly Color StoneShade = new("#96928a"), WornLine = new("#b0a078"), LychRoof = new("#8a6042"),
        LychRoofShade = new("#70503a"), LychPost = new("#6e5034"), ShroudFold = new("#c8bea8");

    // ⭐ A355 — the yard through the year and as it is let go (`cemetery-art.md §6`; Joe: "All as recommended", A353). The ground by the
    // season on screen — spring, summer (W4's own grass), autumn, winter — and darkened by its wear as W4's colours step it: worn W4's
    // rough, wild W4's wild, overgrown now a step between them (both were W4's wild).
    private static readonly Color[] CemeterySeasonGround = { new("#a6be76"), CemeteryGrass, new("#b0b074"), new("#a0aa86") };
    private static readonly Color HedgeSpring = new("#6f8c4c"), HedgeRusset = new("#9a6a3c"), MossOnStone = new("#6a8040");
    private static readonly Color LongGrass = new("#7c9050"), Seedhead = new("#d6c68c"), Daisy = new("#f4f2ea"), Primrose = new("#f0e286"),
        Daffodil = new("#eec434"), Stem = new("#58783e");
    private static readonly Color[] Wildflowers = { new("#f4f2ea"), new("#eece4a"), new("#cc463c"), new("#7088d6"), new("#dc82b6") };
    private static readonly Color[] FallenLeaves = { new("#c4783a"), new("#ac5e2e"), new("#d6a046"), new("#965232") };

    // ⭐ A355 — the snow as the land has it: a white yard, the mounds soft humps with a blue shadow, a cap on every stone, the hedge's
    // tops dusted, a trodden path up the worn line and off it to the graves; the lychgate's roof bare, as every roof is.
    private static readonly Color SnowLying = new("#e9e7e0"), SnowBright = new("#f8f7f3"), SnowShade = new("#bcc7d7"), SnowTrodden = new("#b4bcc4");

    /// <summary>The ground at this season (0 spring … 3 winter) and wear (0 sound … 3 wild): the season's, darkened as W4's wear steps it.</summary>
    internal static Color CemeteryGroundOf(int season, int wear)
    {
        Color ground = CemeterySeasonGround[Math.Clamp(season, 0, 3)];
        Color step = Math.Clamp(wear, 0, 3) switch
        {
            0 => CemeteryGrass,
            1 => CemeteryRough,
            2 => CemeteryRough.Lerp(CemeteryWild, 0.5f),
            _ => CemeteryWild,
        };
        return new Color(ground.R + step.R - CemeteryGrass.R, ground.G + step.G - CemeteryGrass.G, ground.B + step.B - CemeteryGrass.B);
    }

    /// <summary>
    /// ⭐ A355: how much of a cemetery's snowed yard shows at the snow lying now (0 none … 1 the winter whole) — as white as the land
    /// round it, level ground at its height: the terrain shader's own frost, then its drift at the snow line (`valley_terrain.gdshader`,
    /// the look's values; <paramref name="rise"/> its ground's share of the valley's span, 0 low … 1 high — the high ground whitens
    /// first). So the yard is barely dusted while the land beside it is, and white when it is, never first.
    /// </summary>
    internal static float CemeterySnowShown(float lying, float rise, ValleyWatercolourLook look)
    {
        if (lying <= 0f)
        {
            return 0f;
        }

        float frost = Mathf.SmoothStep(0f, look.SnowDust.X, lying) * (look.SnowDust.Y + (0.5f * look.SnowDust.Z));
        float line = 0.5f - (look.SnowLand.X * (Mathf.Clamp(rise, 0f, 1f) - 0.5f));
        float above = (lying * look.SnowPeak * look.SnowDriftGain.X) - look.SnowDriftGain.Y - line;
        float drift = Mathf.SmoothStep(-look.SnowDrift.W, look.SnowDrift.W, above);
        return Mathf.Clamp(Mathf.Max(frost, drift), 0f, 1f);
    }

    /// <summary>
    /// ⭐ A355: a cemetery's yard under the snow, laid beside its roof as the lamps are (<see cref="LampsOf"/>) — only in autumn and winter,
    /// the year's snow window — and drawn over it at <see cref="CemeterySnowShown"/>; nothing for any other building.
    /// </summary>
    internal static List<RoofPiece> SnowedYardOf(RoofSignature s)
    {
        var pieces = new List<RoofPiece>();
        if (s.Look.Form == RoofForm.Cemetery && s.Yard.Season >= (byte)Season.Fall)
        {
            Cemetery(pieces, new RoofFrame(s.At, s.Facing, 1f), s.Wide / 2f, s.Deep / 2f, s.Yard, s.Seed, snowed: true);
        }

        return pieces;
    }

    /// <summary>The lychgate's opening, tiles; the hedge is open this wide on the front edge.</summary>
    internal const float LychgateWide = 0.7f;

    /// <summary>A grave's stone by its place (§2): a round-topped tablet, a cross, a rough slab — so a row is not a stamp.</summary>
    internal static int StoneShapeOf(int place) => ((place * 7) + 3) % 3;

    /// <summary>A cemetery's grave pattern, kept between frames: laid again only when somebody is buried or a year turns (CLAUDE.md).</summary>
    private readonly Dictionary<int, (long Key, string Graves)> _gravePatterns = new();

    /// <summary>
    /// A cemetery's yard: its wear (0 sound … 3 wild) and one letter a place — <c>.</c> free, <c>f</c> fresh (buried this year),
    /// <c>s</c> a stone — in the sim's own order (row by row from the gate, `cemetery.md §5.2`).
    /// </summary>
    private YardState CemeteryYardOf(SimWorld world, Workplace cemetery)
    {
        int year = world.Clock.Year;
        long key = ((long)world.GraveGeneration << 20) ^ year;
        if (!_gravePatterns.TryGetValue(cemetery.Id, out (long Key, string Graves) held) || held.Key != key)
        {
            IReadOnlyList<int> places = world.GravesLaidIn(cemetery);
            ulong aYear = (ulong)world.Config.TicksPerYear;
            var letters = new char[places.Count];
            for (int i = 0; i < places.Count; i++)
            {
                letters[i] = places[i] == 0 ? '.'
                    : world.FindVillager(places[i]) is { BuriedAtTick: ulong at } && world.Tick - at < aYear ? 'f' : 's';
            }

            held = (key, new string(letters));
            _gravePatterns[cemetery.Id] = held;
        }

        byte wear = world.ConditionOf(cemetery) switch
        {
            Condition.Sound => 0,
            Condition.Worn => 1,
            Condition.Failing => 2,
            _ => 3,
        };

        // ⭐ A355: the season on screen (the title's shown season too) — the yard is laid again once a season, never for the snow.
        return new YardState(Stock: wear, Graves: held.Graves, GravesWide: (byte)Math.Clamp(cemetery.ExtentWidth, 1, 255), Season: (byte)SeasonOnScreen(world));
    }

    /// <summary>
    /// The cemetery's pieces, in its own frame (A287, `cemetery-art.md §2`, as Joe picked it): mown ground (W4's colours as it wears,
    /// and its tufts), a worn line from the gate; the graves — a long low mound, fresh earth its first year and grassed after, with its
    /// stone standing up at its head as the people do; a low hedge round it, open at the front for the lychgate.
    /// ⭐ A355 (`cemetery-art.md §6`): the season's ground and its touches (primroses and a daffodil at the stones in spring, daisies,
    /// autumn's leaves under the hedge and its russet tips, winter's darker hedge); four wears told apart — sound mown, worn its stripes
    /// gone and dandelions, overgrown long grass, seedheads and moss on the stones, wild a meadow (tall grass, wildflowers, a shaggy
    /// hedge, the stones leaning a little) — every stone drawn at every wear. <paramref name="snowed"/>: the same yard under the snow,
    /// for <see cref="SnowedYardOf"/>.
    /// </summary>
    private static void Cemetery(List<RoofPiece> pieces, RoofFrame frame, float hw, float hd, YardState yard, int seed, bool snowed = false)
    {
        var kit = new YardKit(pieces, frame);
        int wear = Math.Clamp((int)yard.Stock, 0, 3);
        int season = Math.Clamp((int)yard.Season, 0, 3);
        float area = 4f * hw * hd;
        string graves = yard.Graves ?? string.Empty;
        int wide = Math.Max(1, (int)yard.GravesWide);
        int rows = Math.Max(1, (graves.Length + wide - 1) / wide);
        float cw = 2f * hw / wide;
        float ch = 2f * hd / rows;
        Vector2 HeadOf(int k)
        {
            int row = k / wide, col = k % wide;
            float aside = wide > 2 ? (col < wide / 2 ? -0.07f : 0.07f) * cw : 0f;
            return new Vector2(-hw + ((col + 0.5f) * cw) + aside, hd - ((row + 0.5f) * ch) - (ch * 0.3f));
        }

        // Anywhere in the yard, a little in from the hedge, by the seed.
        Vector2 Somewhere(int i, int salt) =>
            new(((Hash01(seed, i, salt) * 1.84f) - 0.92f) * hw, ((Hash01(seed, i, salt + 1) * 1.84f) - 0.92f) * hd);

        if (snowed)
        {
            kit.Fill("snow ground", Box(Vector2.Zero, 2f * hw, 2f * hd, 0f), SnowLying);
            int drifts = Math.Max(4, Mathf.RoundToInt(area * 0.4f));
            for (int i = 0; i < drifts; i++)
            {
                kit.Fill("snow drift", Blob(Somewhere(i, 81), 0.35f, 0.2f, Hash01(seed, i, 83) * Mathf.Pi, seed + i, 0.2f, 12), SnowShade with { A = 0.12f });
            }

            // The worn line trodden through it, footprints along it, and a path off it to each grave the family comes to.
            kit.Fill("snow path", Box(new Vector2(0f, hd * 0.08f), 0.11f, 2f * hd * 0.84f, 0f), SnowTrodden with { A = 0.55f });
            float side = -1f;
            for (float y = hd - 0.1f; y > -hd * 0.76f; y -= 0.1f)
            {
                kit.Fill("snow path", Oval(new Vector2(0.025f * side, y), 0.018f, 0.026f, 0f, 6), SnowShade with { A = 0.7f });
                side = -side;
            }

            for (int k = 0; k < graves.Length; k++)
            {
                if (graves[k] != '.')
                {
                    Vector2 by = HeadOf(k) + new Vector2(0f, 0.36f);
                    float from = Mathf.Sign(by.X) * 0.05f, to = by.X - (Mathf.Sign(by.X) * 0.16f);
                    if (Mathf.Abs(to) > Mathf.Abs(from))
                    {
                        kit.Fill("snow path", Box(new Vector2((from + to) / 2f, by.Y), Mathf.Abs(to - from), 0.07f, 0f), SnowTrodden with { A = 0.35f });
                    }
                }
            }
        }
        else
        {
            kit.Fill("ground", Box(Vector2.Zero, 2f * hw, 2f * hd, 0f), CemeteryGroundOf(season, wear));

            // Mown in stripes while it is kept; the worn line from the gate up the middle, where the mourners walk — fading as it grows over.
            if (wear == 0)
            {
                float mown = season switch { 0 => 0.06f, 1 => 0.05f, 2 => 0.035f, _ => 0.02f };
                for (float x = -hw + 0.1f; x < hw; x += 0.42f)
                {
                    kit.Fill("mown", Box(new Vector2(x, 0f), 0.18f, 2f * hd, 0f), Colors.White with { A = mown });
                }
            }

            float worn = wear switch { 0 => 0.45f, 1 => 0.38f, 2 => 0.22f, _ => 0.1f };
            kit.Fill("worn line", Box(new Vector2(0f, hd * 0.08f), 0.12f, 2f * hd * 0.84f, 0f), WornLine with { A = worn });

            // Neglect shows as tufts, more the longer it goes untended — no grave is ever lost under them.
            uint h = (uint)seed * 2654435761u;
            for (int i = 0; i < wear * 7; i++)
            {
                h = (h * 1103515245u) + 12345u;
                float x = (((h >> 8) & 1023) / 1023f * 1.8f - 0.9f) * hw;
                h = (h * 1103515245u) + 12345u;
                float y = (((h >> 8) & 1023) / 1023f * 1.8f - 0.9f) * hd;
                kit.Fill("tuft", Box(new Vector2(x, y), 0.14f, 0.09f, 0.4f), CemeteryTuft with { A = 0.8f });
            }

            // The season's own touches, on the grass.
            void Flowers(string part, int count, int salt, float r, params Color[] colours)
            {
                for (int i = 0; i < count; i++)
                {
                    kit.Fill(part, Oval(Somewhere(i, salt), r, r, 0f, 6), colours[(int)(Hash01(seed, i, salt + 2) * colours.Length) % colours.Length]);
                }
            }

            if (season == 0)
            {
                Flowers("daisy", Mathf.RoundToInt(area * 0.6f), 101, 0.016f, Daisy);
            }
            else if (season == 1)
            {
                Flowers("daisy", Mathf.RoundToInt(area * 1.0f), 101, 0.015f, Daisy);
            }
            else if (season == 2)
            {
                // Leaves blown in under the hedge, along its inner edge, and a few loose on the grass.
                int leaves = Mathf.RoundToInt((hw + hd) * 7f);
                for (int i = 0; i < leaves; i++)
                {
                    float u = Hash01(seed, i, 111), v = Hash01(seed, i, 112);
                    Vector2 at = (i % 4) switch
                    {
                        0 => new Vector2(-hw + 0.13f + (v * 0.1f), ((u * 2f) - 1f) * hd * 0.95f),
                        1 => new Vector2(hw - 0.13f - (v * 0.1f), ((u * 2f) - 1f) * hd * 0.95f),
                        2 => new Vector2(((u * 2f) - 1f) * hw * 0.95f, -hd + 0.13f + (v * 0.1f)),
                        _ => Somewhere(i, 113),
                    };
                    kit.Fill("leaf", Box(at, 0.045f, 0.024f, Hash01(seed, i, 114) * Mathf.Pi), FallenLeaves[i % FallenLeaves.Length] with { A = 0.92f });
                }
            }

            // The wear beyond W4's tufts: long grass (blades standing up on screen), seedheads, dandelions, and wild a meadow.
            int clumps = wear switch { 1 => Mathf.RoundToInt(area * 1.1f), 2 => Mathf.RoundToInt(area * 4f), 3 => Mathf.RoundToInt(area * 8.5f), _ => 0 };
            float tall = wear switch { 1 => 0.07f, 2 => 0.095f, _ => 0.125f };
            Color blade = wear == 3 ? LongGrass.Lightened(0.15f) : LongGrass;
            Grass(kit, clumps, tall, blade, wear >= 2 ? (wear == 3 ? 0.8f : 0.5f) : 0f, seed, Somewhere);
            if (wear == 1)
            {
                Flowers("dandelion", Mathf.RoundToInt(area * 0.5f), 121, 0.018f, Daffodil);
            }
            else if (wear == 2)
            {
                Flowers("dandelion", Mathf.RoundToInt(area * 1.0f), 121, 0.019f, Daffodil, Daisy);
            }
            else if (wear == 3)
            {
                Flowers("wildflower", Mathf.RoundToInt(area * 4f), 131, 0.026f, Wildflowers);
            }
        }

        // The graves, the back row first so a nearer stone stands in front of a further one; the worn line left clear.
        for (int row = rows - 1; row >= 0; row--)
        {
            for (int col = 0; col < wide; col++)
            {
                int k = (row * wide) + col;
                if (k >= graves.Length || graves[k] == '.')
                {
                    continue;
                }

                Grave(kit, HeadOf(k), graves[k] == 'f', StoneShapeOf(k), wear, snowed, season == 0 && !snowed, k, seed);
            }
        }

        if (snowed && wear >= 2)
        {
            // The long grass still pokes through the snow — fewer, duller.
            Grass(kit, Mathf.RoundToInt(area * (wear == 3 ? 2.5f : 1.2f)), wear == 3 ? 0.11f : 0.085f, LongGrass.Darkened(0.1f), 0f, seed + 7, Somewhere);
        }

        HedgeRound(kit, hw, hd, seed, season, wear, snowed);
        Lychgate(kit, new Vector2(0f, hd));
    }

    /// <summary>Clumps of long grass, three blades each standing up on screen (`cemetery-art.md §6`), one pen piece; seedheads on some.</summary>
    private static void Grass(YardKit kit, int clumps, float tall, Color colour, float seedheads, int seed, Func<int, int, Vector2> somewhere)
    {
        if (clumps <= 0)
        {
            return;
        }

        var blades = new List<Vector2>(clumps * 6);
        for (int i = 0; i < clumps; i++)
        {
            Vector2 at = somewhere(i, 141);
            for (int b = 0; b < 3; b++)
            {
                Vector2 foot = at + kit.Frame.Local(new Vector2((b - 1) * 0.016f, 0f));
                float lean = (Hash01(seed, (i * 3) + b, 143) - 0.5f) * 0.06f;
                float up = tall * (0.6f + (0.4f * Hash01(seed, (i * 3) + b, 144)));
                blades.Add(foot);
                blades.Add(foot + kit.Frame.Local(new Vector2(lean, -up)));
            }

            if (seedheads > 0f && Hash01(seed, i, 145) < seedheads)
            {
                kit.Fill("seedhead", Box(at + kit.Frame.Local(new Vector2(0f, -tall)), 0.026f, 0.026f, 0.8f), Seedhead);
            }
        }

        kit.Strokes("long grass", blades, colour with { A = 0.9f }, 0f, 1f);
    }

    /// <summary>
    /// One grave: the mound before the stone (in the cemetery's frame), the stone standing up on screen at its head. ⭐ A355: moss on the
    /// stone once it is overgrown, leaning a little when it is wild; primroses at its foot in spring (a daffodil at every other); under
    /// the snow the mound a soft hump with a blue shadow and the stone capped.
    /// </summary>
    private static void Grave(YardKit kit, Vector2 head, bool fresh, int shape, int wear, bool snowed, bool spring, int place, int seed)
    {
        Vector2 middle = head + new Vector2(0f, 0.36f);
        Vector2[] mound = Oval(middle, 0.135f, 0.32f, 0f, 16);
        kit.Shade("grave shadow", mound, 0.3f);
        if (snowed)
        {
            kit.Thing("snow mound", mound, SnowLying, 0.15f);
            kit.Fill("snow shade", Oval(middle + kit.Frame.Local(new Vector2(0.035f, 0.05f)), 0.1f, 0.27f, 0f, 14), SnowShade with { A = 0.55f });
            kit.Fill("snow light", Oval(middle + kit.Frame.Local(new Vector2(-0.03f, -0.03f)), 0.075f, 0.22f, 0f, 12), SnowBright);
        }
        else if (fresh)
        {
            kit.Thing("mound", mound, FreshEarth, 0.5f);
            kit.Fill("mound light", Oval(middle + new Vector2(-0.04f, -0.03f), 0.07f, 0.2f, 0f, 12), FreshEarthLight);
        }
        else
        {
            kit.Thing("grassed mound", mound, GraveGrass, 0.18f);
            kit.Fill("mound light", Oval(middle + new Vector2(-0.04f, -0.03f), 0.07f, 0.2f, 0f, 12), GraveGrassLight);
        }

        // The stone: built in screen directions (tiles; up is negative), so it stands up whichever way the cemetery faces — and, wild,
        // leaning a little (its top out by `lean`, this way or that by its place).
        float lean = wear == 3 ? (place % 2 == 0 ? -0.03f : 0.03f) : 0f;
        Vector2[] Up(params Vector2[] screen)
        {
            var local = new Vector2[screen.Length];
            for (int i = 0; i < screen.Length; i++)
            {
                Vector2 s = screen[i];
                local[i] = head + kit.Frame.Local(new Vector2(s.X + (lean * Mathf.Max(0f, -s.Y) / 0.3f), s.Y));
            }

            return local;
        }

        Vector2[] UpOval(Vector2 c, float rx, float ry)
        {
            var screen = new Vector2[8];
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.Tau / 8f;
                screen[i] = c + new Vector2(rx * Mathf.Cos(a), ry * Mathf.Sin(a));
            }

            return Up(screen);
        }

        if (snowed)
        {
            kit.Fill("snow shade", Up(new Vector2(-0.07f, 0f), new Vector2(0.1f, 0f), new Vector2(0.21f, 0.075f), new Vector2(0.04f, 0.075f)), SnowShade with { A = 0.75f });
        }
        else
        {
            kit.Shade("stone shadow", Up(new Vector2(-0.1f, -0.02f), new Vector2(0.1f, -0.02f), new Vector2(0.1f, 0.03f), new Vector2(-0.1f, 0.03f)), 0.5f);
        }

        var caps = new List<(Vector2 At, float Rx)>();
        switch (shape)
        {
            case 0: // a round-topped tablet
            {
                const float w = 0.16f, tall = 0.31f;
                var outline = new List<Vector2> { new(-w / 2, 0f) };
                for (int i = 0; i <= 8; i++)
                {
                    float a = Mathf.Pi + (i * Mathf.Pi / 8f);
                    outline.Add(new Vector2(Mathf.Cos(a) * w / 2f, -tall + (w / 2f) + (Mathf.Sin(a) * w / 2f)));
                }

                outline.Add(new Vector2(w / 2, 0f));
                kit.Thing("stone", Up(outline.ToArray()), Headstone, 0.85f);
                kit.Line("stone line", Up(new Vector2(-w * 0.34f, -tall * 0.55f))[0], Up(new Vector2(w * 0.34f, -tall * 0.55f))[0], StoneShade, 1f);
                caps.Add((new Vector2(0f, -tall + 0.01f), w * 0.5f));
                break;
            }

            case 1: // a cross
                kit.Thing("stone", Up(new Vector2(-0.062f, 0f), new Vector2(0.062f, 0f), new Vector2(0.062f, -0.36f), new Vector2(-0.062f, -0.36f)), Headstone, 0.85f);
                kit.Thing("stone arm", Up(new Vector2(-0.155f, -0.29f), new Vector2(0.155f, -0.29f), new Vector2(0.155f, -0.225f), new Vector2(-0.155f, -0.225f)), Headstone, 0.85f);
                caps.Add((new Vector2(0f, -0.355f), 0.07f));
                caps.Add((new Vector2(-0.105f, -0.29f), 0.055f));
                caps.Add((new Vector2(0.105f, -0.29f), 0.055f));
                break;

            default: // a rough slab
                kit.Thing("stone", Up(new Vector2(-0.115f, 0f), new Vector2(-0.1f, -0.25f), new Vector2(-0.015f, -0.28f), new Vector2(0.1f, -0.235f), new Vector2(0.115f, 0f)), new Color("#bab6aa"), 0.85f);
                kit.Line("stone line", Up(new Vector2(-0.06f, -0.17f))[0], Up(new Vector2(0.04f, -0.19f))[0], StoneShade, 1f);
                caps.Add((new Vector2(-0.01f, -0.265f), 0.1f));
                break;
        }

        // Moss on the stone's foot once the cemetery is overgrown — more when it is wild.
        if (wear >= 2)
        {
            int moss = wear == 3 ? 6 : 3;
            for (int i = 0; i < moss; i++)
            {
                var at = new Vector2((Hash01(seed, (place * 8) + i, 151) - 0.5f) * 0.12f, -0.02f - (Hash01(seed, (place * 8) + i, 152) * 0.12f));
                kit.Fill("moss", UpOval(at, 0.022f, 0.016f), MossOnStone with { A = 0.85f });
            }
        }

        if (snowed)
        {
            foreach ((Vector2 at, float rx) in caps)
            {
                kit.Thing("snow cap", UpOval(at, rx + 0.012f, 0.03f), SnowBright, 0.35f);
            }
        }

        if (spring && wear < 2)
        {
            // Primroses at the stone's foot, and a daffodil at every other grave.
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector2(-0.12f + (i * 0.075f) + ((Hash01(seed, (place * 4) + i, 161) - 0.5f) * 0.03f), 0.03f + (Hash01(seed, (place * 4) + i, 162) * 0.05f));
                kit.Fill("primrose", UpOval(at, 0.022f, 0.02f), Primrose);
            }

            if (place % 2 == 0)
            {
                kit.Line("daffodil", Up(new Vector2(0.13f, 0.06f))[0], Up(new Vector2(0.135f, -0.03f))[0], Stem, 1f);
                kit.Fill("daffodil", UpOval(new Vector2(0.135f, -0.04f), 0.026f, 0.024f), Daffodil);
            }
        }
    }

    /// <summary>
    /// The low hedge round the cemetery: a dark band, rounded clumps along it, open on the front edge for the lychgate. ⭐ A355: its tips
    /// by the season (spring's fresh, autumn's russet, winter darker); grown shaggy and out of line when wild; its tops dusted under snow.
    /// </summary>
    private static void HedgeRound(YardKit kit, float hw, float hd, int seed, int season, int wear, bool snowed)
    {
        const float thick = 0.17f;
        float gate = LychgateWide / 2f;
        float shag = wear == 3 ? 1f : 0f;
        (Vector2 From, Vector2 To)[] runs =
        {
            (new Vector2(-hw, -hd), new Vector2(hw, -hd)),
            (new Vector2(-hw, -hd), new Vector2(-hw, hd)),
            (new Vector2(hw, -hd), new Vector2(hw, hd)),
            (new Vector2(-hw, hd), new Vector2(-gate, hd)),
            (new Vector2(gate, hd), new Vector2(hw, hd)),
        };
        Color Seasoned(Color c) => season == 3 || snowed ? c.Darkened(0.15f) : c;
        int n = 0;
        foreach ((Vector2 from, Vector2 to) in runs)
        {
            Vector2 along = to - from;
            float length = along.Length();
            Vector2 middle = (from + to) / 2f;
            Vector2 inward = -middle.Normalized() * (thick * 0.5f);
            Vector2 inset = new Vector2(Mathf.Abs(along.X) > Mathf.Abs(along.Y) ? 0f : inward.X, Mathf.Abs(along.X) > Mathf.Abs(along.Y) ? inward.Y : 0f);
            float turn = along.Angle();
            kit.Fill("hedge", Box(middle + inset, length + thick, thick, turn), Seasoned(HedgeDark));
            int clumps = Math.Max(2, Mathf.RoundToInt(length / 0.17f));
            for (int i = 0; i <= clumps; i++)
            {
                Vector2 grown = shag * 0.06f * new Vector2(Hash01(seed, n, 64) - 0.5f, Hash01(seed, n, 65) - 0.5f);
                Vector2 at = from + (along * (i / (float)clumps)) + inset + grown;
                float r = thick * (0.55f + (0.2f * Hash01(seed, n, 61)) + (shag * 0.3f * Hash01(seed, n, 66)));
                bool light = Hash01(seed, n, 62) >= 0.5f;
                Color c = !light ? Hedge
                    : season == 0 && !snowed ? HedgeSpring
                    : season == 2 && !snowed && Hash01(seed, n, 63) < 0.35f ? HedgeRusset
                    : HedgeLight;
                kit.Fill("hedge", Blob(at, r, r, 0f, seed + n, 0.18f + (shag * 0.2f), 10), Seasoned(c));
                if (shag > 0f && Hash01(seed, n, 67) < 0.45f)
                {
                    // A sprig grown out of line.
                    float a = Hash01(seed, n, 68) * Mathf.Tau;
                    kit.Line("hedge sprig", at, at + (new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 1.7f), Hedge, 1f);
                }

                if (snowed)
                {
                    kit.Fill("snow dust", Blob(at + kit.Frame.Local(new Vector2(-0.25f, -0.3f) * r), r * 0.48f, r * 0.34f, 0f, seed + n + 5, 0.25f, 8), SnowLying with { A = 0.6f });
                }

                n++;
            }
        }

        kit.Outline("hedge edge", Box(Vector2.Zero, (2f * hw) + 0.04f, (2f * hd) + 0.04f, 0f), 0.35f, 1f);
    }

    /// <summary>The lychgate on the front edge, where the graves begin: two posts and a little shingled roof over the way in.</summary>
    private static void Lychgate(YardKit kit, Vector2 at)
    {
        float half = LychgateWide / 2f;
        foreach (float x in new[] { -half, half })
        {
            kit.Thing("gate post", Box(at + new Vector2(x, 0f), 0.07f, 0.12f, 0f), LychPost, 0.85f);
        }

        Vector2[] roof = Box(at, LychgateWide + 0.24f, 0.3f, 0f);
        kit.Shade("gate shadow", roof, 0.6f);
        kit.Fill("gate", Box(at + new Vector2(0f, -0.075f), LychgateWide + 0.24f, 0.15f, 0f), LychRoof);
        kit.Fill("gate", Box(at + new Vector2(0f, 0.075f), LychgateWide + 0.24f, 0.15f, 0f), LychRoofShade);
        var shingles = new List<Vector2>();
        for (float x = -half - 0.08f; x < half + 0.1f; x += 0.07f)
        {
            shingles.Add(at + new Vector2(x, -0.14f));
            shingles.Add(at + new Vector2(x, 0.14f));
        }

        kit.Strokes("gate", shingles, TimberDark with { A = 0.4f }, 0f, 1f);
        kit.Outline("gate", roof, 0.9f, 1f);
        kit.Line("gate ridge", at + new Vector2(-half - 0.12f, 0f), at + new Vector2(half + 0.12f, 0f), Ink with { A = 0.9f }, 1f);
    }

    /// <summary>
    /// ⭐ The dead who wait for a grave (`cemetery.md §6.3`; Joe's call 4 a) — where they fell, small and plain under a cloth; nothing
    /// drawn for one laid out at home, nor for one in a groundskeeper's arms (drawn with them). Nothing rots and no clock is shown.
    /// </summary>
    private void DrawTheWaitingDead(SimWorld world)
    {
        foreach (int id in world.Unburied)
        {
            if (world.FindVillager(id) is not Villager dead || world.IsBeingCarried(dead) || AtHome(world, dead))
            {
                continue;
            }

            DrawTheCloth(ToScreen(dead.Position), 1f);
        }

        // In a groundskeeper's arms: the same cloth, small, at their side.
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager keeper = world.Villagers[i];
            if (keeper.Alive && keeper.CarryingTheDead != 0)
            {
                DrawTheCloth(DrawnCentre(keeper) + new Vector2(_pixelsPerTile * 0.18f, -_pixelsPerTile * 0.1f), 0.7f);
            }
        }
    }

    private static bool AtHome(SimWorld world, Villager dead) =>
        world.FindHousehold(dead.HouseholdId) is { HasHome: true } && dead.Tile == world.HomePlaceOf(dead);

    /// <summary>
    /// ⭐ The dead waiting, under plain linen (A287, `cemetery-art.md §2`; Joe: "All as recommended" — cozy, never grim): a person's
    /// length, rounded at both ends, a soft shadow, three soft folds.
    /// </summary>
    private void DrawTheCloth(Vector2 at, float scale)
    {
        float w = _pixelsPerTile * 0.55f * scale;
        float h = _pixelsPerTile * 0.22f * scale;
        Vector2[] Stadium(Vector2 c)
        {
            const int n = 10;
            var shape = new Vector2[(2 * n) + 2];
            for (int i = 0; i <= n; i++)
            {
                float a = (Mathf.Pi / 2f) + (i * Mathf.Pi / n);
                shape[i] = c + new Vector2((-w / 2f) + (h / 2f) + (Mathf.Cos(a) * h / 2f), Mathf.Sin(a) * h / 2f);
                shape[n + 1 + i] = c + new Vector2((w / 2f) - (h / 2f) - (Mathf.Cos(a) * h / 2f), -Mathf.Sin(a) * h / 2f);
            }

            return shape;
        }

        DrawColoredPolygon(Stadium(at + new Vector2(h * 0.18f, h * 0.3f)), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.22f)));
        Vector2[] cloth = Stadium(at);
        DrawColoredPolygon(cloth, AtNight(Shroud));
        foreach (float k in new[] { -0.25f, 0.05f, 0.3f })
        {
            DrawArc(at + new Vector2(w * k, 0f), h * 0.42f, -0.9f, 0.9f, 6, AtNight(ShroudFold), Mathf.Max(1f, h * 0.08f), true);
        }

        var ring = new Vector2[cloth.Length + 1];
        cloth.CopyTo(ring, 0);
        ring[^1] = cloth[0];
        DrawPolyline(ring, AtNight(Ink with { A = 0.7f }), 1f, antialiased: true);
    }

    /// <summary>
    /// ⭐ The probe's <c>cemetery:</c> line (W4 step 7, D912) — the view has no tests (D11), so the drawing is posed here: a cemetery is
    /// ground and graves and no roof; a stone a grave, a mound before the first year's; tufts only as it wears; the card's words a
    /// cemetery's, never the builders'.
    /// </summary>
    internal string TheCemeteryHolds()
    {
        try
        {
            var faults = new List<string>();
            RoofLook look = RoofOf(JobKind.Groundskeeper);
            if (look.Form != RoofForm.Cemetery)
            {
                faults.Add($"a groundskeeper's building draws as {look.Form}, not a cemetery");
            }

            List<RoofPiece> Draw(YardState yard) =>
                RoofDrawing(look, new Vector2(10f, 10f), 4f * 0.96f, 5f * 0.96f, 0, Colors.White, 1f, null, new Vector2(10f, 10f), 5, false, yard);
            int Count(List<RoofPiece> pieces, string part) => pieces.Count(p => p.Part == part && p.Kind == RoofPieceKind.Fill);

            List<RoofPiece> kept = Draw(new YardState(Stock: 0, Graves: "sf" + new string('.', 18), GravesWide: 4));
            if (Count(kept, "stone") != 2 || Count(kept, "mound") != 1 || Count(kept, "tuft") != 0)
            {
                faults.Add($"two graves, one fresh, drew {Count(kept, "stone")} stones, {Count(kept, "mound")} mounds and {Count(kept, "tuft")} tufts");
            }

            if (kept.Any(p => p.Kind == RoofPieceKind.Textured) || Count(kept, "hedge") == 0 || Count(kept, "gate") == 0 || kept.Any(p => p.Part == "fence"))
            {
                faults.Add("the cemetery has a roof, or no hedge (A287), or no lychgate, or W4's fence still");
            }

            // ⭐ The stones stand up on screen whichever way the cemetery faces (A287): every stone taller than it is wide, at a
            // quarter turn too; the shapes vary along a row; the grassed mounds are there but are not counted as fresh.
            foreach (ushort facing in new ushort[] { 0, 16384 })
            {
                List<RoofPiece> turned = RoofDrawing(look, new Vector2(10f, 10f), 4f * 0.96f, 5f * 0.96f, facing, Colors.White, 40f, null,
                    new Vector2(10f, 10f), 5, false, new YardState(Stock: 0, Graves: "sss" + new string('.', 17), GravesWide: 4));
                foreach (RoofPiece s in turned.Where(p => p.Part == "stone" && p.Kind == RoofPieceKind.Fill))
                {
                    float tall = s.Points.Max(q => q.Y) - s.Points.Min(q => q.Y), wide = s.Points.Max(q => q.X) - s.Points.Min(q => q.X);
                    if (tall <= wide)
                    {
                        faults.Add($"at facing {facing} a stone lies down ({tall:F1} tall, {wide:F1} wide)");
                        break;
                    }
                }
            }

            int shapes = Enumerable.Range(0, 4).Select(StoneShapeOf).Distinct().Count();
            if (shapes < 3 || Count(kept, "grassed mound") != 1)
            {
                faults.Add($"a row of four stones in {shapes} shapes (want 3); {Count(kept, "grassed mound")} grassed mounds for one old grave (want 1)");
            }

            List<RoofPiece> wild = Draw(new YardState(Stock: 3, Graves: "s" + new string('.', 19), GravesWide: 4));
            if (Count(wild, "tuft") == 0 || Count(wild, "stone") != 1)
            {
                faults.Add($"a wild cemetery drew {Count(wild, "tuft")} tufts and lost its stone ({Count(wild, "stone")})");
            }

            // ⭐ A355 (`cemetery-art.md §6`): the four seasons lay four grounds; the four wears four (overgrown no longer wild's).
            Color GroundOf(List<RoofPiece> pieces) => pieces.First(p => p.Part == "ground" && p.Kind == RoofPieceKind.Fill).Colour;
            int seasons = Enumerable.Range(0, 4).Select(s => GroundOf(Draw(new YardState(Stock: 0, Graves: "s" + new string('.', 19), GravesWide: 4, Season: (byte)s)))).Distinct().Count();
            int wears = Enumerable.Range(0, 4).Select(w => GroundOf(Draw(new YardState(Stock: (byte)w, Graves: "s" + new string('.', 19), GravesWide: 4, Season: 1)))).Distinct().Count();
            if (seasons != 4 || wears != 4)
            {
                faults.Add($"the four seasons lay {seasons} grounds and the four wears {wears} (want 4 and 4)");
            }

            // The snow: its own set, beside the roof (none in the drawing itself, none in spring or summer), drawn at the snow lying.
            RoofSignature Signed(YardState yard) => new(look, new Vector2(10f, 10f), 4f * 0.96f, 5f * 0.96f, 0, Colors.White, false, null, new Vector2(10f, 10f), 5, yard);
            var winter = new YardState(Stock: 0, Graves: "sfss" + new string('.', 16), GravesWide: 4, Season: 3);
            List<RoofPiece> snowed = SnowedYardOf(Signed(winter));
            bool inTheDrawing = Draw(winter).Any(p => p.Part.StartsWith("snow", StringComparison.Ordinal));
            int outOfSeason = SnowedYardOf(Signed(winter with { Season = 0 })).Count + SnowedYardOf(Signed(winter with { Season = 1 })).Count;
            ValleyWatercolourLook land = ValleyWatercolourLook.Current;
            float[] shown = { CemeterySnowShown(0f, 0.5f, land), CemeterySnowShown(0.3f, 0.5f, land), CemeterySnowShown(0.6f, 0.5f, land), CemeterySnowShown(1f, 0.5f, land) };
            float low = CemeterySnowShown(0.7f, 0f, land), high = CemeterySnowShown(0.7f, 1f, land);
            bool follows = shown[0] == 0f && shown[1] > 0f && shown[1] < 0.4f && shown[1] <= shown[2] && shown[2] <= shown[3] && shown[3] > 0.99f && low < high;
            if (Count(snowed, "snow ground") != 1 || Count(snowed, "snow cap") < 3 || inTheDrawing || outOfSeason != 0 || !follows)
            {
                faults.Add($"the snow: {Count(snowed, "snow ground")} snowed grounds, {Count(snowed, "snow cap")} caps for three stones, in the drawing itself {inTheDrawing}, "
                    + $"{outOfSeason} pieces in spring and summer, shown at 0 / 0.3 / 0.6 / 1 lying as {string.Join(" / ", shown.Select(s => s.ToString("F2")))} (want 0, a dusting, rising, whole), at 0.7 low ground {low:F2} and high {high:F2} (want the high whiter)");
            }

            // The lychgate's roof stays bare under the snow, as every roof does: drawn after every snow piece, in its own colours.
            int firstGate = snowed.FindIndex(p => p.Part == "gate");
            int lastSnow = snowed.FindLastIndex(p => p.Part.StartsWith("snow", StringComparison.Ordinal));
            bool bare = snowed.Where(p => p.Part == "gate" && p.Kind == RoofPieceKind.Fill).All(p => p.Colour == LychRoof || p.Colour == LychRoofShade);
            if (firstGate < 0 || lastSnow > firstGate || !bare)
            {
                faults.Add($"the lychgate under snow: its first piece at {firstGate}, the last snow piece at {lastSnow}, its roof in its own colours {bare}");
            }

            // Every stone still drawn, wild and under the snow; wild a meadow (wildflowers), overgrown not.
            var wildRow = new YardState(Stock: 3, Graves: "ssss" + new string('.', 16), GravesWide: 4, Season: 3);
            int wildStones = Count(Draw(wildRow), "stone"), snowedWildStones = Count(SnowedYardOf(Signed(wildRow)), "stone");
            int meadow = Count(Draw(wildRow with { Season = 1 }), "wildflower"), overgrownMeadow = Count(Draw(wildRow with { Stock = 2, Season = 1 }), "wildflower");
            if (wildStones != 4 || snowedWildStones != 4 || meadow == 0 || overgrownMeadow != 0)
            {
                faults.Add($"four stones wild drew {wildStones}, under snow {snowedWildStones}; wildflowers wild {meadow}, overgrown {overgrownMeadow}");
            }

            foreach (Condition state in Enum.GetValues<Condition>())
            {
                string? said = Main.CemeteryWearLine(new WearReport(state, 50, 1, 1, 0, false))?.Text;
                if (said is null || said.Contains("builder", StringComparison.Ordinal) || said.Contains("closed", StringComparison.Ordinal))
                {
                    faults.Add($"{state} reads \"{said}\"");
                }
            }

            return faults.Count == 0
                ? $"[widths] cemetery: ✅ ground and graves, no roof, a low hedge and a lychgate (A287) — {Count(kept, "stone")} stones standing up at either facing, three shapes along a row, {Count(kept, "mound")} fresh mound and {Count(kept, "grassed mound")} grassed, "
                  + $"{Count(wild, "tuft")} tufts wild, its stone still there; four states in a cemetery's words; "
                  + $"A355: four seasons' grounds, four wears' ({meadow} wildflowers wild, every stone kept: {wildStones} and {snowedWildStones} under snow), "
                  + $"the snow its own set of {snowed.Count} pieces at the land's lying, the lychgate bare"
                : $"[widths] cemetery: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] cemetery: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
