using Godot;

namespace Kith.Game;

/// <summary>Where one of a home yard's things stands, in the house's frame: its middle, its turn, and its length where it can be shorter.</summary>
internal readonly record struct YardSpot(Vector2 At, float Turn, float Length);

/// <summary>Where a home yard's things stand; null, or fewer places in the larder, for what has no room.</summary>
internal sealed record HomeYardPlan(YardSpot? Woodpile, YardSpot? Privy, YardSpot? Line, YardSpot? Block, YardSpot? Sundial, YardSpot? Bench, YardSpot? Butt, Vector2[] Larder)
{
    /// <summary>How many of its things have a place.</summary>
    public int Placed => new[] { Woodpile, Privy, Line, Block, Sundial, Bench, Butt }.Count(s => s is not null) + Larder.Length;
}

/// <remarks>
/// ⭐⭐ NOTHING IN A HOME'S YARD STANDS ON A VEGETABLE BED, OR ON ANYTHING ELSE THERE (A626; Joe's <i>"Yes, move them"</i> and <i>"Yes, two
/// beds"</i>; <c>building-yards.md §4.2</c>). Each thing had its own place by the household's id, chosen without looking at the others: the
/// line ran over the privy, and where the garden took the yard they all stood on the beds. Now the beds stay where the sim dug them, and each
/// thing in turn — what leans on the house, then the big things, then the small — stands where it always did if that is clear, else at the
/// nearest clear place inside the fence, the way in at the door kept open. A yard too tight for the long pile and the long line is laid with
/// short ones, the block before them if need be, if that places more. What still has no room is left off the map (Joe: at the few yards of one to three tiles).
/// ⛔ The plan never asks how full the woodpile or the larder is, so nothing moves as they fill; the same yard is always laid the same way, and
/// it is worked out only when the house, its door, its plot or its beds change.
/// </remarks>
public partial class VillageMap
{
    /// <summary>How much room a yard's things keep from each other, and from their plot's edge, in tiles.</summary>
    private const float YardRoom = 0.02f, YardFenceRoom = 0.05f;

    /// <summary>How far what leans on the house may shift along it, in tiles; farther off and it would lean on nothing.</summary>
    private const float YardLeanReach = 1f;

    /// <summary>The places tried for a yard's thing, as moves from where it would stand, the nearest first.</summary>
    private static readonly Vector2[] YardMoves = MovesWithin(0.08f, 3.6f);

    /// <summary>The last plan of each household's yard, with everything it was worked out from. A plan is a pure function of that; this only saves the work.</summary>
    private static readonly Dictionary<int, (float[] From, HomeYardPlan Plan)> _homeYardPlans = new();

    /// <summary>How many yards have been worked out; the probe's, to see that one is not worked out twice.</summary>
    private static int _homeYardsPlanned;

    /// <summary>A yard's ground as its things are given places: the plot's tiles, square to the valley however the house is turned, and what is taken of it.</summary>
    private sealed class YardGroundPlan
    {
        private readonly Vector2[] _tiles;
        private readonly Vector2 _x, _y;
        private readonly float _hw, _hd;
        private readonly List<(Vector2[] Points, Rect2 Box, bool House)> _taken = new();

        public YardGroundPlan(Vector2[] tiles, float radians, float hw, float hd)
        {
            _tiles = tiles;
            _x = Vector2.Right.Rotated(-radians);
            _y = Vector2.Down.Rotated(-radians);
            _hw = hw + 0.2f;
            _hd = hd + 0.2f;
        }

        public void Take(Vector2[] points, bool house = false)
        {
            var box = new Rect2(points[0], Vector2.Zero);
            foreach (Vector2 p in points)
            {
                box = box.Expand(p);
            }

            _taken.Add((points, box, house));
        }

