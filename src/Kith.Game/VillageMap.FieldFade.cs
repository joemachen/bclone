using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE FIELDS' FADE (A387, `specs/field-fade.md`; Joe, after the fire's: <i>"same thing happens with the blight crops
/// transitioning to spring and should be reviewed across all crop transitions"</i>). The fields' fills are traced again whole
/// whenever anything they depend on changes (`TraceTheZonesIfTheyMoved`), and each was drawn as it now is in that frame: a tile
/// sown, ripened, reaped, blackened at the harvest, cleared at the frost, withered or parched changed at a stroke — every sown
/// tile in the valley at once at the autumn turn. Now each trace remembers every field cell's look (its stage, crop and dry
/// mark), and the cells whose look changed are laid again <b>as they were</b>, over the new, fading out over
/// <see cref="FieldFadeTicks"/> of game time — the ground's fade (A300) and the paths' (A169), by the cell. A pause holds it;
/// the game's speed scales it.
/// <para>
/// ⛔ Kept where the looks change, never per frame (CLAUDE.md): the old cells' fills are cut once, at the trace; a frame only
/// reads the clock and lays them. A change mid-fade adds a fade of its own and the older ones keep their clocks, drawn over the
/// newer — so the cell shows exactly what it showed the frame before, and nothing jumps. Only the cells whose look changed are
/// laid twice: an unchanged cell is never drawn over itself (a wash laid twice is darker, and would pulse).
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>The fade's length in ticks: 4, a game day, ≈ 5 s at 1×.</summary>
    internal const float FieldFadeTicks = 4f;

    /// <summary>
    /// A field cell's look: its stage, its crop (0 on bare ground) and its dry year's or blight's mark, if any — and, parched, the open
    /// wells whose green circle may reach it (A388: a well dug in a dry year greens its circle over the fade, not at a stroke).
    /// </summary>
    internal readonly record struct FieldLook(Terrain Stage, byte Crop, string? Dry, int Wells = 0);

    /// <summary>One old look's cells, cut once: its crop's fill, and its dry mark's (the parched cut by the wells' circles).</summary>
    private sealed record FieldFadeFill(FieldLook Look, Vector2[] Triangles, Vector2[] Uvs, int[] Indices, Vector2[]? DryTriangles, Vector2[]? DryUvs, int[]? DryIndices, float Parched);

    /// <summary>A trace's changed cells, fading from <see cref="Start"/> (ticks).</summary>
    private sealed record FieldFade(double Start, List<FieldFadeFill> Fills);

    private Dictionary<Vector2I, FieldLook> _fieldLooks = new();
    private Dictionary<Vector2I, FieldLook> _fieldLooksNext = new();
    private SimWorld? _fieldLooksOf;
    private readonly List<FieldFadeFill> _fieldFadeNext = new();

    /// <summary>The open wells at the last trace and at this one: an old parched look is cut by the circles it was laid with.</summary>
    private List<Vector2>? _fieldWellsWas, _fieldWellsNow;

    /// <summary>The fades under way, oldest first.</summary>
    private readonly List<FieldFade> _fieldFades = new();

    /// <summary>The withered and blackened edges as they were, fading out while the new fade in (<see cref="_dryEdgesFadeStart"/>).</summary>
    private List<Vector2[]> _witheredEdgesWas = new(), _blightedEdgesWas = new();

    private double _dryEdgesFadeStart = double.NegativeInfinity;
    private (int Withered, int Blighted) _dryEdgesKey;

    /// <summary>How many fades a trace has started (the probe asks; never hashed).</summary>
    internal int FieldFadesStarted { get; private set; }

    /// <summary>Pure: the fade, eased, <paramref name="ticks"/> after a change — 0 the old look, 1 the new.</summary>
    internal static float FieldFadeAfter(double ticks)
    {
        float u = (float)Math.Clamp(ticks / FieldFadeTicks, 0.0, 1.0);
        return u * u * (3f - (2f * u));
    }

    /// <summary>
    /// ⭐ Pure: the cells whose look changed between two traces, grouped by the look they had — a cell new to a field, or gone
    /// from one, is the brush's, and is not faded.
    /// </summary>
    internal static SortedDictionary<string, (FieldLook Look, HashSet<Vector2I> Cells)> FieldLooksChanged(
        IReadOnlyDictionary<Vector2I, FieldLook> was, IReadOnlyDictionary<Vector2I, FieldLook> now)
    {
        var changed = new SortedDictionary<string, (FieldLook, HashSet<Vector2I>)>(StringComparer.Ordinal);
        foreach ((Vector2I cell, FieldLook look) in now)
        {
            if (was.TryGetValue(cell, out FieldLook before) && before != look)
            {
                string key = $"{(int)before.Stage}/{before.Crop}/{before.Dry}/{before.Wells}";
                if (!changed.TryGetValue(key, out (FieldLook Look, HashSet<Vector2I> Cells) group))
                {
                    group = (before, new HashSet<Vector2I>());
                    changed[key] = group;
                }

                group.Cells.Add(cell);
            }
        }

        return changed;
    }

    /// <summary>At a trace's start: the looks begin again; a new or loaded world snaps, with nothing fading.</summary>
    private void BeginTheFieldsLooks()
    {
        _fieldLooksNext = new Dictionary<Vector2I, FieldLook>();
        _fieldFadeNext.Clear();
        if (!ReferenceEquals(_fieldLooksOf, _world))
        {
            _fieldLooksOf = _world;
            _fieldLooks = new Dictionary<Vector2I, FieldLook>();
            _fieldWellsWas = null;
            _fieldFades.Clear();
            _dryEdgesFadeStart = double.NegativeInfinity;
            _dryEdgesKey = _world is SimWorld w ? (w.WitheredTiles.Count, w.BlightedTiles.Count) : default;
        }
    }

    /// <summary>
    /// One farm's cells, as traced: their looks noted, and those that changed since the last trace cut as they were — clipped to the
    /// field's own fill exactly as a stage is (D362), so the old look lies where it lay.
    /// </summary>
    private void NoteTheFieldsLooks(HashSet<Vector2I> field, Vector2[] traced, Dictionary<Vector2I, string> dryOf)
    {
        SimWorld world = _world!;
        var wells = new List<Vector2>();
        foreach (Well well in world.Wells)
        {
            if (!well.Closed)
            {
                wells.Add(new Vector2(well.Tile.X, well.Tile.Y));
            }
        }

        _fieldWellsNow = wells;
        float reach = world.Config.DroughtWellReachTiles + 0.5f;
        var here = new Dictionary<Vector2I, FieldLook>();
        foreach (Vector2I cell in field)
        {
            GridPos tile = new SubTile(cell.X, cell.Y).Tile;
            Terrain stage = FieldStageDrawn(world.Map.TerrainAt(tile), world.StandsOn(tile));
            byte crop = stage is Terrain.Sown or Terrain.Ripe ? world.Map.CropAt(tile) : (byte)0;
            string? dry = dryOf.TryGetValue(cell, out string? mark) ? mark : null;
            here[cell] = new FieldLook(stage, crop, dry, dry == Parched ? WellsReaching(new Vector2(tile.X, tile.Y), wells, reach) : 0);
            _fieldLooksNext[cell] = here[cell];
        }

        SortedDictionary<string, (FieldLook Look, HashSet<Vector2I> Cells)> changed = FieldLooksChanged(_fieldLooks, here);
        if (changed.Count == 0)
        {
            return;
        }

        float parched = ParchedShare(SeasonRawAt(SeasonTick(), world.Config.TicksPerSeason));
        foreach ((FieldLook look, HashSet<Vector2I> cells) in changed.Values)
        {
            Vector2[] triangles = InTiles(ZoneOutline.ClipToCells(traced, cells, field, SubTile.PerTile));
            if (triangles.Length == 0)
            {
                continue;
            }

            Vector2[]? dry = look.Dry is null ? null
                : look.Dry == Parched ? ParchedOf(triangles, _fieldWellsWas ?? wells, reach)
                : triangles;
            _fieldFadeNext.Add(new FieldFadeFill(look, triangles, UvsOf(triangles), IndicesOf(triangles),
                dry, dry is null ? null : UvsOf(dry), dry is null ? null : IndicesOf(dry), parched));
        }

        static Vector2[] UvsOf(Vector2[] tiles)
        {
            var uvs = new Vector2[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                uvs[i] = CropUvOf(tiles[i]);
            }

            return uvs;
        }

        static int[] IndicesOf(Vector2[] tiles)
        {
            var indices = new int[tiles.Length];
            for (int i = 0; i < indices.Length; i++)
            {
                indices[i] = i;
            }

            return indices;
        }
    }

    /// <summary>At a trace's end: the looks kept, a fade started for the cells that changed, and the dry edges' crossfade if they did.</summary>
    private void FinishTheFieldsLooks(List<Vector2[]> witheredWas, List<Vector2[]> blightedWas)
    {
        double now = _world!.Tick + _alpha;
        _fieldFades.RemoveAll(f => FieldFadeAfter(now - f.Start) >= 1f);
        if (_fieldFadeNext.Count > 0)
        {
            _fieldFades.Add(new FieldFade(now, new List<FieldFadeFill>(_fieldFadeNext)));
            FieldFadesStarted++;
        }

        _fieldFadeNext.Clear();
        _fieldLooks = _fieldLooksNext;
        _fieldWellsWas = _fieldWellsNow;

        (int, int) key = (_world.WitheredTiles.Count, _world.BlightedTiles.Count);
        if (key != _dryEdgesKey)
        {
            _dryEdgesKey = key;
            _witheredEdgesWas = witheredWas;
            _blightedEdgesWas = blightedWas;
            _dryEdgesFadeStart = now;
        }
    }

    /// <summary>
    /// The fading cells on the fields' layer, after the crops and the dry year and before the edges and snow: newest first, so an
    /// older fade lies over a newer one, as it did the frame before the newer began.
    /// </summary>
    private void LayTheFieldsFading(Rid canvas)
    {
        if (_fieldFades.Count == 0)
        {
            return;
        }

        double now = _world!.Tick + _alpha;
        for (int f = _fieldFades.Count - 1; f >= 0; f--)
        {
            float shown = 1f - FieldFadeAfter(now - _fieldFades[f].Start);
            if (shown <= 0f)
            {
                continue;
            }

            foreach (FieldFadeFill fill in _fieldFades[f].Fills)
            {
                LayThePaintedCrop(canvas, fill.Look.Stage, fill.Look.Crop, OnScreen(fill.Triangles), fill.Uvs, fill.Indices, shown);
                float dryShown = fill.Look.Dry == Parched ? shown * fill.Parched : shown;
                if (fill.DryTriangles is { Length: > 0 } dry && dryShown > 0f && TheCropPainting(fill.Look.Dry == Parched ? fill.Look.Crop : (byte)0, fill.Look.Dry!) is CanvasTexture painting)
                {
                    LayTheCrop(canvas, OnScreen(dry), fill.DryUvs!, fill.DryIndices!, painting, dryShown);
                }
            }
        }

        Vector2[] OnScreen(Vector2[] tiles)
        {
            var onScreen = new Vector2[tiles.Length];
            for (int p = 0; p < tiles.Length; p++)
            {
                onScreen[p] = ToScreen(tiles[p]);
            }

            return onScreen;
        }
    }

    /// <summary>
    /// Pure: which open wells' circles may reach a tile (its centre within the reach and a tile's diagonal), as one number — 0 for
    /// none. A well dug or closed near a parched tile changes it, and the tile's look with it.
    /// </summary>
    internal static int WellsReaching(Vector2 tile, IReadOnlyList<Vector2> wells, float reach)
    {
        int seen = 0;
        float near = (reach + 0.75f) * (reach + 0.75f);
        foreach (Vector2 well in wells)
        {
            if ((well - tile).LengthSquared() <= near)
            {
                seen = unchecked((seen * 31) + ((int)well.X * 73_856_093) + ((int)well.Y * 19_349_663) + 1);
            }
        }

        return seen;
    }

    /// <summary>The withered and blackened edges' share now: the new at this, the old at one less.</summary>
    private float DryEdgesShown() => _world is null ? 1f : FieldFadeAfter(_world.Tick + _alpha - _dryEdgesFadeStart);

    /// <summary>Pure: where in the year a tick falls, in seasons from 0 (spring's first tick) to 4, with no hold — the calendar itself.</summary>
    internal static float SeasonRawAt(double tick, int ticksPerSeason)
    {
        double perSeason = Math.Max(1, ticksPerSeason);
        return (float)((tick % (perSeason * 4.0)) / perSeason);
    }
}
