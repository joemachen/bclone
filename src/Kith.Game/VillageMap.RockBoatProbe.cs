using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>rock and boat pictures:</c> and <c>boat's berth:</c> lines (A439, A528, <c>gifts.md §8</c>, <c>trade.md §4.4</c>).</summary>
public partial class VillageMap
{
    /// <summary>Both lines: the paintings (A439), and the boat on the water (A528).</summary>
    internal string TheRockAndBoatPicturesHold() => ThePaintedRockAndBoatHold() + "\n" + TheBoatLiesOnWater();

    /// <summary>
    /// ⭐ The Shining Rock and the trading boat painted, checked headless. Every expectation is named here, never read back from the
    /// code's own list (art traps 17, 25): (a) the seven paintings load from their own paths at their painted sizes, mipmapped, drawn
    /// <c>LinearWithMipmaps</c>; (b) the Rock's three glints bloom one at a time, each once a round, reaching full; (c) the boat comes to
    /// rest smoothly — under way before the last share of its sail, at rest while tied up, under way again a share out. Where it lies
    /// is <see cref="TheBoatLiesOnWater"/>'s (A528).
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): the look and the motion are the renders'.</remarks>
    private string ThePaintedRockAndBoatHold()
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

            // (c) Coming to rest and getting under way: a sail of 100 ticks (so 15 to turn in) docking at 1000 and leaving at 1400.
            const ulong Docks = 1000, Leaves = 1400, Sail = 100;
            float before = BoatAtBerth(Docks - 16, Docks, Leaves, Sail), starting = BoatAtBerth(Docks - 15, Docks, Leaves, Sail);
            float halfway = BoatAtBerth(Docks - 7.5, Docks, Leaves, Sail), tied = BoatAtBerth(Docks, Docks, Leaves, Sail);
            float still = BoatAtBerth(Leaves, Docks, Leaves, Sail), out1 = BoatAtBerth(Leaves + 7.5, Docks, Leaves, Sail);
            float gone = BoatAtBerth(Leaves + 15, Docks, Leaves, Sail);
            if (before > 0.001f || starting > 0.001f || Mathf.Abs(halfway - 0.5f) > 0.01f || tied < 0.999f || still < 0.999f || Mathf.Abs(out1 - 0.5f) > 0.01f || gone > 0.001f)
            {
                faults.Add($"the turn in reads {before:F2} {starting:F2} {halfway:F2} {tied:F2} at 16, 15, 7.5 and 0 ticks before docking and {still:F2} {out1:F2} {gone:F2} at 0, 7.5 and 15 after leaving (want 0 0 0.5 1, 1 0.5 0)");
            }

            // It slows as it comes (A528): the last hundredth of the way in a tenth as long as the first, and it never goes back.
            float[] way = Enumerable.Range(0, 101).Select(k => BoatRoute.Slowing(k / 100f)).ToArray();
            if (way[0] != 0f || Mathf.Abs(way[100] - 1f) > 1e-5f || way.Zip(way.Skip(1)).Any(p => p.Second < p.First) || way[100] - way[99] > 0.1f * (way[1] - way[0]))
            {
                faults.Add($"the boat's way in runs {way[0]:F3} to {way[100]:F3}, its first hundredth {way[1] - way[0]:F4} and its last {way[100] - way[99]:F4} (want 0 to 1, slowing)");
            }

            return faults.Count == 0
                ? "[widths] rock and boat pictures: ✅ 7 paintings at their sizes, mipmapped; the Rock's three glints bloom one at a time, once a round, to full; the boat slows to its berth, its wake gone over the last 15% of its sail and back over the first"
                : $"[widths] rock and boat pictures: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] rock and boat pictures: ⛔ the check threw: {e.Message}";
        }
    }

    /// <summary>The painted hull's half length and half width as drawn, in tiles (A439's painting at <see cref="BoatScale"/>) — named here.</summary>
    private const float PaintedHullHalfLong = 0.98f, PaintedHullHalfWide = 0.3f;

    /// <summary>
    /// <c>boat's berth:</c> (A528; Joe, of his Elderwood: <i>"The boat seems to have docked onm land in autumn year 66"</i>) — the whole
    /// painted hull is on water while it is tied up <b>and at every moment of its visit</b>, from either end: (a) on rivers drawn by hand,
    /// along the bank, as near the post as the hull fits, tied to two stakes on land; (b) in the cove of Joe's own river where it lay on
    /// the grass; (c) with a pond beside the post no river reaches, with the post well back from the bank, and with no water near it at
    /// all — where it lies at anchor and has no ropes; (d) under no bridge; (e) for posts posed along this valley's own shores, on the
    /// water <b>as it is drawn</b>; (f) the drawn water's edge is the mix's half, less the ground under a building.
    /// </summary>
    /// <remarks>
    /// ⛔ The hull is asked of the water here, point by point, not of the route's own <see cref="BoatRoute.HullFits"/>: the old berth
    /// passed a probe that measured its distance from the post and never asked what it lay on.
    /// </remarks>
    internal string TheBoatLiesOnWater()
    {
        try
        {
            var faults = new List<string>();
            float furthestOff = 0f;

            // (a) Straight rivers, water across rows (or columns) 4 to 7, the post two tiles up the bank.
            foreach ((string course, bool alongX) in new[] { ("we", true), ("ns", false) })
            {
                string[] river = Enumerable.Range(0, alongX ? 12 : 30).Select(y => new string(Enumerable.Range(0, alongX ? 30 : 12).Select(x => (alongX ? y : x) is >= 4 and <= 7 ? '~' : '.').ToArray())).ToArray();
                Vector2 post = alongX ? new Vector2(15f, 2f) : new Vector2(2f, 15f);
                BoatRoute? route = Lies($"a {course} river", river, post, course, false);
                if (route is not null)
                {
                    float off = alongX ? route.Berth.At.Y - post.Y : route.Berth.At.X - post.X;
                    float lengthwise = Mathf.Abs(alongX ? route.Berth.Heading.X : route.Berth.Heading.Y);
                    if (off < 1.8f || off > 2.4f || lengthwise < 0.95f)
                    {
                        faults.Add($"on a {course} river it lies {off:F2} off the post facing {route.Berth.Heading} (want close in by the bank, about 2, and along it)");
                    }
                }
            }

            // (b) ⭐ Joe's own cove (`elderwood-oak-ash-50`, the river from column −12 to 14 and row 6 down, the post at 0.12, 17.52).
            string[] cove =
            {
                "...........................",
                "...........................",
                "..........................~",
                "..............~..........~~",
                ".............~~~........~~~",
                "....~...~...~~~~~.~...~~~~~",
                "~.~~~~~~~~~~~~~~~~~~~~~~~~~",
                "~~~~~~~~~~~~~~~~~~~~~~~~~~~",
                "~~~~~~~~~~~~~~~~~~~~~~~~~~.",
                "~~~~~~~~~~~~~~.~~~~~~~~~~..",
                "~~~~~~~~~~~~~...~~~~~~~~...",
                "~~~~~~~~~~~~.....~~~~~.....",
                "~~~~.~~~.~~~.....~.~~~.....",
                ".~.........................",
                "...........................",
                "...........................",
                "...........................",
            };
            Lies("Joe's cove", cove, new Vector2(12.12f, 11.52f), "we", false);

            // (c) A pond by the post that no river reaches; a post four tiles up the bank; a post with no water within reach.
            string[] pond = Enumerable.Range(0, 14).Select(y => new string(Enumerable.Range(0, 30).Select(x => y is >= 8 and <= 12 || (y is >= 2 and <= 5 && x is >= 13 and <= 17) ? '~' : '.').ToArray())).ToArray();
            Lies("a pond beside the post", pond, new Vector2(15f, 6f), "we", false);
            string[] wide = Enumerable.Range(0, 20).Select(y => new string(y is >= 10 and <= 15 ? '~' : '.', 30)).ToArray();
            Lies("a post back from the bank", wide, new Vector2(15f, 6f), "we", false);
            Lies("a post far from the river", wide, new Vector2(15f, 1f), "we", true);

            // (d) A bridge over the water straight out from the post: sailed under, never lain under.
            bool[] plain = wide.SelectMany(row => row.Select(c => c == '~')).ToArray();
            if (BoatRoute.Find(0, 0, 30, 20, plain, new Vector2(15f, 8.4f), "we", null, p => Mathf.Abs(p.X - 15f) < 1f) is not BoatRoute past
                || Math.Abs(past.Berth.At.X - 15f) < 1f + (Mathf.Abs(past.Berth.Heading.X) * PaintedHullHalfLong))
            {
                faults.Add("by a bridge the boat lies under it, or finds no way past");
            }

            // (e) This valley's own shores, as drawn: a post posed on the land beside the water, every so many shore tiles.
            SimWorld world = _world!;
            GeneratedMap map = world.Map;
            string way = MapGenerator.CourseOf(world.Config, world.Seed);
            var water = new bool[map.Width * map.Height];
            var shore = new List<Vector2>();
            for (int i = 0; i < water.Length; i++)
            {
                int x = i % map.Width, y = i / map.Width;
                water[i] = Wet(x, y);
                if (!water[i] && x > 3 && y > 3 && x < map.Width - 4 && y < map.Height - 4 && (Wet(x + 1, y) || Wet(x - 1, y) || Wet(x, y + 1) || Wet(x, y - 1)))
                {
                    shore.Add(new Vector2(map.MinX + x, map.MinY + y));
                }
            }

            Func<Vector2, bool> drawn = TakenDown(OpenWaterAsDrawn(world), map.MinX, map.MinY, map.Width, map.Height);
            int posed = 0, anchored = 0, brushing = 0, dryBerths = 0;
            double ms = 0;
            for (int k = 0; k < shore.Count; k += Math.Max(1, shore.Count / 24))
            {
                posed++;
                long started = System.Diagnostics.Stopwatch.GetTimestamp();
                BoatRoute? found = BoatRoute.Find(map.MinX, map.MinY, map.Width, map.Height, water, shore[k], way, drawn);
                ms += System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                if (found is not BoatRoute route)
                {
                    faults.Add($"this valley's river is not sailed past a post at {shore[k]}");
                    continue;
                }

                anchored += route.AtAnchor ? 1 : 0;
                dryBerths += PaintedHullDry(route.Berth.At, route.Berth.Heading, drawn) > 0 ? 1 : 0;
                brushing += DryMoments(route, drawn) > 0 ? 1 : 0;
                furthestOff = route.AtAnchor ? furthestOff : Mathf.Max(furthestOff, route.Berth.At.DistanceTo(shore[k]));
            }

            if (posed < 12 || dryBerths > 0 || brushing > 0 || _valley?.WeightsBytes is null)
            {
                faults.Add($"along this valley's shores, {posed} posts: {dryBerths} berths with the hull on land, {brushing} visits that cross it (the drawn mix {(_valley?.WeightsBytes is null ? "missing" : "read")})");
            }

            // (f) Two tiles side by side, land and water, the mix crossing a half at their edge; then a building's mask over the water.
            const int Per = ValleyTexture.WeightsPerTile;
            var mix = new byte[2 * Per * Per * 4];
            for (int i = 0; i < 2 * Per * Per; i++)
            {
                mix[(i * 4) + 3] = (byte)(i % (2 * Per) >= Per ? 200 : 60);
            }

            var bare = new byte[2 * DryPerTile * DryPerTile];
            var under = Enumerable.Repeat((byte)255, bare.Length).ToArray();
            bool land = WaterIsDrawnAt(0.5f, 0.5f, 2, 1, mix, bare, (_, _) => true), river2 = WaterIsDrawnAt(1.5f, 0.5f, 2, 1, mix, bare, (_, _) => false);
            bool roofed = WaterIsDrawnAt(1.5f, 0.5f, 2, 1, mix, under, (_, _) => true), tiles = WaterIsDrawnAt(1.5f, 0.5f, 2, 1, null, null, (x, _) => x == 1), off2 = WaterIsDrawnAt(-1f, 0.5f, 2, 1, mix, bare, (_, _) => false);
            if (land || !river2 || roofed || !tiles || !off2)
            {
                faults.Add($"the drawn water reads {land}/{river2}/{roofed}/{tiles}/{off2} on land, on water, on water under a building, with no mix, and past the map's edge (want False/True/False/True/True)");
            }

            return faults.Count == 0
                ? $"[widths] boat's berth: ✅ the whole painted hull is on water while tied up and at every moment of its visit from both ends: on both rivers, close in along the bank; in Joe's own cove; past a pond no river reaches; by a post back from the bank; at anchor with no ropes where no water is near; under no bridge; and for {posed} posts along this valley's shores as drawn ({anchored} at anchor, the furthest berth {furthestOff:F1} tiles from its post, a line found in {ms / posed:F1}ms); tied to two stakes on land"
                : $"[widths] boat's berth: ⛔ {string.Join("; ", faults)}";

            bool Wet(int x, int y) => map.TerrainAt(new GridPos(map.MinX + x, map.MinY + y)) == Terrain.Water;

            // A river drawn by hand: its line found, the painted hull asked of the water at the berth and all through the visit, the ropes.
            BoatRoute? Lies(string where, string[] rows, Vector2 post, string course, bool atAnchor)
            {
                int width = rows[0].Length, height = rows.Length;
                bool[] wet = rows.SelectMany(row => row.Select(c => c == '~')).ToArray();
                bool Open(Vector2 p)
                {
                    int x = Mathf.RoundToInt(p.X), y = Mathf.RoundToInt(p.Y);
                    return x < 0 || y < 0 || x >= width || y >= height || wet[(y * width) + x];
                }

                if (BoatRoute.Find(0, 0, width, height, wet, post, course) is not BoatRoute route)
                {
                    faults.Add($"{where}: no line found");
                    return null;
                }

                List<(Vector2 From, Vector2 Stake)> ropes = BoatRoute.RopesOf(route.Berth.At, route.Berth.Heading, post, Open);
                int dry = PaintedHullDry(route.Berth.At, route.Berth.Heading, Open), moments = DryMoments(route, Open);
                if (route.AtAnchor != atAnchor || dry > 0 || moments > 0 || ropes.Count != (atAnchor ? 0 : 2) || ropes.Any(r => Open(r.Stake) || !Open(r.From)))
                {
                    faults.Add($"{where}: {(route.AtAnchor ? "at anchor" : "berthed")} at {route.Berth.At} facing {route.Berth.Heading}, {dry} points of the hull on land, {moments} moments of the visit that cross it, {ropes.Count} ropes ({ropes.Count(r => Open(r.Stake))} staked in the water)");
                }

                return route;
            }

            // How many points of the painted hull lie on land.
            static int PaintedHullDry(Vector2 at, Vector2 heading, Func<Vector2, bool> open)
            {
                var across = new Vector2(-heading.Y, heading.X);
                int dry = 0;
                for (float u = -PaintedHullHalfLong; u <= PaintedHullHalfLong + 0.001f; u += PaintedHullHalfLong / 10f)
                {
                    for (float v = -PaintedHullHalfWide; v <= PaintedHullHalfWide + 0.001f; v += PaintedHullHalfWide / 3f)
                    {
                        dry += open(at + (heading * u) + (across * v)) ? 0 : 1;
                    }
                }

                return dry;
            }

            // How many of 800 moments of a visit, from upriver and from downriver, put any of the painted hull on land.
            static int DryMoments(BoatRoute route, Func<Vector2, bool> open)
            {
                const ulong Appears = 1000, Docks = 1100, Leaves = 1110, Sail = 100;
                int dry = 0;
                foreach (bool fromUpriver in new[] { true, false })
                {
                    for (int k = 0; k < 400; k++)
                    {
                        double now = Appears + ((Leaves + Sail - Appears) * (k / 400.0));
                        (bool shown, Vector2 at, Vector2 heading) = route.Where(now, Appears, Docks, Leaves, Sail, fromUpriver);
                        dry += shown && PaintedHullDry(at, heading, open) > 0 ? 1 : 0;
                    }
                }

                return dry;
            }
        }
        catch (Exception e)
        {
            return $"[widths] boat's berth: ⛔ the check threw: {e.Message}";
        }
    }
}
