using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ W8's fire, painted (A385, <c>fire-art.md</c>; Joe's calls A383, the two-phase burn A384). A building a fire touched is drawn
/// in its own place in the roof pass — under the canopy, inside its footprint, turned with it — never by the tile:
/// <list type="bullet">
/// <item><b>Phase 1, a day — the roof ablaze</b> (call 1): the roof standing, sooted, flames along its ridge swaying slowly, a dark
/// smoke column, and the light on the ground round it (Joe: <i>"the fire should give off light in night mode"</i>).</item>
/// <item><b>Phase 2, two days — the roof fallen in, its frame burning</b> (call 1c): no roof; the char with its timbers aglow, low
/// flames among them, the heaviest smoke, the light lower and redder — all dying down.</item>
/// <item><b>Burnt</b> (call 2): the roof's charred skeleton over the whole footprint, the smoke trailing two days (1b), the snow on
/// it as on the ground (call 6) — never a roof, so it cannot read as a ruin fallen in by age.</item>
/// <item><b>Scorched</b> (call 3): phase 1 for its day, then the roof with strong soot at one end.</item>
/// </list>
/// ⛔ Cut short the moment the rebuild is started: a builder never works inside a fire. ⛔ View only: the sim closed, emptied and
/// took the family in at the hour it caught (D1021).
/// </summary>
public partial class VillageMap
{
    /// <summary>Where W8's fire paintings live (A385).</summary>
    internal const string FirePaintingsAt = "res://textures/buildings/fire/";

    /// <summary>Phase 1's length, in game days (A384, Joe: <i>"Yes, 1 + 2 days"</i>).</summary>
    internal const float RoofAblazeDays = 1f;

    /// <summary>Phase 2's length, in game days (A384).</summary>
    internal const float FrameBurnsDays = 2f;

    /// <summary>How long the smoke trails after a burnt building's fire is out, in game days (call 1b).</summary>
    internal const float SmokeTrailsDays = 2f;

    /// <summary>A building a fire touched, as the view keeps it: where it is drawn (the view's tiles) and its rebuild, if raised.</summary>
    internal readonly record struct FireSite(FireMark Mark, Vector2 At, int Wide, int Deep, Workplace? Rebuild);

    /// <summary>A fire site and how it looks now.</summary>
    internal readonly record struct FireNow(FireSite Site, FireLook Look, float Days);

    /// <summary>
    /// ⭐ How a fire looks at a moment, every part a weight from 0 to 1 (A386, Joe: <i>"the transitions feel abrupt. is there a way
    /// to smooth them?"</i>) — so nothing appears, vanishes or changes at a stroke: the fire catches over a few hours, the roof falls
    /// in over half a day as the char shows through it, the frame's glow, flames and light die all the way to nothing by the end of
    /// day 3, the smoke thins from one strength into the next, and the rebuild's site fades in as the flames end.
    /// </summary>
    /// <param name="Roof">The roof, drawn at this alpha over the char (1 standing … 0 fallen in).</param>
    /// <param name="Char">The charred skeleton, under the roof.</param>
    /// <param name="Ridge">Phase 1: the flames along the ridge, the glow on the building and the warm light on the ground.</param>
    /// <param name="Soot">The roof's soot (a scorched building's first layer).</param>
    /// <param name="SecondSoot">A scorched building's second layer — the strong soot (call 3), as its fire goes out.</param>
    /// <param name="Embers">Phase 2: the char's timbers aglow, and the lower, redder light.</param>
    /// <param name="LowFlames">Phase 2: the low flames standing among the timbers coming up (each then dies at its own time).</param>
    /// <param name="Through">How far through phase 2 (0 just fallen … 1 out) — when each low flame dies.</param>
    /// <param name="Smoke">The smoke's strength (1 the heaviest).</param>
    /// <param name="SecondColumn">The second smoke column's share of it.</param>
    /// <param name="Site">The rebuild's or repair's site — hidden while the fire burns, faded in as it goes out.</param>
    internal readonly record struct FireLook(
        float Roof, float Char, float Ridge, float Soot, float SecondSoot, float Embers, float LowFlames, float Through, float Smoke,
        float SecondColumn, float Site);

