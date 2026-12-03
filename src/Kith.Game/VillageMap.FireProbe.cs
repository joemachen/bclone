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
    /// one ablaze, two the frame burning, then out; put out, one; a rebuild started ends it; (d) the smoke trails two days,
    /// thinning; (e) a burnt mark posed on the founding's store is found once, at the store's place and nowhere else, its roof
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

        // (c) The phases (A384, Joe: "Yes, 1 + 2 days").
        foreach ((float days, bool scorched, bool started, FirePhase want) in new[]
        {
            (0f, false, false, FirePhase.RoofAblaze), (0.99f, false, false, FirePhase.RoofAblaze), (1f, false, false, FirePhase.FrameBurning),
            (2.99f, false, false, FirePhase.FrameBurning), (3f, false, false, FirePhase.Out), (2f, false, true, FirePhase.Out),
            (0.5f, true, false, FirePhase.RoofAblaze), (1f, true, false, FirePhase.Out), (2f, true, false, FirePhase.Out),
        })
        {
            if (FirePhaseOf(days, scorched, started) != want)
            {
                faults.Add($"day {days}, {(scorched ? "put out" : "burnt")}{(started ? ", its rebuild started" : "")}, is {FirePhaseOf(days, scorched, started)} (want {want})");
            }
        }

        // (d) The smoke trails two days after the flames are out, thinning from 0.65 to none.
        foreach ((float since, float want) in new[] { (-0.1f, 0f), (0f, 0.65f), (1f, 0.325f), (1.99f, 0.00325f), (2f, 0f), (3f, 0f) })
        {
            if (Mathf.Abs(TrailingSmoke(since) - want) > 0.001f)
            {
                faults.Add($"{since} days out the smoke is {TrailingSmoke(since):F4} (want {want})");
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
                foreach ((float day, bool scorched, bool stands, FirePhase phase) in new[]
                {
                    (0f, false, true, FirePhase.RoofAblaze), (1.5f, false, false, FirePhase.FrameBurning), (4f, false, false, FirePhase.Out),
                    (0f, true, true, FirePhase.RoofAblaze), (1.5f, true, true, FirePhase.Out), (4f, true, true, FirePhase.Out),
                })
                {
                    FireSite posed = sites[0] with { Mark = sites[0].Mark with { Scorched = scorched } };
                    FireNow now = FireNowOf(posed, world.Tick + (ulong)(day * perDay), perDay);
                    if (now.Phase != phase || now.RoofStands != stands)
                    {
                        faults.Add($"{(scorched ? "scorched" : "burnt")}, day {day}: {now.Phase}, roof standing {now.RoofStands} (want {phase}, {stands})");
                    }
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
            ? "[widths] fire pictures: ✅ 16 paintings at their sizes; the phases 1 + 2 days, put out 1, cut short by the rebuild; the smoke trails 2 days; a posed mark found once, on its own roof, the roof gone in phase 2; a seal a hearth, placed once an index, 13–30 px"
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
