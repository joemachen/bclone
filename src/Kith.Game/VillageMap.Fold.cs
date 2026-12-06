using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ SHEARING AT THE FOLD — THE PICTURES (A413, `warm-clothing.md §13.4`; Joe's pick A411, <i>"Yes, the fold"</i>, his calls F1 A
/// and F2 A, A412, <i>"Yes, both A"</i>; the systems half D1063–D1066). While a barn's flock is owed its shearing, hurdles stand on its
/// fold (<see cref="SimWorld.ShearingFold"/>), the unshorn wait in them in the shearing's order, and the herdsman stands at the gate:
/// each sheep steps up the queue, walks out to his right hand, is shorn, and walks back to its grazing at a sheep's pace. ⛔ <b>No sheep
/// ever moves without its legs going</b> — A410's sheep came to him at a slide, and Joe saw it <i>"sucked to the herdsman like a
/// magnet"</i>. The sim tracks no beast (D592): every place here is the view's, from the sim's order (<see cref="SimWorld.ShearKey"/>,
/// the frontier) and the herdsman's place, noted once a tick (<see cref="NoteTheFolds"/>).
/// </remarks>
public partial class VillageMap
{
    /// <summary>A sheep's room in the fold, in tiles: across (a sheep's length and a little) and deep (they stand close, side-on).</summary>
    internal const float PenAcross = 0.30f, PenDeep = 0.17f;

    /// <summary>How far a shorn sheep walks back to its grazing in a tick, in tiles — a walk, not a run.</summary>
    internal const float SheepPace = 1.0f;

    /// <summary>How far the flock comes in to the fold in a tick when the hurdles go up, in tiles — driven, so a little quicker.</summary>
    internal const float GatherPace = 1.5f;

    /// <summary>The ground a sheep covers in one swing of its legs, in tiles.</summary>
    internal const float SheepStride = 0.16f;

    /// <summary>
    /// The hurdles' pen (A413), in tiles: the gate's cell (<see cref="First"/>), the way the cells run along the gate's side
    /// (<see cref="Along"/>) and away from the barn (<see cref="Away"/>), their sizes and counts, the outer corner at the gate, and the
    /// herdsman's hand the sheep comes to (<see cref="HandSide"/>: +1 his right, −1 his left when the pen is on his left; <see cref="Hand"/>
    /// where it stands while he stands on the fold).
    /// </summary>
    internal readonly record struct FoldPen(Vector2 First, Vector2 Along, Vector2 Away, float AlongStep, float AwayStep, int AlongCount,
        int AwayCount, Vector2 Corner, float AlongLength, float AwayLength, float HandSide, Vector2 Hand)
    {
        /// <summary>The middle of the pen.</summary>
        public Vector2 Middle => Corner + (Along * AlongLength * 0.5f) + (Away * AwayLength * 0.5f);

        /// <summary>The pen's four corners, the gate's side first (its corner at the gate, then along).</summary>
        public Vector2[] Corners => new[]
        {
            Corner, Corner + (Along * AlongLength), Corner + (Along * AlongLength) + (Away * AwayLength), Corner + (Away * AwayLength),
        };

        /// <summary>Whether a point stands inside the hurdles.</summary>
        public bool Holds(Vector2 at)
        {
            float a = (at - Corner).Dot(Along), d = (at - Corner).Dot(Away);
            return a > 0f && a < AlongLength && d > 0f && d < AwayLength;
        }
    }

    /// <summary>The hurdles stand this far outside the outermost sheep, in tiles.</summary>
    private const float PenMargin = 0.05f;

    /// <summary>
    /// ⭐ Pure (A413): the fold's pen for <paramref name="room"/> head, from the herdsman's <paramref name="feet"/> standing on the fold
    /// (his figure stands up from below his map point, so his feet are not the fold tile's middle — the first render had him in the pen) (the pasture's room, D1066, so it is the same size all summer), set
    /// on the fold tile's far side from the barn, its gate at the corner by the herdsman's hand — his right, or his left when the pen is
    /// on his left (the probe found the sheep walking round him) — he stands on the fold tile, the pen just past him, the next sheep a
    /// step from his hand. Roughly square in tiles.
    /// </summary>
    internal static FoldPen PenAt(Vector2 feet, Vector2 barn, int room)
    {
        Vector2 off = feet - barn;
        bool sideways = Mathf.Abs(off.X) > Mathf.Abs(off.Y);
        Vector2 away = sideways ? new Vector2(Mathf.Sign(off.X), 0f) : new Vector2(0f, off.Y < 0f ? -1f : 1f);
        float side = sideways && away.X < 0f ? -1f : 1f;
        Vector2 hand = HandAt(feet, side);
        int head = Math.Max(1, room);
        int across = Math.Max(2, (int)Mathf.Ceil(Mathf.Sqrt(head * PenDeep / PenAcross)));
        int deep = Math.Max(2, (head + across - 1) / across);

        Vector2 along;
        Vector2 gate;
        float alongStep, awayStep;
        int alongCount, awayCount;
        if (!sideways)
        {
            // Below or above him: the cells run leftward from the gate at his right hand, rows going away.
            along = new Vector2(-1f, 0f);
            (alongStep, awayStep, alongCount, awayCount) = (PenAcross, PenDeep, across, deep);
            gate = new Vector2(hand.X, feet.Y + (away.Y > 0f ? 0.22f : -0.30f));
        }
        else
        {
            // Beside him: the cells run down from his hand's height, columns going away.
            along = new Vector2(0f, 1f);
            (alongStep, awayStep, alongCount, awayCount) = (PenDeep, PenAcross, deep, across);
            gate = new Vector2(hand.X + (0.22f * away.X), hand.Y);
        }

        Vector2 first = gate + (away * awayStep * 0.5f);
        Vector2 corner = first - (along * ((alongStep * 0.5f) + PenMargin)) - (away * ((awayStep * 0.5f) + PenMargin));
        return new FoldPen(first, along, away, alongStep, awayStep, alongCount, awayCount, corner,
            (alongCount * alongStep) + (2f * PenMargin), (awayCount * awayStep) + (2f * PenMargin), side, hand);
    }

    /// <summary>Pure (A413): where the sheep at a herdsman's hand stands, from his feet, in tiles — beside him, on <paramref name="side"/>.</summary>
    internal static Vector2 HandAt(Vector2 feet, float side) => feet + new Vector2(ShepherdBeside * side, -0.04f);

    /// <summary>
    /// ⭐ Pure (A413): where the sheep <paramref name="rank"/>th in the queue stands — rank 0 at the gate, then along the gate's side
    /// and back the next row, a snake, so stepping up the queue is always a step to the next cell, never across the pen.
    /// </summary>
    internal static Vector2 PenPlace(FoldPen pen, int rank)
    {
        int row = rank / pen.AlongCount;
        int cell = rank % pen.AlongCount;
        if ((row & 1) == 1)
        {
            cell = pen.AlongCount - 1 - cell;
        }

        return pen.First + (pen.Along * cell * pen.AlongStep) + (pen.Away * row * pen.AwayStep);
    }

    /// <summary>A sheep's place this frame, in tiles; how far it has walked (its legs' phase); whether it is walking.</summary>
    internal readonly record struct SheepStep(Vector2 At, float Walked, bool Walking);

    private static float Eased(float t)
    {
        float s = Mathf.Clamp(t, 0f, 1f);
        return s * s * (3f - (2f * s));
    }

    /// <summary>
    /// ⭐ Pure (A413): a sheep waiting in the fold — come in from its grazing at <see cref="GatherPace"/> since the hurdles went up
    /// (<paramref name="sinceUp"/> ticks), then stepping up the queue from last tick's cell to this tick's: the ones nearer the gate
    /// first, the step running back through the queue as it does in a crowd.
    /// </summary>
    internal static SheepStep InThePen(Vector2 grazing, Vector2 cellBefore, Vector2 cellNow, int rankNow, double sinceUp, float alpha)
    {
        float start = Mathf.Min(0.5f, 0.06f * rankNow);
        float stepped = cellBefore.DistanceSquaredTo(cellNow) < 1e-8f ? 1f : Eased((alpha - start) / (1f - start));
        Vector2 cell = cellBefore.Lerp(cellNow, stepped);
        float far = grazing.DistanceTo(cell);
        float come = (float)(Math.Max(0.0, sinceUp) * GatherPace);
        if (come < far)
        {
            return new SheepStep(grazing.Lerp(cell, come / far), come, true);
        }

        return new SheepStep(cell, stepped * cellBefore.DistanceTo(cellNow), stepped is > 0f and < 1f);
    }

    /// <summary>
    /// ⭐ Pure (A413): the sheep a herdsman takes, walking out of the fold to his right hand by the curve he slows to a stop by
    /// (<see cref="ShepherdComes"/>), there before the shears begin (<see cref="SnipsFrom"/>).
    /// </summary>
    internal static SheepStep OutToHim(Vector2 from, Vector2 hand, float alpha)
    {
        float come = ShepherdComes(alpha);
        return new SheepStep(from.Lerp(hand, come), come * from.DistanceTo(hand), come < 1f);
    }

    /// <summary>
    /// ⭐ Pure (A413): a sheep let go — shorn at his hand, or the fold taken down — walking back to its grazing at
    /// <see cref="SheepPace"/>, <paramref name="since"/> ticks after; at it, it grazes as the rest do.
    /// </summary>
    internal static SheepStep OffToGraze(Vector2 from, Vector2 grazing, double since)
    {
        float far = from.DistanceTo(grazing);
        float gone = (float)(Math.Max(0.0, since) * SheepPace);
        return gone >= far ? new SheepStep(grazing, far, false) : new SheepStep(from.Lerp(grazing, gone / far), gone, true);
    }

    /// <summary>
    /// ⭐ Pure (A413, F1 A): whether a barn's hurdles are up — a fleeced flock owed its shearing (summer, a head unshorn), a hand to
    /// shear it, and a fold to stand them on. Without a hand the flock grazes on; nobody gathers it.
    /// </summary>
    internal static bool FoldIsUp(bool fleeced, bool owed, int hands, bool hasFold) => fleeced && owed && hands > 0 && hasFold;

    /// <summary>
    /// Where a shorn head's fleece is laid by the fold (A413): past the sheep at his hand, away from the pen and from him — a little
    /// further or nearer, and up or down, by its seed.
    /// </summary>
    internal static Vector2 FleeceByTheFold(FoldPen pen, uint seed)
    {
        Vector2 outward = pen.Away.Y != 0f ? -pen.Along : pen.Along;
        Vector2 across = new(Mathf.Abs(outward.Y), Mathf.Abs(outward.X));
        return pen.Hand + (outward * (0.34f + (((seed >> 2) % 4) * 0.08f))) + (across * ((((seed >> 5) % 3) - 1f) * 0.06f));
    }

    /// <summary>
    /// What the view keeps of a barn's fold between ticks (A413): its queue last tick and this (head to rank), the sheep let go and
    /// walking back to their grazing (head to the tick and the place), and since when the hurdles have been up.
    /// </summary>
    private sealed class FoldWatch
    {
        public bool Up;
        public double UpSince;
        public long Frontier = -1;
        public int Drawn = -1;
        public Dictionary<int, int> RanksBefore = new(), RanksNow = new();
        public readonly Dictionary<int, (ulong Tick, Vector2 From)> LetGo = new();
    }

    private readonly Dictionary<int, FoldWatch> _foldWatches = new();

    /// <summary>The tick the season began on.</summary>
    private static ulong SeasonBegan(SimWorld world) =>
        world.Tick - (((ulong)(world.Clock.DayOfSeason - 1) * (ulong)world.Config.TicksPerDay) + (world.Tick % (ulong)world.Config.TicksPerDay));

    private FoldPen? PenOf(SimWorld world, Workplace barn) =>
        world.ShearingFold(barn) is GridPos fold
            ? PenAt(new Vector2(fold.X, fold.Y + FeetBelow(LifeStage.Adult)), new Vector2(barn.Tile.X, barn.Tile.Y), world.PastureFor(barn))
            : null;

    /// <summary>How far below a person's map point their feet are drawn, in tiles, at this zoom.</summary>
    private float FeetBelow(LifeStage stage) => PersonPixels * PersonPainter.HeightOf(stage) * PersonPointUp / _pixelsPerTile;

    /// <summary>
    /// ⭐ Notes each fleeced barn's fold once a tick (A413), with the glide's own bookkeeping — never per frame: the queue (rebuilt only
    /// when the frontier or the drawn head moves), the sheep shorn since last tick let go from the herdsman's hand, and when the hurdles
    /// come down, the queue let go from where it stood.
    /// </summary>
    private void NoteTheFolds(SimWorld world)
    {
        var seen = new HashSet<int>();
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            if (world.Workplaces[i] is not { Kind: JobKind.Herdsman, IsSite: false } barn || world.AnimalOf(barn) is not { FleecePerHead: > 0 })
            {
                continue;
            }

            seen.Add(barn.Id);
            bool fresh = !_foldWatches.TryGetValue(barn.Id, out FoldWatch? watch);
            watch ??= _foldWatches[barn.Id] = new FoldWatch();
            FoldPen? pen = PenOf(world, barn);
            bool up = FoldIsUp(true, world.ShearIsOwed(barn), barn.WorkerIds.Count, pen is not null);
            int drawn = HeadOnThePasture(barn.HerdHead, world.PastureFor(barn));

            // Up since the season began when first seen (a save loaded mid-shearing finds the flock gathered); since now when they go up.
            if (up && !watch.Up)
            {
                watch.UpSince = fresh ? SeasonBegan(world) : world.Tick;
            }

            if (!up && watch.Up && pen is FoldPen standing)
            {
                foreach ((int head, int rank) in watch.RanksNow)
                {
                    watch.LetGo[head] = (world.Tick, PenPlace(standing, rank));
                }
            }

            watch.RanksBefore = watch.RanksNow;
            if (!up)
            {
                watch.RanksNow = new Dictionary<int, int>();
                watch.Frontier = -1;
            }
            else if (watch.Frontier != barn.ShearFrontier || watch.Drawn != drawn)
            {
                FlockAtWork flock = FlockOf(world, barn);
                if (watch.Frontier >= 0 && barn.ShearFrontier > watch.Frontier)
                {
                    for (int head = 0; head < drawn && head < flock.Keys.Length; head++)
                    {
                        if (flock.Keys[head] >= watch.Frontier && flock.Keys[head] < barn.ShearFrontier)
                        {
                            watch.LetGo[head] = (world.Tick, HandThatHad(world, barn, head, pen!.Value) ?? PenPlace(pen!.Value, 0));
                        }
                    }
                }

                var waiting = new List<int>();
                for (int head = 0; head < drawn && head < flock.Keys.Length; head++)
                {
                    if (flock.Keys[head] >= barn.ShearFrontier)
                    {
                        waiting.Add(head);
                    }
                }

                waiting.Sort((x, y) => flock.Keys[x].CompareTo(flock.Keys[y]));
                watch.RanksNow = new Dictionary<int, int>();
                for (int rank = 0; rank < waiting.Count; rank++)
                {
                    watch.RanksNow[waiting[rank]] = rank;
                }

                watch.Frontier = barn.ShearFrontier;
                watch.Drawn = drawn;
            }

            // A sheep back at its grazing is forgotten (it walks a tile a tick; no pasture is thirty across), and any past the drawn head.
            foreach (int head in watch.LetGo.Where(g => world.Tick - g.Value.Tick > 30 || g.Key >= drawn).Select(g => g.Key).ToList())
            {
                watch.LetGo.Remove(head);
            }

            watch.Up = up;
        }

        foreach (int gone in _foldWatches.Keys.Where(id => !seen.Contains(id)).ToList())
        {
            _foldWatches.Remove(gone);
        }
    }

    /// <summary>Where the sheep at a herdsman's hand stands, in tiles: by his drawn feet, on the pen's side of him.</summary>
    private Vector2 HandOf(Villager herdsman, FoldPen pen) =>
        HandAt(DrawnTile(herdsman) + new Vector2(0f, FeetBelow(herdsman.LifeStage)), pen.HandSide);

    /// <summary>The hand of the herdsman who had a head at the tick before — where a sheep just shorn stands.</summary>
    private Vector2? HandThatHad(SimWorld world, Workplace barn, int head, FoldPen pen)
    {
        foreach ((int id, (AtBeast? before, AtBeast? now)) in _shepherdStops)
        {
            if ((before is { } b && b.Barn == barn.Id && b.Head == head) || (now is { } n && n.Barn == barn.Id && n.Head == head))
            {
                return world.FindVillager(id) is { Alive: true } herdsman ? HandOf(herdsman, pen) : null;
            }
        }

        return null;
    }

    /// <summary>The heads at a barn's herdsmen's hands this frame (A413): head to the herdsman, and whether he is shearing it.</summary>
    private Dictionary<int, (Villager Herdsman, bool Shearing, bool Same)> AtTheHands(SimWorld world, Workplace barn)
    {
        var held = new Dictionary<int, (Villager, bool, bool)>();
        foreach ((int id, (AtBeast? before, AtBeast? now)) in _shepherdStops)
        {
            if (now is { } n && n.Barn == barn.Id && world.FindVillager(id) is { Alive: true } herdsman)
            {
                held[n.Head] = (herdsman, herdsman.State == VillagerState.Shearing, before == now);
            }
        }

        return held;
    }

    /// <summary>
    /// ⭐ A barn's fold drawn (A413): the hurdles, the fleeces laid outside the gate, and every drawn head — waiting in the fold, at a
    /// herdsman's hand, let go and walking back, or grazing — back to front, the pen's near side over the sheep inside it. Returns
    /// false when the barn has no fold to draw (its hurdles down and nobody walking back), and the herd is drawn as ever.
    /// </summary>
    private bool DrawTheFold(Workplace barn, List<Vector2> spots, List<Vector2> next, double season)
    {
        SimWorld world = _world!;
        if (!_foldWatches.TryGetValue(barn.Id, out FoldWatch? watch) || (!watch.Up && watch.LetGo.Count == 0) || PenOf(world, barn) is not FoldPen pen)
        {
            return false;
        }

        float alpha = (float)_alpha;
        double sinceUp = (world.Tick - Math.Min(world.Tick, (ulong)watch.UpSince)) + _alpha;
        var held = AtTheHands(world, barn);
        List<(int Beast, float Done)> under = watch.Up ? UnderTheShears(world, barn) : new();
        List<int> lying = watch.Up ? FleecesOnTheGrass(world, barn) : new List<int>();

        // The place of head b at a moment of this tick (the glide's alpha), and its look's facing when it stands.
        SheepStep PlaceOf(int b, float a, out float? faces)
        {
            faces = null;
            Vector2 grazing = spots[b].Lerp(next[b], a - alpha);
            if (held.TryGetValue(b, out var hand) && hand.Shearing && watch.Up)
            {
                faces = -pen.HandSide; // turned to him
                Vector2 to = HandOf(hand.Herdsman, pen);
                if (hand.Same)
                {
                    return new SheepStep(to, 0f, false);
                }

                int before = watch.RanksBefore.TryGetValue(b, out int r) ? r : 0;
                Vector2 from = InThePen(grazing, PenPlace(pen, before), PenPlace(pen, before), before, sinceUp, 1f).At;
                return OutToHim(from, to, a);
            }

            if (watch.LetGo.TryGetValue(b, out var let))
            {
                SheepStep off = OffToGraze(let.From, grazing, (world.Tick - let.Tick) + a);
                if (off.Walking)
                {
                    return off;
                }
            }

            if (watch.Up && watch.RanksNow.TryGetValue(b, out int now))
            {
                int was = watch.RanksBefore.TryGetValue(b, out int r) ? r : now;
                return InThePen(grazing, PenPlace(pen, was), PenPlace(pen, now), now, sinceUp - alpha + a, a);
            }

            if (held.TryGetValue(b, out var tender) && !tender.Shearing)
            {
                faces = DrawnTile(tender.Herdsman).X >= grazing.X ? 1f : -1f; // H1: the beast he tends turns to him
            }

            return new SheepStep(grazing, 0f, false);
        }

        var underAt = under.ToDictionary(u => u.Beast, u => u.Done);
        bool walking = false;
        var drawn = new List<(Vector2 At, BeastLook Look, float Facing, bool Grazing, float Step, uint Seed)>();
        bool summer = world.Clock.Season == Season.Summer;
        for (int b = 0; b < spots.Count && b < next.Count; b++)
        {
            uint seed = SimWorld.HerdScatter(barn.Id, b);
            SheepStep here = PlaceOf(b, alpha, out float? faces);
            float facing = faces ?? FacingOf(spots[b], next[b], seed);
            bool grazing = Grazes(spots[b].DistanceTo(next[b]));
            float step = (float)(season * 0.35) + ((seed % 100) / 100f);
            if (here.Walking)
            {
                walking = true;
                SheepStep on = PlaceOf(b, alpha + 0.04f, out _);
                facing = FacingOf(here.At, on.At, seed);
                (grazing, step) = (false, here.Walked / SheepStride);
            }
            else if (watch.Up && (watch.RanksNow.ContainsKey(b) || held.ContainsKey(b)))
            {
                // Waiting in the fold, or at his hand: standing, the odd one with its head down at the trampled grass.
                (grazing, step) = (seed % 3 == 0 && !held.ContainsKey(b), 0f);
            }

            BeastLook look = LookOf(fleeced: true, summer && world.IsShorn(barn, b))!;
            look = underAt.TryGetValue(b, out float shorn) ? Between(Sheep, ShornSheep, shorn) : look;
            drawn.Add((here.At, look, facing, grazing, step, seed));
        }

        // ⭐ The hurdles come down when the last sheep let go is back at its grazing (F1 A: taken down when the shearing is done).
        if (!watch.Up && !walking)
        {
            return false;
        }

        // The fleeces first, on the grass outside the gate: the last shorn, and the one coming off now.
        for (int b = 0; b < spots.Count; b++)
        {
            float grown = underAt.TryGetValue(b, out float done) ? done : lying.Contains(b) ? 1f : 0f;
            if (grown > 0.05f)
            {
                DrawAFleeceOnTheGrass(ToScreen(FleeceByTheFold(pen, SimWorld.HerdScatter(barn.Id, b))), grown);
            }
        }

        // Back to front: the pen's far side and its ends, the sheep behind its near side, the near side, the rest.
        drawn.Sort((x, y) => x.At.Y.CompareTo(y.At.Y));
        Vector2[] c = pen.Corners;
        float front = Mathf.Max(Mathf.Max(c[0].Y, c[1].Y), Mathf.Max(c[2].Y, c[3].Y));
        var sides = new List<(Vector2 From, Vector2 To)>
        {
            (c[0] + (pen.Along * (pen.AlongStep + PenMargin)), c[1]), (c[1], c[2]), (c[2], c[3]), (c[3], c[0]),
        };
        bool IsFront((Vector2 From, Vector2 To) s) => Mathf.Abs(s.From.Y - front) < 0.01f && Mathf.Abs(s.To.Y - front) < 0.01f;

        // The gate: one hurdle swung open on its post at the corner, out toward the herdsman.
        Vector2 gateOpen = c[0] - (pen.Away * pen.AlongStep * 0.85f) + (pen.Along * 0.04f);
        bool gateFront = c[0].Y >= front - 0.01f && gateOpen.Y >= front - 0.01f;
        foreach (var side in sides.Where(s => !IsFront(s)))
        {
            DrawAHurdle(side.From, side.To);
        }

        if (!gateFront)
        {
            DrawAHurdle(c[0], gateOpen);
        }

        int k = 0;
        for (; k < drawn.Count && drawn[k].At.Y < front; k++)
        {
            DrawTheLook(ToScreen(drawn[k].At), drawn[k].Look, drawn[k].Facing, drawn[k].Grazing, drawn[k].Step, drawn[k].Seed);
        }

        foreach (var side in sides.Where(IsFront))
        {
            DrawAHurdle(side.From, side.To);
        }

        if (gateFront)
        {
            DrawAHurdle(c[0], gateOpen);
        }

        for (; k < drawn.Count; k++)
        {
            DrawTheLook(ToScreen(drawn[k].At), drawn[k].Look, drawn[k].Facing, drawn[k].Grazing, drawn[k].Step, drawn[k].Seed);
        }

        return true;
    }

    private static readonly Color Wattle = new("#8a6a44"), WattleRod = new("#6c5032"), HurdleStake = new("#4e3a26");

    /// <summary>
    /// One run of hurdles from <paramref name="from"/> to <paramref name="to"/> (tiles, on the ground): woven hazel panels standing a
    /// sheep's height, stakes at their joins — the wash of the weave, its rods, the stakes, edged as the sheep are.
    /// </summary>
    private void DrawAHurdle(Vector2 from, Vector2 to)
    {
        float u = _pixelsPerTile;
        Vector2 a = ToScreen(from), b = ToScreen(to);
        var up = new Vector2(0f, -0.15f * u);
        float line = Mathf.Max(1f, u * 0.02f);
        if (Mathf.Abs(b.X - a.X) > 1f)
        {
            DrawColoredPolygon(new[] { a, b, b + up, a + up }, AtNight(Wattle with { A = 0.78f }));
        }

        int stakes = Math.Max(1, Mathf.CeilToInt(from.DistanceTo(to) / 0.32f));
        for (int r = 1; r <= 3; r++)
        {
            var rod = new Vector2[(stakes * 4) + 1];
            for (int s = 0; s < rod.Length; s++)
            {
                float t = s / (float)(rod.Length - 1);
                float weave = Mathf.Sin((t * stakes * 4f * Mathf.Pi) + r) * 0.012f * u;
                rod[s] = a.Lerp(b, t) + (up * (r / 3.6f)) + new Vector2(0f, weave);
            }

            DrawPolyline(rod, AtNight(WattleRod), line, true);
        }

        for (int s = 0; s <= stakes; s++)
        {
            Vector2 foot = a.Lerp(b, s / (float)stakes);
            DrawLine(foot + new Vector2(0f, 0.01f * u), foot + (up * 1.15f), AtNight(HurdleStake), line * 1.5f, true);
        }

        DrawLine(a + up, b + up, AtNight(BeastInk with { A = 0.6f }), line, true);
    }
}
