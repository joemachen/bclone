using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    /// <summary>Apply the effect of a timed action that just finished.</summary>
    private static void CompleteAction(SimWorld world, Villager villager)
    {
        if (FinishKeepingTheHerd(world, villager))
        {
            return;
        }

        switch (villager.State)
        {
            case VillagerState.Resting:
                // ⭐ A rest spell ends by asking again, and that is the whole of it. Nothing is
                // produced, consumed or moved — which is the point: this is the one action in
                // the game whose completion has no effect on the world.
                Decide(world, villager);
                return;

            case VillagerState.Tending:
                // ⭐ Tended, and back to the steading to rest (D511). Nothing is produced, grown or
                // learned — the field ripens exactly as it would have; the walk is the look.
                WalkBackFromTheField(world, villager);
                return;

            case VillagerState.DrawingWater:
                // ⭐ Drawn, the household's jar filled, and home (D427, D778). The jar is filled here,
                // where the drawing ends — nothing is seen carried home yet (`water-need.md §4`, the
                // art lane's pail) — so a drawer the cold breaks off fills nothing, and somebody goes again.
                if (world.WellCovering(new GridPos(villager.ErrandX, villager.ErrandY)) is Well drawnAt)
                {
                    drawnAt.Draws++;
                }

                FillTheJar(world, villager, "the well");

                villager.ErrandX = 0;
                villager.ErrandY = 0;
                GoHome(world, villager);
                return;

            case VillagerState.DrawingAtTheRiver:
                // ⭐ Drawn at the bank, the jar filled, and home (D779) — the well's completion without a well to count.
                FillTheJar(world, villager, "the river");
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                GoHome(world, villager);
                return;

            case VillagerState.Fishing:
            {
                // ⭐⭐ FLAT, AND THAT IS THE WHOLE OF WHAT A FISHERY IS (Joe): *"a consistent
                // source of food that does not run out."* No ring to read, no share to divide, no
                // tile to set back — the three things a gather does after this line and a cast
                // does not. **What it costs is the walk**, which the river charges by being 2.5%
                // of the valley and always at the edge.
                //
                // ⚠️ Vigour still scales it, like every other kind of work. An old fisher brings
                // back less than a young one, and the floor of one is on the PERSON — there is no
                // second condition here the way a bald ring is for a gatherer, because a river is
                // never bald.
                int caught = world.NextCatchOf(villager);

                // ⭐⭐ THE HUT'S OWN STORE FIRST, AND THE WALK ONLY WHEN IT WILL NOT FIT (Joe,
                // 2026-09-03: *"the fishing hut should have 300 storage space … the fisherman also
                // brings it to storage when it is full"*).
                //
                // ⭐ This is the farmhouse's rule one building over, and it is what makes the long
                // cast affordable: **a fisher who can put the catch down stays and casts again**,
                // so the trips saved pay for the ticks spent. The buffer is also what a marketer
                // comes for, so a fishery feeds the village without its fisher ever walking home.
                Workplace? at = WorkplaceOf(world, villager);
                world.RecordFoodProduced(Goods.Fish, caught);
                world.MadeAt(at, Goods.Fish, caught);
                int intoTheHut = at is null ? 0 : at.Store.Add(Goods.Fish, caught);
                int leftOver = caught - intoTheHut;

                // ⭐ F8 (D1304, `food-in-the-huts.md §5b`): and only while the hut can take the whole next catch — otherwise back to
                // `Decide`, which carries the hut in or stands the fisher down. A cast straight from here never asked.
                if (leftOver <= 0 && world.TheNextCatchWillNotFit(at!, villager))
                {
                    villager.State = VillagerState.Idle;
                    return;
                }

                if (leftOver <= 0)
                {
                    // ⚠️ STILL AT THE HUT, SO CAST AGAIN. Returning without a state change would
                    // leave them holding `Fishing` with no ticks, and `Decide` re-runs next tick
                    // and sends them back here — which works, but says nothing in the log and
                    // reads as a villager frozen mid-action to anybody watching the panel.
                    villager.ActionTicksRemaining =
                        world.BeginWork(villager, JobKind.Fisher, world.Config.FishTicks);

                    if (world.Logs(LogLevel.Debug))
                    {
                        world.Log(LogLevel.Debug, "behavior",
                            $"Caught {caught} fish, put down at {at!.Name} — {world.Clock}.");
                    }
                    return;
                }

                // The hut is full: carry what would not fit, the same way a farmer carries a
                // harvest their buffer could not take.
                villager.Carried.Receive(Goods.Fish, leftOver);

                // To a store, never home (D385) — the forager's rule, one trade over.
                villager.State = VillagerState.HaulingToStore;

                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior",
                        $"Caught {caught} fish, {intoTheHut} put down and {leftOver} bound for "
                        + $"{StoreForTheLoad(world, villager)?.Name ?? "the ground"}"
                        + $" — {world.Clock}.");
                }
                return;
            }

            case VillagerState.Hunting:
            {
                // ⭐⭐ WHAT THE WOODS AROUND THE LODGE ARE WORTH, THEN WHAT THE PERSON IS WORTH —
                // the forager's two-step, one building over. `HuntYieldAt` thins the yield by how
                // wooded the range is, so **where the player sites a lodge is the decision** and a
                // lodge in thin scrub is honestly worth less than one in deep woods.
                //
                // ⛔ IT COUNTS TREES WHOLE WHERE A FORAGER DIVIDES THEM. Nobody fells anything
                // here and a forager picking berries under the same trees takes nothing a hunter
                // wanted, so D260's shared-count rule has nothing to divide. **Two lodges sharing a
                // wood is a real question and it belongs to slice 2**, where game depletes — what
                // they would share is the ABUNDANCE, and that number does not exist yet.
                Workplace? lodge = WorkplaceOf(world, villager);

                // ⭐ 7E (`wild-split.md §5.2`; decided under Joe's overnight word): THE KIND IS THE GROUND THE HUNT ENDED ON — the deep
                // wood's venison, the edge's boar, the riverbank's wildfowl, the fields' rabbit — and its catch the kind's: the deer's
                // and the boar's today's hunt, thinned by the wood; the fowl's and the rabbit's a flat catch no felling thins.
                Goods kind = world.GameAt(new GridPos(villager.ErrandX, villager.ErrandY));
                int meat = lodge is null ? 0 : world.CatchOf(lodge, kind);
                meat = meat * villager.Vigour / 100;
                meat = world.YieldFor(villager, JobKind.Hunter, meat);
                meat = meat < 1 ? 1 : meat;

                // ⭐ THE FIRST ACTION IN THE GAME THAT MAKES TWO GOODS, and the hide is why hunting
                // was chosen over livestock (D3057): *"hides for clothing."* Nothing spends leather
                // yet — the tailor does, and does not exist — so it piles up, visibly, which is the
                // honest half of a dependency `specs/clothing.md` has carried since it was written.
                // ⭐ 7E: and only off a kind that has one — the deer and the boar; a duck or a rabbit brings none (call 2).
                int hide = world.GoodsCatalog[kind].Hides ? world.Config.LeatherYield * villager.Vigour / 100 : 0;
                hide = hide < 1 && world.GoodsCatalog[kind].Hides ? 1 : hide;

                // The lodge's own store first and the walk only when it will not fit — the
                // fishery's rule, which is the farmhouse's rule, and the reason all three exist:
                // the store underfoot fills first and the walk lengthens once it is full.
                //
                // ⚠️ THE MEAT DECIDES WHETHER THEY STAY, NOT THE HIDE. Leather is a tenth of the
                // load and a granary will not take it at all, so letting it drive the errand would
                // send a hunter home over a scrap while the meat sat in a full lodge.
                // ⭐ THE CATCH COMES BACK TO THE LODGE IN THE HUNTER'S ARMS (D384). The hunt
                // happens out in the woods now, so the meat is carried, and the lodge is where
                // it is put down — one visible tick on the building (D373) — before the next
                // hunt, or home when the lodge is full. The hide stays in their arms until they
                // pass a store, as it always did.
                if (hide > 0)
                {
                    villager.Carried.Receive(Goods.Leather, hide);
                    world.HeldLeather(hide);
                    world.MadeAt(lodge, Goods.Leather, hide);
                }

                // ⭐ A HUNT FOR THE HIDE LEAVES THE MEAT WHERE IT FELL (D1004; Joe: *"they should still hunt for leather and
                // discard the meat if the leather cap isn't reached"*). The meat row is met and the leather row is not — the
                // hide comes home, the meat lies in the woods as a carcass and rots, seen, never counted and never fetched.
                if (world.KeptWorkingForItsSecondGood(JobKind.Hunter))
                {
                    world.LeaveACarcass(villager.Tile, meat);
                    if (world.Logs(LogLevel.Debug))
                    {
                        world.Log(LogLevel.Debug, "behavior",
                            $"Took {hide} leather in the woods and left {meat} {world.GoodsCatalog.NameOf(kind)} where it fell — the village has its meat. {world.Clock}.");
                    }
                }
                else
                {
                    villager.Carried.Receive(kind, meat);
                    world.RecordFoodProduced(kind, meat);
                    world.MadeAt(lodge, kind, meat);
                }

                if (lodge is null)
                {
                    HaulOrSetDown(world, villager);
                    return;
                }

                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior",
                        $"Took {meat} {world.GoodsCatalog.NameOf(kind)} and {hide} leather in the {world.GoodsCatalog.SourceNameOf(kind)}, bound for {lodge.Name} "
                        + $"— {world.Clock}.");
                }
                villager.State = VillagerState.HaulingToFarm;
                Travel(world, villager, lodge.Position, VillagerState.HaulingToFarm);
                return;
            }

            case VillagerState.Gathering:
                // Vigour scales what a trip actually brings home. This is where
                // ageing stops being a countdown and starts being something the
                // player can watch: the same year's work yields less, so the
                // seasonal trip count climbs and the winter margin thins.
                // ⭐ WHAT THE PLACE IS WORTH, THEN WHAT THE PERSON IS WORTH
                // (`forests-and-gathering.md`). This read `world.FoodSource.YieldPerGather`
                // flat, because every gathering job was a berry patch and every berry patch
                // was the same. A gatherer's hut is worth what the trees in its ring say.
                //
                // **No workplace now means no food**, where it used to fall back to the
                // patch's flat yield. With the patches retired there is nowhere to gather
                // that is not a hut, so a gatherer with no hut is somebody standing in a
                // field — and paying them for it would be the last of the free food.
                Workplace? patch = WorkplaceOf(world, villager);
                int perTrip = patch is null ? 0 : world.GatherYieldAt(patch);

                // ⭐ And the tool in their hands (D391) — on the hut's number, which the card
                // quotes and which already counts the village's technique.
                perTrip = world.WithTool(villager, JobKind.Forager, perTrip);

                // ⭐ AND A GRADUATE'S BASKET IS FULLER (D761) — on what her strength brought, so an old graduate is both.
                int yield = SchoolGives.Load(world.Config, villager, perTrip * villager.Vigour / 100);

                // ⚠️ AND THE FLOOR OF ONE APPLIES TO VIGOUR, NOT TO THE GROUND. An old
                // gatherer still brings something back; a hut with no trees in its ring
                // brings back NOTHING, which is the whole of "no forest, no food" and the
                // rule Joe asked for by name. Flooring both together would have quietly made
                // a bald ring feed the village.
                if (yield < 1 && perTrip > 0)
                {
                    yield = 1;
                }

                // ⛔ EVERY LOAD TO A STORE, NEVER HOME (D385, Joe: *"go with (b)"*). Until D385
                // a forager brought the day's food home while their larder was below target and
                // to the granary only after — *"what a person would do"* — and it was exactly
                // the inequality D32 said the game must not be made of: *whose larder it is, an
                // accident of which house a forager was born in.* Measured over twelve seeds and
                // fifty years: 34 starved, not one of them in a household holding a forager's
                // seat. Food in a larder is invisible to the village besides — the birth gate,
                // the quota, the market and the food limit all read the stores — so two foragers
                // keeping their own families full read as a hungry village with an empty
                // granary. The forager's household shops like every other now, at half a larder
                // (D372), and inequality is distance and hands, as D32 asked.
                // ⭐ 7E (`wild-split.md §5.3`, call 4): the autumn's kinds — nuts off the deep wood, roots off its edge — and berries
                // and greens the rest of the year. The yield is the hut's, as before; only what it is changes.
                Goods foraged = world.ForageAt(new GridPos(villager.ErrandX, villager.ErrandY), world.Clock.Season);
                villager.Carried.Receive(foraged, yield);

                // ⭐ The ledger and barley's find through one door (W7, D824): `Foraged` records the food and learns
                // barley where the count crosses `barley_unlock_forage`.
                world.Foraged(yield, villager, foraged);
                world.MadeAt(patch, foraged, yield);
                villager.TotalGathers++;
                villager.GathersThisSeason++;

                // ⭐⭐ AND THE COPSE PAYS FOR IT (D257, Joe: *"the copse of wood isnt infinite"*).
                // Every so many trips, the nearest mature tree in the ring goes back to sapling —
                // so `GatherYieldAt` reads a thinner ring on the very next trip and `RegrowthSystem`
                // grows it back on its own sweep. **The equilibrium is emergent: work a hut harder
                // and it settles thinner.**
                //
                // ⚠️ COUNTED OFF THE FORAGER'S OWN TALLY RATHER THAN ROLLED, so nothing here
                // touches the RNG and no other system's draw order moves. It also makes the rate
                // scale with the number of foragers for free, which is the pressure Joe asked for:
                // seven hands on one hut thin it seven times as fast as one.
                int per = world.Config.GathersPerThinnedTile;
                if (patch is not null && per > 0 && villager.TotalGathers % per == 0)
                {
                    world.ThinTheRingOf(patch);
                }

                villager.State = VillagerState.HaulingToStore;

                // Individual gathers are DEBUG, not life log. A fifty-year life is
                // some six hundred foraging trips, and narrating each one buries the
                // handful of lines that actually tell the story — the seasons
                // turning, the winters surviving, the death. ClockSystem sums them
                // up per season instead.
                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior",
                        $"Gathered {yield} food, bound for " +
                        $"{StoreForTheLoad(world, villager)?.Name ?? "the ground"}" +
                        $" — {world.Clock}.");
                }
                return;

            case VillagerState.GatheringHerbs:
                FinishGatheringHerbs(world, villager);
                return;

            case VillagerState.TendingTheSick:
                villager.TendingWhom = 0;
                Decide(world, villager);
                return;

            // ⭐ A tick's wait at the hut done (call 13, D960): the day asked again from the top — a fever begun is seen now.
            case VillagerState.WaitingAtTheHut:
                Decide(world, villager);
                return;

            case VillagerState.Cutting:
                // ⭐ A FORESTER'S HUT WORKS A TILE; A TREE STAND IS A SPOT YOU STAND ON.
                // (`forests-and-gathering.md`, D86.) The stand yields forever, which is the
                // placeholder this replaces — its wood has a location and a quantity now, and
                // felling it takes it off the map where the player can see the gap.
                Workplace? wood_ = WorkplaceOf(world, villager);
                if (wood_ is not null && world.Zones.WorkGroundTiles(wood_.Id) > 0)
                {
                    var tile = new GridPos(villager.ErrandX, villager.ErrandY);

                    // ⭐ AND PLANTING IS THE ONLY THING IN THIS GAME THAT GIVES BACK (Joe).
                    // It carries nothing home, which is why it is a mode rather than a job:
                    // a forester who plants all year feeds nobody, and that is the trade the
                    // player is making when they switch it.
                    // ⭐ WHAT IS ON THE TILE DECIDES, AND SO DOES THE MODE (D137, corrected by
                    // D142). The tile half is why this cannot ask the mode alone —
                    // `NextGroundToWork` sends a tending forester to a standing tree while any
                    // remain, so a mode-only test would plant on top of the tree it just walked
                    // to. But the mode half went missing with it, and a hut reading
                    // *"Planting: off"* planted every time it arrived at a tile whose tree had
                    // gone in the meantime — the exact thing D137 set out to stop.
                    if (IsPlantingErrand(world, villager))
                    {
                        world.Plant(tile);
                        villager.State = VillagerState.Idle;
                        return;
                    }

                    (Goods felled, int fromTheTile) = world.Harvest(tile, villager);
                    world.MadeAt(wood_, felled, fromTheTile);
                    if (fromTheTile > 0)
                    {
                        // Vigour scales what they carry home in one go — the same way it
                        // scales a gather — and WHAT THEY CANNOT CARRY STAYS ON THE TILE.
                        // See the clearing case below for why the second half matters.
                        //
                        // ⚠️ THE `felled == Goods.Logs` TEST IS GONE (D211). A forester's work
                        // ground is painted by the player and may hold a seam, and the test
                        // meant the seam was spent for nothing — the clearing path's bug, in
                        // the second of the two felling paths D133 already found drifting.
                        // ⭐ A graduate carries more of it (D761) — never more than the tile held.
                        int carried = Math.Min(fromTheTile, SchoolGives.Load(world.Config, villager, fromTheTile * villager.Vigour / 100));
                        carried = carried < 1 ? 1 : carried;
                        villager.Carried.Receive(felled, carried);
                        LeaveTheRestOnTheGround(world, tile, felled, fromTheTile - carried);
                    }

                    villager.State = VillagerState.HaulingToStore;
                    HaulOrSetDown(world, villager);
                    return;
                }

                // Vigour scales timber the same way it scales berries: an ageing
                // woodcutter brings back less for the same day's walk.
                //
                // Read from the config rather than from `world.TreeStand`, which is deleted
                // with the stands (slice 5). It was always just `cut_yield` in a wrapper —
                // one stand's worth, read by every forester in the village.
                int wood = SchoolGives.Load(world.Config, villager, world.Config.CutYield * villager.Vigour / 100);
                if (wood < 1)
                {
                    wood = 1;
                }

                // Picked up, not banked. The logs go to the warehouse on the way home,
                // which is what makes them the village's rather than this family's.
                villager.Carried.Receive(Goods.Logs, wood);
                world.Felled(wood);
                world.MadeAt(wood_, Goods.Logs, wood);
                villager.State = VillagerState.HaulingToStore;
                HaulOrSetDown(world, villager);
                return;

            case VillagerState.Sowing:
                // ⭐ THE YEAR IS COMMITTED. Nothing is carried and nothing is produced — this
                // is the one action in the game whose whole payoff is two seasons away, which
                // is what makes spring a decision rather than a chore.
                //
                // The crop id is written beside the terrain (`crops-and-orchards.md §4`): the
                // triple says what STAGE the tile is at, the id says WHAT is growing on it,
                // and exactly one crop is defined so far. A field remembers what it grows.
                var sown = new GridPos(villager.ErrandX, villager.ErrandY);

                // ⭐ AT AN ORCHARD, A TREE (7C, `orchards-bees.md §5.2`): planted once, carrying its fruit and its year.
                if (WorkplaceOf(world, villager) is Workplace planting && SimWorld.IsOrchard(planting))
                {
                    world.PlantFruitTree(sown, planting.Grows);
                }
                else if (SimWorld.IsSowable(world.Map.TerrainAt(sown)))
                {
                    world.SetTerrain(sown, Terrain.Sown);
                    // ⭐ The crop is a ROW now (D348), and since W7 it is THE FARM'S CHOICE (`barley.md §4`):
                    // what its card says it grows, read here at the sowing and never at the reap — the tile
                    // carries what was sown, so a change in summer leaves this year's field what it was.
                    // A hand with no farm (it cannot sow without one) sows the default.
                    int choice = WorkplaceOf(world, villager)?.Grows ?? Workplace.DefaultGrows;
                    world.Map.SetCrop(sown, (byte)choice);
                }

                villager.ErrandX = 0;
                villager.ErrandY = 0;
                villager.State = VillagerState.Idle;
                return;

            case VillagerState.Reaping:
                // ⭐ AND THE HARVEST COMES IN. The tile goes back to bare `Field` and KEEPS ITS
                // CROP ID, so next spring knows what to put in it — the reaping and the
                // abandoning of a field are different events and only the second clears the id
                // (`GeneratedMap.SetCrop`).
                //
                // ⛔ IT DOES NOT GO THROUGH `world.Harvest`, AND THAT IS THE SEAM. `Harvest`
                // answers the harvest BRUSH — *what may a laborer clearing painted ground
                // take?* — and `Terrain.Ripe` is deliberately absent from
                // `TerrainRules.Yields` so that a laborer can never reap the farm. Two verbs
                // that look alike and must not share a door (`crops-and-orchards.md §6`).
                var reaped = new GridPos(villager.ErrandX, villager.ErrandY);
                villager.ErrandX = 0;
                villager.ErrandY = 0;

                Terrain standing = world.Map.TerrainAt(reaped);
                if (!SimWorld.IsReapable(standing))
                {
                    // Beaten to it, or built over between arriving and finishing. Not an error.
                    Decide(world, villager);
                    return;
                }

                // ⛔ Asked BEFORE the terrain is set back, and asked of the row: this is the
                // only place the reaped good is decided (D348). It was `Goods.Produce` by name.
                Goods grain = world.Crops.GoodOf(world.Map.CropAt(reaped));

                // ⭐ A TREE IS PICKED, NOT CUT (7C): back to a standing tree, its year kept; a field back to bare ground.
                bool picked = standing == Terrain.Fruiting;
                world.SetTerrain(reaped, picked ? Terrain.Orchard : Terrain.Field);

                // Vigour scales what a day's work brings home, the same way it scales a gather
                // and a fell — so a farm run by an ageing household feeds fewer people, which
                // is D12 arriving in the newest food source rather than being forgotten by it.
                // ⛔ The ground does not (D395, built in D470): a tile of crop is worth the same
                // everywhere in the valley.
                int crop = world.WithTool(villager, JobKind.Farmer, picked ? world.FruitYield() : world.CropYield())
                    * villager.Vigour / 100;

                // ⭐ AND THE PAINT SCALES IT (D352). A farm works every tile it has any paint on
                // — Joe: *"I want a fully round plot the same radius as the paintbrush"* — so a
                // tile at the edge of a round field may be a quarter of a field, and it yields a
                // quarter of a tile's crop. A whole-tile village multiplies by sixteen sixteenths
                // and is exactly what it was. Zero paint cannot happen on a ripe tile (the un-plough
                // takes the crop with the paint, D350) and is read as a whole tile if it does.
                int quarters = world.Zones.WorkGroundSubTilesOn(reaped);
                if (quarters > 0)
                {
                    crop = crop * quarters / SubTile.PerWholeTile;
                }

                // ⭐ AND THE BEES (7C, `orchards-bees.md §5.7`): a field or orchard tile within an open apiary's reach bears more.
                crop = world.WithTheBees(reaped, crop);

                villager.Carried.Receive(grain, crop < 1 ? 1 : crop);
                world.RecordFoodProduced(grain, crop < 1 ? 1 : crop);
                world.Reaped(grain, crop < 1 ? 1 : crop);
                world.MadeAt(WorkplaceOf(world, villager), grain, crop < 1 ? 1 : crop);

                if (WorkplaceOf(world, villager) is Workplace theirFarm)
                {
                    // ⭐ The last tile of the year: how much autumn is left is what the farm learns
                    // from (D361, `LearnFromTheAutumn`). Asked once per reap, of the farm's own tiles.
                    if (theirFarm.FieldClearedAtTick == 0 && world.StandingCropSixteenths(theirFarm) == 0)
                    {
                        theirFarm.FieldClearedAtTick = world.Tick;
                    }

                    HaulTheHarvest(world, villager, theirFarm, grain);
                    return;
                }

                villager.State = VillagerState.HaulingToStore;
                HaulOrSetDown(world, villager);
                return;

            case VillagerState.Clearing:
                // The tile is SPENT — that is D84's deposit rule, and the whole
                // difference between this and a tree stand. Vigour scales it the same
                // way it scales berries and timber: the same day's work brings back
                // less as somebody ages.
                var cleared = new GridPos(villager.ErrandX, villager.ErrandY);

                // ⭐ DESTROYED, NOT CLEARED (D493): nothing to carry and nothing left on the ground —
                // the goods are lost, by Joe's call — so the hand goes straight to the next mark.
                if (world.Zones.IsDestroy(cleared))
                {
                    villager.ErrandX = 0;
                    villager.ErrandY = 0;
                    if (world.Destroy(cleared))
                    {
                        if (world.Logs(LogLevel.Debug))
                        {
                            world.Log(LogLevel.Debug, "behavior",
                                $"{villager.Name} destroyed what stood at {cleared} — {world.Clock}.");
                        }
                    }

                    villager.State = VillagerState.Idle;
                    if (!TryHelpWithHarvest(world, villager))
                    {
                        GoHome(world, villager);
                    }

                    return;
                }

                (Goods goods, int amount) = world.Harvest(cleared, villager);
                villager.ErrandX = 0;
                villager.ErrandY = 0;

                if (amount <= 0)
                {
                    // Beaten to it between arriving and finishing. Not an error.
                    GoHome(world, villager);
                    return;
                }

                int taken = amount * villager.Vigour / 100;
                if (taken < 1)
                {
                    taken = 1;
                }

                villager.Carried.Receive(goods, taken);

                // ⭐ AND THE REST OF THE TREE STAYS WHERE IT FELL (D133).
                //
                // Joe, playing, after the larder leak was closed and it still felt wrong:
                // *"it still feels wrong — there's never enough wood but so many trees are
                // harvested."* This is why, and it was deliberate rather than a slip. The
                // comment on the forester's copy of this said it out loud: *"an ageing
                // forester fells the tree and brings back less of it."*
                //
                // **That reasoning is right for a gather and wrong for a fell, and the
                // difference is whether the source survives.** Scaling a berry harvest by
                // vigour is fine — the bush is still standing, and a tired picker simply
                // picks fewer. `Harvest` has already set this tile to Grass. The tree is
                // GONE from the map, so scaling what the villager carries did not mean they
                // took less: it meant the remainder stopped existing.
                //
                // At `vigour_min_percent: 55` an old villager destroyed 45% of every tree
                // they touched, and the player watched their woodland disappear into a
                // trickle of logs. Nothing in the game showed the loss, because a number
                // that is never written down cannot be read back.
                //
                // Vigour keeps its meaning — a weak villager still carries less in one
                // armful — and D96's ground stacks are exactly the machinery for the other
                // half: the timber lies on the tile until somebody fetches it.
                //
                // ⛔⛔ AND IT USED TO BE `goods == Goods.Logs ? ... : 0` ON BOTH LINES, WHICH IS
                // THE SAME LEAK ONE GOOD OVER (`goods-catalog.md §4.0`, D211). `Harvest` has
                // already spent the tile whatever was standing on it, so for stone or iron
                // nothing was carried AND nothing was left: **the yield simply stopped
                // existing.** Measured before the fix — eight painted seams of each cleared
                // inside two years, **zero stone and zero iron in the stores, and none on the
                // ground.** D133's own words, one good over: *"a number that is never written
                // down cannot be read back."*
                int left = amount - taken;
                LeaveTheRestOnTheGround(world, cleared, goods, left);

                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior",
                        $"{villager.Name} cleared {cleared} for {taken} {goods}"
                        + (left > 0 ? $", leaving {left} on the ground" : string.Empty)
                        + $" — {world.Clock}.");
                }

                villager.State = VillagerState.HaulingToStore;
                HaulOrSetDown(world, villager);
                return;

            case VillagerState.MakingFirewood:
                // Logs come out of the WAREHOUSE, which stands beside the hut — a woodyard.
                // That adjacency is the whole reason this is not a teleport, and a
                // test asserts the two buildings stay neighbours.
                //
                // It replaces a sweep across every household's private pile, which was
                // a warehouse in all but name and could not be seen, sited or reasoned about.
                StoreBuilding? woodyard = NearestStoreWithLogs(
                    world, villager.Tile, world.Config.LogsPerSplit);

                if (woodyard is null || !woodyard.Store.TryTake(Goods.Logs, world.Config.LogsPerSplit))
                {
                    // The yard emptied while they were working. Not an error: another
                    // woodcutter, or a house being raised, got there first.
                    villager.SplitsThisStint = 0;
                    villager.State = VillagerState.TravelingHome;
                    return;
                }

                world.LogsEverSplit += world.Config.LogsPerSplit;

                // D196's own example, and the first technique in the game: *"a master woodcutter
                // works out splitting lumber in a way that gives more cords."* The same log gives
                // more firewood once anybody alive has worked it out — and the whole village's
                // woodpile thins again when the last of them dies.
                int firewood = world.YieldFor(
                    villager, JobKind.Woodcutter, world.Config.FirewoodPerSplit) * villager.Vigour / 100;
                if (firewood < 1)
                {
                    firewood = 1;
                }

                world.MadeAt(WorkplaceOf(world, villager), Goods.Firewood, firewood);

                // Straight into the warehouse beside them, rather than home with the
                // woodcutter. Carrying the village's whole fuel supply back to one
                // house is what froze the household next door (D29), and the daily
                // sharing policy only existed to undo it.
                //
                // Back into the warehouse the logs came out of where it will take them, so a
                // woodyard stays one place rather than becoming a two-warehouse shuffle.
                //
                // ⛔ IT USED TO ASK ONLY WHETHER THE YARD WAS FULL, AND THAT PUT FIREWOOD IN
                // A STORE THE PLAYER HAD JUST SAID WOULD NOT TAKE IT (D144). Joe, playing:
                // *"my logs-only storage pile allowed firewood. I set it to logs-only as soon
                // as it was built."* A pile that takes logs is exactly what `NearestStoreWithLogs`
                // picks to split from, so the one store guaranteed to be chosen here was the one
                // his filter was about — **80 firewood in a pile set to logs.** `Accepts` is the
                // question, and this line asked `IsFull` instead: **D132's bug, one predicate
                // over**, and the third time a timber path has decided by something other than
                // what a store will hold.
                //
                // The fallback is the same one the full case always used, and it is now the
                // fallback for both reasons a yard can refuse — no room, and not allowed.
                StoreBuilding? wall =
                    woodyard.HasRoomFor(Goods.Firewood)
                        ? woodyard
                        : world.NearestStoreAccepting(
                            villager.Tile, Goods.Firewood, static store => store.HasRoomFor(Goods.Firewood));

                // ⚠️ AND WHAT WILL NOT FIT GOES ON THE GROUND RATHER THAN NOWHERE (D96). The
                // return value of `Add` was discarded, so a batch that overflowed the last
                // inch of a store was destroyed at the doorstep — the leak D96 closed for
                // every other producer and never for this one. A village whose stores are all
                // full or all filtered now has a visible heap of firewood beside the hut,
                // which is the signal to build somewhere to put it (D134).
                int stored = wall?.Put(Goods.Firewood, firewood) ?? 0;
                if (stored < firewood)
                {
                    world.SetDown(villager.Tile, Goods.Firewood, firewood - stored);
                }

                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior",
                        $"{villager.Name} split {firewood} firewood — "
                        + (stored > 0 ? $"{stored} into {wall!.Name}" : "no store would take it")
                        + (stored < firewood ? $", {firewood - stored} set down" : string.Empty)
                        + $" — {world.Clock}.");
                }

                // ⭐ A STINT, NOT A SPLIT (D384). Joe: *"woodcutters should be at the hut cutting
                // wood for a period of time."* One split and home was the rule, so a woodcutter
                // was seen at the block four ticks in every trip; now they split again where they
                // stand while the yard holds a batch and the village still wants firewood, up to
                // a day's four — the fisher's and the hunter's shape. Hunger still pre-empts.
                // ⛔ The walk is priced once per stint in `VillageEconomy.FirewoodStintTicks`.
                // ⛔ AND THE STINT ENDS WHEN THE SHEDS HOLD WHAT THE HOMES WANT, not only at the
                // player's limit: a hand that splits four times as fast turns the village's logs
                // into firewood nobody asked for, and the warehouse fills with it while the
                // builders wait for timber (trap 29's shape) — the no-seam founding fell 24 → 16
                // and the market-off village to one soul before this line.
                villager.SplitsThisStint++;
                if (villager.SplitsThisStint < world.Config.SplitsPerStint
                    && world.MaySplitLogs()
                    && NearestStoreWithLogs(world, villager.Tile, world.Config.LogsPerSplit) is not null)
                {
                    villager.ActionTicksRemaining =
                        world.BeginWork(villager, JobKind.Woodcutter, world.Config.SplitTicks);
                    return;
                }

                villager.SplitsThisStint = 0;
                villager.State = VillagerState.TravelingHome;
                return;

            case VillagerState.Quarrying:
            case VillagerState.Mining:
            {
                // ⭐ A FACE NEVER RUNS OUT (D84, D434, D449) — the stone or iron comes off the face
                // and the face stays its seam: no `Harvest`, no `SetTerrain`. Dig again where they
                // stand while the next dig fits their arms, the stint has digs left and the building
                // still has a reason to dig; then carry the lot to a store (D385).
                JobKind trade = FaceTradeOf(villager.State);
                GoodRow pace = FaceRow(world, trade);
                Goods good = (Goods)pace.Id;
                int cut = OneDig(world, villager, trade);
                villager.Carried.Receive(good, cut);
                villager.DigsThisStint++;

                // ⭐ The Rock's count, and its strike (W12, `specs/gifts.md §5.2`): a master miner's dig, the boxes ticked.
                if (trade == JobKind.Miner && good == Goods.Iron && cut > 0)
                {
                    world.NoteIronDug(cut, villager);
                }

                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior",
                        $"{villager.Name} dug {cut} {pace.Name} at ({villager.ErrandX}, {villager.ErrandY}) — {world.Clock}.");
                }

                Workplace? face = WorkplaceOf(world, villager);
                world.MadeAt(face, good, cut);
                bool anotherFits = villager.Carried[good] + OneDig(world, villager, trade)
                    <= SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity);
                if (face is not null
                    && anotherFits
                    && villager.DigsThisStint < pace.FaceDigsPerStint
                    && world.WhyTheFaceIsIdle(face) is null)
                {
                    villager.ActionTicksRemaining =
                        world.BeginWork(villager, trade, pace.FaceDigTicks);
                    return;
                }

                villager.DigsThisStint = 0;
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                villager.State = VillagerState.HaulingToStore;
                HaulOrSetDown(world, villager);
                return;
            }

            case VillagerState.Forging:
                // The woodcutter's arm, one good over (D391): the recipe out of the one store
                // that holds all of it (iron and firewood for an iron tool, stone and a log for a
                // stone one — §9.3), the tools into the nearest store that takes them, the rest
                // on the ground; then again while the reason to forge holds, up
                // to a day's stint. `WhyTheForgeIsCold` is the one place the reasons live, so a
                // stint ends for exactly the reasons it would not have started.
                if (WorkplaceOf(world, villager) is not Workplace smithy
                    || world.WhyTheForgeIsCold(smithy) is not null)
                {
                    villager.ForgesThisStint = 0;
                    villager.State = VillagerState.TravelingHome;
                    return;
                }

                // What the card says to forge, and its row's recipe (`tools-and-the-smith.md §9.3`).
                Goods made = smithy.ForgeGood;
                IReadOnlyList<MaterialCost> recipe = world.GoodsCatalog[made].ForgedFrom;
                StoreBuilding? ironmonger = world.NearestStoreForTheForge(villager.Tile, made);

                // ⭐ The firewood from the ironmonger, or — for a row fired from the woodpile — the nearest woodpile (`materials.md §13.4`).
                StoreBuilding? woodpile = ironmonger is null ? null : world.FiringForTheForge(villager.Tile, made, ironmonger);
                bool tookItAll = ironmonger is not null && woodpile is not null;
                for (int i = 0; tookItAll && i < recipe.Count; i++)
                {
                    StoreBuilding takenFrom = recipe[i].Goods == Goods.Firewood ? woodpile! : ironmonger!;
                    tookItAll = takenFrom.Store.TryTake(recipe[i].Goods, recipe[i].Amount);
                }

                if (!tookItAll)
                {
                    // Unreachable in practice — `WhyTheForgeIsCold` just re-found the store, and
                    // nothing moves between that line and this one — but the returns are read
                    // (D96, D144) rather than trusted, and a forge that could not take its input
                    // is a stint that ends, not a tool from nowhere.
                    villager.ForgesThisStint = 0;
                    villager.State = VillagerState.TravelingHome;
                    return;
                }

                int tools = world.YieldFor(villager, JobKind.Smith, world.Config.ToolsPerForge);
                if (tools < 1)
                {
                    tools = 1;
                }

                StoreBuilding? rack = ironmonger!.HasRoomFor(made) && ironmonger.Accepts(made)
                    ? ironmonger
                    : world.NearestStoreAccepting(
                        villager.Tile, made, store => store.HasRoomFor(made));
                int racked = rack?.Put(made, tools) ?? 0;
                if (racked < tools)
                {
                    world.SetDown(villager.Tile, made, tools - racked);
                }

                world.Forged(smithy, made, tools);

                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior",
                        $"{villager.Name} forged {tools} {world.GoodsCatalog.NameOf(made)} — "
                        + (racked > 0 ? $"{racked} into {rack!.Name}" : "no store would take them")
                        + (racked < tools ? $", {tools - racked} set down" : string.Empty)
                        + $" — {world.Clock}.");
                }

                villager.ForgesThisStint++;
                if (villager.ForgesThisStint < world.Config.ForgesPerStint
                    && world.WhyTheForgeIsCold(smithy) is null)
                {
                    villager.ActionTicksRemaining =
                        world.BeginWork(villager, JobKind.Smith, world.Config.ForgeTicks);
                    return;
                }

                villager.ForgesThisStint = 0;
                villager.State = VillagerState.TravelingHome;
                return;

            case VillagerState.WorkingABatch:
                FinishABatch(world, villager);
                return;

            // A lesson is a day's (D754): then home, as the smith goes home after a stint.
            case VillagerState.AtSchool:
            case VillagerState.Teaching:
                villager.State = VillagerState.TravelingHome;
                return;

            // ⭐ Paper taken (`library-borrowing.md §5.1`): home, the ordinary way — the letter is written at the door.
            case VillagerState.AtTheLibrary:
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                GoHome(world, villager);
                return;

            // ⭐ An evening spent (W3): home, the ordinary way — `GoHome`, never a rest at the tavern (HANDOFF's D513 trap: a
            // rest begun away from home unloads there and counts as work).
            case VillagerState.AtTheTavern:
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                GoHome(world, villager);
                return;

            // ⭐ A service sat through (7B, `faith-chapel.md §5.4`): home, the ordinary way, as an evening at the tavern ends.
            case VillagerState.AtTheService:
                GoHome(world, villager);
                return;

            // The day at the grave stood (W4 step 5): home, as an evening at the tavern ends.
            case VillagerState.AtTheGrave:
                GoHome(world, villager);
                return;

            // ⭐ The day at the midsummer gathering stood (W12, `specs/gifts.md §5.3`): home, the ordinary way.
            case VillagerState.AtTheGathering:
                GoHome(world, villager);
                return;

            // ⭐ The day at the midwinter fire stood (D1324): home, the ordinary way.
            case VillagerState.AtTheMidwinterFire:
                GoHome(world, villager);
                return;

            // ⭐ The illness's days lain (W6, `health.md §5.5`): up again — still run down until they eat something else.
            case VillagerState.SickInBed:
                villager.SickDays = 0;
                villager.BedAt = 0; // up from an infirmary's bed: home from here (W6 piece 3)
                if (villager.FeverDay > 0)
                {
                    // W6 piece 2: the fever ends when they get up (§6.1a).
                    villager.FeverDay = 0;
                    villager.TendedBy = 0;
                    world.SayTheFeverHasBroken(villager);
                }

                if (world.Logs(LogLevel.Debug))
                {
                    world.LogVillager(LogLevel.Debug, villager, "health", "is up again after an illness");
                }
                Decide(world, villager);
                return;

            // ⭐ The grave filled (W4): laid to rest if there is still a place, set down at the gate if not; then the day goes on.
            case VillagerState.Burying:
                if (WorkplaceOf(world, villager) is { Kind: JobKind.Groundskeeper, IsSite: false } burying)
                {
                    world.Bury(villager, burying);
                    if (!KeepTheCemetery(world, villager, burying))
                    {
                        Decide(world, villager); // nothing more here (D915): helping out
                    }

                    return;
                }

                world.SetDownTheDead(villager);
                GoHome(world, villager);
                return;

            // ⭐ The cemetery kept a day: the day asked again from the top (W4 step 6, D911) — hunger, cold and rest first, as for anyone;
            // otherwise another day there, not the walk home. Joe: the groundskeeper "tends the cemetery all year" (D905); the tavern
            // keeper's day-then-home spent a far cemetery's season on the road (3–4 days kept of 30, measured), and it wore regardless.
            case VillagerState.KeepingTheCemetery:
                Decide(world, villager);
                return;

            // ⭐ A garden bed sown or lifted (7D, `fields-garden.md §5.2`): on to the next, or the lift to a store.
            case VillagerState.InTheGarden:
                GardenBedDone(world, villager);
                return;

            // ⭐ A day at the hives (7C, `orchards-bees.md §5.6`): the honey in, an armful carried when there is one.
            case VillagerState.TendingTheHives:
                TendedADay(world, villager);
                return;

            // ⭐ The priest's day led (7B): home, as the tavern keeper and the teacher go.
            case VillagerState.LeadingTheServices:
                villager.State = VillagerState.TravelingHome;
                return;

            // The keeper's day kept: asked again — the ale may want fetching; otherwise home, as the teacher goes.
            case VillagerState.KeepingTheTavern:
                if (WorkplaceOf(world, villager) is { Kind: JobKind.TavernKeeper, IsSite: false } keeping && !villager.IsCarrying
                    && ((world.TavernWantsDrink(keeping) && world.StoreHoldingDrink(keeping.Tile) is not null)
                        || (world.PotWantsFood(keeping) && world.StoreHoldingFoodForThePot(keeping.Tile) is not null))) // 7G: the pot
                {
                    KeepTheTavern(world, villager, keeping);
                    return;
                }

                villager.State = VillagerState.TravelingHome;
                return;

            default:
                // A timed action finished in a state that has no completion effect —
                // that is the travel-delay case, which resolves on the next tick.
                return;
        }
    }

    /// <summary>
    /// A grind or a bake is done (D522, `food-chain.md §4.3–§4.4`): the input out of the one store that
    /// holds it (and, on a stint's first bake, the firewood that lights the oven), the output into the
    /// store it belongs in, the rest on the ground; then again while the reason to work holds, up to a
    /// day's stint. <c>WhyTheBatchWaits</c> is the one place the reasons live, so a stint ends for
    /// exactly the reasons it would not have started.
    /// </summary>
    private static void FinishABatch(SimWorld world, Villager villager)
    {
        if (WorkplaceOf(world, villager) is not Workplace hut
            || world.BatchAt(hut) is not Batch batch
            || world.WhyTheBatchWaits(hut) is not null)
        {
            villager.BatchesThisStint = 0;
            villager.State = VillagerState.TravelingHome;
            return;
        }

        // ⭐ DUG AT THE HUT (7H, `materials.md §5.1`): nothing taken — the clay comes out of the bank, and goes to a store as any batch's.
        bool dug = world.Batches.For(hut.Kind) is { Dug: true };

        // ⭐ KEPT AT THE HUT (W6 piece 2): the herbs off the hut's own shelf and the remedy back onto it — no store, no walk.
        if (world.Batches.For(hut.Kind) is { KeptAtTheHut: true })
        {
            if (!hut.Store.TryTake(batch.Input, batch.InputPerBatch))
            {
                villager.BatchesThisStint = 0;
                villager.State = VillagerState.TravelingHome;
                return;
            }

            hut.Store.Receive(batch.Output, batch.OutputPerBatch);
            world.Batched(hut, batch.Output, batch.OutputPerBatch);
            villager.BatchesThisStint++;
            if (villager.BatchesThisStint < batch.PerStint && world.WhyTheBatchWaits(hut) is null)
            {
                villager.ActionTicksRemaining = world.BeginWork(villager, batch.Trade, batch.Ticks);
                return;
            }

            villager.BatchesThisStint = 0;
            villager.State = VillagerState.TravelingHome;
            return;
        }

        // ⭐ The oven is lit once a stint, on its first bake (Joe, *"a little"*; §8.1 finding 6).
        int firing = villager.BatchesThisStint == 0 ? batch.Firing : 0;
        StoreBuilding? source = world.StoreForTheBatch(villager.Tile, batch);

        // ⭐ 7G (D1253): the firing from the input's own store, or — where that is a granary — the nearest woodpile.
        StoreBuilding? wood = source is null || firing == 0 ? source : world.FiringForTheBatch(villager.Tile, batch, source);
        if (dug)
        {
            source = null;
            wood = null;
            firing = 0;
        }

        bool took = dug || (source is not null
            && wood is not null
            && wood.Store[Goods.Firewood] >= firing
            && source.Store.TryTake(batch.Input, batch.InputPerBatch));
        if (took && firing > 0 && !wood!.Store.TryTake(Goods.Firewood, firing))
        {
            // Unreachable — the store was found holding both and nothing moved between — but the
            // returns are read (D96, D144): put the input back rather than bake on a cold oven.
            source!.Store.Receive(batch.Input, batch.InputPerBatch);
            took = false;
        }

        if (!took)
        {
            // Unreachable in practice, as the forge's — `WhyTheBatchWaits` just re-found the store.
            villager.BatchesThisStint = 0;
            villager.State = VillagerState.TravelingHome;
            return;
        }

        // ⛔ THE RECIPE, NOT `YieldFor` (D522). A tool's yield bonus is on what an action brings IN from
        // the valley; a mill or an oven brings nothing in, it turns one good into another — and 25 % more
        // flour out of the same wheat is grain made from nothing (measured on the first draft: 140 flour
        // baked into 160 bread). A tool and mastery make a batch QUICKER (`BeginWork`), never bigger.
        // ⭐ BUT A TECHNIQUE MAY (7G, `kitchen.md §0` call 9, decided under Joe's overnight word): *a better mill* and *a better oven*
        // are knowledge — the millstones dressed, the oven's heat held — and §2.7's own first example. 20 % more out of the same, set
        // only by a technique's row (`yield_bonus_percent`), never by a tool or mastery; read through the one rule every trade's does.
        int made = world.YieldWithTechnique(batch.Trade, batch.OutputPerBatch);

        StoreBuilding? shelf = world.StoreForTheOutput(villager.Tile, batch.Output, source);
        int shelved = shelf?.Put(batch.Output, made) ?? 0;
        if (shelved < made)
        {
            world.SetDown(villager.Tile, batch.Output, made - shelved);
        }

        world.Batched(hut, batch.Output, made, shelved > 0 ? shelf : null);

        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} made {made} {world.GoodsCatalog.NameOf(batch.Output)} from "
                + $"{batch.InputPerBatch} {world.GoodsCatalog.NameOf(batch.Input)}"
                + (firing > 0 ? $" and lit the oven with {firing} firewood" : string.Empty)
                + (shelved > 0 ? $" — {shelved} into {shelf!.Name}" : " — no store would take it")
                + (shelved < made ? $", {made - shelved} set down" : string.Empty)
                + $" — {world.Clock}.");
        }

        villager.BatchesThisStint++;
        if (villager.BatchesThisStint < batch.PerStint && world.WhyTheBatchWaits(hut) is null)
        {
            villager.ActionTicksRemaining = world.BeginWork(villager, batch.Trade, batch.Ticks);
            return;
        }

        villager.BatchesThisStint = 0;
        villager.State = VillagerState.TravelingHome;
    }
}
