using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    private static void Decide(SimWorld world, Villager villager)
    {
        SimConfig config = world.Config;

        // ⭐ THE WORKS' CART (`handcart.md §13.2`): a worker deciding afresh with no cart in hand is on no errand for one
        // (the fetch ended at the shelf or was broken off), and a pusher who no longer holds a seat at a market or a post
        // leaves the cart where it counts as back at its building — the household's death-and-move rule, one owner over.
        if (villager.CartForTheWorks
            && (!villager.PushingACart || !villager.CanWork || WorkplaceOf(world, villager) is not { IsACartOwner: true }))
        {
            LeaveTheWorksCartWhereItCounts(villager);
        }

        // ⭐ AND THE WORKS' BUSINESS FIRST WHILE THEIR CART IS IN HAND (`handcart.md §13.2`, §13.2b): the household's errands
        // wait while the works' cart is in hand, so a marketer never shops with the market's cart — it sleeps at their door
        // (§13.2b) but is never the household's. The trade's own branch: the next errand from here with the cart, or home with it.
        if (villager.CartForTheWorks && WorkplaceOf(world, villager) is { IsACartOwner: true } worksInHand)
        {
            // ⭐ A hut's cart in hand, pulled away by a need, goes back to the hut before anything else (`food-in-the-huts.md §5`).
            if (worksInHand.IsAHutCartOwner)
            {
                ReturnTheHutsCart(world, villager, worksInHand);
                return;
            }

            if (worksInHand.Kind == JobKind.Marketer)
            {
                WorkTheMarket(world, villager, worksInHand);
                return;
            }

            if (TryTrade(world, villager, worksInHand))
            {
                return;
            }

            // ⭐ Nothing to carry for the post and its cart still in hand — away from the post, a run that ended at a
            // storehouse: home with it for the night (`handcart.md §13.2b`). Parked at the post's door by `TryTrade` instead,
            // the flags are clear and the merchant's own branch below ends the day the ordinary way.
            if (villager.PushingACart)
            {
                GoHomeWithTheWorksCart(world, villager, worksInHand);
                return;
            }
        }

        // ⭐ ILL (W6, `health.md §5.5`): whatever they were doing is done by now — this is a fresh decision — so home to bed.
        // They fell ill wherever they were; they lie down only once there, so nothing is dropped and no errand broken.
        if (villager.SickDays > 0)
        {
            // ⭐ W6 piece 3 (`health.md §7.3`): a fever goes to an infirmary's bed instead, if one is free and in reach of home.
            world.TakeAnInfirmaryBed(villager);
            GoHome(world, villager);
            return;
        }

        // ⭐⭐ A BUILDER CARRYING WHAT THEIR SITE STILL WANTS TAKES IT THERE FIRST (D1264, Joe: *"All five, as recommended"* — A).
        // `LoadMaterials` ends a fetch Idle, so the next decision is a fresh one, and every errand of the house below came before
        // the builder's branch: in Ravenscar (Year 36) Evley loaded 9 logs for the market and was sent on her family's food fetch
        // with them in her arms — home, then the store, then the site, and the market's logs took 31 days. The family's errand
        // waits for one walk; the site's goods never go home.
        if (TryCarryToTheSite(world, villager))
        {
            return;
        }

        // ⭐ AT HOME WITH NOTHING IN HAND, THE JAR IS ASKED BEFORE ANY WORK IS (D782). Until D782 it was asked only where a
        // rest spell began — when the villager had run out of work — and a village whose every adult always had work never
        // went at all: Joe's two families ran dry in year 1 and stayed dry for five years, coming home forty times each.
        // Still never ahead of eating, warmth or the restock (all above the state switch in `ActOne`), and never off a job
        // under way: only somebody already standing at their own door, choosing what to do next.
        if (TryDrawWater(world, villager))
        {
            return;
        }

        // Eating was already handled by TryEat before anything got here.
        // Forage — but only if there is anything to forage, and only if this
        // villager is old enough to work. A child eats from the household store and
        // gives nothing back; that dependency is the whole reason childhood needed
        // households to exist first (D13).
        Household household = world.HouseholdOf(villager);
        // Two reasons to go out: my family is short, or the village is. Without the
        // second, a forager stops the moment their own larder is full, the granary
        // never fills, and a household with nobody foraging starves beside neighbours
        // who are resting on three hundred food.
        //
        // ⚠️ THE FIRST STAYS UNDER D385, AND IT WAS MEASURED (2026-09-16). Every load goes to a
        // store now, so "my family is short" no longer sends a forager home with the load — it
        // sends them to the granary their family will fetch from. Read as one reason only (the
        // village's want, with the larders' shortfall folded into it) the fixture's foragers
        // stopped at the target, the fetches drew it down as fast as they filled it, and the
        // birth gate — read from the stores — barely opened: twelve seeds read 155 / 207 / 44
        // against 244 / 270 / 24 with both reasons. A family's short larder is the reason the
        // village's food keeps coming.
        //
        // The village's half is measured against what the village has ROOM for, not
        // against what everyone alive would ideally have stored. Past the point where
        // the stores can hold a winter for everybody, the ideal is unreachable — and
        // an unreachable target means "go and forage" is the answer forever, which put
        // every hand on the berry patches and froze the village to death (see
        // SimWorld.TargetFoodForTheGranary).
        //
        // ROOM IS ASKED OF EVERY STORE THAT TAKES FOOD, NOT OF GRANARIES (D81). This
        // half used to be dead in a cold start — no granary, no room, so the only
        // reason to work was your own larder, and the household that filled theirs
        // first rested while their neighbours did everything.
        // AND WHAT THE VILLAGE HOLDS, NOT WHAT IS IN THE GRANARIES (D161) — the same
        // correction one store over: food buffered at a farm is food the village has.
        // ⭐⭐ AND A MET LIMIT STOPS THE JOB, WHICH IS JOE'S RULE IN HIS OWN WORDS
        // (2026-08-27): *"food workers should stop working if the food limit is hit… the limits
        // should dictate if a job keeps going. once limits are hit, the job is done until stores
        // fall below limits."*
        //
        // ⛔ THE SECOND ARM ALREADY OBEYED THE LIMIT AND THE FIRST NEVER DID (D216 landed half
        // of this). `FoodTheVillageHasRoomFor` reads the player's number, so *the village is
        // short* stopped at the limit — but *my family is short* did not, and a household below
        // its own target sent its forager out with the village's stores capped and full. That is
        // the one he felt.
        //
        // ⭐⭐ AND SINCE D399 THAT IS THE WHOLE OF IT: NOBODY PRODUCES FOOD FOR THEIR OWN LARDER.
        // Joe, after D398: *"foragers should also no longer go to work because their own family's
        // cupboard is low — only because the village wants food."* The second half of this
        // predicate is gone for every trade, so one sentence decides who goes to work: **the
        // village wants food, and the player's limit is not met.**
        //
        // ⭐ IT COSTS THE HOUSEHOLD NOTHING, and that is why it is safe rather than a starvation
        // risk: the village not wanting food means the stores are FULL of it, so the hungry
        // family's answer is the fetch errand a few lines below — walk to the granary and carry
        // an armful home — not another trip to the berry patch. **Gathering more food into a
        // village that has told you to stop gathering is the loop, not the remedy.**
        //
        // ⚠️ **THIS REVERSES D385's MEASURED CALL, AND THE NUMBERS ARE IN D399.** Taking the
        // household reason from foragers then read 155 / 207 / 44 against 244 / 270 / 24 — it
        // cost people, on a village without organic housing (D386), the harvest birth gate
        // (D387), tools (D391) or D398. Re-measured on today's code before it was typed.
        //
        // ⚠️ **The seat is kept, not cut** (Joe's call, over shrinking the quota): they are
        // still a forager, they still hold the job, and they fall through to labouring. Churning
        // the trade instead would throw away proficiency, which accrues per trade and is the
        // whole of Phase 3.
        //
        // ⚠️ `theVillageNeedsFood` keeps D398's name because that is what it asks; the old
        // `needsFood` is gone rather than redefined, so nothing reads a name that has quietly
        // changed meaning (D148's name-that-lies).
        // (Asked just below `job`, once the trade is known — D409.)

        // FETCH — before work, because a household with an empty larder has a more
        // pressing errand than its job.
        //
        // This is what replaced the two sharing policies (D30). Those moved goods
        // between houses by a rule the world enforced from nowhere; this is a person
        // walking to a building and carrying an armful back, which is the whole claim
        // D14 makes about distribution being work rather than a slider.
        //
        // It is also where D32's inequality actually lives: a household far from the
        // granary, or with nobody spare to send, eats worse than one beside it.
        // ⭐ Not a herdsman out with his flock (D1065): the household's ordinary errands are the others' while he is (`IsOutWithTheFlock`).
        // ⭐ Nor one the shearing is about to want, or wants (D1066, `KeptForTheShearing`).
        StoreBuilding? errand = villager.CanWork && !IsOutWithTheFlock(world, villager) && !KeptForTheShearing(world, villager)
            ? PlanFetch(world, villager)
            : null;
        if (errand is not null)
        {
            // ⭐ AND THE HOUSEHOLD'S HANDCART GOES WITH THEM, FROM THE DOORSTEP (`handcart.md §4`, Slice H) — the one
            // term in D668's shopping walk that was the village's to change: how much one person carries a trip.
            TakeTheCartFromTheDoorstep(world, villager);
            villager.State = VillagerState.FetchingFromStore;
            Travel(world, villager, errand.Position, VillagerState.FetchingFromStore);
            return;
        }

        // ⭐⭐ CLEARING OUT A STORE THE PLAYER ASKED TO BE CLEARED (Joe, 2026-08-26: *"storage
        // buildings must be 'emptied' first — another function to build"*). It sits here, after the
        // household's own larder and before anybody's trade, for the same reason the harvest brush
        // does: **a standing instruction the player left is work, and it outranks the job the
        // allocator happened to hand out.**
        //
        // ⭐ THE ERRAND IS ONLY THE OUTWARD LEG. They walk over, take an armful, and the ordinary
        // carrying logic does the rest — `HaulOrSetDown` finds the nearest store that will have it,
        // and the emptying store refuses everything, so **a load can never come straight back**.
        // *Two rules and no shuttling, rather than a second hauling system.*
        // ⛔⛔ AND THEY SAY SO (D768, Joe: "im seeing people bounce back and forth"). This walked them off under their
        // last state, so its continuation was that state's: Gargard kept "going in to get warm", the warmth rule saw a man
        // already coming in with a little cold, and turned him round at his door every tick of a winter. Every errand sets
        // its state before its first step; this one did not.
        if (villager.CanWork && PlanEmptying(world, villager) is StoreBuilding clearing)
        {
            villager.State = VillagerState.ClearingAStore;
            Travel(world, villager, clearing.Position, VillagerState.ClearingAStore);
            return;
        }

        Workplace? job = WorkplaceOf(world, villager);

        // ⭐ D409: `theVillageNeedsFood` (the paragraphs above FETCH), ASKED OF THIS TRADE'S OWN
        // GOOD. There is no food total to set any more (Joe: *"i dont think it makes sense to have
        // a 'food' overall limit + individual limits for each sub category"*); a hunter reads the
        // meat row, a fisher the fish row, a forager the forage row — the good the job's
        // `limited_by` names. With that row unset it is the village's derived need, as before.
        // ⭐ Asked only of the three trades whose branches below read it — the hunter, the fisher, the forager — at the same place
        // as before (D1284, the code review's finding 5): every other decision worked it out, larders and households and all,
        // and never looked at it.
        bool theVillageNeedsFood = job?.Kind is JobKind.Hunter or JobKind.Fisher or JobKind.Forager
            && (job is not null
                && world.JobsCatalog.LimitedBy(job.Kind) is Goods made
                && world.GoodsCatalog.Edible(made)
                    ? world.WantsMoreOf(made)
                    : world.TheVillageWantsMoreFood());

        // ⭐ A HAND WITH A JOB KEEPS A TOOL (D391, `tools-and-the-smith.md §3.5`). Before any
        // trade's own branch, so the rule is one line rather than one per trade: somebody holding
        // a job in a tool trade with nothing in their hands walks to the nearest store that has
        // one, whether or not the trade has work today. A tool is fetched once in `tool_uses`
        // actions, not once a half-larder, which is why it is not the household's errand and the
        // market does not stock it.
        // ⭐ AND A LABORER TAKES ONE THE TRADES CAN SPARE (D617, Joe: "all adults should"; his call: trades first) —
        // their clearing begins through `BeginWork` as a forester's does, so a tool in their hands already quickens it.
        if (job is not null ? TryFetchATool(world, villager, job) : villager.IsLaborer && TryFetchATool(world, villager, null))
        {
            return;
        }

        // ⭐ A COAT FOR EVERY ADULT (Joe, D659; `clothing.md §3.3`): the tool's errand one good over, for anyone past
        // childhood with none on their back — the carriers too, because walking is outdoors (D53). After the tool,
        // because a tool is the trade's and a coat is the person's; before the work, like the tool.
        if (TryFetchACoat(world, villager))
        {
            return;
        }

        // ⭐ A HANDCART FOR EVERY HOUSEHOLD (Joe, D672 call 1; `handcart.md §3`): the coat's errand one good over, for a
        // housed household with none — one fetcher at a time, from a store that racks tools. After the coat, because a
        // coat is the person's and a cart the household's convenience; before the work, like both. Once in a cart's
        // life, so it is not the household's half-larder errand and the market does not stock it.
        if (TryFetchAHandcart(world, villager))
        {
            return;
        }

        // ⭐ A PUPIL GOES TO SCHOOL, AND A TEACHER TEACHES (D754, `school-and-education.md §12` step 1) — after the
        // household's errands, a coat and a cart, before anybody's trade: a pupil has no trade, and a teacher's is this.
        // A day at a time: the walk, a lesson of `school_lesson_ticks`, the walk home — the smith's day, nothing made.
        if (villager.IsPupil && world.FindWorkplace(villager.SchoolId) is Workplace school && !school.IsSite)
        {
            GoToSchool(world, villager, school, VillagerState.AtSchool);
            return;
        }

        if (villager.CanWork && job is { Kind: JobKind.Teacher, IsSite: false })
        {
            GoToSchool(world, villager, job, VillagerState.Teaching);
            return;
        }

        // ⭐ THE TAVERN KEEPER (W3, `tavern.md §5.4a`; Joe's call 3B, 3a) — carries ale in from the stores while the tavern is
        // short of its stock, and otherwise keeps it, a day at a time.
        if (villager.CanWork && job is { Kind: JobKind.TavernKeeper, IsSite: false })
        {
            KeepTheTavern(world, villager, job);
            return;
        }

        // ⭐ THE PRIEST (7B, `faith-chapel.md §5.3`) — at the chapel, a day at a time, the keeper's shape with nothing to carry.
        if (villager.CanWork && job is { Kind: JobKind.Priest, IsSite: false })
        {
            LeadTheServices(world, villager, job);
            return;
        }

        // ⭐ THE GROUNDSKEEPER (W4, `cemetery.md §6`; Joe, D905) — buries the oldest of the dead there is room and a road for, and
        // keeps the cemetery, a day at a time, while it wants keeping. ⭐ Otherwise a laborer between (Joe's play note, D915,
        // reversing D905's "no laborer's fallback"): the seat stays theirs and they fall through to what any spare hand does.
        if (villager.CanWork && job is { Kind: JobKind.Groundskeeper, IsSite: false })
        {
            if (KeepTheCemetery(world, villager, job))
            {
                return;
            }

            villager.WorkNote = NothingToKeep;
        }

        // ⭐ THE BEEKEEPER (7C, `orchards-bees.md §5.6`) — the hives in spring and summer, a day at a time; ⭐ otherwise a laborer
        // between, the groundskeeper's shape: the seat stays theirs, and so do the bees.
        if (villager.CanWork && job is { Kind: JobKind.Beekeeper, IsSite: false })
        {
            if (TendTheHives(world, villager, job))
            {
                return;
            }

            villager.WorkNote = TheHivesAreLeft;
        }

        // ⭐ THE HERBALIST (W6 piece 2, `health.md §6.3`) — herbs home, then a remedy, then herbs to gather; ⭐ otherwise a laborer
        // between, the groundskeeper's shape: the seat stays theirs and they fall through to what any spare hand does.
        if (villager.CanWork && job is { Kind: JobKind.Herbalist, IsSite: false })
        {
            if (KeepTheHerbs(world, villager, job))
            {
                return;
            }

            villager.WorkNote = NothingForTheHerbalist;
        }

        // ⭐ THE SMITH (D391) — the woodcutter's shape, one good over: a stint at the forge while
        // a store within reach holds a forge's iron and firewood, the tools limit is not met, and
        // ⛔ the sheds hold what the homes want, because a forge that burns the winter's firewood
        // is a smith who freezes a household. Every reason it does not run names its store.
        if (villager.CanWork && job?.Kind == JobKind.Smith)
        {
            if (world.WhyTheForgeIsCold(job) is string cold)
            {
                villager.WorkNote = cold;
                if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager))
                {
                    GoHome(world, villager);
                }

                return;
            }

            villager.WorkNote = string.Empty;
            if (villager.Tile == job.Tile)
            {
                BeginForging(world, villager);
            }
            else
            {
                villager.State = VillagerState.TravelingToSmithy;
                Travel(world, villager, job.Position, VillagerState.Forging);
            }

            return;
        }

        // ⭐ THE MILLER AND THE BAKER (D522, `food-chain.md §4`) — the smith's stint, one recipe over: to
        // the hut while it has work, a batch at a time up to a day's stint. `WhyTheBatchWaits` is the one
        // place the reasons not to live, read here, after every batch, and by the card.
        // (The herbalist's batch is theirs to choose, above: never this branch's.)
        if (villager.CanWork && job is not null && job.Kind != JobKind.Herbalist && world.BatchFor(job.Kind) is Batch)
        {
            if (world.WhyTheBatchWaits(job) is string waits)
            {
                villager.WorkNote = waits;
                if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager))
                {
                    GoHome(world, villager);
                }

                return;
            }

            villager.WorkNote = string.Empty;
            world.SetBatchOf(villager, job.Kind, job);
            if (villager.Tile == job.Tile)
            {
                BeginBatches(world, villager);
            }
            else
            {
                villager.State = VillagerState.TravelingToABatch;
                Travel(world, villager, job.Position, VillagerState.WorkingABatch);
            }

            return;
        }

        // ⭐ THE QUARRIER AND THE MINER (D434, D449; `quarry.md §3.5`, `iron-mine.md §3.2`) — the
        // forester's walk to its own ground and the smith's stint, joined: to the cheapest face on
        // the workplace's seam, digging where they stand until the next dig would not fit their
        // arms, then to a store. The face is never spent. `WhyTheFaceIsIdle` is the one place the
        // reasons not to live.
        if (villager.CanWork && job is not null && world.FaceOf(job) is not null)
        {
            GridPos? face = world.WhyTheFaceIsIdle(job) is null
                ? world.NextFace(job, villager.Tile)
                : null;
            if (face is not GridPos at)
            {
                villager.WorkNote = world.WhyTheFaceIsIdle(job)
                    ?? $"No face {job.Name} can reach — its ground is not its seam, or nobody can walk to it.";
                if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager))
                {
                    GoHome(world, villager);
                }

                return;
            }

            (VillagerState walk, VillagerState dig) = FaceStates(job.Kind);
            villager.WorkNote = string.Empty;
            villager.ErrandX = at.X;
            villager.ErrandY = at.Y;
            if (villager.Tile == at)
            {
                BeginDigging(world, villager, dig);
            }
            else
            {
                villager.State = walk;
                Travel(world, villager, at, dig);
            }

            return;
        }

        // ⭐⭐ FISHING, AND IT SITS ABOVE FORAGING BECAUSE IT IS THE BETTER SOURCE (Joe,
        // 2026-09-02): *"fishing provides a consistent source of food that does not run out … a
        // step up from foraging in terms of food per worker. **Foraging is bottom of the totem
        // pole.**"*
        //
        // ⛔ AND IT WORKS IN WINTER, WHICH IS THE HALF THAT MATTERS MOST. A gatherer is gated on
        // `SeasonRules.IsGatherable` — nothing can be picked in winter (D44) — and a river does
        // not stop. **That is the real reason a fishery outranks a berry patch**, and it is the
        // answer D19 asked for: a village whose only raw food is foraged has one season in four
        // where its outlying households simply cannot feed themselves.
        //
        // ⚠️ No ring, no share, no thinning. `SharersOf` enrols anything with a
        // `GatheringRadius` in D260's competition, so a fishing hut deliberately has none — it
        // would otherwise start competing with FORAGER huts over TREES.
        // ⭐⭐ HUNTING IS ASKED BEFORE FISHING, WHICH IS BEFORE FORAGING — Joe's totem pole,
        // in the order the branches are written. A hunter with a lodge works it.
        //
        // ⚠️ NOT SEASON-GATED, and that is the point of the building rather than an oversight:
        // nothing can be picked in winter (D44), and game does not stop.
        bool canHunt = villager.CanWork && job?.Kind == JobKind.Hunter;

        // ⭐⭐ THE BUFFER IS THE PRODUCER'S FIRST (D370, Joe: *"it is first and foremost the
        // fisherman's job"*). A hut that cannot take another load sends its own worker to the
        // store with an armful before they hunt, fish or idle again — whether or not the village
        // wants more food, because meat in a lodge nobody can reach is D362's starvation game.
        // ⭐ The lodge's own handcart (`food-in-the-huts.md §5`, D965): fetched first when it has none and a store racks one.
        if (canHunt && TryFetchTheWorksCart(world, villager, job!))
        {
            return;
        }

        if (canHunt && TryClearOwnBuffer(world, villager, job!, onlyWhenFull: theVillageNeedsFood))
        {
            return;
        }

        // ⭐ AND OUT FOR THE HIDES UNDER A MET MEAT ROW (D708, Joe: *"if meat limit is met, keep hunters there for leather.
        // when leather and meat limits are met they can idle"*). The row's `also_limited_by` names leather; the buffer rule
        // above is unchanged, so a hunter out for the hides still carries an armful of the lodge's meat in first.
        bool forTheHides = canHunt && !theVillageNeedsFood && world.KeptWorkingForItsSecondGood(JobKind.Hunter);

        if ((theVillageNeedsFood || forTheHides) && canHunt)
        {
            villager.WorkNote = forTheHides ? world.SecondGoodNote(JobKind.Hunter) : string.Empty;

            // ⭐ INTO THE WOODS, NOT ONTO THE LODGE (D384). Joe: *"im not sure that hunters
            // spend any time at the hunting lodge or in the forest actually 'hunting'."* They
            // hunted standing on the lodge and re-armed in place; now each hunt walks to a
            // forest tile of the range (`AGameTileFor`), hunts there, and carries the meat back
            // to the lodge. The errand remembers the tile; the lodge itself when there is none.
            GridPos game = world.AGameTileFor(job!, villager, forTheHides);
            villager.ErrandX = game.X;
            villager.ErrandY = game.Y;
            if (villager.Tile == game)
            {
                BeginHunting(world, villager);
            }
            else
            {
                villager.State = VillagerState.TravelingToGame;
                TravelToTheGame(world, villager, job!, game);
            }

            return;
        }

        // A hunter with a full village says so, the same way a forager and a fisher do (D216).
        if (canHunt && !theVillageNeedsFood)
        {
            // D708: and when the hides are what the village has enough of too, the sentence says both.
            string hides = world.StockLimits.For(Goods.Leather) is int leather && world.HeldAgainstItsLimit(Goods.Leather) >= leather
                ? $", and its {leather.Grouped()} leather"
                : string.Empty;
            villager.WorkNote = world.WhyTheVillageWantsNoMoreOf(Goods.Meat) is string enough ? enough + hides : string.Empty;
        }

        bool canFish = villager.CanWork && job?.Kind == JobKind.Fisher;

        if (canFish && TryFetchTheWorksCart(world, villager, job!))
        {
            return;
        }

        // ⭐⭐ A CAST ONLY WHEN THE HUT CAN TAKE THE WHOLE CATCH (the economy review's F8, `food-in-the-huts.md §5b`, D1304; Joe: *"yes"*
        // to fixing the fish heap). A catch that did not fit went to a store in the fisher's arms, and when that store had filled
        // meanwhile — four fishers at 280 a cast and one granary set to take fish, Ashbourne; or none with room at all, Ravenscar —
        // onto the grass at its door, counted against the limit (D407), which then stood the fishers down anyway. Now a catch that
        // will not fit is never cast: the hut is carried in first, whether or not it is "full" by an armful's measure, and when no
        // store can take it the fisher stands down and says why (`WhyTheCatchWaits`). ⚠️ The catch is the cast's own number
        // (`NextCatchOf`: vigour, technique and tool, no dice), so the hut is asked about the catch it will really get.
        bool theCatchWillNotFit = canFish && world.TheNextCatchWillNotFit(job!, villager);

        if (canFish && TryClearOwnBuffer(world, villager, job!, onlyWhenFull: theVillageNeedsFood && !theCatchWillNotFit))
        {
            return;
        }

        if (theVillageNeedsFood && theCatchWillNotFit)
        {
            // Stood down: nothing cast, nothing set on the grass. Falls through to the ground's tidying, a harvest's help, or home.
            villager.WorkNote = world.WhyTheCatchWaits();
        }
        else if (theVillageNeedsFood && canFish)
        {
            if (villager.Tile == job!.Tile)
            {
                villager.State = VillagerState.Fishing;
                villager.ActionTicksRemaining =
                    world.BeginWork(villager, JobKind.Fisher, config.FishTicks);
            }
            else
            {
                villager.State = VillagerState.TravelingToWater;
                Travel(world, villager, job.Position, VillagerState.Fishing);
            }

            return;
        }

        // A fisher with a full village says so, the same way a forager does (D216).
        if (canFish && !theVillageNeedsFood)
        {
            villager.WorkNote = world.WhyTheVillageWantsNoMoreOf(Goods.Fish) is string full
                ? $"Nothing to fish for — {full}."
                : string.Empty;
        }

        // Foraging is a JOB, not something anyone wanders off and does. Held via
        // LabourSystem, which decides who works where and records why - and, since
        // there are several forage sites now, WHICH ONE.
        bool canForage = villager.CanWork
            && job?.Kind == JobKind.Forager
            && SeasonRules.IsGatherable(world.Clock.Season);

        if (theVillageNeedsFood && canForage)
        {
            // ⭐ INTO THE RING, NOT ONTO THE HUT (D384). Joe: *"im not sure that … foragers spend
            // any time … in the forest."* They gathered standing on the hut; now each trip goes
            // to a wooded tile near it (`AGatheringTileFor`), remembered as the errand so the
            // walk is not re-decided mid-leg. The hut itself when the near ring is bald.
            GridPos patch = world.AGatheringTileFor(job!, villager);
            villager.ErrandX = patch.X;
            villager.ErrandY = patch.Y;
            if (villager.Tile == patch)
            {
                BeginGathering(world, villager, config);
            }
            else
            {
                villager.State = VillagerState.TravelingToFood;
                TravelToThePatch(world, villager, job!, patch);
            }

            return;
        }

        // ⭐⭐ AND A FORAGER WHO IS NOT GATHERING SAYS WHY (D216). Joe, playing: *"if there are
        // trees marked for harvest, foragers will gather trees even though the food limit is not
        // yet met."* **Falling silently through to painted ground reads as *labour outranking a
        // profession*, which is not what happened and is not what the code does** — the harvest
        // branch sits below every job (D87) and this villager declined their own work first.
        //
        // What they declined it *for* is the thing that was invisible, and its two causes have
        // opposite answers: *raise the limit* against *build a granary*. METHODOLOGY §4 — every
        // refusal writes its own reason.
        if (canForage && !theVillageNeedsFood)
        {
            villager.WorkNote = world.WhyTheVillageWantsNoMoreOf(Goods.Produce) is string why
                ? $"Nothing to gather for — {why}."
                : string.Empty;
        }

        // Raising a building the player marked out (D43). Materials first, then work:
        // a builder standing on an empty footprint has nothing to build WITH, and
        // making them fetch it is what stops construction being a purchase.
        //
        // The job is the HUT now (D108) — `!job.IsSite` rather than the old
        // `job.Construction is not null`, which is the same test read the other way round
        // and was true of exactly the workplaces that are no longer staffed. The hut is not
        // passed on: which site they walk to comes from the build queue, not from where they
        // hold their job.
        if (villager.CanWork && job?.Kind == JobKind.Builder && !job.IsSite
            && WorkTheSite(world, villager))
        {
            return;
        }

        // Working the market — moving what is already made to where it is wanted
        // (D14). The only job that produces nothing, and the only one the village can
        // do entirely without.
        if (villager.CanWork && job?.Kind == JobKind.Marketer)
        {
            WorkTheMarket(world, villager, job);
            return;
        }

        // Splitting logs into firewood. The one job that can be blocked by something
        // other than the season or the worker: no logs in the village, no work at the
        // hut (D29). Checked here rather than on arrival so nobody walks over to find
        // the yard empty.
        if (villager.CanWork && job?.Kind == JobKind.Woodcutter)
        {
            // ⭐ A MET LIMIT STOPS THE WORK, NOT JUST THE HIRING (D139). Joe: *"the woodcutter
            // keeps making firewood way past the limit."* He was right, and the panel heading
            // says what it should have been doing all along — *"how much to keep before the
            // work stops"*.
            //
            // The limit only ever reached `LabourQuota`, which decides how many woodcutters the
            // village ASKS for. Since D109 the player's number is the one that staffs the hut,
            // so a woodcutter Joe posted himself went on splitting for ever and the limit never
            // touched them. Measured once the warehouse was big enough to show it:
            // **firewood settled at 401 against a limit of 40.**
            //
            // Checked here, where the work actually happens, so it holds however the villager
            // came to be standing at the hut. Not an idle villager — they fall through to the
            // spare work below, which is the same thing a woodcutter with no logs does.
            // ⭐⭐ AND NOT WHEN THE HOMES HAVE WHAT THEY WANT (D407). The limit
            // was the only thing asked here, so with none set a seated woodcutter split whenever
            // there were logs, and with the stores full the firewood went on the ground where no
            // count could see it. `TheVillageWantsMoreFirewood` is the one question.
            if (world.LimitIsMet(Goods.Firewood))
            {
                villager.WorkNote =
                    $"Nothing to split — you asked the village to keep "
                    + $"{world.StockLimits.For(Goods.Firewood)} firewood and it has "
                    + $"{world.HeldAgainstItsLimit(Goods.Firewood)} stored.";
            }
            else if (!world.TheVillageWantsMoreFirewood())
            {
                villager.WorkNote =
                    $"Nothing to split — the homes have the firewood they want, and the stores hold "
                    + $"{world.FirewoodTheVillageHas()}.";
            }

            // ⭐ AND NOT THE LOGS A BUILDING WAITS ON, ONCE THE WINTER'S FIREWOOD IS IN (D538, Joe: *"fix it"*;
            // `armful-and-meals.md §7a`). The player's limit wanted 400 and a founding's two houses waited at four
            // logs into a winter that killed all four founders — traced on shipped seed 2, 15 → 22 valleys of 100.
            // Under the derived need, fuel still comes first: `MaySplitLogs` says yes whatever a site is waiting on.
            else if (!world.MaySplitLogs())
            {
                villager.WorkNote =
                    $"Nothing to split — the {world.LogsInWarehouses()} logs in store are wanted for building "
                    + $"({world.LogsTheSitesStillNeed()} still to deliver), and the homes have the firewood they need.";
            }

            else
            {
            // The nearest warehouse that actually has a batch in it. Naming THAT warehouse rather
            // than "the warehouse" is the point of the refusal: with more than one, "the
            // warehouse has no logs" would be a sentence the player could not check.
            StoreBuilding? yard = NearestStoreWithLogs(world, job.Tile, config.LogsPerSplit);
            if (yard is null)
            {
                villager.WorkNote =
                    $"Nothing to split — no store within reach of {job.Name} has the " +
                    $"{config.LogsPerSplit} logs a batch needs.";

                // Idle from their trade, so they may tidy or help clear (D87, D96). This
                // branch returns early rather than falling through to the bottom of
                // Decide, so it has to ask — and a woodcutter with an empty yard is the
                // most idle person in a winter village, which is exactly who both errands
                // are for. Same order as the bottom of Decide, deliberately: two copies of
                // one ranking is how they come to disagree.
                if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager))
                {
                    GoHome(world, villager);
                }

                return;
            }

            villager.WorkNote = string.Empty;

            if (villager.Tile == job.Tile)
            {
                BeginSplitting(world, villager);
            }
            else
            {
                villager.State = VillagerState.TravelingToHut;
                Travel(world, villager, job.Position, VillagerState.MakingFirewood);
            }

            return;
            }

            // Held by the limit: idle from their trade, so they take spare work — the same
            // ranking a woodcutter with an empty yard takes, for the same reason.
            if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager))
            {
                GoHome(world, villager);
            }

            return;
        }

        // ⭐ THE FARM (`specs/crops-and-orchards.md`). Sow in spring, reap in autumn, and be a
        // spare pair of hands the rest of the year.
        //
        // Placed beside the forester because it is the same shape — a workplace whose extent
        // is painted ground, asking *which of my tiles do I work next?* — and below the
        // gathering branch because a family with an empty larder still forages first.
        //
        // ⚠️ THE SEASON IS ANSWERED BY `NextFieldToWork`, NOT HERE, and that is deliberate:
        // the same question decides the errand and the quota's demand
        // (`SimWorld.FarmerSeatsWithGroundToWork`), so the village cannot want farmers for
        // work the farmer would decline, nor decline work the village wanted. Two copies of
        // one ranking is how they come to disagree (D142's three call sites).
        if (villager.CanWork && job?.Kind == JobKind.Farmer)
        {
            // A farm's buffer is one load deep, so "cannot take another" and "worth clearing"
            // are the same question there (D171); the farmer runs it dry when the field does not
            // want them — out of season, or with nothing left to sow or reap.
            if (world.NextFieldToWork(job, villager.Tile) is null && TryClearOwnBuffer(world, villager, job, onlyWhenFull: false))
            {
                return;
            }

            if (world.Zones.WorkGroundTiles(job.Id) == 0)
            {
                villager.WorkNote = $"{job.Name} has no ground to work — paint some for it.";
            }
            else if (world.NextFieldToWork(job, villager.Tile) is GridPos field)
            {
                villager.WorkNote = string.Empty;
                villager.ErrandX = field.X;
                villager.ErrandY = field.Y;
                villager.State = VillagerState.TravelingToField;
                Travel(
                    world,
                    villager,
                    field,
                    world.MayReapToday()
                        ? VillagerState.Reaping
                        : VillagerState.Sowing);
                return;
            }
            else
            {
                // Nothing for them this tick, and each reason has a different fix — so each
                // gets its own sentence rather than one shrug (§1.1). The order matters: a
                // met limit is the reason the player cannot see from the farm's own panel,
                // which is D147's finding and why that marker was worth building.
                Goods? heldBack = world.MayReapToday() ? world.GrainHeldBackAt(job) : null;
                villager.WorkNote = heldBack is Goods grown
                    ? $"Not bringing the harvest in at {job.Name} — you asked the village to "
                      + $"keep {world.StockLimits.For(grown)} {world.GoodsCatalog.NameOf(grown)} and it has "
                      + $"{world.HeldAgainstItsLimit(grown)} stored. It stands until the village eats."
                    : SeasonRules.IsSowing(world.Clock.Season)
                        ? $"Every tile at {job.Name} is already sown."
                        : world.MayReapToday()
                            ? $"Nothing standing to reap at {job.Name}."
                            : $"{job.Name} is out of season — nothing to sow or reap.";
            }

            // Idle from their trade, so they tidy or help clear — the same ranking the
            // bottom of this method uses, and the same one a woodcutter with an empty yard
            // takes. Two copies of it is how they come to disagree, so it is the same order.
            if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager))
            {
                GoHome(world, villager);
            }

            return;
        }

        // Timber. Fellable year-round, unlike berries, so a logger still has
        // something to do in winter - which is part of why the job is worth holding.
        // ⭐ THE MERCHANT (D594, `trade.md §4.5`): what a boat left goes home; what is above the keep goes down.
        if (villager.CanWork && job?.Kind == JobKind.Merchant)
        {
            if (TryTrade(world, villager, job))
            {
                return;
            }

            if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager))
            {
                // ⭐ The day ends with the post's cart (`handcart.md §13.2b`): at the post's door it is taken home for the night.
                TakeTheWorksCart(world, villager, job);
                GoHomeWithTheWorksCart(world, villager, job);
            }

            return;
        }

        // ⭐ THE HERDSMAN (D593, `livestock.md §0.1`): a cull owed, winter's feeding, the growing seasons' hay.
        if (villager.CanWork && job?.Kind == JobKind.Herdsman)
        {
            if (TryKeepTheHerd(world, villager, job))
            {
                return;
            }

            // ⭐ Then out with the flock rather than home (D1065, `herd_stays_out`), spring to autumn.
            if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager) && !TryStayOutWithTheFlock(world, villager))
            {
                GoHome(world, villager);
            }

            return;
        }

        if (villager.CanWork && job?.Kind == JobKind.Forester)
        {
            // ⭐ A MET LIMIT STOPS THE FELLING AND NOT THE FORESTER (Joe, D146). D145 found that
            // D139's rule — *a met limit stops the work, not just the hiring* — had only ever
            // reached the woodcutter, and stopped the forester outright to match. Joe's
            // correction: *"a capped hut can replant. Priority should be replant → extra-hands
            // labour. It just shouldn't fell if it has met its cap."*
            //
            // **So the cap is not handled here at all any more.** It lives in `SimWorld.MayFell`
            // beside the felling toggle, because they are the same instruction at two distances,
            // and `NextGroundToWork` then hands back bare tiles to plant instead of trees to
            // fell. A capped hut works its way through its own ground putting it back, and only
            // reaches the spare-work branch below — tidying, clearing, home — once there is
            // nothing bare left. That ordering is Joe's, and it is the opposite of what I argued
            // for in D145.
            //
            // ⭐ A FORESTER'S HUT WORKS ITS OWN GROUND (D86, `forests-and-gathering.md`), where
            // a tree stand is an inexhaustible spot you stand on. So the question is which of
            // MY tiles to work next — a wooded one to fell, or a bare one to plant, depending
            // on the mode the player set. A hut with no ground painted yet falls through to the
            // stand behaviour below, which is what keeps this a no-op until somebody paints.
            if (world.Zones.WorkGroundTiles(job.Id) > 0)
            {
                if (world.NextGroundToWork(job, villager.Tile) is GridPos ground)
                {
                    villager.WorkNote = string.Empty;
                    villager.ErrandX = ground.X;
                    villager.ErrandY = ground.Y;
                    villager.State = VillagerState.TravelingToTrees;
                    Travel(world, villager, ground, VillagerState.Cutting);
                    return;
                }

                // Nothing of theirs left to do — every tile is already the way the player asked
                // for it. Said out loud, because a forester standing about is otherwise the
                // silent stall §1.1 forbids, and each of the three reasons has a different fix.
                //
                // ⚠️ THE ONE THAT NEEDED SAYING IS THE CAP (D146). A hut whose ground is fully
                // wooded because the village stopped felling reads exactly like a hut that has
                // run out of work, and the answer — *raise the limit* — is nowhere near the
                // forester's panel unless the sentence points at it.
                //
                // ⭐ AND WINTER IS A FOURTH (D728): bare ground it would otherwise be planting, in frozen ground. Said
                // first, because it is the reason whatever else holds — and it says when the work comes back.
                villager.WorkNote = !SeasonRules.IsPlanting(world.Clock.Season) && world.HasGroundToPlant(job)
                    ? $"The ground at {job.Name} is frozen — planting waits for spring."
                    : !world.MayFell(job)
                    ? job.Mode != WorkMode.FellAndPlant
                        ? $"{job.Name} is resting its wood — felling is switched "
                          + "off, and its ground is wooded again."
                        : $"{job.Name} has stopped felling — you asked the village "
                          + $"to keep {world.StockLimits.For(Goods.Logs)} logs and it has "
                          + $"{world.HeldAgainstItsLimit(Goods.Logs)} stored. Its ground is wooded again."
                    : $"Nothing bare left to plant at {job.Name} — its ground is wooded again.";

                if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager))
                {
                    GoHome(world, villager);
                }

                return;
            }

            // No ground painted: the legacy stand behaviour, felling a flat yield where they
            // stand. It answers to the same gate — a hut told not to fell does not fell here
            // either, and with no ground of its own there is nothing for it to plant instead.
            if (!world.MayFell(job))
            {
                villager.WorkNote =
                    $"{job.Name} is not felling, and has no ground to tend.";

                if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager))
                {
                    GoHome(world, villager);
                }

                return;
            }

            if (villager.Tile == job.Tile)
            {
                villager.State = VillagerState.Cutting;
                villager.ActionTicksRemaining =
                    world.BeginWork(villager, JobKind.Forester, config.CutTicks);
            }
            else
            {
                villager.State = VillagerState.TravelingToTrees;
                Travel(world, villager, job.Position, VillagerState.Cutting);
            }

            return;
        }

        // Clear ground the village painted, if there is nothing else to do (D87).
        //
        // ⭐ THE POSITION IS THE WHOLE RULE, and it is Joe's: "the harvest brush is only
        // for the jobless / laborers. Users with a specific job can harvest, but ONLY
        // when they are idle from their full-time job. They are just helping out on the
        // side. Their primary job comes first."
        //
        // Below every job branch and above resting is exactly that sentence in code.
        // Anybody who reaches this line has already declined their own work this tick —
        // a laborer who holds no job at all, a forager in winter, a forager whose larder
        // and village are both full, a woodcutter with an empty yard. Putting it any
        // higher would make felling outrank somebody's trade; any lower is resting.
        //
        // It is also the answer to the idle winter (D52, D66). Winter measured 86% idle
        // and the laborer shipped as a NAME because both errands proposed for them
        // occurred on 0.0% of ticks. This is work that was always on the map.
        //
        // ⭐ BUT A SWOLLEN BUFFER NOBODY IS WALKING TO COMES FIRST, FOR A LABORER (D1184, `food-reaches-the-table.md §3.3`): a load
        // already caught is nearer to being eaten than a tree. One claim a hut — D370's crowd answered by the claim, not the fence.
        if (TryCarryASwollenBuffer(world, villager))
        {
            return;
        }

        // ⭐ A HOLDING PEN'S WINTER (`holding-pen.md §5.3`; Joe's call 8, nobody seated: laborers carry the feed) — after a hut's swollen
        // buffer, before the garden and the ground: a beast that will starve in the snow is nearer harm than a tidy heap.
        if (TryCarryFeedToAPen(world, villager))
        {
            return;
        }

        // ⭐ THE KITCHEN GARDEN (7D, `fields-garden.md §5.2`; Joe's call 4, D1241): the household's own beds, in spring and autumn —
        // fallback work (D357), asked here where every trade has already declined, so it never takes a hand from a workplace.
        if (TryTendTheGarden(world, villager))
        {
            return;
        }

        if (TryHelpWithHarvest(world, villager))
        {
            return;
        }

        // Pick up a load somebody left lying about, if there is nothing else to do (D96).
        //
        // ⭐⭐ BELOW CLEARING NOW, AND THAT IS JOE'S CALL (2026-08-27: *"clearing first"*).
        //
        // It sat ABOVE clearing on the argument that *"a load already won is worth more than a
        // load not yet taken"* — which is a good argument and was wrong about the failure it
        // would cause. Tidying outranking clearing meant **one stubborn heap could consume the
        // entire spare labour force for ever**: in his Year-44 village, painted ground stopped
        // being cleared after **Year 3** and a granary marked out in Year 23 was never built,
        // because every idle hand spent its life walking to a heap it could not put down.
        //
        // ⚠️ The livelock that produced that heap is fixed at `StoreForTheLoad`, so this is
        // not the fix — it is the **blast radius**. A bug in hauling should cost the village
        // its tidiness, not its harvest, and the order is what decides which.
        //
        // It stays below every job for D87's reason, unchanged: anybody reaching this line has
        // already declined their own work this tick, so it needs no quota and no job kind.
        //
        // It has to be its own errand rather than a pull, and that is D96's gift rather than
        // its cost: goods on the ground are supply-invisible, so "the village wants more
        // food" cannot reach them — that question reads stores. "There is a load lying about;
        // take it to a store" reaches them, and needs no construction site to exist, which is
        // the second of D66's two missing errands arriving at last.
        if (TryTidyGround(world, villager))
        {
            return;
        }

        // ⛔ NOT THE BUFFERS (D370), FOR A JOB-HOLDER WHO DECLINED THEIR TRADE. D362 sent every spare
        // hand — laborers, and any job-holder who declined their trade this tick — to clear a buffer
        // at an armful, with no claim; one cast of fish is seven armfuls, and Joe watched *"so many
        // villagers run there to empty it."* ⭐ Amended by D1184: a LABORER carries a SWOLLEN buffer
        // nobody is walking to, one claim a hut (`TryCarryASwollenBuffer`, above the harvest).

        // Rest — at home, or at the steading (D511), if not already there.
        if (villager.Tile != RestPointFor(world, villager).ToTile())
        {
            villager.State = VillagerState.TravelingHome;
            Travel(world, villager, RestPointFor(world, villager), VillagerState.Idle);
            return;
        }

        // ⭐⭐ AND RESTING TAKES TIME NOW, WHICH IT NEVER DID (Joe, 2026-08-28): *"villagers should
        // idle when they aren't hungry, have no jobs to do, no school… maybe idle IS resting.
        // that will really decrease the productivity. i'm such a slave driver."*
        //
        // ⛔ **HE IS NOT: THE SIM HAD NO WAY TO SAY SOMEBODY WAS SIMPLY FINE.** `Resting` was the
        // last line of `Decide` and lasted exactly one tick, so a villager re-asked *"is there
        // anything at all?"* every tick for their whole life. **Idleness had no positive
        // definition — it was the absence of an answer** — which is why the D236 livelock could
        // eat the entire spare labour force for forty years and look like an ordinary village.
        //
        // ⭐ **A SPELL, NOT A SLIDER, AND IT REUSES THE ACTION CLOCK.** `rest_ticks` is how long
        // somebody sits before asking again. Nothing new is hashed: `ActionTicksRemaining` is
        // already state and already in the hash, so this adds a behaviour rather than a field.
        //
        // ⚠️ **IT DELIBERATELY DOES NOT INTERRUPT A JOB.** Only somebody who has run out of
        // things to do gets here — a forager mid-season never does. That is the smallest change
        // that gives the village visible slack, and widening it to working hours is one line
        // when Joe wants it.
        //
        // ⭐ **This is also where the pub goes.** A rest spell is a span of time with a place
        // attached; today the place is home, and a tavern or a church is the same span spent
        // somewhere worth walking to. **The social buildings need no new mechanism, only a
        // destination** — which is why doing this before them was the right order.
        //
        // ⭐⭐ AND THE WELL IS THE FIRST SUCH DESTINATION (D427). A rest spell about to begin at home
        // is where a household's water trip is offered — never ahead of eating, warmth, a larder
        // running empty or any work, because all of those were asked above this line.
        if (TryDrawWater(world, villager))
        {
            return;
        }

        // ⭐ And a summer farmhand at the steading tends instead, as a spell ends (D511).
        if (TryTend(world, villager))
        {
            return;
        }

        // ⭐ And a herdsman at home walks out to his herd, as a spell ends (D1060).
        if (TryTendTheHerdAfterARest(world, villager))
        {
            return;
        }

        // ⭐ The midsummer gathering, as a spell begins at home (W12, `specs/gifts.md §5.3`) — once a year, first.
        if (TryGoToMidsummer(world, villager))
        {
            return;
        }

        // ⭐ The midwinter fire (D1324) — midsummer's errand in the other half of the year.
        if (TryGoToTheMidwinterFire(world, villager))
        {
            return;
        }

        // ⭐ The family at the grave, as a spell begins at home (W4, `cemetery.md §6.3`) — before the tavern.
        if (TryVisitTheGrave(world, villager))
        {
            return;
        }

        // ⭐ A service at the chapel, as a spell begins at home (7B, `faith-chapel.md §5.4`) — after the grave, before the tavern.
        if (TryGoToTheService(world, villager))
        {
            return;
        }

        // ⭐ A child out with a parent, as a spell begins at home (`family.md §5`, D1373) — a gathering behind them, or their work.
        if (TryGoOutWithAParent(world, villager))
        {
            return;
        }

        // ⭐ And an evening at the tavern, as a spell begins at home (W3, `tavern.md §5.4b`) — after the water and the tend.
        if (TryGoToTheTavern(world, villager))
        {
            return;
        }

        // ⭐ And paper from the library, as a spell begins at home (`library-borrowing.md §5.1`) — after the tavern.
        if (TryFetchPaper(world, villager))
        {
            return;
        }

        villager.State = VillagerState.Resting;

        // ⭐⭐ EVERYBODY GETS THE SPELL, JOB OR NO JOB (Joe, 2026-09-02). *"I want villagers to
        // have an idle rest period, even in their respective work seasons."*
        //
        // ⛔ THIS WAS SCOPED TO `IsLaborer` UNTIL NOW, AND THE MEASUREMENT THAT SCOPED IT NO
        // LONGER REPRODUCES. D250 found that giving job-holders the spell cost a farm ten ticks
        // from its store **88% of what it sowed down to 74%**, while the farm beside its store
        // stayed at 95% — *"a cost that looks small on the average village is a cliff on the one
        // already stretched"*. **Re-measured 2026-09-02 on the same probe: 87% before and 87%
        // after, identical to the digit, and the near farm 93% → 93%.** Something between the two
        // slices — most likely D178's farm memory and the seat caps — took the cliff away.
        //
        // ⚠️ **AND THE PROBE WAS PROVED SENSITIVE BEFORE THAT ZERO WAS BELIEVED**, because an
        // instrument that cannot see a change reports no change (D181, D227). At `rest_ticks: 50`
        // the same farm moves **87% → 84%** and the near one 93% → 92%. *It responds when pushed;
        // it has nothing to report at three.*
        //
        // ⭐ **WHAT THIS ACTUALLY COSTS, MEASURED ON THE RIGHT INSTRUMENT.** The share of ticks a
        // job-holder spends in `Resting` is the WRONG number — `Idle` and `Resting` earn the same
        // idle rate in `SkillSystem`, so it cannot show what was lost. The right one is the share
        // spent **out on the work**, and across four shipped seeds it moves 77.9→77.6, 81.4→81.4,
        // 79.9→79.9 and 77.5→77.1 — **at most four tenths of a point, and one seed byte-identical.**
        //
        // ⚠️ Safe for hunger and cold **by structure, not by luck**: `TryEat` and `TrySeekWarmth`
        // both run ABOVE the `ActionTicksRemaining` gate in `ActOne`, and seeking warmth zeroes
        // the counter outright. `HearthSystem` reads position rather than state, and a rester is
        // on their own hearth tile — so this is mildly cold-PROTECTIVE. Staffing is `WorkplaceId`
        // throughout, so a resting villager still holds their seat.
        villager.ActionTicksRemaining = world.Config.RestTicks;
    }
}
