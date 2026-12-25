using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

/// <summary>
/// ⭐ THE HERBALIST'S YEAR (W6 piece 2, `specs/health.md §6.2–6.3`; Joe's calls 7, 8 and 10, D954): herbs carried home first;
/// then a remedy made while the hut has herbs and the shelf room; then, spring to autumn, herbs gathered in the woods of the
/// hut's ring while under their limit; otherwise a laborer between (the groundskeeper's shape, D915). The tending comes first
/// of all in winter (step 4).
/// </summary>
public sealed partial class BehaviorSystem
{
    /// <summary>What a herbalist helping out says on their card: why they are not at the hut.</summary>
    internal const string NothingForTheHerbalist =
        "The shelf is stocked and the herbs are in — helping out until the hut wants them again.";

    /// <summary>The herbalist's day — true when it found them something of the hut's to do; otherwise false, touching nothing.</summary>
    private static bool KeepTheHerbs(SimWorld world, Villager villager, Workplace hut)
    {
        // ⭐ At an infirmary, its own beds before anything (W6 piece 3, `health.md §7.1`): several at once, no walk.
        if (TendTheBeds(world, villager, hut))
        {
            return true;
        }

        // ⭐ The fevered first, in any season (step 4): the one already chosen, or the next. ⭐ Not from an infirmary (Joe's call 11,
        // D987): the hut keeps the visits; the infirmary keeps its beds.
        bool infirmary = SimWorld.IsAnInfirmary(hut);
        if (!infirmary && TendTheSick(world, villager, hut))
        {
            return true;
        }

        // Herbs in hand — or a remedy nobody needed after all — go to the shelf before anything else.
        if (villager.Carried[Goods.Herbs] > 0 || villager.Carried[Goods.Remedy] > 0)
        {
            villager.WorkNote = string.Empty;
            if (villager.Tile == hut.Tile)
            {
                PutTheHerbsAway(villager, hut);
            }
            else
            {
                villager.State = VillagerState.CarryingHerbs;
                Travel(world, villager, hut.Position, VillagerState.CarryingHerbs);
                return true;
            }
        }

        // ⭐ Herbs or a remedy lying on the ground, to the hut (D1161, Joe's Willowdale note 12): no store building takes either, so the
        // tidy errand passes them by, and his ten lay by warehouse 1 for forty years, counted against his limit with none on the shelf.
        if (!infirmary && world.AHeapForTheHut(hut) is GroundStack heap)
        {
            villager.WorkNote = string.Empty;
            villager.ErrandX = heap.Position.X;
            villager.ErrandY = heap.Position.Y;
            villager.State = VillagerState.FetchingHerbsOffTheGround;
            if (villager.Tile == heap.Position)
            {
                TakeUpTheHeap(world, villager, hut);
            }
            else
            {
                Travel(world, villager, heap.Position, VillagerState.FetchingHerbsOffTheGround);
            }

            return true;
        }

        // ⭐ An infirmary gathers and makes nothing (call 11, D987): it is stocked from a hut — a remedy a bed, half the hut's at most.
        if (infirmary && world.AHutToStock(hut) is Workplace supplier)
        {
            villager.WorkNote = string.Empty;
            villager.ErrandX = supplier.Tile.X;
            villager.ErrandY = supplier.Tile.Y;
            villager.State = VillagerState.StockingTheBeds;
            if (villager.Tile == supplier.Tile)
            {
                TakeRemediesForTheBeds(world, villager, hut, supplier);
            }
            else
            {
                Travel(world, villager, supplier.Position, VillagerState.StockingTheBeds);
            }

            return true;
        }

        // A remedy, while the hut has herbs for one and the shelf room (W1's row, kept at the hut).
        if (!infirmary && world.WhyTheBatchWaits(hut) is null)
        {
            villager.WorkNote = string.Empty;
            world.SetBatchOf(villager, JobKind.Herbalist);
            if (villager.Tile == hut.Tile)
            {
                BeginBatches(world, villager);
            }
            else
            {
                villager.State = VillagerState.TravelingToABatch;
                Travel(world, villager, hut.Position, VillagerState.WorkingABatch);
            }

            return true;
        }

        // Herbs, spring to autumn, while the village wants more and the ring has woods to give them.
        if (!infirmary && SeasonRules.IsGatherable(world.Clock.Season) && !world.LimitIsMet(Goods.Herbs) && world.HerbsAGatherAt(hut) > 0)
        {
            villager.WorkNote = string.Empty;
            GridPos patch = world.AGatheringTileFor(hut, villager);
            villager.ErrandX = patch.X;
            villager.ErrandY = patch.Y;
            if (villager.Tile == patch)
            {
                BeginGatheringHerbs(world, villager);
            }
            else
            {
                villager.State = VillagerState.WalkingToTheHerbs;
                if (patch == hut.Tile)
                {
                    Travel(world, villager, hut.Position, VillagerState.GatheringHerbs);
                }
                else
                {
                    Travel(world, villager, patch, VillagerState.GatheringHerbs);
                }
            }

            return true;
        }

        // ⭐ In winter, while fever is on, never a laborer between: at the hut, ready (Joe's call 13(a), D960 — "Yes, (a)"). D959
        // measured why: two thirds of a fever's wait was the herbalist's walk back from helping out to fetch a remedy.
        if (world.Config.FeverOn && world.Clock.Season == Season.Winter)
        {
            villager.WorkNote = string.Empty;
            if (villager.Tile == hut.Tile)
            {
                WaitAtTheHut(villager);
            }
            else
            {
                villager.State = VillagerState.WaitingAtTheHut;
                Travel(world, villager, hut.Position, VillagerState.WaitingAtTheHut);
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// ⭐ At the hut for the infirmary's remedies (call 11, D987): as many as <see cref="SimWorld.RemediesToStockFrom"/> allows into
    /// their arms, and back to the infirmary's shelf as herbs are carried home; none to spare, the day asked again.
    /// </summary>
    private static void TakeRemediesForTheBeds(SimWorld world, Villager villager, Workplace infirmary, Workplace supplier)
    {
        int take = world.RemediesToStockFrom(infirmary, supplier);
        if (take <= 0 || !supplier.Store.TryTake(Goods.Remedy, take))
        {
            Decide(world, villager);
            return;
        }

        villager.Carried.Receive(Goods.Remedy, take);
        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior", $"{villager.Name} took {take} remedies from {supplier.Name} for {infirmary.Name} — {world.Clock}.");
        }

        villager.State = VillagerState.CarryingHerbs;
        Travel(world, villager, infirmary.Position, VillagerState.CarryingHerbs);
    }

    /// <summary>A tick's wait at the hut — asked again on the next, so a fever is seen the tick it begins (call 13).</summary>
    private static void WaitAtTheHut(Villager villager)
    {
        villager.State = VillagerState.WaitingAtTheHut;
        villager.ActionTicksRemaining = 1;
    }

    private static void BeginGatheringHerbs(SimWorld world, Villager villager)
    {
        villager.State = VillagerState.GatheringHerbs;
        villager.ActionTicksRemaining = world.BeginWork(villager, JobKind.Herbalist, world.Config.GatherTicks);
    }

    /// <summary>A gather done: the herbs the ring is worth into their arms, as much as their strength brings, and back to the hut.</summary>
    private static void FinishGatheringHerbs(SimWorld world, Villager villager)
    {
        if (WorkplaceOf(world, villager) is not { Kind: JobKind.Herbalist, IsSite: false } hut)
        {
            GoHome(world, villager);
            return;
        }

        int perTrip = world.HerbsAGatherAt(hut);
        int herbs = perTrip * villager.Vigour / 100;
        if (herbs < 1 && perTrip > 0)
        {
            herbs = 1;
        }

        villager.Carried.Receive(Goods.Herbs, herbs);
        world.MadeAt(hut, Goods.Herbs, herbs);
        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior", $"{villager.Name} gathered {herbs} herbs for {hut.Name} — {world.Clock}.");
        }

        villager.State = VillagerState.CarryingHerbs;
        Travel(world, villager, hut.Position, VillagerState.CarryingHerbs);
    }

    /// <summary>
    /// At the heap (D1161): the herbs and remedies on this tile taken up — no more than the hut has room for, nor the arms — and carried
    /// home as gathered herbs are; nothing there any more, the day asked again.
    /// </summary>
    private static void TakeUpTheHeap(SimWorld world, Villager villager, Workplace hut)
    {
        // ⚠️ The errand's tile, not where they stand: a heap set down on a building's tile is reached at its door (`PickUpFromTheGround`).
        var heap = new GridPos(villager.ErrandX, villager.ErrandY);
        int took = 0;
        foreach (Goods kept in new[] { Goods.Remedy, Goods.Herbs })
        {
            int room = Math.Min(hut.Store.FreeSpace - took, villager.Carried.FreeSpace);
            int taken = world.TakeFromGround(heap, kept, Math.Max(0, room));
            if (taken > 0)
            {
                villager.Carried.Receive(kept, taken);
                took += taken;
                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior", $"{villager.Name} took up {taken} {world.GoodsCatalog.NameOf(kept)} off the ground for {hut.Name} — {world.Clock}.");
                }
            }
        }

        if (took == 0)
        {
            Decide(world, villager);
            return;
        }

        villager.State = VillagerState.CarryingHerbs;
        Travel(world, villager, hut.Position, VillagerState.CarryingHerbs);
    }

