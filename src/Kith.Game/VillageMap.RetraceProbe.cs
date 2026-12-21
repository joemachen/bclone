using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>How many times a change of ground alone was re-traced by <see cref="RetraceTheGround"/> — for the probe; never hashed.</summary>
    internal int GroundRetraces { get; private set; }

    /// <summary>
    /// ⭐ The probe's <c>ground re-trace:</c> line (D1192). A change of ground alone re-makes only the four things the ground
    /// decides in the zone layer, in their places; this asks that the result is <b>exactly</b> what a whole trace makes, list by
    /// list and bit for bit. Posed on the probe's world: a block of woodland painted for harvest and one of its trees felled, so the
    /// harvest split moves; and, if the valley has a farm, one of its bare tiles sown, so a field's stages move. Then the fills are
    /// laid as meshes, one to a non-empty fill. ⚠️ Every pose is taken back at once and the map traced again.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>The guard a future piece of the trace needs</b>: anything read from the ground and added to the whole trace without its
    /// place in <see cref="RetraceTheGround"/> would leave the map lying after a felling, and this would say so.
    /// </remarks>
    internal string TheGroundAloneRetracesAsAWholeTraceWould()
    {
        if (_world is not SimWorld world)
        {
            return "[widths] ground re-trace: ⛔ no world to draw";
        }

        ZoneMap zones = world.Zones;
        GridPos? felled = null;
        for (int i = 0; i < world.Map.Tiles.Count && felled is null; i++)
        {
            var at = new GridPos(world.Map.MinX + (i % world.Map.Width), world.Map.MinY + (i / world.Map.Width));
            if (world.Map.Tiles[i] == Terrain.Forest && Around(at).All(t => world.Map.Contains(t) && world.Map.TerrainAt(t) == Terrain.Forest))
            {
                felled = at;
            }
        }

        if (felled is not GridPos tree)
        {
            return "[widths] ground re-trace: ⛔ no woodland block to pose a felling in — the re-trace has checked nothing";
        }

        GridPos? sown = null;
        foreach (Workplace farm in world.Workplaces)
        {
            if (farm.Kind != JobKind.Farmer || sown is not null)
            {
                continue;
            }

            foreach (int held in zones.WorkGroundOf(farm.Id))
            {
                GridPos at = zones.PositionOf(held);
                if (world.Map.TerrainAt(at) == Terrain.Field && !world.StandsOn(at))
                {
                    sown = at;
                    break;
                }
            }
        }

        var painted = Around(tree).Where(t => !zones.IsHarvest(t)).ToList();
        Terrain treeWas = world.Map.TerrainAt(tree);
        Terrain fieldWas = sown is GridPos f0 ? world.Map.TerrainAt(f0) : Terrain.Grass;
        byte cropWas = sown is GridPos f1 ? world.Map.CropAt(f1) : (byte)0;
        string[] fast, whole;
        int retraced, fills, meshes, harvestFills, listed, laid, fieldPieces;
        try
        {
            foreach (GridPos t in painted)
            {
                zones.SetHarvest(t, true);
            }

            TraceTheZonesIfTheyMoved(zones);
            int before = GroundRetraces;
            world.SetTerrain(tree, Terrain.Grass);
            if (sown is GridPos field)
            {
                world.SetTerrain(field, Terrain.Sown);
                world.Map.SetCrop(field, (byte)Workplace.DefaultGrows);
            }

            TraceTheZonesIfTheyMoved(zones);
            retraced = GroundRetraces - before;
            fast = Signatures();
            harvestFills = _harvestFillsCount;

            _outlinesTracedAt = -1;
            TraceTheZonesIfTheyMoved(zones);
            whole = Signatures();

            LayTheZoneFills();
            fills = _zoneFills.Count(f => f.Triangles.Length > 0);
            meshes = _zoneFillMeshes.Count(m => m is not null);
            (listed, laid, fieldPieces) = (_zoneFills.Count, _zoneFillMeshes.Count, _fieldFills.Count);
        }
        finally
        {
            world.SetTerrain(tree, treeWas);
            if (sown is GridPos field)
            {
                world.SetTerrain(field, fieldWas);
                world.Map.SetCrop(field, cropWas);
            }

            foreach (GridPos t in painted)
            {
                zones.SetHarvest(t, false);
            }

            TraceTheZonesIfTheyMoved(zones);
        }

        string[] names = { "outlines", "fills", "fields", "field edges", "headlands", "dry fills", "withered", "blighted", "posts", "fences", "pasture rails", "palisade strips" };
        var differ = names.Where((_, i) => fast[i] != whole[i]).ToList();
        string posed = sown is null ? "a felling (the valley has no farm, so no field was sown)" : "a felling and a sowing";
        return retraced != 1 ? $"[widths] ground re-trace: ⛔ {posed} re-traced the ground alone {retraced} times (want once) — the whole trace ran instead"
            : differ.Count > 0 ? $"[widths] ground re-trace: ⛔ after {posed}, the ground re-traced alone differs from a whole trace in: {string.Join(", ", differ)}"
            : meshes != fills || laid != listed ? $"[widths] ground re-trace: ⛔ {listed} fills ({fills} with ground) laid as {meshes} meshes in a list of {laid}"
            : $"[widths] ground re-trace: ✅ after {posed}, the ground re-traced alone is the whole trace, list by list ({harvestFills} harvest fills split, {fieldPieces} field pieces); {fills} fills laid as {meshes} meshes";

        static GridPos[] Around(GridPos at)
        {
            var block = new List<GridPos>();
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    block.Add(new GridPos(at.X + dx, at.Y + dy));
                }
            }

            return block.ToArray();
        }
    }

    /// <summary>Every list the zone trace keeps, written out exactly — a float by its bits — for the probe to compare.</summary>
    private string[] Signatures() => new[]
    {
        Written(_zoneOutlines), Written(_zoneFills), Written(_fieldFills), Written(_fieldEdges), Written(_fieldHeadlands), Written(_dryFills),
        Written(_witheredEdges), Written(_blightedEdges), Written(_palisadePosts), Written(_householdFences), Written(_pastureRails), Written(_palisadeStrips),
    };

    private static string Written(object? value)
    {
        var text = new System.Text.StringBuilder();
        Write(value);
        return text.ToString();

        void Write(object? x)
        {
            switch (x)
            {
                case null: text.Append('n'); break;
                case string s: text.Append('"').Append(s).Append('"'); break;
                case Vector2 v: text.Append(System.BitConverter.SingleToInt32Bits(v.X)).Append(',').Append(System.BitConverter.SingleToInt32Bits(v.Y)).Append(';'); break;
                case Color c: text.Append(c.ToHtml()).Append(';'); break;
                case System.Runtime.CompilerServices.ITuple t:
                    text.Append('(');
                    for (int i = 0; i < t.Length; i++)
                    {
                        Write(t[i]);
                        text.Append('|');
                    }

                    text.Append(')');
                    break;
                case System.Collections.IEnumerable e:
                    text.Append('[');
                    foreach (object? y in e)
                    {
                        Write(y);
                    }

                    text.Append(']');
                    break;
                default: text.Append(x).Append(';'); break;
            }
        }
    }
}
