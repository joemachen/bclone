using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>pasture rail:</c> line (A555, <c>specs/pasture-rail.md</c>).</summary>
public partial class VillageMap
{
    /// <summary>
    /// Every expectation from the spec, never read back from the code: the post and rail painted, 1152 × 96, repeating, with mipmaps; a
    /// pasture's diagonal side of whole-tile steps run straight through them (its wobble off a straight line measured before and after);
    /// a round and a square pasture's fence kept within half a tile of D610's line; the gate still one tile open; the caps to the
    /// pasture's side; each whole loop a whole number of repeats round. ⚠️ Nothing is drawn headless (D340): the look is the renders'.
    /// </summary>
    internal string ThePastureRailsHold()
    {
        var faults = new List<string>();
        if (ThePastureRailPainting() is not { DiffuseTexture: Texture2D strip } painting || strip.GetWidth() != 1152 || strip.GetHeight() != 96
            || painting.TextureRepeat != TextureRepeatEnum.Enabled || strip.GetImage() is not Image { } image || !image.HasMipmaps())
        {
            faults.Add("the post and rail's painting is missing, not 1152 × 96, does not repeat, or has no mipmaps");
        }

        // A band six tiles wide running down the diagonal: its long sides are staircases of whole-tile steps.
        var band = new List<GridPos>();
        for (int x = 0; x <= 24; x++)
        {
            for (int y = x; y <= x + 5; y++)
            {
                band.Add(new GridPos(x, y));
            }
        }

        float before = DiagonalWobble(ToTileSpace(PastureFenceLines(band, null)[0]));
        float after = DiagonalWobble(PastureRailLines(band, null)[0].Line);
        if (after > 0.02f || before < 0.05f)
        {
            faults.Add($"a diagonal side is not run straight through its steps (wobble {before:F2} → {after:F2} tiles)");
        }

        // A round and a square pasture: never more than half a tile off D610's line.
        var disc = new List<GridPos>();
        var square = new List<GridPos>();
        for (int x = -6; x <= 6; x++)
        {
            for (int y = -6; y <= 6; y++)
            {
                if ((x * x) + (y * y) <= 30)
                {
                    disc.Add(new GridPos(x, y));
                }

                if (Mathf.Abs(x) <= 3 && Mathf.Abs(y) <= 3)
                {
                    square.Add(new GridPos(x, y));
                }
            }
        }

        float worst = 0f;
        foreach (List<GridPos> pasture in new[] { disc, square })
        {
            Vector2[] drawn = ToTileSpace(PastureFenceLines(pasture, null)[0]);
            foreach (Vector2 p in PastureRailLines(pasture, null)[0].Line)
            {
                worst = Mathf.Max(worst, DistanceToLine(p, drawn));
            }
        }

        if (worst > 0.5f)
        {
            faults.Add($"the smoothed fence strays {worst:F2} tiles from D610's line");
        }

        // The square's gate on its south side: two runs, open, none within the gate's half-width, each ending at it.
        var gate = (new GridPos(0, 3), new GridPos(0, 4));
        List<(Vector2[] Line, bool Closed, float Side)> gated = PastureRailLines(square, gate);
        Vector2 middle = new(0f, 3.5f);
        bool shut = gated.Count == 0 || gated.Any(g => g.Closed) || gated.Any(g => g.Line.Any(p => p.DistanceTo(middle) < 0.45f))
            || gated.Any(g => Mathf.Min(g.Line[0].DistanceTo(middle), g.Line[^1].DistanceTo(middle)) > 0.6f);
        if (shut)
        {
            faults.Add("the gate is not one tile open in the painted fence");
        }

        // The caps to the pasture's side, and a whole loop a whole number of repeats round.
        List<(Vector2[] Points, Vector2[] Uvs, int[] Indices)> rails = PastureRails(square, null);
        if (rails.Count != 1 || rails[0].Points[0].Length() >= rails[0].Points[1].Length()
            || Mathf.Abs(rails[0].Uvs[^1].X - Mathf.Round(rails[0].Uvs[^1].X)) > 1e-4f)
        {
            faults.Add("the caps are not to the pasture's side, or a loop does not close on a whole number of posts");
        }

        return faults.Count == 0
            ? $"[widths] pasture rail: ✅ the barn's post and rail painted, a diagonal side run straight through its steps (wobble {before:F2} → {after:F2} tiles), within {worst:F2} of a tile of D610's line, the gate open, the caps inside"
            : "[widths] pasture rail: ⛔ " + string.Join("; ", faults);

        static Vector2[] ToTileSpace(Vector2[] stored) => stored.Select(p => InTileSpace(p, SubTile.PerTile)).ToArray();
    }

    /// <summary>
    /// How far a loop's points on the band's lower long side stray from one straight diagonal, in tiles: the side's middle third, the
    /// spread of x − y across it, halved, along the diagonal's normal.
    /// </summary>
    private static float DiagonalWobble(Vector2[] loop)
    {
        float lo = float.MaxValue, hi = float.MinValue;
        foreach (Vector2 p in loop)
        {
            float along = p.X + p.Y, across = p.X - p.Y;
            if (along > 16f && along < 32f && across > 0f)
            {
                lo = Mathf.Min(lo, across);
                hi = Mathf.Max(hi, across);
            }
        }

        return hi < lo ? float.MaxValue : (hi - lo) / 2f / Mathf.Sqrt2;
    }

    private static float DistanceToLine(Vector2 p, Vector2[] line)
    {
        float best = float.MaxValue;
        for (int i = 0; i + 1 < line.Length; i++)
        {
            Vector2 a = line[i], b = line[i + 1];
            Vector2 ab = b - a;
            float t = ab.LengthSquared() < 1e-9f ? 0f : Mathf.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0f, 1f);
            best = Mathf.Min(best, p.DistanceTo(a + (ab * t)));
        }

        return best;
    }
}
