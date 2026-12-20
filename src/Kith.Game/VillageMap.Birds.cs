using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE BIRDS, BY SEASON (A520, <c>specs/skies.md §2</c>; Joe, 2026-12-17: <i>"Birds flying, taking off, landing (seasonally)"</i>).
/// Three kinds, each telling the season without a label: <b>geese</b> in a V, crossing the valley high up — northward in spring,
/// southward in autumn, never in summer or winter; <b>small birds</b> in the woods, a flock flushing from one tree and settling in
/// another — busiest in spring, few in winter; <b>crows</b> on the fields at harvest, pecking the stubble and lifting to another
/// patch now and then. ⛔ <b>The view's, never the sim's</b>: nothing here is kept, saved or hashed. Where a flock lives is its tile's
/// own scramble (as the deer's, A298); when it flies is a pure function of the people's clock (<see cref="_peopleClock"/>: the game's
/// speed capped at 1.5×, still while paused) and the season of the tick; the land read is the terrain of the few tiles a flock
/// flies between, asked only while it flies. Drawn only with the watercolour on (<see cref="PaintsPeople"/>), as the wild animals are.
/// </remarks>
public partial class VillageMap
{
    // ---------------------------------------------------------------
    //  The year, as the birds read it
    // ---------------------------------------------------------------

    /// <summary>Pure: seasons into the year at <paramref name="tick"/> — 0 spring's first day, 2 autumn's, up to 4.</summary>
    internal static double SeasonsIntoTheYear(double tick, int ticksPerSeason)
    {
        double seasons = tick / Math.Max(1, ticksPerSeason);
        return seasons - (Math.Floor(seasons / 4.0) * 4.0);
    }

    /// <summary>
    /// Pure: a share that moves through the year smoothly — <paramref name="mids"/> is its value at each season's middle (spring,
    /// summer, autumn, winter), and between two middles it runs straight from one to the next, winter's back round to spring's.
    /// So a flock never pops out of the sky at a season's turn: its share slides over the fortnight either side.
    /// </summary>
    internal static float ByTheSeason(double into, ReadOnlySpan<float> mids)
    {
        double at = into - 0.5;
        if (at < 0)
        {
            at += 4.0;
        }

        int i = (int)Math.Floor(at) % 4;
        float f = (float)(at - Math.Floor(at));
        return Mathf.Lerp(mids[i], mids[(i + 1) % 4], f);
    }

    /// <summary>Pure: how much of a thing whose own draw is <paramref name="hash"/> shows when <paramref name="share"/> of them may —
    /// a soft edge rather than a cut, so as a share falls a bird fades out over a few days instead of vanishing mid-flight.</summary>
    internal static float ShowsAtShare(float hash, float share) => Mathf.Clamp((share - hash) / 0.06f, 0f, 1f);

    /// <summary>The valley's light is from the upper left (the terrain's), so a shadow falls to the lower right, as a snowflake's does (A77).</summary>
    private static readonly Vector2 SkyShadowWay = new(0.70710678f, 0.70710678f);

    private static readonly Color GooseInk = new("#3a3833"), SmallBirdInk = new("#2e2620"), SkyShadow = new("#3b4660");

    // ---------------------------------------------------------------
    //  Geese (§2.1): a V high over the valley, north in spring, south in autumn
    // ---------------------------------------------------------------

    /// <summary>The valley is crossed in lanes this many tiles wide, each with its own skeins, so one is never far from the view.</summary>
    internal const float SkeinLaneTiles = 22f;

    /// <summary>A lane's skein is due once in this many seconds of the people's clock; whether it flies is its share (<see cref="SkeinsAt"/>).</summary>
    internal const double SkeinPeriodSeconds = 80.0;

    /// <summary>How fast a skein flies, tiles a second of the people's clock, and how high (its shadow's distance, tiles).</summary>
    internal const float SkeinTilesASecond = 2.0f, SkeinHighTiles = 1.8f;

    /// <summary>The fewest and most geese in a skein.</summary>
    internal const int SkeinLeast = 7, SkeinMost = 11;

