using Godot;

namespace Kith.Game;

/// <summary>The probe's <c>headland:</c> line (A554, <c>specs/painted-crops.md §11</c>).</summary>
public partial class VillageMap
{
    /// <summary>
    /// Every expectation from the spec, never read back from the code: the strip painted, 1024 × 96, repeating; along a square field wound
    /// either way, every inner point inside it by the headland's reach and every outer point outside it by its overlap, the corners mitred
    /// to the same reach; the furrows repeating a whole number of times round, so the strip closes with no seam; a field with a hole
    /// keeps its headland on the field's side of the hole's edge too; an edge of two points has none. ⚠️ Nothing is drawn headless (D340).
    /// </summary>
    internal string TheHeadlandsHold()
    {
        var faults = new List<string>();
        if (TheHeadlandPainting() is not { DiffuseTexture: Texture2D strip } painting || strip.GetWidth() != 1024 || strip.GetHeight() != 96
            || painting.TextureRepeat != TextureRepeatEnum.Enabled)
        {
            faults.Add("the headland's painting is missing, not 1024 × 96, or does not repeat");
        }

        Vector2[] square = { new(2, 2), new(8, 2), new(8, 8), new(2, 8) };
        foreach (bool reversed in new[] { false, true })
        {
            Vector2[] edge = reversed ? square.Reverse().ToArray() : square;
            if (HeadlandAlong(edge, FieldSideOf(new List<Vector2[]> { edge })) is not (Vector2[] points, Vector2[] uvs, int[] indices))
            {
                faults.Add("a square field has no headland");
                continue;
            }

            bool inner = true, outer = true;
            for (int i = 0; i < points.Length; i += 2)
            {
                inner &= Mathf.Abs(Mathf.Max(Mathf.Abs(points[i].X - 5f), Mathf.Abs(points[i].Y - 5f)) - (3f - HeadlandInside)) < 1e-3f;
                outer &= Mathf.Abs(Mathf.Max(Mathf.Abs(points[i + 1].X - 5f), Mathf.Abs(points[i + 1].Y - 5f)) - (3f + HeadlandOutside)) < 1e-3f;
            }

            if (!inner || !outer)
            {
                faults.Add($"wound {(reversed ? "the other way" : "one way")}, the headland is not inside the field by {HeadlandInside} and over it by {HeadlandOutside}");
            }

            float last = uvs[^1].X;
            if (uvs[0].X != 0f || Mathf.Abs(last - Mathf.Round(last)) > 1e-4f || last < 1f || indices.Length != square.Length * 6 || uvs[0].Y != 0f || uvs[1].Y != 1f)
            {
                faults.Add("the strip does not close on a whole number of repeats, or is not turned with its inner edge in");
            }
        }

        // A field round a hole, traced either way round: the hole's edge winds against the field's, and its headland lies outside the hole, in the field.
        Vector2[] hole = { new(4, 4), new(4, 6), new(6, 6), new(6, 4) };
        foreach ((Vector2[] outside, Vector2[] inside) in new[] { (square, hole), (square.Reverse().ToArray(), hole.Reverse().ToArray()) })
        {
            if (HeadlandAlong(inside, FieldSideOf(new List<Vector2[]> { outside, inside })) is not (Vector2[] round, _, _)
                || Mathf.Abs(Mathf.Max(Mathf.Abs(round[0].X - 5f), Mathf.Abs(round[0].Y - 5f)) - (1f + HeadlandInside)) > 1e-3f)
            {
                faults.Add("the headland round a hole in a field is in the hole, not the field");
                break;
            }
        }

        if (HeadlandAlong(new[] { new Vector2(0, 0), new Vector2(3, 0) }, 1f) is not null)
        {
            faults.Add("an edge of two points has a headland");
        }

        return faults.Count == 0
            ? $"[widths] headland: ✅ the turned earth painted along every field's edge, {HeadlandInside} of a tile in and {HeadlandOutside} over, wound either way and round a hole, the furrows closing with no seam"
            : "[widths] headland: ⛔ " + string.Join("; ", faults);
    }
}
