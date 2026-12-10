using Godot;

namespace Kith.Game;

/// <summary>The probe's <c>fountain pictures:</c> line (A436, <c>gifts.md §8</c>).</summary>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ The fountain painted, checked headless. Every expectation is named here, never read back from the code's own list (art
    /// traps 17, 25): (a) the ten paintings load from their own paths at their painted sizes, mipmapped, drawn
    /// <c>LinearWithMipmaps</c>; (b) the picture is turned by the facing less whole quarter turns — never past 45° — and a square
    /// that is not square by half turns; (c) the light on the water samples inside its painting wherever it has drifted, and the
    /// spill's window stays inside its own; (d) a ring grows from nothing to whole and starts again in its period.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): the look, the motion and the garlands are the renders'.</remarks>
    internal string TheFountainPicturesHold()
    {
        try
        {
            var faults = new List<string>();

            // (a) The paintings, as paint_fountain.py makes them: 128 px a tile, the square 4 × 4.
            foreach ((string name, int w, int h) in new[]
            {
                ("square", 512, 512), ("water", 512, 512), ("shimmer", 512, 512), ("ring", 128, 128), ("stone", 512, 512),
                ("spill", 64, 512), ("foam", 64, 64), ("bowl", 512, 512), ("bowlwater", 512, 512), ("garland", 512, 512),
            })
            {
                CanvasTexture? held = FountainPainting(name);
                string path = FountainPaintingsAt + "fountain_" + name + ".png";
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

            // (b) The turn: a quarter turn round is the same square.
            foreach ((float degrees, bool square, float want) in new[]
            {
                (0f, true, 0f), (20f, true, 20f), (100f, true, 10f), (-60f, true, 30f), (180f, true, 0f), (300f, true, 30f),
                (100f, false, -80f), (200f, false, 20f),
            })
            {
                float got = Mathf.RadToDeg(FountainTurn(Mathf.DegToRad(degrees), square));
                if (Mathf.Abs(got - want) > 0.01f || Mathf.Abs(got) > (square ? 45.01f : 90.01f))
                {
                    faults.Add($"facing {degrees}° ({(square ? "square" : "not square")}) is drawn at {got:F1}° (want {want}°)");
                }
            }

            // (c) The UVs: the basin's corners at every drift stay in the shimmer; the spill's window in the spill, all its period.
            float vertex = (FountainCopingIn + 0.01f) / Mathf.Cos(Mathf.Pi / 8f);
            for (int i = 0; i <= 20; i++)
            {
                for (int j = 0; j <= 20; j++)
                {
                    Vector2 drift = new Vector2(i, j) / 20f * FountainShimmerTiles * 0.9999f;
                    foreach (Vector2 corner in new[] { new Vector2(-vertex, -vertex), new Vector2(vertex, vertex) })
                    {
                        Vector2 uv = FountainShimmerUv(corner, drift);
                        if (uv.X < 0f || uv.Y < 0f || uv.X > 1f || uv.Y > 1f)
                        {
                            faults.Add($"the light samples {uv} at drift {drift} (want inside 0 … 1)");
                            i = j = 99;
                            break;
                        }
                    }
                }
            }

            for (int k = 0; k < 100; k++)
            {
                float slide = FountainSlide(k * FountainSpillSeconds / 100.0);
                if (slide <= 0f || slide + 0.5f > 1f)
                {
                    faults.Add($"the spill's window starts at {slide} (want (0, ½])");
                    break;
                }
            }

            // (d) A ring: from nothing, whole a period later, and round again.
            float at0 = FountainRingAt(0.0, 0, 3, 0f), atHalf = FountainRingAt(FountainRingSeconds / 2.0, 0, 3, 0f), again = FountainRingAt(FountainRingSeconds, 0, 3, 0f);
            if (at0 != 0f || Mathf.Abs(atHalf - 0.5f) > 0.001f || Mathf.Abs(again) > 0.001f)
            {
                faults.Add($"a ring grows {at0} → {atHalf} → {again} over its period (want 0 → 0.5 → 0)");
            }

            return faults.Count == 0
                ? "[widths] fountain pictures: ✅ 10 paintings at their sizes, mipmapped; turned less whole quarter turns, never past 45°; the light and the spills sample inside their paintings; the rings grow and start again"
                : $"[widths] fountain pictures: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] fountain pictures: ⛔ the check threw: {e.Message}";
        }
    }
}
