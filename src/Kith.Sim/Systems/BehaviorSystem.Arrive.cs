using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    private static void ArriveAt(SimWorld world, Villager villager, VillagerState onArrival)
    {
        // ⭐ Beside the parent (D1373): standing there, and nothing unloaded — they are nowhere near home.
        if (onArrival == VillagerState.TaggingAlong)
        {
            villager.State = VillagerState.TaggingAlong;
            return;
        }

        if (onArrival == VillagerState.Gathering)
        {
            BeginGathering(world, villager, world.Config);
            return;
        }

        if (ArriveOnTheHerbalistsErrand(world, villager, onArrival) || ArriveOnTheFetch(world, villager, onArrival))
        {
            return;
        }

        if (ArriveToKeepTheHerd(world, villager, onArrival))
        {
            return;
        }

        if (ArriveToTrade(world, villager, onArrival))
        {
            return;
        }

        // ⚠️ A CAST HAS TO BE STARTED THE SAME WAY A GATHER IS. Arriving in the `Fishing` state
        // is not fishing — without a duration the villager stands on the bank holding the state
        // and `CompleteAction` is never reached, which is exactly what shipped.
        if (onArrival == VillagerState.Fishing)
        {
            villager.State = VillagerState.Fishing;
            villager.ActionTicksRemaining =
                world.BeginWork(villager, JobKind.Fisher, world.Config.FishTicks);
            return;
        }

        // ⚠⚠ AND A HUNT THE SAME WAY. Arriving in the `Hunting` state is not hunting — without
        // a duration the villager stands in the lodge holding the state and `CompleteAction` is
        // never reached. **That is precisely what shipped for the fishery (D279)**, and it is
        // written out here rather than trusted to be remembered.
        if (onArrival == VillagerState.Hunting)
        {
            BeginHunting(world, villager);
            return;
        }

        if (onArrival == VillagerState.HaulingToStore)
        {
            // The load goes into the building, and only then does it exist anywhere
            // the village can spend it. This is the moment goods stopped teleporting.
            //
            // ⭐ WHAT FITS GOES IN AND THE REMAINDER GOES DOWN (D96). Add returns what it
            // actually took — its own remarks say so and say it must not be ignored — and
            // this zeroed the arms regardless, so a load that arrived at a full store was
            // destroyed. RaiseTheBuilding one screen up gets it right and says why:
            // "never dropped, per the conservation rule".
            // ⚠️ AND EACH GOOD IS ASKED ABOUT SEPARATELY (D144). `StoreForTheLoad` chooses on
            // the ONE good it treats as the load — food, else logs, else firewood — so a
            // villager carrying two things walked to a store picked for the first and emptied
            // both arms into it. `Stockpile` is a dumb container and knows nothing of the
            // player's filter, so a pile set to logs-only took the firewood in the other arm.
            // Whatever the destination will not have goes down where they stand, one line
            // below, which is D96's rule already sitting here.
            StoreBuilding? unloadedAt = StoreForTheLoad(world, villager);
            if (unloadedAt is StoreBuilding destination)
            {
                Stockpile store = destination.Store;

                // ⭐ AND IT IS A LOOP OVER THE CATALOGUE NOW, NOT THREE NAMED GOODS (D211). The
                // shape below is D144's — each good asked about separately, because the
                // destination was chosen for one of them and a store the player has filtered
                // may refuse the other. What is new is that the loop covers every good the run
                // has, so a load of stone is put down here rather than carried for ever.
                for (int g = 0; g < villager.Carried.Slots; g++)
                {
                    var goods = (Goods)g;
                    if (villager.Carried[goods] > 0 && destination.Accepts(goods))
                    {
                        // Through the building, not the stockpile: a mixed store keeps half its
                        // room for food (D361), and the planner that chose it asked the same door.
                        villager.Carried.TryTake(goods, destination.Put(goods, villager.Carried[goods]));
                    }
                }
            }

            // ⭐ AND THE REST TO A STORE THAT TAKES IT, BEFORE THE GROUND (D407). A mixed armful was
            // sent to the store for its first good — food to the granary — and whatever that store
            // refused was set down at its door, with a warehouse that would take it standing
            // empty: Agnes set three firewood beside the granary. Walked on when another store has
            // room for what is left; set down only when none has (D96).
            if (villager.IsCarrying
                && StoreForTheLoad(world, villager) is StoreBuilding onward
                && !ReferenceEquals(onward, unloadedAt))
            {
                Travel(world, villager, onward.Position, VillagerState.HaulingToStore);
                return;
            }

            // ⭐ A FISHER'S OR HUNTER'S FOOD WITH NOWHERE TO GO GOES BACK INTO THEIR OWN HUT, NOT ONTO THE GROUND (§5a, D1280).
            if (TookItBackToTheHut(world, villager))
            {
                return;
            }

            if (villager.IsCarrying)
            {
                SetDownWhereTheyStand(world, villager);
            }

            // ⭐⭐ A FARMER GOES BACK TO THE ROWS, NOT HOME (Joe, 2026-08-16: *"2x farmers
            // planted 20 fields in the spring, and harvested only 9 in the fall — review the
            // efficiencies with planting and harvesting"*).
            //
            // **Measured in his own audit trail, and the circuit is the whole story.** A whole
            // autumn contained exactly five reaping cycles, each of them
            // `home → field → reap → store → home → rest`. **They walked all the way home
            // between every single tile**, and the home leg does nothing at all: `Decide` runs
            // there and sends them straight back out. Five round trips is a hundred and twenty
            // ticks, so the farm brought in five tiles of the seventeen it had sown.
            //
            // ⚠️ **Scoped to the harvest deliberately, and not made a general rule.** Going home
            // between loads is D30's trip model and it is what makes distance cost something
            // for every other job; a forester who felled one tree has no reason to be at the
            // stand again this instant. **A field is different because the work is a block of
            // ground the farmer is part-way through**, and a season is the deadline — a reaper
            // who stops for the walk home after every armful is not a reaper.
            // ⭐ THE HUT'S CART BACK TO THE HUT, NOT HOME (`food-in-the-huts.md §5`, D965): the next carry begins there.
            if (villager.CartForTheWorks && villager.PushingACart && WorkplaceOf(world, villager) is { IsAHutCartOwner: true } hut)
            {
                ReturnTheHutsCart(world, villager, hut);
                return;
            }

            if (world.MayReapToday()
                && WorkplaceOf(world, villager) is { Kind: JobKind.Farmer } farm
                && world.NextFieldToWork(farm, villager.Tile) is not null)
            {
                Decide(world, villager);
                return;
            }

            // And a herdsman with the winter's hay still to cut goes back out to the pasture (D593) — ⭐ or, staying out with the
            // flock (D1065, `herd_stays_out`), back to his herd spring to autumn rather than home: on Joe's Ashbourne the walk home
            // from the far store after each haul was most of the herdsmen's autumn, and no tend is offered on it.
            if (WorkplaceOf(world, villager) is { Kind: JobKind.Herdsman } pastured
                && (world.NextPastureToCut(pastured) is not null
                    || (world.Config.HerdStaysOut && !world.Clock.IsWinter && pastured is { IsSite: false, HerdHead: > 0 })))
            {
                Decide(world, villager);
                return;
            }

            villager.State = VillagerState.TravelingHome;
            return;

        }

        if (onArrival == VillagerState.FetchingFromStore)
        {
            CollectFromStore(world, villager);
            villager.State = VillagerState.TravelingHome;
            return;
        }

        // ⭐ AN ARMFUL OUT OF THE STORE BEING CLEARED, AND THEN THE ORDINARY CARRYING RULES TAKE
        // OVER. Nothing here decides where it goes — `HaulOrSetDown` asks *"which store will have
        // this?"* on the next tick, and the emptying store refuses everything, so it cannot be the
        // answer. **The whole errand is the walk out and one armful.**
        if (onArrival == VillagerState.ClearingAStore)
        {
            if (world.StoreAt(villager.Tile) is StoreBuilding clearing && clearing.Emptying)
            {
                TakeALoadOutOf(world, villager, clearing);

                // The last armful closes the store (D413, Joe) — emptied means shut until the
                // player opens it; D389 reopened it, and it refilled before it could be moved.
                world.CloseTheEmptiedStore(clearing);
            }

            // ⛔ AND THE WALK WITH THE ARMFUL IS A HAUL (D768's own bug, fixed D771). Since D768 set
            // `ClearingAStore` for the walk out, a villager who took their armful kept that state —
            // and its continuation re-plans the walk to a store being cleared, which a full pair of
            // arms refuses, so it turned them towards home every other tick: Joe's Oakmont, Ullow
            // and Wileth stepped one tile and back all summer with 80 firewood each. The woodcut, the
            // dig and the gather set it the same way before theirs.
            villager.State = VillagerState.HaulingToStore;
            HaulOrSetDown(world, villager);
            return;
        }

        if (onArrival == VillagerState.Clearing)
        {
            // Somebody else may have taken it while this one walked, and regrowth or a
            // forester's hut can clear ground from under the paint. Not an error — go
            // and find another, or go home.
            var tile = new GridPos(villager.ErrandX, villager.ErrandY);

            // ⭐ A red mark is the destroy brush's errand (D493): anything destroyable is work —
            // a sapling too, which the harvest brush cannot take — and it costs its own ticks.
            bool destroying = world.Zones.IsDestroy(tile);
            if (destroying ? !SimWorld.IsDestroyable(world.Map.TerrainAt(tile)) : !world.HasSomethingToHarvest(tile))
            {
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                if (!TryHelpWithHarvest(world, villager))
                {
                    GoHome(world, villager);
                }

                return;
            }

            villager.State = VillagerState.Clearing;
            villager.ActionTicksRemaining = world.BeginWork(
                villager, JobKind.Forester, destroying ? world.Config.DestroyTicksPerTile : world.Config.CutTicks);
            return;
        }

        if (onArrival == VillagerState.TidyingGround)
        {
            PickUpFromTheGround(world, villager);
            return;
        }

        if (onArrival == VillagerState.ClearingABuffer)
        {
            TakeFromTheBuffer(world, villager);
            return;
        }

        if (onArrival == VillagerState.FetchingFeed)
        {
            TakeTheFeed(world, villager);
            return;
        }

        if (onArrival == VillagerState.CarryingFeed)
        {
            PutOutTheFeed(world, villager);
            return;
        }

        if (onArrival == VillagerState.FetchingATool)
        {
            TakeATool(world, villager);
            return;
        }

        if (onArrival == VillagerState.FetchingACoat)
        {
            TakeACoat(world, villager);
            return;
        }

        if (onArrival == VillagerState.FetchingAHandcart)
        {
            TakeAHandcart(world, villager);
            return;
        }

        // On the field (D511): tend a while, then back to the steading. A tile reaped, a season
        // turned or a job lost on the way, and they turn round instead.
        if (onArrival == VillagerState.Tending)
        {
            var field = new GridPos(villager.ErrandX, villager.ErrandY);

            // ⛔ AND NOT A TEND THAT WOULD OUTLAST SUMMER (D625): one begun in its last ticks ran on into autumn —
            // `TendingIsSummerOnlyOnTheFarmsOwnSownTiles`, met once doors moved when a hand reached the field. Tending is
            // summer's work; too late to finish, they turn round as for any other reason they cannot tend.
            int leftOfTheSeason = world.Config.TicksPerSeason - (int)(world.Tick % (ulong)world.Config.TicksPerSeason);
            if (world.Clock.Season != Season.Summer
                || leftOfTheSeason <= world.Config.TendTicks
                || world.Map.TerrainAt(field) != Terrain.Sown
                || !world.RestsAtTheSteading(villager))
            {
                WalkBackFromTheField(world, villager);
                return;
            }

            villager.State = VillagerState.Tending;
            villager.ActionTicksRemaining = world.Config.TendTicks;
            return;
        }

        // At the well (D427): stand and draw, then `CompleteAction` sends them home.
        if (onArrival == VillagerState.DrawingWater)
        {
            if (world.WellCovering(new GridPos(villager.ErrandX, villager.ErrandY)) is null)
            {
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                GoHome(world, villager);
                return;
            }

            villager.State = VillagerState.DrawingWater;
            villager.ActionTicksRemaining = world.Config.WellDrawTicks;
            return;
        }

        // At the river bank (D779): the same, if the tile is still a bank.
        if (onArrival == VillagerState.DrawingAtTheRiver)
        {
            if (!world.IsBank(new GridPos(villager.ErrandX, villager.ErrandY)))
            {
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                GoHome(world, villager);
                return;
            }

            villager.State = VillagerState.DrawingAtTheRiver;
            villager.ActionTicksRemaining = world.Config.WellDrawTicks;
            return;
        }

        if (onArrival == VillagerState.Forging)
        {
            BeginForging(world, villager);
            return;
        }

        if (onArrival is VillagerState.AtSchool or VillagerState.Teaching)
        {
            BeginALesson(world, villager, onArrival);
            return;
        }

        // ⭐ THE MIDSUMMER GATHERING (W12, `specs/gifts.md §5.3`): a day round the fountain, if it still stands open; then home.
        if (onArrival == VillagerState.AtTheGathering)
        {
            Well? fountain = world.WellCovering(new GridPos(villager.ErrandX, villager.ErrandY));
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            if (fountain is not { Closed: false })
            {
                GoHome(world, villager);
                return;
            }

            villager.LastMidsummerDay = world.Today;
            villager.State = VillagerState.AtTheGathering;
            villager.ActionTicksRemaining = world.Config.MidsummerStayTicks;
            return;
        }

        // ⭐ THE MIDWINTER FIRE (D1324, `specs/minstrels-and-bonfire.md §4`): a day round it, if it still burns; then home.
        if (onArrival == VillagerState.AtTheMidwinterFire)
        {
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            if (!world.TheMidwinterFireBurns)
            {
                GoHome(world, villager);
                return;
            }

            world.StandAtTheFire(villager);
            villager.State = VillagerState.AtTheMidwinterFire;
            villager.ActionTicksRemaining = world.Config.MidwinterFireStayTicks;
            return;
        }

        // ⭐ THE FAMILY AT THE GRAVE (W4 step 5): a day standing there, if the cemetery still stands; then home.
        if (onArrival == VillagerState.AtTheGrave)
        {
            Workplace? cemetery = world.WorkplaceCovering(new GridPos(villager.ErrandX, villager.ErrandY));
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            if (cemetery is not { Kind: JobKind.Groundskeeper, IsSite: false })
            {
                GoHome(world, villager);
                return;
            }

            villager.LastGraveVisitTick = world.Tick;
            villager.State = VillagerState.AtTheGrave;
            villager.ActionTicksRemaining = world.Config.TicksPerDay;
            return;
        }

        // ⭐ THE CEMETERY (W4): at the dead, taken up; at the cemetery with them, the grave begun; or a day of keeping it.
        if (onArrival is VillagerState.FetchingTheDead or VillagerState.CarryingTheDead or VillagerState.KeepingTheCemetery)
        {
            ArriveOnTheCemeterysErrand(world, villager, onArrival);
            return;
        }

        // ⭐ THE CHAPEL (7B): a service begun, or the priest's day.
        if (ArriveAtTheChapel(world, villager, onArrival))
        {
            return;
        }

        // ⭐ THE GARDEN (7D): at the bed, the sowing or the lifting begins.
        if (onArrival == VillagerState.InTheGarden)
        {
            ArriveInTheGarden(world, villager);
            return;
        }

        // ⭐ THE HIVES (7C): a beekeeper at their apiary begins a day's tending.
        if (onArrival == VillagerState.TendingTheHives)
        {
            WalkToTheHives(world, villager);
            return;
        }

        // ⭐ THE TAVERN (W3): an evening begun, or the keeper's legs — at the store, the armful taken; at the tavern, put in.
        if (onArrival is VillagerState.AtTheTavern or VillagerState.FetchingAle or VillagerState.CarryingAle
            or VillagerState.KeepingTheTavern or VillagerState.FetchingForThePot or VillagerState.CarryingToThePot)
        {
            ArriveAtTheTavernsErrand(world, villager, onArrival);
            return;
        }

        // ⭐ THE LIBRARY (`library-borrowing.md §5.1`): paper taken, if it is still open.
        if (onArrival == VillagerState.AtTheLibrary)
        {
            ArriveAtTheLibrary(world, villager);
            return;
        }

        if (onArrival == VillagerState.WorkingABatch)
        {
            BeginBatches(world, villager);
            return;
        }

        if (onArrival is VillagerState.Quarrying or VillagerState.Mining)
        {
            BeginDigging(world, villager, onArrival);
            return;
        }

        if (onArrival == VillagerState.FetchingMaterials)
        {
            LoadMaterials(world, villager);
            return;
        }

        if (onArrival == VillagerState.Building)
        {
            RaiseTheBuilding(world, villager);
            return;
        }

        if (onArrival == VillagerState.CollectingForMarket)
        {
            LoadForTheRound(world, villager);
            return;
        }

        if (onArrival == VillagerState.StockingTheMarket)
        {
            PutItInTheMarket(world, villager);
            return;
        }

        if (onArrival == VillagerState.MakingFirewood)
        {
            BeginSplitting(world, villager);
            return;
        }

        if (onArrival is VillagerState.Sowing or VillagerState.Reaping)
        {
            ArriveInTheField(world, villager, onArrival);
            return;
        }

        if (onArrival == VillagerState.HaulingToFarm)
        {
            if (WorkplaceOf(world, villager) is { Kind: JobKind.Hunter })
            {
                PutTheCatchInTheLodge(world, villager);
            }
            else
            {
                PutTheHarvestInTheFarm(world, villager);
            }

            return;
        }

        if (onArrival == VillagerState.Cutting)
        {
            // ⭐ THE SEASON IS RE-ASKED ON ARRIVAL (D728), as the field's is (`ArriveInTheField`): a planting walk that set
            // out in autumn and arrives in winter finds the ground frozen, and does not start a stint it may not finish.
            // `SimWorld.Plant` refuses in winter anyway; this keeps the forester from standing on a tile for nothing.
            if (IsPlantingErrand(world, villager) && !SeasonRules.IsPlanting(world.Clock.Season))
            {
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                villager.State = VillagerState.Idle;
                Decide(world, villager);
                return;
            }

            villager.State = VillagerState.Cutting;

            // ⭐ PUTTING A TREE BACK COSTS MORE THAN TAKING ONE DOWN
            // (`forests-and-gathering.md`), which is the number that decides whether
            // over-clearing is a mistake or a shrug. Stated as a multiple of felling rather
            // than as a second tick count, so the two can never drift apart.
            //
            // ⚠️ AND IT IS THE ERRAND THAT COSTS THAT, NOT THE MODE (D142). This asked
            // `Mode == Plant`, which was right while the modes were exclusive and became
            // wrong the moment D137 made planting a second errand and the default: every
            // fell in the village started billing three times its own price, and nobody
            // could see it because the villager still walked to a tree and came back with
            // logs. `IsPlantingErrand` is the one place that decides, so the duration and
            // the outcome cannot disagree about which job is being done.
            villager.ActionTicksRemaining = world.BeginWork(
                villager,
                JobKind.Forester,
                IsPlantingErrand(world, villager)
                    ? VillageEconomy.PlantTicks(world.Config)
                    : world.Config.CutTicks);
            return;
        }

        // ⛔⛔ SOMEBODY WHO CAME IN TO GET WARM STAYS IN, AND THIS IS THE JITTER JOE HAS
        // WATCHED SINCE SHELTER SHIPPED (D45).
        //
        // **Found in his own audit trail, not in the suite** — the same file D154 came out of,
        // and the same shape. `TrySeekWarmth` has hysteresis on purpose: *"once they are here
        // they stay until they are properly warm, not merely until they are back under the line
        // they came in over."* **That promise was being overwritten one line later.** A villager
        // arriving at a hearth fell through to the tail of this method, and anyone still holding
        // logs was flipped straight to `HaulingToStore` and walked back out on the very next
        // tick — so they never thawed at all:
        //
        //   [t 425] Otto: hauling to a store -> going in to get warm at (-1, -1)
        //   [t 426] Otto: going in to get warm -> hauling to a store at (-1, 0)
        //   [t 437] Otto: hauling to a store -> going in to get warm at (-1, -1)
        //   [t 438] Otto: going in to get warm -> hauling to a store at (-1, 0)
        //
        // **One tick at the fire, every time, for the whole of winter.** On the map that is a
        // villager bouncing between two tiles; in the sim it is a man freezing to death beside
        // a lit hearth because his arms were full. Hattie crossed the seek-shelter line upward
        // **every two ticks for sixty ticks** in the same run.
        //
        // ⚠️ AND IT ALSO UNLOADED INTO THE WRONG LARDER. `NearestFire` returns *any* household's
        // hearth (§4.3 — a neighbour with a fire does not turn a freezing man away), while
        // `UnloadAtHome` posts to the villager's OWN household wherever they are standing. So
        // warming up at a neighbour's fire teleported an armful home. Both bugs die here,
        // because the answer to both is the same: **arriving at a fire is not arriving home.**
        if (onArrival == VillagerState.SeekingShelter)
        {
            villager.State = VillagerState.SeekingShelter;
            return;
        }

        // ⭐ BACK FROM A TEND, A WHOLE SPELL (D511). Arriving to rest otherwise lands as a spell-less
        // `Resting` that `Decide` re-asks on the next tick — and `TryTend` is asked as a rest
        // ends, so without this a farmhand would walk back and straight out again all summer.
        if (onArrival == VillagerState.Idle && villager.State == VillagerState.WalkingBackToTheSteading)
        {
            villager.State = VillagerState.Resting;
            villager.ActionTicksRemaining = world.Config.RestTicks;
            return;
        }

        // ⛔ THE STEADING IS NOT HOME (D511). `UnloadAtHome` posts to the household's larder wherever
        // they stand, so a farmhand arriving to rest at the farm must not run it — the neighbour's-
        // fire teleport (above) one building over. `RestPointFor` sends any load home, so this is
        // the guard rather than the route.
        bool atTheSteading = world.RestsAtTheSteading(villager)
            && villager.Tile == world.RestingPlaceOf(villager)
            && world.RestingPlaceOf(villager) != world.HomePlaceOf(villager);

        // Home. Anything in their arms goes into the larder — a gather brought back
        // directly, or an armful fetched from the granary.
        if (!atTheSteading)
        {
            UnloadAtHome(world, villager);

            // ⭐ Paper from the library is a letter once it is home (`library-borrowing.md §5.1`) — at their own door only.
            if (villager.CarryingPaper && villager.Tile == world.HomePlaceOf(villager))
            {
                world.WriteALetter(villager);
            }

            // ⭐ And the household's cart is parked at the door (`handcart.md §4`) — `RestPointFor` sends a pusher home,
            // never to the steading, so this is the one place a cart comes to rest. The works' cart never rests here (§13.2).
            if (PushingTheHouseholdsCart(villager))
            {
                ParkTheCart(world, villager);
            }
        }

        // Except what a larder is not for. Anyone who reaches their door still carrying
        // something turns round and walks it to a store, because a log in a larder is a log
        // nobody can ever spend — see UnloadAtHome for the twenty years this cost. It said
        // `CarriedLogs > 0`, which was the same sentence while logs were the only good that
        // could survive the unload; stone is the second (D211).
        if (villager.IsCarrying)
        {
            villager.State = VillagerState.HaulingToStore;
            return;
        }

        villager.State = onArrival == VillagerState.Idle ? VillagerState.Resting : onArrival;
    }
}
