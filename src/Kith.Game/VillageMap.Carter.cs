using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The wandering carter on the map (W11, `specs/caravan.md §5.6`, §7 step 5, D1106): his wagon where the sim has it on its kept
/// road, two oxen at the pole and the carter at their heads; at his stand, a chevron bobbing over him until he is greeted, and a
/// click on him greets him (<see cref="CarterClicked"/>). The picture is the art lane's, in <c>VillageMap.Wagon.cs</c> (A433).
/// </summary>
/// <remarks>
/// <para>
/// 🎨 <b>The systems lane's stand-in</b> (flat shapes in the boat's way) <b>is gone</b>: the art lane's C1 (a covered wagon), K2
/// (the oxen grazing at his stand) and Tobin's own figure replaced it (§8, A433 — <see cref="PoseTobin"/>, <see cref="DrawTheCarter"/>).
/// It reads only <see cref="SimWorld.Carter"/> — the route and the tick each tile is reached — so the drawing is where the sim is,
/// never a second walk.
/// </para>
/// <para>
/// ⛔ Nothing is rebuilt a frame: the position is one lerp between two of the route's kept ticks.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>A click on the carter or his wagon — the shell greets him and opens his wares.</summary>
    public event System.Action? CarterClicked;

    /// <summary>
    /// Where the carter's wagon is this frame, in the view's tile space, and which way it faces — null while he is off the map.
    /// Along his road smoothed as the band's walk is (<see cref="SmoothedPath"/>), by the frame's share of the ticks between two
    /// of its points.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>Joe's "staircase" (D1107): his road is the one field's four-connected route, and until D1107 the wagon was drawn
    /// tile centre to tile centre along it</b> — a diagonal drive was a zigzag of right-angle turns, the wagon swinging a quarter
    /// turn a tile. The band's walk-in had been smoothed since D573; the carter now takes the same smoothing, a heading read across
    /// two points so a staircase faces its diagonal, and the ticks of tiles reached together spread across the tick they share.
    /// Worked out once a road (<see cref="ShapeTheCartersRoad"/>), never a frame.
    /// </remarks>
    internal (Vector2 At, Vector2 Heading)? WhereTheCarterIs(SimWorld world)
    {
        if (world.Carter is not CarterVisit visit || visit.Route.Count == 0)
        {
            return null;
        }

        ShapeTheCartersRoad(visit);
        return CarterPoseOn(_carterPath, _carterTimes, world.Tick + _alpha, visit.Reached);
    }

    /// <summary>The road the smoothed points were worked out for — a new road (setting out, a load) is a new list.</summary>
    private List<GridPos>? _carterPathOf;

    private List<ulong>? _carterTimesOf;

    /// <summary>His road as smoothed points in tile space, and the tick each is reached, tiles reached together spread out.</summary>
    private Vector2[] _carterPath = System.Array.Empty<Vector2>();

    private double[] _carterTimes = System.Array.Empty<double>();

    /// <summary>The probe's door: the points his road is drawn along now.</summary>
    internal Vector2[] CartersRoadAsDrawn(SimWorld world)
    {
        if (world.Carter is CarterVisit visit)
        {
            ShapeTheCartersRoad(visit);
        }

        return _carterPath;
    }

    /// <summary>Shapes his road once, when he takes a new one — never a frame.</summary>
    private void ShapeTheCartersRoad(CarterVisit visit)
    {
        if (ReferenceEquals(visit.Route, _carterPathOf) && ReferenceEquals(visit.ReachedAt, _carterTimesOf))
        {
            return;
        }

        _carterPathOf = visit.Route;
        _carterTimesOf = visit.ReachedAt;
        _carterPath = SmoothedPath(visit.Route);
        _carterTimes = SpreadTheTicks(visit.ReachedAt);
    }

    /// <summary>
    /// The tick each tile is reached, as a number the frame can lerp by: a run of tiles the sim reaches in one tick (a worn path
    /// is cheap to cross) spread evenly across the ticks since the tile before, so the wagon rolls through them rather than
    /// jumping. Never later than the sim's own tick for the tile. Pure, so the probe can pose it.
    /// </summary>
    internal static double[] SpreadTheTicks(IReadOnlyList<ulong> reachedAt)
    {
        var times = new double[reachedAt.Count];
        int i = 0;
        while (i < reachedAt.Count)
        {
            int end = i;
            while (end + 1 < reachedAt.Count && reachedAt[end + 1] == reachedAt[i])
            {
                end++;
            }

            double before = i > 0 ? reachedAt[i - 1] : reachedAt[i];
            for (int k = i; k <= end; k++)
            {
                times[k] = i == 0 ? reachedAt[k] : before + ((reachedAt[i] - before) * (k - i + 1) / (end - i + 1));
            }

            i = end + 1;
        }

        return times;
    }

    /// <summary>
    /// Where on a smoothed road a wagon is at <paramref name="now"/>, and its heading — the heading read across the points either
    /// side (<c>path[i + 1] − path[i − 1]</c>), lerped between the two points it is between, so a four-connected staircase faces
    /// its diagonal instead of swinging a quarter turn a tile. <paramref name="reached"/> is how many tiles the sim has him past.
    /// Pure, so the probe can pose it.
    /// </summary>
    internal static (Vector2 At, Vector2 Heading) CarterPoseOn(Vector2[] path, double[] times, double now, int reached)
    {
        int count = path.Length;
        if (count == 1)
        {
            return (path[0], new Vector2(0f, 1f));
        }

        if (reached >= count)
        {
            // At the end of the road he is on — standing at his stand, or (leaving) at the edge about to go.
            return (path[^1], Facing(Chord(count - 1)));
        }

        int next = Mathf.Clamp(reached, 1, count - 1);
        while (next < count - 1 && times[next] <= now)
        {
            next++;
        }

        double a = times[next - 1], b = times[next];
        float share = b > a ? (float)Mathf.Clamp((now - a) / (b - a), 0.0, 1.0) : 1f;
        return (path[next - 1].Lerp(path[next], share), Facing(Chord(next - 1).Lerp(Chord(next), share)));

        Vector2 Chord(int i) => path[Mathf.Min(i + 1, count - 1)] - path[Mathf.Max(i - 1, 0)];

        static Vector2 Facing(Vector2 v) => v.LengthSquared() > 1e-8f ? v.Normalized() : new Vector2(0f, 1f);
    }

    /// <summary>Whether a click at <paramref name="screen"/> is on the carter, his wagon or the bubble over him (A453).</summary>
    private bool CarterAt(Vector2 screen)
    {
        if (_world is null || PoseTheCarter(_world) is not (Vector2 wagon, Vector2 carter))
        {
            return false;
        }

        float reach = Mathf.Max(10f, _pixelsPerTile * 0.9f);
        return wagon.DistanceSquaredTo(screen) < reach * reach || carter.DistanceSquaredTo(screen) < reach * reach
            || OnTheBubble(TobinsBubble(_world), screen);
    }

    /// <summary>
    /// Where the wagon and the carter are on screen this frame — the middles of the wagon's bed and of Tobin's figure, as drawn
    /// (<see cref="PoseTobin"/>) — or null off the map. A click near either greets him; the probe poses him by them.
    /// </summary>
    internal (Vector2 Wagon, Vector2 Carter)? PoseTheCarter(SimWorld world)
    {
        if (PoseTobin(world) is not TobinsPose pose)
        {
            return null;
        }

        return (pose.Wagon - new Vector2(0f, 0.35f * _pixelsPerTile), pose.Tobin - new Vector2(0f, PersonPixels * 0.45f));
    }

    /// <summary>The probe's door: whether a click at <paramref name="screen"/> would greet the carter.</summary>
    internal bool ClickWouldGreetTheCarter(Vector2 screen) => CarterAt(screen);
}
