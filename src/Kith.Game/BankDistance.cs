using System.Runtime.CompilerServices;
using Kith.Sim.Core;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ FIELDS AT THE RIVER'S EDGE (A370, <c>painted-crops.md §10</c>, Joe: <i>"it looks amateur-hour"</i>) — how far every point
/// of the valley lies from the drawn bank, in tiles: negative in the water, positive on land, the bank's small notches
/// rounded off by a blur. The fields' layer cuts the crop back from the water along a contour of it.
/// </summary>
/// <remarks>
/// <para>The bank is where the valley's mix (<see cref="ValleyTexture.WeightsBytes"/>, its alpha the water's share, eight
/// texels a tile) crosses a half — the line the bank's ink is drawn on. The distance is exact on both sides
/// (Felzenszwalb–Huttenlocher), then blurred by a Gaussian: at a straight bank a blur changes nothing, at a notch it fills in,
/// so the margin's contour follows the bank without its every wiggle.</para>
/// <para>⛔ <b>Built once a world, never per frame</b> (CLAUDE.md): no <c>SetTerrain</c> makes or unmakes water
/// (<c>river-drawn.md §2</c>), so the water's share of the mix never changes in play. Kept per world, so the title's still
/// map (which shares the live world) asks and is answered without building it again. Not hashed, not saved (D335).</para>
/// </remarks>
internal static class BankDistance
{
    /// <summary>The texture's values: a tile into the water to three out onto the land, 0 to 1. Further is clamped.</summary>
    internal static readonly Vector2 Range = new(-1f, 4f);

    private static readonly ConditionalWeakTable<SimWorld, ImageTexture> Built = new();

    /// <summary>
    /// The same distances as numbers, kept beside the texture (A559): the lines the map draws on the land — a field's outline and
    /// headland, a claim's palisade — are pulled back from the bank along them, when they are traced, never a frame.
    /// </summary>
    private static readonly ConditionalWeakTable<SimWorld, Field> Fields = new();

    /// <summary>A world's bank distance in numbers: the texels, how many across and down, and how many a tile.</summary>
    internal sealed record Field(float[] Distance, int Wide, int Tall, int PerTile);

    /// <summary>The world's bank distance in numbers, if the fields' layer has been handed it; null until then, and with the watercolour never on.</summary>
    internal static Field? HeldFor(SimWorld world) => Fields.TryGetValue(world, out Field? held) ? held : null;

    /// <summary>
    /// Pure: the distance, in tiles, at a point given in texels (the first texel's centre at 0, 0) — bilinear between the four nearest,
    /// clamped at the edge, so a line pulled along it moves smoothly.
    /// </summary>
    internal static float At(Field field, float tx, float ty)
    {
        tx = Math.Clamp(tx, 0f, field.Wide - 1.001f);
        ty = Math.Clamp(ty, 0f, field.Tall - 1.001f);
        int x = (int)tx, y = (int)ty;
        float fx = tx - x, fy = ty - y;
        float[] d = field.Distance;
        int at = (y * field.Wide) + x;
        float top = d[at] + ((d[at + 1] - d[at]) * fx);
        float bottom = d[at + field.Wide] + ((d[at + field.Wide + 1] - d[at + field.Wide]) * fx);
        return top + ((bottom - top) * fy);
    }

    /// <summary>How long the last build took, for the probe and the record.</summary>
    internal static double LastBuildMs { get; private set; }

    /// <summary>How many builds there have been — the probe's proof that a second ask builds nothing.</summary>
    internal static int Builds { get; private set; }

    /// <summary>The world's bank distance as a texture, built the first time it is asked for this world.</summary>
    internal static ImageTexture For(SimWorld world, byte[] mix, int wide, int tall, int perTile, float smoothingTiles)
    {
        if (Built.TryGetValue(world, out ImageTexture? held))
        {
            return held;
        }

        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        float[] distance = Of(mix, wide, tall, perTile, smoothingTiles);
        ImageTexture texture = ToTexture(distance, wide, tall);
        Built.AddOrUpdate(world, texture);
        Fields.AddOrUpdate(world, new Field(distance, wide, tall, perTile));
        LastBuildMs = System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        Builds++;
        return texture;
    }

    /// <summary>
    /// Pure: the signed distance in tiles from each texel's centre to the bank, blurred by σ = <paramref name="smoothingTiles"/>
    /// (0 leaves it exact). <paramref name="mix"/> is RGBA8, the water's share in its alpha.
    /// </summary>
    internal static float[] Of(byte[] mix, int wide, int tall, int perTile, float smoothingTiles)
    {
        int n = wide * tall;
        var water = new bool[n];
        for (int i = 0; i < n; i++)
        {
            water[i] = mix[(i * 4) + 3] >= 128;
        }

        float[] toWater = SquaredDistanceTo(water, wide, tall, wanted: true);
        float[] toLand = SquaredDistanceTo(water, wide, tall, wanted: false);
        var signed = new float[n];
        for (int i = 0; i < n; i++)
        {
            // From the texel's centre to the edge between it and its nearest unlike texel: half a texel less than centre to centre.
            signed[i] = (water[i] ? -(MathF.Sqrt(toLand[i]) - 0.5f) : MathF.Sqrt(toWater[i]) - 0.5f) / perTile;
        }

        return Blurred(signed, wide, tall, smoothingTiles * perTile);
    }

