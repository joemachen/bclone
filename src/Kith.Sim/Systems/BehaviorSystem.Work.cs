using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    private static bool TryHelpWithHarvest(SimWorld world, Villager villager)
    {
        if (!villager.CanWork)
        {
            return false;
        }

        GridPos? tile = world.NearestHarvest(villager.Tile, out Goods? heldBackBy, villager);
        if (tile is null)
        {
            // ⭐ AND A LIMIT SAYS SO RATHER THAN LOOKING LIKE NOTHING TO DO (D212). This is
            // D146's finding one control over: *"a hut whose ground is fully wooded because
            // the village stopped felling reads exactly like a hut that has run out of work,
            // and the answer — raise the limit — is nowhere near the panel unless the sentence
            // points at it."* A laborer standing about is the silent stall §1.1 forbids.
            if (heldBackBy is Goods enough)
            {
                villager.WorkNote = world.NothingLeftToClear(enough, villager);
            }

            return false;
        }

        villager.ErrandX = tile.Value.X;
        villager.ErrandY = tile.Value.Y;
        villager.State = VillagerState.Clearing;
        Travel(world, villager, tile.Value, VillagerState.Clearing);
        return true;
    }

    /// <summary>The first split of a stint at the block (D384).</summary>
    private static void BeginSplitting(SimWorld world, Villager villager)
    {
        // ⚠️ ASKED AGAIN AT THE BLOCK (D407). The woodcutter set out when the village wanted more,
        // and a hauler can carry a heap in while they walk — `AFirewoodLimitStopsTheWoodcutters`
        // caught two splits begun with the limit already held. The stint asks before every split
        // after the first; the first now asks too.
        if (!world.TheVillageWantsMoreFirewood())
        {
            villager.SplitsThisStint = 0;
            villager.State = VillagerState.TravelingHome;
            return;
        }

        villager.SplitsThisStint = 0;
        villager.State = VillagerState.MakingFirewood;
        villager.ActionTicksRemaining =
            world.BeginWork(villager, JobKind.Woodcutter, world.Config.SplitTicks);
    }

    /// <summary>
    /// The walk and the dig states of a face trade — the quarrier's and the miner's own (D281: a
    /// shared walk state misclassifies the errand). A face trade a mod adds walks as a quarrier.
    /// </summary>
    private static (VillagerState Walk, VillagerState Dig) FaceStates(JobKind trade) =>
        trade == JobKind.Miner
            ? (VillagerState.TravelingToMine, VillagerState.Mining)
            : (VillagerState.TravelingToQuarry, VillagerState.Quarrying);

    /// <summary>The trade a dig state belongs to.</summary>
    private static JobKind FaceTradeOf(VillagerState dig) =>
        dig == VillagerState.Mining ? JobKind.Miner : JobKind.Quarrier;

    /// <summary>
    /// The good a face trade digs, and the row that holds its pace (D449: a face's pace is the
    /// good's — <c>face_dig_ticks</c>, <c>face_per_dig</c>, <c>face_digs_per_stint</c>).
    /// </summary>
    private static GoodRow FaceRow(SimWorld world, JobKind trade) =>
        world.GoodsCatalog[TerrainRules.Yields(world.JobsCatalog.FaceOf(trade)!.Value)!.Value];

    /// <summary>The first dig of a stint at a face (D434, D449).</summary>
    private static void BeginDigging(SimWorld world, Villager villager, VillagerState dig)
    {
        JobKind trade = FaceTradeOf(dig);
        villager.DigsThisStint = 0;
        villager.State = dig;
        villager.ActionTicksRemaining =
            world.BeginWork(villager, trade, FaceRow(world, trade).FaceDigTicks);
    }

    /// <summary>
    /// What one dig brings this hand — the tool counted, vigour scaling it as it scales a gather
    /// (the face survives, so a tired hand simply digs less).
    /// </summary>
    private static int OneDig(SimWorld world, Villager villager, JobKind trade)
    {
        int dug = world.YieldFor(villager, trade, FaceRow(world, trade).FacePerDig) * villager.Vigour / 100;
        return dug < 1 ? 1 : dug;
    }

    /// <summary>The first batch of a stint at a batch trade's hut (D522; every batch trade's since W1).</summary>
    /// <remarks>
    /// ⛔ <b>An unknown trade throws</b> (W1, D792). Before W1 the trade was read back off the state with the baker as the
    /// default arm, so a fifth trade forgotten there would have baked.
    /// </remarks>
    private static void BeginBatches(SimWorld world, Villager villager)
    {
        JobKind trade = villager.BatchTrade
            ?? throw new InvalidOperationException($"{villager.Name} began a batch with no batch trade set.");
        Batch batch = (WorkplaceOf(world, villager) is Workplace hut && hut.Kind == trade ? world.BatchAt(hut) : world.BatchFor(trade))
            ?? throw new InvalidOperationException($"{villager.Name} began a batch for {trade}, which has no batch.");
        villager.BatchesThisStint = 0;
        villager.State = VillagerState.WorkingABatch;
        villager.ActionTicksRemaining = world.BeginWork(villager, trade, batch.Ticks);
    }

    /// <summary>To the school, or straight into a lesson when already there (D754).</summary>
    private static void GoToSchool(SimWorld world, Villager villager, Workplace school, VillagerState lesson)
    {
        if (villager.Tile == school.Tile)
        {
            BeginALesson(world, villager, lesson);
            return;
        }

        villager.State = VillagerState.WalkingToSchool;
        Travel(world, villager, school.Position, lesson);
    }

    /// <summary>A lesson at the school (D754) — a pupil's or a teacher's, <c>school_lesson_ticks</c> long.</summary>
    private static void BeginALesson(SimWorld world, Villager villager, VillagerState lesson)
    {
        villager.State = lesson;
        villager.ActionTicksRemaining = world.Config.SchoolLessonTicks;
    }

    /// <summary>The first forge of a stint at the smithy (D391).</summary>
    private static void BeginForging(SimWorld world, Villager villager)
    {
        villager.ForgesThisStint = 0;
        villager.State = VillagerState.Forging;
        villager.ActionTicksRemaining =
            world.BeginWork(villager, JobKind.Smith, world.Config.ForgeTicks);
    }

    /// <summary>
    /// Walk to this trip's gathering tile — or to the hut's own point when the tile IS the hut,
    /// so a forager on a bald ring still stands on the building (D354).
    /// </summary>
    private static void TravelToThePatch(SimWorld world, Villager villager, Workplace hut, GridPos patch)
    {
        if (patch == hut.Tile)
        {
            Travel(world, villager, hut.Position, VillagerState.Gathering);
        }
        else
        {
            Travel(world, villager, patch, VillagerState.Gathering);
        }
    }

    /// <summary>The start of a hunt where they stand (D384).</summary>
    private static void BeginHunting(SimWorld world, Villager villager)
    {
        villager.State = VillagerState.Hunting;
        villager.ActionTicksRemaining =
            world.BeginWork(villager, JobKind.Hunter, world.Config.HuntTicks);
    }

    /// <summary>
    /// Walk to this hunt's forest tile — or to the lodge's own point when the tile IS the lodge,
    /// so a hunter with no woods in reach still stands on the building (D354).
    /// </summary>
    private static void TravelToTheGame(SimWorld world, Villager villager, Workplace lodge, GridPos game)
    {
        if (game == lodge.Tile)
        {
            Travel(world, villager, lodge.Position, VillagerState.Hunting);
        }
        else
        {
            Travel(world, villager, game, VillagerState.Hunting);
        }
    }

    /// <summary>
    /// Back at the lodge with the catch (D384): the meat into its store, then the hide (D420), and
    /// the hunter decides again — the next hunt, or clearing the lodge when it is full. What the
    /// lodge will not take goes to a store (D385, never home).
    /// </summary>
    /// <remarks>
    /// ⭐ <b>THE HIDE GOES IN TOO</b> (D420, Joe's call (b)). It stayed in the hunter's arms from
    /// hunt to hunt until the lodge was full or they went home, and no stock limit could see it
    /// (`stock-limits-and-laborers.md §4.5`). Meat first: the room is shared and the meat is the
    /// trade. Every good in the arms, not leather by name — whatever a catch makes is the lodge's.
    /// </remarks>
    private static void PutTheCatchInTheLodge(SimWorld world, Villager villager)
    {
        if (WorkplaceOf(world, villager) is Workplace lodge)
        {
            // ⭐ 7E (`wild-split.md §5.2`): FOOD FIRST, whatever the kind — venison, boar, rabbit, wildfowl or the old meat — then the
            // rest. Until 7E it was `Goods.Meat` by name, the one food a catch could be.
            int intoTheLodge = 0;
            for (int g = 0; g < villager.Carried.Slots; g++)
            {
                var goods = (Goods)g;
                if (villager.Carried[goods] > 0 && world.GoodsCatalog.Edible(goods))
                {
                    int food = lodge.Store.Add(goods, villager.Carried[goods]);
                    villager.Carried.TryTake(goods, food);
                    intoTheLodge += food;
                }
            }

            for (int g = 0; g < villager.Carried.Slots; g++)
            {
                var goods = (Goods)g;
                int into = world.GoodsCatalog.Edible(goods) ? 0 : lodge.Store.Add(goods, villager.Carried[goods]);
                villager.Carried.TryTake(goods, into);
            }

            if (villager.IsCarrying)
            {
                // To a store, never home (D385) — the forager's rule, one trade over.
                villager.State = VillagerState.HaulingToStore;
                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior",
                        $"{villager.Name} put {intoTheLodge} of the catch down at {lodge.Name}, "
                        + $"{villager.Carried.Held} carried on — {world.Clock}.");
                }
                return;
            }
        }

        // ⭐ AND THEY STAND ON THE LODGE FOR THE TICK THEY PUT IT DOWN (D373; found D386). This
        // went straight to `Decide`, and the next hunt's first step, in the arrival's tick — so
        // the store rose with nobody on the building at any tick the view could draw (four of
        // fifteen rises read "nobody there"). The next tick's `Decide` sets off again.
        villager.State = VillagerState.Idle;
    }

    private static void BeginGathering(SimWorld world, Villager villager, SimConfig config)
    {
        villager.State = VillagerState.Gathering;
        villager.ActionTicksRemaining =
            world.BeginWork(villager, JobKind.Forager, config.GatherTicks);
    }

    // ---------------------------------------------------------------
    //  The farm (`specs/crops-and-orchards.md`)
    // ---------------------------------------------------------------

    /// <summary>Standing on the tile they set off for: start the work, or find another.</summary>
    /// <remarks>
    /// <b>The ground is re-asked on arrival, and every errand in this file that walks to a tile
    /// has learnt to do that.</b> A season can turn mid-walk, another farmer can take the row
    /// first, and a building can be marked over a standing crop (Joe's warn-and-allow ruling) —
    /// so the tile they set off for may not be the tile they find. Not an error: they go and
    /// find another, exactly as the clearing errand does.
    /// </remarks>
    private static void ArriveInTheField(SimWorld world, Villager villager, VillagerState work)
    {
        var tile = new GridPos(villager.ErrandX, villager.ErrandY);
        Terrain here = world.Map.TerrainAt(tile);

        // ⭐ And the reap re-asks the row (D1004, `store-limits-by-trade.md §5`): a farmer who set out before the village
        // had its grain turns back with nothing, as a quarrier does at a met stone row.
        bool stillTheWork = work == VillagerState.Sowing
            ? SimWorld.IsSowable(here) && SeasonRules.IsSowing(world.Clock.Season)
            : SimWorld.IsReapable(here) && world.MayReapToday() && world.MayReap(world.Crops.GoodOf(world.Map.CropAt(tile)));

        if (!stillTheWork)
        {
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            Decide(world, villager);
            return;
        }

        // ⭐ A QUARTER OF A TILE IS A QUARTER OF THE WORK (D369). D352 made a painted quarter a
        // quarter of a field for the yield; the sowing and the reaping still took a whole tile's
        // ticks, so a rim of slivers ate a spring for a quarter of the crop and the cap in
        // sixteenths could not reach the fence. The walk to the tile is still the walk.
        int ticks = work == VillagerState.Sowing ? world.Config.SowTicks : world.Config.ReapTicks;
        int painted = world.Zones.WorkGroundSubTilesOn(tile);
        if (painted > 0 && painted < SubTile.PerWholeTile)
        {
            int share = ticks * painted / SubTile.PerWholeTile;
            ticks = share < 1 ? 1 : share;
        }

        villager.State = work;
        villager.ActionTicksRemaining = world.BeginWork(villager, JobKind.Farmer, ticks);
    }

    /// <summary>
    /// Put a harvest into the farm's own store — <b>the first write to
    /// <see cref="Workplace.Store"/> in the project's history</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⛔ <c>Stockpile.Add</c> RETURNS WHAT IT ACTUALLY TOOK, AND THIS READS IT.</b> Not
    /// reading it is D96 exactly — 17,451 food deposited into a full granary and out of the
    /// world over fifty years — and D144 is the same shape one deposit path over, where every
    /// batch of firewood after the woodyard filled was destroyed at the doorstep. Both were
    /// invisible, and both were found by Joe playing rather than by the suite. <b>This path had
    /// never been exercised by anything</b>, so it has never had the chance to be got wrong,
    /// and it is the reason `crops-and-orchards.md §6` gives the farm's store a seam of its
    /// own.
    /// </para>
    /// <para>
    /// <b>What will not fit stays in their arms and walks on to a store</b> rather than going on
    /// the ground here. The farm buffer is a convenience; a full one is not a village with
    /// nowhere to put things, it is a village with a longer walk — which is exactly the
    /// behaviour <c>farm_store_cap</c> exists to create.
    /// </para>
    /// </remarks>
    private static void PutTheHarvestInTheFarm(SimWorld world, Villager villager)
    {
        if (WorkplaceOf(world, villager) is Workplace farm)
        {
            // Whatever grain the fields gave — every crop's good, so a second crop needs no
            // second arm here (D348).
            IReadOnlyList<Goods> grains = world.Crops.Goods;
            for (int i = 0; i < grains.Count; i++)
            {
                villager.Carried.TryTake(
                    grains[i], farm.Store.Add(grains[i], villager.Carried[grains[i]]));
            }
        }

        if (villager.IsCarrying)
        {
            HaulOrSetDown(world, villager);
            return;
        }

        // Empty-handed and standing at the farm: straight back to the rows.
        Decide(world, villager);
    }

    /// <summary>
    /// Set off with an armful of harvest — <b>to the nearest storage with room</b> (Joe).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THIS IS WHAT MAKES <c>farm_store_cap</c> MEAN SOMETHING.</b> Joe: *"the farmer
    /// reaps and hauls to the nearest available storage"* — nearest <em>with room</em>. The
    /// farm's own store is underfoot, so it wins while it has space and the walk is short;
    /// once it is full the granary is the nearest storage with room and the walk lengthens.
    /// The buffer is free, and running it dry is the market's job (§3.2).
    /// </para>
    /// <para>
    /// <b>One place decides, and that is the point.</b> A workplace store and a store building
    /// live in two lists with two id spaces (D36's seam), so the comparison has to be made
    /// somewhere; making it here — once, on the way out — is what stops it becoming a second
    /// way to find a store, which D145 names as the moment a control stops being safe.
    /// </para>
    /// </remarks>
    private static void HaulTheHarvest(
        SimWorld world, Villager villager, Workplace farm, Goods grain)
    {
        int carried = villager.Carried[grain];

        // ⛔ "WITH ROOM" MEANS ROOM FOR THE WHOLE LOAD, AND ASKING `IsFull` INSTEAD COST A
        // MEASUREMENT TO FIND. A tile of crop yields more than the buffer's entire capacity, so
        // a farm with one unit of space left counted as "not full", took that one unit, and the
        // farmer walked on to the granary with the rest — **two long walks for one tile**, and a
        // measured throughput of one tile a year against the four the economy budgets for.
        //
        // The spec's own words are *"the nearest available storage — nearest WITH ROOM"*, and
        // room for a fraction of an armful is not room. Asking the honest question makes the
        // buffer do what `farm_store_cap` was described as doing: it absorbs whole loads while
        // it can, and when it cannot the walk is long ONCE rather than one-and-a-half times.
        int toTheFarm = farm.Store.FreeSpace < carried
            ? int.MaxValue
            : world.TravelCost.Cost(villager.Tile, farm.Tile);

        // Storage with room, through the one door (D370) — never the market.
        StoreBuilding? store = world.NearestStorageWithRoomFor(villager.Tile, grain);

        int toAStore = store is null
            ? int.MaxValue
            : world.TravelCost.Cost(villager.Tile, store.Tile);

        // ⭐ AND IT SAYS WHY, BECAUSE THIS CHOICE IS INVISIBLE AND IT DECIDES THE HARVEST
        // (Joe, 2026-08-22: *"the farmer cant harvest as much as it sows"*). His run made
        // **27 hauls and not one of them to the farm** — and nothing in the trail said whether
        // the buffer was full, farther away, or never consulted, so answering it meant reading
        // the code and guessing. METHODOLOGY §4's rule is that every refusal writes its own
        // reason; this is a refusal.
        //
        // ⚠️ Guarded, because it is one line per reaped tile and the long acceptance runs
        // discard it (METHODOLOGY §4 — interpolation happens before the sink gets a say).
        if (world.Logs(LogLevel.Debug))
        {
            world.Log(
                LogLevel.Debug,
                "goods",
                $"{villager.Name} #{villager.Id}: {carried} {world.GoodsCatalog.NameOf(grain)} "
                + "from the field — "
                + $"{farm.Name} has {farm.Store.FreeSpace} free of {farm.Store.Capacity} "
                + $"(cost {(toTheFarm == int.MaxValue ? "no room" : toTheFarm.ToString())}), "
                + $"nearest store {(store is null ? "none" : store.Name)} "
                + $"(cost {(toAStore == int.MaxValue ? "unreachable" : toAStore.ToString())}).");
        }

        // Ties go to the farm, which is the reading that matches the sentence: the buffer is
        // underfoot, so "nearest with room" means the farm whenever the farm will have it.
        if (toTheFarm != int.MaxValue && toTheFarm <= toAStore)
        {
            villager.State = VillagerState.HaulingToFarm;
            Travel(world, villager, farm.Position, VillagerState.HaulingToFarm);
            return;
        }

        // Everything full, or no store at all: the ordinary path, which ends in a heap on the
        // ground rather than in goods leaving the world (D96).
        villager.State = VillagerState.HaulingToStore;
        HaulOrSetDown(world, villager);
    }

    /// <summary>
    /// Whether the errand this forester has walked out to is a <b>planting</b> one rather
    /// than a fell.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Both halves, in one place (D142).</b> D137 made planting a second errand rather
    /// than a different job — <em>trees first while any stand on their ground, bare tiles
    /// when none do</em> — and it named the two call sites that had to carry that. There
    /// were three, and the two that were changed each kept only half the rule:
    /// </para>
    /// <list type="bullet">
    /// <item>the <b>duration</b> asked the mode alone, so with planting on by default every
    /// <em>fell</em> in the village was billed at <c>PlantTicks</c> — three times its own
    /// price, invisibly, because the villager still walked to a tree and came back with
    /// logs;</item>
    /// <item>the <b>outcome</b> asked the tile alone, so a hut with planting switched
    /// <em>off</em> planted a sapling whenever the tree it had walked to was gone by the
    /// time it arrived.</item>
    /// </list>
    /// <para>
    /// <b>⭐ AND SINCE D146 THE TILE IS THE WHOLE ANSWER, because planting is no longer a mode
    /// that can be off.</b> Felling is the toggle now, and a hut that may not fell is only ever
    /// sent to bare ground — so <em>the errand is a plant exactly when the tile has no tree on
    /// it</em>, whatever stopped the felling. The mode test that D142 added here is gone
    /// because the state it guarded against no longer exists, and the guard that covered it
    /// is now <c>FellingOffMeansItNeverFells</c>.
    /// </para>
    /// <para>
    /// A hut with no ground of its own is the old tree-stand behaviour and never plants;
    /// that is the same guard <c>CompleteAction</c> puts round the tile path, so the two
    /// cannot disagree about which job is being done.
    /// </para>
    /// </remarks>
    private static bool IsPlantingErrand(SimWorld world, Villager villager)
    {
        Workplace? hut = WorkplaceOf(world, villager);

        if (hut is null || world.Zones.WorkGroundTiles(hut.Id) == 0)
        {
            return false;
        }

        return world.Map.TerrainAt(new GridPos(villager.ErrandX, villager.ErrandY))
            != Terrain.Forest;
    }
}
