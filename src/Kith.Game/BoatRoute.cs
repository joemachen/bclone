using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The water a trading boat sails (`specs/trade.md §4.4`, commit 7 — View II): from the edge the river enters by, in to its
/// berth by the trading post, and on to the edge it leaves by — <b>found once per post</b> and kept while it still fits
/// (CLAUDE.md: nothing derivable is rebuilt per frame).
/// </summary>
/// <remarks>
/// <para>
/// <b>Pure</b>, as <see cref="TrailNetwork"/> is: a grid of water and a question about any point of it in, one line out — so the
/// probe hands it a river by hand. A boat is sim state with three ticks (<c>TradeBoat</c>: it appears, docks, leaves); <b>where
/// it is on the water is derived</b> from those ticks and this line (<see cref="Where"/>), never stepped and never saved
/// (`trade.md §6`).
/// </para>
/// <para>
/// The line keeps to the middle of the river: a step costs more the nearer it runs to a bank, and a diagonal step is taken
/// only where both of its sides are water — a boat never cuts a corner of land. Every tie goes to the lower tile index.
/// </para>
/// <para>
/// ⭐⭐ <b>THE BERTH IS LOOKED FOR, NOT WORKED OUT</b> (A528; Joe, of his Elderwood: <i>"The boat seems to have docked onm land in
/// autumn year 66"</i>). It was the nearest water tile moved to a fixed 1.3 tiles off the post's middle, whatever lay there: in
/// the corner of a cove that was grass, and for a post two tiles from the river it always was. Now the whole hull
/// (<see cref="HullHalfLong"/> × <see cref="HullHalfWide"/>, a little over the painting's) is tried at a quarter of a tile and
/// fifteen degrees a step, nearest the post first, on the water <i>as it is drawn</i>; and the way in and the way out — curves
/// from the middle of the river to the berth, laid along its side — are tried the same way. The first berth with both is taken.
/// </para>
/// <para>
/// ⭐ <b>No such berth</b> — a river too narrow to turn in to the bank, or no water within <see cref="BerthReach"/> tiles — and the
/// boat stops on its line, at the place nearest the post where the hull fits: off the post on a narrow river, tied up all the
/// same, or out on the river at anchor where the post stands far from it (<see cref="AtAnchor"/>).
/// </para>
/// </remarks>
internal sealed class BoatRoute
{
    /// <summary>Half the hull's length and width with a little water round it, in tiles: the painting is 1.9 × 0.6 as drawn (A439).</summary>
    internal const float HullHalfLong = 1.08f, HullHalfWide = 0.42f;

    /// <summary>How far from the post's middle a berth is looked for, in tiles.</summary>
    internal const float BerthReach = 5f;

    /// <summary>Smoothing passes over the tiles' line (Chaikin), as the lanes get; and how many times it is then drawn taut.</summary>
    private const int SmoothingPasses = 2, TautPasses = 24;

    /// <summary>How many eighths of a tile across its way a point of the line is moved, at most, to clear a bank.</summary>
    private const int Sideways = 4;

    /// <summary>What hugging a bank costs a step, on top of the step: divided by one more than the tiles to the land.</summary>
    private const int BankCost = 60;

    /// <summary>The line's points lie about this far apart, in tiles; and the hull is tried this often along it.</summary>
    private const float PointsApart = 0.5f, TriedEvery = 0.2f;

    /// <summary>A berth is tried at steps this fine, in tiles, and at this many headings over half a turn.</summary>
    private const float BerthStep = 0.25f;

    private const int BerthHeadings = 12;

    /// <summary>What lying square across the river costs a berth against lying along it, in tiles further from the post.</summary>
    private const float AcrossCost = 1.2f;

    /// <summary>How many berths have their way in and out tried, nearest first, before the boat lies at anchor instead.</summary>
    private const int BerthsTried = 60;

    /// <summary>The river's easiest line passing further than this from the best berth, in tiles, the way by the berth itself is tried too.</summary>
    private const float IslandBetween = 2f;

    /// <summary>How far along the line from the berth the way in leaves it, in tiles — the first that stays on water is taken.</summary>
    private static readonly float[] TurnsIn = { 6f, 8f, 5f, 10f, 4f, 13f, 3f };

    /// <summary>The share of its sail a boat takes to slow to its berth, and to gather way from it.</summary>
    internal const float SlowingShare = 0.35f;