    /// <summary>Pure: 0 before <paramref name="from"/>, 1 after <paramref name="to"/>, eased between (no edge to see at either end).</summary>
    internal static float FireRamp(float days, float from, float to)
    {
        float t = Mathf.Clamp((days - from) / (to - from), 0f, 1f);
        return t * t * (3f - (2f * t));
    }

    /// <summary>
    /// ⭐ Pure: a fire's look <paramref name="days"/> after it caught (A384's phases, A386's blends). Burnt down: phase 1 a day, the
    /// roof falling in from ¾ to 1¼; phase 2 to day 3, dying down to nothing; the smoke thinning to none by day 5. Put out by a
    /// well: its day ablaze, out from 0.6 to 1, the strong soot laid as it goes out. A rebuild started puts it at day 3 (burnt) or
    /// 1¼ (put out) at least: a builder never works inside a fire.
    /// </summary>
    internal static FireLook FireLookOf(float days, bool scorched, bool rebuildStarted)
    {
        float d = rebuildStarted ? Mathf.Max(days, scorched ? 1.25f : RoofAblazeDays + FrameBurnsDays) : days;
        float caught = FireRamp(d, 0f, 0.25f);
        if (scorched)
        {
            float outNow = FireRamp(d, 0.6f, 1f);
            return new FireLook(1f, 0f, caught * (1f - outNow), FireRamp(d, 0f, 0.5f), FireRamp(d, 0.6f, 1.2f), 0f, 0f, 0f,
                0.55f * caught * (1f - FireRamp(d, 0.6f, 1.5f)), 0f, FireRamp(d, 0.8f, 1.2f));
        }

        float fallen = FireRamp(d, 0.75f, 1.25f);
        float through = Mathf.Clamp((d - RoofAblazeDays) / FrameBurnsDays, 0f, 1f);
        float dying = 1f - FireRamp(d, RoofAblazeDays, RoofAblazeDays + FrameBurnsDays);
        float out_ = RoofAblazeDays + FrameBurnsDays;
        float smoke = caught * (0.9f + (0.1f * fallen)) * (1f - (0.35f * through)) * (1f - FireRamp(d, out_, out_ + SmokeTrailsDays));
        return new FireLook(1f - fallen, fallen, caught * (1f - fallen), FireRamp(d, 0f, 0.5f), 0f, fallen * dying,
            FireRamp(d, 0.9f, 1.3f), through, smoke, 1f - FireRamp(d, 2.25f, 3f), FireRamp(d, out_ - 0.5f, out_));
    }

    /// <summary>Pure: a low flame's size (0 … 1) as phase 2 goes <paramref name="through"/> — each dies at its own <paramref name="end"/> (0.45 … 1), shrinking over the last 0.3 before it.</summary>
    internal static float LowFlameLeft(float through, float end) => 1f - FireRamp(through, end - 0.3f, end);

    /// <summary>Pure: the painting a footprint takes — 1×1, 2×1, 2×2 or 3×2, its long side first; anything bigger the 3×2.</summary>
    internal static string FireSizeOf(int wide, int deep)
    {
        int a = Math.Max(wide, deep), b = Math.Min(wide, deep);
        return a >= 3 ? "3x2" : a == 2 && b == 2 ? "2x2" : a == 2 ? "2x1" : "1x1";
    }

    // ------------------------------------------------------------------ kept between frames (CLAUDE.md: nothing derivable rebuilt per frame)

    private readonly List<FireSite> _fireSites = new();
    private SimWorld? _fireSitesOf;
    private int _fireSitesKey;

    /// <summary>How many times the fire sites were found again (the probe asks; never hashed).</summary>
    internal int FireSiteFindings { get; private set; }

    private readonly Dictionary<string, Texture2D?> _firePaintings = new();

    /// <summary>A fire painting by its name (<c>char_2x1</c>, <c>flame_0</c>, <c>risk</c>), loaded once.</summary>
    internal Texture2D? FirePainting(string name)
    {
        if (!_firePaintings.TryGetValue(name, out Texture2D? painting))
        {
            string path = FirePaintingsAt + name + ".png";
            painting = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            if (painting is null)
            {
                GD.PushError($"fire: the painting {path} is missing");
            }

            _firePaintings[name] = painting;
        }

        return painting;
    }

