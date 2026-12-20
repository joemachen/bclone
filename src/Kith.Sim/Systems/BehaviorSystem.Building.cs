using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    // ---------------------------------------------------------------
    //  Building (D43)
    // ---------------------------------------------------------------

    /// <summary>
    /// A builder's day: carry logs to the site until it has enough, then raise it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The same two-legged shape as the marketer, and for the same reason — a building
    /// that appeared the instant it was paid for would make placement a menu
    /// transaction, and D14's whole argument is that things which happen in this
    /// village are work somebody does.
    /// </para>
    /// <para>
    /// <b>⭐ The site is an errand, not a workplace (Joe, D108).</b> <em>"A construction site
    /// is a place that builders should treat as errands. If there is an incomplete
    /// construction site on the map and an active/staffed builder's hut, then the builders'
    /// priority should be completing the construction site."</em> So the job passed in is the
    /// <b>hut</b>, and which site they walk to is the head of the build queue — which keeps
    /// the player's ▲ Sooner / ▼ Later (D105) meaning real hands, and keeps D102's
    /// player-before-village guarantee as the marking order it became in D104.
    /// </para>
    /// </remarks>
    /// <returns>
    /// False when there is nothing a builder can do here this tick, so the caller lets them
    /// fall through to the errands anybody spare may take (D87, D96).
    /// </returns>
    private static bool WorkTheSite(SimWorld world, Villager villager)
    {
        Workplace? standing = world.NextToBuild();
        if (standing is null)
        {
            // A builder with nothing marked out. Not idle — they fall through to the spare
            // errands at the bottom of Decide, like the woodcutter with an empty yard.
            // ⚠️ Or with a site nobody can reach (D614): seed 18's three builders rested beside a
            // walled-in repair saying nothing was marked out, which was false.
            villager.WorkNote = world.Workplaces.Find(w => w.Construction is { IsFinished: false })?.Construction is ConstructionSite walledIn
                ? $"Nothing they can reach is marked out — {walledIn.Name} is walled in."
                : "Nothing is marked out to build.";
            villager.ServingSiteId = 0;
            return false;
        }

        ConstructionSite site = standing.Construction!;

        // ⭐ THE SITE THIS BUILDER SERVES (Joe, D602): the first in queue order nobody else is on, paid for out of surplus
        // only — or the head's answer when every site has somebody (`SimWorld.NextSiteToServe(Villager)`).
        Workplace? mine = world.NextSiteToServe(villager);

        // ⭐ NOTHING IS BUILT ON GROUND THAT IS STILL STANDING (Joe, D101). The trees under a
        // marked site come down first, and the mark is what asked for them (D100).
        //
        // The builder is not merely sent home: they fall through to the bottom of Decide,
        // where clearing painted ground is exactly the work that unblocks them. That is D87's
        // position rule paying for itself — the person waiting on a clearing is allowed to go
        // and do the clearing, and nobody had to write a rule saying so.
        // ⭐ THE BUILDER CLEARS THEIR OWN SITE (D138), and it fixes a permanent stall.
        //
        // Joe, on a fresh build: *"the builder doesn't seem to fetch — he's just sitting there
        // while there is construction material to move."* His screenshot ruled out D135 in one
        // line — *"Queue: 1st of 1 — nothing is ahead of it"* — with 169 logs in store, one
        // site, one builder, and **"Work: 0 of 45 ticks done"**.
        //
        // This branch is why, and it sits *above* the fetch, so a site whose ground is not
        // clear never even looks for a store. The note said the ground *"is still being
        // cleared"*, which was a comfortable lie: **nobody was clearing it and nobody ever
        // would.** A site can be marked on a tile that still has a tree on it — measured, a
        // warehouse marked near the founding site reported `clear ground False` the moment it was
        // laid out — and laborers only fell PAINTED ground (D87). So unless the player happened
        // to paint that exact tile, the site was stuck for the rest of the run.
        //
        // The comment this replaces claimed the position rule paid for itself, *"the person
        // waiting on a clearing is allowed to go and do the clearing, and nobody had to write a
        // rule saying so."* That only worked while the tile was painted. It is written down now.
        //
        // ⚠️ AND IT IS NOT A HOLE IN D87. The brush is the only way to fell woodland the player
        // has not spoken about — but marking a building on a tile IS speaking about that tile,
        // and it is the whole of what the mark means. The builder clears the ground they were
        // sent to build on and nothing else, which is Joe's own division: builders own the site.
        // ⚠️ ONLY WHEN NOBODY ELSE WILL, and the first version of this cost the opening.
        // Clearing the site unconditionally made the builder duplicate work the laborers were
        // already doing on painted ground and spend their fetching time on it: the woodcutter's
        // hut in `TheHutThePlayerMarkedIsBuiltBeforeTheHousesTheVillageWants` went from
        // standing at **t150 to t394**, past a winter that starts at t360. Painted ground has
        // somebody coming for it; unpainted ground has nobody, for ever.
        // ⭐ EVERY TILE OF IT (B5, D497): the far half of a house is ground it stands on too.
        // ⚠️ D602: a head whose ground another builder is already clearing is left to them while there is another site to
        // serve; and a head whose ground the laborers are clearing no longer idles a builder who has one.
        if (!world.FootprintIsClear(standing) && (mine is null || !world.SitesOtherBuildersServe(villager).Contains(standing.Id)))
        {
            if (FirstUnpaintedStandingUnder(world, standing) is GridPos ground)
            {
                villager.WorkNote = $"Clearing the ground {site.Name} is to stand on.";
                villager.ErrandX = ground.X;
                villager.ErrandY = ground.Y;
                villager.ServingSiteId = standing.Id;
                HeadFor(world, villager, ground, VillagerState.Clearing);
                return true;
            }

            if (mine is null)
            {
                villager.WorkNote =
                    $"{site.Name} cannot be started yet — the ground it stands on is still being "
                    + "cleared.";
                villager.ServingSiteId = 0;
                return false;
            }
        }

        // ⭐⭐ AND FROM HERE ON, THE SITE THEY SERVE IS THE FIRST ONE THEY CAN ACTUALLY MOVE
        // (D213). The head above is still what gets its ground cleared and still gets first
        // refusal on everything — `NextSiteToServe` walks the same queue order — but a head
        // waiting on stone the village has not got no longer holds up the houses behind it.
        // See `SimWorld.NextSiteToServe` for the founding this killed before it existed.
        if (mine is not null && mine.Id != standing.Id)
        {
            standing = mine;
            site = standing.Construction!;
        }

        // ⭐ BUT A SITE ALREADY BEGUN AND PAID FOR IS FINISHED FIRST (D453), by an empty-handed
        // builder — one carrying a load takes it where it was fetched for. It moves no timber, so
        // the queue above still decides where materials go; and it is the work the quota keeps a
        // hand for when half the spare hands rounds to nobody (`SimWorld.BegunSiteWithWhatItNeeds`).
        // ⚠️ D602: unless another builder is already finishing it — then this one goes to their own site, or the second
        // builder of a two-site village spent its whole life helping the first finish.
        if (!site.HasMaterials
            && !CarryingSomethingFor(site, villager)
            && world.BegunSiteWithWhatItNeeds() is Workplace begun
            && !world.SitesOtherBuildersServe(villager).Contains(begun.Id))
        {
            standing = begun;
            site = standing.Construction!;
        }

        // Carrying something the site wants, or the site already has what it needs: head there.
        //
        // ⚠️ IT ASKED `CarriedLogs > 0` (D213). Once a recipe can want two things, an armful of
        // the WRONG thing would have sent a builder to the footprint to deliver nothing and walk
        // straight back — the shuttle D154 records, arriving by a different road.
        if (site.HasMaterials || CarryingSomethingFor(site, villager))
        {
            villager.WorkNote = string.Empty;
            villager.ServingSiteId = standing.Id;
            SetOffToBuild(world, villager, standing.Tile);
            return true;
        }

        // Otherwise fetch what the site is short of, from the nearest store that has any —
        // OR THE CART, while it is the only store the village has (D75).
        //
        // Measured, after two playthroughs where a marked hut sat at "0 of 25 logs" with
        // a builder assigned to it and 426 logs standing in the village: the builder was
        // funded all along and simply could not see the timber. This is the third place
        // that read warehouses-only and had to learn about the cart — TryTakeBuildingTimber
        // and StoreForTheLoad were the other two — which says the seam is the KIND check
        // rather than any one call site.
        //
        // ⭐ AND IT ASKS THE SITE WHAT IT WANTS (D213). `NextMaterialWanted` walks the recipe in
        // good order, so a granary short of both timber and stone is filled in a fixed sequence
        // — two runs of one seed send the builder to the same store for the same thing.
        // ⭐⭐ AND WHAT IT STILL OWES ONCE THE ARMS ON THEIR WAY TO IT ARE COUNTED (D1264, Joe: *"All five, as recommended"* — B).
        // Asked of `NextMaterialWanted` alone, a second builder fetched what the first was already carrying: in Ravenscar both
        // fetched cottage #173's 22 logs, and the second 22 were walked back over 11 days. Everything it wants on its way, there is
        // nothing to fetch for it — the day goes to a site that can be worked, or to the errands below.
        if (world.NextMaterialOwed(standing) is not Goods wantedGood)
        {
            Workplace? workable = world.NextBuildableSite();
            if (workable is not null && workable.Id != standing.Id)
            {
                villager.WorkNote = $"Everything {site.Name} still wants is on its way, so {workable.Construction!.Name} is getting the day.";
                villager.ServingSiteId = workable.Id;
                SetOffToBuild(world, villager, workable.Tile);
                return true;
            }

            villager.WorkNote = $"Everything {site.Name} still wants is on its way with another builder.";
            villager.ServingSiteId = 0;
            return false;
        }

        StoreBuilding? warehouse = world.NearestStoreAccepting(
            villager.Tile, wantedGood, store => store.Store[wantedGood] > 0);

        if (warehouse is null)
        {
            // ⭐ THE HEAD OF THE QUEUE IS STARVED — SO WORK A SITE THAT IS NOT (D135).
            //
            // Joe: *"the builder shouldn't just sit at the building waiting."* Until now every
            // builder asked only `NextToBuild()`, which answers *what is first*, so a head with
            // no timber and no timber anywhere to fetch stopped the whole trade — measured, a
            // house standing at "30 logs delivered, 0 still wanted" went untouched for three
            // years while the builders waited on the site in front of it.
            //
            // ⚠️ THE QUEUE IS NOT REORDERED, which is D102's line and it holds: fetching above
            // still serves the head, so scarce timber goes where the player pointed. Only the
            // builder's otherwise-idle time moves. Priority over materials, not over labour.
            Workplace? ready = world.NextBuildableSite();
            if (ready is not null && ready.Id != standing.Id)
            {
                villager.WorkNote =
                    $"{site.Name} is waiting on {site.DescribeWhatIsMissing(world.GoodsCatalog)} "
                    + $"nobody has, so {ready.Construction!.Name} is getting the day instead.";
                villager.ServingSiteId = ready.Id;
                SetOffToBuild(world, villager, ready.Tile);
                return true;
            }

            villager.WorkNote =
                $"Nothing to build with — {site.Name} still wants "
                + $"{site.DescribeWhatIsMissing(world.GoodsCatalog)}, "
                + "and nowhere within reach has any.";
            villager.ServingSiteId = 0;

            // ⭐ AND NOTHING TO BUILD EITHER, so they go and MAKE materials rather than stand
            // there — Joe's rule: *"if there are no materials available, the builder should
            // harvest materials and take them to storage."* Returning false drops them through
            // to `TryTidyGround` and `TryHelpWithHarvest` below, which is felling painted ground
            // and carrying heaps to a store. Measured over three years: a builder blocked this
            // way spends more ticks clearing than building.
            //
            // ⚠️ PAINTED ground only, and that is deliberate rather than a shortfall. D87 is
            // Joe's own rule that the brush is the only way a tree comes down — a builder who
            // felled unpainted woodland to unblock themselves would be the one actor in the
            // game allowed to reshape the valley without being told to.
            return false;
        }

        villager.WorkNote = string.Empty;
        villager.ServingSiteId = standing.Id;
        HeadFor(world, villager, warehouse.Tile, VillagerState.FetchingMaterials);
        return true;
    }

    /// <summary>
    /// ⭐ A builder at their hut, carrying something the site they serve still wants, works the sites (D1264, A) — ahead of every
    /// errand of the house in <c>Decide</c>, so the load is never walked home.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>Where the load goes is still <see cref="WorkTheSite"/>'s to say</b>, the queue's one ordering (D157): the first build sent
    /// the builder to the site they set out for, and in <c>MovingASiteToTheFrontIsWhatTheVillageBuildsFirst</c> a load fetched for
    /// the warehouse behind went there instead of to the granary at the head — the one-builder race read the warehouse first.
    /// </remarks>
    private static bool TryCarryToTheSite(SimWorld world, Villager villager)
    {
        if (!villager.CanWork
            || !villager.IsCarrying
            || villager.ServingSiteId == 0
            || WorkplaceOf(world, villager) is not { Kind: JobKind.Builder, IsSite: false }
            || world.FindWorkplace(villager.ServingSiteId) is not { Construction: { IsFinished: false } plan }
            || !CarryingSomethingFor(plan, villager))
        {
            return false;
        }

        return WorkTheSite(world, villager);
    }

    /// <summary>Whether anything in somebody's arms is something this site still wants.</summary>
    /// <remarks>
    /// <b>The question the timber test was standing in for</b> (D213). A builder holding an
    /// armful the site has no use for should go and put it down, not walk it to a footprint that
    /// will refuse it.
    /// </remarks>
    private static bool CarryingSomethingFor(ConstructionSite site, Villager villager)
    {
        for (int g = 0; g < villager.Carried.Slots; g++)
        {
            var goods = (Goods)g;
            if (villager.Carried[goods] > 0 && site.StillNeeded(goods) > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Set off for a spot, remembering it so the walk survives re-deciding.</summary>
    private static void HeadFor(
        SimWorld world, Villager villager, GridPos target, VillagerState state)
    {
        villager.ErrandX = target.X;
        villager.ErrandY = target.Y;
        villager.State = state;
        Travel(world, villager, target, state);
    }

    /// <summary>A builder at a warehouse, picking up as many logs as the site still wants.</summary>
    /// <remarks>
    /// <b>The site is asked for again rather than remembered</b> (D108). This used to read
    /// <c>WorkplaceOf(villager).Construction</c>, which is the hut now and has none — a
    /// builder would have walked to the warehouse, picked nothing up, walked to the site,
    /// delivered nothing, and repeated it forever. Re-asking the queue is the same question
    /// <see cref="WorkTheSite"/> asked when it sent them, so the answer is the same one
    /// unless the player has reordered the queue mid-errand — in which case carrying for the
    /// site they now want is the right outcome anyway.
    /// </remarks>
    private static void LoadMaterials(SimWorld world, Villager villager)
    {
        // ⭐ THE SAME QUESTION `WorkTheSite` ASKED WHEN IT SENT THEM (D213). It was
        // `NextToBuild` — the head — which stopped being the site they were walking for the
        // moment a head could be stuck on a material nobody has. Two orderings over one list is
        // D157's shape for half the bugs here; there is one.
        // ⭐ AND SINCE D602, THE SITE THEY SET OUT FOR: other builders' choices move the queue's answer under them, so a
        // fresh ask could load for a site somebody else is serving. Re-asked only if that site has gone.
        Workplace? serving = world.FindWorkplace(villager.ServingSiteId) is { Construction: { IsFinished: false } } set
            ? set
            : world.NextSiteToServe(villager);

        // ⭐ WHATEVER THE SITE IS SHORT OF, NOT TIMBER BY NAME (D213). `WorkTheSite` chose the
        // store for this good, so asking the site again here is the same question getting the
        // same answer — and if the queue moved under them mid-errand, picking up for the site
        // they now want is the right outcome anyway (see the remarks above).
        // ⭐ AND ONLY WHAT IT STILL OWES ONCE THE ARMS ON THEIR WAY ARE COUNTED (D1264, B): two builders who set off for the same
        // store come back with the logs and the stone, never the logs twice.
        if (serving is null || world.NextMaterialOwed(serving) is not Goods wanted)
        {
            villager.State = VillagerState.Idle;
            return;
        }

        int room = Math.Min(world.StillOwed(serving, wanted), SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity));

        for (int i = 0; i < world.StoreBuildings.Count && room > 0; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];

            // The cart counts here too, and it must: the walk above may have sent them to
            // one, and a builder who arrives at the materials and cannot pick them up is worse
            // than one who never set off (D75).
            if (!store.Gives(wanted)
                || store.Tile != villager.Tile)
            {
                continue;
            }

            int take = Math.Min(room, store.Store[wanted]);
            if (take > 0 && store.Store.TryTake(wanted, take))
            {
                villager.Carried.Receive(wanted, take);
            }

            break;
        }

        villager.State = VillagerState.Idle;
    }

    /// <summary>A builder at the site: put the logs down, then put a tick of work in.</summary>
    /// <remarks>
    /// <b>⭐ The site is read from where they are standing</b> (D108). They walked here
    /// deliberately — <c>ErrandX/ErrandY</c> is the footprint <see cref="WorkTheSite"/> sent
    /// them to — so the position is already the answer, and a <c>Villager.SiteId</c> would be
    /// the set-and-not-cleared flag D66 and D71 argue against, and one more thing to hash.
    /// That is D87's position rule again.
    /// </remarks>
    private static void RaiseTheBuilding(SimWorld world, Villager villager)
    {
        Workplace? job = world.SiteAt(villager.Tile);
        ConstructionSite? site = job?.Construction;

        if (site is null)
        {
            // Finished, or cancelled, while they were walking. Not an error.
            villager.State = VillagerState.Idle;
            return;
        }

        // ⭐ EVERY MATERIAL IN THEIR ARMS, IN GOOD ORDER (D213). A builder can be carrying two
        // things now — timber from one errand and stone from the next — and a site that only
        // took the logs would have sent them away holding the stone it was waiting for.
        if (villager.IsCarrying)
        {
            for (int g = 0; g < villager.Carried.Slots; g++)
            {
                var goods = (Goods)g;
                int held = villager.Carried[goods];
                if (held > 0)
                {
                    villager.Carried.TryTake(goods, site.Deliver(goods, held));
                }
            }

            // Anything the site could not take stays in their arms and goes back to a
            // store on the next errand — never dropped, per the conservation rule.
            if (villager.IsCarrying)
            {
                villager.State = VillagerState.HaulingToStore;
                return;
            }
        }

        // Materials may be stacked on a site whose ground is still standing — that is a
        // delivery, not building — but NO WORK GOES IN until the ground is clear (D101).
        // Checked here as well as in WorkTheSite because a builder can already be standing
        // here when the site is marked, and a rule enforced in one of two places is a rule
        // that gets around.
        if (!world.FootprintIsClear(job!))
        {
            villager.WorkNote =
                $"{site.Name} cannot be started yet — the ground it stands on is still being "
                + "cleared.";
            villager.State = VillagerState.Idle;
            return;
        }

        // ⛔ AND IF THE SITE IS STILL SHORT OF TIMBER, GO AND GET IT (Joe, D154).
        //
        // *"The builder waits at the construction site for 13 more logs. Just idling there for
        // hundreds of ticks. It says they are 'raising a building' but they are waiting for
        // materials instead of picking them up."* His screenshot: **27 of 40 logs, 0 of 60 ticks
        // done, 240 logs in store.**
        //
        // **`Construction.Work()` is a no-op while materials are short** — by design, it will
        // not start a building that has not been paid for — and this fell straight through it
        // into `State = Building`. A villager in `Building` travels to their errand tile each
        // tick, is already standing on it, and arrives again: deliver nothing, work nothing,
        // stay `Building`. **`Decide` is never reached, so they never look for a store.**
        //
        // ⭐ CONFIRMED IN JOE'S OWN AUDIT TRAIL rather than argued from the code (METHODOLOGY
        // §4, which is what that file is for). Hattie #3 sat in `building` from t2057 to t2309
        // — **250 unbroken ticks, eating every eleventh one and doing nothing else** — and what
        // finally moved her was the cold, not the work:
        //   [t 2309] Hattie is dangerously cold and is going in to get warm
        //   [t 2309] Hattie #3: building -> going in to get warm at (1, -3)
        //
        // So it is not a deadlock — hunger, cold or the three-yearly reshuffle eventually
        // knocks them out and the site does finish (Joe's granary: marked t1985, finished
        // t2489). It is hundreds of ticks of a villager standing on a footprint under a label
        // that says they are working, which is §1.1 failing as squarely as any wrong number.
        //
        // Idle rather than a fetch of its own, so `WorkTheSite` makes the choice next tick with
        // everything it knows — including D135's *"work a site that is not starved"* arm.
        if (!site.HasMaterials)
        {
            villager.WorkNote =
                $"{site.Name} still wants {site.DescribeWhatIsMissing(world.GoodsCatalog)} "
                + "— going for them.";
            villager.State = VillagerState.Idle;
            return;
        }

        villager.WorkNote = string.Empty;

        // ⭐ A BUILDER'S TOOL (D617, `tools-and-the-smith.md §10.2`): a third faster on every tick of the work. It wears
        // where the builder sets off to build (`SetOffToBuild`), not here — the walk already wears the state.
        site.Work();
        for (int extra = world.ToolWorkThisTick(villager) + world.HumWorkThisTick(); extra > 0; extra--)
        {
            site.Work();
        }

        // ⭐ A stretch of road turns to stone a tile at a time as the work pays for it (W9, `paving.md §4.4`).
        if (site.PavesTiles is not null)
        {
            world.LayWhatIsWorked(job!);
        }

        villager.State = VillagerState.Building;

        if (site.IsFinished)
        {
            world.Complete(job!);
        }
    }

    /// <summary>
    /// A builder sets off to raise a site — and a tool in their hands is worn a use, as any trade's is by a work action
    /// begun (D617, `tools-and-the-smith.md §10.2`): once a stint, through <see cref="SimWorld.BeginWork"/>.
    /// </summary>
    private static void SetOffToBuild(SimWorld world, Villager villager, GridPos site)
    {
        world.BeginWork(villager, JobKind.Builder, 1);
        HeadFor(world, villager, site, VillagerState.Building);
    }

    /// <summary>
    /// The first tile under a site that still stands and that nobody has been asked to clear —
    /// the builder's own errand (D138), every tile of the footprint (B5, D497). Painted ground has
    /// laborers coming for it; unpainted ground has nobody, for ever.
    /// </summary>
    private static GridPos? FirstUnpaintedStandingUnder(SimWorld world, Workplace site)
    {
        IReadOnlyList<GridPos> covered = site.CoveredTiles;
        for (int i = 0; i < covered.Count; i++)
        {
            if (world.HasSomethingToHarvest(covered[i]) && !world.Zones.IsHarvest(covered[i]))
            {
                return covered[i];
            }
        }

        return null;
    }
}
