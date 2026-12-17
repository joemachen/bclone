using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ FISH JUMPING (A520, <c>specs/skies.md §3</c>; Joe, 2026-12-17: <i>"fish jumping in water"</i>). Now and then a fish leaps
/// from the river or a lake — a small silver arc, a splash, and rings spreading where it went in — most in summer, few in winter.
/// ⚠️ <b>The same everywhere on the water:</b> the sim keeps no fish in the water (a fisher's catch is <c>fish_yield</c> × vigour,
/// wherever the hut stands), so there is no "richer water" to read, and the view must not invent one. ⛔ The view's, never the sim's:
/// which water tiles have a fish is their own scramble; when one jumps is a pure function of the people's clock and the season.
/// </remarks>
public partial class VillageMap
{
    /// <summary>One water tile in this many has a fish that jumps.</summary>
    internal const int FishTilesPer = 6;

    /// <summary>A fish's round, seconds of the people's clock; the leap, and the rings after it.</summary>
    internal const double FishRoundSeconds = 21.0, FishLeapSeconds = 0.75, FishRingSeconds = 2.2;

    /// <summary>The most jumps drawn in a frame.</summary>
    internal const int FishJumpsDrawnAtMost = 8;

    /// <summary>The share of fish that jump a round, at each season's middle: spring, summer's warm water, autumn, winter's cold.</summary>
    internal static readonly float[] FishShares = { 0.35f, 0.6f, 0.35f, 0.06f };

    private static readonly Color FishBack = new("#55646c"), FishBelly = new("#c4cfd2");

    /// <summary>Pure: whether a water tile has a fish (its own scramble, salted apart from the fowl's and the deer's).</summary>
    internal static bool FishLivesAt(int x, int y) => Scramble(x + 5003, y + 1409) % FishTilesPer == 0;

    /// <summary>A jump now: how far through the leap (0–1, past 1 the rings), where it leaves and enters the water, how high.</summary>
    internal readonly record struct FishJump(float Through, Vector2 Leaves, Vector2 Enters, float High);

    /// <summary>
    /// ⭐ Pure: the fish of the water tile <paramref name="tile"/> at <paramref name="clock"/> — jumping or ringing, or null. Each
    /// round it jumps if its draw is under the season's share (<see cref="FishShares"/>), at its own moment in the round, so the
    /// water never jumps together.
    /// </summary>
    internal static FishJump? FishJumpAt(GridPos tile, double clock, double into)
    {
        uint seed = Scramble(tile.X - 61, tile.Y + 233);
        double t = (clock / FishRoundSeconds) + ((seed % 983) / 983.0);
        long k = (long)Math.Floor(t);
        if (Hash01((int)seed, (int)k, 8861) >= ByTheSeason(into, FishShares))
        {
            return null;
        }

        double length = FishLeapSeconds + FishRingSeconds;
        double at = Hash01((int)k, (int)seed, 8863) * (FishRoundSeconds - length);
        double within = ((t - k) * FishRoundSeconds) - at;
        if (within < 0 || within >= length)
        {
            return null;
        }

        var leaves = new Vector2(tile.X + ((Hash01((int)seed, (int)k, 8865) - 0.5f) * 0.6f), tile.Y + ((Hash01((int)k, (int)seed, 8867) - 0.5f) * 0.6f));
        float way = Hash01((int)seed, (int)k, 8869) < 0.5f ? -1f : 1f;
        var enters = leaves + new Vector2(way * (0.2f + (0.15f * Hash01((int)k, (int)seed, 8871))), 0f);
        return new FishJump((float)(within / FishLeapSeconds), leaves, enters, 0.16f + (0.1f * Hash01((int)seed, (int)k, 8873)));
    }

