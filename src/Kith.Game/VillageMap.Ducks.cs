using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE DUCKS FLY (A538, <c>specs/skies.md §2.4</c>; Joe, 2026-12-19: <i>"ducks should fly away sometimes, or fly in. less than regular birds
/// fly."</i>). Now and then a pair springs off its water, climbs away over the valley and is gone; its water lies empty for a while; then a
/// pair comes in, drops to the same reach and swims on as before.
/// <para>
/// ⭐ <b>Never a jump between the flight and the swim, by how it is made</b>: a duck in the air is drawn at its own place on the water
/// (<see cref="FowlGlide"/>, on the sim's clock) plus a distance that starts and ends at nought (<see cref="FowlFlightAt"/>, on the people's
/// clock, so nothing streaks at 20×). The sitting bird fades into the flying one over the first few tenths of a second, as it lifts.
/// </para>
/// <para>⛔ The view's, never the sim's: a pure function of the pair's tile and the clock. Nothing kept, saved or hashed; the hunters' wildfowl is untouched.</para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>⭐ How often, Joe's to change: a pair's round in seconds of the people's clock (each pair's own, 0.8 to 1.25 of it), and the
    /// share of its rounds in which it flies at all.</summary>
    internal const double DuckRoundSeconds = 300.0;

    /// <summary>See <see cref="DuckRoundSeconds"/>.</summary>
    internal const float DuckFliesShare = 0.4f;

    /// <summary>How long the flight away takes, and the flight in; and the least and most its water lies empty between, in seconds.</summary>
    internal const double DuckFlightSeconds = 10.0, DuckGoneLeast = 35.0, DuckGoneMost = 75.0;

    /// <summary>How fast a duck flies once it is up, in tiles a second; how long it takes to get there; how high (its shadow's distance, tiles).</summary>
    internal const float DuckTilesASecond = 3.2f, DuckGathersSeconds = 2f, DuckHighTiles = 1.7f;

    /// <summary>How far behind the drake the duck leaves and lands, in seconds.</summary>
    internal const double DuckFollowsSeconds = 0.35;

    /// <summary>And how far to the side of him she flies, in tiles.</summary>
    private const float DuckBesideTiles = 0.35f;

    /// <summary>How long the ring on the water spreads where a duck left it, or came down.</summary>
    private const double DuckRingSeconds = 1.3;

    private static readonly Color DrakeWing = new("#7d7766"), DuckWing = new("#6e5338"), DuckWingEdge = new("#efe9da");

    /// <summary>
    /// One duck's flight at a moment: how far it is from its place on the water (tiles), which way it flies, how high, how much of the
    /// sitting bird and of the flying one shows, and how far the ring on the water has spread (0 when there is none).
    /// </summary>
    internal readonly record struct FowlFlight(Vector2 Off, Vector2 Way, float High, float OnWater, float Aloft, float Ring);

    private static readonly FowlFlight Swimming = new(Vector2.Zero, Vector2.Right, 0f, 1f, 0f, 0f);

    /// <summary>How far a duck is from its water <paramref name="s"/> seconds after it left: gathering speed, then steady.</summary>
    private static float DuckFlown(float s) => DuckTilesASecond
        * (s < DuckGathersSeconds ? s * s / (2f * DuckGathersSeconds) : s - (DuckGathersSeconds / 2f));

    /// <summary>
    /// ⭐ Pure: where the pair of <paramref name="seed"/> is in its round at <paramref name="clock"/> (the people's clock),
    /// <paramref name="lag"/> seconds behind for the duck. Swimming; or away (leaving, gone, coming in). It leaves one way and comes back by
    /// another, its own each round. The flight in is the flight out run backward, so it slows as it comes down.
    /// </summary>
    internal static FowlFlight FowlFlightAt(uint seed, double clock, double lag)
    {
        double round = DuckRoundSeconds * (0.8 + (0.45 * ((seed >> 8) % 1000 / 1000.0)));
        double t = (clock / round) + ((seed % 997) / 997.0);
        int k = (int)Math.Floor(t);
        double within = ((t - k) * round) - lag;
        if (within <= 0 || Hash01((int)seed, k, 8861) >= DuckFliesShare)
        {
            return Swimming;
        }

        double back = DuckFlightSeconds + DuckGoneLeast + ((DuckGoneMost - DuckGoneLeast) * Hash01((int)seed, k, 8863));
        double landed = back + DuckFlightSeconds;
        if (within >= landed)
        {
            double since = within - landed;
            return since >= DuckRingSeconds ? Swimming : Swimming with { Ring = (float)(since / DuckRingSeconds) };
        }

        bool leaving = within < back;
        float s = (float)(leaving ? Math.Min(within, DuckFlightSeconds) : landed - within);
        float angle = Mathf.Tau * Hash01((int)seed, k, leaving ? 8865 : 8867), bend = (Hash01(k, (int)seed, 8869) - 0.5f) * 0.5f;
        Vector2 way = Vector2.Right.Rotated(angle), side = way.Orthogonal();
        float flown = DuckFlown(s), most = DuckFlown((float)DuckFlightSeconds);
        float beside = lag > 0.0 ? DuckBesideTiles * Mathf.SmoothStep(0f, 2f, s) : 0f; // she flies off his shoulder, not on his tail
        Vector2 off = (way * flown) + (side * (beside + (bend * flown * flown / most)));
        Vector2 heading = (way + (side * (2f * bend * flown / most))).Normalized() * (leaving ? 1f : -1f);
        float lifted = Mathf.SmoothStep(0.1f, 0.5f, s);
        float shows = 1f - Mathf.SmoothStep(0.75f * (float)DuckFlightSeconds, (float)DuckFlightSeconds, s);
        return new FowlFlight(off, heading, DuckHighTiles * Mathf.SmoothStep(0f, 4f, s), 1f - lifted, lifted * shows,
            leaving && s < DuckRingSeconds ? (float)(s / DuckRingSeconds) : 0f);
    }

    /// <summary>One of a pair on its reach now: its place in tiles, the way it faces, whether it ripples (A514).</summary>
    private static (Vector2 At, float Facing, bool Rippling) FowlOnItsWater(Vector2 a, Vector2 b, uint seed, double season, bool drake)
    {
        double clock = (season / FowlLegTicks) + ((seed % 997) / 61.0) - (drake ? 0.0 : FowlDuckLag);
        float bob = Mathf.Sin((float)(season * 0.05) + (seed % 13)) * 0.006f;
        Vector2 offset = drake ? new Vector2(0f, bob) : new Vector2((seed & 2) == 0 ? 0.12f : -0.12f, 0.1f - bob);
        (float along, int heading, bool gliding) = FowlGlide(clock, seed);
        Vector2 run = b - a;
        float across = Mathf.Abs(run.X) > 1e-4f ? Mathf.Sign(run.X) : Mathf.Sign(run.Y);
        float facing = heading != 0 && across != 0f ? heading * across : ((seed & 1) == 0 ? 1f : -1f);
        return (a + (run * along) + offset, facing, gliding && run.Length() > 0.5f);
    }

    /// <summary>The pair on the water by a bank tile: each as much of it as is down, and the rings it left.</summary>
    private void DrawThePairOnTheWater(GridPos bank, GridPos water, uint seed, double season)
    {
        (Vector2 a, Vector2 b) = FowlReachBy(bank, water);
        foreach (bool drake in new[] { false, true })
        {
            FowlFlight flight = FowlFlightAt(seed, _peopleClock, drake ? 0.0 : DuckFollowsSeconds);
            (Vector2 at, float facing, bool rippling) = FowlOnItsWater(a, b, seed, season, drake);
            if (flight.Ring > 0f)
            {
                DrawARing(ToScreen(at), flight.Ring, _pixelsPerTile, AtNight(Ripple with { A = 0.7f }), Mathf.Max(1f, _pixelsPerTile * 0.02f));
            }

            if (flight.OnWater > 0f)
            {
                DrawAFowl(ToScreen(at + flight.Off), facing, drake, rippling && flight.OnWater >= 1f, flight.OnWater);
            }
        }
    }

    /// <summary>Pure: whether a bank tile keeps a pair: the same read <see cref="DrawTheWoods"/> makes of it, the wood's or the open ground's.</summary>
    private bool FowlLiveAt(SimWorld world, GridPos tile) =>
        (IsWoodland(tile) ? Scramble(tile.X, tile.Y) % TilesPerAnimal == 0 : OpenTileHasOne(tile.X, tile.Y))
        && BeastOn(world.WildGroundAt(tile)) == WildBeast.Fowl && WaterBeside(tile) is not null;

    /// <summary>⭐ The ducks in the air, over the leaves and the roofs: of the kept homes, those whose pair is up and could be in view.</summary>
    private void DrawTheDucksAloft(int minX, int maxX, int minY, int maxY)
    {
        if (!_showGame)
        {
            return;
        }

        float u = _pixelsPerTile, span = Mathf.Clamp(0.6f * u, 10f, 29f);
        double season = _world!.Tick + _alpha;
        int far = Mathf.CeilToInt(DuckFlown((float)DuckFlightSeconds)) + FowlReachTiles + 2;
        foreach (GridPos home in SkyHomes().Fowl)
        {
            if (!InTheBox(home, minX - far, maxX + far, minY - far, maxY + far))
            {
                continue;
            }

            uint seed = Scramble(home.X, home.Y);
            foreach (bool drake in new[] { false, true })
            {
                FowlFlight flight = FowlFlightAt(seed, _peopleClock, drake ? 0.0 : DuckFollowsSeconds);
                if (flight.Aloft <= 0f || WaterBeside(home) is not GridPos water)
                {
                    continue;
                }

                (Vector2 a, Vector2 b) = FowlReachBy(home, water);
                Vector2 at = ToScreen(FowlOnItsWater(a, b, seed, season, drake).At + flight.Off);
                float beat = (float)(_peopleClock * Mathf.Tau * 3.6) + (drake ? 0f : 1.3f);
                DrawABirdAloft(at + (SkyShadowWay * flight.High * u), flight.Way, span * 0.9f, beat, AtNight(SkyShadow with { A = 0.2f * flight.Aloft }), neck: true);
                DrawADuckAloft(at, flight.Way, span, beat, drake, flight.Aloft);
            }
        }
    }

    /// <summary>A mallard in the air, from above: the sky's birds' wings and beat (<see cref="DrawABirdAloft"/>) in the pair's own colours — the
    /// drake's grey back, white ring and green head, the duck brown — inked as they are on the water.</summary>
    private void DrawADuckAloft(Vector2 at, Vector2 way, float span, float beat, bool drake, float shows)
    {
        Color Lit(Color c) => AtNight(c with { A = c.A * shows });
        var side = new Vector2(-way.Y, way.X);
        Vector2 On(float along, float across) => at + (way * (along * span)) + (side * (across * span));
        float open = 0.74f + (0.26f * Mathf.Cos(beat)), lift = 0.5f + (0.5f * Mathf.Sin(beat)), line = Mathf.Max(1f, span * 0.035f);
        Color ink = Lit(BeastInk with { A = 0.8f });

        // The wings: broad at the shoulder, swept back to a point, the pale bar along the trailing edge of each.
        foreach (float s in new[] { -1f, 1f })
        {
            float elbow = 0.25f * open * s, tip = 0.52f * open * s;
            Vector2[] wing =
            [
                On(0.12f, 0.03f * s), On(0.15f + (0.05f * lift), elbow), On(-0.08f + (0.10f * lift), tip),
                On(-0.02f + (0.02f * lift), elbow * 1.05f), On(-0.05f, 0.03f * s),
            ];
            PenFill(wing, Lit(drake ? DrakeWing : DuckWing));
            PenLine(On(0.0f, 0.07f * s), On(0.02f + (0.02f * lift), elbow), Lit(DuckWingEdge), line * 1.2f);
            PenStroke([.. wing, wing[0]], ink, line);
        }

        // The tail, the body, the neck stretched out before it, the head and the bill.
        Vector2[] body = [On(-0.25f, -0.035f), On(-0.12f, -0.065f), On(0.06f, -0.07f), On(0.15f, -0.035f), On(0.15f, 0.035f), On(0.06f, 0.07f), On(-0.12f, 0.065f), On(-0.25f, 0.035f)];
        PenFill(body, Lit(drake ? DrakeBody : DuckBody));
        PenStroke([.. body, body[0]], ink, line);
        PenLine(On(0.15f, 0f), On(0.30f, 0f), ink, (span * 0.075f) + line);
        PenLine(On(0.15f, 0f), On(0.30f, 0f), Lit(drake ? DrakeHead : DuckHead), span * 0.075f);
        if (drake)
        {
            PenLine(On(0.16f, -0.037f), On(0.16f, 0.037f), Lit(FowlNeckRing), line);
        }

        PenLine(On(0.30f, 0f), On(0.37f, 0f), Lit(FowlBill), Mathf.Max(1f, span * 0.045f));
    }
}