    /// <summary>The most skeins drawn in a frame, whatever the view (the cap: never more than this).</summary>
    internal const int SkeinsDrawnAtMost = 4;

    /// <summary>The geese's windows, in seasons into the year: the middle of spring going north, of autumn going south.</summary>
    internal static readonly (double From, double To, int Heading) SpringSkeins = (0.12, 0.88, -1), AutumnSkeins = (2.08, 2.88, 1);

    /// <summary>At the window's middle, the share of due skeins that fly.</summary>
    internal const float SkeinMostShare = 0.6f;

    /// <summary>
    /// ⭐ Pure: the geese at this point of the year — the share of due skeins that fly, and which way: −1 north (up the map) in
    /// spring, +1 south in autumn, 0 and none in summer and winter. Rises and falls over its window (a sine), so the first and last
    /// skeins of a migration are few.
    /// </summary>
    internal static (float Share, int Heading) SkeinsAt(double into)
    {
        foreach ((double from, double to, int heading) in new[] { SpringSkeins, AutumnSkeins })
        {
            if (into > from && into < to)
            {
                return ((float)Math.Sin(Math.PI * (into - from) / (to - from)) * SkeinMostShare, heading);
            }
        }

        return (0f, 0);
    }

    /// <summary>Pure: how many geese fly in lane <paramref name="lane"/>'s skein <paramref name="pass"/>.</summary>
    internal static int GeeseIn(int lane, long pass) =>
        SkeinLeast + (int)(Hash01(lane, (int)pass, 8807) * (SkeinMost - SkeinLeast + 0.999f));

    /// <summary>Pure: where goose <paramref name="j"/> flies in a V behind its leader, in tiles back along the way and out to its side.</summary>
    internal static Vector2 PlaceInTheV(int j)
    {
        if (j == 0)
        {
            return Vector2.Zero;
        }

        int rank = (j + 1) / 2;
        float side = (j % 2 == 1) ? -1f : 1f;
        return new Vector2(side * rank * 0.42f, rank * 0.55f); // x: out to the side, y: back along the way
    }

    /// <summary>One skein in the air: its leader's place in tiles, the way it flies, its size, and how much of it shows.</summary>
    internal readonly record struct Skein(Vector2 Lead, Vector2 Way, int Geese, float Shows, int Lane, long Pass);

    /// <summary>
    /// ⭐ Pure: the skeins in the air over the valley at <paramref name="clock"/> (the people's clock) and <paramref name="into"/>
    /// (seasons into the year), for the lanes <paramref name="firstLane"/> to <paramref name="lastLane"/> — each lane's due passes, the two that could still be flying,
    /// kept if the season lets them fly. A skein enters a margin beyond one end of the valley and leaves beyond the other.
    /// </summary>
    internal static List<Skein> SkeinsOver(double clock, double into, int minX, int minY, int height, int firstLane, int lastLane)
    {
        var skeins = new List<Skein>();
        (float share, int heading) = SkeinsAt(into);
        if (heading == 0 || share <= 0f)
        {
            return skeins;
        }

        const float Margin = 6f;
        float across = height + (2f * Margin);
        for (int lane = firstLane; lane <= lastLane; lane++)
        {
            double offset = Hash01(lane, 0, 8801);
            long due = (long)Math.Floor((clock / SkeinPeriodSeconds) - offset);
            for (long pass = due; pass >= due - 1; pass--)
            {
                float slant = (Hash01(lane, (int)pass, 8805) - 0.5f) * 0.5f;
                Vector2 way = new Vector2(slant, heading).Normalized();
                float route = across / Math.Abs(way.Y);
                double flown = clock - ((pass + offset) * SkeinPeriodSeconds);
                if (flown < 0 || flown > route / SkeinTilesASecond)
                {
                    continue;
                }

                float shows = ShowsAtShare(Hash01(lane, (int)pass, 8803), share);
                if (shows <= 0f)
                {
                    continue;
                }

                // The track crosses the lane's middle at the valley's middle, entering beyond one end and leaving beyond the other.
                float x = minX + ((lane + 0.5f) * SkeinLaneTiles) + ((Hash01(lane, (int)pass, 8809) - 0.5f) * SkeinLaneTiles * 0.6f);
                float y = heading > 0 ? minY - Margin : minY + height + Margin;
                var from = new Vector2(x - (way.X * route * 0.5f), y);
                skeins.Add(new Skein(from + (way * (float)(flown * SkeinTilesASecond)), way, GeeseIn(lane, pass), shows, lane, pass));
            }
        }

        return skeins;
    }