    private static void PutTheHerbsAway(Villager villager, Workplace hut)
    {
        foreach (Goods kept in new[] { Goods.Herbs, Goods.Remedy })
        {
            int held = villager.Carried[kept];
            if (held > 0 && villager.Carried.TryTake(kept, held))
            {
                hut.Store.Receive(kept, held);
            }
        }
    }

    /// <summary>On arrival: at the ring tile, the gather begun; at the hut with herbs, put on the shelf and the day goes on.</summary>
    private static bool ArriveOnTheHerbalistsErrand(SimWorld world, Villager villager, VillagerState onArrival)
    {
        if (onArrival == VillagerState.GatheringHerbs)
        {
            BeginGatheringHerbs(world, villager);
            return true;
        }

        if (onArrival == VillagerState.FetchingHerbsOffTheGround)
        {
            if (WorkplaceOf(world, villager) is { Kind: JobKind.Herbalist, IsSite: false } keeper && !SimWorld.IsAnInfirmary(keeper))
            {
                TakeUpTheHeap(world, villager, keeper);
            }
            else
            {
                Decide(world, villager);
            }

            return true;
        }

        // ⭐ The founder who knows herbs at the cart (D990): a remedy from the chest, and on to the patient.
        if (onArrival == VillagerState.FetchingARemedy && OnTheFoundersErrandTo(world, villager) is Villager waiting)
        {
            TakeFromTheChestAndGo(world, villager, waiting);
            return true;
        }

        if (onArrival is VillagerState.FetchingARemedy or VillagerState.WaitingAtTheHut)
        {
            Decide(world, villager);
            return true;
        }

        // ⭐ At the hut for the beds (D987): the remedies taken, or — none to spare now — the day asked again.
        if (onArrival == VillagerState.StockingTheBeds)
        {
            Workplace? supplier = world.Workplaces.FirstOrDefault(w => SimWorld.IsAHut(w) && w.Tile == villager.Tile);
            if (supplier is not null && WorkplaceOf(world, villager) is Workplace infirmary && SimWorld.IsAnInfirmary(infirmary))
            {
                TakeRemediesForTheBeds(world, villager, infirmary, supplier);
            }
            else
            {
                Decide(world, villager);
            }

            return true;
        }

        if (onArrival is VillagerState.WalkingToTheSick)
        {
            if (world.FindVillager(villager.TendingWhom) is Villager patient && NeedsTending(patient))
            {
                SitWith(world, villager, patient);
            }
            else
            {
                villager.TendingWhom = 0;
                Decide(world, villager);
            }

            return true;
        }

        if (onArrival != VillagerState.CarryingHerbs)
        {
            return false;
        }

        if (WorkplaceOf(world, villager) is { Kind: JobKind.Herbalist, IsSite: false } hut)
        {
            PutTheHerbsAway(villager, hut);
        }

        Decide(world, villager);
        return true;
    }