    /// <summary>
    /// ⭐ The buildings a fire touched, found again only when the marks or what stands change — its key is the marks themselves
    /// (a handful a year, never hashed) and the world's own standing counter. Most of the year it is empty, and nothing is asked.
    /// </summary>
    internal IReadOnlyList<FireSite> TheFireSites()
    {
        if (_world is not SimWorld world || world.FireMarks.Count == 0)
        {
            _fireSites.Clear();
            _fireSitesOf = _world;
            _fireSitesKey = 0;
            return _fireSites;
        }

        var key = new HashCode();
        key.Add(world.SettledStandingGeneration);
        key.Add(world.BuildingGeneration);
        foreach (FireMark mark in world.FireMarks)
        {
            key.Add(mark);
        }

        int now = key.ToHashCode();
        if (ReferenceEquals(_fireSitesOf, world) && now == _fireSitesKey)
        {
            return _fireSites;
        }

        _fireSitesOf = world;
        _fireSitesKey = now;
        FireSiteFindings++;
        _fireSites.Clear();
        foreach (FireMark mark in world.FireMarks)
        {
            if (FireSiteOf(world, mark) is FireSite site)
            {
                _fireSites.Add(site);
            }
        }

        return _fireSites;
    }

    /// <summary>A mark's building: its rebuild or repair, which stands where it stood — else what still stands on its tile.</summary>
    private static FireSite? FireSiteOf(SimWorld world, FireMark mark)
    {
        if (world.RepairSiteAt(mark.Site) is Workplace rebuild)
        {
            return new FireSite(mark, InViewTiles(rebuild.Position), rebuild.ExtentWidth, rebuild.ExtentHeight, rebuild);
        }

        foreach (Workplace w in world.Workplaces)
        {
            if (!w.IsSite && w.Position.ToTile() == mark.Site)
            {
                return new FireSite(mark, InViewTiles(w.Position), w.ExtentWidth, w.ExtentHeight, null);
            }
        }

        foreach (StoreBuilding s in world.StoreBuildings)
        {
            if (s.Position.ToTile() == mark.Site)
            {
                return new FireSite(mark, InViewTiles(s.Position), s.ExtentWidth, s.ExtentHeight, null);
            }
        }

        foreach (Library l in world.Libraries)
        {
            if (l.Position.ToTile() == mark.Site)
            {
                return new FireSite(mark, InViewTiles(l.Position), l.ExtentWidth, l.ExtentHeight, null);
            }
        }

        foreach (Household h in world.Households)
        {
            if (h.HomePosition is Point home && home.ToTile() == mark.Site)
            {
                BuildingRow row = world.HomeRowOf(h);
                return new FireSite(mark, InViewTiles(home), row.ExtentWidth, row.ExtentHeight, null);
            }
        }

        return null;
    }

    /// <summary>
    /// A fire site's look at <paramref name="tick"/> and <paramref name="between"/> of the way to the next — the map's own
    /// in-between-ticks share, so the picture moves on every frame rather than a quarter-day at a step (A386).
    /// </summary>
    internal static FireNow FireNowOf(FireSite site, ulong tick, double between, int ticksPerDay)
    {
        float days = (float)(((long)tick - (long)site.Mark.AtTick + Math.Clamp(between, 0.0, 1.0)) / Math.Max(1, ticksPerDay));
        bool started = site.Rebuild?.Construction is { } plan && (plan.WorkDone > 0 || plan.TotalDelivered > 0);
        return new FireNow(site, FireLookOf(days, site.Mark.Scorched, started), days);
    }