    // ---------------------------------------------------------------
    //  Small birds in the woods (§2.2): a flock flushing from one tree to another
    // ---------------------------------------------------------------

    /// <summary>One wooded tile in this many is a flock's home.</summary>
    internal const int FlockTilesPer = 40;

    /// <summary>A flock's round, in seconds of the people's clock, and the flight at its start; the rest it sits in the leaves.</summary>
    internal const double FlockRoundSeconds = 22.0, FlockFlightSeconds = 3.4;

    /// <summary>How far from its home tree a flock may settle, in whole tiles each way.</summary>
    internal const int FlockReachTiles = 3;

    /// <summary>The fewest and most birds in a flock, and the most flocks drawn in the air at once.</summary>
    internal const int FlockLeast = 3, FlockMost = 6, FlocksDrawnAtMost = 16;

    /// <summary>The share of flocks that fly a round, at each season's middle: spring's song, summer's, autumn's, winter's few.</summary>
    internal static readonly float[] FlockShares = { 1.0f, 0.8f, 0.5f, 0.15f };

    /// <summary>Pure: whether a wooded tile is a flock's home (its own scramble, salted apart from the deer's and the berries').</summary>
    internal static bool FlockLivesAt(int x, int y) => Scramble(x + 3301, y - 7717) % FlockTilesPer == 0;

    /// <summary>
    /// Pure: where a flock sits after round <paramref name="round"/> — a wooded tile within <see cref="FlockReachTiles"/> of its home,
    /// the first of four tries the woods hold, or home. Each round's is its own, so its flight is from the last round's to this one's.
    /// </summary>
    internal static Vector2 FlockTreeAfter(GridPos home, long round, Func<GridPos, bool> wooded)
    {
        for (int i = 0; i < 4; i++)
        {
            int dx = (int)(Hash01(home.X ^ (int)round, home.Y + i, 8821) * ((2 * FlockReachTiles) + 1)) - FlockReachTiles;
            int dy = (int)(Hash01(home.Y ^ (int)round, home.X - i, 8823) * ((2 * FlockReachTiles) + 1)) - FlockReachTiles;
            var at = new GridPos(home.X + dx, home.Y + dy);
            if ((dx != 0 || dy != 0) && wooded(at))
            {
                return new Vector2(at.X + ((Hash01(at.X, at.Y, (int)round) - 0.5f) * 0.5f), at.Y + ((Hash01(at.Y, at.X, (int)round) - 0.5f) * 0.5f));
            }
        }

        return new Vector2(home.X, home.Y);
    }

    /// <summary>One flock's flight now: the round, how far through the flight (0–1), how much of it shows.</summary>
    internal readonly record struct FlockFlight(long Round, float Through, float Shows);

    /// <summary>
    /// ⭐ Pure: whether a flock is in the air at <paramref name="clock"/>, and where in its flight — or null while it sits in the leaves.
    /// Each flock keeps its own round length and phase off its seed, so the woods never flush all at once.
    /// </summary>
    internal static FlockFlight? FlockFlyingAt(uint seed, double clock, double into)
    {
        double round = FlockRoundSeconds * (0.8 + (0.45 * ((seed >> 8) % 1000 / 1000.0)));
        double t = (clock / round) + ((seed % 997) / 997.0);
        long k = (long)Math.Floor(t);
        double within = (t - k) * round;
        if (within >= FlockFlightSeconds)
        {
            return null;
        }

        float shows = ShowsAtShare(Hash01((int)seed, (int)k, 8827), ByTheSeason(into, FlockShares));
        return shows <= 0f ? null : new FlockFlight(k, (float)(within / FlockFlightSeconds), shows);
    }