    /// <summary>
    /// ⭐ TENDING (step 4, `health.md §6.3`; Joe's call 6): someone fevered and untended, nobody on the way to them, and a remedy on
    /// the shelf or in hand — the weak first, then the soonest to their crisis, then the nearest. A remedy fetched from the hut,
    /// carried to their home, a day at the bedside.
    /// </summary>
    private static bool TendTheSick(SimWorld world, Villager villager, Workplace hut)
    {
        Villager? patient = villager.TendingWhom != 0 ? world.FindVillager(villager.TendingWhom) : null;
        if (patient is not null && !NeedsTending(patient))
        {
            patient = null;
        }

        bool carrying = villager.Carried[Goods.Remedy] > 0;
        if (patient is null && (carrying || hut.Store[Goods.Remedy] > 0))
        {
            patient = TheNextToTend(world, villager);
        }

        if (patient is null)
        {
            villager.TendingWhom = 0;
            return false;
        }

        villager.TendingWhom = patient.Id;
        villager.WorkNote = string.Empty;
        if (!carrying)
        {
            if (villager.Tile != hut.Tile)
            {
                villager.State = VillagerState.FetchingARemedy;
                Travel(world, villager, hut.Position, VillagerState.FetchingARemedy);
                return true;
            }

            if (!hut.Store.TryTake(Goods.Remedy, 1))
            {
                villager.TendingWhom = 0;
                return false;
            }

            villager.Carried.Receive(Goods.Remedy, 1);
        }

        Point home = world.RestingPoint(patient);
        if (villager.Tile == home.ToTile())
        {
            SitWith(world, villager, patient);
            return true;
        }

        villager.State = VillagerState.WalkingToTheSick;
        Travel(world, villager, home, VillagerState.WalkingToTheSick);
        return true;
    }

