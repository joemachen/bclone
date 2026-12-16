using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ W8's dry year, painted (A373, <c>specs/drought-art.md</c>; the ask <c>drought.md §8</c>; Joe: <i>"All as recommended"</i>) —
/// and W8's blight beside it (A380, <c>specs/blight-art.md</c>; the ask <c>fire-and-blight.md §8</c>; Joe's picks the same words).
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>ON THE FIELDS' LAYER, CUT FROM THE FIELD'S OWN FILL.</b> D1011's stand-ins drew squares on the heaps' layer, over the
/// canopy and the roofs, and Joe's play saw them spill past his field (D1012). Here the dry crop and the withered tiles are paintings
/// laid where the crops are laid (A126): under the trees and the roofs, inside the field's traced curve, under its snow, tinted by
/// the night with the rest of the layer.
/// </para>
/// <para>
/// <b>Parched</b> (pick 1): the sown ground of a dry spring and summer, each crop's <c>parched</c> painting over its growing one —
/// creeping in through spring, whole through summer. <b>The green round a well</b> (pick 2): the parched ground is the sown ground
/// less a circle of the well's reach + ½ round each standing well, so the green IS the reach; the river's strip stays green by the
/// tile. ⚠️ The sim waters tile centres within the reach (<see cref="SimWorld.IsWatered"/>), so the circle's rim is true to within
/// half a tile; the autumn's withered tiles are exact. <b>Withered</b> (pick 3): each tile of <see cref="SimWorld.WitheredTiles"/>,
/// its square inside the field and the field's curve at the fence, its edge pooled — countable.
/// </para>
/// <para>
/// <b>Blighted</b> (A380, blight's pick 2): each tile of <see cref="SimWorld.BlightedTiles"/> at the harvest, laid as the withered
/// are — the crop still standing in its rows, blackened, rust on the heads (pick 1, <c>crops/_ground/blighted.png</c>), its edge
/// pooled darker. It replaces D1017's stand-in squares, which drew over the canopy (D1012's trap again).
/// </para>
/// <para>
/// ⛔ Nothing here is derived per frame (CLAUDE.md): built where the field's own fills are, on the same counters and one more key
/// (<see cref="DryState"/>); a frame lays one painting per crop's parched ground and one for the withered.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>
    /// The dry year's and the blight's fills, in tile space, beside <see cref="_fieldFills"/>: each its painting's stage —
    /// <see cref="Parched"/> by crop, <see cref="Withered"/> and <see cref="Blighted"/> on the bare ground (crop 0).
    /// </summary>
    private readonly List<(string Stage, byte Crop, Vector2[] Triangles, Vector2[] Uvs, int[] Indices)> _dryFills = new();

    /// <summary>The stages' paintings, by name (<see cref="TheCropPainting"/>).</summary>
    internal const string Parched = "parched";

    internal const string Withered = "withered";

    internal const string Blighted = "blighted";

    /// <summary>The withered patches' own traced edges, in tile space, for their pooled wash.</summary>
    private readonly List<Vector2[]> _witheredEdges = new();

    /// <summary>The blackened patches' own traced edges (A380), as <see cref="_witheredEdges"/>.</summary>
    private readonly List<Vector2[]> _blightedEdges = new();

    /// <summary>How much of the parched painting lies over the crop in spring, at the season's turn (pick 1: it creeps in).</summary>
    internal const float ParchedInSpring = 0.6f;

    /// <summary>The withered patches' pooled edge: the fields' own edge colour, a little stronger.</summary>
    private static readonly Color WitheredEdge = new("#4a3620", 0.22f);

    /// <summary>The blackened patches' pooled edge (A380): soot, a little stronger than the withered's.</summary>
    private static readonly Color BlightedEdge = new("#1c1008", 0.3f);

    /// <summary>
    /// The dry state the traced fields were built at, a key beside the counters: a dry year's start or end, or the withered list
    /// filling or clearing, rebuilds the fills once; so does the blight's list (A380) — its tiles blacken with a terrain change, but
    /// the frost forgets them without one. 0 with no dry year, nothing withered and nothing blighted.
    /// </summary>
    private int DryState => _world is not SimWorld world ? 0
        : (world.DryYearNow ? 1 : 0) + (2 * world.WitheredTiles.Count) + (65536 * world.BlightedTiles.Count);

    private int _outlinesTracedAtDry;

    /// <summary>
    /// One farm's dry ground, kept after its stages: <paramref name="field"/> its cells, <paramref name="traced"/> its smooth fill
    /// (sub-tile space). Nothing is kept while there is no dry year, nothing withered and nothing blighted.
    /// </summary>
    private void KeepTheDryYear(HashSet<Vector2I> field, Vector2[] traced, Dictionary<Vector2I, string> dryOf)
    {
        SimWorld world = _world!;
        if (!world.DryYearNow && world.WitheredTiles.Count == 0 && world.BlightedTiles.Count == 0)
        {
            return;
        }

        float reach = world.Config.DroughtWellReachTiles;
        var sownByCrop = new SortedDictionary<byte, HashSet<Vector2I>>();
        var withered = new HashSet<Vector2I>();
        var witheredTiles = new HashSet<GridPos>(world.WitheredTiles);
        var blighted = new HashSet<Vector2I>();
        var blightedTiles = new HashSet<GridPos>(world.BlightedTiles);
        var wells = new List<Vector2>();
        foreach (Well well in world.Wells)
        {
            if (!well.Closed)
            {
                wells.Add(new Vector2(well.Tile.X, well.Tile.Y));
            }
        }

        foreach (Vector2I cell in field)
        {
            GridPos tile = new SubTile(cell.X, cell.Y).Tile;
            Terrain ground = world.Map.TerrainAt(tile);
            if (ground == Terrain.Field && witheredTiles.Contains(tile))
            {
                withered.Add(cell);
                dryOf[cell] = Withered;
            }

            if (ground == Terrain.Field && blightedTiles.Contains(tile))
            {
                blighted.Add(cell);
                dryOf[cell] = Blighted;
            }

            // The sown ground the circles are cut from: all of it but the river's watered strip, which stays green by the tile.
            if (world.DryYearNow && ground == Terrain.Sown && (!world.IsWatered(tile) || AWellWaters(tile, wells, reach)))
            {
                if (!sownByCrop.TryGetValue(world.Map.CropAt(tile), out HashSet<Vector2I>? cells))
                {
                    cells = new HashSet<Vector2I>();
                    sownByCrop[world.Map.CropAt(tile)] = cells;
                }

                cells.Add(cell);
                dryOf[cell] = Parched;
            }
        }

        foreach ((byte crop, HashSet<Vector2I> cells) in sownByCrop)
        {
            Vector2[] sown = InTiles(cells.Count == field.Count ? traced : ZoneOutline.ClipToCells(traced, cells, field, SubTile.PerTile));
            KeepDry(Parched, crop, ParchedOf(sown, wells, reach + 0.5f));
        }

        KeepBare(Withered, withered, _witheredEdges);
        KeepBare(Blighted, blighted, _blightedEdges);

        // The bare tiles' painting, by the tile: each cell's square inside the field, the field's curve at the fence; its edge traced.
        void KeepBare(string stage, HashSet<Vector2I> cells, List<Vector2[]> edges)
        {
            if (cells.Count == 0)
            {
                return;
            }

            KeepDry(stage, 0, InTiles(ZoneOutline.ClipToCells(traced, cells, field, SubTile.PerTile)));
            foreach (Vector2[] loop in ZoneOutline.Trace(cells, SubTile.PerTile))
            {
                edges.Add(InTiles(loop));
            }
        }

        void KeepDry(string stage, byte crop, Vector2[] triangles)
        {
            if (triangles.Length == 0)
            {
                return;
            }

            var uvs = new Vector2[triangles.Length];
            var indices = new int[triangles.Length];
            for (int i = 0; i < triangles.Length; i++)
            {
                uvs[i] = CropUvOf(triangles[i]);
                indices[i] = i;
            }

            _dryFills.Add((stage, crop, triangles, uvs, indices));
        }
    }

    private static Vector2[] InTiles(Vector2[] traced)
    {
        var tiles = new Vector2[traced.Length];
        for (int i = 0; i < traced.Length; i++)
        {
            tiles[i] = InTileSpace(traced[i], SubTile.PerTile);
        }

        return tiles;
    }

    /// <summary>Whether a standing well within the reach waters this tile, centre to centre — the sim's own rule, its well half.</summary>
    private static bool AWellWaters(GridPos tile, List<Vector2> wells, float reach)
    {
        var at = new Vector2(tile.X, tile.Y);
        foreach (Vector2 well in wells)
        {
            if (at.DistanceSquaredTo(well) <= reach * reach)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐ The parched ground (pick 2): <paramref name="sown"/>'s triangles (tile space) less a circle of <paramref name="radius"/>
    /// round every well whose circle reaches them, triangulated again. Pure, so the probe can hand it a made-up field.
    /// </summary>
    internal static Vector2[] ParchedOf(Vector2[] sown, IReadOnlyList<Vector2> wells, float radius)
    {
        if (sown.Length == 0)
        {
            return sown;
        }

        Vector2 min = sown[0];
        Vector2 max = sown[0];
        foreach (Vector2 p in sown)
        {
            min = min.Min(p);
            max = max.Max(p);
        }

        var centres = new List<Vector2>();
        var circles = new List<Vector2[]>();
        foreach (Vector2 well in wells)
        {
            if (well.X + radius >= min.X && well.X - radius <= max.X && well.Y + radius >= min.Y && well.Y - radius <= max.Y)
            {
                var circle = new Vector2[CircleSides];
                for (int i = 0; i < CircleSides; i++)
                {
                    circle[i] = well + (Vector2.Right.Rotated(Mathf.Tau * i / CircleSides) * radius);
                }

                centres.Add(well);
                circles.Add(circle);
            }
        }

        if (circles.Count == 0)
        {
            return sown;
        }

        // ⚠️ Only a triangle that crosses a rim is clipped: one wholly inside a circle is dropped and one clear of every circle kept
        // as it is. Clipping every triangle cost ~75 ms a rebuild on an 86-tile field, and the field is rebuilt at every tile sown.
        // The circle is tested as its polygon's inscribed radius, so a triangle called clear is clear of the polygon too.
        float inscribed = radius * Mathf.Cos(Mathf.Pi / CircleSides);
        var kept = new List<Vector2>(sown.Length);
        for (int t = 0; t + 2 < sown.Length; t += 3)
        {
            Vector2 a = sown[t];
            Vector2 b = sown[t + 1];
            Vector2 c = sown[t + 2];
            bool clear = true;
            bool covered = false;
            var crossing = new List<Vector2[]>();
            for (int k = 0; k < centres.Count; k++)
            {
                Vector2 o = centres[k];
                if (a.DistanceTo(o) <= inscribed && b.DistanceTo(o) <= inscribed && c.DistanceTo(o) <= inscribed)
                {
                    covered = true;
                    break;
                }

                if (DistanceToTriangle(o, a, b, c) < radius)
                {
                    clear = false;
                    crossing.Add(circles[k]);
                }
            }

            if (covered)
            {
                continue;
            }

            if (clear)
            {
                kept.Add(a);
                kept.Add(b);
                kept.Add(c);
                continue;
            }

            var pieces = new List<Vector2[]> { new[] { a, b, c } };
            foreach (Vector2[] circle in crossing)
            {
                var next = new List<Vector2[]>();
                foreach (Vector2[] piece in pieces)
                {
                    next.AddRange(Geometry2D.ClipPolygons(piece, circle));
                }

                pieces = next;
            }

            foreach (Vector2[] piece in pieces)
            {
                foreach (int i in Geometry2D.TriangulatePolygon(piece))
                {
                    kept.Add(piece[i]);
                }
            }
        }

        return kept.ToArray();
    }

    /// <summary>How far a point lies from a triangle: 0 inside it, else to its nearest edge.</summary>
    private static float DistanceToTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Cross(b - a, p - a);
        float d2 = Cross(c - b, p - b);
        float d3 = Cross(a - c, p - c);
        bool negative = d1 < 0f || d2 < 0f || d3 < 0f;
        bool positive = d1 > 0f || d2 > 0f || d3 > 0f;
        if (!(negative && positive))
        {
            return 0f;
        }

        return Mathf.Min(ToSegment(p, a, b), Mathf.Min(ToSegment(p, b, c), ToSegment(p, c, a)));

        static float Cross(Vector2 u, Vector2 v) => (u.X * v.Y) - (u.Y * v.X);

        static float ToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.LengthSquared() <= 0f ? 0f : Mathf.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0f, 1f);
            return p.DistanceTo(a + (ab * t));
        }
    }

    /// <summary>The circle's sides: fine enough that the rim reads round at the closest zoom.</summary>
    private const int CircleSides = 72;

    /// <summary>
    /// The dry year on the fields' layer, after the crops and before their edges and snow: the parched painting over the sown
    /// ground at the season's share, then the withered and the blighted paintings and their pooled edges.
    /// </summary>
    private void LayTheDryYear(Rid canvas)
    {
        float edgesNew = DryEdgesShown();
        if (_dryFills.Count == 0 && (edgesNew >= 1f || (_witheredEdgesWas.Count == 0 && _blightedEdgesWas.Count == 0)))
        {
            return;
        }

        float parched = ParchedShare(SeasonRawAt(SeasonTick(), _world!.Config.TicksPerSeason));
        foreach ((string stage, byte crop, Vector2[] triangles, Vector2[] uvs, int[] indices) in _dryFills)
        {
            float alpha = stage == Parched ? parched : 1f;
            if (alpha <= 0f || TheCropPainting(crop, stage) is not CanvasTexture painting)
            {
                continue;
            }

            var onScreen = new Vector2[triangles.Length];
            for (int p = 0; p < triangles.Length; p++)
            {
                onScreen[p] = ToScreen(triangles[p]);
            }

            LayTheCrop(canvas, onScreen, uvs, indices, painting, alpha);
        }

        // ⭐ A387: the patches' edges crossfade as the patches do — the old out, the new in.
        LayTheEdges(_witheredEdges, WitheredEdge with { A = WitheredEdge.A * edgesNew });
        LayTheEdges(_blightedEdges, BlightedEdge with { A = BlightedEdge.A * edgesNew });
        if (edgesNew < 1f)
        {
            LayTheEdges(_witheredEdgesWas, WitheredEdge with { A = WitheredEdge.A * (1f - edgesNew) });
            LayTheEdges(_blightedEdgesWas, BlightedEdge with { A = BlightedEdge.A * (1f - edgesNew) });
        }

        void LayTheEdges(List<Vector2[]> edges, Color ink)
        {
            foreach (Vector2[] edge in edges)
            {
                var onScreen = new Vector2[edge.Length + 1];
                for (int p = 0; p < edge.Length; p++)
                {
                    onScreen[p] = ToScreen(edge[p]);
                }

                onScreen[edge.Length] = onScreen[0];
                RenderingServer.CanvasItemAddPolyline(canvas, onScreen, new[] { ink }, Mathf.Max(1.5f, _pixelsPerTile * 0.09f), antialiased: true);
            }
        }
    }

    /// <summary>
    /// How much of the parched painting shows at a point of the year (<see cref="SeasonRawAt"/>, the calendar with no hold): none
    /// through spring's first two thirds, creeping in to <see cref="ParchedInSpring"/> by its end, then — ⭐ A387, no step — on up
    /// to whole over summer's first sixth, whole to its end; none after, when every sown tile has ripened (the fields' fade
    /// carries the parched cells out as they ripen).
    /// </summary>
    internal static float ParchedShare(float season)
    {
        float q = season - (4f * Mathf.Floor(season / 4f));
        float holds = (float)SeasonHolds;
        if (q < 1f)
        {
            return ParchedInSpring * Mathf.Clamp((q - holds) / (1f - holds), 0f, 1f);
        }

        if (q < 2f)
        {
            float u = Mathf.Clamp((q - 1f) * 6f, 0f, 1f);
            return ParchedInSpring + ((1f - ParchedInSpring) * u * u * (3f - (2f * u)));
        }

        return 0f;
    }

    /// <summary>
    /// ⭐ The well's reach while one is being placed in a dry year (pick 4): a ring of inked drops at the reach + ½, drawn under the
    /// ghost — only then, nothing round a standing well.
    /// </summary>
    private void DrawTheWellsReach()
    {
        if (_building != BuildingKind.Well || _world is not SimWorld world || !(world.DryYearNow || world.DryYearForetold)
            || !world.Map.Contains(_hovered))
        {
            return;
        }

        Vector2 centre = ToScreen(world.FootprintOf(BuildingKind.Well, _hoveredPoint, _ghostFacing).Origin);
        float radius = (world.Config.DroughtWellReachTiles + 0.5f) * _pixelsPerTile;
        int drops = Mathf.Max(28, (int)(Mathf.Tau * radius / (_pixelsPerTile * 0.6f)));
        // Half the drop first built (A375, Joe: "scale the ring's dot size down 50%"), its ink with it.
        float size = Mathf.Max(1.3f, _pixelsPerTile * 0.06f);
        for (int i = 0; i < drops; i++)
        {
            Vector2 at = centre + (Vector2.Right.Rotated(Mathf.Tau * i / drops) * radius);
            DrawCircle(at, size + 0.6f, AtNight(ReachDropInk));
            DrawCircle(at, size, AtNight(ReachDrop));
        }
    }

    /// <summary>
    /// ⭐ The bees' reach while an apiary is placed (7C, `orchards-bees.md §5.7`) — the well's ring of drops at the reach + ½, in honey's
    /// amber; a STAND-IN for the art lane. In any year: the bees' share is not a dry year's.
    /// </summary>
    private void DrawTheBeesReach()
    {
        if (_building != BuildingKind.Apiary || _world is not SimWorld world || !world.Map.Contains(_hovered))
        {
            return;
        }

        Vector2 centre = ToScreen(world.FootprintOf(BuildingKind.Apiary, _hoveredPoint, _ghostFacing).Origin);
        float radius = (world.Config.BeesReachTiles + 0.5f) * _pixelsPerTile;
        int drops = Mathf.Max(28, (int)(Mathf.Tau * radius / (_pixelsPerTile * 0.6f)));
        float size = Mathf.Max(1.3f, _pixelsPerTile * 0.06f);
        Color honey = GoodsPalette.ColourOf(Goods.Honey);
        for (int i = 0; i < drops; i++)
        {
            Vector2 at = centre + (Vector2.Right.Rotated(Mathf.Tau * i / drops) * radius);
            DrawCircle(at, size + 0.6f, AtNight(ReachDropInk));
            DrawCircle(at, size, AtNight(honey));
        }
    }

    /// <summary>The reach's drops: water blue, inked.</summary>
    private static readonly Color ReachDrop = new("#4f9ab8");

    private static readonly Color ReachDropInk = new("#2a2018", 0.75f);
}
