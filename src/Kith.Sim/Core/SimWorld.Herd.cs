using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The herd lives (D592) and is kept (D593) — on a barn, once a day; `specs/livestock.md §0` and §0.1.
/// </summary>
/// <remarks>
/// <para>
/// <b>The woodpile's shape a second time</b> (`livestock.md §3`, D53): grazing is free spring to autumn; winter is not,
/// and the honest answer to <i>"why did the cattle die?"</i> is <b>the hay chain failed</b> — one beast for each winter
/// day there is too little hay <i>put out on the pasture</i> (Joe, D60: <i>the herd starves</i>). Since D593 the herd
/// eats only what a herdsman has carried out (<see cref="Workplace.HayPutOut"/>), so <i>nobody fed it out</i> is as
/// true a failure as <i>the barn ran dry</i>.
/// </para>
/// <para>
/// ⭐ <b>Once a day, never per tick</b>, on the day's first tick (the hearth's beat). The pasture is read from
/// <c>ZoneMap.WorkGroundTiles</c>, a count kept where the paint changes — never a walk of the ground (CLAUDE.md).
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>
    /// ⭐ The kind of animal a barn keeps (W10, `warm-clothing.md §5.1`): its pick, and cattle for a barn never picked —
    /// every herd before W10. <b>Every herd number is read off this row</b>, so a third kind (7F) is a row, not a system.
    /// Null only when the config has no animals at all.
    /// </summary>
    public AnimalRow? AnimalOf(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        int id = barn.HerdKind ?? 0;
        return id >= 0 && id < Config.Animals.Count ? Config.Animals[id] : null;
    }

    /// <summary>
    /// Pick the kind a barn keeps (W10, a player input on the barn's card). ⛔ Refused while it holds head of another kind
    /// — a barn keeps one kind, and a second kind wants a second barn (`warm-clothing.md` call 3). Null unpicks an empty
    /// barn. A change clears the growth toward the next head, which was the old kind's.
    /// </summary>
    public PlacementVerdict SetHerdKind(Workplace barn, int? kind)
    {
        ArgumentNullException.ThrowIfNull(barn);
        if (barn.Kind != JobKind.Herdsman)
        {
            return PlacementVerdict.No("Only a barn keeps a herd.");
        }

        if (kind is int wanted && (wanted < 0 || wanted >= Config.Animals.Count))
        {
            return PlacementVerdict.No("The village knows no such animal.");
        }

        if ((kind ?? 0) != (barn.HerdKind ?? 0) && barn.HerdHead > 0 && AnimalOf(barn) is AnimalRow keeps)
        {
            return PlacementVerdict.No(
                $"{barn.Name} keeps {keeps.Plural} — a barn keeps one kind, so it can change only once its herd is gone. "
                + "Raise a second barn for another.");
        }

        if (barn.HerdKind != kind)
        {
            barn.HerdKind = kind;
            barn.HerdGrowth = 0;
        }

        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// ⭐ Whether a barn asks the boats for its kind (W10, `warm-clothing.md §5.2`, call 2): a standing, open barn with its kind
    /// picked, its fence up, room on its pasture, and the ask not switched off. An unpicked barn asks for nothing — the
    /// player has not said what it keeps.
    /// </summary>
    public bool AsksTheBoats(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return barn is { Kind: JobKind.Herdsman, IsSite: false, Closed: false, FenceStands: true, HerdKind: not null, NotAskingTheBoats: false }
            && PastureFor(barn) > barn.HerdHead;
    }

    /// <summary>Switch a barn's ask on or off (W10, a player input on its card). Refused on anything but a barn.</summary>
    public PlacementVerdict SetAskTheBoats(Workplace barn, bool ask)
    {
        ArgumentNullException.ThrowIfNull(barn);
        if (barn.Kind != JobKind.Herdsman)
        {
            return PlacementVerdict.No("Only a barn asks the boats for beasts.");
        }

        barn.NotAskingTheBoats = !ask;
        return PlacementVerdict.Fine;
    }

    /// <summary>How many head a barn's pasture holds: its painted tiles over the tiles a head of its kind grazes.</summary>
    public int PastureFor(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return AnimalOf(barn) is AnimalRow animal ? Zones.WorkGroundTiles(barn.Id) / animal.PastureTilesPerHead : 0;
    }

    /// <summary>The store a barn keeps its hay in — the barn's own building, on its own tile.</summary>
    public StoreBuilding? BarnStoreOf(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return StoreAt(barn.Tile) is { Kind: StoreKind.Barn } store ? store : null;
    }

    /// <summary>The hay a barn should hold by winter: its pasture's full herd's winter, with the larder's margin.</summary>
    public int WinterHayWanted(Workplace barn) =>
        AnimalOf(barn) is AnimalRow animal ? PastureFor(barn) * VillageEconomy.HayOneHeadEatsAWinter(Config, animal) : 0;

    /// <summary>The hay a barn holds — in its store and already put out on the pasture.</summary>
    public int HayHeldFor(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return (BarnStoreOf(barn)?.Store[Goods.Hay] ?? 0) + barn.HayPutOut;
    }

    /// <summary>
    /// Whether the barn's winter hay is short and pasture is left to go over this year — the quota's question, with no
    /// walk of the ground (it is asked every tick; the tile itself is found when the herdsman decides).
    /// </summary>
    public bool HayIsShort(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return !Clock.IsWinter && barn.HerdHead > 0 && HayHeldFor(barn) < WinterHayWanted(barn) && !MayNotStore(barn)
            && barn.HayCutThisYear < Zones.WorkGroundTiles(barn.Id);
    }

    /// <summary>
    /// The next pasture tile to cut this year, or null when the herd's winter is in or the pasture has been gone over —
    /// the pasture's own order and a cursor (<see cref="Workplace.HayCutThisYear"/>), never a per-tile memory (D593).
    /// </summary>
    /// <remarks>
    /// ⚠️ A tile painted once may since stand under a house, or lie where nobody can walk: it is passed over, never
    /// walked at for ever (a herdsman stalled a whole autumn on one such tile before this, D593).
    /// </remarks>
    public GridPos? NextPastureToCut(Workplace barn)
    {
        if (!HayIsShort(barn))
        {
            return null;
        }

        IReadOnlyList<int> owned = Zones.WorkGroundOf(barn.Id);
        for (int i = barn.HayCutThisYear; i < owned.Count; i++)
        {
            GridPos tile = Zones.PositionOf(owned[i]);
            if (IsWorkablePasture(tile))
            {
                return tile;
            }
        }

        return null;
    }

    /// <summary>Move the cursor past the tile just cut — whatever unworkable tiles lay between (D593).</summary>
    internal void PassTheCutTile(Workplace barn, GridPos cut)
    {
        IReadOnlyList<int> owned = Zones.WorkGroundOf(barn.Id);
        for (int i = barn.HayCutThisYear; i < owned.Count; i++)
        {
            if (Zones.PositionOf(owned[i]) == cut)
            {
                barn.HayCutThisYear = i + 1;
                return;
            }
        }

        barn.HayCutThisYear++;
    }

    /// <summary>Grass or wood, nothing standing on it, and the village can walk there.</summary>
    private bool IsWorkablePasture(GridPos tile) =>
        Map.TerrainAt(tile) is Terrain.Grass or Terrain.Forest or Terrain.Sapling
        && !StandsOn(tile)
        && TravelCost.CanReach(FirstHomeOrFoundingSite(), tile);

    /// <summary>Whether the barn's store has no room left for another armful (or no store at all).</summary>
    private bool MayNotStore(Workplace barn) =>
        BarnStoreOf(barn) is not StoreBuilding store || store.Store.Held + Config.CarryCapacity > store.Store.Capacity;

    /// <summary>
    /// Where a herdsman puts the hay out: the workable pasture tile nearest the barn (D623), a tie to the pasture's own order.
    /// </summary>
    /// <remarks>
    /// ⛔ It was the pasture's FIRST workable tile, in map order — its top row, wherever that lay. Since doors the
    /// herdsman's winter round starts and ends at his own house's door (`doors.md §4.4`), and the lap out to the top row and
    /// home to warm was long enough that the hay out ran dry behind him: six head into winter, none out
    /// (`AHerdsmanFeedsTheHerdThroughWinter`; six before doors). The barn has no door (D624), so the nearest is by the walk's
    /// ruler from its middle; sorted once and asked in that order, so the cost field is asked of the first few tiles, not of
    /// the whole pasture.
    /// </remarks>
    public GridPos? WhereTheHayGoesOut(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        IReadOnlyList<int> owned = Zones.WorkGroundOf(barn.Id);
        var nearest = new List<(int Distance, int Order)>(owned.Count);
        for (int i = 0; i < owned.Count; i++)
        {
            nearest.Add((barn.Tile.ManhattanDistanceTo(Zones.PositionOf(owned[i])), i));
        }

        nearest.Sort();
        for (int i = 0; i < nearest.Count; i++)
        {
            GridPos tile = Zones.PositionOf(owned[nearest[i].Order]);
            if (IsWorkablePasture(tile))
            {
                return tile;
            }
        }

        return null;
    }

    /// <summary>Whether any pasture tile is workable — <see cref="WhereTheHayGoesOut"/>'s question without its sort, for the per-tick ask.</summary>
    private bool AnyPastureToFeedOn(Workplace barn)
    {
        IReadOnlyList<int> owned = Zones.WorkGroundOf(barn.Id);
        for (int i = 0; i < owned.Count; i++)
        {
            if (IsWorkablePasture(Zones.PositionOf(owned[i])))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether the herd needs hay carried out: winter — or its last <c>hay_feed_ahead_days</c> of autumn, so the herd does
    /// not meet the first frost with nothing out — a herd, less than that many days of it on the pasture, and hay in the
    /// barn to carry.
    /// </summary>
    public bool HerdWantsFeeding(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        bool feedingTime = Clock.IsWinter
            || (Clock.Season == Season.Fall && Clock.DayOfSeason > Config.DaysPerSeason - Config.HayFeedAheadDays);
        if (!feedingTime || barn.HerdHead <= 0 || AnimalOf(barn) is not AnimalRow animal || !AnyPastureToFeedOn(barn))
        {
            return false;
        }

        int ahead = barn.HerdHead * animal.HayPerHeadPerWinterDay * Config.HayFeedAheadDays;
        return barn.HayPutOut < ahead && (BarnStoreOf(barn)?.Store[Goods.Hay] ?? 0) > 0;
    }

    /// <summary>Whether a beast born to a full pasture is waiting to be culled.</summary>
    public bool CullIsOwed(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return barn.HerdHead > PastureFor(barn);
    }

    /// <summary>
    /// ⭐ Whether a barn's flock is owed its shearing (W10, `warm-clothing.md §5.3`): summer, a kind that gives a fleece, and fewer
    /// head shorn this year than stand — a lamb born after the shearing began is shorn too, while summer lasts.
    /// </summary>
    public bool ShearIsOwed(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return Clock.Season == Season.Summer && barn.HerdHead > barn.ShornThisYear
            && AnimalOf(barn) is { FleecePerHead: > 0 };
    }

    /// <summary>A head shorn at the barn (W10): its fleece into the barn's buffer, carried away as the cull's leather is.</summary>
    internal bool ShearAHead(Workplace barn)
    {
        if (!ShearIsOwed(barn) || AnimalOf(barn) is not AnimalRow animal)
        {
            return false;
        }

        barn.ShornThisYear++;
        barn.Store.Add(Goods.Wool, animal.FleecePerHead);
        HeldWool(animal.FleecePerHead);
        if (barn.ShornThisYear == barn.HerdHead)
        {
            Narrate($"The {animal.Plural} at {barn.Name} are shorn — {barn.ShornThisYear} fleeces this summer. {Clock.SeasonAndYear()}.");
        }

        return true;
    }

    /// <summary>A day's grazing, feeding, growth and starvation for every herd — on the day's first tick only.</summary>
    internal void TendTheHerds()
    {
        if (Config.Animals.Count == 0 || Tick % (ulong)Config.TicksPerDay != 0UL)
        {
            return;
        }

        bool winter = Clock.IsWinter;
        bool newYear = Clock.Season == Season.Spring && Clock.DayOfSeason == 1;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace barn = Workplaces[i];
            if (barn.Kind != JobKind.Herdsman || barn.IsSite)
            {
                continue;
            }

            // The grass comes back with the year: every tile may be cut again.
            if (newYear)
            {
                barn.HayCutThisYear = 0;
                barn.ShornThisYear = 0;
            }

            // ⭐ The summer gone with the flock unshorn (W10, §5.3): that year's fleeces are lost, and said — no beast dies of it.
            if (Clock.Season == Season.Fall && Clock.DayOfSeason == 1 && barn.HerdHead > barn.ShornThisYear
                && AnimalOf(barn) is { FleecePerHead: > 0 } flock)
            {
                Narrate(barn.ShornThisYear == 0
                    ? $"Nobody sheared the {flock.Plural} at {barn.Name} this summer — no wool from them this year. {Clock.SeasonAndYear()}."
                    : $"{barn.HerdHead - barn.ShornThisYear} of the {flock.Plural} at {barn.Name} went unshorn this summer. {Clock.SeasonAndYear()}.");
            }

            if (barn.HerdHead <= 0 || AnimalOf(barn) is not AnimalRow animal)
            {
                continue;
            }

            if (winter)
            {
                FeedTheHerd(barn, animal);
            }
            else
            {
                GrazeAndGrow(barn, animal);
            }
        }
    }

    /// <summary>
    /// A winter day: the herd eats the hay put out on its pasture — a kept herd the rest from the barn (D647) — and if
    /// there is too little a beast is lost.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>The barn's hay is the herdsman's slack, not a replacement for him</b> (`livestock.md §0.3`, Joe: <i>"Barn
    /// feeds them"</i>). D646 read every death in a posed village: each had hay in the barn and a herdsman seated, out on
    /// some other errand longer than the feed window. With somebody seated the herd makes up the day from the barn, and
    /// the log says nobody carried it out. With nobody seated D593 stands, the same seat as <see cref="GrazeAndGrow"/>'s.
    /// </remarks>
    private void FeedTheHerd(Workplace barn, AnimalRow animal)
    {
        int wanted = barn.HerdHead * animal.HayPerHeadPerWinterDay;
        if (barn.HayPutOut >= wanted)
        {
            barn.HayPutOut -= wanted;
            return;
        }

        StoreBuilding? store = BarnStoreOf(barn);
        if (barn.WorkerIds.Count > 0 && store is not null)
        {
            int owed = wanted - barn.HayPutOut;
            barn.HayPutOut = 0;
            if (store.Store.TryTake(Goods.Hay, owed))
            {
                Narrate(
                    $"The {animal.Plural} at {barn.Name} ate from the barn — nobody had carried hay out. {Clock.SeasonAndYear()}.");
                return;
            }

            // Not enough to make up the day: they eat every straw there is, and a beast starves all the same.
            store.Store.TakeAll(Goods.Hay);
        }

        bool inTheBarn = (store?.Store[Goods.Hay] ?? 0) > 0;
        barn.HayPutOut = 0;
        barn.HerdHead--;
        Narrate(
            inTheBarn
                ? $"One of the {animal.Plural} at {barn.Name} starved with hay still in the barn — nobody carried it out. "
                    + $"{barn.HerdHead} left. {Clock.SeasonAndYear()}."
                : $"One of the {animal.Plural} at {barn.Name} starved — the barn ran out of hay. "
                    + $"{barn.HerdHead} left. {Clock.SeasonAndYear()}.",
            LogCategory.Warning);
    }

    /// <summary>
    /// A grazing day: the herd grows by its head count, a beast for every <c>head_days_per_birth</c>, while the pasture
    /// has room — and one more beyond it, which waits for a herdsman to cull it (D593). With nobody seated at the barn,
    /// a herd larger than its pasture loses its extra to the overgrazed ground, a beast a day and no yield.
    /// </summary>
    private void GrazeAndGrow(Workplace barn, AnimalRow animal)
    {
        int pasture = PastureFor(barn);
        if (barn.HerdHead > pasture && barn.WorkerIds.Count == 0)
        {
            barn.HerdHead--;
            Narrate(
                $"One of the {animal.Plural} at {barn.Name} starved on overgrazed ground — nobody is keeping the herd. "
                + $"{barn.HerdHead} left. {Clock.SeasonAndYear()}.",
                LogCategory.Warning);
            return;
        }

        barn.HerdGrowth += barn.HerdHead;
        while (barn.HerdGrowth >= animal.HeadDaysPerBirth)
        {
            if (barn.HerdHead > pasture)
            {
                // A cull is already owed: the next calf waits on it.
                barn.HerdGrowth = animal.HeadDaysPerBirth;
                return;
            }

            barn.HerdGrowth -= animal.HeadDaysPerBirth;
            barn.HerdHead++;
        }
    }

    /// <summary>
    /// The herdsman's cull at the barn (D593): one beast above the pasture into meat and leather in the barn's buffer —
    /// the laborers carry it away as any buffer's. False when no cull is owed.
    /// </summary>
    internal bool CullABeast(Workplace barn)
    {
        if (!CullIsOwed(barn) || AnimalOf(barn) is not AnimalRow animal)
        {
            return false;
        }

        barn.HerdHead--;
        barn.Store.Add(Goods.Meat, animal.MeatPerHead);
        barn.Store.Add(Goods.Leather, animal.LeatherPerHead);
        HeldLeather(animal.LeatherPerHead);
        if (animal.FleeceOnCull > 0)
        {
            barn.Store.Add(Goods.Wool, animal.FleeceOnCull);
            HeldWool(animal.FleeceOnCull);
        }

        RecordFoodProduced(Goods.Meat, animal.MeatPerHead);
        return true;
    }
}
