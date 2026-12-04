using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>fire pictures:</c> line (A385, <c>fire-art.md §4</c>).</summary>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ W8's fire, painted, checked headless. Every expectation is named from the spec — the files and their sizes, the phases'
    /// days, the seal's clamp — never read back from the code's own lists (art traps 17, 25): (a) the paintings load from their
    /// own paths, at their painted sizes with mipmaps; (b) a footprint takes its size's painting; (c) the phases fall on their days —
    /// one ablaze, two the frame burning, then out; put out, one; a rebuild started ends it; the smoke out by day 5; (d) no
    /// cut anywhere (A386) — sampled every 0.01 day, no part moves more than 0.08 — and each low flame dies by day 3; (e) a burnt mark posed on the founding's store is found once, at the store's place and nowhere else, its roof
    /// standing on day 0 and gone on days 1½ and 4, a scorched one's roof standing throughout; asked again with nothing
    /// changed, nothing is found again; taken back, nothing is left; (f) a seal per hearth at risk, placed once per risk index,
    /// at the roof's top-right corner, 13–30 px.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): the flames, the light, the char under snow and the site hidden in the fire are the renders'.</remarks>
    internal string TheFirePicturesHold()
    {
        if (_world is not SimWorld world || world.StoreBuildings.Count == 0)
        {
            return "[widths] fire pictures: ⛔ no world with a store to pose on";
        }

        var faults = new List<string>();

        // (a) The paintings, as fire-art.md §4 names them: char, embers and soot at 128 px a tile; three flames 96 × 160; the seal 64.
        foreach ((string size, int w, int h) in new[] { ("1x1", 128, 128), ("2x1", 256, 128), ("2x2", 256, 256), ("3x2", 384, 256) })
        {
            foreach (string kind in new[] { "char", "embers", "soot" })
            {
                CheckFirePainting(faults, $"{kind}_{size}", w, h);
            }
        }

        for (int i = 0; i < 3; i++)
        {
            CheckFirePainting(faults, $"flame_{i}", 96, 160);
        }

        CheckFirePainting(faults, "risk", 64, 64);

        // (b) A footprint takes its size's painting, its long side first; anything bigger the 3 × 2.
        foreach ((int w, int d, string want) in new[]
        {
            (1, 1, "1x1"), (2, 1, "2x1"), (1, 2, "2x1"), (2, 2, "2x2"), (3, 2, "3x2"), (2, 3, "3x2"), (3, 3, "3x2"), (4, 2, "3x2"),
        })
        {
            if (FireSizeOf(w, d) != want)
            {
                faults.Add($"a {w} × {d} footprint takes {FireSizeOf(w, d)} (want {want})");
            }
        }

        // (c) The look on the days the spec names (A384's 1 + 2 days, A386's blends).
        static string Read(FireLook l) =>
            $"roof {l.Roof:F2}, char {l.Char:F2}, ridge {l.Ridge:F2}, soot2 {l.SecondSoot:F2}, embers {l.Embers:F2}, low {l.LowFlames:F2}, smoke {l.Smoke:F2}, col2 {l.SecondColumn:F2}, site {l.Site:F2}";
        foreach ((float days, bool scorched, bool started, Func<FireLook, bool> holds, string want) in new (float, bool, bool, Func<FireLook, bool>, string)[]
        {
            (0.5f, false, false, l => l.Roof == 1f && l.Char == 0f && l.Ridge == 1f && l.Site == 0f, "the roof ablaze, no char, no site"),
            (1.5f, false, false, l => l.Roof == 0f && l.Char == 1f && l.Ridge == 0f && l.Embers > 0.3f && l.LowFlames == 1f, "fallen in, the frame burning"),
            (2f, false, false, l => l.Site == 0f && l.Embers > 0f, "still burning, its site hidden"),
            (3f, false, false, l => l.Embers == 0f && l.Site == 1f && l.SecondColumn == 0f && Mathf.Abs(l.Smoke - 0.65f) < 0.01f, "out: no glow, the site, one column at 0.65"),
            (5f, false, false, l => l.Smoke == 0f && l.Char == 1f, "the smoke gone, the char"),
            (1.5f, false, true, l => l.Embers == 0f && l.Site == 1f && l.Roof == 0f, "its rebuild started: out"),
            (0.5f, true, false, l => l.Roof == 1f && l.Char == 0f && l.Ridge == 1f && l.SecondSoot == 0f, "put out: ablaze, one soot"),
            (1.25f, true, false, l => l.Roof == 1f && l.Ridge == 0f && l.SecondSoot == 1f && l.Site == 1f, "put out: the strong soot, its site"),
            (2f, true, false, l => l.Smoke == 0f && l.Char == 0f, "put out: no smoke, never a char"),
        })
        {
            FireLook look = FireLookOf(days, scorched, started);
            if (!holds(look))
            {
                faults.Add($"day {days}, {(scorched ? "put out" : "burnt")}{(started ? ", its rebuild started" : "")}: {Read(look)} (want {want})");
            }
        }

        // (d) ⭐ No cut (A386, Joe: "the transitions feel abrupt"): sampled every 0.01 day from the catch to day 6, no part of the
        // look moves more than 0.08 in a step — the steepest blend the spec allows, a quarter-day ease, moves 0.06.
        foreach (bool scorched in new[] { false, true })
        {
            FireLook was = FireLookOf(0f, scorched, false);
            for (int k = 1; k <= 600; k++)
            {
                FireLook now = FireLookOf(k / 100f, scorched, false);
                float[] a = { was.Roof, was.Char, was.Ridge, was.Soot, was.SecondSoot, was.Embers, was.LowFlames, was.Smoke, was.SecondColumn, was.Site };
                float[] b = { now.Roof, now.Char, now.Ridge, now.Soot, now.SecondSoot, now.Embers, now.LowFlames, now.Smoke, now.SecondColumn, now.Site };
                int cut = Enumerable.Range(0, a.Length).FirstOrDefault(i => Mathf.Abs(a[i] - b[i]) > 0.08f, -1);
                if (cut >= 0)
                {
                    faults.Add($"{(scorched ? "put out" : "burnt")}, a cut at day {k / 100f}: part {cut} {a[cut]:F2} → {b[cut]:F2}");
                    break;
                }

                was = now;
            }
        }

        // Each low flame dies by the end of phase 2, at its own time, from its full size.
        foreach (float end in new[] { 0.45f, 0.7f, 1f })
        {
            if (LowFlameLeft(1f, end) != 0f || LowFlameLeft(0f, end) != 1f || LowFlameLeft(end - 0.15f, end) is <= 0f or >= 1f)
            {
                faults.Add($"a low flame ending at {end} is {LowFlameLeft(0f, end)} / {LowFlameLeft(end - 0.15f, end)} / {LowFlameLeft(1f, end)} (want 1, between, 0)");
            }
        }

        // (e) Posed on the founding's store.
        StoreBuilding store = world.StoreBuildings[0];
        var kept = new List<FireMark>(world.FireMarks);
        try
        {
            world.FireMarks.Clear();
            if (TheFireSites().Count != 0)
            {
                faults.Add("with no mark the view keeps a fire site");
            }

            world.FireMarks.Add(new FireMark(store.Tile, world.Tick, Scorched: false));
            int before = FireSiteFindings;
            IReadOnlyList<FireSite> sites = TheFireSites();
            TheFireSites();
            if (FireSiteFindings - before != 1)
            {
                faults.Add($"a mark posed and asked twice was found {FireSiteFindings - before} times (want once)");
            }

            Vector2 at = InViewTiles(store.Position);
            if (sites.Count != 1 || (sites[0].At - at).Length() > 0.001f || sites[0].Wide != store.ExtentWidth || sites[0].Deep != store.ExtentHeight)
            {
                faults.Add($"the store's mark is kept as {string.Join(", ", sites)} (want one at {at}, {store.ExtentWidth} × {store.ExtentHeight})");
            }
            else
            {
                if (FireOnTheBuildingAt(at + new Vector2(0.1f, -0.1f)) is null)
                {
                    faults.Add("the store's own roof finds no fire");
                }

                if (FireOnTheBuildingAt(at + new Vector2(1f, 0f)) is not null)
                {
                    faults.Add("a roof a tile from the store finds its fire");
                }

                int perDay = world.Config.TicksPerDay;
                foreach ((float day, bool scorched, float roof) in new[] { (0f, false, 1f), (1.5f, false, 0f), (4f, false, 0f), (0f, true, 1f), (1.5f, true, 1f), (4f, true, 1f) })
                {
                    FireSite posed = sites[0] with { Mark = sites[0].Mark with { Scorched = scorched } };
                    FireNow now = FireNowOf(posed, world.Tick + (ulong)(day * perDay), 0.0, perDay);
                    if (now.Look.Roof != roof)
                    {
                        faults.Add($"{(scorched ? "scorched" : "burnt")}, day {day}: the roof at {now.Look.Roof} (want {roof})");
                    }
                }

                // Between ticks the picture moves on: half a tick on is half a tick's days, and never past the next tick.
                float half = FireNowOf(sites[0], world.Tick, 0.5, perDay).Days, over = FireNowOf(sites[0], world.Tick, 7.0, perDay).Days;
                if (Mathf.Abs(half - (0.5f / perDay)) > 0.0001f || Mathf.Abs(over - (1f / perDay)) > 0.0001f)
                {
                    faults.Add($"half a tick on is {half} days and seven ticks' share {over} (want {0.5f / perDay} and {1f / perDay})");
                }
            }

            world.FireMarks.Clear();
            if (TheFireSites().Count != 0)
            {
                faults.Add("the mark taken back, a fire site is kept");
            }
        }
        finally
        {
            world.FireMarks.Clear();
            world.FireMarks.AddRange(kept);
            TheFireSites();
        }

        // (f) The seals: the store's and a bare tile's, placed once per risk index; the seal 13–30 px; the top-right corner.
        var bare = new GridPos(store.Tile.X + 40, store.Tile.Y + 40);
        var risk = new HashSet<GridPos> { store.Tile, bare };
        int placed = FireSealPlacings;
        IReadOnlyList<(Vector2 At, float Wide, float Deep, ushort Facing)> seals = TheFireSeals(risk);
        TheFireSeals(risk);
        if (FireSealPlacings - placed != 1)
        {
            faults.Add($"one risk index asked twice placed its seals {FireSealPlacings - placed} times (want once)");
        }

        bool storeSealed = seals.Any(s => (s.At - InViewTiles(store.Position)).Length() < 0.001f && Mathf.IsEqualApprox(s.Wide, store.ExtentWidth * 0.8f));
        bool bareSealed = seals.Any(s => s.At == new Vector2(bare.X, bare.Y));
        if (seals.Count != 2 || !storeSealed || !bareSealed)
        {
            faults.Add($"two hearths at risk have {seals.Count} seals, the store's {storeSealed}, the bare tile's {bareSealed}");
        }

        TheFireSeals(new HashSet<GridPos>(risk));
        if (FireSealPlacings - placed != 2)
        {
            faults.Add("a new risk index did not place the seals again");
        }

        _fireSealsFor = null;
        foreach ((float ppt, float want) in new[] { (10f, 13f), (50f, 21f), (200f, 30f) })
        {
            if (!Mathf.IsEqualApprox(FireSealPixels(ppt), want))
            {
                faults.Add($"at {ppt} px a tile the seal is {FireSealPixels(ppt)} px (want {want})");
            }
        }

        Vector2 corner = TopRightOf(new[] { new Vector2(0, 0), new Vector2(10, 0), new Vector2(10, 10), new Vector2(0, 10) });
        if (corner != new Vector2(10, 0))
        {
            faults.Add($"a square's top-right corner is {corner} (want (10, 0))");
        }

        return faults.Count == 0
            ? "[widths] fire pictures: ✅ 16 paintings at their sizes; the look on its days (1 + 2, put out 1, cut short by the rebuild, the smoke out by day 5); no cut — nothing moves 0.08 in 0.01 day; the low flames die by day 3; a posed mark found once, on its own roof, moving between ticks; a seal a hearth, placed once an index, 13–30 px"
            : $"[widths] fire pictures: ⛔ {string.Join("; ", faults)}";
    }

    private void CheckFirePainting(List<string> faults, string name, int w, int h)
    {
        Texture2D? painting = FirePainting(name);
        if (painting?.ResourcePath != FirePaintingsAt + name + ".png")
        {
            faults.Add($"{name} is {painting?.ResourcePath ?? "missing"}");
            return;
        }

        using Image image = painting.GetImage();
        if (image.GetWidth() != w || image.GetHeight() != h || !image.HasMipmaps())
        {
            faults.Add($"{name} is {image.GetWidth()} × {image.GetHeight()}, mipmaps {image.HasMipmaps()} (want {w} × {h}, mipmapped)");
        }
    }
}