    private static bool NeedsTending(Villager patient) => patient.Alive && patient.FeverDay > 0 && patient.TendedBy == 0;

    /// <summary>Needs a visit or a fetch: untended and not in an infirmary's bed, where its own herbalist tends them (§7.3).</summary>
    private static bool NeedsAVisit(Villager patient) => NeedsTending(patient) && patient.BedAt == 0;

    /// <summary>
    /// ⭐ THE BEDS (W6 piece 3, `health.md §7.1`; Joe's calls 1 and 3, D983): an infirmary's herbalist, in, tends everyone lying in its
    /// beds untended — one remedy each off its shelf, the weak first, without the day at each bedside a home visit takes. True when
    /// anyone was tended: a short sitting, then the day asked again.
    /// </summary>
    private static bool TendTheBeds(SimWorld world, Villager herbalist, Workplace infirmary)
    {
        if (!SimWorld.IsAnInfirmary(infirmary) || herbalist.Tile != infirmary.Tile || herbalist.Carried[Goods.Remedy] > 0)
        {
            return false;
        }

        Villager? last = null;
        foreach (bool weakPass in new[] { true, false })
        {
            for (int i = 0; i < world.Villagers.Count && infirmary.Store[Goods.Remedy] > 0; i++)
            {
                Villager patient = world.Villagers[i];
                if (patient.BedAt != infirmary.Id || patient.State != VillagerState.SickInBed || !NeedsTending(patient)
                    || world.IsWeakAgainstFever(patient) != weakPass || !infirmary.Store.TryTake(Goods.Remedy, 1))
                {
                    continue;
                }

                herbalist.Carried.Receive(Goods.Remedy, 1);
                GiveARemedy(world, herbalist, patient);
                world.SayTheyAreTendedAtTheInfirmary(herbalist, patient, infirmary);
                last = patient;
            }
        }

        if (last is null)
        {
            return false;
        }

        SitAtTheBeds(world, herbalist, last);
        return true;
    }

    /// <summary>A short sitting among the beds — the last tended named, so the view finds them indoors at the infirmary.</summary>
    private static void SitAtTheBeds(SimWorld world, Villager herbalist, Villager last)
    {
        herbalist.WorkNote = string.Empty;
        herbalist.TendingWhom = last.Id;
        herbalist.State = VillagerState.TendingTheSick;
        herbalist.ActionTicksRemaining = world.BeginWork(herbalist, JobKind.Herbalist, 1);
    }

