using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE FIELD'S HEADLAND (A554, <c>specs/painted-crops.md §11</c>; Joe's Stonebridge notes, 2026-12-20: <i>"can we look at the edges of farm land
/// and add in some kind of cleaner, prettier edge?"</i>, and of four mocked edges the ploughed headland, at his <i>"All but the cemetery"</i>). Where a
/// plough turns at a field's end it leaves a band of turned earth along the edge: painted once in Photoshop as a strip that repeats
/// along its length (<see cref="HeadlandAt"/>, the furrows across it, ragged where the plough turned), laid along every field's edge on the
/// fields' own layer — inside the edge by <see cref="HeadlandInside"/>, a little over it by <see cref="HeadlandOutside"/> so the crop's
/// cut edge is softened. Under the edge's pooled wash (A61) and the winter's snow, which lies on it as on the crop; a track cuts through
/// it as through the crop (the fields' shader, A126).
/// <para>
/// The strip is built in tile space with the field's edge, when the ground changes (<see cref="KeepTheHeadlands"/>), never a frame; a frame only
/// turns it to the screen. The furrows repeat a whole number of times round each edge, so the strip has no seam where it closes.
/// ⛔ View only: the crop, and what the field yields, are the sim's.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>The headland's strip: 1024 × 96, the length along its width across, the inner edge at the top.</summary>
    internal const string HeadlandAt = "res://textures/ground/headland.png";

    /// <summary>How far the headland reaches inside the field's edge, and over it, in tiles.</summary>
    internal const float HeadlandInside = 0.33f, HeadlandOutside = 0.09f;

    /// <summary>How long one repeat of the strip is along the edge, in tiles, before it is fitted a whole number of times round.</summary>
    internal const float HeadlandRepeatTiles = 4.48f;

    /// <summary>Each field edge's headland in tile space: the strip's points, its own UVs, the snow's world-anchored ones, the triangles.</summary>
    private readonly List<(Vector2[] Points, Vector2[] Uvs, Vector2[] SnowUvs, int[] Indices)> _fieldHeadlands = new();

    private CanvasTexture? _headlandPainting;
    private bool _headlandLooked;

    /// <summary>
    /// The headlands along one field's edges, kept beside them (<see cref="KeepTheGroundsFields"/>). The field is on the same side of every
    /// one of its edges as it is of its outermost — outer edges and holes wind opposite ways (<see cref="ZoneOutline"/>).
    /// </summary>
    private void KeepTheHeadlands(List<Vector2[]> edges)
    {
        float field = FieldSideOf(edges);
        foreach (Vector2[] edge in edges)
        {
            if (HeadlandAlong(edge, field) is (Vector2[] points, Vector2[] uvs, int[] indices))
            {
                var snow = new Vector2[points.Length];
                for (int p = 0; p < points.Length; p++)
                {
                    snow[p] = CropUvOf(points[p]);
                }

                _fieldHeadlands.Add((points, uvs, snow, indices));
            }
        }
    }

    /// <summary>Pure: twice a loop's signed area (the shoelace sum).</summary>
    internal static float TwiceSignedArea(Vector2[] loop)
    {
        float sum = 0f;
        for (int i = 0; i < loop.Length; i++)
        {
            Vector2 a = loop[i], b = loop[(i + 1) % loop.Length];
            sum += (a.X * b.Y) - (b.X * a.Y);
        }

        return sum;
    }

    /// <summary>Pure: which side of its edges a field lies — +1 to the left of the way each runs, −1 to the right — read off its outermost edge.</summary>
    internal static float FieldSideOf(List<Vector2[]> edges)
    {
        float widest = 0f;
        foreach (Vector2[] edge in edges)
        {
            float area = TwiceSignedArea(edge);
            if (Mathf.Abs(area) > Mathf.Abs(widest))
            {
                widest = area;
            }
        }

        return widest >= 0f ? 1f : -1f;
    }

    /// <summary>
    /// Pure: the headland strip along one closed edge (tile space, the first point not repeated), the field on <paramref name="field"/>'s side
    /// (<see cref="FieldSideOf"/>): two points a vertex, the inner (v 0) and the outer (v 1), the corners mitred; the length fitted to a whole
    /// number of repeats. Null for an edge too short to hold one.
    /// </summary>
    internal static (Vector2[] Points, Vector2[] Uvs, int[] Indices)? HeadlandAlong(Vector2[] edge, float field) =>
        StripAlong(edge, closed: true, field, HeadlandInside, HeadlandOutside, HeadlandRepeatTiles);

    /// <summary>
    /// Pure: a painted strip along a line in tile space — closed (the first point not repeated; a repeated last point is dropped) or open —
    /// <paramref name="inside"/> tiles to the <paramref name="side"/> (+1 left of the way it runs, −1 right; v 0) and <paramref name="outside"/>
    /// to the other (v 1), the corners mitred and an open line's ends square; u along it, fitted to a whole number of repeats of
    /// <paramref name="repeatTiles"/>. Shared by the headland (A554) and the barn's post and rail (A555). Null for a line too short to hold one.
    /// </summary>
    internal static (Vector2[] Points, Vector2[] Uvs, int[] Indices)? StripAlong(Vector2[] line, bool closed, float side, float inside, float outside, float repeatTiles)
    {
        var at = new List<Vector2>(line.Length);
        foreach (Vector2 p in line)
        {
            if (at.Count == 0 || at[^1].DistanceSquaredTo(p) > 1e-8f)
            {
                at.Add(p);
            }
        }

        if (closed && at.Count > 1 && at[0].DistanceSquaredTo(at[^1]) <= 1e-8f)
        {
            at.RemoveAt(at.Count - 1);
        }

        int n = at.Count;
        if (n < (closed ? 3 : 2))
        {
            return null;
        }

        // The way to the strip's inner side off each run, and the length along.
        int runs = closed ? n : n - 1;
        var inward = new Vector2[runs];
        float length = 0f;
        for (int i = 0; i < runs; i++)
        {
            Vector2 run = at[(i + 1) % n] - at[i];
            length += run.Length();
            Vector2 d = run.Normalized();
            inward[i] = new Vector2(-d.Y, d.X) * side;
        }

        float repeats = Mathf.Max(1f, Mathf.Round(length / repeatTiles));
        int vertices = closed ? n + 1 : n;
        var points = new Vector2[vertices * 2];
        var uvs = new Vector2[vertices * 2];
        float along = 0f;
        for (int i = 0; i < vertices; i++)
        {
            int k = i % n;
            Vector2 before = closed ? inward[(k + runs - 1) % runs] : inward[Mathf.Max(0, i - 1)];
            Vector2 after = closed ? inward[k] : inward[Mathf.Min(runs - 1, i)];
            Vector2 mitre = (before + after).Normalized();
            if (mitre == Vector2.Zero)
            {
                mitre = after;
            }

            float stretch = 1f / Mathf.Max(0.5f, mitre.Dot(after));
            Vector2 p = at[k];
            points[i * 2] = p + (mitre * inside * stretch);
            points[(i * 2) + 1] = p - (mitre * outside * stretch);
            float u = along / length * repeats;
            uvs[i * 2] = new Vector2(u, 0f);
            uvs[(i * 2) + 1] = new Vector2(u, 1f);
            if (i < runs)
            {
                along += at[(k + 1) % n].DistanceTo(at[k]);
            }
        }

        var indices = new int[runs * 6];
        for (int i = 0; i < runs; i++)
        {
            int a = i * 2;
            indices[(i * 6) + 0] = a;
            indices[(i * 6) + 1] = a + 1;
            indices[(i * 6) + 2] = a + 2;
            indices[(i * 6) + 3] = a + 1;
            indices[(i * 6) + 4] = a + 3;
            indices[(i * 6) + 5] = a + 2;
        }

        return (points, uvs, indices);
    }

    /// <summary>The headlands, to the screen, on the fields' layer — before the edges' wash and the snow.</summary>
    private void LayTheHeadlands(Rid canvas)
    {
        if (TheHeadlandPainting() is not CanvasTexture painting)
        {
            return;
        }

        foreach ((Vector2[] points, Vector2[] uvs, Vector2[] _, int[] indices) in _fieldHeadlands)
        {
            RenderingServer.CanvasItemAddTriangleArray(canvas, indices, OnScreen(points), new[] { Colors.White }, uvs, texture: painting.GetRid());
        }
    }

    /// <summary>The winter's snow on the headlands, at the share it lies on the crop.</summary>
    private void LayTheHeadlandsSnow(Rid canvas, CanvasTexture snow, float lying)
    {
        foreach ((Vector2[] points, Vector2[] _, Vector2[] snowUvs, int[] indices) in _fieldHeadlands)
        {
            LayTheCrop(canvas, OnScreen(points), snowUvs, indices, snow, lying);
        }
    }

    private Vector2[] OnScreen(Vector2[] tiles)
    {
        var onScreen = new Vector2[tiles.Length];
        for (int p = 0; p < tiles.Length; p++)
        {
            onScreen[p] = ToScreen(tiles[p]);
        }

        return onScreen;
    }

    /// <summary>The strip's painting, repeating along its length; null (and said once) if it is missing — the fields are drawn without.</summary>
    internal CanvasTexture? TheHeadlandPainting()
    {
        if (!_headlandLooked)
        {
            _headlandLooked = true;
            _headlandPainting = AStripPainting(HeadlandAt, "fields: the headland");
        }

        return _headlandPainting;
    }

    /// <summary>A strip painting that repeats along its length, mipmapped; null, said once by the caller's flag, if it is missing.</summary>
    private static CanvasTexture? AStripPainting(string at, string what)
    {
        if (!ResourceLoader.Exists(at) || GD.Load<Texture2D>(at) is not Texture2D strip)
        {
            GD.PushError($"{what} {at} is missing; drawn without it");
            return null;
        }

        return new CanvasTexture
        {
            DiffuseTexture = strip,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            TextureRepeat = TextureRepeatEnum.Enabled,
        };
    }
}
