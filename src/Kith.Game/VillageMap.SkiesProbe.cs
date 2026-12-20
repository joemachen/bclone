using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The probe's two sky lines (A520, <c>specs/skies.md §7</c>): what the birds and the fish promise, asked of the pure functions
/// the drawing draws from. ⚠️ No probe draws a frame (D340): how they look is the window's evidence. (The rain's and the cloud
/// frame's lines went with them, on hold at Joe's word, A521.)
/// </summary>
public partial class VillageMap
{
    /// <summary>The middles of the four seasons, in seasons into the year.</summary>
    private static readonly double[] SeasonMiddles = { 0.5, 1.5, 2.5, 3.5 };

    /// <summary>⭐ The probe's <c>birds:</c> line.</summary>
    internal string TheBirdsHold()
    {
        if (_world is null)
        {
            return "[widths] birds: ⛔ no world";
        }

        var faults = new List<string>();
        try
        {
            // (1) The geese by season: north in spring, south in autumn, none in summer or winter, none at a window's edges.
            for (double into = 0.0; into < 4.0; into += 0.01)
            {
                (float share, int heading) = SkeinsAt(into);
                bool spring = into > SpringSkeins.From && into < SpringSkeins.To, autumn = into > AutumnSkeins.From && into < AutumnSkeins.To;
                if ((share > 0f) != (spring || autumn) || (spring && heading != -1) || (autumn && heading != 1) || share > SkeinMostShare)
                {
                    faults.Add($"the geese at {into:0.00} seasons into the year: share {share:0.###} heading {heading} (want north in spring's window, south in autumn's, none else)");
                    break;
                }
            }

            // (2) Skeins fly, the right way, the right size; none in summer or winter; the V behind its leader.
            int skeinsSeen = 0;
            foreach ((double into, int heading) in new[] { (0.5, -1), (2.5, 1) })
            {
                var passes = new HashSet<(int, long)>();
                for (double clock = 0; clock < 600; clock += 2)
                {
                    foreach (Skein s in SkeinsOver(clock, into, -60, -40, 80, 0, 6))
                    {
                        passes.Add((s.Lane, s.Pass));
                        if (Math.Sign(s.Way.Y) != heading || s.Geese < SkeinLeast || s.Geese > SkeinMost || s.Shows <= 0f)
                        {
                            faults.Add($"a skein at {into} flies {s.Way} with {s.Geese} geese (want heading {heading}, {SkeinLeast}–{SkeinMost})");
                        }
                    }
                }

                skeinsSeen += passes.Count;
                if (passes.Count == 0)
                {
                    faults.Add($"no skein crosses the valley in ten minutes at {into} seasons into the year");
                }
            }

            foreach (double into in new[] { 1.5, 3.5 })
            {
                for (double clock = 0; clock < 600; clock += 2)
                {
                    if (SkeinsOver(clock, into, -60, -40, 80, 0, 6).Count > 0)
                    {
                        faults.Add($"geese fly at {into} seasons into the year (want none in summer or winter)");
                        break;
                    }
                }
            }

            for (int j = 1; j < SkeinMost; j++)
            {
                Vector2 place = PlaceInTheV(j);
                if (place.Y <= 0f || (j % 2 == 1 ? place.X >= 0f : place.X <= 0f) || PlaceInTheV(j + 1).Y < place.Y)
                {
                    faults.Add($"goose {j} flies at {place} in the V (want behind the leader, the sides by turns, each rank further back)");
                    break;
                }
            }

            // (3) The caps: however wide the view and however busy the season, never more than the cap — and the cap is reached.
            // The skeins' cap is asked over a strip 600 tiles wide (27 lanes): a valley the probe's size never holds more than four
            // in view, so there the cap would never be reached and a cap lifted would score zero (it did, A520's first red-check).
            var wide = new Rect2(-300, -40, 600, 80);
            int mostSkeins = 0;
            for (double clock = 0; clock < 600; clock += 5)
            {
                mostSkeins = Math.Max(mostSkeins, SkeinsInView(clock, 0.5, -300, -40, 600, 80, wide).Count);
            }

            GridPos[] flockHomes = HomesIn(-60, 60, -40, 40, FlockLivesAt, _ => true), crowHomes = HomesIn(-60, 60, -40, 40, CrowsLiveAt, _ => true);
            int mostFlocks = 0, mostCrows = 0;
            for (double clock = 0; clock < 120; clock += 1)
            {
                mostFlocks = Math.Max(mostFlocks, FlocksInView(flockHomes, -60, 60, -40, 40, clock, 0.5).Count);
                mostCrows = Math.Max(mostCrows, CrowsInView(crowHomes, -60, 60, -40, 40, 2.5).Sum(p => p.Crows));
            }

            if (mostSkeins != SkeinsDrawnAtMost || mostFlocks != FlocksDrawnAtMost || mostCrows > CrowsDrawnAtMost || mostCrows < CrowsDrawnAtMost - 3)
            {
                faults.Add($"the caps: {mostSkeins} skeins (want the cap {SkeinsDrawnAtMost} reached over a strip 600 tiles wide), {mostFlocks} flocks (want the cap {FlocksDrawnAtMost} reached in a wood the valley's size), {mostCrows} crows (want within 3 of the cap {CrowsDrawnAtMost}, never over)");
            }

            // (4) The small birds by season: spring busiest, winter fewest but not none; a flock settles only in the woods, or at home.
            var flights = new int[4];
            for (int s = 0; s < 4; s++)
            {
                for (double clock = 0; clock < 600; clock += 0.5)
                {
                    for (uint seed = 1; seed <= 40; seed++)
                    {
                        if (FlockFlyingAt(seed * 2654435761u, clock, SeasonMiddles[s]) is FlockFlight f && f.Shows > 0f)
                        {
                            flights[s]++;
                        }
                    }
                }
            }

            if (!(flights[0] > flights[1] && flights[1] > flights[2] && flights[2] > flights[3] && flights[3] > 0 && flights[3] * 3 < flights[0]))
            {
                faults.Add($"the small birds' flights by season {string.Join("/", flights)} (want spring > summer > autumn > winter > 0, winter under a third of spring)");
            }

            int settled = 0;
            foreach (GridPos home in new[] { new GridPos(0, 0), new GridPos(-20, 10), new GridPos(25, -15), new GridPos(-40, -30) })
            {
                for (long round = 0; round < 200; round++)
                {
                    Vector2 tree = FlockTreeAfter(home, round, IsWoodland);
                    var at = new GridPos(Mathf.RoundToInt(tree.X), Mathf.RoundToInt(tree.Y));
                    if (at != home && (!IsWoodland(at) || Math.Abs(at.X - home.X) > FlockReachTiles || Math.Abs(at.Y - home.Y) > FlockReachTiles))
                    {
                        faults.Add($"a flock from {home} settles at {tree} (want a wooded tile within {FlockReachTiles}, or home)");
                        break;
                    }

                    settled += at != home ? 1 : 0;
                }
            }

            // (5) The crows: only at harvest, only on the fields.
            for (double into = 0.0; into < 4.0; into += 0.01)
            {
                bool harvest = into > 2.03 && into < 3.5;
                if ((CrowsAt(into) > 0f) != harvest)
                {
                    faults.Add($"crows at {into:0.00} seasons into the year: {CrowsAt(into):0.###} (want some from autumn's first days to winter's middle, none else)");
                    break;
                }
            }

            if (CrowsInView(crowHomes, -60, 60, -40, 40, 1.5).Count > 0 || CrowsInView(HomesIn(-60, 60, -40, 40, CrowsLiveAt, _ => false), -60, 60, -40, 40, 2.5).Count > 0
                || Enum.GetValues<Terrain>().Count(CrowsGlean) != 3 || !CrowsGlean(Terrain.Ripe) || CrowsGlean(Terrain.Forest))
            {
                faults.Add("crows out of the harvest, or off the fields (want only on Field, Sown and Ripe ground, and only at harvest)");
            }

            // (7) The kept homes (CLAUDE.md: nothing derivable walked a frame): on this valley each on its own ground, the whole map's
            // that a walk of it finds, the same arrays asked again while the land has not changed, and walked again when it has (asked
            // at a generation of the probe's own: the world's land is not touched).
            int generation = _world.TerrainGeneration;
            (GridPos[] fishAt, GridPos[] flocksAt, GridPos[] crowsAt, GridPos[] fowlAt) = SkyHomesAt(_world, generation);
            bool keptWhileStill = ReferenceEquals(SkyHomesAt(_world, generation).Flocks, flocksAt);
            bool walkedWhenChanged = !ReferenceEquals(SkyHomesAt(_world, generation + 1_000_000).Flocks, flocksAt);
            _ = SkyHomes();
            GeneratedMap valley = _world.Map;
            int walked = HomesIn(valley.MinX, valley.MinX + valley.Width - 1, valley.MinY, valley.MinY + valley.Height - 1, FlockLivesAt, IsWoodland).Length;
            if (fishAt.Any(t => !IsWater(t)) || flocksAt.Any(t => !IsWoodland(t)) || crowsAt.Any(t => !CrowsGlean(valley.TerrainAt(t)))
                || fishAt.Length == 0 || flocksAt.Length == 0 || flocksAt.Length != walked || !keptWhileStill || !walkedWhenChanged
                || Enumerable.Range(0, 60).Any(c => FlocksInView(flocksAt, 999, 999, 999, 999, c, 0.5).Count > 0))
            {
                faults.Add($"the kept homes: {fishAt.Length} fish, {flocksAt.Length} flocks ({walked} by a walk), {crowsAt.Length} crows (want each on its own ground, all of them, kept {keptWhileStill} while the land is still and walked again {walkedWhenChanged} when it changes, and none drawn out of the view)");
            }

            // (8) The ducks fly now and then (A538, §2.4).
            (List<string> duckFaults, string ducksSeen) = TheDucksFlyAsTheyShould(fowlAt, flocksAt);
            faults.AddRange(duckFaults);

            // (6) A pure function of the clock: the same moment, the same birds.
            if (SkeinsOver(123.4, 0.5, -60, -40, 80, 0, 6).Count != SkeinsOver(123.4, 0.5, -60, -40, 80, 0, 6).Count
                || FlockFlyingAt(77u, 50.5, 0.5) != FlockFlyingAt(77u, 50.5, 0.5))
            {
                faults.Add("the same moment gave different birds");
            }

            return faults.Count == 0
                ? $"[widths] birds: ✅ geese north in spring and south in autumn only ({skeinsSeen} skeins over ten minutes of each), the V behind its leader; small birds busiest in spring, fewest in winter ({string.Join("/", flights)} flights), settling only in the woods ({settled} moves on this valley); crows only at harvest and only on the fields; the caps held ({mostSkeins} skeins, {mostFlocks} flocks, {mostCrows} crows); homes kept until the land changes ({fishAt.Length} fish, {flocksAt.Length} flocks, {crowsAt.Length} crows on this valley); {ducksSeen}; the same moment the same birds"
                : $"[widths] birds: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            // Trap 33: a probe line that throws never reaches `done.` and leaves a headless Godot running.
            return $"[widths] birds: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }

    /// <summary>⭐ The probe's <c>fish jumps:</c> line.</summary>
    internal string TheFishJumpsHold()
    {
        if (_world is null)
        {
            return "[widths] fish jumps: ⛔ no world";
        }

        var faults = new List<string>();
        try
        {
            // (1) By season: summer's most, winter's fewest but some. Counted as jumps begun, over a stretch of water and ten minutes.
            var jumps = new int[4];
            for (int s = 0; s < 4; s++)
            {
                for (int x = 0; x < 30; x++)
                {
                    for (int y = 0; y < 10; y++)
                    {
                        double last = -10;
                        for (double clock = 0; clock < 600; clock += 0.25)
                        {
                            if (FishJumpAt(new GridPos(x, y), clock, SeasonMiddles[s]) is FishJump j && j.Through < 0.34f && clock - last > 2)
                            {
                                jumps[s]++;
                                last = clock;
                            }
                        }
                    }
                }
            }

            if (!(jumps[1] > jumps[0] && jumps[1] > jumps[2] && jumps[3] > 0 && jumps[3] * 3 < jumps[0]))
            {
                faults.Add($"jumps by season {string.Join("/", jumps)} (want summer's most, winter's fewest but some, under a third of spring's)");
            }

            // (2) Only on the water, and the cap: none where nothing is water; never more than the cap; the cap reached in a busy summer.
            GridPos[] fishHomes = HomesIn(-60, 60, -40, 40, FishLivesAt, _ => true), dryHomes = HomesIn(-60, 60, -40, 40, FishLivesAt, _ => false);
            int most = 0, onDry = 0;
            for (double clock = 0; clock < 120; clock += 0.5)
            {
                most = Math.Max(most, FishJumpsInView(fishHomes, -60, 60, -40, 40, clock, 1.5, _ => true).Count);
                onDry += FishJumpsInView(dryHomes, -60, 60, -40, 40, clock, 1.5, _ => true).Count
                    + FishJumpsInView(fishHomes, -60, 60, -40, 40, clock, 1.5, _ => false).Count;
            }

            if (most != FishJumpsDrawnAtMost || onDry > 0)
            {
                faults.Add($"{most} jumps at the busiest in a valley of water (want the cap, {FishJumpsDrawnAtMost}), {onDry} on dry ground (want none)");
            }

            // (3) A jump keeps its shape: it leaves and enters the water a short way apart, on its own tile, leaps then rings.
            int checkedJumps = 0;
            for (double clock = 0; clock < 600 && checkedJumps < 200; clock += 0.37)
            {
                var tile = new GridPos((int)(clock * 7) % 23, (int)(clock * 3) % 11);
                if (FishJumpAt(tile, clock, 1.5) is FishJump j)
                {
                    checkedJumps++;
                    float apart = j.Leaves.DistanceTo(j.Enters);
                    if (j.Through < 0f || j.Through > ((FishLeapSeconds + FishRingSeconds) / FishLeapSeconds) + 1e-3 || apart < 0.15f || apart > 0.4f
                        || j.Leaves.DistanceTo(new Vector2(tile.X, tile.Y)) > 0.45f || j.High <= 0f)
                    {
                        faults.Add($"a jump at {tile}: {j} (want through 0 to its rings' end, 0.15–0.4 tiles from where it leaves to where it enters, on its own tile)");
                        break;
                    }
                }
            }

            if (checkedJumps == 0)
            {
                faults.Add("no jump to check in ten minutes of summer");
            }

            return faults.Count == 0
                ? $"[widths] fish jumps: ✅ by season {string.Join("/", jumps)} jumps (summer's most, winter's few), never on dry ground, at most {FishJumpsDrawnAtMost} at once (reached), every jump a short leap on its own water then its rings ({checkedJumps} checked); the same everywhere on the water — the sim keeps no fish in it"
                : $"[widths] fish jumps: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] fish jumps: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