    /// <summary>Pure: bird <paramref name="b"/> of <paramref name="birds"/> on its own clock in the flight — the first up leads, the
    /// rest follow a little after and land a little after, so a flock lifts off and settles one by one.</summary>
    internal static float BirdThrough(float through, int b, int birds)
    {
        const float Stagger = 0.07f;
        float span = 1f - (Stagger * (birds - 1));
        return Mathf.Clamp((through - (b * Stagger)) / span, 0f, 1f);
    }

    // ---------------------------------------------------------------
    //  Crows on the fields at harvest (§2.3)
    // ---------------------------------------------------------------

    /// <summary>One field tile in this many carries a party of crows at harvest.</summary>
    internal const int CrowTilesPer = 8;

    /// <summary>A party's round, and the lift to another patch at its start, seconds of the people's clock.</summary>
    internal const double CrowRoundSeconds = 34.0, CrowFlightSeconds = 2.6;

    /// <summary>The most crows drawn in a frame.</summary>
    internal const int CrowsDrawnAtMost = 36;

    /// <summary>
    /// ⭐ Pure: the share of field parties out at this point of the year — the harvest: from autumn's first days, most through
    /// its middle, a few gleaning into winter's first fortnight; none from late winter to the end of summer.
    /// </summary>
    internal static float CrowsAt(double into)
    {
        if (into >= 2.03 && into < 3.0)
        {
            return (float)Math.Min(1.0, (into - 2.03) / 0.15);
        }

        return into >= 3.0 && into < 3.5 ? (float)(1.0 - ((into - 3.0) / 0.5)) * 0.7f : 0f;
    }

    /// <summary>Pure: whether a tile of this ground is a field a crow gleans — sown, ripe, or stubble.</summary>
    internal static bool CrowsGlean(Terrain terrain) => terrain is Terrain.Field or Terrain.Sown or Terrain.Ripe;

    /// <summary>Pure: whether a field tile carries a party (its own scramble).</summary>
    internal static bool CrowsLiveAt(int x, int y) => Scramble(x - 911, y + 6007) % CrowTilesPer == 0;

    /// <summary>Pure: where a party pecks after round <paramref name="round"/>: a field tile within two of its own, or its own.</summary>
    internal static Vector2 CrowPatchAfter(GridPos home, long round, Func<GridPos, bool> gleaned)
    {
        int dx = (int)(Hash01(home.X, (int)round, 8841) * 5f) - 2, dy = (int)(Hash01(home.Y, (int)round, 8843) * 5f) - 2;
        var at = new GridPos(home.X + dx, home.Y + dy);
        return gleaned(at) ? new Vector2(at.X, at.Y) : new Vector2(home.X, home.Y);
    }

    // ---------------------------------------------------------------
    //  Drawing
    // ---------------------------------------------------------------

    /// <summary>
    /// The homes of the fish, the flocks, the crows and the ducks over the whole map, kept until the land changes — keyed on the world and its
    /// <see cref="SimWorld.TerrainGeneration"/>, the monotonic counter CLAUDE.md names — so a frame looks over a few hundred homes,
    /// never every tile in view. A derived index: never hashed, never saved.
    /// </summary>
    private (SimWorld World, int Generation, GridPos[] Fish, GridPos[] Flocks, GridPos[] Crows, GridPos[] Fowl)? _skyHomes;

    /// <summary>The kept homes (<see cref="_skyHomes"/>), walked again only when the land has changed since.</summary>
    private (GridPos[] Fish, GridPos[] Flocks, GridPos[] Crows, GridPos[] Fowl) SkyHomes() => SkyHomesAt(_world!, _world!.TerrainGeneration);

