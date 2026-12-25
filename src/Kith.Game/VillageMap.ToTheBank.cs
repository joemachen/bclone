using Godot;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ PAINTED GROUND ENDS AT THE RIVER'S BANK AS IT IS DRAWN (D1394, <c>specs/painted-crops.md §13</c>): the homes', the woods', the
/// pastures' and the marks' washes, their edges, and the brush's own preview. The cut itself, and its cause, are <see cref="DrawnBank"/>'s;
/// a field's and a quarry's lines keep the answer of A559 (<see cref="OffTheBank"/>).
/// </summary>
public partial class VillageMap
{
    /// <summary>The bank the zones were last traced to, or null where nothing is cut.</summary>
    private DrawnBank? _outlinesTracedToTheBank;

    private DrawnBank? _drawnBank;

    private (SimWorld Of, int DryRebuilds)? _drawnBankOf;

    /// <summary>What the buildings beside the river kept dry when <see cref="_drawnBank"/> was made.</summary>
    private byte[] _drawnBankDry = System.Array.Empty<byte>();

    /// <summary>
    /// The bank as the watercolour draws it now: one a world, made again only when the ground kept dry under the buildings beside the river
    /// (A524) is not what it was. Null with the watercolour off, whose river is the bake's, and before the valley's mix is baked.
    /// </summary>
    private DrawnBank? TheBankAsDrawn()
    {
        if (!_watercolour || _world is not SimWorld world || _valley?.WeightsBytes is not byte[] mix)
        {
            return null;
        }

        if (_drawnBank is not null && _drawnBankOf is { } of && ReferenceEquals(of.Of, world) && of.DryRebuilds == DryHanded.Rebuilds)
        {
            return _drawnBank;
        }

        SimConfig config = world.Config;
        bool sameWorld = _drawnBank is not null && ReferenceEquals(_drawnBankOf?.Of, world);
        float strength = ValleyWatercolourLook.Current.DryUnderBuildings;
        byte[] dry = strength > 0f && ReferenceEquals(_dryOf, world) && _dryBytes is not null ? _dryBytes : System.Array.Empty<byte>();
        _drawnBankOf = (world, DryHanded.Rebuilds);
        if (sameWorld && dry.AsSpan().SequenceEqual(_drawnBankDry))
        {
            return _drawnBank;
        }

        if (mix.Length != config.MapWidth * config.MapHeight * ValleyTexture.WeightsPerTile * ValleyTexture.WeightsPerTile * 4)
        {
            _drawnBankOf = null;
            return null; // the bake is still another valley's
        }

        _drawnBankDry = (byte[])dry.Clone();
        _drawnBank = new DrawnBank(mix, dry.Length > 0 ? dry : null, strength, config.MapWidth, config.MapHeight, config.MapMinX, config.MapMinY,
            (x, y) => world.Map.TerrainAt(new GridPos(config.MapMinX + x, config.MapMinY + y)) == Terrain.Water, sameWorld ? _drawnBank : null);
        return _drawnBank;
    }

    /// <summary>A painted ground traced, and ended at the bank: the loops to fill and the lines to draw, the same loops away from the river.</summary>
    private (List<Vector2[]> Loops, List<Vector2[]> Lines) TracedToTheBank(HashSet<Vector2I> cells, Func<Vector2I, bool>? keepClearOf = null, Func<Vector2I, int>? seamWith = null)
    {
        if (_outlinesTracedToTheBank is not DrawnBank bank)
        {
            List<Vector2[]> traced = ZoneOutline.Trace(cells, SubTile.PerTile, keepClearOf: keepClearOf, seamWith: seamWith);
            return (traced, traced);
        }

        return bank.Cut(ZoneOutline.Trace(bank.Carried(cells), SubTile.PerTile, keepClearOf: keepClearOf, seamWith: seamWith), cells);
    }

    private (HashSet<Vector2I> Under, HashSet<Vector2I> Refused, DrawnBank? Bank, (List<Vector2[]> Outline, Vector2[] Fill, Vector2[] No) Traced)? _brushfulTraced;

    /// <summary>
    /// The brush's outline, its fill and the red part of it, in the tracer's space, kept until the cells under the brush, the sim's answer on
    /// them or the bank change.
    /// </summary>
    private (List<Vector2[]> Outline, Vector2[] Fill, Vector2[] No) TheBrushfulTraced(HashSet<Vector2I> under, HashSet<Vector2I> refused)
    {
        DrawnBank? bank = TheBankAsDrawn();
        if (_brushfulTraced is { } held && ReferenceEquals(held.Bank, bank) && held.Under.SetEquals(under) && held.Refused.SetEquals(refused))
        {
            return held.Traced;
        }

        List<Vector2[]> outline = ZoneOutline.Trace(under, SubTile.PerTile);
        var traced = (outline, ZoneOutline.Fill(outline), ZoneOutline.Fill(TheRefusedPart(outline, under, refused, bank)));
        _brushfulTraced = (under, refused, bank, traced);
        return traced;
    }

    /// <summary>
    /// The part of the brush the sim refuses, as loops to fill. Over a river it refuses, that part is the river as it is drawn and not its
    /// tiles, so the red ends where the paint will.
    /// </summary>
    private List<Vector2[]> TheRefusedPart(List<Vector2[]> outline, HashSet<Vector2I> under, HashSet<Vector2I> refused, DrawnBank? bank)
    {
        var onLand = refused.Where(c => _world!.Map.TerrainAt(new SubTile(c.X, c.Y).Tile) != Terrain.Water).ToHashSet();
        if (bank is null || onLand.Count == refused.Count)
        {
            return ZoneOutline.Trace(refused, SubTile.PerTile);
        }

        HashSet<Vector2I> carried = bank.Carried(onLand).Where(under.Contains).ToHashSet();
        List<Vector2[]> no = bank.Cut(ZoneOutline.Trace(carried, SubTile.PerTile), onLand).Loops;
        no.AddRange(bank.WaterIn(outline));
        return no;
    }
}
