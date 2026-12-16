using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>dry year art:</c> line (A373, <c>drought-art.md §4</c>; blight's tile with it since A380, <c>blight-art.md §4</c>).</summary>
public partial class VillageMap
{
    /// <summary>
    /// ⏳ Field crops whose own paintings the art lane has not drawn yet — read with their stand-in (the shared ground tinted) and
    /// named on the verdict as owed; one that has its painting now is a list gone stale (`Main.UiIconsProbe.ArtAwaited`'s rule).
    /// </summary>
    private static readonly string[] CropPaintingsAwaited =
    {
        // ✅ 7D's rye (D1242) came off here at A500: its four stages and its parched look painted (`garden-art.md §1`).
    };

    /// <summary>
    /// ⭐ The dry year's paintings and geometry, checked headless: the paintings load and are their own (blight's blackened tile with them, A380); on a made-up round
    /// field (radius 5) with a well's circle (radius 3.5) on its rim, the parched ground lies wholly inside the field and wholly
    /// outside the circle and its area is the field's less the lens the two share (named here from the geometry, not from the
    /// code); a circle that misses the field changes nothing, one that covers it leaves nothing; the season's share creeps in
    /// through spring, is whole in summer and gone after; on a world with no dry year and no blight nothing is kept; and a tile
    /// posed blackened moves the cache key (A380).
    /// </summary>
    internal string TheDryYearIsPainted()
    {
        var faults = new List<string>();
        if (_world is not SimWorld world)
        {
            return "[widths] dry year art: ⛔ no world to draw";
        }

        // (a) The paintings: each field crop's parched, and the shared withered — each its own file. ⛔ Not a tree's (7C): a dry year
        // never touches an orchard (`orchards-bees.md §5.2`), so there is no parched apple tree to paint.
        var owed = new List<string>();
        foreach (var row in world.Config.Crops.Where(c => !c.IsTree))
        {
            string? path = TheCropPainting((byte)row.Id, "parched")?.DiffuseTexture?.ResourcePath;
            bool own = path is not null && path.Contains($"/{row.Name}/parched", StringComparison.Ordinal);
            if (CropPaintingsAwaited.Contains(row.Name))
            {
                if (own)
                {
                    faults.Add($"{row.Name} has its parched painting now — take it off CropPaintingsAwaited");
                }
                else
                {
                    owed.Add(row.Name);
                }
            }
            else if (!own)
            {
                faults.Add($"{row.Name}'s parched painting is {path ?? "missing"}");
            }
        }

        string? withered = TheCropPainting(0, "withered")?.DiffuseTexture?.ResourcePath;
        if (withered is null || !withered.Contains("/_ground/withered", StringComparison.Ordinal))
        {
            faults.Add($"the withered painting is {withered ?? "missing"}");
        }

        // (a2) Blight's blackened tile (A380): its own painting, not the withered's.
        string? blighted = TheCropPainting(0, Blighted)?.DiffuseTexture?.ResourcePath;
        if (blighted is null || !blighted.Contains("/_ground/blighted", StringComparison.Ordinal) || blighted == withered)
        {
            faults.Add($"the blighted painting is {blighted ?? "missing"}");
        }

        // (b) A made-up round field, triangulated as the map triangulates a fill.
        const float fieldR = 5f;
        const float wellR = 3.5f;
        var rim = new Vector2[96];
        for (int i = 0; i < rim.Length; i++)
        {
            rim[i] = Vector2.Right.Rotated(Mathf.Tau * i / rim.Length) * fieldR;
        }

        var field = new List<Vector2>();
        foreach (int i in Geometry2D.TriangulatePolygon(rim))
        {
            field.Add(rim[i]);
        }

        Vector2[] sown = field.ToArray();
        var well = new Vector2(-fieldR, 0f);
        Vector2[] parched = ParchedOf(sown, new[] { well, new Vector2(40f, 40f) }, wellR);
        float area = AreaOf(parched);
        float whole = AreaOf(sown);

        // The lens two circles of radius R and r share at distance d (the textbook formula), and the field's polygon's own shortfall.
        double d = fieldR;
        double lens = (wellR * wellR * Math.Acos(((d * d) + (wellR * wellR) - (fieldR * fieldR)) / (2 * d * wellR)))
            + (fieldR * fieldR * Math.Acos(((d * d) + (fieldR * fieldR) - (wellR * wellR)) / (2 * d * fieldR)))
            - (0.5 * Math.Sqrt((-d + wellR + fieldR) * (d + wellR - fieldR) * (d - wellR + fieldR) * (d + wellR + fieldR)));
        double want = whole - lens;
        double off = Math.Abs(area - want) / want;
        if (off > 0.03)
        {
            faults.Add($"the parched ground is {area:F2} tiles², want the field's {whole:F2} less the lens {lens:F2} ({off:P1} off)");
        }

        int inside = 0;
        int nearWell = 0;
        for (int t = 0; t + 2 < parched.Length; t += 3)
        {
            Vector2 c = (parched[t] + parched[t + 1] + parched[t + 2]) / 3f;
            inside += c.Length() <= fieldR + 0.01f ? 0 : 1;
            nearWell += c.DistanceTo(well) >= wellR - 0.05f ? 0 : 1;
        }

        if (inside > 0 || nearWell > 0)
        {
            faults.Add($"{inside} parched triangles lie outside the field and {nearWell} inside the well's circle");
        }

        if (Math.Abs(AreaOf(ParchedOf(sown, new[] { new Vector2(40f, 40f) }, wellR)) - whole) > 1e-3f)
        {
            faults.Add("a well far off changed the parched ground");
        }

        if (AreaOf(ParchedOf(sown, new[] { Vector2.Zero }, fieldR + 1f)) > 1e-3f)
        {
            faults.Add("a well whose reach covers the field left parched ground");
        }

        // (b2) As fine as a real field's fill (quarter-tile squares, two triangles each, ~2,500 in a disc of radius 5), timed: the
        // circle is cut where it crosses the rim only. Clipping every triangle cost ~75 ms a rebuild on his 86-tile field.
        var fine = new List<Vector2>();
        for (float y = -fieldR; y < fieldR; y += 0.25f)
        {
            for (float x = -fieldR; x < fieldR; x += 0.25f)
            {
                if (new Vector2(x + 0.125f, y + 0.125f).Length() <= fieldR)
                {
                    fine.AddRange(new[] { new Vector2(x, y), new Vector2(x + 0.25f, y), new Vector2(x + 0.25f, y + 0.25f) });
                    fine.AddRange(new[] { new Vector2(x, y), new Vector2(x + 0.25f, y + 0.25f), new Vector2(x, y + 0.25f) });
                }
            }
        }

        Vector2[] fineField = fine.ToArray();
        ParchedOf(fineField, new[] { well }, wellR);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Vector2[] fineParched = ParchedOf(fineField, new[] { well }, wellR);
        double fineMs = watch.Elapsed.TotalMilliseconds;
        float fineOff = Math.Abs(AreaOf(fineParched) - (AreaOf(fineField) - (float)lens)) / AreaOf(fineField);
        if (fineOff > 0.03f)
        {
            faults.Add($"on the fine field the parched ground is {AreaOf(fineParched):F2} tiles², {fineOff:P1} off the field less the lens");
        }

        if (fineMs > 5.0)
        {
            faults.Add($"the circle's cut took {fineMs:F1} ms on {fineField.Length / 3} triangles (a rebuild happens at every tile sown)");
        }

        // (c) The season's share.
        // ⭐ A387: on the calendar itself (`SeasonRawAt`), none through spring's first two thirds, creeping to ParchedInSpring by its
        // end, on up to whole over summer's first sixth — no step at the summer turn, where 0.6 → 1 had been a cut.
        (float season, float want)[] shares =
        {
            (0f, 0f), (0.5f, 0f), (5f / 6f, ParchedInSpring * 0.5f), (0.9999f, ParchedInSpring), (1f, ParchedInSpring),
            (1f + (1f / 12f), (1f + ParchedInSpring) / 2f), (1.5f, 1f), (2.5f, 0f), (3.5f, 0f), (4f + (5f / 6f), ParchedInSpring * 0.5f),
        };
        foreach ((float s, float w) in shares)
        {
            if (Math.Abs(ParchedShare(s) - w) > 1e-3f)
            {
                faults.Add($"at season {s:F4} the parched share is {ParchedShare(s):F3}, want {w:F3}");
            }
        }

        float parchedStep = 0f;
        for (int i = 1; i < 2000; i++)
        {
            parchedStep = Math.Max(parchedStep, Math.Abs(ParchedShare(i * 0.001f) - ParchedShare((i - 1) * 0.001f)));
        }

        if (parchedStep > 0.005f)
        {
            faults.Add($"the parched share moves {parchedStep:F4} in a thousandth of a season through spring and summer (want ≤ 0.005: no step)");
        }

        // (d) No dry year and no blight, nothing kept.
        TraceTheZonesIfTheyMoved(world.Zones);
        if (!world.DryYearNow && world.WitheredTiles.Count == 0 && world.BlightedTiles.Count == 0
            && (_dryFills.Count > 0 || _witheredEdges.Count > 0 || _blightedEdges.Count > 0 || DryState != 0))
        {
            faults.Add($"with no dry year and no blight {_dryFills.Count} dry fills are kept");
        }

        // (e) A tile posed blackened moves the cache key, so the frost forgetting the list (no terrain change) rebuilds the fills.
        // ⚠️ The pose is the view's alone and taken back at once: the list is read here, never hashed by the view.
        int before = DryState;
        world.BlightedTiles.Add(new GridPos(0, 0));
        int posed = DryState;
        world.BlightedTiles.RemoveAt(world.BlightedTiles.Count - 1);
        if (posed == before || DryState != before)
        {
            faults.Add($"a blackened tile moved the dry state {before} -> {posed} (back to {DryState})");
        }

        return faults.Count == 0
            ? $"[widths] dry year art: ✅ the parched, withered and blighted paintings load ({world.Config.Crops.Count(c => !c.IsTree) - owed.Count} field crops{(owed.Count > 0 ? $", {string.Join(", ", owed)} owed by the art lane" : "")}), each its own; a round field less a well's circle on its rim is {area:F2} tiles² against {want:F2} from the geometry, none of it outside the field or inside the circle; the same on a fine field of {fineField.Length / 3} triangles in {fineMs:F1} ms; a far well changes nothing, a covering one leaves nothing; the share creeps in late in spring and on up to whole early in summer with no step, gone after; nothing kept with no dry year and no blight; a blackened tile moves the cache key"
            : $"[widths] dry year art: ⛔ {string.Join("; ", faults)}";
    }

    private static float AreaOf(Vector2[] triangles)
    {
        float sum = 0f;
        for (int t = 0; t + 2 < triangles.Length; t += 3)
        {
            Vector2 a = triangles[t];
            Vector2 b = triangles[t + 1];
            Vector2 c = triangles[t + 2];
            sum += Math.Abs(((b.X - a.X) * (c.Y - a.Y)) - ((c.X - a.X) * (b.Y - a.Y))) / 2f;
        }

        return sum;
    }
}