    // ---------------------------------------------------------------
    //  ⭐ A REMEDY FETCHED FROM HOME (Joe's call 16(a), D961 — "Yes, (a)"; `health.md §6.3`)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The household's errand for a fever (D961): someone of theirs lies fevered and untended, a hut has a remedy on its shelf —
    /// a well grown-up walks there, takes one, and brings it home; the emergency restock's place in the tick, so it breaks off a
    /// job. ⛔ And a remedy in arms outside the errand (a walk broken off by the cold, a door reached) is taken on: home to a patient,
    /// or back to a shelf — never into a larder (D959's trap). True when it set them walking.
    /// </summary>
    private static bool TryFetchARemedy(SimWorld world, Villager villager)
    {
        if (!world.Config.FeverOn || !villager.Alive
            || villager.State is VillagerState.FetchingARemedyForHome or VillagerState.BringingARemedyHome
            || ErrandKind(villager.State) == JobKind.Herbalist)
        {
            return false;
        }

        if (villager.Carried[Goods.Remedy] > 0)
        {
            if (!IsTheHerbalist(world, villager) && TheFeveredAtHomeOf(world, villager) is Villager waiting)
            {
                villager.ActionTicksRemaining = 0;
                villager.TendingWhom = waiting.Id;
                BringItHome(world, villager, waiting);
                return true;
            }

            // With no hut standing it stays in hand, and the tick goes on — never broken off for it every tick.
            if (NearestHut(world, villager.Tile) is null)
            {
                return false;
            }

            villager.ActionTicksRemaining = 0;
            villager.TendingWhom = 0;
            return TakeItBack(world, villager);
        }

        if (!CanFetch(world, villager) || villager.IsCarrying || TheFeveredAtHomeOf(world, villager) is not Villager patient)
        {
            return false;
        }

        if (NearestShelfWithARemedy(world, world.RestingPoint(patient).ToTile()) is not Workplace hut)
        {
            // ⭐ No hut yet: the founders' chest, as a hut's shelf (D990) — the household's errand to the cart, or to the home that
            // keeps it (D1385).
            if (world.FoundersHealerId == 0 || world.Workplaces.Exists(SimWorld.IsAHut) || world.TheChestAt is not Point chest)
            {
                return false;
            }

            villager.ActionTicksRemaining = 0;
            villager.WorkNote = string.Empty;
            villager.TendingWhom = patient.Id;
            villager.ErrandX = chest.ToTile().X;
            villager.ErrandY = chest.ToTile().Y;
            villager.State = VillagerState.FetchingARemedyForHome;
            world.SayTheyHaveGoneForARemedy(villager, patient);
            Travel(world, villager, chest, VillagerState.FetchingARemedyForHome);
            return true;
        }

        villager.ActionTicksRemaining = 0;
        villager.WorkNote = string.Empty;
        villager.TendingWhom = patient.Id;
        villager.ErrandX = hut.Tile.X;
        villager.ErrandY = hut.Tile.Y;
        villager.State = VillagerState.FetchingARemedyForHome;
        world.SayTheyHaveGoneForARemedy(villager, patient);
        Travel(world, villager, hut.Position, VillagerState.FetchingARemedyForHome);
        return true;
    }

    /// <summary>
    /// ⭐ THE FOUNDER WHO KNOWS HERBS (W6, `health.md §7.11b`; Joe's call 16, D990): while no herbalist's hut stands, someone fevered and
    /// untended, a remedy in the founders' chest (or in her hand) — she goes to the cart, or to the home that keeps it (D1385), for one,
    /// walks to them and sits a day, the
    /// herbalist's visit (the weak first, then the longest fevered, then the nearest). The fetch's place in the tick, so it breaks off a
    /// job: a fever is the most urgent thing in the village. Not while she is ill, carrying a load, or already on the way.
    /// </summary>
    private static bool TryTendFromTheChest(SimWorld world, Villager villager)
    {
        if (!world.Config.FeverOn || villager.Id != world.FoundersHealerId || !villager.Alive || !villager.CanWork
            || villager.FeverDay > 0 || villager.SickDays > 0 || villager.State == VillagerState.SickInBed
            || villager.State is VillagerState.FetchingARemedy or VillagerState.WalkingToTheSick or VillagerState.TendingTheSick
            || IsTheHerbalist(world, villager) || world.Workplaces.Exists(SimWorld.IsAHut))
        {
            return false;
        }

        bool carrying = villager.Carried[Goods.Remedy] > 0;
        Point? chest = world.TheChestAt;
        if ((!carrying && chest is null) || (villager.IsCarrying && !carrying))
        {
            return false;
        }

        if (TheNextToTend(world, villager) is not Villager patient)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        villager.WorkNote = string.Empty;
        villager.TendingWhom = patient.Id;
        if (carrying || chest is not Point at || villager.Tile == at.ToTile() || world.TheHealerHasTheChestByThem)
        {
            TakeFromTheChestAndGo(world, villager, patient);
        }
        else
        {
            villager.State = VillagerState.FetchingARemedy;
            Travel(world, villager, at, VillagerState.FetchingARemedy);
        }

        return true;
    }

    /// <summary>At the cart (or with one in hand already): a remedy from the chest, and off to the patient's bed.</summary>
    private static void TakeFromTheChestAndGo(SimWorld world, Villager healer, Villager patient)
    {
        if (healer.Carried[Goods.Remedy] == 0 && !world.TakeFromTheChest())
        {
            healer.TendingWhom = 0;
            Decide(world, healer);
            return;
        }

        if (healer.Carried[Goods.Remedy] == 0)
        {
            healer.Carried.Receive(Goods.Remedy, 1);
        }

        Point home = world.RestingPoint(patient);
        if (healer.Tile == home.ToTile())
        {
            SitWith(world, healer, patient);
            return;
        }

        healer.State = VillagerState.WalkingToTheSick;
        Travel(world, healer, home, VillagerState.WalkingToTheSick);
    }

