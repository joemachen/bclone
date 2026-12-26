using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// Mark out a building. It exists as a site, not a building, until somebody raises it.
    /// </summary>
    /// <returns>The verdict; the site is only created when it allows.</returns>
    /// <remarks>
    /// ⭐ <b>Building over a standing crop is allowed and said out loud</b> — see
    /// <see cref="WarningForBuildingOverACrop"/>.
    /// </remarks>
    /// <summary>Mark a building out on a tile, its door toward the nearest store (D623, `doors.md §4.7`, Joe's call 4).</summary>
    /// <remarks>
    /// ⭐ <b>The facing nobody chose is the ghost's starting facing</b>, so a building marked without one — by a test, a
    /// harness, a player who never presses R — opens toward the village instead of north (46 % of Joe's buildings were
    /// never turned, `doors.md §3`). It turns only as <see cref="FacingTheFoundingSite"/> does, so its tiles are the
    /// ones it always covered: ⛔ until D623 this said <i>"every existing caller means facing north"</i>.
    /// </remarks>
    public PlacementVerdict Mark(BuildingKind kind, GridPos position) =>
        Mark(kind, AnchorOn(kind, position), FacingTheNearestStore(kind, AnchorOn(kind, position)));

    public PlacementVerdict Mark(BuildingKind kind, Point position) =>
        Mark(kind, position, FacingTheNearestStore(kind, position));

    /// <summary>Mark a building out, turned the way the player is holding it (D320).</summary>
    /// <remarks>
    /// ⭐ <b>An overload rather than a changed signature</b>, because every existing caller means
    /// "facing north" and saying so at ninety call sites would be noise. The facing rides on the
    /// construction site and reaches the finished building years later.
    /// </remarks>
    public PlacementVerdict Mark(BuildingKind kind, GridPos position, Angle facing) =>
        Mark(kind, AnchorOn(kind, position), facing);

    /// <summary>
    /// ⭐⭐ Mark a building out <b>where the player actually put it</b> (gridless 2c, D329).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The tile overload above is not a shim.</b> Everything the sim places itself — a home
    /// chosen inside a painted zone, the founding layout, the two free gifts — belongs on a tile
    /// centre and says so by calling it (Joe's call). **Only what the player places by hand is
    /// free**, and that comes through here.
    /// </remarks>
    public PlacementVerdict Mark(BuildingKind kind, Point where, Angle facing)
    {
        ChangedOutsideTheTick();
        GridPos position = where.ToTile();
        if (WhyNotYet(kind) is string locked)
        {
            return PlacementVerdict.No(locked);
        }

        PlacementVerdict verdict = CanBuildAt(kind, where, facing: facing);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        // A bridge marked at one point is a click (D549): a stone rebuild, or the drag's own refusal.
        if (BuildingsCatalog[kind]?.SpansWater == true)
        {
            return MarkBridge(kind, where, where);
        }


        BuildingRecipe recipe = BuildingRecipe.For(kind, Config);
        BuildingGift gift = BuildingGift.None;

        // ⭐ THE GIFT IS SPENT HERE, ON THE FIRST ONE MARKED. The villagers gathered the materials;
        // the crew still raise it, so the work stands and only the cost falls away.
        if (TheLibraryGiftCovers(kind))
        {
            AFreeLibraryIsOwed = false;
            gift = BuildingGift.Library;
            recipe = new BuildingRecipe(recipe.WorkTicks);
            Narrate("The timber and stone for the library were gathered by the village. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
        }

        // ⭐ AND THE TIER-2 GIFTS' (W12, `specs/gifts.md §5`): the fountain's and the Shining Rock's, asked of the row.
        if (TheFountainGiftCovers(kind) || TheShiningRockGiftCovers(kind))
        {
            if (TheFountainGiftCovers(kind))
            {
                AFreeFountainIsOwed = false;
                gift = BuildingGift.Fountain;
            }
            else
            {
                AFreeShiningRockIsOwed = false;
                gift = BuildingGift.ShiningRock;
            }

            recipe = new BuildingRecipe(recipe.WorkTicks);
            Narrate($"The stone for the {BuildingsCatalog[kind]!.Name} was gathered by the village. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
        }

        // ⭐ AND THE GREAT LIBRARY'S (W5, D922): asked of the row, as the library's is.
        if (TheGreatLibraryGiftCovers(kind))
        {
            AFreeGreatLibraryIsOwed = false;
            gift = BuildingGift.GreatLibrary;
            recipe = new BuildingRecipe(recipe.WorkTicks);
            Narrate($"The timber and stone for the {BuildingsCatalog[kind]!.Name} were gathered by the village. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
        }

        // ⭐ AND THE SMITHY'S (D444): the third gift, the same two rules — asked of the ROW (the trade
        // it employs), like the two around it, so a modder's forge can be the gift too.
        if (TheSmithyGiftCovers(kind))
        {
            AFreeSmithyIsOwed = false;
            gift = BuildingGift.Smithy;
            recipe = new BuildingRecipe(recipe.WorkTicks);
            Narrate("The timber and stone for the smithy were gathered by the village. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
        }

        // ⭐ AND THE CEMETERY'S (W4, D906, Joe: *"first free"*): the row with the fewest graves, the same two rules.
        if (TheCemeteryGiftCovers(kind))
        {
            AFreeCemeteryIsOwed = false;
            gift = BuildingGift.Cemetery;
            recipe = new BuildingRecipe(recipe.WorkTicks);
            Narrate($"The timber and stone for the {BuildingsCatalog[kind]!.Name} were gathered by the village. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
        }

        // ⭐ THE SAME GIFT, THE SAME PLACE, THE SAME TWO RULES (D252): the materials fall away and
        // the work stands, because a building that appeared finished would be the only one in the
        // game nobody built. Asked of the ROW, like the library's above.
        if (TheTownHallGiftCovers(kind))
        {
            ATownHallIsOwed = false;
            gift = BuildingGift.TownHall;
            recipe = new BuildingRecipe(recipe.WorkTicks);
            Narrate("The timber and stone for the founders' hall were gathered by the village. "
                + $"Nobody was asked to. {Clock.SeasonAndYear()}.", LogCategory.Discovery);
        }

        string name = NameFor(kind);

        // ⭐ THE VILLAGE CLEARS THE GROUND, THE PLAYER DOES NOT HAVE TO (Joe, D100).
        //
        // Marking anything on a tile that still has something standing paints that tile for
        // harvest, and the laborers who already do that work come and take it (D87). No new
        // machinery: the brush, the errand and the deposit rule all exist, and this simply
        // states the intent for them.
        //
        // "The user can if they choose to, but shouldn't have to" — so a player who clears it
        // by hand first sees exactly the same outcome, one step sooner.
        // ⭐ EVERY TILE IT WILL COVER (B5, D497), not the one it is filed under.
        bool groundIsBusy = AskForTheGroundUnder(FootprintOf(kind, where, facing), out IReadOnlyList<GridPos> asked);

        // ⭐ A FREE BUILDING IS NOT A CONSTRUCTION SITE, AND THAT IS THE POINT (D96, D108). It
        // costs nothing and owes no work, so a site for one would be a builder walking over to
        // a footprint to do nothing — and worse than pointless: D95 built the cart's refusal of
        // logs on top of a pile that WAS a site, and the window between marking one and it
        // standing left a forester with nowhere on earth to put a load. Nothing was built at
        // all, 0 homes. Raising it here closes that window rather than narrowing it.
        //
        // ASKED OF THE RECIPE, NOT OF THE KIND (D108). It read `kind == BuildingKind.Pile`,
        // which was true while the pile was the only free building and would have been the
        // sixth silent special case the day a second one arrived. "Does it cost anything?" is
        // the question this branch is actually asking.
        if (recipe.TotalMaterials == 0 && recipe.WorkTicks == 0)
        {
            // Clear ground: it stands now. Wooded ground: it stands the moment the wood is
            // gone, and THE CLEARING IS WHAT IT COSTS (D96) — which is still true, and is
            // now a price the village pays rather than an errand the player is sent on.
            if (!groundIsBusy)
            {
                RaiseFreeBuilding(kind, where, name, facing);
                Narrate($"{Capitalised(name)} was laid out on cleared ground. " +
                    $"{Clock.SeasonAndYear()}.", LogCategory.Building);
                return verdict;
            }

            var pending = new PendingBuilding(where, kind, facing);
            if (!_waitingOnTheGround.Contains(pending))
            {
                _waitingOnTheGround.Add(pending);
                BuildingGeneration++;
            }

            Narrate($"{Capitalised(name)} is marked out, and the ground is being cleared for "
                + $"it first. {Clock.SeasonAndYear()}.", LogCategory.Building);
            return verdict;
        }

        ConstructionSite raised = RaiseSiteFor(kind, where, name, recipe, forHouseholdId: 0, facing: facing);
        raised.ClearingAsked = asked;
        raised.Gift = gift;
        return verdict;
    }

    /// <summary>
    /// Mark out a house for a household that has none (D102).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Internal, because a house is not player-placed and that is settled (D42).</b> The
    /// player paints the neighbourhood and <see cref="Household.ChooseSite"/> picks the tile,
    /// because <c>MaxHomeToWorkTiles</c> is the bound the food economy is derived against.
    /// What D102 changes is only that the house then has to be built.
    /// </para>
    /// <para>
    /// It does not go through <see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/>: <c>ChooseSite</c> has already found
    /// painted, reachable, buildable ground and thrown if there was none, so asking again
    /// would be a second opinion that can only disagree.
    /// </para>
    /// <para>
    /// <b>⭐ AND THAT SENTENCE IS TRUE AS OF D111, WHICH IT WAS NOT WHEN IT WAS WRITTEN.</b>
    /// <c>ChooseSite</c> scored candidates with a ruler and only checked that a tile was not
    /// water — never that it was not <em>cut off by</em> water — so "reachable" was a claim
    /// nothing backed. It walks the shared cost field now, and the starter zone does too.
    /// The warning below is kept as the guard on that promise rather than removed as
    /// redundant: <b>it should never fire again, and that is exactly why it stays.</b>
    /// </para>
    /// </remarks>
    internal void MarkHome(int householdId, HomeSite site)
    {
        GridPos position = site.Front;

        // ⭐ A SITE IS A CLAIM (D386, `specs/organic-housing.md §3.4`): the plot is the household's
        // from the day the house is marked out, so the next family's chooser cannot take ground
        // under a house that is still a plan. Released if the site is abandoned or finished
        // for nobody. ⭐ AND THE FENCE IS FIXED THAT DAY (D388): the yard as it stands now is what
        // gets built, a log a tile on the recipe, and the brush never moves it afterwards.
        PlotShape plot = PlotFor(site.Front, site.Facing, householdId);
        List<GridPos> fenced = FencedTilesFor(plot);
        ClaimPlotFor(householdId, fenced, plot.Lane, plot.House);
        if (FindHousehold(householdId) is Household family)
        {
            family.WhyHere = site.WhyHere;
            family.FencedTiles = fenced;
        }

        int yardTiles = fenced.Count - plot.House.Count;

        // ⭐ AT THE CHOSEN TIER (`house-tiers.md §4.5`, D721): that row's recipe and work, with the fence. The cabin's words
        // and price are today's to the letter, so a village that never chose marks exactly what it always did.
        BuildingKind dwelling = HomesBuiltAs;
        BuildingRecipe recipe = HomeRecipeWithFence(yardTiles, dwelling);
        if (dwelling == BuildingKind.Home && IsAFoundersFirstHome(householdId))
        {
            recipe = new BuildingRecipe(recipe.WorkTicks, recipe.Materials.Where(m => m.Goods != Goods.Stone).ToArray());
        }

        string house = dwelling == BuildingKind.Home ? "a house" : WithArticle(BuildingsCatalog.NameOf(dwelling));
        string name = yardTiles > 0 ? $"{house} and {yardTiles} tiles of fence" : house;

        // ⚠️ AND WHEN THAT PROMISE IS BROKEN, SAY SO (D110). `ChooseSite` is supposed to have
        // found reachable ground, and in seed 11 of the twelve-seed arm it did not — a house
        // at (-1,-5), on the far bank, which no builder could ever walk to. It cost that
        // village its whole future and there was not one line in the log about it.
        //
        // Logged rather than refused, deliberately: refusing here would leave a roofless
        // family with no site and no explanation, which is the worse of the two silences. The
        // build queue skips what it cannot reach (see `NextToBuild`), so the damage is
        // contained; this is what makes the cause findable rather than the symptom.
        if (!TravelCost.CanReach(FirstHomeOrFoundingSite(), position))
        {
            Log(Logging.LogLevel.Warn, "placement",
                $"A house was sited at {position} for household {householdId}, and there is no "
                + $"route to it from the village — so nobody can ever build it. "
                + $"{Clock.SeasonAndYear()}.");
        }

        // ⭐ AND A HOUSE WITH NO YARD SAYS SO, AND WHAT TO DO (D1398): the chooser gives one up only when no spot on the paint has room.
        if (yardTiles < Config.HomeSmallestYardTiles && FindHousehold(householdId) is Household without)
        {
            string kept = yardTiles == 0 ? "without a yard" : $"with only {yardTiles} {(yardTiles == 1 ? "tile" : "tiles")} of yard";
            Narrate(
                $"The {without.Name} household is building {kept} — no painted spot they can take has room for one. Paint more land "
                + $"for houses, and the next family gets its yard. {Clock.SeasonAndYear()}.", LogCategory.Warning);
        }

        // The same rule every other site gets (D100): if something is standing here, the
        // village clears it, and nothing is built until it has — under BOTH of the house's tiles
        // (B5, D497; D496 measured 30 of 80 houses standing on a tree or rock under the other).
        AskForTheGroundUnder(HomeFootprintAt(site.Front, site.Facing), out IReadOnlyList<GridPos> asked);

        RaiseSiteFor(
            dwelling, HomeAnchorOn(site.Front, site.Facing), name, recipe, householdId,
            facing: site.Facing).ClearingAsked = asked;
    }

    /// <summary>
    /// ⭐ Whether a cabin marked for this household is one of the founders' own — which pays no stone (D1134, Joe: <i>"Founders'
    /// two homes free, every later cabin 6."</i>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A founding household (ids 1 to <c>starting_households</c>, given at the founding and never again) that
    /// has never stood in a home: the cold start's two houses, marked at tick 4. A founders' site abandoned and marked again is
    /// still theirs and still free; a household formed later, or a founding one that has had a home and moves, pays.
    /// </para>
    /// <para>
    /// <b>Why:</b> with every cabin at 6, a granary marked in the first spring took the opening's stone ahead of the founders'
    /// roofs — four rock tiles are ~48 stone, and the granary 30, the forager's hut 9 and two cabins 12 are 51 — and the
    /// founders froze in 4 of the 6 valleys that live in every arm, against none with the cabins free (D1134). That is D105's
    /// freeze, Joe's own, come back through a price.
    /// </para>
    /// <para>
    /// ⚠️ A founders' home the player pulls down (<c>PullDownWhatStandsAt</c> clears <see cref="Household.HomeRaisedAtTick"/>)
    /// is free again when it is marked anew — it is still the founders' home. Read from the household's own saved fields, so a
    /// loaded village answers the same.
    /// </para>
    /// </remarks>
    private bool IsAFoundersFirstHome(int householdId) =>
        Config.FoundersHomesFree
        && householdId >= 1 && householdId <= Config.StartingHouseholds
        && FindHousehold(householdId) is Household family
        && family.HomePosition is null && family.HomeRaisedAtTick == 0;

    /// <summary>
    /// Every building waiting to be raised, in the order the village will get to them (D104).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE ORDER IS THE ORDER THINGS WERE MARKED. Nothing else.</b> Workplace ids only
    /// ever increase, so "first marked, first built" needs nothing stored and no rule anybody
    /// has to learn — which is the whole of what a player expects from a queue.
    /// </para>
    /// <para>
    /// <b>It was briefly "everything the player marked, then the houses" (D102), and Joe's
    /// village froze to death because of it.</b> He marked a granary in his first spring; it
    /// went in front of two houses that had been waiting since tick 4, took every builder for
    /// forty logs and sixty ticks of work, and <b>nobody ever got a roof</b>. Measured, exactly
    /// as he played it: <b>0 alive, 4 frozen, 0 houses</b>, the granary stuck at 46 of 60 —
    /// against 4 alive and 2 houses in the same opening without it.
    /// </para>
    /// <para>
    /// <b>Marking order solves what D102's rule was for, without that.</b> The founding case
    /// it existed to fix — two houses marked at tick 4 starving the woodcutter's hut — comes
    /// out right anyway, because the player marks the hut at tick 0 and `HouseTheRoofless`
    /// does not run until tick 4. <b>The hut is simply earlier.</b>
    /// </para>
    /// <para>
    /// ⚠️ <b>What it does not solve, and the honest limit of it:</b> a hut marked in year
    /// twenty queues behind every house already waiting, and there is no way to say
    /// <em>"that one first"</em>. That is what an editable priority list is for (Joe), and
    /// this is the order it should default to.
    /// </para>
    /// <para>
    /// The list is rebuilt on each call rather than maintained, for the reason
    /// <see cref="HomeSiteFor"/> gives: a cached order is one more thing that can disagree
    /// with the world.
    /// </para>
    /// </remarks>
    public List<Workplace> BuildQueue()
    {
        var queue = new List<Workplace>();

        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is { IsFinished: false })
            {
                queue.Add(Workplaces[i]);
            }
        }

        // Rank first, then id — so a site nobody has touched sits where it was marked, and a
        // site the player moved sits where they put it (D105).
        queue.Sort(static (a, b) =>
        {
            int byRank = a.EffectiveQueueRank.CompareTo(b.EffectiveQueueRank);
            return byRank != 0 ? byRank : a.Id.CompareTo(b.Id);
        });

        return queue;
    }

    /// <summary>
    /// The site at the head of the build queue — what a builder walks out to (D108).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ The queue is what decides which site a builder goes to, and that is the whole
    /// of the rule.</b> Sites stopped being staffed when the hut arrived, so something had
    /// to say which one the crew works; making it the head of the queue means the player's
    /// ▲ Sooner / ▼ Later (D105) still moves real hands, and D102's guarantee — what the
    /// player marked before a house the village marked for itself — survives as marking
    /// order rather than as a rank the allocator applied. <b>The whole crew works the front
    /// of the queue</b>, which is what a queue means and what makes <em>"3rd of 5"</em> a
    /// sentence a player can plan against.
    /// </para>
    /// <para>
    /// <b>⚠️ A SITE NOBODY CAN WALK TO IS SKIPPED, NOT QUEUED BEHIND.</b> Measured, and it
    /// killed seed 11 of twelve: <c>ChooseSite</c> put a house at (-1,-5) on the far bank,
    /// and because the whole crew works the head of the queue, <b>every builder spent a
    /// century walking toward a place they could never arrive at</b> — eight sites behind it
    /// never raised, four households of eleven ever roofed, thirteen hundred logs in the warehouse,
    /// nobody starved, nobody frozen, the village simply aged out. That is the silent
    /// unrecoverable death §0.1 rules out.
    /// </para>
    /// <para>
    /// <b>It is the same question <see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/> refuses on</b>, asked from the same
    /// anchor — so a site the player could never have marked cannot arrive by another door and
    /// stop the village building. <b>The site that produced it should never have been marked</b>
    /// (see <see cref="MarkHome"/>); skipping it here is the belt to that braces, because one
    /// impossible footprint must not be able to cost a village its whole future.
    /// </para>
    /// <para>
    /// <b>One pass and no allocation</b>, unlike <see cref="BuildQueue"/>, which sorts. This
    /// is asked by every builder on every tick, and the suite has already been taught once
    /// what a per-tick per-villager scan costs (D87 — four minutes to over ten).
    /// </para>
    /// </remarks>
    /// <summary>
    /// The first site in the queue that a builder could actually put a day's work into.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ D135, and it is head-of-line blocking.</b> <see cref="NextToBuild"/> answers *what
    /// is first*, which is what the player's queue means and what materials should chase. Every
    /// builder asked only that — so when the head was short of timber and no store had any,
    /// **every builder in the village stood still**, however many sites behind it were stocked
    /// and ready. Measured: *"a house — 30 logs delivered, 0 still wanted"* sat untouched for
    /// three years while the builders shuttled for the site in front of it.
    /// </para>
    /// <para>
    /// Joe watched the same thing and described it exactly: <i>"the builder shouldn't just sit
    /// at the building waiting."</i> His woodcutter's hut was *"Queue: 1st of 3"* at 12 of 25
    /// logs with *"Work: 0 of 40 ticks done"*, and two sites queued behind it.
    /// </para>
    /// <para>
    /// <b>⚠️ THIS DOES NOT REORDER THE QUEUE, and that distinction is D102's.</b> Marking a
    /// granary in the first spring once jumped it ahead of two houses and killed the village,
    /// so the queue decides <em>where scarce timber goes</em> and still does — fetching always
    /// serves the head. What this changes is only what a builder does with time they would
    /// otherwise spend standing next to a site they cannot advance. Priority over materials,
    /// not over labour.
    /// </para>
    /// </remarks>
    /// <summary>Whether anywhere in the village is holding this good right now.</summary>
    public bool AnyStoreHolding(Goods goods)
    {
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Gives(goods) && StoreBuildings[i].Store[goods] > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The site a builder should serve right now — <b>the first in queue order they can
    /// actually advance</b> (D213).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⛔ D135'S BUG, ARRIVING THROUGH A SECOND MATERIAL.</b> That decision gave a builder
    /// somewhere to go when the head of the queue was starved — *"the builder shouldn't just sit
    /// at the building waiting"* — and it asked <see cref="NextBuildableSite"/>, which only ever
    /// answers with a site that <b>already has everything</b> and is merely short of work. While
    /// timber was the only material that was nearly always true: the village makes logs, so a
    /// starved head was rare and short-lived.
    /// </para>
    /// <para>
    /// <b>Stone is not like that.</b> Nothing produces it until the player paints a seam, so
    /// *"the head wants something the village has not got"* is the NORMAL state of a fresh
    /// village — and the head then blocked every site behind it for ever. Measured before this
    /// existed: a played founding went to <b>0 alive, 4 frozen, no house ever built</b>, and a
    /// century of the shipped village finished at <b>0 alive</b> with four sites queued and 116
    /// logs in store. The houses were affordable the whole time and nobody could reach them.
    /// </para>
    /// <para>
    /// <b>⚠️ THE QUEUE IS STILL NOT REORDERED, which is D102's line and it holds.</b> This walks
    /// the same order <see cref="NextToBuild"/> does and prefers the head whenever the head can
    /// be advanced at all — so scarce timber still goes where the player pointed. What moves is
    /// only which site a builder serves when the head is waiting on something that does not
    /// exist yet.
    /// </para>
    /// <para>
    /// <b>⭐ ONE ORDERING, ASKED IN ONE PLACE.</b> <c>WorkTheSite</c> and <c>LoadMaterials</c>
    /// both ask this, so the site somebody walks to a store for and the site they carry the load
    /// back to cannot disagree — which is D157's rule about two orderings over one list being
    /// the shape of half the bugs in this project.
    /// </para>
    /// </remarks>
    public Workplace? NextSiteToServe()
    {
        Workplace? best = null;
        GridPos village = FirstHomeOrFoundingSite();

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace candidate = Workplaces[i];
            if (candidate.Construction is not { IsFinished: false } plan
                || !FootprintIsClear(candidate)
                || !TravelCost.CanReach(village, candidate.Tile))
            {
                continue;
            }

            // Either it is paid for and merely owes work, or the next thing it wants is
            // standing in a store somewhere. Anything else is a site nobody can move today.
            if (plan.NextMaterialWanted() is Goods wanted && !AnyStoreHolding(wanted))
            {
                continue;
            }

            if (best is null
                || candidate.EffectiveQueueRank < best.EffectiveQueueRank
                || (candidate.EffectiveQueueRank == best.EffectiveQueueRank
                    && candidate.Id < best.Id))
            {
                best = candidate;
            }
        }

        return best;
    }

    /// <summary>
    /// ⭐ The site <b>this</b> builder should serve: the first in queue order that no other builder is serving (Joe, D602)
    /// — or, when every site a builder could serve already has one, <see cref="NextSiteToServe()"/>'s answer, the head
    /// first.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe, on his Year-70 village: <i>"despite having 3 builders, it takes a long time (months!) for a builder to start
    /// building after a building blueprint/ghost is placed."</i> Every builder served the head, so nine sites went up one
    /// at a time — the last 415 ticks after it was marked — with the timber for all of them in store.
    /// </para>
    /// <para>
    /// <b>⚠️ D102'S LINE HOLDS: SCARCE MATERIALS STILL GO WHERE THE QUEUE POINTS.</b> A site behind others is served only
    /// when the stores hold what every reachable site ahead of it still owes of the good it next wants — their whole
    /// recipes, not an armful — and its own share on top. So spreading spends surplus only: timber for one house raises
    /// the first, as it always did.
    /// </para>
    /// <para>
    /// ⛔ <b>Not an index, and it need not be one:</b> the served set is gathered from the villagers each time a builder
    /// decides — a handful of builders over a handful of sites, never per tick or per frame
    /// (`multi-material-construction.md §4.1`).
    /// </para>
    /// </remarks>
    public Workplace? NextSiteToServe(Villager builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        HashSet<int> served = SitesOtherBuildersServe(builder);
        List<Workplace> queue = BuildQueue();
        GridPos village = FirstHomeOrFoundingSite();
        int[] owedAhead = new int[builder.Carried.Slots];
        bool behind = false;
        for (int i = 0; i < queue.Count; i++)
        {
            Workplace candidate = queue[i];
            ConstructionSite plan = candidate.Construction!;
            if (!FootprintIsClear(candidate) || !TravelCost.CanReach(village, candidate.Tile))
            {
                continue;
            }

            // The head is D213's: anything of what it wants in store will do. Behind it, the surplus over what the sites
            // ahead still owe must pay this site's own share of that good — a site half-paid with the last spare log only
            // sits there while its builder doubles back.
            Goods? wanted = plan.NextMaterialWanted();
            bool affordable = wanted is not Goods good
                || (behind
                    ? HeldForBuilding(good) >= owedAhead[(int)good] + plan.StillNeeded(good)
                    : HeldForBuilding(good) > 0);
            if (affordable && !served.Contains(candidate.Id))
            {
                return candidate;
            }

            behind = true;
            for (int g = 0; g < owedAhead.Length; g++)
            {
                owedAhead[g] += plan.StillNeeded((Goods)g);
            }
        }

        return NextSiteToServe();
    }

    /// <summary>
    /// The sites builders other than this one are serving (D602) — counted only while alive and seated at a builder's hut,
    /// so a stale id on somebody who has changed trade holds nothing. The one place that says it.
    /// </summary>
    public HashSet<int> SitesOtherBuildersServe(Villager builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var huts = new List<int>();
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Kind == JobKind.Builder && !Workplaces[i].IsSite)
            {
                huts.Add(Workplaces[i].Id);
            }
        }

        var served = new HashSet<int>();
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager other = Villagers[i];
            if (other.Alive && other.Id != builder.Id && other.ServingSiteId != 0 && huts.Contains(other.WorkplaceId))
            {
                served.Add(other.ServingSiteId);
            }
        }

        return served;
    }

    /// <summary>
    /// ⭐ How much of a good a site still owes once what the builders serving it carry is counted (D1264, Joe: <i>"All five, as
    /// recommended"</i> — B): its shortfall, less every armful of it in the arms of somebody serving it. What a builder fetches.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Not an index, and it need not be one</b> — asked where a builder decides or loads, a pass over the villagers, as
    /// <see cref="SitesOtherBuildersServe"/> is (`multi-material-construction.md §4.1`).
    /// </remarks>
    public int StillOwed(Workplace site, Goods goods)
    {
        ArgumentNullException.ThrowIfNull(site);
        int owed = site.Construction?.StillNeeded(goods) ?? 0;
        for (int i = 0; i < Villagers.Count && owed > 0; i++)
        {
            Villager carrier = Villagers[i];
            if (carrier.Alive && carrier.ServingSiteId == site.Id)
            {
                owed -= carrier.Carried[goods];
            }
        }

        return owed < 0 ? 0 : owed;
    }

    /// <summary>
    /// ⭐ The first good, in recipe order, a site still owes once the arms on their way to it are counted (D1264) — or null when it
    /// owes nothing more than they carry. <see cref="ConstructionSite.NextMaterialWanted"/>'s order, so a fetch is the same for one seed.
    /// </summary>
    public Goods? NextMaterialOwed(Workplace site)
    {
        ArgumentNullException.ThrowIfNull(site);
        if (site.Construction is not ConstructionSite plan)
        {
            return null;
        }

        for (int i = 0; i < plan.Recipe.Materials.Count; i++)
        {
            Goods goods = plan.Recipe.Materials[i].Goods;
            if (StillOwed(site, goods) > 0)
            {
                return goods;
            }
        }

        return null;
    }

    /// <summary>How much of a good the stores a builder fetches from hold between them (D602).</summary>
    private int HeldForBuilding(Goods goods)
    {
        int held = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Gives(goods))
            {
                held += StoreBuildings[i].Store[goods];
            }
        }

        return held;
    }

    /// <summary>
    /// The first site, in queue order, that is paid for and already begun — work owed and
    /// nothing else (D453).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A builder finishes what was started before fetching for anything else</b>, and the
    /// quota keeps one hand for it when <c>free / 2</c> would round the builders to nobody.
    /// Found in D414 and measured in D453: a warehouse stood at <b>43 of 45 work for two years</b>
    /// in a fed village, because four hands less food and fuel left one spare and half of one is
    /// none. Its materials were already spent; only two ticks of a pair of hands were owed.
    /// </para>
    /// <para>
    /// <b>⚠️ BEGUN, NOT MERELY STOCKED, and that is what keeps it from being D103's rule.</b>
    /// "Never round a willing hand down to nobody" killed seed 11 of eleven — a builder kept for
    /// any marked site fetches for the head for ever. A begun site needs no fetching, so the hand
    /// it keeps costs the work it owes and then goes back. Finishing it moves no timber, so
    /// D102's queue still decides where scarce materials go.
    /// </para>
    /// </remarks>
    public Workplace? BegunSiteWithWhatItNeeds()
    {
        Workplace? best = null;
        GridPos village = FirstHomeOrFoundingSite();

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace candidate = Workplaces[i];
            if (candidate.Construction is not { IsFinished: false, HasMaterials: true } plan
                || plan.WorkDone == 0
                || !FootprintIsClear(candidate)
                || !TravelCost.CanReach(village, candidate.Tile))
            {
                continue;
            }

            if (best is null
                || candidate.EffectiveQueueRank < best.EffectiveQueueRank
                || (candidate.EffectiveQueueRank == best.EffectiveQueueRank
                    && candidate.Id < best.Id))
            {
                best = candidate;
            }
        }

        return best;
    }

    public Workplace? NextBuildableSite()
    {
        Workplace? best = null;
        GridPos village = FirstHomeOrFoundingSite();

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace candidate = Workplaces[i];
            if (candidate.Construction is not { IsFinished: false, HasMaterials: true }
                || !FootprintIsClear(candidate)
                || !TravelCost.CanReach(village, candidate.Tile))
            {
                continue;
            }

            if (best is null
                || candidate.EffectiveQueueRank < best.EffectiveQueueRank
                || (candidate.EffectiveQueueRank == best.EffectiveQueueRank
                    && candidate.Id < best.Id))
            {
                best = candidate;
            }
        }

        return best;
    }

    public Workplace? NextToBuild()
    {
        Workplace? head = null;
        GridPos village = FirstHomeOrFoundingSite();

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace candidate = Workplaces[i];
            if (candidate.Construction is not { IsFinished: false }
                || !TravelCost.CanReach(village, candidate.Tile))
            {
                continue;
            }

            // The same ordering BuildQueue sorts by, asked as a comparison: rank, then id,
            // so a site nobody has touched sits where it was marked. Two orderings that must
            // agree is the shape of half the bugs in this project's history, so this one is
            // guarded by a test that walks the queue and asks for its head.
            if (head is null
                || candidate.EffectiveQueueRank < head.EffectiveQueueRank
                || (candidate.EffectiveQueueRank == head.EffectiveQueueRank
                    && candidate.Id < head.Id))
            {
                head = candidate;
            }
        }

        return head;
    }

    /// <summary>An unfinished construction site standing on this tile, or null.</summary>
    /// <remarks>
    /// <b>The site is read from where the villager is standing, not from a field on them</b>
    /// (D108). A builder walks to a site as an errand now, so the two legs of the job —
    /// loading materials, then raising the building — can no longer re-derive it from
    /// <c>WorkplaceOf(villager).Construction</c>, which is the hut and has none. A
    /// <c>Villager.SiteId</c> would be exactly the set-and-not-cleared flag D66 and D71 argue
    /// against, and would have to be hashed; asking the position is D87's rule, and the
    /// position is already remembered as the errand they set off for.
    /// </remarks>
    public Workplace? SiteAt(GridPos position)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Footprint.Covers(position)
                && Workplaces[i].Construction is { IsFinished: false })
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Move a site one place up or down the build queue (D105, Joe).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe's answer to his own village freezing:</b> <em>"I think this is solved by letting
    /// the user increase/decrease the priority level of a building under construction."</em>
    /// It is, and it is the better answer than any rule about which KINDS of building matter
    /// most — the village cannot know whether this winter needs a granary or a roof, and the
    /// player can.
    /// </para>
    /// <para>
    /// <b>A swap with the neighbour, not a number the player nudges.</b> One press moves it
    /// exactly one place, always — where incrementing a priority value would sometimes move it
    /// past two things and sometimes past none, depending on what its neighbours happened to
    /// hold. The panel says <em>"3rd of 5"</em>, so pressing up had better make it 2nd.
    /// </para>
    /// <para>
    /// Returns false when there is nowhere to move — already first, already last, or not a
    /// site at all — so the view can say nothing happened rather than pretending.
    /// </para>
    /// </remarks>
    public bool MoveInBuildQueue(Workplace site, int places)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(site);

        List<Workplace> queue = BuildQueue();
        int at = queue.FindIndex(candidate => candidate.Id == site.Id);
        int to = at + places;
        if (at < 0 || to < 0 || to >= queue.Count || places == 0)
        {
            return false;
        }

        // ⛔ A house's rebuild waits behind every other site (D721) — it is not moved, and nothing is moved past it.
        if (site.Construction is { RebuildsHome: true } || queue[to].Construction is { RebuildsHome: true })
        {
            return false;
        }

        // Both ends are pinned explicitly, because either may still be sitting on its id.
        // Leaving one null would let it drift the moment anything else was reordered.
        Workplace other = queue[to];
        int mine = site.EffectiveQueueRank;
        int theirs = other.EffectiveQueueRank;

        site.QueueRank = theirs;
        other.QueueRank = mine;

        // Identical ranks fall back to id order, which would undo the swap. Nudge the one
        // that is meant to be earlier so the order is unambiguous.
        if (mine == theirs)
        {
            site.QueueRank = places < 0 ? theirs - 1 : theirs + 1;
        }

        Log(Logging.LogLevel.Info, "placement",
            $"{site.Construction!.Name} moved {(places < 0 ? "up" : "down")} the build queue — "
            + $"now {QueuePositionOf(site)} of {queue.Count}. {Clock.SeasonAndYear()}.");

        return true;
    }

    /// <summary>Where a site stands in <see cref="BuildQueue"/>, counting from one, or 0.</summary>
    public int QueuePositionOf(Workplace site)
    {
        ArgumentNullException.ThrowIfNull(site);

        List<Workplace> queue = BuildQueue();
        for (int i = 0; i < queue.Count; i++)
        {
            if (queue[i].Id == site.Id)
            {
                return i + 1;
            }
        }

        return 0;
    }

    /// <summary>The house being built for a household, or null if none is marked.</summary>
    /// <remarks>
    /// <b>Asked rather than recorded on the household</b> (D66, D71's rule): a flag is one more
    /// thing that can be set and not cleared, and a household whose site was cancelled while
    /// it still believed one was coming would wait for a house forever.
    /// </remarks>
    public Workplace? HomeSiteFor(int householdId)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            // Any house's (D721), never a rebuild: a rebuild belongs to no household, and its family already has a roof.
            if (Workplaces[i].Construction is { RebuildsHome: false } plan && BuildingKinds.IsDwelling(plan.Kind)
                && plan.ForHouseholdId == householdId)
            {
                return Workplaces[i];
            }
        }

        return null;
    }
}
