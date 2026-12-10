using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The fountain painted (A436, <c>gifts.md §8</c>; Joe, of the W12 stand-in: <i>"is that placeholder art? we're going to need
/// to texture it up a bit and i want some fountain water animations too."</i>). The square is painted in layers, each 4 × 4 tiles
/// at 128 px a tile, lit from the upper left like every painted building: the paving in its eight-sided rings, the basin's water,
/// the light moving on it, the raised stone (the moulded coping, the planters and their yews) with its shadow, the four sheets of
/// water spilling from the upper bowl and the rings where they fall, the bowl and its gilded knop, and in the midsummer days the
/// garlands. Only with the watercolour on, as the roofs are; off, <see cref="DrawFountain"/>'s drawing.
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>Meditative pace</b> (Non-Negotiable 2): every motion is a slow loop on the people's clock — still while the village is
/// paused, the game's speed capped as the people's is — and held still with the <i>moving water</i> tick off, as the river is.
/// Nothing flickers: the spills' streaks slide, the rings grow and fade, the light drifts.
/// </para>
/// <para>
/// ⚠️ <b>Turned by its facing less whole quarter turns</b>: the square looks the same a quarter turn round, so the picture is
/// never turned more than 45°, and its painted light stays near the upper left; the shadows are laid on the screen, so they always
/// fall to the lower right. <b>Worn</b> dulls it as <see cref="Weathered"/> dulls the stand-in's stone; <b>fallen in</b>, the
/// basin is dry (its floor painted under the water: flags, a crack, leaves) and the water still.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>Where the fountain's paintings live (A436).</summary>
    internal const string FountainPaintingsAt = "res://textures/buildings/fountain/";

    /// <summary>The fountain's paintings, by name — the probe asks for each.</summary>
    internal static readonly string[] FountainPaintings =
        { "square", "water", "shimmer", "ring", "stone", "spill", "foam", "bowl", "bowlwater", "garland" };

    // The painting's geometry, in tiles from the square's centre (paint_fountain.py's numbers: the ink is laid on them).
    private const float FountainKerbOut = 1.98f;
    internal const float FountainCopingOut = 0.93f, FountainCopingIn = 0.76f;
    private const float FountainPlanterAt = 1.62f, FountainPlanterHalf = 0.2f, FountainYewRadius = 0.17f;
    private const float FountainBowlRadius = 0.33f, FountainBowlWater = 0.24f, FountainKnop = 0.075f;

    /// <summary>Where a spill leaves the bowl and where it falls in, in tiles from the centre.</summary>
    private const float FountainLip = 0.3f, FountainFalls = 0.6f;

    /// <summary>A spill's streaks run its length in this many seconds; a ring grows and fades in this many.</summary>
    internal const float FountainSpillSeconds = 1.3f, FountainRingSeconds = 3.2f;

    /// <summary>The light on the water drifts one repeat in this many seconds — two layers, crossing.</summary>
    internal const float FountainShimmerSeconds = 23f, FountainShimmerOtherSeconds = 31f;

    /// <summary>One repeat of the light on the water, in tiles (the painting holds two each way).</summary>
    internal const float FountainShimmerTiles = 1.7f;

    private static readonly Color FountainShadowWash = new(0.1f, 0.13f, 0.2f, 0.16f);

    private readonly Dictionary<string, CanvasTexture?> _fountainPaintings = new();

    /// <summary>The fountain's own clock (seconds): the people's, held while the <i>moving water</i> tick is off.</summary>
    private double _fountainClock;

    private double _fountainClockAt = double.NaN;

    /// <summary>A fountain painting by its name, loaded once; null (and an error logged once) when it is missing.</summary>
    internal CanvasTexture? FountainPainting(string name)
    {
        if (!_fountainPaintings.TryGetValue(name, out CanvasTexture? held))
        {
            string path = FountainPaintingsAt + "fountain_" + name + ".png";
            Texture2D? painting = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            if (painting is null)
            {
                GD.PushError($"fountain: the painting {path} is missing");
            }

            held = painting is null ? null : new CanvasTexture { DiffuseTexture = painting, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
            _fountainPaintings[name] = held;
        }

        return held;
    }

    /// <summary>The fountain clock's reading this frame: advanced by the people's clock since it was last read, unless the water is held still.</summary>
    private double FountainSeconds()
    {
        if (!double.IsNaN(_fountainClockAt) && _waterMoves)
        {
            _fountainClock += Math.Max(0.0, _peopleClock - _fountainClockAt);
        }

        _fountainClockAt = _peopleClock;
        return _fountainClock;
    }

    /// <summary>Pure: the turn the picture is drawn at — the facing less whole quarter turns (half turns for a square that is not square).</summary>
    internal static float FountainTurn(float radians, bool square)
    {
        float step = square ? Mathf.Pi / 2f : Mathf.Pi;
        return radians - (step * Mathf.Round(radians / step));
    }

    /// <summary>
    /// Pure: where a point of the basin (tiles from the centre) samples the light on the water, drifted by <paramref name="drift"/>
    /// (0 … one repeat each way) — inside the painting's two repeats, so the drift wraps a whole repeat without a seam or an edge.
    /// </summary>
    internal static Vector2 FountainShimmerUv(Vector2 point, Vector2 drift) =>
        (point + new Vector2(0.84f, 0.84f) + drift) / (2f * FountainShimmerTiles);

    /// <summary>Pure: where along the spill painting the lip samples, <paramref name="seconds"/> in — (0, ½], the window ½ long.</summary>
    internal static float FountainSlide(double seconds) => 0.5f * (1f - (float)(seconds / FountainSpillSeconds % 1.0));

    /// <summary>Pure: a ring's growth (0 … 1) <paramref name="seconds"/> in, for ring <paramref name="k"/> of <paramref name="of"/> at a spill.</summary>
    internal static float FountainRingAt(double seconds, int k, int of, float phase) =>
        (float)(((seconds / FountainRingSeconds) + ((float)k / of) + phase) % 1.0);

    /// <summary>
    /// The fountain painted, on its square — true when drawn; false (draw the stand-in) with the watercolour off or a painting missing.
    /// </summary>
    private bool DrawPaintedFountain(Well well, Vector2 centre, Condition worn)
    {
        if (!PaintsBuildings)
        {
            return false;
        }

        foreach (string name in FountainPaintings)
        {
            if (FountainPainting(name) is null)
            {
                return false;
            }
        }

        float ppt = _pixelsPerTile;
        float turn = FountainTurn(well.Facing.Raw * Mathf.Tau / 65536f, well.ExtentWidth == well.ExtentHeight);
        var scale = new Vector2(ppt * well.ExtentWidth / 4f, ppt * well.ExtentHeight / 4f);
        bool dry = worn == Condition.Ruin;
        float fade = RaisedFadeIn(well, well.RaisedAtTick);
        Color dull = Weathered(FountainSetts, worn);
        var stone = new Color(dull.R / FountainSetts.R, dull.G / FountainSetts.G, dull.B / FountainSetts.B, fade);
        var clear = new Color(1f, 1f, 1f, fade);
        double t = FountainSeconds();
        var picture = new Rect2(-2f, -2f, 4f, 4f);

        // The shadows lie on the screen, to the lower right, whatever the turn (RoofLightTo): nudged in screen pixels, never turned.
        static Vector2 ShadowBy(float pixels) => new Vector2(0.05f, 0.07f) * pixels;

        void In(Vector2 nudge) => DrawSetTransform(centre + nudge, turn, scale);

        In(Vector2.Zero);
        DrawTextureRect(FountainPainting("square")!, picture, false, stone);
        if (!dry)
        {
            DrawTextureRect(FountainPainting("water")!, picture, false, clear);
            DrawTheFountainsLight(t, fade);
            DrawTheFountainsRings(t, fade);
        }

        // The raised stone's shadow, then the stone: the coping's shadow falls on the water inside its upper-left sides.
        CanvasTexture raised = FountainPainting("stone")!;
        for (int pass = 0; pass < 2; pass++)
        {
            In(ShadowBy(ppt * (0.8f + (0.4f * pass))));
            DrawTextureRect(raised, picture, false, FountainShadowWash with { A = FountainShadowWash.A * fade });
        }

        In(Vector2.Zero);
        DrawTextureRect(raised, picture, false, stone);
        if (!dry)
        {
            DrawTheFountainsSpills(t, fade);
        }

        CanvasTexture bowl = FountainPainting("bowl")!;
        In(ShadowBy(ppt * 0.7f));
        DrawTextureRect(bowl, picture, false, FountainShadowWash with { A = FountainShadowWash.A * 1.4f * fade });
        In(Vector2.Zero);
        DrawTextureRect(bowl, picture, false, stone);
        if (!dry)
        {
            DrawTextureRect(FountainPainting("bowlwater")!, picture, false, clear);
            DrawTheFountainsWelling(t, fade);
        }

        // The pen, then the midsummer garlands hung over it.
        DrawTheFountainsInk(ppt, dry, fade);
        if (!dry && _world is { } world && world.Clock.Season == Kith.Sim.World.Season.Summer && world.Config.IsMidsummerDay(world.Clock.DayOfSeason))
        {
            DrawTextureRect(FountainPainting("garland")!, picture, false, clear);
        }

        DrawSetTransformMatrix(Transform2D.Identity);
        return true;
    }

    /// <summary>The eight-sided outline at apothem <paramref name="apothem"/>, its flat sides to the square's, closed.</summary>
    private static Vector2[] FountainOctagon(float apothem, int closeAt = 9)
    {
        float vertex = apothem / Mathf.Cos(Mathf.Pi / 8f);
        var points = new Vector2[closeAt];
        for (int k = 0; k < closeAt; k++)
        {
            float a = (Mathf.Pi / 8f) + (k * Mathf.Pi / 4f);
            points[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * vertex;
        }

        return points;
    }

    /// <summary>The light on the water: two layers of the shimmer, drifting across each other slowly, clipped to the basin.</summary>
    private void DrawTheFountainsLight(double t, float fade)
    {
        CanvasTexture shimmer = FountainPainting("shimmer")!;
        Vector2[] basin = FountainOctagon(FountainCopingIn + 0.01f, 8);
        var colours = new Color[basin.Length];
        var uvs = new Vector2[basin.Length];
        foreach ((float seconds, Vector2 way, bool mirrored, float alpha) in new[]
        {
            (FountainShimmerSeconds, new Vector2(1f, 0.35f).Normalized(), false, 0.7f),
            (FountainShimmerOtherSeconds, new Vector2(-0.4f, 1f).Normalized(), true, 0.5f),
        })
        {
            // The drift wraps a whole repeat, so the painting's second repeat takes over without a seam.
            float u = (float)(t / seconds % 1.0);
            Vector2 drift = new Vector2(Mathf.PosMod(way.X * u, 1f), Mathf.PosMod(way.Y * u, 1f)) * FountainShimmerTiles;
            for (int k = 0; k < basin.Length; k++)
            {
                Vector2 p = mirrored ? new Vector2(-basin[k].Y, basin[k].X) : basin[k];
                uvs[k] = FountainShimmerUv(p, drift);
                colours[k] = new Color(1f, 1f, 1f, alpha * fade);
            }

            DrawPolygon(basin, colours, uvs, shimmer);
        }
    }

    /// <summary>The rings where the spills fall in: three a spill, each growing and fading over <see cref="FountainRingSeconds"/>.</summary>
    private void DrawTheFountainsRings(double t, float fade)
    {
        CanvasTexture ring = FountainPainting("ring")!;
        for (int lip = 0; lip < 4; lip++)
        {
            float a = (Mathf.Pi / 4f) + (lip * Mathf.Pi / 2f);
            Vector2 falls = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * FountainFalls;
            for (int k = 0; k < 3; k++)
            {
                float u = FountainRingAt(t, k, 3, lip * 0.29f);
                float r = 0.06f + (0.3f * u);
                float show = Mathf.Pow(1f - u, 1.6f) * Mathf.Clamp(u * 6f, 0f, 1f);
                DrawTextureRect(ring, new Rect2(falls - new Vector2(r, r), new Vector2(r, r) * 2f), false, new Color(1f, 1f, 1f, 0.9f * show * fade));
            }
        }
    }

    /// <summary>The four sheets of water falling from the bowl's lips: the streaks slide outward along them, white water where they fall in.</summary>
    private void DrawTheFountainsSpills(double t, float fade)
    {
        CanvasTexture spill = FountainPainting("spill")!;
        CanvasTexture foam = FountainPainting("foam")!;
        const int Steps = 6;
        float slide = FountainSlide(t);
        var quad = new Vector2[4];
        var uvs = new Vector2[4];
        var colours = new Color[4];
        for (int lip = 0; lip < 4; lip++)
        {
            float a = (Mathf.Pi / 4f) + (lip * Mathf.Pi / 2f);
            var along = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var across = new Vector2(-along.Y, along.X);
            for (int s = 0; s < Steps; s++)
            {
                float s0 = (float)s / Steps, s1 = (float)(s + 1) / Steps;
                float r0 = Mathf.Lerp(FountainLip, FountainFalls, s0), r1 = Mathf.Lerp(FountainLip, FountainFalls, s1);
                float w0 = Mathf.Lerp(0.05f, 0.075f, s0), w1 = Mathf.Lerp(0.05f, 0.075f, s1);
                float a0 = SpillShows(s0) * fade, a1 = SpillShows(s1) * fade;
                quad[0] = (along * r0) - (across * w0);
                quad[1] = (along * r1) - (across * w1);
                quad[2] = (along * r1) + (across * w1);
                quad[3] = (along * r0) + (across * w0);
                uvs[0] = new Vector2(0f, slide + (0.5f * s0));
                uvs[1] = new Vector2(0f, slide + (0.5f * s1));
                uvs[2] = new Vector2(1f, slide + (0.5f * s1));
                uvs[3] = new Vector2(1f, slide + (0.5f * s0));
                colours[0] = colours[3] = new Color(1f, 1f, 1f, a0);
                colours[1] = colours[2] = new Color(1f, 1f, 1f, a1);
                DrawPolygon(quad, colours, uvs, spill);
            }

            // The white water where it falls in, breathing slowly.
            float breathe = 1f + (0.07f * Mathf.Sin((float)(t * 1.9) + (lip * 1.7f)));
            float size = 0.1f * breathe;
            Vector2 falls = along * FountainFalls;
            DrawTextureRect(foam, new Rect2(falls - new Vector2(size, size), new Vector2(size, size) * 2f), false, new Color(1f, 1f, 1f, 0.85f * fade));
        }

        static float SpillShows(float s) => Mathf.Clamp(s * 5f, 0f, 1f) * (1f - (0.45f * Mathf.Pow(s, 3f)));
    }

    /// <summary>The water welling up round the knop into the upper bowl: two small rings, slow.</summary>
    private void DrawTheFountainsWelling(double t, float fade)
    {
        CanvasTexture ring = FountainPainting("ring")!;
        for (int k = 0; k < 2; k++)
        {
            float u = FountainRingAt(t * 0.8, k, 2, 0.1f);
            float r = Mathf.Lerp(FountainKnop * 1.25f, FountainBowlWater * 0.95f, u);
            float show = Mathf.Pow(1f - u, 1.3f) * Mathf.Clamp(u * 5f, 0f, 1f);
            DrawTextureRect(ring, new Rect2(-r, -r, r * 2f, r * 2f), false, new Color(1f, 1f, 1f, 0.8f * show * fade));
        }
    }

    /// <summary>The pen over the painting, as every painted building has: the square, the coping, the planters and yews, the bowl.</summary>
    private void DrawTheFountainsInk(float ppt, bool fallenIn, float fade)
    {
        float line = Mathf.Max(1f, ppt * 0.035f) / ppt;
        Color ink = Ink with { A = Ink.A * fade };
        Color soft = Ink with { A = 0.45f * fade };
        float k = FountainKerbOut;
        DrawPolyline(new[] { new Vector2(-k, -k), new Vector2(k, -k), new Vector2(k, k), new Vector2(-k, k), new Vector2(-k, -k) }, ink, line);
        DrawPolyline(FountainOctagon(FountainCopingOut), ink, line);
        DrawPolyline(FountainOctagon(FountainCopingIn), soft with { A = (fallenIn ? 0.7f : 0.55f) * fade }, line * 0.7f);
        foreach ((float x, float y) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
        {
            Vector2 at = new Vector2(x, y) * FountainPlanterAt;
            float h = FountainPlanterHalf;
            DrawPolyline(new[] { at + new Vector2(-h, -h), at + new Vector2(h, -h), at + new Vector2(h, h), at + new Vector2(-h, h), at + new Vector2(-h, -h) }, ink, line * 0.8f);
            DrawArc(at, FountainYewRadius, 0f, Mathf.Tau, 20, Ink with { A = 0.7f * fade }, line * 0.7f);
        }

        DrawArc(Vector2.Zero, FountainBowlRadius, 0f, Mathf.Tau, 28, Ink with { A = 0.8f * fade }, line * 0.7f);
        DrawArc(Vector2.Zero, FountainKnop, 0f, Mathf.Tau, 12, Ink with { A = 0.8f * fade }, line * 0.6f);
    }
}