    /// <summary>The patient the founder who knows herbs is on her way to, while she is (D990) — or null.</summary>
    private static Villager? OnTheFoundersErrandTo(SimWorld world, Villager v) =>
        v.Id == world.FoundersHealerId && !IsTheHerbalist(world, v) && world.FindVillager(v.TendingWhom) is Villager p && NeedsTending(p)
            ? p : null;

    /// <summary>Whether <paramref name="v"/> is the founder who knows herbs, on her errand from the chest (D990).</summary>
    private static bool OnTheFoundersErrand(SimWorld world, Villager v) =>
        v.Id == world.FoundersHealerId && !IsTheHerbalist(world, v)
        && v.State is VillagerState.FetchingARemedy or VillagerState.WalkingToTheSick or VillagerState.TendingTheSick;

    /// <summary>A claim a non-herbalist holds outside the fetch's own states is a fetch broken off: dropped.</summary>
    private static void ForgetABrokenOffFetch(SimWorld world, Villager villager)
    {
        if (villager.TendingWhom != 0
            && villager.State is not (VillagerState.FetchingARemedyForHome or VillagerState.BringingARemedyHome)
            && !IsTheHerbalist(world, villager) && !OnTheFoundersErrand(world, villager))
        {
            villager.TendingWhom = 0;
        }
    }

    /// <summary>A well grown-up who could fetch: adult or elder, not fevered or ill, not the herbalist (they tend instead).</summary>
    private static bool CanFetch(SimWorld world, Villager v) =>
        v.Alive && v.CanWork && v.FeverDay == 0 && v.SickDays == 0 && v.State != VillagerState.SickInBed && !IsTheHerbalist(world, v);

    private static bool IsTheHerbalist(SimWorld world, Villager v) =>
        v.WorkplaceId != 0 && world.FindWorkplace(v.WorkplaceId) is { Kind: JobKind.Herbalist };

    /// <summary>Someone of <paramref name="villager"/>'s household fevered, untended, and nobody on the way to them.</summary>
    private static Villager? TheFeveredAtHomeOf(SimWorld world, Villager villager)
    {
        Household household = world.HouseholdOf(villager);
        for (int i = 0; i < household.MemberIds.Count; i++)
        {
            if (world.FindVillager(household.MemberIds[i]) is Villager v && v.Id != villager.Id && NeedsAVisit(v) && !Claimed(world, v))
            {
                return v;
            }
        }

        return null;
    }

    /// <summary>Whether somebody — the herbalist or a housemate — is already on the way to <paramref name="patient"/>.</summary>
    private static bool Claimed(SimWorld world, Villager patient)
    {
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            if (world.Villagers[i] is { Alive: true } v && v.TendingWhom == patient.Id)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The herbalist's hut nearest <paramref name="from"/> with a remedy on its shelf, or null.</summary>
    private static Workplace? NearestShelfWithARemedy(SimWorld world, GridPos from)
    {
        Workplace? best = null;
        int bestWalk = int.MaxValue;
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            Workplace w = world.Workplaces[i];
            if (w is { Kind: JobKind.Herbalist, IsSite: false } && !SimWorld.IsAnInfirmary(w) && w.Store[Goods.Remedy] > 0)
            {
                int walk = world.TravelCost.TicksBetween(from, w.Tile);
                if (walk < bestWalk)
                {
                    best = w;
                    bestWalk = walk;
                }
            }
        }

        return best;
    }

    /// <summary>The nearest herbalist's hut at all — a remedy nobody needs goes back to its shelf.</summary>
    private static Workplace? NearestHut(SimWorld world, GridPos from)
    {
        Workplace? best = null;
        int bestWalk = int.MaxValue;
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            Workplace w = world.Workplaces[i];
            if (w is { Kind: JobKind.Herbalist, IsSite: false } && !SimWorld.IsAnInfirmary(w))
            {
                int walk = world.TravelCost.TicksBetween(from, w.Tile);
                if (walk < bestWalk)
                {
                    best = w;
                    bestWalk = walk;
                }
            }
        }