    /// <summary>⭐ Pure: the fish jumping (or ringing) over the tiles in view, of the water's <paramref name="homes"/> — a home asked
    /// whether it is open water (no bridge over it, <paramref name="open"/>) only while its fish jumps — never more than
    /// <see cref="FishJumpsDrawnAtMost"/>.</summary>
    internal static List<FishJump> FishJumpsInView(IReadOnlyList<GridPos> homes, int minX, int maxX, int minY, int maxY, double clock, double into, Func<GridPos, bool> open)
    {
        var seen = new List<FishJump>();
        foreach (GridPos home in homes)
        {
            if (InTheBox(home, minX, maxX, minY, maxY) && FishJumpAt(home, clock, into) is FishJump jump && open(home))
            {
                seen.Add(jump);
                if (seen.Count == FishJumpsDrawnAtMost)
                {
                    return seen;
                }
            }
        }

        return seen;
    }

    /// <summary>The fish on the water in view: a leap side-on (as the rabbit's hop, A514: up the screen is up), a splash, rings.
    /// Not under a bridge.</summary>
    private void DrawTheFishJumping(int minX, int maxX, int minY, int maxY, double into)
    {
        float u = _pixelsPerTile;
        float line = Mathf.Max(1f, u * 0.02f);
        foreach (FishJump jump in FishJumpsInView(SkyHomes().Fish, minX, maxX, minY, maxY, _peopleClock, into, t => _world!.BridgeAt(t) is null))
        {
            Color ripple = AtNight(Ripple with { A = 0.6f });

            // The rings: one where it left the water, as the leap begins, and one where it went back in.
            float leapEnds = 1f, rings = (float)(FishRingSeconds / FishLeapSeconds);
            DrawARing(ToScreen(jump.Leaves), jump.Through / (leapEnds + (rings * 0.6f)), u, ripple, line);
            if (jump.Through >= leapEnds)
            {
                DrawARing(ToScreen(jump.Enters), (jump.Through - leapEnds) / rings, u, ripple, line);
            }

            if (jump.Through >= leapEnds)
            {
                continue;
            }

            // The leap: an arc up the screen and down, the fish along it, nose first; a splash of drops as it goes back in.
            float t = jump.Through;
            Vector2 at = jump.Leaves.Lerp(jump.Enters, t) + new Vector2(0f, -jump.High * 4f * t * (1f - t));
            Vector2 next = jump.Leaves.Lerp(jump.Enters, t + 0.05f) + new Vector2(0f, -jump.High * 4f * (t + 0.05f) * (1f - t - 0.05f));
            Vector2 way = (next - at).Normalized();
            Vector2 c = ToScreen(at);
            var across = new Vector2(-way.Y, way.X);
            float len = 0.09f * u, deep = 0.028f * u;
            Vector2 nose = c + (way * len), tail = c - (way * len);
            DrawColoredPolygon([nose, c + (across * deep), tail, c - (across * deep)], AtNight(FishBelly));
            DrawLine(nose, tail, AtNight(FishBack with { A = 0.9f }), Mathf.Max(1f, deep * 0.8f), true);
            DrawColoredPolygon([tail, tail - (way * len * 0.45f) + (across * deep * 1.4f), tail - (way * len * 0.45f) - (across * deep * 1.4f)], AtNight(FishBack));
            if (t > 0.82f)
            {
                float s = (t - 0.82f) / 0.18f;
                Vector2 e = ToScreen(jump.Enters);
                foreach (float side in new[] { -1f, 1f })
                {
                    DrawCircle(e + new Vector2(side * s * 0.09f * u, -Mathf.Sin(Mathf.Pi * s) * 0.07f * u), Mathf.Max(1f, 0.012f * u), ripple);
                }
            }
        }
    }

    /// <summary>A ring spreading on the water, <paramref name="t"/> 0 to 1 through its life: wider and fainter, seen a little flat.</summary>
    private void DrawARing(Vector2 at, float t, float u, Color colour, float line)
    {
        if (t <= 0f || t >= 1f)
        {
            return;
        }

        float r = (0.04f + (0.2f * t)) * u;
        Color c = colour with { A = colour.A * (1f - t) * (1f - t) };
        DrawPolyline(Ellipse(at, r, r * 0.55f, 20).Append(at + new Vector2(r, 0f)).ToArray(), c, line, true);
    }
}
