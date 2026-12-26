using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  Stores, in the plural (D38)
    // ---------------------------------------------------------------
    //
    // There used to be a Granary, a StorageShed and a Market here, each returning
    // the FIRST building of its kind. Thirteen call sites read them, and every one
    // was correct only while the village had exactly one of each — so the moment
    // placement let a player build a second granary, it would have been silently
    // ignored by, among other things, the gate that decides whether anyone is born.
    //
    // They are deleted rather than kept alongside these, deliberately: each of those
    // call sites needed a DECISION, not a rename — is this question about the whole
    // village, or about the nearest building? Leaving a singular accessor in place
    // would have let the ones nobody re-read keep the old answer.

    /// <summary>Total food across every granary in the village.</summary>
    /// <remarks>
    /// <b>⚠️ Literally what it says, and that is why it is no longer what decisions read.</b>
    /// It counts <see cref="StoreBuildings"/> and nothing else. Use it for the panel, where the
    /// player is being told what is in the buildings; use <see cref="FoodTheVillageHolds"/> for
    /// any question of the form *does the village have enough food?*
    /// </remarks>
    public int FoodInGranaries()
    {
        int total = 0;
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;

        for (int i = 0; i < edible.Count; i++)
        {
            Goods goods = edible[i];
            total += TotalAccepting(goods, store => store[goods]);
        }

        return total;
    }

    /// <summary>
    /// Food in the households' larders — <b>the part no rule reads</b> (D394, Joe: *"I don't want
    /// what is in the home larders to count against the limit. The limit should be what is in
    /// storage, in transit to storage and in markets — what is available to villagers outside of
    /// their home storage"*). Shown, never decided on.
    /// </summary>
    public int FoodInLarders()
    {
        int total = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            total += FoodIn(Households[i].Stockpile);
        }

        return total;
    }

    /// <summary>
    /// Food waiting in the huts — the producers' buffers, and the armfuls in transit — which is
    /// <see cref="FoodTheVillageHolds"/> less what is on the shelves (D394).
    /// </summary>
    public int FoodWaitingInHuts() => FoodTheVillageHolds() - FoodInGranaries();

    /// <summary>
    /// A hut's buffer in armfuls still to be carried in — the number to say out loud when a
    /// lodge fills twenty times faster than it empties (D394).
    /// </summary>
    /// <remarks>
    /// Joe's lodge held 2,103 meat behind a bar reading *food 245*: a hunt brings 900 in fifteen
    /// ticks and a carry takes forty, so the buffer swells and nothing on screen said so. A
    /// buffer at half its capacity or more is one the hands cannot keep up with.
    /// </remarks>
    public int ArmfulsWaitingIn(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        int food = FoodIn(workplace.Store);
        int armful = Config.CarryCapacity < 1 ? 1 : Config.CarryCapacity;
        return (food + armful - 1) / armful;
    }

    /// <summary>Whether a hut's buffer has outrun the carrying — half full or more (D394).</summary>
    public bool BufferIsSwollen(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return !workplace.IsSite && workplace.Store.Capacity > 0
            && FoodIn(workplace.Store) * 2 >= workplace.Store.Capacity;
    }

    /// <summary>
    /// ⭐ The seats a met limit keeps for the carrying (D683): every seat of every standing hut of this trade whose
    /// buffer is swollen. Zero while none is — and then the old rule holds, a met limit stands the trade down.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe's Hollowmere, Year 25: the lodge held 2,184 meat and the shelves 636, so the 2,500 meat row was met —
    /// <see cref="HeldAgainstItsLimit"/> counts every buffer (D420) — and the met limit stood the hunters down. Nobody
    /// but the producer and the marketer clears a buffer (D370), the marketer reaches a lodge only after every counter
    /// is stocked and every dead larder emptied, and one carrier at a time took an armful a trip: the uncollected meat
    /// kept the limit met, the met limit kept the hunters off, and the lodge drained over years while two laborers
    /// stood idle. Joe's pick of three (D683): <i>"Hunters carry it in."</i> Measured first on the unattended harness
    /// (`ZzLodge`): with a free lodge and the shipped limits, the lodge fills in Year 1 and sits swollen for the whole
    /// fifty years with nobody seated in 29 valleys of 30 — there is no market there, so no marketer ever comes.
    /// </para>
    /// <para>
    /// <b>Every seat, not one, and not "the seats held now".</b> Swollen is D394's own word for a buffer the hands
    /// cannot keep up with, so the answer is all the hands. The quota derives what the village wants from its state
    /// (D16); reading who happens to hold a seat would make what it wants depend on what the allocator last did, and
    /// would read zero in exactly the stalled state this exists for. One carrier per hunt waiting
    /// (<c>ceil(food / meat_yield)</c>) was the other candidate: on a three-seat lodge it differs from this by one seat
    /// over a third of the swollen band, which no harness can tell apart, and it leaves a hunter standing as a laborer
    /// beside a lodge whose card says the hands cannot keep up. The seats fall to zero the tick the buffer drops below
    /// half; the marketer takes the rest as before.
    /// </para>
    /// </remarks>
    public int SeatsKeptToDrainSwollenBuffers(JobKind kind)
    {
        int seats = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace workplace = Workplaces[i];
            if (workplace.Kind == kind && BufferIsSwollen(workplace))
            {
                seats += workplace.Places;
            }
        }

        return seats;
    }

    /// <summary>
    /// ⭐ Whether every one of a hut's own hands may carry out of its buffer at once rather than one at a time (D683):
    /// the buffer is swollen (D394) and holds an armful for every seat filled, so nobody walks to it for nothing.
    /// </summary>
    /// <remarks>
    /// <see cref="SomebodyIsClearing"/>'s one claim per hut (D370) was written for a buffer of about one armful, where a
    /// second walker finds it empty; a lodge holds sixty-seven. Read only by the producer's own clearing
    /// (<c>TryClearOwnBuffer</c>) — the marketer's single claim in <c>PlanMarketErrand</c> is untouched. A buffer below
    /// an armful a hand keeps D370's one claim, so a farm's one-load buffer (D171) seldom qualifies and never sends a
    /// farmer for an empty armful.
    /// </remarks>
    public bool EveryHandMayCarry(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        return BufferIsSwollen(hut) && FoodIn(hut.Store) >= Config.CarryCapacity * hut.WorkerIds.Count;
    }

    /// <summary>
    /// The card's sentence for a buffer the hands cannot keep up with (D394) — and, when a met limit has stood the
    /// trade down and kept its seats for the carrying (D683), why the hands are carrying rather than working.
    /// </summary>
    /// <remarks>
    /// Joe's lodge card read <i>"Working — 2,184 waiting to be carried in, 55 armfuls"</i> with one hunter of three
    /// seated and the meat row met, and he asked whether there were not enough hunters. The reason is the limit, and
    /// the card names it; the top bar's ⚠ says the same thing from anywhere (<see cref="WhyTheLimitIsMet"/>).
    /// </remarks>
    /// <summary>"1 armful", "3 armfuls" — the screens review, finding 29 (D1286): it read "1 armfuls".</summary>
    internal static string Armfuls(int armfuls) => armfuls == 1 ? "1 armful" : $"{armfuls.Grouped()} armfuls";

    public string SwollenBufferNote(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        int food = FoodIn(workplace.Store);
        int armfuls = ArmfulsWaitingIn(workplace);
        if (JobsCatalog.LimitedBy(workplace.Kind) is Goods limited && LimitIsMet(limited) && StockLimits.For(limited) is int limit)
        {
            return $"The village has its {limit.Grouped()} {LimitRowNameOf(limited)} ({HeldAgainstItsLimit(limited).Grouped()} stored), "
                + $"so the {JobsCatalog.PluralOf(workplace.Kind)} are carrying it in rather than {JobsCatalog.DoingOf(workplace.Kind)} — "
                + $"{food.Grouped()} waiting, {Armfuls(armfuls)}.";
        }

        // ⭐ The warning first while it holds (`food-in-the-huts.md §4`, D964): the shelves thin, and the food here.
        return FoodWaitingNote(workplace) ?? $"Working — {food.Grouped()} waiting to be carried in, {Armfuls(armfuls)}.";
    }

    /// <summary>
    /// Why nobody is posted at a workplace the village has no use for just now — or null while somebody is, while the
    /// village wants hands here (<see cref="IdleNote"/> says so and lights the marker), or while the player asked for
    /// nobody (D136).
    /// </summary>
    /// <remarks>
    /// D147 kept the map's marker quiet for an empty building the village has no use for and promised the inspector the
    /// sentence instead — <i>"nobody works here — the village needs no foresters at the moment, because the logs limit
    /// of 200 is met"</i> — and the card read <i>"Working — 0 of 3 at it"</i> instead for two months, until Joe's lodge
    /// with nobody seated said it was working (D683). The reason is the quota's own
    /// (<see cref="LabourQuota.WhyTheVillageWantsNone"/>), never restated here; the marker stays quiet.
    /// </remarks>
    /// <param name="workplace">The building asked about.</param>
    /// <param name="kept">As <see cref="IdleNote"/>'s.</param>
    public string? NobodyPostedNote(Workplace workplace, KeptLabourPlan? kept = null)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (workplace.IsSite || workplace.Closed || workplace.StaffingOverride == 0 || workplace.WorkerIds.Count > 0
            || KeptLabourPlan.OrFresh(kept, this).For(workplace.Kind) > 0)
        {
            return null;
        }

        string why = LabourQuota.WhyTheVillageWantsNone(this, workplace.Kind, kept)
            ?? $"the village needs no {JobsCatalog.PluralOf(workplace.Kind)} at the moment";
        string waiting = BufferWorthClearing(workplace)
            ? $" The marketer carries in what is left — {FoodIn(workplace.Store).Grouped()} waiting."
            : string.Empty;
        return $"Nobody is posted here — {why}.{waiting}";
    }

    /// <summary>
    /// ⭐ All the food the village is holding — its stores <em>and</em> its workplaces (D161).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>This exists because <see cref="Workplace.Store"/> is about to be written to for the
    /// first time.</b> It has been on the type since D30 and nothing has ever put anything in
    /// it, so <see cref="FoodInGranaries"/> and <see cref="TotalFood"/> have never once
    /// disagreed. The farm fills a local store (`crops-and-orchards.md §3.1`), and on that day
    /// they diverge by up to a hundred food per farm — with the **birth gate**, the village-wide
    /// reason to gather, and the food stock limit all reading the blind one.
    /// </para>
    /// <para>
    /// <b>The failure it prevents is a village that quietly stops having children</b> because
    /// its food is in the wrong building — D155's symptom from a new direction, and structurally
    /// D81's bug: one comparison asking two different questions. D81 is recorded as *D76's seam
    /// for the fifth time*. **Found by writing the spec, before the farm existed.**
    /// </para>
    /// <para>
    /// <b>⚠️ Larders are deliberately excluded, and that boundary is load-bearing.</b> This sits
    /// between the two readers that already exist: wider than the granaries, narrower than
    /// <see cref="TotalFood"/>. A household's larder is food already *distributed* — counting it
    /// here would re-add the household term D153 deliberately removed from the birth gate.
    /// </para>
    /// </remarks>
    public int FoodTheVillageHolds()
    {
        int total = FoodInGranaries();
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Stockpile store = Workplaces[i].Store;
            for (int g = 0; g < edible.Count; g++)
            {
                total += store[edible[g]];
            }
        }

        return total;
    }

    /// <summary>Total logs anywhere a household or a builder could fetch them from.</summary>
    public int LogsInWarehouses() => TotalAccepting(Goods.Logs, static store => store.Logs);

    /// <summary>
    /// Total firewood the village can actually reach — the supply the fuel quota reads.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Any store that takes firewood, not only a warehouse (D79).</b> D29's rule is that a pile
    /// in <em>somebody's house</em> is not supply, because no errand reaches it — and that
    /// still holds, because household larders are not stores. But a cart and a storage pile
    /// are, and reading only warehouses made them invisible.
    /// </para>
    /// <para>
    /// <b>Measured by Joe, twice, and it starved his village.</b> A cold start has no warehouse,
    /// so this returned zero however much fuel was standing about: `WoodcuttersWanted` saw a
    /// village with no firewood at all and put every spare hand on the fuel chain, forever.
    /// His cart held <b>541 firewood</b> and nobody was foraging — <em>"they were cold too,
    /// but it was hunger that killed them."</em>
    /// </para>
    /// <para>
    /// <b>This is the D76 seam on the quota side</b>, which `specs/storage-piles.md §4.1`
    /// named and then did not fix. The lesson is that widening the finders was half the job:
    /// anything that answers <em>how much has the village got?</em> had the same bug.
    /// </para>
    /// </remarks>
    public int FirewoodInWarehouses() => TotalAccepting(Goods.Firewood, static store => store.Firewood);

    /// <summary>Firewood lying in heaps on the ground — split with nowhere to put it (D96), not yet carried in.</summary>
    public int FirewoodOnTheGround() => OnTheGround(Goods.Firewood);

    /// <summary>
    /// ⭐⭐ The firewood the village has made and nobody has burned — its stores' and its heaps'
    /// (D407). What a limit is met against and what the homes' want is weighed against.
    /// </summary>
    /// <remarks>
    /// ⛔⛔ <b>THE HEAPS WERE INVISIBLE, AND THAT WAS D395.</b> When the woodyard's store was full a
    /// split went down on the ground beside the hut (D96), and every "has the village enough?"
    /// counted the stores alone — so the woodcutter never saw the pile and split on: a two-home
    /// cold start held <b>718 firewood on the ground by tick 312</b> and 742 split for homes that
    /// wanted ~134, and the haulers later carried the heaps in past any limit (Joe, D395: *"firewood
    /// rose 400 → 962 past a set limit"*).
    /// </remarks>
    public int FirewoodTheVillageHas() => FirewoodInWarehouses() + FirewoodOnTheGround();

    /// <summary>
    /// ⭐⭐ Whether the village wants more firewood split — <b>the one question</b>, asked where a
    /// woodcutter sets out, before every split of a stint, and by the hiring quota (D407).
    /// </summary>
    /// <remarks>
    /// <para>
    /// With a limit set it is the player's number, met against the stores AND the heaps (D62's
    /// ceiling, and an ambition when it sits above what the homes want — the log limit's rule).
    /// With none, it is what the homes want: <see cref="LabourQuota.FirewoodShortfall"/>, the
    /// per-home target and the winter to come, against what they can fetch — the stores.
    /// </para>
    /// <para>
    /// ⚠️ <b>A split still goes ahead with the stores full</b> and sets its firewood down (D96): a
    /// split takes six logs out of the store, which is room, and a first draft that refused to split
    /// without room froze a village whose stores were packed with logs — the old endless splitting
    /// had been making that room all along (trap 117's shape).
    /// </para>
    /// <para>
    /// ⛔ <b>IT USED TO BE ONLY THE LIMIT</b> at the place a woodcutter set out, so with no limit set
    /// anybody seated at the hut split whenever there were logs — Joe, 2026-09-26: *"I can skip 10
    /// years without a woodcutter and still have lots of firewood. It seems like a non-factor."*
    /// </para>
    /// </remarks>
    public bool TheVillageWantsMoreFirewood() =>
        StockLimits.For(Goods.Firewood) is not null
            ? !LimitIsMet(Goods.Firewood)
            : LabourQuota.FirewoodShortfall(this) > 0;

    /// <summary>
    /// Whether a woodcutter may split a batch now (D538, `armful-and-meals.md §7a`): the village wants more
    /// firewood, and either it is short of its winter's need or the logs in store are more than the sites wait on.
    /// </summary>
    /// <remarks>
    /// <b>Derived floor, player ceiling (D62), and the ceiling yields to building between the two.</b> Under the
    /// derived need fuel comes first, as it always has (D17, D515), so nobody this rule holds back can freeze for
    /// it. Over it, the player's limit still asks for more — from spare logs only.
    /// </remarks>
    public bool MaySplitLogs() =>
        TheVillageWantsMoreFirewood()
        && (LabourQuota.FirewoodShortfall(this) > 0
            || LogsInWarehouses() - LogsTheSitesStillNeed() >= Config.LogsPerSplit);

    /// <summary>
    /// Logs every unfinished site still waits on — what a woodcutter leaves in the stores once the winter's
    /// firewood is in (D538). Summed when a woodcutter asks, never per tick for the village.
    /// </summary>
    public int LogsTheSitesStillNeed()
    {
        int waiting = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is { IsFinished: false, Demolishing: false } site)
            {
                waiting += site.StillNeeded(Goods.Logs);
            }
        }

        return waiting;
    }


    /// <summary>
    /// How much of any good the village's stores hold between them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The general form of the three named totals above</b>, added for the overview panel,
    /// which lists every value of <see cref="Goods"/> rather than the three the economy
    /// happens to be derived against. Driving that panel off the enum is what makes a new
    /// good appear the day it is added instead of the day somebody remembers the panel.
    /// </para>
    /// <para>
    /// <b>The named three stay</b>, and are not thin wrappers over this one: each carries a
    /// hard-won argument about <em>which</em> stores count (D79's firewood, above), and
    /// collapsing them into a general reader is how those arguments get lost. This answers a
    /// different question — <em>what is standing in the stores?</em> — and callers that mean
    /// one of the other three should keep saying so.
    /// </para>
    /// </remarks>
    public int InStores(Goods goods) => TotalAccepting(goods, store => store[goods]);

    /// <summary>Sum a good across every store that will hold it, reachable or not — a fallen-in one's too: it still gives.</summary>
    private int TotalAccepting(Goods goods, Func<Stockpile, int> read)
    {
        int total = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Gives(goods))
            {
                total += read(StoreBuildings[i].Store);
            }
        }

        return total;
    }

    /// <summary>How much food the village's granaries can hold between them.</summary>
    public int GranaryCapacity() => TotalIn(StoreKind.Granary, static store => store.Capacity);

    private int TotalIn(StoreKind kind, Func<Stockpile, int> read)
    {
        int total = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Kind == kind)
            {
                total += read(StoreBuildings[i].Store);
            }
        }

        return total;
    }

    /// <summary>
    /// The nearest store of a kind that satisfies <paramref name="usable"/>, or null.
    /// </summary>
    /// <remarks>
    /// <b>Nearest by travel cost, not by list order</b>, so a village with two granaries
    /// sends people to the one they can actually get to — which is the whole point of
    /// being allowed to build a second. Unreachable stores are skipped: with water
    /// impassable (D40) a granary on the far bank is not a long walk, it is no walk at
    /// all. Ties go to the lower id so two runs never disagree.
    /// </remarks>
    /// <summary>
    /// The nearest store that will <em>take</em> this good, whatever kind of building it is.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Ask by what a store holds, not by which building it is.</b> This is the fix for a
    /// bug that has now been patched four times: <c>TryTakeBuildingTimber</c>,
    /// <c>StoreForTheLoad</c>, the builder's material fetch and the woodcutter's log fetch
    /// each named <see cref="StoreKind.Warehouse"/> and each went blind the moment the goods were
    /// somewhere else. The founders' cart was the first store to expose it and the storage
    /// pile would have been the fifth.
    /// </para>
    /// <para>
    /// <em>"Where is the nearest warehouse?"</em> is a question about buildings.
    /// <em>"Where can I put these logs?"</em> is a question about goods, and only the second
    /// survives a new kind of store. <see cref="NearestStore"/> stays for the cases that
    /// genuinely mean a particular building — naming one, or refunding a demolition — but
    /// nothing that moves goods should be asking it.
    /// </para>
    /// <para>
    /// Unreachable stores are skipped and ties go to the lower id, exactly as
    /// <see cref="NearestStore"/> does: with water impassable (D40) a pile on the far bank
    /// is not a long walk, it is no walk at all.
    /// </para>
    /// </remarks>
    public StoreBuilding? NearestStoreAccepting(
        GridPos from, Goods goods, Func<StoreBuilding, bool> usable)
    {
        ArgumentNullException.ThrowIfNull(usable);

        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding store = StoreBuildings[i];
            if (!store.Accepts(goods) || !usable(store))
            {
                continue;
            }

            int cost = TravelCost.Cost(from, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    public StoreBuilding? NearestStore(GridPos from, StoreKind kind, Func<StoreBuilding, bool> usable)
    {
        ArgumentNullException.ThrowIfNull(usable);

        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding store = StoreBuildings[i];
            if (store.Kind != kind || !usable(store))
            {
                continue;
            }

            int cost = TravelCost.Cost(from, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    /// <summary>
    /// ⭐⭐ How many homes a market on this tile would be <b>the nearest food store for</b> — its
    /// service area, stated truthfully (D201, Joe).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe asked to see the market's service radius before placing it.</b> ⛔ <b>There is no
    /// radius, and drawing one would be drawing a lie</b> — a marketer picks the cheapest errand
    /// from wherever they are standing (§14.2) and households fetch from whatever store is
    /// nearest (§3), so nothing in the model refuses a distance. <b>Inventing a ring would also
    /// rebuild the catchment fence D120 deleted</b>, which is the one thing this project has
    /// already paid to take out.
    /// </para>
    /// <para>
    /// <b>⭐ So the honest answer is a count rather than a circle</b>, and it is exactly what
    /// makes a market worth having: *the homes for which this would be the closest place to get
    /// food.* Those are the households whose walk it shortens. **It is not circular** — it
    /// depends on where the granary and every other store already are, which is the point Joe
    /// made about positioning: a market beside the granary serves nobody, because the granary was
    /// already nearer.
    /// </para>
    /// <para>
    /// <b>Strictly nearer</b>, so a tie goes to the store that already exists — a market that
    /// merely matches the granary's walk has not shortened anybody's errand.
    /// </para>
    /// <para>
    /// <b>Occupied homes only</b>, since a market's job is feeding families rather than
    /// buildings — the same live-count rule <c>VillageEconomy.MarketStockWanted</c>'s caller uses.
    /// </para>
    /// </remarks>
    public int HomesAMarketHereWouldBeNearestFor(GridPos position)
    {
        int served = 0;

        for (int i = 0; i < Households.Count; i++)
        {
            Household household = Households[i];
            if (household.HomeTile is not GridPos home || LivingMembersOf(household) == 0)
            {
                continue;
            }

            int here = TravelCost.Cost(home, position);
            if (here == TravelCostField.Unreachable)
            {
                continue;
            }

            bool nearest = true;
            for (int s = 0; s < StoreBuildings.Count && nearest; s++)
            {
                StoreBuilding store = StoreBuildings[s];
                if (!CanEverHoldFood(store))
                {
                    continue;
                }

                int theirs = TravelCost.Cost(home, store.Tile);
                nearest = theirs == TravelCostField.Unreachable || here < theirs;
            }

            if (nearest)
            {
                served++;
            }
        }

        return served;
    }

    /// <summary>The walk from a tile to the nearest store that takes food, or -1.</summary>
    public int HaulWalkFrom(GridPos position)
    {
        StoreBuilding? store = NearestStoreAccepting(
            position, Goods.Produce, CanEverHoldFood);

        return store is null ? -1 : TravelCost.TicksBetween(position, store.Tile);
    }

    /// <summary>Any store of this kind, for naming things and for tests. Never for logic.</summary>
    /// <remarks>
    /// Deliberately awkward to call. If a piece of logic wants "the granary" it almost
    /// certainly wants either <see cref="FoodInGranaries"/> or
    /// <see cref="NearestStore"/>, and this is here so that the few places that really
    /// do just need a name have to say so.
    /// </remarks>
    public StoreBuilding AnyStoreOf(StoreKind kind) => FindStore(kind);

    private StoreBuilding FindStore(StoreKind kind)
    {
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Kind == kind)
            {
                return StoreBuildings[i];
            }
        }

        throw new InvalidOperationException($"The village has no {kind}.");
    }

    /// <summary>
    /// Walk every store in the world — homes, workplaces and buildings.
    /// </summary>
    /// <remarks>
    /// Goods live in several kinds of place now (D30), so "how much does the village
    /// have?" stopped being a loop over households. One place to ask it means a store
    /// added to a new kind of building is counted by everything that already asks,
    /// rather than being quietly missed by half of them.
    /// </remarks>
    public IEnumerable<Stockpile> AllStores()
    {
        for (int i = 0; i < Households.Count; i++)
        {
            yield return Households[i].Stockpile;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            yield return Workplaces[i].Store;
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            yield return StoreBuildings[i].Store;
        }
    }

    /// <summary>
    /// Move up to <paramref name="upTo"/> of <b>anything edible</b> from one pile to another,
    /// returning how much moved.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>&#9940; THE FIFTH PLACE THAT NAMED <c>Goods.Produce</c> WHERE IT SHOULD HAVE ASKED.</b>
    /// D277 made <em>"what counts as food?"</em> one question with one answer; D283 taught the
    /// mouth; <b>this teaches the hands.</b> Joe found the gap by looking at a granary:
    /// <em>"do the villagers actually eat the fish? I don't see any fish in any home larders."</em>
    /// They could not — every errand that stocks a larder took <c>Goods.Produce</c> by name, so
    /// <b>2,325 fish were decoration</b> and a villager died beside them.
    /// </para>
    /// <para>
    /// ⚠️ <b>In catalogue order, deliberately.</b> What to carry is data rather than a rule
    /// written in here, and a village that has only ever seen one food moves byte-for-byte as it
    /// did before fish existed — the sparse-hash rule, which is what keeps the goldens still.
    /// </para>
    /// <para>
    /// ⭐ <b>It lives here rather than in <c>BehaviorSystem</c> because a second caller arrived</b>
    /// (2026-09-05): the marriage dowry moved <c>Goods.Produce</c> by name, so <b>a family living on
    /// meat sent its child away with nothing.</b> Two places wanting *"move up to N of anything
    /// edible"* is one place too many for a private helper — D145: a rule is safe while it is
    /// read at one chokepoint and at risk the moment there are two ways to do it.
    /// </para>
    /// </remarks>
    public int MoveFood(Stockpile from, Stockpile into, int upTo)
    {
        if (upTo <= 0)
        {
            return 0;
        }

        int moved = 0;

        // ⭐ A varied diet (D523): a fetch brings home a share of each food the store holds, so the
        // granary's wheat reaches the larders and not only its forage.
        List<(Goods Good, int Amount)> load = FoodToTake(from, upTo);
        for (int k = 0; k < load.Count; k++)
        {
            (Goods goods, int take) = load[k];
            if (from.TryTake(goods, take))
            {
                into.Receive(goods, take);
                moved += take;
            }
        }

        return moved;
    }

    /// <summary>Food held anywhere in the village — <b>every kind of it</b>.</summary>
    /// <remarks>
    /// ⛔ <b>THIS SUMMED <c>Goods.Produce</c> ALONE, AND IT IS WHAT JOE SAW.</b> The overview read
    /// *"Food 0"* from here while the stock-limits panel read 3,043 from
    /// <see cref="FoodTheVillageHolds"/> — <b>two panels on one screen disagreeing, and this
    /// was the wrong one.</b> Fish and meat were invisible to it, so `ClockSystem`'s season
    /// summary and `LabourQuota`'s ration check were both reading a village poorer than the one
    /// on screen. *D283's family: the totals were converted and the stragglers were not.*
    /// </remarks>
    public int TotalFood()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += FoodIn(store);
        }

        return total;
    }

    /// <summary>Logs held anywhere in the village, plus any in someone's arms.</summary>
    public int TotalLogs()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += store.Logs;
        }

        for (int i = 0; i < Villagers.Count; i++)
        {
            total += Villagers[i].CarriedLogs;
        }

        return total;
    }

    /// <summary>Firewood held anywhere in the village, plus any in someone's arms.</summary>
    public int TotalFirewood()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += store.Firewood;
        }

        for (int i = 0; i < Villagers.Count; i++)
        {
            total += Villagers[i].CarriedFirewood;
        }

        return total;
    }
}
