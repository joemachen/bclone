using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>
    /// ⭐ The probe's <c>field fade:</c> line (A387, <c>specs/field-fade.md §4</c>). The curve: 0 at the change, a half at 2 ticks, 1
    /// at 4 and after, no step. The diff: only cells in both traces whose look differs, grouped by the look they had — a cell new
    /// to a field or gone from one is the brush's. The trace: the probe's world traced again with nothing changed in a field starts
    /// no fade, a finished fade is pruned at the next trace and one under way kept; a new world snaps. And, if the valley has a
    /// field, one of its cells posed blackened starts a fade of the look it had.
    /// </summary>
    /// <remarks>⚠️ Poses are the view's alone and taken back at once (the dry year's line does the same, A380): never hashed.</remarks>
    internal string TheFieldsFade()
    {
        if (_world is not SimWorld world)
        {
            return "[widths] field fade: ⛔ no world to draw";
        }

        var faults = new List<string>();

        // (a) The curve.
        if (FieldFadeAfter(0) != 0f || Mathf.Abs(FieldFadeAfter(2) - 0.5f) > 1e-4f || FieldFadeAfter(4) != 1f || FieldFadeAfter(double.PositiveInfinity) != 1f || FieldFadeAfter(-1) != 0f)
        {
            faults.Add($"the fade {FieldFadeAfter(0):F2}, {FieldFadeAfter(2):F2}, {FieldFadeAfter(4):F2} at 0, 2 and 4 ticks (want 0, 0.5, 1)");
        }

        float steepest = 0f;
        for (int i = 1; i <= 500; i++)
        {
            steepest = Math.Max(steepest, FieldFadeAfter(i * 0.01) - FieldFadeAfter((i - 1) * 0.01));
        }

        if (steepest > 0.005f)
        {
            faults.Add($"the fade moves {steepest:F4} in a hundredth of a tick (want ≤ 0.005: no step)");
        }

        // (b) The diff.
        var sown = new FieldLook(Terrain.Sown, 1, null);
        var ripe = new FieldLook(Terrain.Ripe, 1, null);
        var was = new Dictionary<Vector2I, FieldLook>
        {
            [new Vector2I(0, 0)] = sown, [new Vector2I(1, 0)] = sown, [new Vector2I(2, 0)] = ripe, [new Vector2I(3, 0)] = sown,
            [new Vector2I(4, 0)] = sown,
        };
        var now = new Dictionary<Vector2I, FieldLook>
        {
            [new Vector2I(0, 0)] = ripe, [new Vector2I(1, 0)] = sown, [new Vector2I(2, 0)] = ripe with { Dry = Blighted },
            [new Vector2I(4, 0)] = ripe, [new Vector2I(5, 0)] = sown,
        };
        var changed = FieldLooksChanged(was, now);
        string seen = string.Join(" ", changed.Values.Select(g => $"{g.Look.Stage}{(g.Look.Dry is null ? "" : "+" + g.Look.Dry)}:[{string.Join(",", g.Cells.OrderBy(c => c.X).Select(c => c.X))}]"));
        if (seen != "Sown:[0,4] Ripe:[2]")
        {
            faults.Add($"the diff grouped {seen} (want Sown:[0,4] Ripe:[2] — the unchanged, new and gone cells left out)");
        }

        if (FieldLooksChanged(was, was).Count != 0 || FieldLooksChanged(new Dictionary<Vector2I, FieldLook>(), now).Count != 0)
        {
            faults.Add("a trace with nothing changed, or the first, found changes");
        }

        // (b2) A388: a parched cell's look carries the wells whose circle may reach it — a well dug near it changes it, one far off not.
        var tile = new Vector2(10f, 10f);
        var none = new List<Vector2>();
        var near = new List<Vector2> { new(13f, 10f) };
        var nearAndFar = new List<Vector2> { new(13f, 10f), new(60f, 10f) };
        var twoNear = new List<Vector2> { new(13f, 10f), new(10f, 14f) };
        int wellsNone = WellsReaching(tile, none, 6.5f), wellsNear = WellsReaching(tile, near, 6.5f);
        if (wellsNone != 0 || wellsNear == 0 || WellsReaching(tile, nearAndFar, 6.5f) != wellsNear || WellsReaching(tile, twoNear, 6.5f) == wellsNear
            || FieldLooksChanged(new Dictionary<Vector2I, FieldLook> { [Vector2I.Zero] = sown with { Dry = Parched } },
                new Dictionary<Vector2I, FieldLook> { [Vector2I.Zero] = sown with { Dry = Parched, Wells = wellsNear } }).Count != 1)
        {
            faults.Add($"the wells reaching a tile read {wellsNone} with none and {wellsNear} with one near (a far one, a second near: {WellsReaching(tile, nearAndFar, 6.5f)}, {WellsReaching(tile, twoNear, 6.5f)}), or a well dug changed no look");
        }

        // (c) The trace: nothing changed starts nothing; a finished fade pruned, one under way kept.
        TraceTheZonesIfTheyMoved(world.Zones);
        int started = FieldFadesStarted;
        double at = world.Tick + _alpha;
        var finished = new FieldFade(at - FieldFadeTicks - 1.0, new List<FieldFadeFill>());
        var underWay = new FieldFade(at - 1.0, new List<FieldFadeFill>());
        _fieldFades.Add(finished);
        _fieldFades.Add(underWay);
        int cells = _fieldLooks.Count;
        try
        {
            RetraceByPosing(new GridPos(0, 0));
            if (FieldFadesStarted != started)
            {
                faults.Add($"a trace with no field cell changed started {FieldFadesStarted - started} fade(s)");
            }

            if (_fieldFades.Contains(finished) || !_fieldFades.Contains(underWay))
            {
                faults.Add($"after a trace the finished fade is {(_fieldFades.Contains(finished) ? "kept" : "gone")} and the one under way {(_fieldFades.Contains(underWay) ? "kept" : "gone")} (want gone, kept)");
            }

            // (d) If the valley has a field, a cell of it posed blackened fades from the look it had.
            string live = "the founding valley has no field, so no cell was posed";
            Vector2I? posedCell = null;
            foreach ((Vector2I cell, FieldLook look) in _fieldLooks)
            {
                if (look.Dry is null && world.Map.TerrainAt(new SubTile(cell.X, cell.Y).Tile) == Terrain.Field)
                {
                    posedCell = cell;
                    break;
                }
            }

            if (posedCell is Vector2I pc)
            {
                FieldLook before = _fieldLooks[pc];
                int fadesBefore = FieldFadesStarted;
                world.BlightedTiles.Add(new SubTile(pc.X, pc.Y).Tile);
                TraceTheZonesIfTheyMoved(world.Zones);
                int posedFades = FieldFadesStarted - fadesBefore;
                FieldFade? last = _fieldFades.Count > 0 ? _fieldFades[^1] : null;
                world.BlightedTiles.RemoveAt(world.BlightedTiles.Count - 1);
                TraceTheZonesIfTheyMoved(world.Zones);
                if (posedFades != 1 || last is null || !last.Fills.Any(f => f.Look == before && f.Triangles.Length > 0))
                {
                    faults.Add($"a field cell posed blackened started {posedFades} fade(s), {(last is null ? "none" : $"{last.Fills.Count} fill(s)")} (want one, holding its old look {before})");
                }

                live = $"a field cell posed blackened fades from {before.Stage}";
            }

            // (e) A new world snaps.
            _fieldLooksOf = null;
            RetraceByPosing(new GridPos(0, 0));
            if (_fieldFades.Count != 0)
            {
                faults.Add($"a new world kept {_fieldFades.Count} fade(s) (want none: it snaps)");
            }

            return faults.Count == 0
                ? $"[widths] field fade: ✅ eased over {FieldFadeTicks:F0} ticks, half-way at half, no step; only a cell in both traces whose look changed fades, by its old look; a trace with no field change starts none ({cells} field cells traced), a finished fade pruned and one under way kept; a new world snaps; a well dug changes a parched cell's look, a far one not; {live}"
                : $"[widths] field fade: ⛔ {string.Join("; ", faults)}";
        }
        finally
        {
            _fieldFades.Clear();
            _dryEdgesFadeStart = double.NegativeInfinity;
        }

        // A tile posed blackened and taken back moves the dry state, so each pose traces again (A380's key).
        void RetraceByPosing(GridPos tile)
        {
            world.BlightedTiles.Add(tile);
            TraceTheZonesIfTheyMoved(world.Zones);
            world.BlightedTiles.RemoveAt(world.BlightedTiles.Count - 1);
            TraceTheZonesIfTheyMoved(world.Zones);
        }
    }
}
