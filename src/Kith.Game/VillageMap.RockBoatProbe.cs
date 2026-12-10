using Godot;

namespace Kith.Game;

/// <summary>The probe's <c>rock and boat pictures:</c> line (A439, <c>gifts.md §8</c>, <c>trade.md §4.4</c>).</summary>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ The Shining Rock and the trading boat painted, checked headless. Every expectation is named here, never read back from the
    /// code's own list (art traps 17, 25): (a) the seven paintings load from their own paths at their painted sizes, mipmapped, drawn
    /// <c>LinearWithMipmaps</c>; (b) the Rock's three glints bloom one at a time, each once a round, reaching full; (c) on rivers drawn by
    /// hand, west–east and north–south, from either end, the boat's berth lies along the river's course, the way it came in,
    /// <see cref="BoatMooredOff"/> tiles off the post's middle, never on the post; (d) it turns in to the berth smoothly — on the line
    /// before the last share of its sail, whole while tied up, back on the line once it has sailed a share out.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): the look and the motion are the renders'.</remarks>
    internal string TheRockAndBoatPicturesHold()
    {
        try
        {
            var faults = new List<string>();

            // (a) The paintings, as paint_rockboat.py makes them: 128 px a tile; the stone 2 × 2, the boat 2.5 × 1.
            foreach ((string name, int w, int h, bool rock) in new[]
            {
                ("stone", 256, 256, true), ("glint", 64, 64, true), ("glow", 128, 128, true),
                ("hull", 320, 128, false), ("tilt", 320, 128, false), ("open", 320, 128, false), ("wake", 256, 128, false),
            })
            {
                CanvasTexture? held = rock ? RockPainting(name) : BoatPainting(name);
                string path = rock ? "res://textures/buildings/rock/rock_" + name + ".png" : "res://textures/buildings/boat/boat_" + name + ".png";
                if (held?.DiffuseTexture?.ResourcePath != path || held.TextureFilter != TextureFilterEnum.LinearWithMipmaps)
                {
                    faults.Add($"{name} draws {held?.DiffuseTexture?.ResourcePath ?? "nothing"} with {held?.TextureFilter} (want {path}, LinearWithMipmaps)");
                    continue;
                }

                using Image image = held.DiffuseTexture.GetImage();
                if (image.GetWidth() != w || image.GetHeight() != h || !image.HasMipmaps())
                {
                    faults.Add($"{name} is {image.GetWidth()} × {image.GetHeight()}, mipmaps {image.HasMipmaps()} (want {w} × {h}, mipmapped)");
                }
            }

            // (b) The glints over two rounds, a twentieth of a second a step: never two lit, each lit once a round, each reaching full.
            const double Round = 7.5;
            var blooms = new int[3];
            var peak = new float[3];
            var was = new bool[3];
            int together = 0;
            for (double s = 0; s < 2 * Round; s += 0.05)
            {
                int lit = 0;
                for (int k = 0; k < 3; k++)
                {
                    float b = RockGlintAt(s, k);
                    bool on = b > 0.01f;
                    lit += on ? 1 : 0;
                    blooms[k] += on && !was[k] ? 1 : 0;
                    was[k] = on;
                    peak[k] = Mathf.Max(peak[k], b);
                }

                together += lit > 1 ? 1 : 0;
            }

            if (together > 0 || blooms.Any(n => n != 2) || peak.Any(p => p < 0.98f))
            {
                faults.Add($"the glints: {together} steps with two lit, blooms {string.Join("/", blooms)} in two rounds (want 2 each), peaks {string.Join("/", peak.Select(p => p.ToString("F2")))}");
            }

            // (c) The berth, on the boat probe's own rivers: water across rows (or columns) 4–7, the post on the near bank.
            foreach ((string course, bool alongX) in new[] { ("we", true), ("ns", false) })
            {
                const int Long = 30, Wide = 12;
                int width = alongX ? Long : Wide, height = alongX ? Wide : Long;
                var water = new bool[width * height];
                for (int i = 0; i < water.Length; i++)
                {
                    int across = alongX ? i / width : i % width;
                    water[i] = across >= 4 && across <= 7;
                }

                Vector2 post = alongX ? new Vector2(15f, 2f) : new Vector2(2f, 15f);
                if (BoatRoute.Find(0, 0, width, height, water, post, course) is not BoatRoute route)
                {
                    faults.Add($"no line found on a {course} river");
                    continue;
                }

                Vector2 downriver = alongX ? Vector2.Right : Vector2.Down;
                foreach (bool fromUpriver in new[] { true, false })
                {
                    (Vector2 at, Vector2 heading) = BoatBerth(route.Points, route.Along, route.DockAt, post, fromUpriver);
                    Vector2 want = fromUpriver ? downriver : -downriver;
                    float off = alongX ? at.Y - post.Y : at.X - post.X;
                    float sideways = alongX ? Mathf.Abs(at.X - post.X) : Mathf.Abs(at.Y - post.Y);
                    if (heading.DistanceTo(want) > 0.01f || Mathf.Abs(off - BoatMooredOff) > 0.01f || sideways > 1.01f)
                    {
                        faults.Add($"on the {course} river a boat from {(fromUpriver ? "upriver" : "downriver")} berths at {at} facing {heading} (want {BoatMooredOff} off the post at {post}, on the water side, facing {want})");
                    }
                }
            }

            // (d) The turn in and out: a sail of 100 ticks (so 15 to turn in) docking at 1000 and leaving at 1400.
            const ulong Docks = 1000, Leaves = 1400, Sail = 100;
            float before = BoatAtBerth(Docks - 16, Docks, Leaves, Sail), starting = BoatAtBerth(Docks - 15, Docks, Leaves, Sail);
            float halfway = BoatAtBerth(Docks - 7.5, Docks, Leaves, Sail), tied = BoatAtBerth(Docks, Docks, Leaves, Sail);
            float still = BoatAtBerth(Leaves, Docks, Leaves, Sail), out1 = BoatAtBerth(Leaves + 7.5, Docks, Leaves, Sail);
            float gone = BoatAtBerth(Leaves + 15, Docks, Leaves, Sail);
            if (before > 0.001f || starting > 0.001f || Mathf.Abs(halfway - 0.5f) > 0.01f || tied < 0.999f || still < 0.999f || Mathf.Abs(out1 - 0.5f) > 0.01f || gone > 0.001f)
            {
                faults.Add($"the turn in reads {before:F2} {starting:F2} {halfway:F2} {tied:F2} at 16, 15, 7.5 and 0 ticks before docking and {still:F2} {out1:F2} {gone:F2} at 0, 7.5 and 15 after leaving (want 0 0 0.5 1, 1 0.5 0)");
            }

            return faults.Count == 0
                ? "[widths] rock and boat pictures: ✅ 7 paintings at their sizes, mipmapped; the Rock's three glints bloom one at a time, once a round, to full; the boat berths along the river, the way it came, 1.3 tiles off the post on both rivers from both ends, and eases in over the last 15% of its sail and out over the first"
                : $"[widths] rock and boat pictures: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] rock and boat pictures: ⛔ the check threw: {e.Message}";
        }
    }
}
