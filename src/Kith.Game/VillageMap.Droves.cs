using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ THE DROVE, DRAWN (`specs/holding-pen.md §5.8`, §5.10; D1345) — beasts walking from where they were to the barn or pen the one door
/// chose, or off the valley: the systems lane's STAND-INS, a disc a head in a loose file along the drove's road, the leader where the
/// sim's ticks put it and the rest trailing. Nothing is kept per drove but what the sim already holds — the road and its ticks.
/// </summary>
public partial class VillageMap
{
    /// <summary>How far behind the one before it each head walks, in tiles — a loose file, not a column.</summary>
    internal const float DroveSpacing = 0.55f;

    /// <summary>
    /// ⭐ Pure: how far along its road a drove's leader is at <paramref name="now"/> (a tick and the frame's part of the next), as a tile
    /// index and the part of the way to the next — between the tick it reached one tile and the tick it reaches the next.
    /// </summary>
    internal static float DroveProgress(IReadOnlyList<ulong> reachedAt, double now)
    {
        if (reachedAt.Count == 0)
        {
            return 0f;
        }

        for (int i = 1; i < reachedAt.Count; i++)
        {
            if (now < reachedAt[i])
            {
                double from = reachedAt[i - 1];
                double span = Math.Max(1.0, reachedAt[i] - from);
                return (i - 1) + (float)Math.Clamp((now - from) / span, 0.0, 1.0);
            }
        }

        return reachedAt.Count - 1;
    }

    /// <summary>A point a <paramref name="progress"/> along a road of tiles — between two tiles' centres, never past either end.</summary>
    internal static Vector2 AlongTheRoad(IReadOnlyList<GridPos> route, float progress)
    {
        if (route.Count == 0)
        {
            return Vector2.Zero;
        }

        float at = Mathf.Clamp(progress, 0f, route.Count - 1);
        int i = Mathf.Min((int)at, route.Count - 1);
        int next = Mathf.Min(i + 1, route.Count - 1);
        var from = new Vector2(route[i].X, route[i].Y);
        var to = new Vector2(route[next].X, route[next].Y);
        return from.Lerp(to, at - i);
    }

    /// <summary>
    /// ⭐ Pure: where each of a drove's <paramref name="head"/> stands — the leader at its progress, each after it
    /// <see cref="DroveSpacing"/> behind and a little to one side or the other, so they read as beasts walking, not a single disc.
    /// </summary>
    internal static List<Vector2> DroveSpots(IReadOnlyList<GridPos> route, IReadOnlyList<ulong> reachedAt, double now, int head)
    {
        var spots = new List<Vector2>(head);
        float lead = DroveProgress(reachedAt, now);
        for (int j = 0; j < head; j++)
        {
            float p = lead - (j * DroveSpacing);
            Vector2 at = AlongTheRoad(route, p);
            Vector2 ahead = AlongTheRoad(route, p + 0.25f) - AlongTheRoad(route, p - 0.25f);
            Vector2 side = ahead.LengthSquared() > 1e-6f ? new Vector2(-ahead.Y, ahead.X).Normalized() : Vector2.Zero;
            float sway = (j % 2 == 0 ? 1f : -1f) * (0.12f + (0.06f * (j % 3)));
            spots.Add(at + (side * (j == 0 ? 0f : sway)));
        }

        return spots;
    }

    /// <summary>The droves: near enough to see a beast, a disc a head in its kind's stand-in colour, walking their road.</summary>
    private void DrawDroves()
    {
        SimWorld world = _world!;
        if (world.Droves.Count == 0 || _pixelsPerTile < WoodsZoomFloor)
        {
            return;
        }

        float radius = Mathf.Max(2.5f, _pixelsPerTile * 0.17f);
        double now = world.Tick + _alpha;
        for (int i = 0; i < world.Droves.Count; i++)
        {
            Drove drove = world.Droves[i];
            AnimalRow? animal = drove.Animal < world.Config.Animals.Count ? world.Config.Animals[drove.Animal] : null;

            // ⭐ A564: the painted beasts walking, facing the way the road goes at the leader, the walk paid by the road (as Tobin's, A452).
            float lead = DroveProgress(drove.ReachedAt, now);
            float facing = DroveFacing(drove.Route, lead);
            int head = 0;
            foreach (Vector2 spot in DroveSpots(drove.Route, drove.ReachedAt, now, drove.Head))
            {
                Vector2 at = ToScreen(spot);
                uint seed = SimWorld.HerdScatter(PenScatterBase + 500_000 + drove.Id, head);
                if (DrawAPaintedBeastOf(at, animal, facing, false, (3f * lead) + (0.5f * head++), seed))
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
