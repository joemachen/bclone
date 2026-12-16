using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ 7D — rye (`specs/fields-garden.md §5.1`; Joe's calls 1 and 2, D1241: <i>all as recommended</i>). The hardy grain: learned
/// when the village's first dry year is told — the warning at the thaw, or a season sooner from a schooled reader — and the same
/// warning says so, so the answer arrives with the trouble and in time to sow it. Eaten as grain; in a dry year its tiles beyond
/// water wither at its own row's <c>withers_percent</c> on the field's own draw.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// ⭐ Whether the village has been told a dry year, and so remembers rye (7D, §5.1) — set at the telling, at either door, read by
    /// the <c>rye</c> node in Lore (<see cref="TechCondition.DryYearTold"/>) and so by <see cref="WhyCannotGrow"/>.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>State, hashed sparsely</b> (a tag byte when true) — <see cref="BarleyLearned"/>'s shape: it decides what a farm may
    /// sow. Saved as <c>rye_learned</c>; a save without the key reads false, and learns it at its next dry year's telling.
    /// </remarks>
    public bool RyeLearned { get; internal set; }

    /// <summary>
    /// The percent of a crop's ripe tiles beyond water a dry year withers — the crop row's own <c>withers_percent</c>, or the
    /// config's <c>drought_withers_percent</c> for a crop that names none (§5.1).
    /// </summary>
    public int WithersPercentOf(byte crop) => Crops[crop]?.WithersPercent ?? Config.DroughtWithersPercent;

    /// <summary>
    /// The dry year is being told (either door): latch rye, set its starting limits, and return the sentence the warning adds —
    /// once in a village's life; empty after, or when no node in this config teaches a crop at a dry year.
    /// </summary>
    private string RyeWithTheWarning()
    {
        if (RyeLearned)
        {
            return string.Empty;
        }

        RyeLearned = true;
        SetTheDryYearsStartingLimits();

        if (CropADryYearTeaches() is not CropRow rye)
        {
            return string.Empty;
        }

        var others = new List<string>();
        for (int id = 1; id < Crops.Count; id++)
        {
            if (id != rye.Id && Crops[id] is CropRow { IsTree: false } other && WhyCannotGrow(id) is null)
            {
                others.Add(other.Name);
            }
        }

        string than = others.Count == 0 ? string.Empty : $" than {string.Join(" or ", others)}";
        return $" The old farmers remember {rye.Name}: it stands a dry summer better{than} — "
            + $"{WithersPercentOf((byte)rye.Id)}% of it beyond water withers, not {Config.DroughtWithersPercent}%. "
            + $"Choose it on a farm's card for the spring's sowing.";
    }

    /// <summary>The crop the first <see cref="TechCondition.DryYearTold"/> node unlocks — rye in the shipped data — or null.</summary>
    /// <summary>Whether this crop is learned at a dry year's telling (7D) — the view latches its own flag for it, as for barley.</summary>
    public bool CropWaitsOnADryYear(int crop)
    {
        IReadOnlyList<TechNodeRow> nodes = Config.TechNodeRows;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].Condition == TechCondition.DryYearTold && nodes[i].UnlocksCrop == crop)
            {
                return true;
            }
        }

        return false;
    }

    private CropRow? CropADryYearTeaches()
    {
        IReadOnlyList<TechNodeRow> nodes = Config.TechNodeRows;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].Condition == TechCondition.DryYearTold && nodes[i].UnlocksCrop is int crop && Crops[crop] is CropRow row)
            {
                return row;
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ Rye's starting limit, held back from the founding and set the day it is learned (§7, 7C's way): a limit is state the hash
    /// mixes, so a village never told a dry year mixes no limit for a crop it cannot sow. Only a limit the player has not set.
    /// </summary>
    private void SetTheDryYearsStartingLimits()
    {
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (WaitsOnADryYearIn(Config, (Goods)id)
                && StockLimits.For((Goods)id) is null
                && GoodsCatalog[id] is GoodRow row
                && Config.StartingStockLimits.TryGetValue(row.Name, out int limit))
            {
                StockLimits.Set((Goods)id, limit);
            }
        }
    }

    /// <summary>Whether a good is a crop a dry year teaches, in this config — asked at the founding, before the catalogues stand.</summary>
    private static bool WaitsOnADryYearIn(Config.SimConfig config, Goods goods)
    {
        IReadOnlyList<TechNodeRow> nodes = config.TechNodeRows;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].Condition != TechCondition.DryYearTold || nodes[i].UnlocksCrop is not int crop)
            {
                continue;
            }

            for (int c = 0; c < config.Crops.Count; c++)
            {
                if (config.Crops[c].Id == crop && config.Crops[c].Yields == goods)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The dry-year card line's rye clause (§4.2): of the farm's tiles beyond water, how many are a crop with its own rate, and what
    /// that rate is — empty when there are none.
    /// </summary>
    private string HardierCropsBeyondWater(IReadOnlyList<int> ground)
    {
        var counts = new SortedDictionary<byte, int>();
        for (int i = 0; i < ground.Count; i++)
        {
            if (Map.Tiles[ground[i]] is not (Terrain.Sown or Terrain.Ripe))
            {
                continue;
            }

            GridPos at = Zones.PositionOf(ground[i]);
            byte crop = Map.CropAt(at);
            if (!IsWatered(at) && WithersPercentOf(crop) != Config.DroughtWithersPercent)
            {
                counts[crop] = (counts.TryGetValue(crop, out int n) ? n : 0) + 1;
            }
        }

        var clauses = new List<string>();
        foreach ((byte crop, int n) in counts)
        {
            clauses.Add($"{n} of them {Crops[crop]?.Name ?? "crop"}, of which {WithersPercentOf(crop)}% wither, not {Config.DroughtWithersPercent}%");
        }

        return clauses.Count == 0 ? string.Empty : " — " + string.Join("; ", clauses);
    }
}
