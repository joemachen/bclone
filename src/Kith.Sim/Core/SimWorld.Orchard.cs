using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ 7C — the orchard (`specs/orchards-bees.md`; Joe's six calls, D1236: <i>"All as recommended"</i>). A farmer's workplace
/// raised as an orchard: its painted ground is planted with fruit trees, a tree a tile, in a spring; each tree stands
/// <c>bears_after_years</c> before it first fruits, then is picked every autumn. Its own ground (<see cref="Terrain.Orchard"/>,
/// <see cref="Terrain.Fruiting"/>), so the field year, the dry year and blight — each a sweep of the field's values — never see it.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// ⭐ Whether the village has learned the orchard — <b>a forager's find</b> (7C, `orchards-bees.md §5.4`; Joe's call 2, D1236):
    /// set where the forage count crosses <c>orchard_unlock_forage</c> (<see cref="Foraged"/>), read by <see cref="WhyNotYet"/>,
    /// <see cref="WhyCannotGrow"/> and the <c>orchard</c> node in Lore.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>State, hashed sparsely</b> (a tag byte when true) — <see cref="BarleyLearned"/>'s shape exactly: it decides what may
    /// be built and planted. Saved as <c>orchard_learned</c>; a save without the key reads false, and learns it at its next
    /// gather if it is past the gate.
    /// </remarks>
    public bool OrchardLearned { get; internal set; }

    /// <summary>Whether this workplace is an orchard — a farmer's seat raised as one (7C, the infirmary's and the church's shape).</summary>
    public static bool IsOrchard(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return workplace.Kind == JobKind.Farmer && workplace.RaisedAs == BuildingKind.Orchard;
    }

    /// <summary>Whether this ground holds a fruit tree — standing or in fruit.</summary>
    public static bool IsFruitTree(Terrain terrain) => terrain is Terrain.Orchard or Terrain.Fruiting;

    /// <summary>Whether a farmer may take a crop off this ground now it stands — a ripe field tile or a tree in fruit.</summary>
    public static bool IsReapable(Terrain terrain) => terrain is Terrain.Ripe or Terrain.Fruiting;

    /// <summary>
    /// The orchard's line on the bar while it is unknown (§5.4) — the count and the knob, so the player sees how far.
    /// </summary>
    private string WhyNoOrchardYet() =>
        "Nobody here has planted fruit trees yet — a forager may bring home a graft from a wild tree once the village has "
        + $"gathered {Config.OrchardUnlockForage} from the wild ({FoodEverProducedOf(Goods.Produce)} so far).";

    /// <summary>
    /// The forage count has moved: the orchard learned where it crosses <c>orchard_unlock_forage</c> (§5.4) — the moment said
    /// once in a village's life, naming the forager, and the fruit's starting limits set now the fruit is known.
    /// </summary>
    private void LearnTheOrchardIfDue(int gathered, Villager? forager)
    {
        if (OrchardLearned || gathered < Config.OrchardUnlockForage)
        {
            return;
        }

        OrchardLearned = true;
        SetTheOrchardsStartingLimits();

        string who = forager is null ? "One of the village's foragers" : forager.FullName;
        LearnedByDoing(
            "A forager brought home a graft",
            $"{who} came home from the woods with a graft cut from a wild apple tree. The village can plant an orchard now — "
            + "paint its ground, and the farmers plant it in spring; the trees bear "
            + $"{TreeCropBearsAfter()} years after. And it can keep bees beside it: an apiary with a beekeeper makes honey, and fields "
            + $"and orchards within {Config.BeesReachTiles} tiles of it bear {Config.BeesBonusPercent}% more. {Clock.SeasonAndYear()}.");
    }

    /// <summary>
    /// ⭐ The orchard's starting limits — the fruit, honey and the drinks brewed from them — held back from the founding and set the
    /// day the orchard (and the apiary with it) is learned (§5.3, §7): a limit is state the hash mixes, so a village that never
    /// learns the orchard mixes no limit for a good it can never hold. Only a limit the player has not set already.
    /// </summary>
    private void SetTheOrchardsStartingLimits()
    {
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (WaitsOnTheOrchardIn(Config, (Goods)id)
                && StockLimits.For((Goods)id) is null
                && GoodsCatalog[id] is GoodRow row
                && Config.StartingStockLimits.TryGetValue(row.Name, out int limit))
            {
                StockLimits.Set((Goods)id, limit);
            }
        }
    }

    /// <summary>
    /// Whether a good is the orchard's in this config — a tree crop's fruit, the apiary's honey, or a drink brewed from either. Asked
    /// at the founding, before the catalogues stand (§7).
    /// </summary>
    private static bool WaitsOnTheOrchardIn(Config.SimConfig config, Goods goods)
    {
        if (goods == Goods.Honey)
        {
            return true;
        }

        for (int i = 0; i < config.Crops.Count; i++)
        {
            if (config.Crops[i] is { IsTree: true } crop && crop.Yields == goods)
            {
                return true;
            }
        }

        IReadOnlyList<GoodRow> goodsRows = config.GoodsCatalog;
        for (int i = 0; i < goodsRows.Count; i++)
        {
            if (goodsRows[i] is { Drink: true, BrewedFrom: { Count: > 0 } recipe } row && (Goods)row.Id == goods)
            {
                return recipe[0].Goods != goods && WaitsOnTheOrchardIn(config, recipe[0].Goods);
            }
        }

        return false;
    }

    /// <summary>Trees in fruit on an orchard's own ground — the idle note's count.</summary>
    internal int TreesInFruitOn(Workplace orchard)
    {
        int fruiting = 0;
        IReadOnlyList<int> owned = Zones.WorkGroundOf(orchard.Id);
        for (int t = 0; t < owned.Count; t++)
        {
            fruiting += Map.Tiles[owned[t]] == Terrain.Fruiting ? 1 : 0;
        }

        return fruiting;
    }

    /// <summary>The years the first tree crop waits before it bears — what the moment says (data, never a typed twenty).</summary>
    private int TreeCropBearsAfter()
    {
        for (int id = 1; id < Crops.Count; id++)
        {
            if (Crops[id] is CropRow { IsTree: true } crop)
            {
                return crop.BearsAfterYears;
            }
        }

        return 0;
    }

    /// <summary>The first tree crop the village may plant — what a new orchard grows (apples).</summary>
    internal int FirstTreeCrop()
    {
        for (int id = 1; id < Crops.Count; id++)
        {
            if (Crops[id] is CropRow { IsTree: true })
            {
                return id;
            }
        }

        return Workplace.DefaultGrows;
    }

    /// <summary>
    /// Plant a fruit tree (§5.2) — the orchard's sowing, once a tile: the ground becomes <see cref="Terrain.Orchard"/>, carrying
    /// the fruit's crop id and this year. Through <see cref="SetTerrain"/>, the one door (D85).
    /// </summary>
    internal bool PlantFruitTree(GridPos tile, int cropId)
    {
        if (!IsSowable(Map.TerrainAt(tile)) || !SetTerrain(tile, Terrain.Orchard))
        {
            return false;
        }

        Map.SetCrop(tile, (byte)cropId);
        Map.SetPlantedYear(tile, Clock.Year);
        return true;
    }

    /// <summary>The year a tree bears from — its planting year and its crop's wait — or 0 where no tree stands.</summary>
    public int BearsFromYear(GridPos tile)
    {
        int planted = Map.PlantedYearAt(tile);
        return planted == 0 || Crops[Map.CropAt(tile)] is not CropRow { IsTree: true } crop ? 0 : planted + crop.BearsAfterYears;
    }

    /// <summary>
    /// What a tree in fruit gives when picked (§5.2; Joe's call 6) — <c>fruit_yield_per_tile</c>, before the tool, the picker's
    /// vigour and the painted share. ⛔ Not <see cref="CropYield"/>: crop rotation is a field's.
    /// </summary>
    public int FruitYield() => Config.FruitYieldPerTile;

    /// <summary>
    /// ⭐ The trees bear (§5.2) — at the autumn's ripening, every standing tree old enough turns <see cref="Terrain.Fruiting"/>;
    /// each orchard whose oldest tree bears for the first time this year says so, naming the year it was planted. A sweep at the
    /// season's turn, as the field's ripening is. Returns how many trees are in fruit.
    /// </summary>
    internal int TheTreesBear()
    {
        int year = Clock.Year;
        int bearing = 0;
        for (int i = 0; i < Map.Tiles.Count; i++)
        {
            if (Map.Tiles[i] != Terrain.Orchard)
            {
                continue;
            }

            GridPos at = Zones.PositionOf(i);
            int from = BearsFromYear(at);
            if (from != 0 && year >= from)
            {
                SetTerrain(at, Terrain.Fruiting);
                bearing++;
            }
        }

        if (bearing == 0)
        {
            return 0;
        }

        SayTheFirstFruit(year);
        Narrate(
            $"The orchards are in fruit — {bearing} {(bearing == 1 ? "tree" : "trees")} ready to pick. {Clock.SeasonAndYear()}.",
            LogCategory.Season);
        return bearing;
    }

    /// <summary>
    /// The first fruit (§4.5) — an orchard whose oldest tree bears this year for the first time. Derived from the trees' own
    /// years, so nothing is kept to remember it: the oldest tree's first year is this one exactly.
    /// </summary>
    private void SayTheFirstFruit(int year)
    {
        for (int w = 0; w < Workplaces.Count; w++)
        {
            Workplace orchard = Workplaces[w];
            if (!IsOrchard(orchard) || orchard.IsSite)
            {
                continue;
            }

            int earliest = 0;
            byte crop = 0;
            IReadOnlyList<int> owned = Zones.WorkGroundOf(orchard.Id);
            for (int t = 0; t < owned.Count; t++)
            {
                GridPos at = Zones.PositionOf(owned[t]);
                int planted = Map.PlantedYearAt(at);
                if (planted != 0 && (earliest == 0 || planted < earliest))
                {
                    earliest = planted;
                    crop = Map.CropAt(at);
                }
            }

            if (earliest != 0 && Crops[crop] is CropRow { IsTree: true } row && earliest + row.BearsAfterYears == year)
            {
                int ago = year - earliest;
                RaiseMoment(
                    $"{Capitalised(orchard.Name)} bears its first {row.Name}",
                    $"{Capitalised(orchard.Name)} bears its first {row.Name} — planted in Year {earliest}, "
                    + $"{(ago == 1 ? "a year" : $"{ago} years")} ago. "
                    + $"{Clock.SeasonAndYear()}.");
            }
        }
    }

    /// <summary>
    /// Winter: fruit nobody picked falls (§5.2) — each tree in fruit back to standing, the tree untouched; one line. Returns how
    /// many trees' fruit fell.
    /// </summary>
    internal int TheFruitFalls()
    {
        int fell = 0;
        for (int i = 0; i < Map.Tiles.Count; i++)
        {
            if (Map.Tiles[i] == Terrain.Fruiting)
            {
                SetTerrain(Zones.PositionOf(i), Terrain.Orchard);
                fell++;
            }
        }

        if (fell > 0)
        {
            Narrate(
                $"The fruit of {fell} {(fell == 1 ? "tree" : "trees")} fell unpicked. {Clock.SeasonAndYear()}.",
                LogCategory.Season);
        }

        return fell;
    }

    /// <summary>The tile a farmer of an orchard works next — ground to plant in spring, a tree in fruit in autumn — or null.</summary>
    /// <remarks>
    /// ⭐ <see cref="NextFieldToWork"/>'s shape, nearest first off the one cost field, and ⛔ <b>no sowing cap</b>: a field is
    /// sown each spring and the cap is what an autumn can reap; a tree is planted once, so all the ground the hands can reach.
    /// </remarks>
    private GridPos? NextTreeToWork(GridPos from, IReadOnlyList<int> owned)
    {
        bool planting = SeasonRules.IsSowing(Clock.Season);
        bool picking = MayReapToday();
        if (!planting && !picking)
        {
            return null;
        }

        var limits = new ReapLimits(this);
        GridPos? best = null;
        int bestCost = int.MaxValue;
        for (int i = 0; i < owned.Count; i++)
        {
            GridPos at = Zones.PositionOf(owned[i]);
            Terrain here = Map.TerrainAt(at);
            bool wanted = planting
                ? IsSowable(here) && !SomethingStandsAt(at)
                : here == Terrain.Fruiting && limits.May(Map.CropAt(at));
            if (!wanted)
            {
                continue;
            }

            int cost = TravelCost.Cost(from, at);
            if (cost < bestCost)
            {
                best = at;
                bestCost = cost;
            }
        }

        return best;
    }

    /// <summary>
    /// The orchard's trees, by fruit and year, for its card (§4.2) — <i>"12 apple trees planted in Year 26 — they bear from Year
    /// 46, in 9 years"</i>; one line a fruit, the earliest planting's year; null when nothing is planted. A walk of its own ground:
    /// ask it when the ground or the year has moved, not every frame.
    /// </summary>
    public string? SayTheTrees(Workplace orchard)
    {
        ArgumentNullException.ThrowIfNull(orchard);

        var counts = new int[Crops.Count];
        var earliest = new int[Crops.Count];
        var latest = new int[Crops.Count];
        IReadOnlyList<int> owned = Zones.WorkGroundOf(orchard.Id);
        for (int t = 0; t < owned.Count; t++)
        {
            GridPos at = Zones.PositionOf(owned[t]);
            int planted = Map.PlantedYearAt(at);
            byte crop = Map.CropAt(at);
            if (planted == 0 || crop >= counts.Length)
            {
                continue;
            }

            counts[crop]++;
            earliest[crop] = earliest[crop] == 0 ? planted : Math.Min(earliest[crop], planted);
            latest[crop] = Math.Max(latest[crop], planted);
        }

        var lines = new List<string>();
        for (int id = 1; id < counts.Length; id++)
        {
            if (counts[id] == 0 || Crops[id] is not CropRow { IsTree: true } row)
            {
                continue;
            }

            string tree = $"{counts[id]} {TreeWord(row, counts[id])}";
            string planted = earliest[id] == latest[id]
                ? $"planted in Year {earliest[id]}"
                : $"planted from Year {earliest[id]} to Year {latest[id]}";
            int bears = earliest[id] + row.BearsAfterYears;
            int wait = bears - Clock.Year;
            string when = wait > 0
                ? $"{(counts[id] == 1 ? "it bears" : "they bear")} from Year {bears}, in {wait} {(wait == 1 ? "year" : "years")}"
                : $"{(counts[id] == 1 ? "it has" : "they have")} borne since Year {bears}";
            lines.Add($"{tree} {planted} — {when}.");
        }

        return lines.Count == 0 ? null : string.Join(" ", lines);
    }

    /// <summary>"apple tree" / "apple trees" from the crop's own word — the row names the fruit, the tree is said here.</summary>
    internal static string TreeWord(CropRow crop, int count)
    {
        ArgumentNullException.ThrowIfNull(crop);
        string name = crop.Name;
        string singular = name.EndsWith("ies", StringComparison.Ordinal) ? name[..^3] + "y"
            : name.EndsWith('s') ? name[..^1] : name;
        return count == 1 ? $"{singular} tree" : $"{singular} trees";
    }

    /// <summary>
    /// The tree's own sentence (§4.4) — <i>"An apple tree, planted in Year 26 — it bears from Year 46."</i> — or null where no
    /// tree stands. Read by the tile's description in the view.
    /// </summary>
    public string? SayTheTree(GridPos tile)
    {
        Terrain here = Map.TerrainAt(tile);
        if (!IsFruitTree(here) || Crops[Map.CropAt(tile)] is not CropRow { IsTree: true } crop)
        {
            return null;
        }

        string tree = TreeWord(crop, 1);
        string article = "aeiou".Contains(tree[0], StringComparison.Ordinal) ? "An" : "A";
        int planted = Map.PlantedYearAt(tile);
        int bears = BearsFromYear(tile);
        string when = here == Terrain.Fruiting
            ? $"in fruit — ready to pick"
            : bears > Clock.Year ? $"it bears from Year {bears}" : "it bears each autumn";
        return $"{article} {tree}, planted in Year {planted} — {when}.";
    }

    /// <summary>
    /// The trees a stroke of the brush took back (§9) — said once a stroke by the view: <i>"3 apple trees grubbed up at Orchard 1
    /// — planted in Year 26."</i> A count and the earliest year.
    /// </summary>
    public string SayGrubbedUp(Workplace orchard, int trees, int crop, int plantedYear)
    {
        ArgumentNullException.ThrowIfNull(orchard);
        string treeWord = Crops[crop] is CropRow row ? TreeWord(row, trees) : trees == 1 ? "fruit tree" : "fruit trees";
        return $"{trees} {treeWord} grubbed up at {orchard.Name} — planted in Year {plantedYear}.";
    }
}
