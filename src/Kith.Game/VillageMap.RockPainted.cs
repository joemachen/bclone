using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The Shining Rock painted (A439, <c>gifts.md §8</c>; Joe's R1, <i>"Yes, as recommended"</i>): a tall pale stone veined with gold,
/// standing in a trodden ring of set stones, its long shadow to the lower right, the finder's name cut across its top. A soft light
/// breathes round it and, one at a time, a glint blooms on the stone and fades — the stone that <i>"shines like nothing in the
/// valley"</i>, cool white and gold, so it never reads as an iron seam (rust) or a stone seam (warm grey). Only with the watercolour on,
/// as the roofs are; off, or a painting missing, the stand-in (a grey stone with a fleck of ore).
/// </summary>
/// <remarks>
/// ⭐ <b>Meditative pace</b> (Non-Negotiable 2): the light and the glints run on the people's clock, so they stand still while the
/// village is paused, and they are slow — one glint every <see cref="RockGlintSeconds"/> ÷ 3 seconds, blooming over a fifth of that.
/// Never turned: the painting's light and its baked shadow stay upper left and lower right. A monument never wears (W12), so there is
/// no worn state; it fades in when raised, as every building does.
/// </remarks>
public partial class VillageMap
{
    /// <summary>Where the Rock's paintings live (A439).</summary>
    internal const string RockPaintingsAt = "res://textures/buildings/rock/";

    /// <summary>The stone's painting is 2 × 2 tiles at 128 px a tile; it is drawn this much larger, so the stone fills its tile.</summary>
    internal const float RockScale = 1.25f;

    /// <summary>One round of the three glints, in seconds; each blooms for <see cref="RockGlintBloom"/> of its third.</summary>
    internal const float RockGlintSeconds = 7.5f, RockGlintBloom = 0.22f;

    /// <summary>Where the glints catch, in tiles from the tile's centre before <see cref="RockScale"/> — on the stone's top face.</summary>
    internal static readonly Vector2[] RockGlints = { new(-0.14f, -0.16f), new(0.16f, -0.06f), new(-0.04f, 0.12f) };

    private readonly Dictionary<string, CanvasTexture?> _rockPaintings = new();

    /// <summary>A Rock painting by its name, loaded once; null (and an error logged once) when it is missing.</summary>
    internal CanvasTexture? RockPainting(string name)
    {
        if (!_rockPaintings.TryGetValue(name, out CanvasTexture? held))
        {
            string path = RockPaintingsAt + "rock_" + name + ".png";
            Texture2D? painting = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            if (painting is null)
            {
                GD.PushError($"shining rock: the painting {path} is missing");
            }

            held = painting is null ? null : new CanvasTexture { DiffuseTexture = painting, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
            _rockPaintings[name] = held;
        }

        return held;
    }

    /// <summary>
    /// Pure: how far glint <paramref name="k"/> has bloomed <paramref name="seconds"/> in — 0 most of the time, rising to 1 and back over
    /// <see cref="RockGlintBloom"/> of its third of the round, so only one glint is ever lit.
    /// </summary>
    internal static float RockGlintAt(double seconds, int k)
    {
        float phase = (float)(((seconds / RockGlintSeconds) + (k / 3.0)) % 1.0);
        return phase < RockGlintBloom ? Mathf.Sin(phase / RockGlintBloom * Mathf.Pi) : 0f;
    }

    /// <summary>The Rock painted on its tile — true when drawn; false (draw the stand-in) with the watercolour off or a painting missing.</summary>
    private bool DrawPaintedRock(Monument monument, Vector2 centre)
    {
        if (!PaintsBuildings || RockPainting("stone") is not { } stone || RockPainting("glint") is not { } glint || RockPainting("glow") is not { } glow)
        {
            return false;
        }

        float u = _pixelsPerTile * RockScale;
        float fade = RaisedFadeIn(monument, monument.RaisedAtTick);
        double t = _peopleClock;
        float breathe = 0.75f + (0.25f * Mathf.Sin((float)(t * 0.8)));
        float g = u * 1.5f;
        DrawTextureRect(glow, new Rect2(centre - (new Vector2(g, g) * 0.5f) - (new Vector2(0.02f, 0.04f) * u), new Vector2(g, g)), false, new Color(1f, 1f, 1f, 0.55f * breathe * fade));
        DrawTextureRect(stone, new Rect2(centre - new Vector2(u, u), new Vector2(2f * u, 2f * u)), false, new Color(1f, 1f, 1f, fade));
        for (int k = 0; k < RockGlints.Length; k++)
        {
            float bloom = RockGlintAt(t, k);
            if (bloom <= 0.01f)
            {
                continue;
            }

            float s = _pixelsPerTile * (0.18f + (0.22f * bloom));
            DrawTextureRect(glint, new Rect2(centre + (RockGlints[k] * u) - (new Vector2(s, s) * 0.5f), new Vector2(s, s)), false, new Color(1f, 1f, 1f, bloom * fade));
        }

        return true;
    }
}
