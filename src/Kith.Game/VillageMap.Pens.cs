using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ THE HOLDING PEN, DRAWN (`specs/holding-pen.md §5.10`, D1342–D1343) — the systems lane's STAND-INS: a ring of hurdles in the fold's
/// wattle, and the penned beasts as discs grazing inside it and one tile round (P3). The painted pen is the art lane's (D774).
/// </summary>
public partial class VillageMap
{
    /// <summary>A pen's ground, kept until the pen moves — its covered tiles and the ring round them (P3). Never rebuilt per frame.</summary>
    private sealed record PenGround(Point At, Angle Facing, List<GridPos> Tiles, HashSet<GridPos> Set);

    private readonly Dictionary<int, PenGround> _penGround = new();

    /// <summary>The scatter's id base for pens, so a pen's beasts never stand where barn 1's do.</summary>
    private const int PenScatterBase = 1_000_000;

    /// <summary>
    /// ⭐ Pure: the ground a pen's beasts graze — its footprint's tiles and every tile next to one (P3), off the water, in a fixed order.
    /// </summary>
    internal static List<GridPos> GroundOf(Footprint footprint, Func<GridPos, bool> dry)
    {
        var tiles = new List<GridPos>();
        var seen = new HashSet<GridPos>();
        foreach (GridPos covered in footprint.CoveredTiles())
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var tile = new GridPos(covered.X + dx, covered.Y + dy);
                    if (dry(tile) && seen.Add(tile))
                    {
                        tiles.Add(tile);
                    }
                }
            }
        }

        tiles.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
        return tiles;
    }

    /// <summary>
    /// ⭐ Pure: where a pen's head stand, and of which kind — the herd's own scatter (<see cref="HerdSpots(int, int, Func{int, GridPos}, int, Func{GridPos, bool}, double, float)"/>)
    /// over the pen's ground, kinds in id order.
    /// </summary>
    internal static List<(Vector2 At, int Kind)> PenSpots(int penId, IReadOnlyList<int> headByKind, List<GridPos> ground, Func<GridPos, bool> onGround, double season)
    {
        int head = 0;
        for (int k = 0; k < headByKind.Count; k++)
        {
            head += headByKind[k];
        }

        List<Vector2> spots = HerdSpots(PenScatterBase + penId, head, i => ground[i], ground.Count, onGround, season);
        var drawn = new List<(Vector2, int)>(spots.Count);
        int kind = 0;
        int left = headByKind.Count > 0 ? headByKind[0] : 0;
        for (int i = 0; i < spots.Count; i++)
        {
            while (left == 0 && kind + 1 < headByKind.Count)
            {
                kind++;
                left = headByKind[kind];
            }

            drawn.Add((spots[i], kind));
            left--;
        }

        return drawn;
    }

    private PenGround GroundOf(Pen pen)
    {
        if (_penGround.TryGetValue(pen.Id, out PenGround? kept) && kept.At == pen.Position && kept.Facing == pen.Facing)
        {
            return kept;
        }

        GeneratedMap map = _world!.Map;
        List<GridPos> tiles = GroundOf(pen.Footprint, t => map.Contains(t) && TerrainRules.IsPassable(map.TerrainAt(t)));
        var ground = new PenGround(pen.Position, pen.Facing, tiles, new HashSet<GridPos>(tiles));
        _penGround[pen.Id] = ground;
        return ground;
    }

    /// <summary>The pens: the hurdles, then — near enough to see a beast — the beasts, a disc a head in its kind's stand-in colour.</summary>
    private void DrawPens()
    {
        SimWorld world = _world!;
        float radius = Mathf.Max(2.5f, _pixelsPerTile * 0.17f);
        double season = world.Tick + _alpha;
        for (int i = 0; i < world.Pens.Count; i++)
        {
            Pen pen = world.Pens[i];
            Condition worn = world.ConditionOf(pen);
            Vector2 centre = ToScreen(pen.Position);
            if (!DrawThePaintedPen(pen, worn)) // ⭐ A564: painted hurdles with the watercolour on
            {
                DrawFootprint(centre, pen.ExtentWidth * 0.92f, pen.ExtentHeight * 0.92f, pen.Facing.Raw,
                    Weathered(Wattle, worn) with { A = 0.16f }, Weathered(HurdleStake, worn), worn == Condition.Ruin);
                DrawFootprint(centre, pen.ExtentWidth * 0.84f, pen.ExtentHeight * 0.84f, pen.Facing.Raw,
                    new Color(0f, 0f, 0f, 0f), Weathered(Wattle, worn), worn == Condition.Ruin);
            }

            if (pen.Head == 0 || _pixelsPerTile < WoodsZoomFloor)
            {
                continue;
            }

            PenGround ground = GroundOf(pen);
            int head = 0;
            foreach ((Vector2 spot, int kind) in PenSpots(pen.Id, pen.HeadByKind, ground.Tiles, ground.Set.Contains, season))
            {
                AnimalRow? animal = kind < world.Config.Animals.Count ? world.Config.Animals[kind] : null;
                Vector2 at = ToScreen(spot);

                // ⭐ A564: with the watercolour on, the painted beast its pasture draws, grazing, each facing its own way.
                uint seed = SimWorld.HerdScatter(PenScatterBase + pen.Id, head++);
                if (DrawAPaintedBeastOf(at, animal, ((seed >> 3) & 1u) == 0u ? 1f : -1f, true, (float)(season * 0.35) + ((seed % 100) / 100f), seed))
                {
                    continue;
                }

                if (FarmyardStandIn(animal) is (Color beast, float size))
                {
                    DrawCircle(at, radius * size, AtNight(beast));
                    DrawArc(at, radius * size, 0f, Mathf.Tau, 12, AtNight(CattleEdge), 1f);
                }
                else if (animal is { FleecePerHead: > 0 })
                {
                    DrawASheep(at, radius, shorn: false);
                }
                else
                {
                    DrawCircle(at, radius, AtNight(CattleColour));
                    DrawArc(at, radius, 0f, Mathf.Tau, 12, AtNight(CattleEdge), 1f);
                }
            }
        }
    }
}
