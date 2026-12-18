using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The apiary, its beekeeper and the bees' reach (7C, `specs/orchards-bees.md §5.6–§5.7`; Joe's calls 4 and 6, D1236): honey from a
/// beekeeper's spring and summer, and every field or orchard tile within <c>bees_reach_tiles</c> of an apiary with a beekeeper seated
/// bearing <c>bees_bonus_percent</c> more when it is reaped or picked.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>Whether the hives are tended this season — spring and summer (§5.6); in autumn and winter they are left.</summary>
    public bool HivesAreTended => Clock.Season is Season.Spring or Season.Summer;

    /// <summary>Whether this workplace is an apiary — the beekeeper's.</summary>
    public static bool IsApiary(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return workplace.Kind == JobKind.Beekeeper;
    }

    /// <summary>
    /// Whether an apiary's bees reach: standing, not fallen in, and a beekeeper seated (§5.6) — an untended stand of hives is no
    /// help to the fields. Asked of the seat, not of the day: the bees work while the keeper is a laborer in autumn too.
    /// </summary>
    public static bool ApiaryIsOpen(Workplace apiary)
    {
        ArgumentNullException.ThrowIfNull(apiary);
        return IsApiary(apiary) && !apiary.IsSite && !apiary.Closed && apiary.WorkerIds.Count > 0;
    }

    /// <summary>
    /// ⭐ Whether the bees reach this tile (§5.7): within <c>bees_reach_tiles</c> of an open apiary, centre to centre. Two apiaries add
    /// nothing more. ⭐ A question over the apiaries, not an index: nothing is derived to keep (CLAUDE.md), and the answer changes
    /// whenever a beekeeper is seated or stands down — the walk over the workplaces is the whole cost, and it is asked at a reaping.
    /// </summary>
    public bool IsBeeReached(GridPos tile)
    {
        int reach = Config.BeesReachTiles;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace apiary = Workplaces[i];
            if (!ApiaryIsOpen(apiary))
            {
                continue;
            }

            int dx = tile.X - apiary.Tile.X, dy = tile.Y - apiary.Tile.Y;
            if ((dx * dx) + (dy * dy) <= reach * reach)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A reaped or picked tile's yield with the bees' share added when they reach it (§5.7) — the yield itself otherwise.</summary>
    internal int WithTheBees(GridPos tile, int crop) =>
        crop > 0 && Config.BeesBonusPercent > 0 && IsBeeReached(tile) ? crop * (100 + Config.BeesBonusPercent) / 100 : crop;

    /// <summary>
    /// The tile's own line (§5.7): <i>"Within the bees' reach — it bears 15% more."</i> on a field or a fruit tree the bees reach;
    /// null anywhere else — the bees' share is a crop's, and open ground or a wood has none to take.
    /// </summary>
    public string? SayTheBeesAt(GridPos tile)
    {
        Terrain here = Map.TerrainAt(tile);
        bool bears = here is Terrain.Field || IsStandingCrop(here) || IsFruitTree(here);
        return bears && Config.BeesBonusPercent > 0 && IsBeeReached(tile)
            ? $"Within the bees' reach — it bears {Config.BeesBonusPercent}% more."
            : null;
    }

    /// <summary>
    /// The farm's or orchard's card line (§5.7): <i>"9 of 14 tiles are within the bees' reach — they bear 15% more"</i>, or null when
    /// none is, and for anything that is not a farmer's workplace.
    /// </summary>
    public string? SayTheBeesOn(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);
        if (farm.Kind != JobKind.Farmer || farm.IsSite)
        {
            return null;
        }

        IReadOnlyList<int> owned = Zones.WorkGroundOf(farm.Id);
        var tiles = new HashSet<GridPos>();
        int reached = 0;
        for (int t = 0; t < owned.Count; t++)
        {
            GridPos at = Zones.PositionOf(owned[t]);
            if (tiles.Add(at) && IsBeeReached(at))
            {
                reached++;
            }
        }

        if (reached == 0)
        {
            return null;
        }

        string of = reached == tiles.Count ? $"All {tiles.Count} tiles are" : $"{reached} of {tiles.Count} tiles are";
        return $"{of} within the bees' reach — they bear {Config.BeesBonusPercent}% more.";
    }

    /// <summary>
    /// The apiary's card sentence (§5.6): why its bees are idle, or what they are doing — with the reach and the number, so the card
    /// says what the bees are worth.
    /// </summary>
    public (bool Working, string Sentence) SayTheApiary(Workplace apiary)
    {
        ArgumentNullException.ThrowIfNull(apiary);
        int reach = Config.BeesReachTiles, more = Config.BeesBonusPercent;
        if (apiary.Closed)
        {
            return (false, "It has fallen in — the hives are untended until the builders mend it, and the fields bear as before.");
        }

        if (apiary.WorkerIds.Count == 0)
        {
            return (false, "No beekeeper — the hives are untended, and the fields bear as before.");
        }

        string bees = $"Fields and orchards within {reach} tiles bear {more}% more.";
        if (!HivesAreTended)
        {
            return (true, $"The hives are left for the cold months. {bees}");
        }

        return LimitIsMet(Goods.Honey)
            ? (true, $"The hives are tended, but you asked the village to keep {StockLimits.For(Goods.Honey)?.Grouped()} honey and it has "
                + $"{HeldAgainstItsLimit(Goods.Honey).Grouped()}. {bees}")
            : (true, $"The hives are tended through spring and summer. {bees}");
    }

    /// <summary>
    /// ⭐ A day's tending done (§5.6): <c>honey_per_day</c> into the apiary's store in spring and summer, under honey's limit and the
    /// store's room. The amount put in; nothing in the cold months or at a met limit.
    /// </summary>
    internal int HoneyFromADay(Workplace apiary)
    {
        ArgumentNullException.ThrowIfNull(apiary);
        if (!HivesAreTended || LimitIsMet(Goods.Honey))
        {
            return 0;
        }

        int honey = Math.Min(Config.HoneyPerDay, apiary.Store.FreeSpace);
        if (honey <= 0)
        {
            return 0;
        }

        apiary.Store.Add(Goods.Honey, honey);
        RecordFoodProduced(Goods.Honey, honey);
        if (Logs(LogLevel.Debug))
        {
            Log(LogLevel.Debug, "bees", $"{apiary.Name}: {honey} honey from a day's tending — {apiary.Store[Goods.Honey]} in its store.");
        }

        return honey;
    }
}