    /// <summary>The kept homes as at <paramref name="generation"/> of the land — walked again when it is not the one kept. The probe asks
    /// with a generation of its own, so it can see them kept and rebuilt without changing its world's land.</summary>
    internal (GridPos[] Fish, GridPos[] Flocks, GridPos[] Crows, GridPos[] Fowl) SkyHomesAt(SimWorld world, int generation)
    {
        if (_skyHomes is not { } kept || !ReferenceEquals(kept.World, world) || kept.Generation != generation)
        {
            GeneratedMap map = world.Map;
            int minX = map.MinX, maxX = map.MinX + map.Width - 1, minY = map.MinY, maxY = map.MinY + map.Height - 1;
            kept = (world, generation,
                HomesIn(minX, maxX, minY, maxY, FishLivesAt, IsWater),
                HomesIn(minX, maxX, minY, maxY, FlockLivesAt, IsWoodland),
                HomesIn(minX, maxX, minY, maxY, CrowsLiveAt, t => CrowsGlean(map.TerrainAt(t))),
                HomesIn(minX, maxX, minY, maxY, static (_, _) => true, t => FowlLiveAt(world, t)));
            _skyHomes = kept;
        }

        return (kept.Fish, kept.Flocks, kept.Crows, kept.Fowl);
    }

    /// <summary>The visible tiles, one tile wider all round.</summary>
    private (int MinX, int MaxX, int MinY, int MaxY) SkyView()
    {
        Vector2 first = ToTile(Vector2.Zero), last = ToTile(Size);
        return (Mathf.FloorToInt(first.X) - 1, Mathf.CeilToInt(last.X) + 1, Mathf.FloorToInt(first.Y) - 1, Mathf.CeilToInt(last.Y) + 1);
    }

    /// <summary>Seasons into the year now — the shown season's while one is shown (A189), so a preview of spring shows spring's birds.</summary>
    private double SkyInto() => SeasonsIntoTheYear(SeasonTick(), _world!.Config.TicksPerSeason);

    /// <summary>Under this many pixels a tile the small birds and the crows are specks and are not drawn.</summary>
    internal const float SmallBirdsZoomFloor = 12f;

    /// <summary>
    /// A bird seen from above in flight: a body along its way, two wings out to the sides bent back, the beat seen as the wings'
    /// span narrowing and the elbows lifting — the brush's two strokes that read as a bird at any size. A goose has a neck.
    /// </summary>
    private void DrawABirdAloft(Vector2 at, Vector2 way, float span, float beat, Color ink, bool neck)
    {
        var side = new Vector2(-way.Y, way.X);
        float open = 0.72f + (0.28f * Mathf.Cos(beat));
        float lift = 0.5f + (0.5f * Mathf.Sin(beat));
        float width = Mathf.Max(1.3f, span * 0.1f);
        foreach (float s in new[] { -1f, 1f })
        {
            Vector2 elbow = at + (side * s * span * 0.24f * open) + (way * span * (0.04f + (0.08f * lift)));
            Vector2 tip = at + (side * s * span * 0.5f * open) - (way * span * (0.12f - (0.08f * lift)));
            PenStroke([at, elbow, tip], ink, width);
        }

        PenLine(at - (way * span * 0.16f), at + (way * span * (neck ? 0.32f : 0.12f)), ink, width * 1.3f);
    }

    /// <summary>
    /// ⭐ What lives on the ground and the water (§2.3, §3): the crows on the fields and the fish jumping. Over the woods' game,
    /// under the buildings and the people, as the animals are.
    /// </summary>
    private void DrawTheSkyOnTheGround()
    {
        using Picture picture = APicture();
        if (_world is null || !PaintsPeople || _pixelsPerTile < SmallBirdsZoomFloor || IsAPreview)
        {
            return;
        }

        (int minX, int maxX, int minY, int maxY) = SkyView();
        double into = SkyInto();
        DrawTheFishJumping(minX, maxX, minY, maxY, into);
        DrawTheCrows(minX, maxX, minY, maxY, into);
    }