    private BoatRoute(Vector2[] points, float dock, bool atAnchor)
    {
        Points = points;
        Along = LengthsOf(points);
        DockAt = dock;
        AtAnchor = atAnchor;
    }

    /// <summary>The line in tile coordinates, from the upriver edge to the downriver edge.</summary>
    public Vector2[] Points { get; }

    /// <summary>How far along the line each point lies, in tiles.</summary>
    public float[] Along { get; }

    /// <summary>How far along the line the berth lies.</summary>
    public float DockAt { get; }

    /// <summary>Whether the boat lies further than <see cref="BerthReach"/> from the post, out on the river, tied to nothing (A528).</summary>
    public bool AtAnchor { get; }

    /// <summary>The line's whole length.</summary>
    public float Length => Along[^1];

    /// <summary>The boat's place tied up, and the way it faces there (downriver).</summary>
    public (Vector2 At, Vector2 Heading) Berth => PointAt(DockAt);

    /// <summary>
    /// The boat's line, or null if the river cannot be sailed from one edge to the other — an edge the course names that no
    /// water reaches, or no way between them.
    /// </summary>
    /// <param name="originX">The tile x of index 0.</param>
    /// <param name="originY">The tile y of index 0.</param>
    /// <param name="width">The window's width in tiles.</param>
    /// <param name="height">The window's height in tiles.</param>
    /// <param name="water">Row-major: whether each tile is water a boat floats on.</param>
    /// <param name="post">The post's centre, in tile coordinates.</param>
    /// <param name="course">The river's course — <c>we</c>, <c>ns</c>, <c>nwse</c> or <c>swne</c> (<c>MapGenerator.CourseOf</c>).</param>
    /// <param name="wet">
    /// Whether a point, in tile coordinates, is open water as it is drawn — not land, nor a dock. Null: the tile it lies on.
    /// Beyond the window is always water: the river runs on.
    /// </param>
    /// <param name="noBerth">Points a boat may sail over but not lie at — under a bridge — or null for none.</param>
    public static BoatRoute? Find(
        int originX, int originY, int width, int height, bool[] water, Vector2 post, string course, Func<Vector2, bool>? wet = null,
        Func<Vector2, bool>? noBerth = null)
    {
        int n = width * height;
        if (water.Length != n)
        {
            throw new ArgumentException($"A {width}×{height} river wants {n} tiles, not {water.Length}.");
        }

        Func<Vector2, bool> open = wet ?? OnAWaterTile;

        // Upriver is where the course starts, downriver where it ends; a diagonal course enters by either of two edges.
        (bool West, bool East, bool North, bool South) up = course switch
        {
            "ns" => (false, false, true, false),
            "nwse" => (true, false, true, false),
            "swne" => (true, false, false, true),
            _ => (true, false, false, false),
        };
        (bool West, bool East, bool North, bool South) down = course switch
        {
            "ns" => (false, false, false, true),
            "nwse" => (false, true, false, true),
            "swne" => (false, true, true, false),
            _ => (false, true, false, false),
        };

        int[] toLand = TilesToTheLand();
        if (Cheapest(OnTheEdge(up), -1, OnTheEdge(down)) is not List<int> midriver)
        {
            return null;
        }

        bool[] sailed = WaterSailedTo(midriver[0]);
        Vector2[] lane = Taut(midriver);
        List<(Vector2 At, Vector2 Heading)> berths = BerthsNear(lane);

        // Round the way the river is easiest; and should an island lie between that and every berth, by the post's own water.
        if (Moored(lane) is BoatRoute direct)
        {
            return direct;
        }

        int mooring = berths.Count > 0 && lane.Min(p => p.DistanceTo(berths[0].At)) > IslandBetween ? TileOf(berths[0].At) : -1;
        if (mooring >= 0 && Cheapest(OnTheEdge(up), mooring) is List<int> inbound
            && Cheapest(new List<int> { mooring }, -1, OnTheEdge(down)) is List<int> outbound)
        {
            inbound.AddRange(outbound.Skip(1));
            if (Moored(Taut(inbound)) is BoatRoute byThePost)
            {
                return byThePost;
            }
        }

        return Anchored(lane);

        bool OnAWaterTile(Vector2 point)
        {
            int x = Mathf.RoundToInt(point.X) - originX, y = Mathf.RoundToInt(point.Y) - originY;
            return x < 0 || y < 0 || x >= width || y >= height || water[(y * width) + x];
        }

        int TileOf(Vector2 point)
        {
            int x = Mathf.RoundToInt(point.X) - originX, y = Mathf.RoundToInt(point.Y) - originY;
            return x < 0 || y < 0 || x >= width || y >= height ? -1 : (y * width) + x;
        }

        // Every place by the post the hull lies wholly on water and clear of a bridge, the best first: nearest the post, and
        // along the river rather than across it. A pond no river reaches has none.
        List<(Vector2 At, Vector2 Heading)> BerthsNear(Vector2[] line)
        {
            var found = new List<(float Score, Vector2 At, Vector2 Heading)>();
            float worst = float.MaxValue;
            foreach (Vector2 off in AroundThePost)
            {
                // Nearest first, and a berth scores no better than its distance: past the last that can be tried, none matters.
                Vector2 at = post + off;
                if (off.Length() > worst)
                {
                    break;
                }

                if (TileOf(at) is not (>= 0 and int tile) || !sailed[tile] || !open(at))
                {
                    continue;
                }

                Vector2 downriver = CourseBy(line, at);
                for (int k = 0; k < BerthHeadings; k++)
                {
                    Vector2 heading = Vector2.Right.Rotated(Mathf.Pi * k / BerthHeadings);
                    heading = heading.Dot(downriver) < 0f ? -heading : heading;
                    if (HullFits(at, heading, open) && (noBerth is null || !HullTouches(at, heading, noBerth)))
                    {
                        found.Add((at.DistanceTo(post) + (AcrossCost * (1f - heading.Dot(downriver))), at, heading));
                    }
                }

                worst = worst == float.MaxValue && found.Count >= BerthsTried ? found.Max(f => f.Score) : worst;
            }

            // A stable order: the score, then the order they were tried in.
            return found.Select((f, order) => (f, order)).OrderBy(p => p.f.Score).ThenBy(p => p.order).Select(p => (p.f.At, p.f.Heading)).ToList();
        }

        // The first berth with a way in and a way out of it, off the given line.
        BoatRoute? Moored(Vector2[] line)
        {
            float[] lengths = LengthsOf(line);
            for (int b = 0; b < berths.Count && b < BerthsTried; b++)
            {
                (Vector2 at, Vector2 heading) = berths[b];
                float abreast = NearestAlong(line, lengths, at);
                if (Turn(line, lengths, abreast, at, heading, -1) is not (float leaves, Vector2[] inward)
                    || Turn(line, lengths, abreast, at, heading, 1) is not (float joins, Vector2[] outward))
                {
                    continue;
                }

                var points = new List<Vector2>();
                for (int k = 0; k < line.Length && lengths[k] < leaves - 0.05f; k++)
                {
                    points.Add(line[k]);
                }

                points.AddRange(inward);
                int berthed = points.Count - 1;
                points.AddRange(outward.Reverse().Skip(1));
                for (int k = 0; k < line.Length; k++)
                {
                    if (lengths[k] > joins + 0.05f)
                    {
                        points.Add(line[k]);
                    }
                }

                var route = new BoatRoute(points.ToArray(), LengthsOf(points.ToArray())[berthed], false);
                if (route.DrySamples(open, route.DockAt - (TurnsIn.Max() + 2f), route.DockAt + TurnsIn.Max() + 2f) == 0)
                {
                    return route;
                }
            }

            return null;
        }

        // The curve from the line to the berth, the line's end first: −1 the way in, 1 the way out (run backwards). It leaves
        // the line along it and comes to the berth along its side.
        (float Off, Vector2[] Curve)? Turn(Vector2[] line, float[] lengths, float abreast, Vector2 at, Vector2 heading, int side)
        {
            foreach (float turn in TurnsIn)
            {
                float off = abreast + (side * turn);
                off = Mathf.Clamp(off, 0f, lengths[^1]);
                Vector2 from = PointOn(line, lengths, off);
                Vector2 way = PointOn(line, lengths, off + 0.4f) - PointOn(line, lengths, off - 0.4f);
                float reach = from.DistanceTo(at);
                if (way.LengthSquared() < 1e-8f || reach < 1.5f)
                {
                    continue;
                }

                // Both handles run the way the boat is going on the way in, and against it on the way out.
                Vector2 first = from - (way.Normalized() * (side * 0.4f * reach));
                Vector2 last = at + (heading * (side * 0.4f * reach));
                int parts = Mathf.Max(6, Mathf.CeilToInt(reach / PointsApart));
                var curve = new Vector2[parts + 1];
                bool fits = true;
                for (int k = 0; k <= parts && fits; k++)
                {
                    curve[k] = from.BezierInterpolate(first, last, at, k / (float)parts);
                    fits = k == 0 || HullFits(curve[k], curve[k] - curve[k - 1], open);
                }

                // ⛔ No turn tighter than a barge can make: twenty-five degrees from one half tile to the next.
                for (int k = 2; k <= parts && fits; k++)
                {
                    fits = Mathf.Abs((curve[k - 1] - curve[k - 2]).AngleTo(curve[k] - curve[k - 1])) < Mathf.DegToRad(25f);
                }

                if (fits)
                {
                    return (off, curve);
                }
            }

            return null;
        }

        // No berth: out on the river, where its line passes nearest the post and the hull fits — the nearest anyway if none does.
        BoatRoute Anchored(Vector2[] line)
        {
            var route = new BoatRoute(line, 0f, true);
            float best = -1f, bestOff = float.MaxValue;
            for (float along = HullHalfLong; along <= route.Length - HullHalfLong; along += TriedEvery)
            {
                (Vector2 at, Vector2 heading) = route.PointAt(along);
                float off = at.DistanceTo(post);
                if (off < bestOff && HullFits(at, heading, open) && (noBerth is null || !HullTouches(at, heading, noBerth)))
                {
                    bestOff = off;
                    best = along;
                }
            }

            float lies = best >= 0f ? best : NearestAlong(line, route.Along, post);
            return new BoatRoute(line, lies, route.PointAt(lies).At.DistanceTo(post) > BerthReach);
        }

        // Every water tile's distance to the nearest land, in steps (four ways).
        int[] TilesToTheLand()
        {
            var distance = new int[n];
            Array.Fill(distance, int.MaxValue);
            var queue = new Queue<int>();
            for (int i = 0; i < n; i++)
            {
                if (!water[i])
                {
                    distance[i] = 0;
                    queue.Enqueue(i);
                }
            }

            while (queue.Count > 0)
            {
                int here = queue.Dequeue();
                foreach (int there in Fours(here))
                {
                    if (distance[there] == int.MaxValue)
                    {
                        distance[there] = distance[here] + 1;
                        queue.Enqueue(there);
                    }
                }
            }

            return distance;
        }

        // The water a boat can reach from a tile: through the sides of tiles, as the line itself goes.
        bool[] WaterSailedTo(int from)
        {
            var reached = new bool[n];
            reached[from] = true;
            var queue = new Queue<int>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                foreach (int there in Fours(queue.Dequeue()))
                {
                    if (water[there] && !reached[there])
                    {
                        reached[there] = true;
                        queue.Enqueue(there);
                    }
                }
            }

            return reached;
        }

