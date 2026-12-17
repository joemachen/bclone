using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ 7E's ANIMALS BY THEIR GROUND (A503, <c>specs/wild-art.md §2</c>; the request is <c>wild-split.md §8</c>). The woods' game was
/// one deer drawn on one wooded tile in <see cref="TilesPerAnimal"/>, <i>"a picture of a number, not a herd of entities"</i>. 7E made
/// the number four kinds, each with its ground (<see cref="SimWorld.WildGroundAt"/>): so the same tile draws the kind the hunt there
/// would bring — <b>a deer in the deep wood, a boar at the wood's edge, a pair of fowl on the water by the bank, a rabbit by the
/// fields</b>. Felling a wood turns its deer into boar as its edge comes in, then into nothing — the cost 7E is for, on the map.
/// ⛔ The sim keeps nothing for this (D366's rule): the ground is read off the terrain for the few tiles a frame that carry an animal,
/// and where each goes is a pure function of its tile and the sim's clock. With the watercolour off, the deer's old discs, to the byte.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The wild animals the map draws, one for each kind of game (A503).</summary>
    internal enum WildBeast
    {
        Deer,
        Boar,
        Fowl,
        Rabbit,
    }

    /// <summary>Pure: the animal drawn on a tile of this ground — the kind a hunt there brings (`wild-split.md §0` call 1); none off the four.</summary>
    internal static WildBeast? BeastOn(WildGround ground) => ground switch
    {
        WildGround.DeepWood => WildBeast.Deer,
        WildGround.WoodsEdge => WildBeast.Boar,
        WildGround.Riverbank => WildBeast.Fowl,
        WildGround.Fields => WildBeast.Rabbit,
        _ => null,
    };

    /// <summary>One open tile (not woodland) in this many by the water or the fields carries a pair of fowl or a rabbit (A503).</summary>
    internal const int OpenTilesPerAnimal = 18;

    /// <summary>
    /// Pure: whether an open tile carries an animal — its own scramble, salted apart from the woods' and the berries', so turning either
    /// off moves nothing, and a tile has its animal or not for ever.
    /// </summary>
    internal static bool OpenTileHasOne(int x, int y) => Scramble(x + 7919, y - 104729) % OpenTilesPerAnimal == 0;

    /// <summary>
    /// ⭐ The boar (A503, pick 2 B): low, long and dark, its bristles in short strokes and a crest along the spine, the head carried low
    /// with a pale snout and a tusk — so at a glance it is not the tawny, long-legged deer beside it.
    /// </summary>
    internal static readonly BeastLook Boar = new(0.44f, 0.07f, 0.36f, 0.21f, new Color("#4e3a2e"), 0.05f, new Color("#3e2e24"),
        new Color("#2a2018"), 0.075f, 0.05f, 0.10f, 0.03f, 0.5f, 1.3f)
    {
        Crest = new Color("#2a1e16"),
        Snout = new Color("#a88474"),
        Tusk = new Color("#efe6cf"),
    };

    private static readonly Color RabbitFur = new("#86705e"), RabbitBelly = new("#d8ccbe"), RabbitScut = new("#f8f4ee"),
        DrakeHead = new("#3f6b3a"), DrakeBody = new("#9a9478"), DrakeBreast = new("#8a5a3e"), DuckBody = new("#8a6a48"),
        DuckHead = new("#7a5a3a"), FowlBill = new("#d8a83a"), FowlNeckRing = new("#f4f0e6"), Ripple = new("#e8eef0");

    /// <summary>How far a pair of fowl swim up or down the river from the water by their bank, in whole tiles each way (A514).</summary>
    internal const int FowlReachTiles = 3;

    /// <summary>The sim ticks one leg of a pair's swim takes — the glide and the rest after it (A514; about 21 s at 1×, 2 s at 10×).</summary>
    internal const double FowlLegTicks = 16.0;

    /// <summary>The share of a leg the pair glide; the rest they sit on the water, dabbling (A514).</summary>
    internal const float FowlGlideShare = 0.65f;

    /// <summary>How far behind the drake the duck swims, in legs — so she follows him round a turn instead of jumping past him (A514).</summary>
    internal const double FowlDuckLag = 0.06;

    /// <summary>How far a rabbit hops about its place by the fields, in tiles.</summary>
    internal const float RabbitRange = 0.9f;

    /// <summary>One hop in this many is led by a run of tiny hops before the big one (A514, Joe's note).</summary>
    internal const float RabbitShuffleShare = 0.35f;

    /// <summary>The tiny hops in a run, how far they go together in tiles (never more than <see cref="RabbitTinyMostShare"/> of the
    /// way to the next spot), and how high each lifts against the big hop's 1 (A514). In tiles, not a share of the hop: a share of a
    /// short hop moved a pixel at the closest zoom, and the window showed nothing.</summary>
    internal const int RabbitTinyHops = 4;

    internal const float RabbitTinyTiles = 0.3f, RabbitTinyMostShare = 0.6f, RabbitTinyLift = 0.5f;

    /// <summary>Pure: whether a rabbit's hop number <paramref name="n"/> is led by a run of tiny hops — off its seed, never rolled.</summary>
    internal static bool RabbitShuffles(uint seed, long n) => Hash01((int)seed, (int)n, 7703) < RabbitShuffleShare;

    /// <summary>
    /// Pure: where a rabbit is on its hop clock — sitting at one spot for most of a hop's time, then the hop to the next, lifted off the
    /// ground in an arc. <paramref name="hop"/> counts hops; returns the share of the way along and the lift (0 while it sits).
    /// ⭐ A514 (Joe: <i>"would like to see an additional animation sprinkled in with a few tiny hops"</i>): about one hop in three
    /// (<see cref="RabbitShuffles"/>) it sits a while, scampers <see cref="RabbitTinyHops"/> tiny hops a third of the way, sits again,
    /// and then makes the big hop as before. Every hop still starts at 0 and lands at 1, so nothing jumps between them.
    /// <paramref name="tiles"/> is how far this hop goes, so the tiny ones go <see cref="RabbitTinyTiles"/> whatever its length.
    /// </summary>
    internal static (float Along, float Lift) RabbitHop(double hop, uint seed, float tiles)
    {
        double n = Math.Floor(hop);
        float within = (float)(hop - n);
        const float Sits = 0.82f;
        bool shuffles = RabbitShuffles(seed, (long)n);
        float tinyReach = Mathf.Min(RabbitTinyMostShare, RabbitTinyTiles / Mathf.Max(tiles, 1e-3f));
        float from = shuffles ? tinyReach : 0f;
        if (within >= Sits)
        {
            float t = (within - Sits) / (1f - Sits);
            return (from + ((1f - from) * Smooth(t)), Mathf.Sin(Mathf.Pi * t));
        }

        const float TinyFrom = 0.34f, TinyEach = 0.05f, TinyAir = 0.7f;
        if (!shuffles || within < TinyFrom)
        {
            return (0f, 0f);
        }

        float into = (within - TinyFrom) / TinyEach;
        if (into >= RabbitTinyHops)
        {
            return (tinyReach, 0f);
        }

        int i = (int)into;
        float f = into - i;
        float step = tinyReach / RabbitTinyHops;
        if (f >= TinyAir)
        {
            return (step * (i + 1), 0f);
        }

        float a = f / TinyAir;
        return (step * (i + Smooth(a)), RabbitTinyLift * Mathf.Sin(Mathf.Pi * a));
    }

    /// <summary>
    /// Pure: the reach of river a pair of fowl swim (A514) — the longest straight run of water through <paramref name="water"/>, along
    /// a row, a column or a diagonal, up to <paramref name="most"/> tiles each way; every tile on it is water, so the pair can glide
    /// its whole length and never be stepped back off the bank. Both ends are <paramref name="water"/> where it is a pool of one.
    /// </summary>
    internal static (Vector2 A, Vector2 B) FowlReach(GridPos water, Func<GridPos, bool> isWater, int most)
    {
        (int, int) best = (1, 0);
        int bestBack = 0, bestOn = 0;
        foreach ((int dx, int dy) in new[] { (1, 0), (0, 1), (1, 1), (1, -1) })
        {
            int on = 0, back = 0;
            while (on < most && isWater(new GridPos(water.X + (dx * (on + 1)), water.Y + (dy * (on + 1)))))
            {
                on++;
            }

            while (back < most && isWater(new GridPos(water.X - (dx * (back + 1)), water.Y - (dy * (back + 1)))))
            {
                back++;
            }

            if (on + back > bestOn + bestBack)
            {
                (best, bestOn, bestBack) = ((dx, dy), on, back);
            }
        }

        var w = new Vector2(water.X, water.Y);
        var d = new Vector2(best.Item1, best.Item2);
        return (w - (d * bestBack), w + (d * bestOn));
    }

    /// <summary>Pure: where along its reach a pair's leg <paramref name="leg"/> ends — mostly up then down the river, by varying lengths.</summary>
    private static float FowlSpot(uint seed, long leg)
    {
        float h = 0.05f + (0.9f * Hash01((int)seed, (int)leg, 5521));
        return (leg & 1) == 0 ? h : 1f - h;
    }

    /// <summary>
    /// Pure: a fowl on its swim clock (A514) — <paramref name="clock"/> in legs. Each leg glides, easing off and easing in, from the last
    /// spot on the reach to the next (<see cref="FowlGlideShare"/> of it), then sits. Returns the share along the reach, which way it
    /// is going (+1 toward B, −1 toward A, 0 when the leg is no move) and whether it is gliding. Continuous: no leg starts where the
    /// last did not end.
    /// </summary>
    internal static (float Along, int Heading, bool Gliding) FowlGlide(double clock, uint seed)
    {
        double k = Math.Floor(clock);
        float within = (float)(clock - k);
        float from = FowlSpot(seed, (long)k), to = FowlSpot(seed, (long)k + 1);
        int heading = Math.Abs(to - from) < 1e-4f ? 0 : Math.Sign(to - from);
        if (within >= FowlGlideShare)
        {
            return (to, heading, false);
        }

        float t = within / FowlGlideShare;
        float eased = t * t * t * ((t * ((t * 6f) - 15f)) + 10f); // smootherstep: no lurch at either end
        return (from + ((to - from) * eased), heading, heading != 0);
    }

    /// <summary>Each bank tile's reach of river, kept until the terrain changes (CLAUDE.md: never rebuilt a frame) (A514).</summary>
    private readonly Dictionary<GridPos, (Vector2 A, Vector2 B)> _fowlReaches = new();

    private (SimWorld? World, int Terrain) _fowlReachesFor = (null, -1);

    private (Vector2 A, Vector2 B) FowlReachBy(GridPos bank, GridPos water)
    {
        if (_fowlReachesFor.World != _world || _fowlReachesFor.Terrain != _world!.TerrainGeneration)
        {
            _fowlReaches.Clear();
            _fowlReachesFor = (_world, _world!.TerrainGeneration);
        }

        if (!_fowlReaches.TryGetValue(bank, out (Vector2 A, Vector2 B) reach))
        {
            reach = FowlReach(water, IsWater, FowlReachTiles);
            _fowlReaches[bank] = reach;
        }

        return reach;
    }

    /// <summary>The water tile beside a bank tile that its fowl swim on: the first of the four sides, then the corners; null if none.</summary>
    private GridPos? WaterBeside(GridPos bank)
    {
        foreach ((int dx, int dy) in new[] { (0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (-1, 1), (1, -1), (-1, -1) })
        {
            var t = new GridPos(bank.X + dx, bank.Y + dy);
            if (_world!.Map.Contains(t) && _world.Map.TerrainAt(t) == Terrain.Water)
            {
                return t;
            }
        }

        return null;
    }

    private bool IsWater(GridPos t) => _world!.Map.Contains(t) && _world.Map.TerrainAt(t) == Terrain.Water;

    /// <summary>Open ground a rabbit may sit on: not water, rock, a seam or the woods, and nothing standing there.</summary>
    private bool RabbitMaySit(GridPos t) =>
        _world!.Map.Contains(t) && _world.Map.TerrainAt(t) is not (Terrain.Water or Terrain.Rock or Terrain.IronDeposit or Terrain.Forest)
        && !_world.StandsOn(t);

    /// <summary>A wandering spot on a Lissajous path round <paramref name="home"/>, stepped back to where <paramref name="may"/> allows (as <see cref="Roam"/>).</summary>
    private static Vector2 Wander(Vector2 home, uint seed, double clock, float reach, Func<GridPos, bool> may)
    {
        double drift = clock + ((seed % 628) / 100.0);
        var offset = new Vector2((float)Math.Cos(drift) * reach, (float)Math.Sin(drift * 0.7) * reach);
        for (float k = 1f; k > 0.2f; k -= 0.33f)
        {
            Vector2 spot = home + (offset * k);
            if (may(new GridPos(Mathf.RoundToInt(spot.X), Mathf.RoundToInt(spot.Y))))
            {
                return spot;
            }
        }

        return home;
    }

    /// <summary>The wild animal on a tile, painted (watercolour on): the woods' kind by its ground, the water's fowl, the fields' rabbit.</summary>
    private void DrawTheWildOn(GridPos tile, WildBeast beast, uint seed, double season)
    {
        var home = new Vector2(tile.X, tile.Y);
        switch (beast)
        {
            case WildBeast.Deer:
            case WildBeast.Boar:
            {
                Vector2 now = Roam(home, seed, season);
                Vector2 then = Roam(home, seed, season + 1.0);
                float facing = FacingOf(now, then, seed);
                bool grazing = Grazes(now.DistanceTo(then));
                float step = (float)(season * 0.4) + ((seed % 100) / 100f);
                if (beast == WildBeast.Deer)
                {
                    DrawTheBeast(ToScreen(now), true, facing, grazing, step, seed);
                }
                else
                {
                    DrawTheLook(ToScreen(now), Boar, facing, grazing, step, seed);
                }

                break;
            }

            case WildBeast.Fowl:
            {
                if (WaterBeside(tile) is not GridPos water)
                {
                    break;
                }

                // ⭐ A514 (Joe: "ducks should swim/move up and down the river more smoothly"): up and down a straight reach of the
                // river, every tile of it water, gliding and resting by turns — the drake leading, the duck on his line a little behind,
                // so she follows him round a turn. (A503's drift crept 0.003 tiles a second and was stepped back a third of its reach at
                // once wherever it crossed the bank: still, then a jump.)
                (Vector2 a, Vector2 b) = FowlReachBy(tile, water);
                double clock = (season / FowlLegTicks) + ((seed % 997) / 61.0);
                float bob = Mathf.Sin((float)(season * 0.05) + (seed % 13)) * 0.006f;
                float side = (seed & 2) == 0 ? 0.12f : -0.12f;
                DrawAFowlOn(a, b, clock - FowlDuckLag, seed, new Vector2(side, 0.1f - bob), drake: false);
                DrawAFowlOn(a, b, clock, seed, new Vector2(0f, bob), drake: true);
                break;
            }

            case WildBeast.Rabbit:
            {
                // Hop to hop round its place by the fields, sitting most of the time.
                double hop = (season * 0.02) + ((seed % 97) / 97.0);
                double n = Math.Floor(hop);
                Vector2 from = Wander(home, seed, n * 0.9, RabbitRange, RabbitMaySit);
                Vector2 to = Wander(home, seed, (n + 1) * 0.9, RabbitRange, RabbitMaySit);
                (float along, float lift) = RabbitHop(hop, seed, from.DistanceTo(to));
                Vector2 at = from.Lerp(to, along);
                float facing = FacingOf(from, to, seed);
                DrawARabbit(ToScreen(at), facing, lift, seed);
                break;
            }
        }
    }

    /// <summary>One of a pair on its reach at <paramref name="clock"/> (A514): side-on, facing the way its leg goes, rippling while it glides.</summary>
    private void DrawAFowlOn(Vector2 a, Vector2 b, double clock, uint seed, Vector2 offset, bool drake)
    {
        (float along, int heading, bool gliding) = FowlGlide(clock, seed);
        Vector2 run = b - a;
        float across = Mathf.Abs(run.X) > 1e-4f ? Mathf.Sign(run.X) : Mathf.Sign(run.Y);
        float facing = heading != 0 && across != 0f ? heading * across : ((seed & 1) == 0 ? 1f : -1f);
        bool rippling = gliding && run.Length() > 0.5f;
        DrawAFowl(ToScreen(a + (run * along) + offset), facing, drake, rippling);
    }

    /// <summary>
    /// ⭐ A fowl on the water, side-on (A503, pick 3 A): a mallard — the drake's green head, white ring, chestnut breast and grey back;
    /// the duck mottled brown — the body sat low in the water with its reflection under it, and a ripple behind while it swims.
    /// </summary>
    private void DrawAFowl(Vector2 at, float facing, bool drake, bool moving)
    {
        float u = _pixelsPerTile;
        float line = Mathf.Max(1f, u * 0.02f);
        Color ink = AtNight(BeastInk with { A = 0.7f });
        float rx = 0.09f * u, ry = 0.035f * u;

        // The reflection under it, and the ripple it leaves.
        DrawColoredPolygon(Ellipse(at + new Vector2(0f, ry * 0.9f), rx * 1.05f, ry * 0.55f, 12), AtNight(new Color(0.10f, 0.12f, 0.14f, 0.22f)));
        if (moving)
        {
            Color ripple = AtNight(Ripple with { A = 0.5f });
            DrawLine(at + new Vector2(-rx * 1.1f * facing, ry * 0.5f), at + new Vector2(-rx * 2.0f * facing, ry * 0.1f), ripple, line * 0.8f, true);
            DrawLine(at + new Vector2(-rx * 1.1f * facing, ry * 0.9f), at + new Vector2(-rx * 2.0f * facing, ry * 1.3f), ripple, line * 0.8f, true);
        }

        // The body: a boat, the tail up behind, the breast before.
        var body = new Vector2[16];
        for (int i = 0; i < body.Length; i++)
        {
            float a = Mathf.Tau * i / body.Length;
            float up = Mathf.Sin(a) < 0f ? 1f : 0.7f; // flatter underneath: sat in the water
            body[i] = at + new Vector2(rx * Mathf.Cos(a), ry * Mathf.Sin(a) * up);
        }

        DrawColoredPolygon(body, AtNight(drake ? DrakeBody : DuckBody));
        DrawColoredPolygon(new[] { at + new Vector2(-rx * 0.8f * facing, -ry * 0.3f), at + new Vector2(-rx * 1.25f * facing, -ry * 1.1f), at + new Vector2(-rx * 0.55f * facing, -ry * 0.7f) },
            AtNight(drake ? new Color("#3a3430") : DuckBody.Darkened(0.15f)));
        if (drake)
        {
            DrawColoredPolygon(Ellipse(at + new Vector2(rx * 0.55f * facing, ry * 0.05f), rx * 0.42f, ry * 0.75f, 10), AtNight(DrakeBreast));
        }

        DrawPolyline(body.Append(body[0]).ToArray(), ink, line, true);

        // The neck and head, and the bill.
        Vector2 head = at + new Vector2(rx * 0.85f * facing, -ry * 1.7f);
        DrawLine(at + new Vector2(rx * 0.6f * facing, -ry * 0.4f), head, AtNight(drake ? DrakeHead : DuckHead), 0.035f * u, true);
        if (drake)
        {
            DrawLine(at + new Vector2(rx * 0.66f * facing, -ry * 0.85f), at + new Vector2(rx * 0.86f * facing, -ry * 0.95f), AtNight(FowlNeckRing), Mathf.Max(1f, 0.012f * u), true);
        }

        Vector2[] skull = Ellipse(head, 0.03f * u, 0.024f * u, 10);
        DrawColoredPolygon(skull, AtNight(drake ? DrakeHead : DuckHead));
        DrawPolyline(skull.Append(skull[0]).ToArray(), ink, line, true);
        DrawLine(head + new Vector2(0.025f * u * facing, 0.004f * u), head + new Vector2(0.055f * u * facing, 0.01f * u), AtNight(FowlBill), Mathf.Max(1f, 0.016f * u), true);
    }

    /// <summary>
    /// ⭐ A rabbit (A503, pick 4 A): a wild rabbit's brown-grey (darker than its icon's fawn, so it shows on a ploughed field), hunched
    /// while it sits with its long ears up, stretched out and off the ground mid-hop, the white scut showing behind. Small — under half a
    /// deer's length — so it reads as small game.
    /// </summary>
    private void DrawARabbit(Vector2 feet, float facing, float lift, uint seed)
    {
        float u = _pixelsPerTile;
        float line = Mathf.Max(1f, u * 0.018f);
        Color ink = AtNight(BeastInk with { A = 0.7f });
        float stretch = 1f + (0.35f * lift);
        float rx = 0.085f * u * stretch, ry = 0.052f * u / Mathf.Sqrt(stretch);
        Vector2 up = new(0f, -lift * 0.07f * u);

        DrawColoredPolygon(Ellipse(feet + new Vector2(0f, u * 0.008f), rx * (1.1f - (0.4f * lift)), u * 0.02f, 10), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.22f * (1f - (0.5f * lift)))));

        // The body: hunched higher at the haunch while it sits.
        Vector2 body = feet + up + new Vector2(0f, -ry * 1.05f);
        var torso = new Vector2[14];
        for (int i = 0; i < torso.Length; i++)
        {
            float a = Mathf.Tau * i / torso.Length;
            float x = Mathf.Cos(a), y = Mathf.Sin(a);
            float haunch = y < 0f && (x * facing) < 0f ? 1f + ((1f - lift) * 0.25f * -x * facing) : 1f;
            torso[i] = body + new Vector2(rx * x, ry * y * haunch);
        }

        DrawColoredPolygon(torso, AtNight(RabbitFur));
        DrawColoredPolygon(Ellipse(body + new Vector2(rx * 0.3f * facing, ry * 0.55f), rx * 0.35f, ry * 0.3f, 8), AtNight(RabbitBelly));
        DrawPolyline(torso.Append(torso[0]).ToArray(), ink, line, true);
        DrawCircle(body + new Vector2(-rx * 0.95f * facing, -ry * 0.2f), 0.02f * u, AtNight(RabbitScut));

        // The head before, and the ears: up while it sits, laid back along the body mid-hop.
        Vector2 head = body + new Vector2(rx * 0.95f * facing, -ry * 0.55f);
        Vector2[] skull = Ellipse(head, 0.036f * u, 0.03f * u, 10);
        DrawColoredPolygon(skull, AtNight(RabbitFur));
        DrawPolyline(skull.Append(skull[0]).ToArray(), ink, line, true);
        float back = Mathf.Lerp(0.25f, 1.1f, lift) + (((seed >> 4) & 1) * 0.15f);
        foreach (float side in new[] { -0.006f, 0.006f })
        {
            Vector2 root = head + new Vector2(-0.01f * u * facing, -0.022f * u);
            Vector2 tip = root + new Vector2(-Mathf.Sin(back) * 0.075f * u * facing + (side * u), -Mathf.Cos(back) * 0.075f * u);
            DrawLine(root, tip, ink, Mathf.Max(1.5f, 0.024f * u), true);
            DrawLine(root, tip, AtNight(RabbitFur.Darkened(0.1f)), Mathf.Max(1f, 0.016f * u), true);
        }
    }
}
