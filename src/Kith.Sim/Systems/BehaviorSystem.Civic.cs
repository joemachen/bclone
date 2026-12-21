using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    /// <summary>
    /// ⭐ THE TAVERN KEEPER'S DAY (W3, `tavern.md §5.4a`; Joe's calls 3B and 3a): an armful of ale in hand goes into the
    /// tavern; a tavern short of <c>tavern_stock</c> with ale in a store sends them for it; otherwise they keep the tavern.
    /// </summary>
    /// <remarks>
    /// ⛔ A small errand of its own, not the marketer's loop, which is cart-shaped (D693) — a tavern has no cart. An armful
    /// broken off on the way home stays in their arms (ale is not food, `UnloadAtHome`) and is taken back to a store.
    /// </remarks>
    private static void KeepTheTavern(SimWorld world, Villager villager, Workplace tavern)
    {
        if (world.GoodsCatalog.DrinkIn(villager.Carried) > 0)
        {
            if (villager.Tile == tavern.Tile)
            {
                PutTheAleIn(world, villager, tavern);
            }
            else
            {
                villager.State = VillagerState.CarryingAle;
                Travel(world, villager, tavern.Position, VillagerState.CarryingAle);
                return;
            }
        }

        // ⭐ An armful for the pot (7G, `kitchen.md §5.4`) — the ale's walk: into the tavern, or carried there.
        if (world.HotMealLearned && world.FoodIn(villager.Carried) > 0)
        {
            if (villager.Tile == tavern.Tile)
            {
                PutTheFoodInThePot(world, villager, tavern);
            }
            else
            {
                villager.State = VillagerState.CarryingToThePot;
                Travel(world, villager, tavern.Position, VillagerState.CarryingToThePot);
                return;
            }
        }

        if (!villager.IsCarrying && world.TavernWantsDrink(tavern) && world.StoreHoldingDrink(tavern.Tile) is StoreBuilding store)
        {
            villager.ErrandX = store.Tile.X;
            villager.ErrandY = store.Tile.Y;
            villager.State = VillagerState.FetchingAle;
            Travel(world, villager, store.Position, VillagerState.FetchingAle);
            return;
        }

        // ⭐ Then the pot (7G, §5.4): the cups first — a tavern without drink is shut, and a pot in a shut tavern feeds nobody.
        if (!villager.IsCarrying && world.PotWantsFood(tavern) && world.StoreHoldingFoodForThePot(tavern.Tile) is StoreBuilding larder)
        {
            villager.ErrandX = larder.Tile.X;
            villager.ErrandY = larder.Tile.Y;
            villager.State = VillagerState.FetchingForThePot;
            Travel(world, villager, larder.Position, VillagerState.FetchingForThePot);
            return;
        }

        if (villager.Tile == tavern.Tile)
        {
            villager.State = VillagerState.KeepingTheTavern;
            villager.ActionTicksRemaining = world.Config.TicksPerDay;
            return;
        }

        villager.ErrandX = tavern.Tile.X;
        villager.ErrandY = tavern.Tile.Y;
        villager.State = VillagerState.WalkingToTheTavern;
        Travel(world, villager, tavern.Position, VillagerState.KeepingTheTavern);
    }

    /// <summary>What a groundskeeper helping out says on their card (D915): why they are not at the graves.</summary>
    private const string NothingToKeep = "Nobody to bury, and the cemetery is kept — helping out until it wants keeping again.";

    /// <summary>
    /// ⭐ THE GROUNDSKEEPER'S DAY (W4, `cemetery.md §6.1–6.2`). Carrying somebody: to the cemetery, and the grave there. Somebody
    /// waiting there is room and a road for: to them. Nobody, and the cemetery wants keeping: a day keeping it. ⭐ Otherwise false,
    /// touching nothing (D915, Joe: <i>"Laborer between"</i>) — the keeper helps out as a laborer does.
    /// </summary>
    private static bool KeepTheCemetery(SimWorld world, Villager villager, Workplace cemetery)
    {
        if (villager.CarryingTheDead != 0)
        {
            villager.WorkNote = string.Empty;
            if (villager.Tile == cemetery.Tile)
            {
                villager.State = VillagerState.Burying;

                // ⭐ Through `BeginWork` since W5 (`skills-for-every-trade.md §2`): a master groundskeeper buries in half the
                // time. The groundskeeper's row carries no tool, so mastery is the only thing this changes.
                villager.ActionTicksRemaining = world.BeginWork(
                    villager, JobKind.Groundskeeper, world.Config.GraveDigTicks + world.Config.GraveFillTicks);
                return true;
            }

            villager.State = VillagerState.CarryingTheDead;
            Travel(world, villager, cemetery.Position, VillagerState.CarryingTheDead);
            return true;
        }

        if (world.NextToBury(cemetery) is Villager dead)
        {
            villager.WorkNote = string.Empty;
            villager.ErrandX = dead.Tile.X;
            villager.ErrandY = dead.Tile.Y;
            villager.State = VillagerState.FetchingTheDead;
            Travel(world, villager, dead.Position, VillagerState.FetchingTheDead);
            return true;
        }

        if (!world.TheCemeteryWantsKeeping(cemetery))
        {
            return false;
        }

        villager.WorkNote = string.Empty;
        if (villager.Tile == cemetery.Tile)
        {
            villager.State = VillagerState.KeepingTheCemetery;
            villager.ActionTicksRemaining = world.Config.TicksPerDay;
            cemetery.TendedDaysThisSeason++; // a day of keeping it: the season's turn reads these (step 6, call 9)
            return true;
        }

        villager.State = VillagerState.KeepingTheCemetery;
        Travel(world, villager, cemetery.Position, VillagerState.KeepingTheCemetery);
        return true;
    }

    /// <summary>
    /// ⭐ THE MIDSUMMER GATHERING (W12, `specs/gifts.md §5.3`; Joe's pick, D1114): offered where a rest at home would begin, first of
    /// the evening's errands — in the midsummer days, a working-age adult at their door, empty-handed, whose home is within
    /// <c>midsummer_reach_tiles</c> of an open fountain and who has not stood there this midsummer. They walk there, stand a day,
    /// and go home; the comfort is held a year. The walk is the cost, and the reach bounds it.
    /// </summary>
    private static bool TryGoToMidsummer(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying || villager.State == VillagerState.Left || villager.SickDays > 0)
        {
            return false;
        }

        SimClock clock = world.Clock;
        if (clock.Season != Season.Summer || !world.Config.IsMidsummerDay(clock.DayOfSeason))
        {
            return false;
        }

        if (villager.LastMidsummerDay > 0 && world.Today - villager.LastMidsummerDay < world.Config.DaysPerSeason)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (!household.HasHome || villager.Tile != world.HomePlaceOf(villager)
            || world.FountainWithinMidsummerReachOf(household) is not Well fountain)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        villager.ErrandX = fountain.Tile.X;
        villager.ErrandY = fountain.Tile.Y;
        villager.State = VillagerState.WalkingToTheFountain;
        Travel(world, villager, world.PlaceAt(fountain, villager), VillagerState.AtTheGathering);
        return true;
    }

    /// <summary>
    /// ⭐ THE MIDWINTER FIRE (D1324, `specs/minstrels-and-bonfire.md §4`): midsummer's errand in the dark half of the year — offered where a
    /// rest at home would begin, on its twenty nights, to a working-age adult at their door, empty-handed, whose home is within
    /// <c>midwinter_fire_reach_tiles</c> and who has not stood at it this winter. They walk there, stand a day beside it, and go home.
    /// </summary>
    /// <remarks>
    /// ⛔ Nobody is sent who would be dangerously cold when they got there: the walk is winter's, and only the standing is warm.
    /// </remarks>
    private static bool TryGoToTheMidwinterFire(SimWorld world, Villager villager)
    {
        if (!world.TheMidwinterFireBurns || !villager.CanWork || villager.IsCarrying || villager.State == VillagerState.Left || villager.SickDays > 0)
        {
            return false;
        }

        if (villager.LastMidwinterFireDay > 0 && world.Today - villager.LastMidwinterFireDay < world.Config.DaysPerSeason)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (!household.HasHome || villager.Tile != world.HomePlaceOf(villager) || world.TheFireWithinReachOf(household) is not GridPos fire)
        {
            return false;
        }

        int dangerous = world.Config.ExposureThreshold * world.Config.SeekShelterPercent / 100;
        if (dangerous > 0 && villager.Cold + ChillOfTheWalk(world, villager, fire) >= dangerous)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        villager.ErrandX = fire.X;
        villager.ErrandY = fire.Y;
        villager.State = VillagerState.WalkingToTheMidwinterFire;
        Travel(world, villager, world.PlaceAtTheFire(fire, villager), VillagerState.AtTheMidwinterFire);
        return true;
    }

    /// <summary>
    /// ⭐ THE FAMILY AT THE GRAVE (W4, `cemetery.md §6.3`; Joe's call 4 a): offered where a rest at home would begin, before the
    /// tavern — an adult at their door, empty-handed, with one of their own (the household, or the partner) buried in the last
    /// <c>grave_visit_days</c> whose grave they have not stood at. Once a burial. <b>It changes no number</b>: there to be seen.
    /// </summary>
    private static bool TryVisitTheGrave(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying || villager.State == VillagerState.Left)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (!household.HasHome || villager.Tile != world.HomePlaceOf(villager))
        {
            return false;
        }

        if (world.GraveToVisitFor(villager) is not Workplace cemetery)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        villager.ErrandX = cemetery.Tile.X;
        villager.ErrandY = cemetery.Tile.Y;
        villager.State = VillagerState.WalkingToTheGrave;
        Travel(world, villager, cemetery.Position, VillagerState.AtTheGrave);
        return true;
    }

    private static void ArriveOnTheCemeterysErrand(SimWorld world, Villager villager, VillagerState onArrival)
    {
        if (WorkplaceOf(world, villager) is not { Kind: JobKind.Groundskeeper, IsSite: false } cemetery)
        {
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            world.SetDownTheDead(villager);
            GoHome(world, villager);
            return;
        }

        if (onArrival == VillagerState.FetchingTheDead)
        {
            // Still there, still waiting, and nobody else has them — taken up; otherwise the day is asked again.
            var at = new GridPos(villager.ErrandX, villager.ErrandY);
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            if (world.WaitingAt(at) is Villager dead && villager.CarryingTheDead == 0)
            {
                world.TakeUp(villager, dead);
            }
        }

        // Nothing left to do here (D915): the day asked again from the top, where a keeper with nothing to keep helps out.
        if (!KeepTheCemetery(world, villager, cemetery))
        {
            Decide(world, villager);
        }
    }

    /// <summary>The keeper's armful into the tavern's own store — never the household's larder (the D513 trap). Every drink carried (7C).</summary>
    private static void PutTheAleIn(SimWorld world, Villager villager, Workplace tavern)
    {
        IReadOnlyList<Goods> drinks = world.GoodsCatalog.Drinks;
        for (int i = 0; i < drinks.Count; i++)
        {
            int held = villager.Carried[drinks[i]];
            if (held <= 0)
            {
                continue;
            }

            tavern.Store.Add(drinks[i], held);
            villager.Carried.TryTake(drinks[i], held);
            if (world.Logs(LogLevel.Debug))
            {
                world.Log(LogLevel.Debug, "tavern", $"{villager.Name} carried {held} {world.GoodsCatalog.NameOf(drinks[i])} into {tavern.Name}.");
            }
        }
    }

    /// <summary>The keeper's armful into the pot — the tavern's own store, never the household's larder (the D513 trap), every food carried (7G).</summary>
    private static void PutTheFoodInThePot(SimWorld world, Villager villager, Workplace tavern)
    {
        IReadOnlyList<Goods> edible = world.GoodsCatalog.EdibleGoods;
        int put = 0;
        for (int i = 0; i < edible.Count; i++)
        {
            int held = villager.Carried[edible[i]];
            if (held > 0 && villager.Carried.TryTake(edible[i], held))
            {
                tavern.Store.Add(edible[i], held);
                put += held;
            }
        }

        if (put > 0 && world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "tavern", $"{villager.Name} put {put} food into the pot at {tavern.Name}.");
        }
    }

    /// <summary>
    /// ⭐ AN EVENING AT THE TAVERN (W3, `tavern.md §5.4b`) — offered where a rest at home would begin, after the water and the
    /// tend: a working-age adult at their door, empty-handed, whose home is within reach of an open tavern, and who has not
    /// been for <c>tavern_every_days</c>.
    /// </summary>
    /// <remarks>
    /// ⛔ An errand, never a rest: the walk home after it is the ordinary <see cref="GoHome"/> (HANDOFF's D513 trap). Never
    /// instead of work — it is asked only where the day's work has already said "home".
    /// </remarks>
    private static bool TryGoToTheTavern(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying || villager.State == VillagerState.Left)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (!household.HasHome || villager.Tile != world.HomePlaceOf(villager))
        {
            return false;
        }

        if (villager.LastTavernDay > 0 && world.Today - villager.LastTavernDay < world.Config.TavernEveryDays)
        {
            return false;
        }

        // ⛔ Never their own tavern: a keeper's tavern is their work, not their evening out (`tavern.md §5.4a`).
        if (world.TavernWithinReachOf(villager) is not Workplace tavern || !world.TavernIsOpen(tavern)
            || tavern.Id == villager.WorkplaceId)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        villager.ErrandX = tavern.Tile.X;
        villager.ErrandY = tavern.Tile.Y;
        villager.State = VillagerState.WalkingToTheTavern;
        Travel(world, villager, tavern.Position, VillagerState.AtTheTavern);
        return true;
    }

    /// <summary>
    /// ⭐ Paper from the library (`library-borrowing.md §5.1`; Joe's calls 1 and 3, D865): offered where a rest at home begins, after
    /// the tavern, to any adult at home whose household is writing (<see cref="SimWorld.HouseholdIsWriting"/> — letters on, a spare
    /// bed) and has not taken paper for <c>letter_every_days</c>, with an open library within <c>library_reach_tiles</c> and nobody
    /// of the household already on the walk. An errand, never a rest; the walk home is the ordinary <see cref="GoHome"/>.
    /// </summary>
    private static bool TryFetchPaper(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying || villager.CarryingPaper || villager.State == VillagerState.Left)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (!household.HasHome || villager.Tile != world.HomePlaceOf(villager) || !world.HouseholdIsWriting(household))
        {
            return false;
        }

        if (household.LastLetterDay > 0 && world.Today - household.LastLetterDay < world.Config.LetterEveryDays)
        {
            return false;
        }

        for (int i = 0; i < household.MemberIds.Count; i++)
        {
            if (world.FindVillager(household.MemberIds[i]) is { } other && other.Id != villager.Id
                && (other.CarryingPaper || other.State is VillagerState.WalkingToTheLibrary or VillagerState.AtTheLibrary))
            {
                return false;
            }
        }

        if (world.LibraryWithinReachOf(household) is not Library library)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        villager.ErrandX = library.Tile.X;
        villager.ErrandY = library.Tile.Y;
        villager.State = VillagerState.WalkingToTheLibrary;
        Travel(world, villager, library.Position, VillagerState.AtTheLibrary);
        return true;
    }

    /// <summary>At the library (§5.1): paper taken while it stands open, the day counted on the household; then a short sit.</summary>
    private static void ArriveAtTheLibrary(SimWorld world, Villager villager)
    {
        Library? library = world.LibraryAt(new GridPos(villager.ErrandX, villager.ErrandY));
        if (library is null || library.Closed || !world.LettersEnabled)
        {
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            GoHome(world, villager);
            return;
        }

        villager.CarryingPaper = true;
        world.HouseholdOf(villager).LastLetterDay = world.Today;
        villager.State = VillagerState.AtTheLibrary;
        villager.ActionTicksRemaining = world.Config.LibrarySitTicks;
    }

    /// <summary>Arrived on a tavern's errand (W3): a drinker sits down to a cup; the keeper takes an armful or puts it in.</summary>
    private static void ArriveAtTheTavernsErrand(SimWorld world, Villager villager, VillagerState onArrival)
    {
        switch (onArrival)
        {
            case VillagerState.AtTheTavern:
            {
                Workplace? tavern = world.TavernAt(new GridPos(villager.ErrandX, villager.ErrandY));
                if (tavern is null || !world.TavernIsOpen(tavern))
                {
                    villager.ErrandX = 0;
                    villager.ErrandY = 0;
                    GoHome(world, villager);
                    return;
                }

                // ⭐ One cup of the drink the tavern holds most of (7C, `orchards-bees.md §5.5`) — ale where only ale is held.
                if (world.GoodsCatalog.DrinkMostHeldIn(tavern.Store) is Goods poured)
                {
                    tavern.Store.TryTake(poured, 1);
                }

                // ⭐ And a hot meal for somebody who comes in hungry (7G, `kitchen.md §5.4`; §0 call 7): a helping of the pot, a share of
                // every food group in it, worth hot_meal_nutrition a unit at least.
                int cost = MealCostFor(villager, world.Config);
                if (world.HotMealLearned && !world.NobodyNeedsToEat && villager.Hunger >= world.Config.TavernSupperHunger
                    && world.TakeAHotMeal(tavern, villager, cost, out int worth, out Goods best))
                {
                    Feed(villager, world.Config, cost, worth, best);
                    villager.JustAte = false; // the evening is still to sit: the card says the tavern, not "eating"
                    if (world.Logs(LogLevel.Debug))
                    {
                        world.LogVillager(LogLevel.Debug, villager, "needs", $"ate a hot meal at {tavern.Name} (hunger now {villager.Hunger})");
                    }
                }

                tavern.EveningsThisSeason++;
                villager.LastTavernDay = world.Today;
                villager.TavernEveningsThisSeason++;
                villager.State = VillagerState.AtTheTavern;
                villager.ActionTicksRemaining = world.Config.TavernSitTicks;
                return;
            }

            case VillagerState.FetchingAle:
            {
                StoreBuilding? store = world.StoreAt(new GridPos(villager.ErrandX, villager.ErrandY));
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                if (store is not null && WorkplaceOf(world, villager) is { Kind: JobKind.TavernKeeper, IsSite: false } tavern)
                {
                    // ⭐ The drink that store holds most of (7C), up to the room the tavern has for drink all told.
                    if (world.GoodsCatalog.DrinkMostHeldIn(store.Store) is Goods drink)
                    {
                        int room = world.Config.TavernStock - world.GoodsCatalog.DrinkIn(tavern.Store);
                        int take = Math.Min(Math.Min(room, world.Config.CarryCapacity), store.Store[drink]);
                        if (take > 0 && store.Store.TryTake(drink, take))
                        {
                            villager.Carried.Add(drink, take);
                        }
                    }

                    KeepTheTavern(world, villager, tavern);
                    return;
                }

                GoHome(world, villager);
                return;
            }

            case VillagerState.FetchingForThePot:
            {
                // ⭐ The pot's armful (7G, §5.4): a share of each food group the store holds, then on with the keeping.
                StoreBuilding? larder = world.StoreAt(new GridPos(villager.ErrandX, villager.ErrandY));
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                if (larder is not null && WorkplaceOf(world, villager) is { Kind: JobKind.TavernKeeper, IsSite: false } potted)
                {
                    world.FillAnArmfulForThePot(larder.Store, villager.Carried, potted);
                    KeepTheTavern(world, villager, potted);
                    return;
                }

                GoHome(world, villager);
                return;
            }

            case VillagerState.CarryingAle:
            case VillagerState.CarryingToThePot:
            case VillagerState.KeepingTheTavern:
                if (WorkplaceOf(world, villager) is { Kind: JobKind.TavernKeeper, IsSite: false } kept)
                {
                    villager.ErrandX = 0;
                    villager.ErrandY = 0;
                    KeepTheTavern(world, villager, kept);
                    return;
                }

                GoHome(world, villager);
                return;
        }
    }
}