        List<int> OnTheEdge((bool West, bool East, bool North, bool South) side)
        {
            var edge = new List<int>();
            for (int i = 0; i < n; i++)
            {
                int x = i % width, y = i / width;
                if (water[i] && ((side.West && x == 0) || (side.East && x == width - 1) || (side.North && y == 0) || (side.South && y == height - 1)))
                {
                    edge.Add(i);
                }
            }

            return edge;
        }

        // Dijkstra over the water from every start at once to the goal — or, with no goal, to the first of the ends
        // reached; the tiles in order, start first.
        List<int>? Cheapest(List<int> starts, int goal, List<int>? ends = null)
        {
            if (starts.Count == 0 || (goal < 0 && (ends is null || ends.Count == 0)))
            {
                return null;
            }

            var finish = ends is null ? null : new HashSet<int>(ends);
            var cost = new Dictionary<int, long>();
            var back = new Dictionary<int, int>();
            var queue = new PriorityQueue<int, long>();
            foreach (int start in starts)
            {
                cost[start] = 0;
                back[start] = -1;
                queue.Enqueue(start, start);
            }

            int reached = -1;
            while (queue.TryDequeue(out int here, out long priority))
            {
                if (priority / n != cost[here])
                {
                    continue;
                }

                if (here == goal || (finish is not null && finish.Contains(here)))
                {
                    reached = here;
                    break;
                }

                int hx = here % width, hy = here / width;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = hx + dx, ny = hy + dy;
                        if ((dx == 0 && dy == 0) || nx < 0 || ny < 0 || nx >= width || ny >= height)
                        {
                            continue;
                        }

                        int there = (ny * width) + nx;
                        if (!water[there] || (dx != 0 && dy != 0 && (!water[(hy * width) + nx] || !water[(ny * width) + hx])))
                        {
                            continue;
                        }

                        long step = cost[here] + (dx != 0 && dy != 0 ? 14 : 10) + (BankCost / (1 + toLand[there]));
                        if (!cost.TryGetValue(there, out long known) || step < known)
                        {
                            cost[there] = step;
                            back[there] = here;
                            queue.Enqueue(there, (step * n) + there);
                        }
                    }
                }
            }

            if (reached < 0)
            {
                return null;
            }

            var tiles = new List<int> { reached };
            while (back[tiles[^1]] >= 0)
            {
                tiles.Add(back[tiles[^1]]);
            }

            tiles.Reverse();
            return tiles;
        }

        // The tiles' line with its corners cut, set out evenly, and drawn taut wherever the hull still fits — so a boat sails a
        // long easy line and not the tiles' eight ways. Its two ends stay on the window's edges.
        Vector2[] Taut(List<int> tiles)
        {
            Vector2[] points = tiles.Select(t => new Vector2(originX + (t % width), originY + (t / width))).ToArray();
            for (int pass = 0; pass < SmoothingPasses && points.Length > 2; pass++)
            {
                var next = new List<Vector2>(points.Length * 2) { points[0] };
                for (int s = 0; s + 1 < points.Length; s++)
                {
                    next.Add(points[s].Lerp(points[s + 1], 0.25f));
                    next.Add(points[s].Lerp(points[s + 1], 0.75f));
                }

                next.Add(points[^1]);
                points = next.ToArray();
            }

            float[] lengths = LengthsOf(points);
            int parts = Mathf.Max(1, Mathf.RoundToInt(lengths[^1] / PointsApart));
            var line = new Vector2[parts + 1];
            for (int k = 0; k <= parts; k++)
            {
                line[k] = PointOn(points, lengths, lengths[^1] * k / parts);
            }

            bool moving = true;
            for (int pass = 0; pass < TautPasses && moving; pass++)
            {
                moving = false;
                for (int k = 1; k < parts; k++)
                {
                    Vector2 way = line[k + 1] - line[k - 1];
                    Vector2 eased = line[k].Lerp((line[k - 1] + line[k + 1]) / 2f, 0.7f);
                    if (eased.DistanceSquaredTo(line[k]) < 1e-5f && pass > 0)
                    {
                        continue;
                    }

                    if (HullFits(eased, way, open))
                    {
                        line[k] = eased;
                        moving = true;
                        continue;
                    }

                    // ⭐ A narrow place: where the hull brushes the bank, the point moves across to where it brushes least.
                    int least = HullOn(line[k], way, open);
                    if (least == 0)
                    {
                        continue;
                    }

                    Vector2 across = way.Orthogonal().Normalized(), best = line[k];
                    for (int side = -Sideways; side <= Sideways; side++)
                    {
                        Vector2 moved = line[k] + (across * (side * 0.125f));
                        int brushes = HullOn(moved, way, open);
                        if (brushes < least || (brushes == least && moved.DistanceSquaredTo(eased) < best.DistanceSquaredTo(eased)))
                        {
                            least = brushes;
                            best = moved;
                        }
                    }

                    moving |= best != line[k];
                    line[k] = best;
                }
            }

            return line;
        }

        IEnumerable<int> Fours(int i)
        {
            int x = i % width, y = i / width;
            if (x > 0)
            {
                yield return i - 1;
            }

            if (x < width - 1)
            {
                yield return i + 1;
            }

            if (y > 0)
            {
                yield return i - width;
            }

            if (y < height - 1)
            {
                yield return i + width;
            }
        }
    }

    /// <summary>Pure: whether the whole hull, with its little water round it, lies on <paramref name="open"/> ground at a place and heading.</summary>
    internal static bool HullFits(Vector2 at, Vector2 heading, Func<Vector2, bool> open) => !HullTouches(at, heading, p => !open(p));

    /// <summary>Pure: whether any of the hull, with its little water round it, lies on <paramref name="ground"/> — asked at 11 × 3 points, the two sides first.</summary>
    private static bool HullTouches(Vector2 at, Vector2 heading, Func<Vector2, bool> ground)
    {
        const int Long = 11, Wide = 3;
        Vector2 along = heading.LengthSquared() > 1e-10f ? heading.Normalized() : Vector2.Right;
        var across = new Vector2(-along.Y, along.X);
        foreach (int j in HullRows)
        {
            for (int i = 0; i < Long; i++)
            {
                float u = ((2f * i / (Long - 1)) - 1f) * HullHalfLong, v = ((2f * j / (Wide - 1)) - 1f) * HullHalfWide;
                if (ground(at + (along * u) + (across * v)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Every place a berth is tried at, off the post's middle, nearest first.</summary>
    private static readonly Vector2[] AroundThePost = Enumerable.Range(-Mathf.CeilToInt(BerthReach / BerthStep), (2 * Mathf.CeilToInt(BerthReach / BerthStep)) + 1)
        .SelectMany(j => Enumerable.Range(-Mathf.CeilToInt(BerthReach / BerthStep), (2 * Mathf.CeilToInt(BerthReach / BerthStep)) + 1).Select(i => new Vector2(i, j) * BerthStep))
        .Where(off => off.Length() <= BerthReach).OrderBy(off => off.LengthSquared()).ToArray();

    private static readonly int[] HullRows = { 0, 2, 1 };

    /// <summary>How many of the hull's points lie off the open water.</summary>
    private static int HullOn(Vector2 at, Vector2 heading, Func<Vector2, bool> open)
    {
        int count = 0;
        HullTouches(at, heading, p =>
        {
            count += open(p) ? 0 : 1;
            return false;
        });
        return count;
    }

    /// <summary>At how many places along a stretch of the line, a fifth of a tile apart, the hull does not lie wholly on open water.</summary>
    internal int DrySamples(Func<Vector2, bool> open, float from, float to)
    {
        int dry = 0;
        for (float along = Mathf.Max(0f, from); along <= Mathf.Min(Length, to); along += TriedEvery)
        {
            (Vector2 at, Vector2 heading) = PointAt(along);
            dry += HullFits(at, heading, open) ? 0 : 1;
        }

        return dry;
    }

    /// <summary>Pure: whether a stake at <paramref name="foot"/> (the view's tiles), with the rope wound on it, would touch a building's own ground (A649) — its outline as it is turned, never the tiles it takes.</summary>
    internal static bool StakeTouches(Footprint building, Vector2 foot)
    {
        // The view's whole tile is a tile's centre and the sim's its corner.
        var at = new Point(Fixed.FromRatio(Mathf.RoundToInt((foot.X + 0.5f) * 1000f), 1000), Fixed.FromRatio(Mathf.RoundToInt((foot.Y + 0.5f) * 1000f), 1000));
        return building.GapSquared(at) < Fixed.FromRatio(17, 1000); // 0.13 of a tile
    }

    /// <summary>
    /// Pure (A528): the two ropes that tie the boat up, each from the hull to a stake on the bank — from the bow's quarter and the
    /// stern's, each to the nearest land within <paramref name="reach"/> tiles, set a little way in. None for an end with no land
    /// that near: a boat at anchor has none. A stake <paramref name="built"/> on gives way to the nearest that is not, if there is one (A649).
    /// </summary>
    internal static List<(Vector2 From, Vector2 Stake)> RopesOf(Vector2 at, Vector2 heading, Vector2 post, Func<Vector2, bool> open, float reach = 1.7f, Func<Vector2, bool>? built = null)
    {
        var ropes = new List<(Vector2, Vector2)>();
        Vector2 along = heading.Normalized();
        foreach (float end in new[] { 0.62f, -0.72f })
        {
            Vector2 cleat = at + (along * end);
            Vector2 stake = Vector2.Zero;
            float best = float.MaxValue;
            bool clear = false;
            for (int k = 0; k < 24; k++)
            {
                Vector2 way = Vector2.Right.Rotated(Mathf.Tau * k / 24f);

                // A rope leads out from the hull and never along it, and to the post's side if there is land on both.
                if (Mathf.Abs(way.Dot(along)) > 0.75f || way.Dot(post - at) < 0f)
                {
                    continue;
                }

                for (float out1 = 0.3f; out1 <= reach; out1 += 0.05f)
                {
                    Vector2 foot = cleat + (way * (out1 + 0.16f));
                    if (open(cleat + (way * out1)) || open(foot))
                    {
                        continue;
                    }

                    bool free = built?.Invoke(foot) != true;
                    if (free == clear ? out1 < best : free)
                    {
                        (best, stake, clear) = (out1, foot, free);
                    }

                    break;
                }
            }

            if (best < float.MaxValue)
            {
                ropes.Add((cleat, stake));
            }
        }

        return ropes;
    }

    /// <summary>
    /// Where a boat is, at a moment between ticks — derived from its three ticks, never stepped (`trade.md §4.4`): sailing
    /// in from its edge and slowing until it docks, tied up at its berth until it leaves, then gathering way to the far edge,
    /// gone once it has sailed off. A boat from upriver sails down the line; one from downriver sails up it.
    /// </summary>
    /// <returns>Whether it is on the water, where, and the way it faces (a unit vector).</returns>
    public (bool Shown, Vector2 At, Vector2 Heading) Where(double now, ulong appears, ulong docks, ulong leaves, ulong sail, bool fromUpriver)
    {
        if (now < appears || now >= leaves + sail)
        {
            return (false, Vector2.Zero, Vector2.Right);
        }

        // How far along the line, measured from the edge the boat came in by.
        float home = fromUpriver ? DockAt : Length - DockAt;
        float travelled;
        if (now < docks)
        {
            float share = docks > appears ? (float)((now - appears) / (docks - appears)) : 1f;
            travelled = home * Slowing(share);
        }
        else if (now <= leaves)
        {
            travelled = home;
        }
        else
        {
            float share = sail > 0 ? (float)((now - leaves) / sail) : 1f;
            travelled = home + ((Length - home) * (1f - Slowing(1f - share)));
        }

        float along = fromUpriver ? travelled : Length - travelled;
        (Vector2 at, Vector2 heading) = PointAt(along);
        return (true, at, fromUpriver ? heading : -heading);
    }

    /// <summary>Pure: the share of its way a boat has made — steady, then slowing to a stop over the last <see cref="SlowingShare"/>.</summary>
    internal static float Slowing(float share)
    {
        share = Mathf.Clamp(share, 0f, 1f);
        const float steady = 1f / (1f - (SlowingShare / 2f));
        float left = 1f - share;
        return left >= SlowingShare ? steady * share : 1f - (steady * left * left / (2f * SlowingShare));
    }

    /// <summary>The point a distance along the line, and the way the line runs there (downriver) — over half a tile either side, so it turns and never jerks.</summary>
    internal (Vector2 At, Vector2 Heading) PointAt(float along)
    {
        Vector2 ahead = PointOn(Points, Along, along + 0.5f), behind = PointOn(Points, Along, along - 0.5f);
        return (PointOn(Points, Along, along), (ahead - behind).LengthSquared() > 1e-8f ? (ahead - behind).Normalized() : Vector2.Right);
    }

    private static float[] LengthsOf(Vector2[] points)
    {
        var lengths = new float[points.Length];
        for (int k = 1; k < points.Length; k++)
        {
            lengths[k] = lengths[k - 1] + points[k - 1].DistanceTo(points[k]);
        }

        return lengths;
    }

    private static Vector2 PointOn(Vector2[] points, float[] lengths, float along)
    {
        along = Mathf.Clamp(along, 0f, lengths[^1]);
        int found = Array.BinarySearch(lengths, along);
        int k = Mathf.Clamp(found >= 0 ? found : ~found, 1, lengths.Length - 1);
        float span = lengths[k] - lengths[k - 1];
        return points[k - 1].Lerp(points[k], span > 1e-6f ? (along - lengths[k - 1]) / span : 0f);
    }

    private static float NearestAlong(Vector2[] points, float[] lengths, Vector2 to)
    {
        int best = 0;
        for (int k = 1; k < points.Length; k++)
        {
            best = points[k].DistanceSquaredTo(to) < points[best].DistanceSquaredTo(to) ? k : best;
        }

        return lengths[best];
    }

    /// <summary>The way the river runs abreast of a place: the line's direction over three tiles either side of where it passes nearest.</summary>
    private static Vector2 CourseBy(Vector2[] points, Vector2 at)
    {
        int best = 0;
        for (int k = 1; k < points.Length; k++)
        {
            best = points[k].DistanceSquaredTo(at) < points[best].DistanceSquaredTo(at) ? k : best;
        }

        int reach = Mathf.RoundToInt(3f / PointsApart);
        Vector2 way = points[Math.Min(points.Length - 1, best + reach)] - points[Math.Max(0, best - reach)];
        return way.LengthSquared() > 1e-8f ? way.Normalized() : Vector2.Right;
    }
}
