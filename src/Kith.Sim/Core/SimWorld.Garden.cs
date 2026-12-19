using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ 7D — the kitchen garden (`specs/fields-garden.md §5.2`; Joe's calls 3–6, D1241: <i>all as recommended</i>). A cottage's or a
/// manor's household digs the back of its fenced yard into beds (up to <c>garden_beds</c>), grows one vegetable a year in turn, sows
/// it in spring and lifts it in autumn — a member with nothing else to do (call 4) — and carries the lift to the nearest store with
/// room (call 5). Unlifted at the frost, it is lost. Hand-watered and hand-weeded: no dry year or blight touches it.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// ⭐ Whether the village has gardens — <b>learned with the cottage</b> (§5.2): latched at the first spring a household lives in a
    /// cottage or a manor, and said once. Read by <see cref="KnowsOf(Goods)"/> for the vegetables.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>State, hashed sparsely</b> (a tag byte when true) — <see cref="BarleyLearned"/>'s shape. Saved as <c>garden_learned</c>; a
    /// save without the key reads false, and learns it at its next spring if a cottage stands.
    /// </remarks>
    public bool GardenLearned { get; internal set; }

    /// <summary>Whether this household's home grows a garden — a cottage or a manor, standing (call 3).</summary>
    public static bool HasAGardenHome(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        return household.HasHome && !household.HomeClosed
            && household.HomeKind is BuildingKind.Cottage or BuildingKind.Manor;
    }

    /// <summary>The garden's vegetables, in id order — every good whose row says <c>"garden": true</c> (data, never a typed five).</summary>
    public IReadOnlyList<Goods> GardenVegetables
    {
        get
        {
            if (_gardenVegetables is null)
            {
                var list = new List<Goods>();
                for (int id = 0; id < GoodsCatalog.Count; id++)
                {
                    if (GoodsCatalog[id] is { Garden: true })
                    {
                        list.Add((Goods)id);
                    }
                }

                _gardenVegetables = list;
            }

            return _gardenVegetables;
        }
    }

    private List<Goods>? _gardenVegetables;

    /// <summary>
    /// Spring's first day (`CropSystem`): the garden learned at the first cottage, then each garden home's beds laid out for the year
    /// — the yard's tiles off the house, furthest from it first — and its vegetable chosen, the five in turn, each household starting
    /// at its own (§5.2). A household whose home is no longer one (moved, rebuilt as a cabin, roofless) has none.
    /// </summary>
    internal void TheGardensWake()
    {
        if (GardenVegetables.Count == 0 || Config.GardenBeds <= 0)
        {
            return;
        }

        if (!GardenLearned)
        {
            Household? first = null;
            for (int i = 0; i < Households.Count && first is null; i++)
            {
                first = HasAGardenHome(Households[i]) && LivingMembersOf(Households[i]) > 0 ? Households[i] : null;
            }

            if (first is null)
            {
                return;
            }

            GardenLearned = true;
            SetTheGardensStartingLimits();
            RaiseMoment(
                "A kitchen garden",
                $"T{FamilyWords.TheFamily(first.Surname)[1..]} have dug the back of their yard into beds. A household in a cottage or a manor keeps a "
                + $"kitchen garden now — {string.Join(", ", GardenVegetables.Select(GoodsCatalog.NameOf))}, one a year — sown in spring "
                + "and lifted in autumn by whoever in the house has nothing else to do, and carried to the stores. "
                + $"{Clock.SeasonAndYear()}.",
                stops: false);
        }

        for (int i = 0; i < Households.Count; i++)
        {
            Household household = Households[i];
            if (!HasAGardenHome(household) || LivingMembersOf(household) == 0 || TheBedsOf(household) is not { Count: > 0 } beds)
            {
                household.Garden = null;
                continue;
            }

            Garden garden = household.Garden ??= new Garden();
            garden.Beds.Clear();
            garden.Beds.AddRange(beds);
            garden.Vegetable = GardenVegetables[(int)(((uint)household.Id + (uint)Clock.Year) % (uint)GardenVegetables.Count)];
            garden.Year = Clock.Year;
            garden.Sown = 0;
            garden.Ready = 0;
            garden.Lifted = 0;
            garden.Gathered = 0;
            garden.TendedBy = 0;
        }
    }

    /// <summary>The Fall turn: every sown bed is ready to lift.</summary>
    internal void TheGardensRipen()
    {
        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].Garden is Garden garden)
            {
                garden.Ready = garden.Sown;
            }
        }
    }

    /// <summary>
    /// The Winter turn: what was not lifted is lost, said once a garden, and the beds lie bare until spring — their layout and their
    /// vegetable kept for the card.
    /// </summary>
    internal void TheGardensRest()
    {
        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].Garden is not Garden garden)
            {
                continue;
            }

            int lost = garden.Ready - garden.Lifted;
            if (lost > 0)
            {
                Narrate(
                    $"The frost took {lost} {(lost == 1 ? "bed" : "beds")} of {GoodsCatalog.NameOf(garden.Vegetable)} in the "
                    + $"{Households[i].Surname} garden — nobody in the house was free to lift them. {Clock.SeasonAndYear()}.",
                    LogCategory.Season);
            }

            garden.Sown = 0;
            garden.Ready = 0;
            garden.Lifted = 0;
            garden.Gathered = 0;
            garden.TendedBy = 0;
        }
    }

    /// <summary>
    /// A household's beds (§5.2): its fenced yard's tiles the house does not stand on, furthest from the house first (ties by row,
    /// then column — the hash's order), up to <c>garden_beds</c>. Empty for a household with no yard beyond its walls.
    /// </summary>
    public List<GridPos> TheBedsOf(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        if (household.HomeTile is not GridPos at)
        {
            return new List<GridPos>();
        }

        // The house's own tiles off the plot — the shape the fence was drawn from (D388), so the yard is what the fence holds.
        IReadOnlyList<GridPos> house = PlotFor(at, household.HomeFacing, household.Id).House;
        return household.FencedTiles
            .Where(t => !house.Contains(t))
            .OrderByDescending(t => ((t.X - at.X) * (t.X - at.X)) + ((t.Y - at.Y) * (t.Y - at.Y)))
            .ThenBy(t => t.Y)
            .ThenBy(t => t.X)
            .Take(Config.GardenBeds)
            .ToList();
    }

    /// <summary>
    /// What the garden's errand wants of a member now (§5.2): the bed to sow (spring) or to lift (autumn) next, or null — nothing in
    /// season, all done, or another member already out in it. Asked as a spell of nothing-to-do begins, never per tick.
    /// </summary>
    internal GridPos? TheNextBed(Household household, Villager villager)
    {
        if (household.Garden is not Garden garden || !TheGardenIsFree(garden, villager))
        {
            return null;
        }

        return Clock.Season switch
        {
            Season.Spring when garden.Sown < garden.Beds.Count => garden.Beds[garden.Sown],
            // ⭐ A met limit leaves it in the ground, as it leaves a farm's ripe tiles (D348): a limit that stops nothing would lie.
            Season.Fall when garden.Lifted < garden.Ready && MayTake(garden.Vegetable) => garden.Beds[garden.Lifted],
            _ => null,
        };
    }

    /// <summary>Whether nobody else holds the garden's claim — the claimant gone, dead or doing something else frees it.</summary>
    private bool TheGardenIsFree(Garden garden, Villager villager)
    {
        if (garden.TendedBy == 0 || garden.TendedBy == villager.Id)
        {
            return true;
        }

        Villager? holder = FindVillager(garden.TendedBy);
        return holder is null || !holder.Alive || holder.State is not (VillagerState.WalkingToTheGarden or VillagerState.InTheGarden);
    }

    /// <summary>
    /// ⭐ The vegetables' starting limits, held back from the founding and set the day the garden is learned (§7, 7C's way).
    /// </summary>
    private void SetTheGardensStartingLimits()
    {
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (GoodsCatalog[id] is { Garden: true } row && StockLimits.For((Goods)id) is null
                && Config.StartingStockLimits.TryGetValue(row.Name, out int limit))
            {
                StockLimits.Set((Goods)id, limit);
            }
        }
    }

    /// <summary>
    /// A bed lifted (7D): the vegetable into the lifter's arms and the food ledger, and the last bed of the year said once a garden —
    /// <i>"Hester Ashford lifted the last of the Ashford garden: 48 onions this year."</i>
    /// </summary>
    internal void LiftedFromTheGarden(Household household, Villager villager, int lift)
    {
        Garden garden = household.Garden!;
        villager.Carried.Receive(garden.Vegetable, lift);
        RecordFoodProduced(garden.Vegetable, lift);
        garden.Gathered += lift;
        if (garden.Lifted >= garden.Ready)
        {
            Narrate(
                $"{villager.FullName} lifted the last of the {household.Surname} garden: {garden.Gathered} "
                + $"{GoodsCatalog.NameOf(garden.Vegetable)} this year. {Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>The home card's garden line (§4): what it grows, how far it is, and a spring gone by unsown said plainly.</summary>
    public string? GardenLineFor(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        if (household.Garden is not Garden garden)
        {
            return null;
        }

        string veg = GoodsCatalog.NameOf(garden.Vegetable);
        string beds = garden.Beds.Count == 1 ? "1 bed" : $"{garden.Beds.Count} beds";
        if (garden.Year == Clock.Year && garden.Sown == 0 && Clock.Season is Season.Summer or Season.Fall)
        {
            return $"The garden ({beds}) lies unsown this year — nobody in the house was free to dig it.";
        }

        return Clock.Season switch
        {
            Season.Spring => $"The garden: {beds} of {veg} — {garden.Sown} sown so far.",
            Season.Summer => $"The garden: {garden.Sown} of {beds} of {veg}, growing.",
            Season.Fall => garden.Lifted >= garden.Ready
                ? $"The garden: {veg} lifted — {garden.Lifted} of {beds}."
                : $"The garden: {garden.Ready - garden.Lifted} of {beds} of {veg} ready to lift.",
            _ => $"The garden: {beds}, bare for the winter.",
        };
    }
}