    /// <summary>The fire on the building drawn at <paramref name="at"/> (the view's tiles), if any — nothing asked while there is none.</summary>
    internal FireNow? FireOnTheBuildingAt(Vector2 at)
    {
        IReadOnlyList<FireSite> sites = TheFireSites();
        for (int i = 0; i < sites.Count; i++)
        {
            if ((sites[i].At - at).LengthSquared() < 0.09f)
            {
                return FireNowOf(sites[i], _world!.Tick, _alpha, _world.Config.TicksPerDay);
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ How much of a rebuild's (or a scorched building's repair's) site is drawn, 0 … 1: none while the fire burns on it — there
    /// is no building site to see, only the fire — and faded in as it goes out (A386). Then it draws as every site does: over the
    /// char, the rebuild rising, which is A53's purpose; white at night as every site's edge is. 1 for every other site.
    /// </summary>
    private float TheFireLeavesTheSite(Workplace site)
    {
        if (!PaintsBuildings || site.Construction is not { Repairing: true } || _world is not SimWorld world)
        {
            return 1f;
        }

        IReadOnlyList<FireSite> sites = TheFireSites();
        for (int i = 0; i < sites.Count; i++)
        {
            if (ReferenceEquals(sites[i].Rebuild, site))
            {
                return FireNowOf(sites[i], world.Tick, _alpha, world.Config.TicksPerDay).Look.Site;
            }
        }

        return 1f;
    }

    // ------------------------------------------------------------------ the drawing

    /// <summary>
    /// Before the roof: the light on the ground (phase 1's warm, phase 2's lower and redder), and the char with its embers, low
    /// flames and snow — under the roof, which is drawn over them at <see cref="FireLook.Roof"/> as it falls in.
    /// </summary>
    private void DrawTheFireUnderTheRoof(FireNow fire, Vector2 centre, float wide, float deep, ushort facing, FireShape? shape = null)
    {
        FireMark mark = fire.Site.Mark;
        FireLook look = fire.Look;
        float ppt = _pixelsPerTile;

        // ⭐ The light on the ground round it, before its roof, so the walls and the yard are lit: faint by day, strong by night.
        if (look.Ridge > 0f)
        {
            float r = (mark.Scorched ? 1.8f : 2.8f) * ppt;
            DrawTextureRect(ThePool(), new Rect2(centre - new Vector2(r, r), new Vector2(r, r) * 2f), tile: false,
                modulate: Lifted(FireLight, 1f) with { A = (0.08f + (0.62f * _nightLevel)) * (mark.Scorched ? 0.7f : 1f) * look.Ridge });
        }

        if (look.Embers > 0f)
        {
            float r = (2.2f - (0.6f * look.Through)) * ppt;
            DrawTextureRect(ThePool(), new Rect2(centre - new Vector2(r, r), new Vector2(r, r) * 2f), tile: false,
                modulate: Lifted(FireEmberLight, 1f) with { A = (0.06f + (0.55f * _nightLevel)) * look.Embers });
        }

        if (look.Char <= 0f)
        {
            return;
        }

        // The burnt ground fills the whole footprint — the walls stood there — not the roof's 0.8.
        float s = 1f / 0.8f * 0.96f;
        string size = FireSizeOf(fire.Site.Wide, fire.Site.Deep);
        if (FirePainting($"char_{size}") is Texture2D char_)
        {
            // ⭐ A609: a painted version's burnt ground in its own shape, frayed at its edge.
            Color burnt = AtNight(Colors.White, new Color(0.42f, 0.45f, 0.62f)) with { A = look.Char };
            if (shape is null)
            {
                DrawFireQuad(char_, centre, wide * s, deep * s, facing, burnt);
            }
            else
            {
                DrawOverTheShape(char_, shape.Burnt, burnt);
            }
        }

        if (look.Embers > 0f && FirePainting($"embers_{size}") is Texture2D embers)
        {
            Color glowing = Lifted(Colors.White, 1f) with { A = look.Embers };
            if (shape is null)
            {
                DrawFireQuad(embers, centre, wide * s, deep * s, facing, glowing);
            }
            else
            {
                DrawOverTheShape(embers, shape.Burnt, glowing);
            }
        }

        // Low flames standing among the fallen timbers, each dying down at its own time.
        if (look.LowFlames > 0f)
        {
            int seed = FireSeedOf(mark);
            Vector2[] q = FootprintQuad(centre, wide, deep, facing);
            int n = Math.Max(1, (int)Mathf.Round(Mathf.Max(wide, deep) / 0.8f * 1.5f));
            for (int i = 0; i < n; i++)
            {
                float left = look.LowFlames * LowFlameLeft(look.Through, 0.45f + (0.55f * Hash01(seed, i, 557)));
                if (left <= 0f)
                {
                    continue;
                }

                float u = 0.2f + (0.6f * Hash01(seed, i, 313)), v = 0.25f + (0.5f * Hash01(seed, i, 717));
                Vector2 foot = shape is null
                    ? q[0].Lerp(q[1], u).Lerp(q[3].Lerp(q[2], u), v)
                    : ToScreen(shape.Ridge[(int)(u * (shape.Ridge.Length - 1))]) + (new Vector2(v - 0.5f, v - 0.5f) * 0.3f * ppt);
                float high = (0.35f + (0.2f * Hash01(seed, i, 911))) * ppt * (0.4f + (0.6f * left));
                DrawAFlame(foot, high, 0.65f, Math.Abs(i + seed) % 3, (float)(_peopleClock * 1.1) + (i * 1.7f), 0.9f * left);
            }
        }

        // Call 6: the char takes the snow as the ground does — a pale wash at the snow lying, the timbers through it.
        float lying = TheSnowNow().Lying * look.Char;
        if (lying > 0.01f)
        {
            Color snow = AtNight(new Color(0.93f, 0.94f, 0.96f, 0.62f * lying), new Color(0.55f, 0.58f, 0.7f, 0.62f * lying));
            if (shape is null)
            {
                DrawColoredPolygon(FootprintQuad(centre, wide * s * 0.97f, deep * s * 0.94f, facing), snow);
            }
            else
            {
                DrawOverTheShape(null, shape.Burnt, snow);
            }
        }
    }

    /// <summary>After the roof (or where it was): its soot, phase 1's glow and ridge flames, and the smoke — each at its weight.</summary>
    private void DrawTheFireOverTheRoof(FireNow fire, Vector2 centre, float wide, float deep, ushort facing, FireShape? shape = null)
    {
        FireMark mark = fire.Site.Mark;
        FireLook look = fire.Look;
        float ppt = _pixelsPerTile;
        int seed = FireSeedOf(mark);
        if (FirePainting($"soot_{FireSizeOf(fire.Site.Wide, fire.Site.Deep)}") is Texture2D soot)
        {
            // Call 3, the strong soot: a scorched roof's second layer is laid as its fire goes out.
            foreach (float layer in new[] { look.Soot * look.Roof, look.SecondSoot * look.Roof })
            {
                if (layer > 0f && shape is not null)
                {
                    DrawOverTheShape(soot, shape.Roof, Colors.White with { A = layer });
                }
                else if (layer > 0f)
                {
                    DrawFireQuad(soot, centre, wide * 1.04f, deep * 1.04f, facing, Colors.White with { A = layer });
                }
            }
        }

        if (look.Ridge > 0f)
        {
            // The glow on the building itself, strongest by night.
            float glow = Mathf.Max(wide, deep) * 0.9f * ppt;
            DrawTextureRect(ThePool(), new Rect2(centre - new Vector2(glow, glow), new Vector2(glow, glow) * 2f), tile: false,
                modulate: Lifted(FireGlow, 1f) with { A = ((mark.Scorched ? 0.25f : 0.38f) + (0.5f * _nightLevel)) * look.Ridge });

            // Flames standing along the ridge, each a painted tongue, swaying slowly — no flicker, no pulse (§1.2); rising as it
            // catches, sinking as the roof falls in or the neighbours put it out.
            Vector2[] q = FootprintQuad(centre, wide, deep, facing);
            (Vector2 a, Vector2 b) = deep > wide ? ((q[0] + q[1]) / 2f, (q[2] + q[3]) / 2f) : ((q[0] + q[3]) / 2f, (q[1] + q[2]) / 2f);
            int n = mark.Scorched ? 1 : Math.Max(2, (int)Mathf.Round(Mathf.Max(wide, deep) / 0.8f * 1.6f));
            for (int i = 0; i < n; i++)
            {
                float t = n == 1 ? 0.3f : 0.12f + (0.76f * i / (n - 1));
                float high = (0.75f + (0.35f * Hash01(seed, i, 911))) * ppt * (mark.Scorched ? 0.6f : 1f) * (0.4f + (0.6f * look.Ridge));
                Vector2 onRidge = shape is null ? a.Lerp(b, t) : ToScreen(shape.Ridge[(int)Mathf.Round(t * (shape.Ridge.Length - 1))]);
                DrawAFlame(onRidge + new Vector2(0f, 0.12f * ppt), high, 0.6f, Math.Abs(i + seed) % 3, (float)(_peopleClock * 1.3) + i, 0.95f * look.Ridge);
            }
        }

        if (look.Smoke > 0f)
        {
            DrawTheFireSmoke(fire.Site.At, look.Smoke, mark.Scorched ? null : look.SecondColumn, seed);
        }
    }

    /// <summary>One painted tongue of flame standing on <paramref name="foot"/>, swaying slowly.</summary>
    private void DrawAFlame(Vector2 foot, float high, float aspect, int painting, float swayAt, float alpha)
    {
        if (FirePainting($"flame_{painting}") is not Texture2D flame)
        {
            return;
        }

        float wide = high * aspect;
        float sway = 0.06f * high * Mathf.Sin(swayAt);
        DrawTextureRect(flame, new Rect2(foot - new Vector2((wide / 2f) - sway, high), new Vector2(wide, high)), tile: false,
            modulate: Lifted(Colors.White, 1f) with { A = alpha });
    }

    /// <summary>
    /// Dark smoke rising from the building — the chimney's puffs, bigger, more of them, a 6 s rise: one column on a building put
    /// out (<paramref name="second"/> null), two on one burning down, the second thinning away on its own (A386) while the first
    /// stays where it stood.
    /// </summary>
    private void DrawTheFireSmoke(Vector2 at, float strength, float? second, int seed)
    {
        Texture2D[] puffs = ThePuffs();
        float ppt = _pixelsPerTile;
        int columns = second is null ? 1 : 2;
        for (int c = 0; c < columns; c++)
        {
            float share = c == 0 ? 1f : second!.Value;
            if (share <= 0f)
            {
                continue;
            }

            Vector2 from = at + new Vector2((c - ((columns - 1) / 2f)) * 0.5f, -0.2f);
            float phase = Hash01(seed, c, 4451);
            for (int i = 0; i < 9; i++)
            {
                float u = (float)(((_peopleClock / 6.0) + (i / 9f) + phase) % 1.0);
                var offset = new Vector2((0.9f * u * u) + (0.08f * Mathf.Sin((u * 5f) + (phase * 6f))), -2.6f * u);
                float radius = 0.35f + (0.75f * u);
                float show = Mathf.Min(1f, u / 0.08f) * Mathf.Pow(1f - u, 1.1f) * strength * share;
                Vector2 p = ToScreen(from + offset);
                var size = new Vector2(2f * radius, 1.56f * radius) * ppt;
                DrawTextureRect(puffs[(i + c) % PuffPaintings], new Rect2(p - (size / 2f), size), tile: false,
                    modulate: AtNight(new Color(0.48f, 0.44f, 0.42f, show), new Color(0.25f, 0.25f, 0.3f, show)));
            }
        }
    }

    /// <summary>A painting laid over a building's turned footprint, its long side along the building's.</summary>
    private void DrawFireQuad(Texture2D painting, Vector2 centre, float wide, float deep, ushort facing, Color modulate)
    {
        Vector2[] q = FootprintQuad(centre, wide, deep, facing);
        Vector2[] uv = deep > wide
            ? new[] { new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1) }
            : new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        DrawPolygon(q, new[] { modulate, modulate, modulate, modulate }, uv, painting);
    }

    private static int FireSeedOf(FireMark mark) => (mark.Site.X * 31) + (mark.Site.Y * 17);

    // ------------------------------------------------------------------ the at-risk seal (call 4)

    private readonly List<(Vector2 At, float Wide, float Deep, ushort Facing)> _fireSeals = new();
    private IReadOnlyCollection<GridPos>? _fireSealsFor;

    /// <summary>How many times the seals were placed again (the probe asks; never hashed).</summary>
    internal int FireSealPlacings { get; private set; }

    /// <summary>
    /// ⭐ Each hearth at risk's drawn footprint (the view's tiles), placed again only when the sim's own risk index is rebuilt — it
    /// is a new set each time it is (`SimWorld.BuildTheRiskIndexIfStale`), so the set itself is the honest counter.
    /// </summary>
    internal IReadOnlyList<(Vector2 At, float Wide, float Deep, ushort Facing)> TheFireSeals(IReadOnlyCollection<GridPos> atRisk)
    {
        if (ReferenceEquals(atRisk, _fireSealsFor))
        {
            return _fireSeals;
        }

        _fireSealsFor = atRisk;
        FireSealPlacings++;
        _fireSeals.Clear();
        if (atRisk.Count == 0 || _world is not SimWorld world)
        {
            return _fireSeals;
        }

        var wanted = new HashSet<GridPos>(atRisk);
        foreach (Household h in world.Households)
        {
            if (h.HasHome && h.HomePosition is Point home && wanted.Remove(home.ToTile()))
            {
                BuildingRow row = world.HomeRowOf(h);
                float share = DrawnShareOf(h.HomeKind);
                _fireSeals.Add((InViewTiles(home), row.ExtentWidth * share, row.ExtentHeight * share, h.HomeFacing.Raw));
            }
        }

        foreach (Workplace w in world.Workplaces)
        {
            if (!w.IsSite && wanted.Remove(w.Position.ToTile()))
            {
                _fireSeals.Add((InViewTiles(w.Position), w.ExtentWidth * 0.8f, w.ExtentHeight * 0.8f, w.Facing.Raw));
            }
        }

        foreach (StoreBuilding s in world.StoreBuildings)
        {
            if (wanted.Remove(s.Position.ToTile()))
            {
                _fireSeals.Add((InViewTiles(s.Position), s.ExtentWidth * 0.8f, s.ExtentHeight * 0.8f, s.Facing.Raw));
            }
        }

        foreach (Library l in world.Libraries)
        {
            if (wanted.Remove(l.Position.ToTile()))
            {
                _fireSeals.Add((InViewTiles(l.Position), l.ExtentWidth * 0.8f, l.ExtentHeight * 0.8f, l.Facing.Raw));
            }
        }

        // Anything else at risk keeps a seal on its own tile.
        foreach (GridPos tile in wanted)
        {
            _fireSeals.Add((new Vector2(tile.X, tile.Y), 0.8f, 0.8f, 0));
        }

        return _fireSeals;
    }

    /// <summary>Pure: the seal's side in pixels at a zoom — 0.42 of a tile, held to 13–30 px so it stays a note, never a sign.</summary>
    internal static float FireSealPixels(float pixelsPerTile) => Mathf.Clamp(0.42f * pixelsPerTile, 13f, 30f);

    /// <summary>Pure: the top-right-most corner of a quad on screen, where the seal sits.</summary>
    internal static Vector2 TopRightOf(Vector2[] quad)
    {
        Vector2 corner = quad[0];
        for (int k = 1; k < quad.Length; k++)
        {
            if (quad[k].Y - (quad[k].X * 0.6f) < corner.Y - (corner.X * 0.6f))
            {
                corner = quad[k];
            }
        }

        return corner;
    }

    /// <summary>
    /// Call 4: a small flame on a parchment seal at the top-right corner of each hearth at risk's roof — a note about the
    /// building, no ring, outline or tint, so it reads as neither a selection nor a zone. Over the canopy, as a mark must be seen.
    /// </summary>
    private void DrawTheFireSeals(IReadOnlyCollection<GridPos> atRisk)
    {
        if (atRisk.Count == 0 || FirePainting("risk") is not Texture2D seal)
        {
            return;
        }

        float px = FireSealPixels(_pixelsPerTile);
        foreach ((Vector2 at, float wide, float deep, ushort facing) in TheFireSeals(atRisk))
        {
            Vector2 corner = TopRightOf(FootprintQuad(ToScreen(at), wide, deep, facing));
            DrawTextureRect(seal, new Rect2(corner - new Vector2(px * 0.5f, px * 0.75f), new Vector2(px, px)), tile: false,
                modulate: Lifted(Colors.White, 1f));
        }
    }

    /// <summary>The fire's light on the ground (phase 1), its glow on the building, and phase 2's lower, redder light.</summary>
    private static readonly Color FireLight = new("#f2a04a");

    private static readonly Color FireGlow = new("#f0903a");

    private static readonly Color FireEmberLight = new("#e0702e");
}