    /// <summary>⭐ What flies (§2.1, §2.2): the small birds between the trees and the geese high over them — over the leaves.</summary>
    private void DrawTheSkyAloft()
    {
        using Picture picture = APicture();
        if (_world is null || !PaintsPeople || IsAPreview)
        {
            return;
        }

        (int minX, int maxX, int minY, int maxY) = SkyView();
        double into = SkyInto();
        if (_pixelsPerTile >= SmallBirdsZoomFloor)
        {
            DrawTheFlocks(minX, maxX, minY, maxY, into);
            DrawTheDucksAloft(minX, maxX, minY, maxY);
        }

        DrawTheGeese(minX, maxX, minY, maxY, into);
    }

    // ---------------------------------------------------------------
    //  What is in view: pure, and capped, so the probe asks what the draw will draw
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Pure: the skeins whose V could be on screen over <paramref name="view"/> (tiles) — the lanes that cross it asked, a skein kept
    /// while any goose or its shadow could show (its V trails ~3 tiles, its shadow lies ~2 off) — never more than <see cref="SkeinsDrawnAtMost"/>.
    /// </summary>
    internal static List<Skein> SkeinsInView(double clock, double into, int mapMinX, int mapMinY, int mapWidth, int mapHeight, Rect2 view)
    {
        int firstLane = Math.Max(0, (int)Math.Floor((view.Position.X - mapMinX - SkeinLaneTiles) / SkeinLaneTiles));
        int lastLane = Math.Min((int)Math.Ceiling(mapWidth / SkeinLaneTiles), (int)Math.Ceiling((view.End.X - mapMinX + SkeinLaneTiles) / SkeinLaneTiles));
        Rect2 near = view.Grow(6f);
        var seen = new List<Skein>();
        foreach (Skein skein in SkeinsOver(clock, into, mapMinX, mapMinY, mapHeight, firstLane, lastLane))
        {
            if (near.HasPoint(skein.Lead))
            {
                seen.Add(skein);
                if (seen.Count == SkeinsDrawnAtMost)
                {
                    break;
                }
            }
        }

        return seen;
    }

    /// <summary>A flock in the air in view: its home tree, its seed, its flight.</summary>
    internal readonly record struct FlockSeen(GridPos Home, uint Seed, FlockFlight Flight);

