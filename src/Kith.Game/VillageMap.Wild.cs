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

    /// <summary>How far a pair of fowl drift on the water from their place by the bank, in tiles.</summary>
    internal const float FowlDrift = 0.7f;

    /// <summary>How far a rabbit hops about its place by the fields, in tiles.</summary>
    internal const float RabbitRange = 0.9f;

    /// <summary>
    /// Pure: where a rabbit is on its hop clock — sitting at one spot for most of a hop's time, then the hop to the next, lifted off the
    /// ground in an arc. <paramref name="hop"/> counts hops; returns the share of the way along and the lift, both 0 while it sits.
    /// </summary>
    internal static (float Along, float Lift) RabbitHop(double hop)
    {
        float within = (float)(hop - Math.Floor(hop));
        const float Sits = 0.82f;
        if (within < Sits)
        {
            return (0f, 0f);
        }

        float t = (within - Sits) / (1f - Sits);
        return (t * t * (3f - (2f * t)), Mathf.Sin(Mathf.Pi * t));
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

                // On the water, near the bank: drifting slowly, the drake leading and the duck a little behind.
                Vector2 pond = new Vector2(water.X, water.Y) + ((home - new Vector2(water.X, water.Y)) * 0.3f);
                double clock = season * 0.006;
                Vector2 now = Wander(pond, seed, clock, FowlDrift, IsWater);
                Vector2 then = Wander(pond, seed, clock + 0.05, FowlDrift, IsWater);
                float facing = FacingOf(now, then, seed);
                bool moving = now.DistanceSquaredTo(then) > 1e-4f;
                float bob = Mathf.Sin((float)(season * 0.05) + (seed % 13)) * 0.006f;
                DrawAFowl(ToScreen(now + new Vector2(0f, bob)), facing, drake: true, moving);
                DrawAFowl(ToScreen(now + new Vector2(-0.17f * facing, 0.07f - bob)), facing, drake: false, moving);
                break;
            }

            case WildBeast.Rabbit:
            {
                // Hop to hop round its place by the fields, sitting most of the time.
                double hop = (season * 0.02) + ((seed % 97) / 97.0);
                double n = Math.Floor(hop);
                Vector2 from = Wander(home, seed, n * 0.9, RabbitRange, RabbitMaySit);
                Vector2 to = Wander(home, seed, (n + 1) * 0.9, RabbitRange, RabbitMaySit);
                (float along, float lift) = RabbitHop(hop);
                Vector2 at = from.Lerp(to, along);
                float facing = FacingOf(from, to, seed);
                DrawARabbit(ToScreen(at), facing, lift, seed);
                break;
            }
        }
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
