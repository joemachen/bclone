using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The wandering carter on the map (W11, `specs/caravan.md §5.6`, §7 step 5, D1106): his wagon where the sim has it on its kept
/// road, two oxen at the pole and the carter at their heads; at his stand, a chevron bobbing over him until he is greeted, and a
/// click on him greets him (<see cref="CarterClicked"/>).
/// </summary>
/// <remarks>
/// <para>
/// 🎨 <b>A stand-in, the systems lane's</b>: flat shapes in the boat's way, until the art lane's C1 (a covered wagon), K2 (the oxen)
/// and the carter's own face replace it (§8). It reads only <see cref="SimWorld.Carter"/> — the route and the tick each tile is
/// reached — so the drawing is where the sim is, never a second walk.
/// </para>
/// <para>
/// ⛔ Nothing is rebuilt a frame: the position is one lerp between two of the route's kept ticks.
/// </para>
/// </remarks>
public partial class VillageMap
{
    private static readonly Color OxColour = new("#8a6a4a");
    private static readonly Color OxEdge = new("#3e2c1c");
    private static readonly Color WagonColour = new("#6b4a2e");
    private static readonly Color CoverColour = new("#e8dfc8");
    private static readonly Color CarterCoat = new("#55613d");
    private static readonly Color CarterFace = new("#e0b48c");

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

    /// <summary>The wagon, the oxen, the pole and the carter — in the boat's flat way, a stand-in (§8).</summary>
    private void DrawTheCarter()
    {
        SimWorld world = _world!;
        if (WhereTheCarterIs(world) is not (Vector2 at, Vector2 h))
        {
            return;
        }

        Vector2 p = new(-h.Y, h.X);
        Vector2 Quad(float along, float across) => ToScreen(at + (h * along) + (p * across));

        // The wagon: its bed, its cover, its four wheels.
        DrawColoredPolygon(new[] { Quad(-0.6f, -0.34f), Quad(0.6f, -0.34f), Quad(0.6f, 0.34f), Quad(-0.6f, 0.34f) }, AtNight(WagonColour));
        DrawColoredPolygon(new[] { Quad(-0.5f, -0.28f), Quad(0.45f, -0.28f), Quad(0.45f, 0.28f), Quad(-0.5f, 0.28f) }, AtNight(CoverColour));
        foreach (float along in new[] { -0.42f, 0.42f })
        {
            foreach (float across in new[] { -0.38f, 0.38f })
            {
                DrawColoredPolygon(new[] { Quad(along - 0.14f, across - 0.04f), Quad(along + 0.14f, across - 0.04f), Quad(along + 0.14f, across + 0.04f), Quad(along - 0.14f, across + 0.04f) }, AtNight(OxEdge));
            }
        }

        // The pole, and the two oxen yoked either side of it.
        DrawLine(Quad(0.6f, 0f), Quad(1.7f, 0f), AtNight(OxEdge), Mathf.Max(1f, _pixelsPerTile * 0.05f));
        foreach (float across in new[] { -0.2f, 0.2f })
        {
            Vector2[] body = Oval(at + (h * 1.2f) + (p * across), h, p, 0.4f, 0.15f);
            DrawColoredPolygon(body, AtNight(OxColour));
            DrawPolyline(body.Append(body[0]).ToArray(), AtNight(OxEdge), 1f);
            DrawColoredPolygon(Oval(at + (h * 1.66f) + (p * across), h, p, 0.11f, 0.09f), AtNight(OxColour));
        }

        // The carter at their heads.
        Vector2 head = CartersHead(at, h, p);
        float r = Mathf.Max(2.5f, _pixelsPerTile * 0.16f);
        DrawCircle(ToScreen(head) + new Vector2(0f, r * 0.9f), r, AtNight(CarterCoat));
        DrawCircle(ToScreen(head), r * 0.6f, AtNight(CarterFace));
        if (world.CarterWaiting)
        {
            float bob = Mathf.Sin((float)_peopleClock * 4f) * r * 0.5f;
            DrawTheChevron(ToScreen(head) - new Vector2(0f, (r * 2.4f) + bob), r, 1f);
        }
    }

    /// <summary>Where the carter stands — at his oxen's heads, on the near side.</summary>
    private static Vector2 CartersHead(Vector2 at, Vector2 h, Vector2 p) => at + (h * 1.75f) + (p * 0.5f);

    /// <summary>An oval in tile space, its long axis along <paramref name="h"/>, brought to the screen.</summary>
    private Vector2[] Oval(Vector2 centre, Vector2 h, Vector2 p, float along, float across)
    {
        var points = new Vector2[12];
        for (int i = 0; i < points.Length; i++)
        {
            float angle = Mathf.Tau * i / points.Length;
            points[i] = ToScreen(centre + (h * (Mathf.Cos(angle) * along)) + (p * (Mathf.Sin(angle) * across)));
        }

        return points;
    }

    /// <summary>Whether a click at <paramref name="screen"/> is on the carter or his wagon.</summary>
    private bool CarterAt(Vector2 screen)
    {
        if (_world is null || WhereTheCarterIs(_world) is not (Vector2 at, Vector2 h))
        {
            return false;
        }

        float reach = Mathf.Max(10f, _pixelsPerTile * 0.9f);
        Vector2 p = new(-h.Y, h.X);
        return ToScreen(at).DistanceSquaredTo(screen) < reach * reach
            || ToScreen(CartersHead(at, h, p)).DistanceSquaredTo(screen) < reach * reach;
    }

    /// <summary>The probe's door: where the wagon and the carter are on screen this frame, or null off the map.</summary>
    internal (Vector2 Wagon, Vector2 Carter)? PoseTheCarter(SimWorld world)
    {
        if (WhereTheCarterIs(world) is not (Vector2 at, Vector2 h))
        {
            return null;
        }

        return (ToScreen(at), ToScreen(CartersHead(at, h, new Vector2(-h.Y, h.X))));
    }

    /// <summary>The probe's door: whether a click at <paramref name="screen"/> would greet the carter.</summary>
    internal bool ClickWouldGreetTheCarter(Vector2 screen) => CarterAt(screen);
}
