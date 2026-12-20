using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The ducks' part of the probe's <c>birds:</c> line (A538, <c>skies.md §2.4</c>).</summary>
public partial class VillageMap
{
    /// <summary>
    /// Every expectation from the spec, over an hour of the people's clock and forty pairs: a duck on the water is at its place on it, and never
    /// more than a third of a tile off while any of the sitting bird shows; neither the place nor the bird moves or fades at a stroke; it
    /// is twenty tiles off before it begins to fade; its water lies empty half a minute and more; what leaves comes back; she goes after him
    /// and lands after him; and over this valley's own homes there are under half as many duck flights as small birds' in winter,
    /// when those are fewest. ⚠️ Nothing is drawn headless (D340): the look is the renders'.
    /// </summary>
    /// <returns>What is wrong, and the line's words for what was seen.</returns>
    internal (List<string> Faults, string Seen) TheDucksFlyAsTheyShould(GridPos[] fowl, GridPos[] flocks)
    {
        var faults = new List<string>();
        const double step = 0.02, hour = 3600;
        const int pairs = 40;
        int left = 0, landed = 0, stayed = 0;
        float worstMove = 0f, worstFade = 0f, offWater = 0f, nearestFade = float.MaxValue;
        double shortestGone = double.MaxValue, longestGone = 0;
        for (int p = 0; p < pairs; p++)
        {
            uint seed = Scramble(p * 37, p - 900);
            FowlFlight was = FowlFlightAt(seed, 0, 0);
            double goneSince = -1;
            int leftBefore = left;
            for (double t = step; t < hour; t += step)
            {
                FowlFlight now = FowlFlightAt(seed, t, 0);
                if (Mathf.Max(now.OnWater, now.Aloft) > 0f && Mathf.Max(was.OnWater, was.Aloft) > 0f)
                {
                    worstMove = Mathf.Max(worstMove, now.Off.DistanceTo(was.Off));
                }

                worstFade = new[] { worstFade, Mathf.Abs(now.OnWater - was.OnWater), Mathf.Abs(now.Aloft - was.Aloft) }.Max();
                offWater = now.OnWater > 0f ? Mathf.Max(offWater, now.Off.Length()) : offWater;
                nearestFade = now.OnWater <= 0f && now.Aloft is > 0f and < 0.99f ? Mathf.Min(nearestFade, now.Off.Length()) : nearestFade;
                left += was.OnWater >= 1f && now.OnWater < 1f ? 1 : 0;
                landed += was.OnWater < 1f && now.OnWater >= 1f ? 1 : 0;
                bool gone = now.OnWater <= 0f && now.Aloft <= 0f;
                if (gone && (was.OnWater > 0f || was.Aloft > 0f)) // not a pair already away as the hour began
                {
                    goneSince = t;
                }
                else if (!gone && goneSince >= 0)
                {
                    shortestGone = Math.Min(shortestGone, t - goneSince);
                    longestGone = Math.Max(longestGone, t - goneSince);
                    goneSince = -1;
                }

                was = now;
            }

            stayed += left == leftBefore ? 1 : 0;
        }

        if (worstMove > 0.08f || worstFade > 0.1f || offWater > 0.34f || nearestFade < 20f)
        {
            faults.Add($"a duck jumps: {worstMove:F2} tiles and {worstFade:F2} of it in {step} s, {offWater:F2} off its place while it still sits, fading {nearestFade:F0} tiles away (want under 0.08, 0.1 and 0.34, and 20 or more)");
        }

        if (left < pairs || Math.Abs(left - landed) > pairs || shortestGone < 30 || longestGone > 90 || stayed > pairs / 8)
        {
            faults.Add($"{left} pairs' flights out and {landed} in over an hour of {pairs} pairs, the water empty {shortestGone:F0} to {longestGone:F0} s, {stayed} pairs never flying (want every one to go, and come back, after half a minute to a minute and a half)");
        }

        // Seen at play zoom, not only over the valley: a pair's flight, out or in, at most once in five minutes — half as often as a flock's
        // at its fewest (22 s a round, 0.15 of them in winter: one in two and a half minutes), and a crow party's every 34 s.
        double between = pairs * hour / Math.Max(1, left + landed);
        if (between < 300)
        {
            faults.Add($"a pair of ducks flies once in {between:F0} s (want 300 or more: less than the other birds)");
        }

        // She goes after him and lands after him.
        bool after = true, seenApart = false;
        for (double t = 0; t < hour; t += 0.1)
        {
            float his = FowlFlightAt(77u, t, 0).OnWater, hers = FowlFlightAt(77u, t, DuckFollowsSeconds).OnWater, hisThen = FowlFlightAt(77u, t - DuckFollowsSeconds, 0).OnWater;
            seenApart |= his != hers;
            after &= Mathf.Abs(hers - hisThen) < 1e-3f;
        }

        if (!after || !seenApart)
        {
            faults.Add("the duck does not follow the drake");
        }

        // ⭐ Joe: "less than regular birds fly" — over this valley, against the small birds at their fewest.
        int ducks = 0, small = 0;
        foreach (GridPos home in fowl)
        {
            uint seed = Scramble(home.X, home.Y);
            for (double t = 0; t < hour; t += 0.25)
            {
                ducks += FowlFlightAt(seed, t, 0).Aloft <= 0f && FowlFlightAt(seed, t + 0.25, 0).Aloft > 0f ? 1 : 0;
            }
        }

        foreach (GridPos home in flocks)
        {
            uint seed = Scramble(home.X + 17, home.Y - 29);
            for (double t = 0; t < hour; t += 0.25)
            {
                small += FlockFlyingAt(seed, t, 3.5) is null && FlockFlyingAt(seed, t + 0.25, 3.5) is { Shows: > 0.3f } ? 1 : 0;
            }
        }

        if (ducks == 0 || ducks * 2 > small)
        {
            faults.Add($"{ducks} duck flights an hour over this valley against {small} of the small birds in winter (want some, and under half as many)");
        }

        if (fowl.Length == 0 || fowl.Any(t => IsWater(t) || WaterBeside(t) is null))
        {
            faults.Add($"{fowl.Length} pairs of ducks kept, not each beside water");
        }

        return (faults, $"the ducks fly off and come back ({left} out and {landed} in over an hour of {pairs} pairs, their water empty {shortestGone:F0} to {longestGone:F0} s), from their place on the water and back to it with no jump, a pair once in {between:F0} s, "
            + $"{ducks} flights an hour over this valley's {fowl.Length} pairs to the small birds' {small} at their fewest");
    }
}