        return best;
    }

    private static void BringItHome(SimWorld world, Villager villager, Villager patient)
    {
        Point home = world.RestingPoint(patient);
        if (villager.Tile == home.ToTile())
        {
            GiveTheRemedyBrought(world, villager, patient);
            return;
        }

        villager.State = VillagerState.BringingARemedyHome;
        Travel(world, villager, home, VillagerState.BringingARemedyHome);
    }

    /// <summary>A remedy nobody needs, back to the nearest hut's shelf; with no hut standing, it stays in hand and nothing is said.</summary>
    private static bool TakeItBack(SimWorld world, Villager villager)
    {
        if (NearestHut(world, villager.Tile) is not Workplace hut)
        {
            return false;
        }

        villager.ErrandX = hut.Tile.X;
        villager.ErrandY = hut.Tile.Y;
        if (villager.Tile == hut.Tile)
        {
            hut.Store.Receive(Goods.Remedy, villager.Carried[Goods.Remedy]);
            villager.Carried.TryTake(Goods.Remedy, villager.Carried[Goods.Remedy]);
            return false;
        }

        villager.State = VillagerState.FetchingARemedyForHome;
        Travel(world, villager, hut.Position, VillagerState.FetchingARemedyForHome);
        return true;
    }

    /// <summary>At home with it: given, and the patient tended by the one who brought it (as a herbalist's visit tends).</summary>
    private static void GiveTheRemedyBrought(SimWorld world, Villager villager, Villager patient)
    {
        villager.TendingWhom = 0;
        if (!NeedsTending(patient))
        {
            TakeItBack(world, villager);
            return;
        }

        GiveARemedy(world, villager, patient);
        world.SayTheyBroughtARemedy(villager, patient);
        Decide(world, villager);
    }

    /// <summary>On arrival at the hut or at home, the fetch's next step.</summary>
    private static bool ArriveOnTheFetch(SimWorld world, Villager villager, VillagerState onArrival)
    {
        if (onArrival == VillagerState.BringingARemedyHome)
        {
            if (world.FindVillager(villager.TendingWhom) is Villager patient)
            {
                GiveTheRemedyBrought(world, villager, patient);
            }
            else
            {
                villager.TendingWhom = 0;
                TakeItBack(world, villager);
            }

            return true;
        }

        if (onArrival != VillagerState.FetchingARemedyForHome)
        {
            return false;
        }

        Workplace? hut = world.Workplaces.FirstOrDefault(w => w is { Kind: JobKind.Herbalist, IsSite: false } && w.Tile == villager.Tile);
        if (hut is not null && villager.Carried[Goods.Remedy] > 0)
        {
            // Carried back: on the shelf again.
            hut.Store.Receive(Goods.Remedy, villager.Carried[Goods.Remedy]);
            villager.Carried.TryTake(Goods.Remedy, villager.Carried[Goods.Remedy]);
            villager.TendingWhom = 0;
            Decide(world, villager);
            return true;
        }

        if (hut is not null && world.FindVillager(villager.TendingWhom) is Villager waiting && NeedsTending(waiting)
            && hut.Store.TryTake(Goods.Remedy, 1))
        {
            villager.Carried.Receive(Goods.Remedy, 1);
            BringItHome(world, villager, waiting);
            return true;
        }

        // ⭐ At the founders' cart (D990), or the home that keeps their chest (D1385): one from it.
        if (hut is null && world.TheChestAt is Point chest && chest.ToTile() == villager.Tile
            && world.FindVillager(villager.TendingWhom) is Villager forHome && NeedsTending(forHome) && world.TakeFromTheChest())
        {
            villager.Carried.Receive(Goods.Remedy, 1);
            BringItHome(world, villager, forHome);
            return true;
        }

        // The shelf emptied on the way, or the patient no longer needs it: home, and the errand asked again from there.
        villager.TendingWhom = 0;
        GoHome(world, villager);
        return true;
    }

    /// <summary>Mid-walk on the fetch: the legs re-asked; a patient who no longer needs it turns an empty-handed fetcher home.</summary>
    private static bool WalkOnTheFetch(SimWorld world, Villager villager)
    {
        switch (villager.State)
        {
            case VillagerState.FetchingARemedyForHome:
                bool takingItBack = villager.Carried[Goods.Remedy] > 0;
                if (!takingItBack && !(world.FindVillager(villager.TendingWhom) is Villager p && NeedsTending(p)))
                {
                    villager.TendingWhom = 0;
                    GoHome(world, villager);
                    return true;
                }

                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY), VillagerState.FetchingARemedyForHome);
                return true;

            case VillagerState.BringingARemedyHome:
                if (world.FindVillager(villager.TendingWhom) is Villager patient && NeedsTending(patient))
                {
                    Travel(world, villager, world.RestingPoint(patient), VillagerState.BringingARemedyHome);
                }
                else
                {
                    villager.TendingWhom = 0;
                    TakeItBack(world, villager);
                }

                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// ⭐ A remedy given — by the herbalist at the bedside or by the one who fetched it: the patient tended, up in what is left
    /// (half, or a quarter with <i>the old remedies</i>), and never dying of it.
    /// </summary>
    private static void GiveARemedy(SimWorld world, Villager giver, Villager patient)
    {
        giver.Carried.TryTake(Goods.Remedy, 1);
        if (!NeedsTending(patient))
        {
            return;
        }

        patient.TendedBy = giver.Id;
        int daysLeft = Math.Max(0, world.Config.FeverDays - patient.FeverDay);
        int halved = daysLeft * world.TendedDaysLeftPercent() / 100;
        patient.FeverDay = world.Config.FeverDays - halved;
        if (patient.State == VillagerState.SickInBed)
        {
            patient.ActionTicksRemaining = Math.Min(patient.ActionTicksRemaining, (halved + 1) * world.Config.TicksPerDay);
        }
    }

    /// <summary>The weak before the well, then the soonest to their crisis (the longest fevered), then the nearest, then by id.</summary>
    private static Villager? TheNextToTend(SimWorld world, Villager herbalist)
    {
        var taken = new HashSet<int>();
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            if (world.Villagers[i] is { Alive: true, TendingWhom: > 0 } other && other.Id != herbalist.Id)
            {
                taken.Add(other.TendingWhom);
            }
        }

        Villager? best = null;
        (int Weak, int Day, int Walk, int Id) bestKey = default;
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager v = world.Villagers[i];
            if (!NeedsAVisit(v) || taken.Contains(v.Id))
            {
                continue;
            }

            int walk = world.TravelCost.TicksBetween(herbalist.Tile, world.RestingPoint(v).ToTile());
            var key = (world.IsWeakAgainstFever(v) ? 0 : 1, -v.FeverDay, walk, v.Id);
            if (best is null || key.CompareTo(bestKey) < 0)
            {
                best = v;
                bestKey = key;
            }
        }

        return best;
    }

    /// <summary>
    /// ⭐ At the bedside: the remedy given, the patient tended — up in half the time left, and never dying of it — and a day sat
    /// with them (a master in less, `WorkTicksFor`).
    /// </summary>
    private static void SitWith(SimWorld world, Villager herbalist, Villager patient)
    {
        bool needed = NeedsTending(patient);
        GiveARemedy(world, herbalist, patient);
        if (needed)
        {
            world.SayTheyAreTended(herbalist, patient);
        }

        herbalist.State = VillagerState.TendingTheSick;
        herbalist.ActionTicksRemaining = world.BeginWork(herbalist, JobKind.Herbalist, world.Config.TicksPerDay);
    }

    /// <summary>Mid-walk: the herbalist's legs, re-asked from where they stand (the ring tile fixed at departure).</summary>
    private static bool WalkOnTheHerbalistsErrand(SimWorld world, Villager villager)
    {
        switch (villager.State)
        {
            case VillagerState.WalkingToTheHerbs:
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY), VillagerState.GatheringHerbs);
                return true;

            case VillagerState.FetchingHerbsOffTheGround:
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY), VillagerState.FetchingHerbsOffTheGround);
                return true;

            case VillagerState.StockingTheBeds:
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY), VillagerState.StockingTheBeds);
                return true;

            case VillagerState.CarryingHerbs:
            case VillagerState.FetchingARemedy:
            case VillagerState.WaitingAtTheHut:
                if (WorkplaceOf(world, villager) is { Kind: JobKind.Herbalist, IsSite: false } hut)
                {
                    Travel(world, villager, hut.Position, villager.State);
                }
                else if (villager.State == VillagerState.FetchingARemedy && world.TheChestAt is Point chest
                    && OnTheFoundersErrandTo(world, villager) is not null)
                {
                    // ⭐ The founder who knows herbs, on her way to the chest (D990).
                    Travel(world, villager, chest, VillagerState.FetchingARemedy);
                }
                else
                {
                    GoHome(world, villager);
                }

                return true;

            case VillagerState.WalkingToTheSick:
                if (world.FindVillager(villager.TendingWhom) is Villager patient && NeedsTending(patient))
                {
                    Travel(world, villager, world.RestingPoint(patient), VillagerState.WalkingToTheSick);
                }
                else
                {
                    villager.TendingWhom = 0;
                    Decide(world, villager);
                }

                return true;

            default:
                return false;
        }
    }
}