        /// <summary>On the plot, or against the house's own walls.</summary>
        private bool Own(Vector2 p)
        {
            if (Mathf.Abs(p.X) <= _hw && Mathf.Abs(p.Y) <= _hd)
            {
                return true;
            }

            foreach (Vector2 tile in _tiles)
            {
                Vector2 d = p - tile;
                if (Mathf.Abs(d.Dot(_x)) <= 0.5f && Mathf.Abs(d.Dot(_y)) <= 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        private bool Free(Vector2 at, float halfLong, float halfShort, float turn, bool leaning = false)
        {
            Vector2 along = Vector2.Right.Rotated(turn), over = Vector2.Down.Rotated(turn);
            // Its corners, then all over it: between a plot's tiles and the ground by a turned house there are gaps a corner misses.
            float room = leaning ? YardRoom : YardFenceRoom;
            Vector2 gl = along * (halfLong + room), gs = over * (halfShort + room);
            if (!Own(at + gl + gs) || !Own(at + gl - gs) || !Own(at - gl + gs) || !Own(at - gl - gs))
            {
                return false;
            }

            Vector2 a = along * (halfLong + YardRoom), b = over * (halfShort + YardRoom);
            Vector2[] box = { at - a - b, at + a - b, at + a + b, at - a + b };
            var reach = new Vector2(Mathf.Abs(a.X) + Mathf.Abs(b.X), Mathf.Abs(a.Y) + Mathf.Abs(b.Y));
            var bounds = new Rect2(at - reach, reach * 2f);
            foreach ((Vector2[] points, Rect2 taken, bool house) in _taken)
            {
                if (!(house && leaning) && bounds.Intersects(taken) && Touch(box, points))
                {
                    return false;
                }
            }

            int across = Mathf.CeilToInt(2f * (halfLong + room) / 0.08f), down = Mathf.CeilToInt(2f * (halfShort + room) / 0.08f);
            for (int i = 0; i <= across; i++)
            {
                for (int j = 0; j <= down; j++)
                {
                    if (!Own(at + (gl * ((2f * i / across) - 1f)) + (gs * ((2f * j / down) - 1f))))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// The free place nearest <paramref name="wanted"/> and within <paramref name="reach"/> of it, turned as wanted if it can be, the first of
        /// <paramref name="lengths"/> (longest first) that has one; taken once found. <paramref name="over"/>: what its ends stick out past its length;
        /// <paramref name="turned"/>: whether it may be turned another way;
        /// <paramref name="leans"/>: it stands against the house where it is wanted, its back under the eave.
        /// </summary>
        public YardSpot? Place(Vector2 wanted, float turn, float[] lengths, float halfShort, float over = 0f, float reach = 9f, bool turned = true, bool leans = false)
        {
            if (leans && Free(wanted, lengths[0] / 2f, halfShort, turn, leaning: true))
            {
                Take(Box(wanted, lengths[0], 2f * halfShort, turn));
                return new YardSpot(wanted, turn, lengths[0]);
            }

            float[] turns = !turned || Mathf.IsEqualApprox(lengths[0] / 2f, halfShort) ? new[] { turn } : new[] { turn, 0f, Mathf.Pi / 2f, _x.Angle(), _y.Angle() };
            var places = new List<Vector2>();
            int next = 0;

            // The plot's places, nearest first, found only as far out as they are asked for.
            bool Reaches(int place)
            {
                for (; places.Count <= place && next < YardMoves.Length && YardMoves[next].LengthSquared() <= reach * reach; next++)
                {
                    if (Own(wanted + YardMoves[next]))
                    {
                        places.Add(wanted + YardMoves[next]);
                    }
                }

                return places.Count > place;
            }

            YardSpot? First(float length)
            {
                for (int i = 0; Reaches(i); i++)
                {
                    foreach (float t in turns)
                    {
                        if (Free(places[i], (length / 2f) + over, halfShort, t))
                        {
                            return new YardSpot(places[i], t, length);
                        }
                    }
                }

                return null;
            }

            // Where the shortest has no room, no longer one has.
            YardSpot? shortest = lengths.Length > 1 ? First(lengths[^1]) : null;
            if (lengths.Length > 1 && shortest is null)
            {
                return null;
            }

            YardSpot? found = null;
            for (int i = 0; i < Math.Max(1, lengths.Length - 1) && found is null; i++)
            {
                found = First(lengths[i]);
            }

            found ??= shortest;
            if (found is YardSpot spot)
            {
                Take(Box(spot.At, spot.Length + (2f * over), 2f * halfShort, spot.Turn));
            }

            return found;
        }
    }

    /// <summary>Whether two outlines touch: a side of one crosses a side of the other, or one lies inside the other.</summary>
    private static bool Touch(Vector2[] a, Vector2[] b)
    {
        for (int i = 0; i < a.Length; i++)
        {
            Vector2 p = a[i], r = a[(i + 1) % a.Length] - p;
            for (int j = 0; j < b.Length; j++)
            {
                Vector2 q = b[j], s = b[(j + 1) % b.Length] - q, d = q - p;
                float cross = r.Cross(s);
                if (Mathf.Abs(cross) < 1e-9f)
                {
                    continue;
                }

                float t = d.Cross(s) / cross, u = d.Cross(r) / cross;
                if (t is >= 0f and <= 1f && u is >= 0f and <= 1f)
                {
                    return true;
                }
            }
        }

        return Within(a[0], b) || Within(b[0], a);
    }

    /// <summary>Whether a point lies inside an outline.</summary>
    private static bool Within(Vector2 p, Vector2[] ring)
    {
        bool inside = false;
        for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
        {
            if ((ring[i].Y > p.Y) != (ring[j].Y > p.Y) && p.X < ((ring[j].X - ring[i].X) * (p.Y - ring[i].Y) / (ring[j].Y - ring[i].Y)) + ring[i].X)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    /// <summary>
    /// ⭐ Where a home yard's things stand, everything in the house's frame: <paramref name="tiles"/> its plot's tiles, the first
    /// <paramref name="beds"/> of them garden beds; <paramref name="doorAt"/> the door's place on its wall, null without a door. The same
    /// yard gives the same plan, kept until any of it changes.
    /// </summary>
    private static HomeYardPlan HomeYardPlanOf(
        BuildingKindTier tier, Vector2[] tiles, int beds, float radians, Vector2 doorOut, Vector2? doorAt, float hw, float hd, int seed, PlacedShape? shape)
    {
        IEnumerable<Vector2> points = tiles.Append(doorOut).Append(doorAt ?? new Vector2(-99f, -99f)).Concat(shape?.Outline.SelectMany(ring => ring) ?? Array.Empty<Vector2>());
        float[] from = points.SelectMany(p => new[] { p.X, p.Y }).Append((float)tier).Append(beds).Append(radians).Append(hw).Append(hd).ToArray();
        if (_homeYardPlans.TryGetValue(seed, out (float[] From, HomeYardPlan Plan) held) && held.From.AsSpan().SequenceEqual(from))
        {
            return held.Plan;
        }

        HomeYardPlan Laid(bool tight, bool blockFirst) => PlanTheHomeYard(tier, tiles[beds..], tiles[..beds], radians, doorOut, doorAt, hw, hd, seed, shape, tight, blockFirst);
        HomeYardPlan plan = Laid(false, false);
        foreach (bool blockFirst in new[] { false, true })
        {
            if (plan.Placed < (tier == BuildingKindTier.Manor ? 11 : 10) && Laid(true, blockFirst) is HomeYardPlan tight && tight.Placed > plan.Placed)
            {
                plan = tight;
            }
        }

        _homeYardsPlanned++;
        _homeYardPlans[seed] = (from, plan);
        return plan;
    }

    private static HomeYardPlan PlanTheHomeYard(
        BuildingKindTier tier, Vector2[] tiles, Vector2[] beds, float radians, Vector2 doorOut, Vector2? doorAt, float hw, float hd, int seed, PlacedShape? shape, bool tight, bool blockFirst)
    {
        var ground = new YardGroundPlan(beds.Concat(tiles).ToArray(), radians, hw, hd);
        foreach (Vector2 bed in beds)
        {
            ground.Take(Box(bed, 2f * GardenBedHalf, 2f * GardenBedHalf, 0f));
        }

        if (shape is null)
        {
            ground.Take(Box(Vector2.Zero, 2f * (hw + RoofEaves), 2f * (hd + RoofEaves), 0f), house: true);
        }
        else
        {
            foreach (Vector2[] ring in shape.Outline)
            {
                ground.Take(ring, house: true);
            }
        }

        // The way in at the door, its step in it.
        if (doorAt is Vector2 way)
        {
            ground.Take(Box(way + (doorOut * 0.3f), 0.4f, 0.8f, doorOut.X == 0f ? 0f : Mathf.Pi / 2f));
        }

        // The tiles, the farthest from the door first (ties by position, never by hash order).
        Vector2 door = doorOut * hd, back = -doorOut, lineWay = new(-back.Y, back.X), across = new(-doorOut.Y, doorOut.X);
        Vector2[] order = (tiles.Length == 0 ? beds : tiles).OrderByDescending(p => (p - door).LengthSquared()).ThenBy(p => p.X).ThenBy(p => p.Y).ToArray();
        Vector2 far = order[0];
        Vector2 Nearest(Vector2 to) => order.OrderBy(p => (p - to).LengthSquared()).ThenBy(p => p.X).ThenBy(p => p.Y).First();

        // What leans on the house: the water butt at a corner of it, the larder by the back door (its four together, or each where it can).
        float side = Hash01(seed, 6, 116) < 0.5f ? -1f : 1f;
        YardSpot? ButtAt(float on, float reach) =>
            ground.Place(shape is null ? (across * on * (hw + 0.1f)) + (back * hd * 0.6f) : ButtBeside(shape, across * on, back, hw, hd), 0f, new[] { 0.1744f }, 0.0872f, reach: reach, leans: true);
        YardSpot? butt = ButtAt(side, 0f) ?? ButtAt(-side, 0f) ?? ButtAt(side, YardLeanReach) ?? ButtAt(-side, YardLeanReach);
        Vector2 larder = (back * (hd + 0.14f)) + (lineWay * (Hash01(seed, 5, 115) < 0.5f ? -1f : 1f) * hw * 0.55f);
        Vector2[] against = shape is null
            ? Enumerable.Range(0, 4).Select(i => larder + (lineWay * (i * 0.15f)) + (back * ((i & 1) * 0.07f))).ToArray()
            : LarderAgainst(shape, back, Mathf.Sign(larder.Dot(lineWay)), hw, hd);
        float RoundOf(int i) => i == 3 ? 0.132f : 0.0765f;
        float Reach(Vector2 way, float sign) => Enumerable.Range(0, 4).Max(i => (sign * against[i].Dot(way)) + RoundOf(i));
        float left = -Reach(lineWay, -1f), right = Reach(lineWay, 1f), near = -Reach(back, -1f), deep = Reach(back, 1f);
        Vector2 middle = (lineWay * (left + right) / 2f) + (back * (near + deep) / 2f);
        var stores = new List<Vector2>();
        if (ground.Place(middle, lineWay.Angle(), new[] { right - left }, (deep - near) / 2f, reach: YardLeanReach, turned: false, leans: true) is YardSpot together)
        {
            stores.AddRange(against.Select(p => p + together.At - middle));
        }
        else
        {
            for (int i = 0; i < 4; i++)
            {
                if (ground.Place(against[i], 0f, new[] { 2f * RoundOf(i) }, RoundOf(i), reach: YardLeanReach) is YardSpot alone)
                {
                    stores.Add(alone.At);
                }
            }
        }

        // The woodpile in the yard tile nearest the house's back wall.
        Vector2 nearBack = Nearest(back * hd), toHouse = (-nearBack).Normalized(), beside = new(-toHouse.Y, toHouse.X);
        YardSpot? BlockHere() => ground.Place(nearBack + (toHouse * -0.1f) + (beside * (Hash01(seed, 4, 114) < 0.5f ? 0.3f : -0.3f)), 0f, new[] { 0.4f }, 0.2f);
        YardSpot? block = blockFirst ? BlockHere() : null;
        YardSpot? pile = ground.Place(nearBack + (toHouse * 0.3f), beside.Angle(), tight ? new[] { 0.46f } : new[] { 0.8f, 0.62f, 0.46f }, 0.09f);

        // The privy (a manor's woodshed) in the farthest tile's far corner, the washing line across that tile.
        float corner = Hash01(seed, 3, 113) < 0.5f ? -1f : 1f, small = tier == BuildingKindTier.Manor ? 0.22f : 0.1858f;
        YardSpot? privy = ground.Place(far + (back * 0.28f) + (lineWay * corner * 0.3f), 0f, new[] { 2f * small }, small);
        float shift = (Hash01(seed, 1, 111) - 0.5f) * 0.3f;
        Vector2 one = far + (lineWay * (-0.38f + shift)) + (back * 0.1f), other = far + (lineWay * (0.38f + shift)) - (back * (0.05f + (Hash01(seed, 2, 112) * 0.15f)));
        YardSpot? line = ground.Place((one + other) / 2f, (other - one).Angle(), tight ? new[] { 0.45f } : new[] { 0.76f, 0.6f, 0.45f }, 0.085f, 0.04f);

        // The block by the woodpile, a manor's sundial, the bench in the yard tile nearest the door (the house's front is the lane).
        block ??= BlockHere();
        YardSpot? dial = tier == BuildingKindTier.Manor && order.Length > 1 ? ground.Place(order[1] + (lineWay * -corner * 0.25f), 0f, new[] { 0.1548f }, 0.0774f) : null;
        Vector2 nearDoor = Nearest(door);
        YardSpot? bench = ground.Place(nearDoor + (doorOut * 0.28f) - ((nearDoor.Dot(across) > 0f ? across : -across) * 0.15f), across.Angle(), new[] { 0.3454f }, 0.0432f);
        return new HomeYardPlan(pile, privy, line, block, dial, bench, butt, stores.ToArray());
    }
}