    /// <summary>One float a texel, in <see cref="Range"/> mapped to 0–1.</summary>
    internal static ImageTexture ToTexture(float[] distance, int wide, int tall)
    {
        var bytes = new byte[distance.Length * 4];
        for (int i = 0; i < distance.Length; i++)
        {
            float v = Mathf.Clamp((distance[i] - Range.X) / Range.Y, 0f, 1f);
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 4, 4), v);
        }

        return ImageTexture.CreateFromImage(Image.CreateFromData(wide, tall, false, Image.Format.Rf, bytes));
    }

    /// <summary>The squared distance, in texels, from each texel to the nearest whose water is <paramref name="wanted"/>.</summary>
    private static float[] SquaredDistanceTo(bool[] water, int wide, int tall, bool wanted)
    {
        const float far = 1e20f;
        var d = new float[water.Length];
        for (int i = 0; i < water.Length; i++)
        {
            d[i] = water[i] == wanted ? 0f : far;
        }

        int longest = Math.Max(wide, tall);
        var line = new float[longest];
        var done = new float[longest];
        var at = new int[longest];
        var bounds = new float[longest + 1];
        for (int x = 0; x < wide; x++)
        {
            for (int y = 0; y < tall; y++)
            {
                line[y] = d[(y * wide) + x];
            }

            Along(line, tall, done, at, bounds);
            for (int y = 0; y < tall; y++)
            {
                d[(y * wide) + x] = done[y];
            }
        }

        for (int y = 0; y < tall; y++)
        {
            Array.Copy(d, y * wide, line, 0, wide);
            Along(line, wide, done, at, bounds);
            Array.Copy(done, 0, d, y * wide, wide);
        }

        return d;
    }

    /// <summary>One line of the exact transform: the lower envelope of the parabolas rooted at each sample.</summary>
    private static void Along(float[] f, int n, float[] d, int[] v, float[] z)
    {
        int k = 0;
        v[0] = 0;
        z[0] = float.NegativeInfinity;
        z[1] = float.PositiveInfinity;
        for (int q = 1; q < n; q++)
        {
            float s = Meet(f, q, v[k]);
            while (s <= z[k])
            {
                k--;
                s = Meet(f, q, v[k]);
            }

            k++;
            v[k] = q;
            z[k] = s;
            z[k + 1] = float.PositiveInfinity;
        }

        k = 0;
        for (int q = 0; q < n; q++)
        {
            while (z[k + 1] < q)
            {
                k++;
            }

            float dq = q - v[k];
            d[q] = (dq * dq) + f[v[k]];
        }
    }

    private static float Meet(float[] f, int q, int p) => ((f[q] + (q * q)) - (f[p] + (p * p))) / ((2f * q) - (2f * p));

    /// <summary>A separable Gaussian of σ <paramref name="sigma"/> texels, the edges held; under half a texel it is left as it is.</summary>
    private static float[] Blurred(float[] source, int wide, int tall, float sigma)
    {
        if (sigma < 0.5f)
        {
            return source;
        }

        int r = (int)MathF.Ceiling(3f * sigma);
        var kernel = new float[(2 * r) + 1];
        float sum = 0f;
        for (int i = -r; i <= r; i++)
        {
            kernel[i + r] = MathF.Exp(-(i * i) / (2f * sigma * sigma));
            sum += kernel[i + r];
        }

        for (int i = 0; i < kernel.Length; i++)
        {
            kernel[i] /= sum;
        }

        var across = new float[source.Length];
        for (int y = 0; y < tall; y++)
        {
            int row = y * wide;
            for (int x = 0; x < wide; x++)
            {
                float a = 0f;
                for (int i = -r; i <= r; i++)
                {
                    a += kernel[i + r] * source[row + Math.Clamp(x + i, 0, wide - 1)];
                }

                across[row + x] = a;
            }
        }

        var down = new float[source.Length];
        for (int y = 0; y < tall; y++)
        {
            for (int x = 0; x < wide; x++)
            {
                float a = 0f;
                for (int i = -r; i <= r; i++)
                {
                    a += kernel[i + r] * across[(Math.Clamp(y + i, 0, tall - 1) * wide) + x];
                }

                down[(y * wide) + x] = a;
            }
        }

        return down;
    }
}
