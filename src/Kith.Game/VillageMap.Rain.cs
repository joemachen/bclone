using Godot;
using Kith.Sim.Core;

namespace Kith.Game;

/// <summary>
/// ⭐ The rain (A520, <c>specs/skies.md §4</c>; Joe, 2026-12-17: <i>"rain effect"</i>, and before it, of the snowfalls, <i>"Snow first,
/// rain later"</i>: rain its own piece on the same kind of layer). ⚠️ <b>The sim has no weather and no "raining now" fact</b>: the
/// one weather fact it keeps is the dry year (<see cref="SimWorld.DryYearNow"/>, <c>specs/drought.md</c>). So the rain is drawn as
/// the snowfalls are (A76): <b>a few showers a season, spring to autumn, on days drawn from the world's seed and the year</b> — a pure
/// function of the tick, the same on a replay — and <b>none at all in a dry year</b>, the one thing the sim does say about the
/// weather. Nothing reads it back: a shower waters no field, and a field in a dry year is parched under a dry sky.
/// </summary>
public partial class VillageMap
{
    /// <summary>One shower: where it starts and how long it lasts, in seasons into the year.</summary>
    internal readonly record struct Shower(double Start, double Length);

    /// <summary>The fewest and most showers in spring, summer and autumn; winter's weather is the snow's (A76).</summary>
    internal static readonly (int Least, int Most)[] ShowersBySeason = { (2, 3), (1, 2), (2, 3) };

    /// <summary>A shower's shortest and longest, in days (a season is 30).</summary>
    internal const double ShowerLeastDays = 1.5, ShowerMostDays = 3.0;

    /// <summary>A shower eases in and out over this share of its length.</summary>
    internal const double ShowerEase = 0.2;

    /// <summary>
    /// ⭐ Pure: the year's showers (§4.1) — in each of spring, summer and autumn its own count, one in each equal slot of the
    /// season, each its own length, all drawn from the world's seed and the year (salted apart from the snowfalls'); none in a dry
    /// year (<paramref name="dry"/>).
    /// </summary>
    internal static List<Shower> ShowersOf(long year, ulong seed, bool dry)
    {
        var showers = new List<Shower>();
        if (dry)
        {
            return showers;
        }

        for (int season = 0; season < ShowersBySeason.Length; season++)
        {
            (int least, int most) = ShowersBySeason[season];
            int salt = 2000 + (season * 100);
            int count = least + (int)(SnowHash(seed, year, salt) % (ulong)(most - least + 1));
            double slot = 1.0 / count;
            for (int i = 0; i < count; i++)
            {
                double length = Math.Min(slot * 0.9, Lerp(ShowerLeastDays, ShowerMostDays, SnowUnit(seed, year, salt + (i * 3) + 1)) / 30.0);
                double start = season + (i * slot) + ((slot - length) * SnowUnit(seed, year, salt + (i * 3) + 2));
                showers.Add(new Shower(start, length));
            }
        }

        return showers;
    }

    /// <summary>⭐ Pure: how hard it is raining at <paramref name="tick"/> (0–1), easing in and out of each shower; 0 in a dry year.</summary>
    internal static float RainAt(double tick, int ticksPerSeason, ulong seed, bool dry)
    {
        double seasons = tick / Math.Max(1, ticksPerSeason);
        long year = (long)Math.Floor(seasons / 4.0);
        double into = seasons - (year * 4.0);
        if (into >= ShowersBySeason.Length)
        {
            return 0f;
        }

        double falling = 0;
        foreach (Shower shower in ShowersOf(year, seed, dry))
        {
            double through = (into - shower.Start) / shower.Length;
            if (through > 0.0 && through < 1.0)
            {
                falling = Math.Max(falling, Smooth(Math.Clamp(through / ShowerEase, 0.0, 1.0)) * Smooth(Math.Clamp((1.0 - through) / ShowerEase, 0.0, 1.0)));
            }
        }

        return (float)falling;
    }

    /// <summary>The rain now: the tick's, and none while a season is shown (A189) — a preview of a season is not its weather.</summary>
    private float TheRainNow() => SeasonShown is null
        ? RainAt(_world!.Tick + _alpha, _world.Config.TicksPerSeason, _world.Seed, _world.DryYearNow)
        : 0f;

    // ---------------------------------------------------------------
    //  The layer (§4.2): a see-through layer over the map, as the flakes'
    // ---------------------------------------------------------------

    internal const string RainShaderPath = "res://shaders/rain.gdshader";

    /// <summary>The rain's clock wraps here; every drop's life goes a whole number of times into it, so the wrap is not seen.</summary>
    internal const double RainClockPeriod = 3600.0;

    /// <summary>A drop's life in seconds of the people's clock: its fall and the ring it leaves (the shader's <c>drop_life</c>) — eighths, exact in a
    /// float, so the two together go a whole number of times into <see cref="RainClockPeriod"/> (0.4 + 0.5 did not: the probe caught it).</summary>
    internal static readonly Vector2 DropLife = new(0.625f, 0.375f);

    private Control? _rainLayer;
    private ShaderMaterial? _rainMaterial;

    /// <summary>The rain's layer, for the probe (null until the watercolour is first switched on).</summary>
    internal Control? RainLayer => _rainLayer;

    /// <summary>The rain layer's uniforms: the frame's, and the drop's life set once.</summary>
    internal static readonly string[] RainUniforms = { "falling", "px_per_tile", "tile_origin_px", "clock_s", "drop_life", "night_tint" };

    /// <summary>A see-through layer over the map, built once with the watercolour's; shown only while it rains.</summary>
    private void BuildTheRainLayer()
    {
        if (_rainLayer is not null)
        {
            return;
        }

        _rainMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(RainShaderPath) };
        _rainMaterial.SetShaderParameter("drop_life", DropLife);
        _rainLayer = SkyLayer("Rain", _rainMaterial);
    }

    /// <summary>A full-rect layer over the map that draws its shader and takes no mouse.</summary>
    private Control SkyLayer(string name, ShaderMaterial material)
    {
        var layer = new Control
        {
            Name = name,
            MouseFilter = MouseFilterEnum.Ignore,
            Material = material,
            Visible = false,
        };
        layer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        layer.Draw += () => layer.DrawRect(new Rect2(Vector2.Zero, layer.Size), Colors.White);
        AddChild(layer);
        return layer;
    }

    /// <summary>The rain to its layer on the valley's turn of <c>_Draw</c>: uniforms only, and shown only while it falls.</summary>
    private void HandTheRainOver(float rain)
    {
        if (_rainLayer is null || _rainMaterial is null)
        {
            return;
        }

        bool falling = _watercolour && rain > 0f;
        _rainLayer.Visible = falling;
        if (!falling)
        {
            return;
        }

        Color tint = NightTint;
        _rainMaterial.SetShaderParameter("falling", rain);
        _rainMaterial.SetShaderParameter("px_per_tile", _pixelsPerTile);
        _rainMaterial.SetShaderParameter("tile_origin_px", TileToScreen().Origin);
        _rainMaterial.SetShaderParameter("clock_s", (float)(_peopleClock % RainClockPeriod));
        _rainMaterial.SetShaderParameter("night_tint", new Vector3(tint.R, tint.G, tint.B).Lerp(Vector3.One, FlakeLift));
    }
}
