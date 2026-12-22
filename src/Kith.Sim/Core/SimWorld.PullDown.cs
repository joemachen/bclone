using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The word before pulling down an orchard or a farm (`pull-down-word.md`, D1240; Joe: <i>"pulling down an orchard: needs a
/// warning - so do fields."</i>) — what the farm's ground loses when it comes down, read before the mark.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// What pulling down the farm or orchard standing on <paramref name="tile"/> loses (§2) — <i>"Its 24 apple trees are grubbed
    /// up with it, planted in Year 26 and bearing since Year 46. New trees take 20 years to bear."</i>, <i>"Its field goes back to
    /// grass with it: 18 tiles of wheat standing, not yet reaped."</i> — or null, and the view asks nothing: no farmer's workplace
    /// stands there, it is already coming down, it is kept (D1179), or its ground holds no tree, crop or furrow.
    /// </summary>
    /// <remarks>
    /// Counts what <see cref="AfterTakingGround"/> takes when the builder finishes — D350's un-plough, read before it runs. A walk
    /// of the farm's own ground, asked once a click; nothing is changed, saved or hashed.
    /// </remarks>
    public string? WhatPullingDownLoses(GridPos tile)
    {
        // ⭐ A barn or a holding pen whose beasts some have nowhere to go (`holding-pen.md §5.5`, call 6).
        if (DemolitionSiteAt(tile) is null && WhatPullingDownLosesOfTheBeasts(tile) is string beasts)
        {
            return beasts;
        }

        if (StandingWorkplaceCovering(tile) is not Workplace farm || farm.Kind != JobKind.Farmer
            || DemolitionSiteAt(tile) is not null || WhyItIsKept(farm) is not null)
        {
            return null;
        }

        var trees = new int[Crops.Count];
        var standing = new int[Crops.Count];
        int earliest = 0;
        int latest = 0;
        int firstBears = 0;
        int ploughed = 0;
        IReadOnlyList<int> held = Zones.WorkGroundOf(farm.Id);
        for (int i = 0; i < held.Count; i++)
        {
            GridPos at = Zones.PositionOf(held[i]);
            Terrain ground = Map.TerrainAt(at);
            byte crop = Map.CropAt(at);
            if (IsFruitTree(ground) && crop < trees.Length && Crops[crop] is CropRow { IsTree: true })
            {
                trees[crop]++;
                int planted = Map.PlantedYearAt(at);
                earliest = earliest == 0 ? planted : Math.Min(earliest, planted);
                latest = Math.Max(latest, planted);
                int bears = BearsFromYear(at);
                firstBears = firstBears == 0 ? bears : Math.Min(firstBears, bears);
            }
            else if (IsStandingCrop(ground) && crop < standing.Length && Crops[crop] is CropRow)
            {
                standing[crop]++;
            }
            else if (ground == Terrain.Field)
            {
                ploughed++;
            }
        }

        return SayTheTreesLost(trees, earliest, latest, firstBears) ?? SayTheFieldLost(standing, ploughed);
    }

    /// <summary>The orchard's sentence (§1 call 1), or null when no tree stands on its ground.</summary>
    private string? SayTheTreesLost(int[] trees, int earliest, int latest, int firstBears)
    {
        var named = new List<string>();
        int wait = 0;
        for (int id = 1; id < trees.Length; id++)
        {
            if (trees[id] > 0 && Crops[id] is CropRow row)
            {
                named.Add($"{trees[id]} {TreeWord(row, trees[id])}");
                wait = wait == 0 ? row.BearsAfterYears : wait;
            }
        }

        if (named.Count == 0)
        {
            return null;
        }

        int count = trees.Sum();
        string planted = earliest == latest ? $"planted in Year {earliest}" : $"planted from Year {earliest} to Year {latest}";
        string bearing = firstBears <= Clock.Year ? $"bearing since Year {firstBears}" : $"bearing from Year {firstBears}";
        return $"Its {JoinedWithAnd(named)} {(count == 1 ? "is" : "are")} grubbed up with it, {planted} and {bearing}. "
            + $"New trees take {wait} {(wait == 1 ? "year" : "years")} to bear.";
    }

    /// <summary>The farm's sentence (§1 call 1), or null when its ground holds neither a crop nor a furrow.</summary>
    private string? SayTheFieldLost(int[] standing, int ploughed)
    {
        var crops = new List<string>();
        int tiles = 0;
        for (int id = 1; id < standing.Length; id++)
        {
            if (standing[id] > 0 && Crops[id] is CropRow row)
            {
                // The first crop carries "tiles of"; the rest say only "of": "12 tiles of wheat and 6 of barley".
                string unit = crops.Count == 0 ? (standing[id] == 1 ? " tile" : " tiles") : string.Empty;
                crops.Add($"{standing[id]}{unit} of {row.Name}");
                tiles += standing[id];
            }
        }

        if (tiles == 0 && ploughed == 0)
        {
            return null;
        }

        string lost = tiles == 0
            ? $"{ploughed} ploughed {(ploughed == 1 ? "tile" : "tiles")}"
            : $"{JoinedWithAnd(crops)} standing, not yet reaped{(ploughed == 0 ? string.Empty : $", and {ploughed} more ploughed")}";
        return $"Its field goes back to grass with it: {lost}.";
    }

    private static string JoinedWithAnd(List<string> parts) =>
        parts.Count == 1 ? parts[0] : $"{string.Join(", ", parts.Take(parts.Count - 1))} and {parts[^1]}";
}