    /// <summary>
    /// ⭐ Pure: the tiles of a box that keep a home — their own scramble says so (<paramref name="lives"/>) and their ground suits
    /// (<paramref name="ground"/>) — row by row, the order the in-view lists keep. The map asks it once a change of the land
    /// (<see cref="SkyHomes"/>), never a frame (CLAUDE.md: nothing derivable rebuilt per frame).
    /// </summary>
    internal static GridPos[] HomesIn(int minX, int maxX, int minY, int maxY, Func<int, int, bool> lives, Func<GridPos, bool> ground)
    {
        var homes = new List<GridPos>();
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                if (lives(x, y) && ground(new GridPos(x, y)))
                {
                    homes.Add(new GridPos(x, y));
                }
            }
        }

        return homes.ToArray();
    }

    /// <summary>Pure: whether a home lies in the box of tiles in view.</summary>
    internal static bool InTheBox(GridPos home, int minX, int maxX, int minY, int maxY) =>
        home.X >= minX && home.X <= maxX && home.Y >= minY && home.Y <= maxY;

    /// <summary>⭐ Pure: the flocks in the air over the tiles in view, of the woods' <paramref name="homes"/> — never more than
    /// <see cref="FlocksDrawnAtMost"/>.</summary>
    internal static List<FlockSeen> FlocksInView(IReadOnlyList<GridPos> homes, int minX, int maxX, int minY, int maxY, double clock, double into)
    {
        var seen = new List<FlockSeen>();
        foreach (GridPos home in homes)
        {
            if (!InTheBox(home, minX, maxX, minY, maxY))
            {
                continue;
            }

            uint seed = Scramble(home.X + 17, home.Y - 29);
            if (FlockFlyingAt(seed, clock, into) is FlockFlight flight)
            {
                seen.Add(new FlockSeen(home, seed, flight));
                if (seen.Count == FlocksDrawnAtMost)
                {
                    return seen;
                }
            }
        }

        return seen;
    }

    /// <summary>A party of crows in view: its field tile, its seed, how many, how much of it shows.</summary>
    internal readonly record struct CrowParty(GridPos Home, uint Seed, int Crows, float Shows);

    /// <summary>⭐ Pure: the parties of crows on the fields in view, of the fields' <paramref name="homes"/>, at this point of the year
    /// — none out of the harvest — never more crows all told than <see cref="CrowsDrawnAtMost"/>.</summary>
    internal static List<CrowParty> CrowsInView(IReadOnlyList<GridPos> homes, int minX, int maxX, int minY, int maxY, double into)
    {
        var seen = new List<CrowParty>();
        float share = CrowsAt(into);
        if (share <= 0f)
        {
            return seen;
        }

        int crows = 0;
        foreach (GridPos home in homes)
        {
            if (!InTheBox(home, minX, maxX, minY, maxY))
            {
                continue;
            }

            uint seed = Scramble(home.X - 5, home.Y + 41);
            float shows = ShowsAtShare(Hash01((int)seed, 0, 8845), share);
            if (shows <= 0f)
            {
                continue;
            }

            int party = 2 + (int)(seed % 3);
            if (crows + party > CrowsDrawnAtMost)
            {
                return seen;
            }

            seen.Add(new CrowParty(home, seed, party, shows));
            crows += party;
        }

        return seen;
    }

    // ---------------------------------------------------------------
    //  The drawing of each
    // ---------------------------------------------------------------

    private void DrawTheGeese(int minX, int maxX, int minY, int maxY, double into)
    {
        GeneratedMap map = _world!.Map;
        var view = new Rect2(minX, minY, maxX - minX, maxY - minY);
        float u = _pixelsPerTile;
        float span = Mathf.Clamp(0.6f * u, 10f, 20f);
        foreach (Skein skein in SkeinsInView(_peopleClock, into, map.MinX, map.MinY, map.Width, map.Height, view))
        {
            var side = new Vector2(-skein.Way.Y, skein.Way.X);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int j = 0; j < skein.Geese; j++)
                {
                    Vector2 place = PlaceInTheV(j);
                    float bob = Mathf.Sin((float)(_peopleClock * 0.7) + j) * 0.05f;
                    Vector2 at = skein.Lead + (side * (place.X + bob)) - (skein.Way * place.Y);
                    float beat = (float)(_peopleClock * Mathf.Tau * 1.3) + (j * 0.9f);
                    if (pass == 0)
                    {
                        DrawABirdAloft(ToScreen(at) + (SkyShadowWay * SkeinHighTiles * u), skein.Way, span * 0.9f, beat,
                            AtNight(SkyShadow with { A = 0.22f * skein.Shows }), neck: true);
                    }
                    else
                    {
                        DrawABirdAloft(ToScreen(at), skein.Way, span, beat, AtNight(GooseInk with { A = 0.85f * skein.Shows }), neck: true);
                    }
                }
            }
        }
    }

    private void DrawTheFlocks(int minX, int maxX, int minY, int maxY, double into)
    {
        float u = _pixelsPerTile;
        float span = Mathf.Clamp(0.36f * u, 8f, 14f);
        foreach ((GridPos home, uint seed, FlockFlight flight) in FlocksInView(SkyHomes().Flocks, minX, maxX, minY, maxY, _peopleClock, into))
        {
            Vector2 from = FlockTreeAfter(home, flight.Round - 1, IsWoodland), to = FlockTreeAfter(home, flight.Round, IsWoodland);
            if (from == to)
            {
                // Nowhere else to go: round the home tree and back.
                to = from + (new Vector2(Hash01((int)seed, (int)flight.Round, 8829) - 0.5f, Hash01((int)flight.Round, (int)seed, 8831) - 0.5f).Normalized() * 1.4f);
            }

            Vector2 bend = (to - from).Orthogonal().Normalized() * ((Hash01((int)seed, (int)flight.Round, 8833) - 0.5f) * 2.2f);
            int birds = FlockLeast + (int)(seed % (uint)(FlockMost - FlockLeast + 1));
            for (int b = 0; b < birds; b++)
            {
                float t = BirdThrough(flight.Through, b, birds);
                if (t <= 0f || t >= 1f)
                {
                    continue;
                }

                // Each lifts out of the leaves and drops back into them: seen only off the crowns.
                float shows = flight.Shows * Mathf.SmoothStep(0f, 0.1f, t) * Mathf.SmoothStep(1f, 0.88f, t);
                Vector2 mid = ((from + to) / 2f) + bend;
                Vector2 at = from.Lerp(mid, t).Lerp(mid.Lerp(to, t), t);
                at += new Vector2(Hash01(b, (int)seed, 8835) - 0.5f, Hash01((int)seed, b, 8837) - 0.5f) * 0.45f * Mathf.Sin(Mathf.Pi * t);
                Vector2 way = ((mid.Lerp(to, t) - from.Lerp(mid, t)).Normalized() is var w && w != Vector2.Zero) ? w : Vector2.Up;
                float high = Mathf.Sin(Mathf.Pi * t) * 0.8f;
                float beat = (float)(_peopleClock * Mathf.Tau * 4.5) + (b * 1.7f);
                DrawABirdAloft(ToScreen(at) + (SkyShadowWay * high * u), way, span, beat, AtNight(SkyShadow with { A = 0.18f * shows }), neck: false);
                DrawABirdAloft(ToScreen(at), way, span, beat, AtNight(SmallBirdInk with { A = 0.9f * shows }), neck: false);
            }
        }
    }

    private void DrawTheCrows(int minX, int maxX, int minY, int maxY, double into)
    {
        GeneratedMap map = _world!.Map;
        bool Gleaned(GridPos t) => map.Contains(t) && CrowsGlean(map.TerrainAt(t));
        float u = _pixelsPerTile;
        float span = Mathf.Clamp(0.36f * u, 6f, 13f);
        foreach ((GridPos home, uint seed, int crows, float shows) in CrowsInView(SkyHomes().Crows, minX, maxX, minY, maxY, into))
        {
            double t = (_peopleClock / CrowRoundSeconds) + ((seed % 991) / 991.0);
            long k = (long)Math.Floor(t);
            double within = (t - k) * CrowRoundSeconds;
            Vector2 from = CrowPatchAfter(home, k - 1, Gleaned), to = CrowPatchAfter(home, k, Gleaned);
            for (int c = 0; c < crows; c++)
            {
                var spot = new Vector2(Hash01((int)seed, c, 8847) - 0.5f, Hash01(c, (int)seed, 8849) - 0.5f) * 0.7f;
                float facing = Hash01((int)seed, c + (int)k, 8851) < 0.5f ? -1f : 1f;
                float through = (float)Math.Clamp((within - (c * 0.18)) / CrowFlightSeconds, 0.0, 1.0);
                if (through > 0f && through < 1f && from != to)
                {
                    Vector2 at = from.Lerp(to, Mathf.SmoothStep(0f, 1f, through)) + spot;
                    Vector2 way = (to - from).Normalized();
                    float high = Mathf.Sin(Mathf.Pi * through) * 0.5f;
                    float beat = (float)(_peopleClock * Mathf.Tau * 3.2) + c;
                    DrawABirdAloft(ToScreen(at) + (SkyShadowWay * high * u), way, span, beat, AtNight(SkyShadow with { A = 0.18f * shows }), neck: false);
                    DrawABirdAloft(ToScreen(at), way, span, beat, AtNight(CrowInk with { A = 0.9f * shows }), neck: false);
                    continue;
                }

                // On the ground: a step about the patch now and then, pecking between.
                Vector2 patch = through >= 1f || from == to ? to : from;
                float stroll = (float)((_peopleClock * 0.13) + c);
                Vector2 walk = new Vector2(Mathf.Sin(stroll), Mathf.Sin(stroll * 0.7f) * 0.6f) * 0.12f;
                DrawACrow(ToScreen(patch + spot + walk), facing, (float)_peopleClock + (c * 1.9f) + (seed % 7), shows);
            }
        }
    }
}
