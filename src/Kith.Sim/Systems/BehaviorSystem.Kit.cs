using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    /// <summary>
    /// ⭐ A shopper setting out from home takes the household's handcart with them (`handcart.md §4`, Slice H; Joe, D672
    /// call 1: parked at the home, <i>"the shopper takes it from the doorstep — no detour"</i>). Only from the doorstep:
    /// a trip begun at work or at a store goes without it, because a cart kept anywhere but the start of the trip costs
    /// a walk to get it, and that walk is the one this slice exists to remove. One pusher a household at a time.
    /// </summary>
    /// <remarks>
    /// Asked where a shopping trip begins — <c>Decide</c>'s fetch and the emergency restock — never on a re-plan
    /// mid-walk, so a cart is taken once a trip. Parked again when the pusher reaches the door (<c>ArriveAt</c>).
    /// </remarks>
    private static void TakeTheCartFromTheDoorstep(SimWorld world, Villager villager)
    {
        if (!CanTakeTheCartFromTheDoorstep(world, villager))
        {
            return;
        }

        Household household = world.HouseholdOf(villager);
        villager.PushingACart = true;
        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} sets out with the {household.Name} handcart, {household.HandcartUses} trips left in it — {world.Clock}.");
        }
    }

    /// <summary>
    /// Whether a shopper deciding now would leave with the household's cart (`handcart.md §4`): it has one, they stand on
    /// the home's tile, and nobody else is out with it. Read by the take and by the trip's worth, so the two agree.
    /// </summary>
    private static bool CanTakeTheCartFromTheDoorstep(SimWorld world, Villager villager)
    {
        Household household = world.HouseholdOf(villager);
        return household.HandcartUses > 0
            && !villager.PushingACart
            && household.HomePosition is Point door
            && villager.Tile == door.ToTile()
            && !SomebodyIsPushingTheCart(world, household);
    }

    /// <summary>
    /// Whether any living member of the household has <b>its</b> cart in their hands (`handcart.md §4`) — the works' cart in
    /// a marketer's hands is not the household's (§13.2).
    /// </summary>
    private static bool SomebodyIsPushingTheCart(SimWorld world, Household household)
    {
        for (int i = 0; i < household.MemberIds.Count; i++)
        {
            if (world.FindVillager(household.MemberIds[i]) is { Alive: true, PushingACart: true, CartForTheWorks: false })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The household's cart is in their hands — not the works' (`handcart.md §13.2`).</summary>
    private static bool PushingTheHouseholdsCart(Villager villager) => villager.PushingACart && !villager.CartForTheWorks;

    /// <summary>
    /// The pusher is home: the cart is parked at the door (`handcart.md §4`), and a shopping trip wears it a use (§6).
    /// </summary>
    private static void ParkTheCart(SimWorld world, Villager villager)
    {
        Household household = world.HouseholdOf(villager);
        villager.PushingACart = false;

        // ⭐ ONE USE A ROUND TRIP (`handcart.md §6`, Slice H; Joe, D672 call 5): a shopping trip home wears the cart a trip —
        // `TravelingHome` is the back half of a shopping trip; the walk home with a NEW cart from the store
        // (`PushingAHandcart`) wears nothing. At nought the cart is gone and the household fetches another; no repair,
        // because a cart is a good and the condition system (D552) mends buildings.
        if (villager.State == VillagerState.TravelingHome && household.HandcartUses > 0)
        {
            household.HandcartUses--;
            if (household.HandcartUses == 0 && world.Logs(LogLevel.Debug))
            {
                world.Log(LogLevel.Debug, "behavior",
                    $"The {household.Name} handcart is worn through after its last trip — {villager.Name} leaves it at the door; the household will fetch another — {world.Clock}.");
            }
        }

        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} parks the {household.Name} handcart at the door, {household.HandcartUses} trips left in it — {world.Clock}.");
        }
    }

    /// <summary>
    /// Walk to the nearest store holding a coat, when this adult has none and their hands are empty (D659,
    /// `clothing.md §3.3`) — <see cref="TryFetchATool"/>'s errand one good over, for every adult rather than a
    /// trade's hands. False when they wear one, or there is none to be had. No note: until a tailor stands that is
    /// every adult in the valley, and the card's coat line already says *no coat*.
    /// </summary>
    private static bool TryFetchACoat(SimWorld world, Villager villager)
    {
        // ⭐ From coat_from_age (D767: a child of five walks to school), not only past childhood (D659).
        if (!villager.Alive || villager.AgeYears < world.Config.CoatAge || villager.CoatDays > 0 || villager.IsCarrying)
        {
            return false;
        }

        StoreBuilding? source = StoreWithACoatToSpare(world, villager);
        if (source is null)
        {
            return false;
        }

        villager.ErrandX = source.Tile.X;
        villager.ErrandY = source.Tile.Y;
        villager.State = VillagerState.FetchingACoat;
        Travel(world, villager, source.Position, VillagerState.FetchingACoat);
        return true;
    }

    /// <summary>
    /// Where this villager walks for a coat: the warmest kind in reach they are old enough for, then the longest-lasting, then the
    /// nearest store holding it — by the rows, never by name. ⭐ Cut for a grown body (W10, call 6): a child of five to eleven fetches
    /// leather. ⭐⭐ <b>And never for a coat somebody is already walking to</b> (D1216, `laborers-day.md §4`, Joe: <i>"a, b, c and
    /// S1"</i>): a store is passed over once those walking to it for a coat match the coats it holds. Without it everyone coatless
    /// walked to the one store with a few — in Willowdale 57 coat trips a year, 48 of them arriving to find the coats gone. Read once,
    /// from what is hashed already (a state and an errand), as D370's buffers are; the asker is never counted.
    /// </summary>
    internal static StoreBuilding? StoreWithACoatToSpare(SimWorld world, Villager villager)
    {
        Dictionary<GridPos, int>? walking = null;
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager other = world.Villagers[i];
            if (other.Alive && other.State == VillagerState.FetchingACoat && other != villager)
            {
                var at = new GridPos(other.ErrandX, other.ErrandY);
                walking ??= new Dictionary<GridPos, int>();
                walking[at] = walking.GetValueOrDefault(at) + 1;
            }
        }

        IReadOnlyList<Goods> coats = world.GoodsCatalog.CoatsBestFirst;
        for (int i = 0; i < coats.Count; i++)
        {
            if (world.WornFrom(coats[i]) > villager.AgeYears)
            {
                continue;
            }

            StoreBuilding? best = null;
            int bestCost = int.MaxValue;
            for (int s = 0; s < world.StoreBuildings.Count; s++)
            {
                StoreBuilding store = world.StoreBuildings[s];
                if (!store.Gives(coats[i]) || HeldOf(store.Store, coats[i]) <= 0
                    || (walking is not null && walking.GetValueOrDefault(store.Tile) >= CoatsHeldBy(store, coats)))
                {
                    continue;
                }

                int cost = world.TravelCost.TicksBetween(villager.Tile, store.Tile);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = store;
                }
            }

            if (best is not null)
            {
                return best;
            }
        }

        return null;
    }

    /// <summary>Every coat a store holds, of any row — what the walkers to it are matched against (D1216).</summary>
    private static int CoatsHeldBy(StoreBuilding store, IReadOnlyList<Goods> coats)
    {
        int held = 0;
        for (int i = 0; i < coats.Count; i++)
        {
            held += HeldOf(store.Store, coats[i]);
        }

        return held;
    }

    /// <summary>
    /// At the store: put on the longest-lasting coat it still holds (D659). Its winters are the row's, in days of the
    /// season. Gone on the way, and they decide again bare — nothing is conjured.
    /// </summary>
    private static void TakeACoat(SimWorld world, Villager villager)
    {
        StoreBuilding? store = world.StoreAt(new GridPos(villager.ErrandX, villager.ErrandY));
        villager.ErrandX = 0;
        villager.ErrandY = 0;
        IReadOnlyList<Goods> coats = world.GoodsCatalog.CoatsBestFirst;
        for (int i = 0; store is not null && i < coats.Count; i++)
        {
            Goods kind = coats[i];
            if (world.WornFrom(kind) > villager.AgeYears || !store.Store.TryTake(kind, 1))
            {
                continue;
            }

            villager.CoatDays = world.GoodsCatalog[kind].CoatWinters * world.Config.DaysPerSeason;
            villager.CoatGood = kind;
            if (world.Logs(LogLevel.Debug))
            {
                world.Log(LogLevel.Debug, "behavior",
                    $"{villager.Name} took {world.GoodsCatalog.NameOf(kind)} from {store.Name} — {world.Clock}.");
            }

            break;
        }

        villager.State = VillagerState.Idle;
        Decide(world, villager);
    }

    /// <summary>
    /// Walk to the nearest store holding a tool, when this villager's trade wants one and their
    /// hands are empty (D391, `tools-and-the-smith.md §3.5`). False when there is nothing to fetch
    /// or nowhere to fetch it from — and then the note says so.
    /// </summary>
    private static bool TryFetchATool(SimWorld world, Villager villager, Workplace? job)
    {
        if (!villager.CanWork || villager.ToolUses > 0 || villager.IsCarrying
            || (job is not null && !world.JobsCatalog.UsesTool(job.Kind)))
        {
            return false;
        }

        // ⭐ ONCE A SMITHY STANDS (D617, Joe's call): until tools can be made, the founders' few are the trades' that feed and
        // warm the village — a laborer, and a trade whose row says it waits (the builder, the herdsman), take none.
        if ((job is null || world.JobsCatalog.ToolWaitsForTheSmithy(job.Kind)) && !world.ASmithyStands())
        {
            if (LabourQuota.ToolsOnTheShelves(world) > 0)
            {
                villager.WorkNote = "No tool yet — the founders' tools are the trades' until a smithy stands.";
            }

            return false;
        }

        // ⭐ TRADES FIRST (D617): a laborer takes a tool only past the trades' year of cover — one on the shelf for every
        // working pair of hands in a tool trade (`LabourQuota.ToolsTheTradesCanSpare`). Said only when there are tools to
        // say it about.
        if (job is null && LabourQuota.ToolsTheTradesCanSpare(world) <= 0)
        {
            if (LabourQuota.ToolsOnTheShelves(world) > 0)
            {
                villager.WorkNote = "No tool to spare — the trades come first.";
            }

            return false;
        }

        // ⭐ The best kind in reach, then the nearest store holding it (`tools-and-the-smith.md §9.2`):
        // iron before stone, because its row's numbers are higher — never by name.
        StoreBuilding? source = null;
        IReadOnlyList<Goods> tools = world.GoodsCatalog.ToolsBestFirst;
        for (int i = 0; i < tools.Count && source is null; i++)
        {
            source = NearestStoreHolding(world, villager.Tile, tools[i]);
        }

        if (source is null)
        {
            villager.WorkNote = "Working without a tool — none in any store.";
            return false;
        }

        villager.WorkNote = string.Empty;
        villager.ErrandX = source.Tile.X;
        villager.ErrandY = source.Tile.Y;
        villager.State = VillagerState.FetchingATool;
        Travel(world, villager, source.Position, VillagerState.FetchingATool);
        return true;
    }

    /// <summary>
    /// Walk to the nearest store holding a handcart, for the household's own (`handcart.md §3`, Slice H; Joe, D672 call
    /// 1) — <see cref="TryFetchACoat"/>'s errand one good over, and the <b>household's</b> rather than the person's: a
    /// housed household with no cart sends one free member; a roofless family has no door to park one at and sends
    /// nobody. The row's stores only (the warehouse, the founders' cart, the pile — never the market), by the rows.
    /// </summary>
    private static bool TryFetchAHandcart(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying || villager.PushingACart)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (!household.HasHome || household.HandcartUses > 0 || SomebodyIsFetchingTheCart(world, household, villager))
        {
            return false;
        }

        StoreBuilding? source = NearestStoreHolding(world, villager.Tile, Goods.Handcart);
        if (source is null)
        {
            return false;
        }

        villager.ErrandX = source.Tile.X;
        villager.ErrandY = source.Tile.Y;
        villager.State = VillagerState.FetchingAHandcart;
        Travel(world, villager, source.Position, VillagerState.FetchingAHandcart);
        return true;
    }

    /// <summary>Whether a housemate is already out for the household's cart — one fetcher a household (`handcart.md §3`).</summary>
    private static bool SomebodyIsFetchingTheCart(SimWorld world, Household household, Villager villager)
    {
        for (int i = 0; i < household.MemberIds.Count; i++)
        {
            int id = household.MemberIds[i];
            if (id != villager.Id
                && world.FindVillager(id) is { Alive: true, State: VillagerState.FetchingAHandcart or VillagerState.PushingAHandcart })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// At the store: take a handcart off the shelf for the household and push it home (`handcart.md §3`). The cart is the
    /// household's from here (<see cref="Household.HandcartUses"/> filled to <c>handcart_uses</c>); the walk home is the
    /// fetcher's. Gone on the way, or the household carted meanwhile, and they decide again — nothing is conjured.
    /// </summary>
    private static void TakeAHandcart(SimWorld world, Villager villager)
    {
        StoreBuilding? store = world.StoreAt(new GridPos(villager.ErrandX, villager.ErrandY));
        villager.ErrandX = 0;
        villager.ErrandY = 0;

        // ⭐ FOR THE WORKS (`handcart.md §13.2`): the building's count is filled and the cart pushed to its door, where
        // the stocking arrival parks it. The seat lost on the way, or the building carted meanwhile: nothing is conjured.
        if (villager.CartForTheWorks)
        {
            Workplace? works = WorkplaceOf(world, villager);
            if (store is not null && works is { IsACartOwner: true } && works.HandcartUses <= 0 && store.Store.TryTake(Goods.Handcart, 1))
            {
                works.HandcartUses = world.Config.HandcartUses;
                villager.PushingACart = true;
                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior",
                        $"{villager.Name} took a handcart from {store.Name} for {works.Name} — {world.Clock}.");
                }

                villager.State = VillagerState.PushingAHandcart;
                Travel(world, villager, works.Position, StockingStateOf(works));
                return;
            }

            // ⛔ Home, not `Decide` — the household's reason (below), one owner over.
            villager.CartForTheWorks = false;
            GoHome(world, villager);
            return;
        }

        Household household = world.HouseholdOf(villager);
        if (store is not null && household.HasHome && household.HandcartUses <= 0 && store.Store.TryTake(Goods.Handcart, 1))
        {
            household.HandcartUses = world.Config.HandcartUses;
            villager.PushingACart = true;
            if (world.Logs(LogLevel.Debug))
            {
                world.Log(LogLevel.Debug, "behavior",
                    $"{villager.Name} took a handcart from {store.Name} for the {household.Name} household — {world.Clock}.");
            }

            villager.State = VillagerState.PushingAHandcart;
            Travel(world, villager, world.HomePoint(villager), VillagerState.Idle);
            return;
        }

        // ⛔ Home, not `Decide` — a refusal at a shelf they are standing beside would otherwise ask for the same cart in
        // the same tick (the shelf still holds it; the household's own state refused it) and recurse until the stack
        // went: the red-check's mutant did exactly that. The errand is spent; they decide again from their rest.
        GoHome(world, villager);
    }

    /// <summary>
    /// Walk to the nearest store holding a handcart, for the <b>building's</b> own (`handcart.md §13.2`; Joe, 2026-11-05:
    /// <i>"one more owner of the same good"</i>) — <see cref="TryFetchAHandcart"/> one owner over: a standing market or post
    /// with no cart sends one free worker of it to the row's stores (never the market's own counter); one fetcher a building.
    /// </summary>
    private static bool TryFetchTheWorksCart(SimWorld world, Villager villager, Workplace works)
    {
        if (!works.IsACartOwner || works.HandcartUses > 0
            || !villager.CanWork || villager.IsCarrying || villager.PushingACart
            || SomebodyIsFetchingTheWorksCart(world, works, villager))
        {
            return false;
        }

        StoreBuilding? source = NearestStoreHolding(world, villager.Tile, Goods.Handcart);
        if (source is null)
        {
            return false;
        }

        villager.ErrandX = source.Tile.X;
        villager.ErrandY = source.Tile.Y;
        villager.CartForTheWorks = true;
        villager.State = VillagerState.FetchingAHandcart;
        Travel(world, villager, source.Position, VillagerState.FetchingAHandcart);
        return true;
    }

    /// <summary>
    /// A worker setting out from the building's door takes its cart (`handcart.md §13.2`; §4's rule one owner over): the
    /// building has one, they stand on its tile with empty hands, and no worker of it has it out — <b>one pusher a building</b>.
    /// </summary>
    private static void TakeTheWorksCart(SimWorld world, Villager villager, Workplace works)
    {
        if (works.HandcartUses <= 0 || villager.PushingACart || villager.Tile != works.Tile || SomebodyHasTheWorksCartOut(world, works))
        {
            return;
        }

        villager.PushingACart = true;
        villager.CartForTheWorks = true;
        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} sets out with the {works.Name} handcart, {works.HandcartUses} trips left in it — {world.Clock}.");
        }
    }

    /// <summary>
    /// Whether the building's cart stands at its door (`handcart.md §13.2a`): it has one, and no worker of it has it out.
    /// The first leg is walked for exactly this; <see cref="TakeTheWorksCart"/> asks the same two things at the door.
    /// </summary>
    private static bool TheWorksCartIsParked(SimWorld world, Workplace works) =>
        works.HandcartUses > 0 && !SomebodyHasTheWorksCartOut(world, works);

    /// <summary>Whether a worker of the building has its cart in their hands (`handcart.md §13.2`).</summary>
    private static bool SomebodyHasTheWorksCartOut(SimWorld world, Workplace works)
    {
        for (int i = 0; i < works.WorkerIds.Count; i++)
        {
            if (world.FindVillager(works.WorkerIds[i]) is { Alive: true, CartForTheWorks: true, PushingACart: true })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The day ends with the works' cart (`handcart.md §13.2b`; Joe, 2026-11-06: <i>"can the marketer take the cart home with
    /// him at the end of the day so it's there at the beginning of the day?"</i>): a pusher with nothing left to carry for the
    /// building goes home with it and rests with it at the door — <see cref="RestPointFor"/> sends a pusher home — so the
    /// morning's errand leaves the doorstep carted (<see cref="Decide"/>'s works-first clause). Not pushing (the cart parked
    /// at the door, or never taken), this is <see cref="GoHome"/>. The night wears nothing: wear is the round trip's, taken
    /// at the building (§13.2). Until D700 this was <c>ReturnTheWorksCart</c>, the empty leg back to the door (D693).
    /// </summary>
    private static void GoHomeWithTheWorksCart(SimWorld world, Villager villager, Workplace works)
    {
        if (villager.CartForTheWorks && villager.PushingACart && villager.Tile != world.HomePlaceOf(villager) && world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} pushes the {works.Name} handcart home for the night, {works.HandcartUses} trips left in it — {world.Clock}.");
        }

        villager.WorkNote = string.Empty;
        GoHome(world, villager);
    }

    /// <summary>Whether a colleague is already out for the building's cart — one fetcher a building (`handcart.md §13.2`).</summary>
    private static bool SomebodyIsFetchingTheWorksCart(SimWorld world, Workplace works, Villager villager)
    {
        for (int i = 0; i < works.WorkerIds.Count; i++)
        {
            int id = works.WorkerIds[i];
            if (id != villager.Id
                && world.FindVillager(id) is { Alive: true, CartForTheWorks: true, State: VillagerState.FetchingAHandcart or VillagerState.PushingAHandcart })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The pusher is at the building: the works' cart is parked at its door (`handcart.md §13.2`), and a round trip wears it
    /// a use (§6's rule) — the walk in with a NEW cart (<see cref="VillagerState.PushingAHandcart"/>) wears nothing.
    /// </summary>
    private static void ParkTheWorksCart(SimWorld world, Villager villager, Workplace works)
    {
        bool aNewCart = villager.State == VillagerState.PushingAHandcart;
        villager.PushingACart = false;
        villager.CartForTheWorks = false;
        if (!aNewCart && works.HandcartUses > 0)
        {
            works.HandcartUses--;
            if (works.HandcartUses == 0 && world.Logs(LogLevel.Debug))
            {
                world.Log(LogLevel.Debug, "behavior",
                    $"The {works.Name} handcart is worn through after its last trip — {villager.Name} leaves it at the door; a worker will fetch another — {world.Clock}.");
            }
        }

        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} parks the {works.Name} handcart at its door, {works.HandcartUses} trips left in it — {world.Clock}.");
        }
    }

    /// <summary>
    /// The works' cart leaves this person's hands without a walk (`handcart.md §13.2`): the seat gone, the person dead, the
    /// fetch broken off. The building's count is untouched — the cart counts as back at the building, as the household's
    /// counts as home (a cart is a good, not a positioned thing).
    /// </summary>
    private static void LeaveTheWorksCartWhereItCounts(Villager villager)
    {
        villager.CartForTheWorks = false;
        villager.PushingACart = false;
    }

    /// <summary>A tool out of the store's count and into their hands, then decide again.</summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>The return of <c>TryTake</c> is read</b> (D96, D144): a store emptied between
    /// departure and arrival hands over nothing, and the villager decides again with empty
    /// hands rather than with a tool that came from nowhere.
    /// </para>
    /// <para>
    /// <b>The best kind this store still holds</b> (§9.2): the errand keeps only the store's tile,
    /// so a store whose iron went on the way hands over its stone rather than nothing.
    /// </para>
    /// </remarks>
    private static void TakeATool(SimWorld world, Villager villager)
    {
        StoreBuilding? store = world.StoreAt(new GridPos(villager.ErrandX, villager.ErrandY));
        villager.ErrandX = 0;
        villager.ErrandY = 0;
        IReadOnlyList<Goods> tools = world.GoodsCatalog.ToolsBestFirst;
        for (int i = 0; store is not null && i < tools.Count; i++)
        {
            Goods kind = tools[i];
            if (!store.Store.TryTake(kind, 1))
            {
                continue;
            }

            villager.ToolGood = kind;
            villager.ToolUses = world.ToolUsesWhenTaken(kind); // tempering's quarter, once known (W5)
            world.ToolsEverTaken++;
            if (world.Logs(LogLevel.Debug))
            {
                world.Log(LogLevel.Debug, "behavior",
                    $"{villager.Name} took {world.GoodsCatalog.NameOf(kind)} from {store.Name} — {world.Clock}.");
            }

            break;
        }

        villager.State = VillagerState.Idle;
        Decide(world, villager);
    }
}
