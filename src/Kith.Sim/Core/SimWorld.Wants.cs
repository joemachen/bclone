using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// Food a household aims to have stored before it stops foraging and rests.
    /// </summary>
    /// <remarks>
    /// Scales with the number of mouths. A fixed target was tuned for Phase 0's
    /// single villager, and left a four-person household permanently one bad season
    /// from empty — perpetually foraging, never building a surplus, and therefore
    /// never having children. A household stores enough for <em>everyone in it</em>.
    /// </remarks>
    /// <remarks>
    /// ⭐ <b>CLAMPED BY THE HOUSE SINCE D399.</b> A larder has walls (<see cref="LarderCapacity"/>)
    /// and the hearth's share is reserved first, so a family bigger than their house can hold
    /// keeps less of a winter at home and walks to the granary more often — which is the house
    /// tiers' hook (D206) and a sentence the card can say. ⛔ Without the clamp the top-up loop
    /// (`BehaviorSystem.StillShort`) would chase a number the larder can never reach.
    /// </remarks>
    public int TargetFoodFor(Household household)
    {
        // ⭐ W8 (call 11): a larder that has taken a burnt-out family in feeds them too.
        int wanted = Config.StockpileTarget * Math.Max(1, LivingMembersOf(household) + LodgersAt(household));
        // The family's own house's walls and its own hearth's share (D719): a cottage keeps more food at home.
        int walls = LarderCapacityOf(household.HasHome ? household.HomeKind : BuildingKind.Home);
        int room = walls == int.MaxValue
            ? int.MaxValue
            : walls - FirewoodWantedFor(household);

        return wanted < room ? wanted : room;
    }

    /// <summary>
    /// Food the village wants in the granary — a winter's store for everyone.
    /// </summary>
    /// <remarks>
    /// <b>This is what makes a village store mean anything.</b> A forager who stops
    /// the moment their own larder is full produces no surplus, so the granary stays
    /// empty, so a household with nobody foraging has nothing to fetch and starves
    /// beside neighbours who are resting. That is what happened the first time this
    /// ran: the founding woodcutters starved in year one while the other house sat on
    /// three hundred food and its foragers put their feet up.
    /// <para>
    /// So there are two reasons to keep working: my family is short, or the village
    /// is. The second one is the entire argument for having a granary.
    /// </para>
    /// <para>
    /// <b>Deliberately unbounded, and that is what makes it a ceiling.</b> It is the
    /// birth gate's question — <em>could this village feed another mouth through a
    /// winter?</em> — so it has to keep asking for a winter's store for everyone alive,
    /// even once that is more than the granary could physically hold. When it exceeds
    /// what the building holds, the gate shuts and the village stops growing at the
    /// size its buildings support (<see cref="VillageEconomy.PopulationCeiling"/>).
    /// </para>
    /// <para>
    /// <b>Do not use it to decide whether anyone should go out and work.</b> That is a
    /// different question and it lives in <see cref="FoodTheVillageHasRoomFor"/>.
    /// Answering both with this one number killed the village outright: above the
    /// ceiling the target is unreachable by construction, so "does the village want
    /// more food?" was permanently yes, every hand stayed on the berry patches
    /// forever, nobody was ever spared for the woodcutter's hut, and a settlement of
    /// thirty froze to extinction in its twelfth decade with a full granary and a
    /// woodpile it never split. Two questions, one field — the same mistake D21 is a
    /// record of.
    /// </para>
    /// </remarks>
    public int TargetFoodForTheGranary() => Config.StockpileTarget * Population;

    /// <summary>What every living household's larder would hold if it were full (D399).</summary>
    /// <remarks>
    /// The households' own targets, summed — clamped by the house (<see cref="TargetFoodFor"/>),
    /// so a village of small houses produces for less. ⛔ Not a second demand on the same food:
    /// it is the part of the village's need that ends up in cupboards rather than on shelves, and
    /// it is counted here because <see cref="FoodTheVillageHolds"/> deliberately does not count it.
    /// </remarks>
    /// <summary>How much more food every living household's larder would take (D399).</summary>
    public int LarderRoomForFood()
    {
        int total = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            if (LivingMembersOf(Households[i]) > 0 && !IsTakenIn(Households[i]))
            {
                int room = TargetFoodFor(Households[i]) - FoodIn(Households[i].Stockpile);
                if (room > 0)
                {
                    total += room;
                }
            }
        }

        return total;
    }

    public int FoodTheLardersWant()
    {
        int total = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            if (LivingMembersOf(Households[i]) > 0)
            {
                total += TargetFoodFor(Households[i]);
            }
        }

        return total;
    }

    /// <summary>
    /// Food worth gathering for the village store — the target, or what will fit,
    /// whichever is less.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The work question, as against the birth question above. <b>A village cannot want
    /// more food than it has somewhere to put</b>, and a forager standing at a full
    /// store should go and do something else — which is exactly the pressure capacity
    /// was added to create (spec §4: "a full warehouse means a producer has somewhere to
    /// stop").
    /// </para>
    /// <para>
    /// <b>Asked by capability, not by kind, and this was the fifth site of D76's bug.</b>
    /// It used to read <see cref="GranaryCapacity"/> — granaries only — while the amount
    /// it was compared against, <see cref="FoodInGranaries"/>, counts every store that
    /// takes food. <b>One comparison, two different questions</b>, and the cold start is
    /// the world where they part company: a village with a pile and a cart and no granary
    /// scored zero room, so <em>"does the village want more food?"</em> answered <b>no,
    /// forever</b>. Measured on Joe's opening before the fix: the village-wide reason to
    /// work fired on <b>0.0%</b> of gatherable ticks, against 99.9% once asked this way,
    /// while a pile stood beside them with room for eleven hundred.
    /// </para>
    /// <para>
    /// <b>What that cost is the whole of D81.</b> With no village-wide reason to work,
    /// the only reason left is a household's own larder — so the family whose larder
    /// filled first rested for a century while their neighbours did the work, which is
    /// precisely the failure <see cref="TargetFoodForTheGranary"/>'s own remarks predict
    /// two methods above: <em>"the founding woodcutters starved in year one while the
    /// other house sat on three hundred food and its foragers put their feet up."</em>
    /// </para>
    /// <para>
    /// <b>Room, not raw capacity.</b> A pile packed with logs genuinely has nowhere to
    /// stack berries — <see cref="Stockpile.Capacity"/> is total across every kind of
    /// goods — so this asks what the village could <em>end up</em> holding: the food
    /// already stored, plus the space left beside it.
    /// </para>
    /// <para>
    /// <b>The birth gate is deliberately untouched.</b> <see cref="GranaryCapacity"/>
    /// still answers by kind, because <em>how big may this village get?</em> is answered
    /// per granary on purpose (D33, D39) — "build another one" is the intended reply, and
    /// widening it here would have moved the population ceiling while fixing a labour bug.
    /// Two questions, two readers.
    /// </para>
    /// </remarks>
    public int FoodTheVillageHasRoomFor()
    {
        // ⛔ D409: THERE IS NO FOOD TOTAL TO SET ANY MORE. The paragraphs below are D216's history;
        // D216's rule itself — *the player's number is what the producer works toward* — now lives
        // per good, in `WantsMoreOf`. This method answers the village's derived need.
        //
        // ⭐⭐ (D216, HISTORY) THE PLAYER'S NUMBER IF THEY HAVE GIVEN ONE, THE DERIVED TARGET IF NOT.
        //
        // **This read the derived target ONLY, so a food limit was invisible to the one person
        // who would produce toward it.** Joe, playing: *"if there are trees marked for harvest,
        // foragers will gather trees even though the food limit is not yet met [set to 2000]."*
        // Measured on his shape of village: **a limit of 2000 and no limit at all produced
        // byte-identical behaviour** — 959 forager ticks gathering and 871 clearing in both arms.
        // A control that changes nothing is D212's stone box, on the good the whole economy is
        // derived from.
        //
        // **This is exactly D62's *derived floor, player ceiling*** — and the floor half is
        // unaffected, because `TargetFoodForTheGranary` is what the BIRTH gate reads
        // (`HouseholdSystem`) and that deliberately stays derived (D153). The player's number
        // governs *work*; the derived number governs *children*. Two questions, two readers.
        //
        // ⚠️ A limit BELOW the derived floor is obeyed rather than argued with, which is D62's
        // own rule — `SetStockLimit` already warns at the moment it is set, because *a game that
        // refuses the player's number is arguing with them, and one that obeys it silently has
        // killed them without saying so.*
        // ⭐⭐ THE SHELVES AND THE CUPBOARDS, SINCE D399 — and leaving the cupboards out was what
        // made the household reason load-bearing without anybody noticing. `TargetFoodForTheGranary`
        // is *"a winter per head on the shelves"*, and it is also the bar the birth gate reads
        // (D153). While a forager also went out for their own larder, that second reason produced
        // the surplus that carried a village over the bar. Take it away (Joe, D399: *"only because
        // the village wants food"*) and the village produces exactly to a target that IS the bar,
        // eats it, and never crosses: measured at **93 alive → 1 over twelve seeds**, every village
        // stuck at its four founders for fifty years with produced ≈ eaten to within a meal.
        //
        // ⭐ So the village produces for what the village needs: the shelves' target **plus what
        // the households' cupboards hold**, because a larder is deliberately outside the number
        // the rules read (Joe's rule, D394: *"storage, in transit to storage and in markets"*) and
        // food that goes home is still food somebody had to bring in. ⛔ The player's limit still
        // caps the lot — it is a ceiling over everything, which is D62.
        // ⛔ NO LONGER THE PLAYER'S NUMBER (D409): there is no food total to set. Each food's own
        // row stops its own trade; what the village needs stays derived.
        int wanted = TargetFoodForTheGranary() + FoodTheLardersWant();

        // Across every store the village can actually put food in (D76, D79) — the
        // granaries it has built, the pile the player dropped on day one, and the cart
        // they arrived in.
        //
        // ⛔ STILL CAPPED BY ROOM, and that is not a hedge: *a village cannot want more food
        // than it has somewhere to put* (D33, D76). Asking for 2000 with granaries for 900 is a
        // request for granaries, and the forager who stops now says so out loud rather than
        // wandering off to fell a tree — see `BehaviorSystem`'s note where this is read.
        // ⭐⭐ AND A CUPBOARD IS SOMEWHERE TO PUT FOOD (D399). The room cap is D33/D76's rule —
        // *a village cannot want more food than it has somewhere to put* — and it reads the
        // SHELVES only. Measured when the household reason went: the shelves' room is choked by
        // logs and firewood most of the year (a mixed store keeps only half its room for food,
        // D361), so the village said it wanted no more food on **83 % of ticks while holding 119
        // of 616** — and with nobody foraging for their own cupboard any more, that was the
        // village. Larders are deliberately outside the number the rules read (D394) and they are
        // still a place a load can go, so the room they have left counts as room.
        int capacity = FoodInGranaries() + RoomLeftForFood() + LarderRoomForFood();
        return wanted < capacity ? wanted : capacity;
    }

    /// <summary>
    /// ⭐⭐ Whether the trade that brings in this food should go out for more — <b>D216's rule, one
    /// good at a time</b> (D409).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>With the player's limit on this good set, it is his number</b>: the trade works toward it
    /// and stops at it, whatever the other foods hold — D216's *"a limit of 2000 and no limit at all
    /// produced byte-identical behaviour"* is the reason the number is an ambition as well as a
    /// ceiling. <b>With none, it is the village's derived need</b>, <see cref="TheVillageWantsMoreFood"/>,
    /// unchanged — which keeps every village with no limits byte-identical.
    /// </para>
    /// <para>
    /// ⛔ <b>And never past the room there is</b> (D33, D76): a village cannot want food it has
    /// nowhere to put, limit or no limit.
    /// </para>
    /// </remarks>
    public bool WantsMoreOf(Goods food)
    {
        food = GoodsCatalog.LimitRowOf(food); // ⭐ 7E: a counted good asks its row's (`wild-split.md §5.4`)
        if (StockLimits.For(food) is not int limit)
        {
            return TheVillageWantsMoreFood();
        }

        return HeldAgainstItsLimit(food) < limit
            && RoomLeftForFood() + LarderRoomForFood() > 0;
    }

    /// <summary>Why the trade that brings in this food is not going out, or null while it is (D409).</summary>
    public string? WhyTheVillageWantsNoMoreOf(Goods food)
    {
        food = GoodsCatalog.LimitRowOf(food); // ⭐ 7E: a counted good asks its row's (`wild-split.md §5.4`)
        if (WantsMoreOf(food))
        {
            return null;
        }

        if (StockLimits.For(food) is int limit && HeldAgainstItsLimit(food) >= limit)
        {
            // ⭐ Said where it is (D1186, `food-reaches-the-table.md §5`): with half or more of what meets the row in workplaces'
            // buffers, the one holding most is named — Joe's Willowdale met its 2,500 meat with 21,600 in barn 1.
            int held = HeldAgainstItsLimit(food);
            return WaitingInABuffer(food, held) is (Workplace hut, int there)
                ? $"you asked the village to keep {limit.Grouped()} {GoodsCatalog.LimitRowName(food)} and it has {held.Grouped()} — "
                    + $"{there.Grouped()} of it waits in {hut.Name}, not yet carried in"
                : $"you asked the village to keep {limit.Grouped()} {GoodsCatalog.LimitRowName(food)} and it has {held.Grouped()} stored";
        }

        return WhyTheVillageWantsNoMoreFood()
            ?? $"every store that takes food is full — {FoodInGranaries()} in the stores, and nowhere to put more";
    }

    /// <summary>
    /// ⭐ Whether a trade whose first good's row is met is kept working for its second (D708, D1004) — the hunter's hides: the
    /// first row set and met, the row's <c>also_limited_by</c> set and not met, and a store with room for the second good.
    /// </summary>
    /// <remarks>
    /// Joe, 2026-11-07: <i>"if meat limit is met, keep hunters there for leather. when leather and meat limits are met they
    /// can idle."</i> ⭐ And 2026-11-30 (D1004): <i>"they should still hunt for leather and discard the meat if the leather cap isn't reached"</i> — <b>no cap</b>: D714's
    /// <i>twice the meat row</i> is gone, because the meat of such a hunt no longer comes home (<see cref="LeaveACarcass"/>),
    /// so it cannot swell the lodge. The room asked is the hide's, for the same reason. Read by the hunter's plan, the kill
    /// and the quota, so the seat, the walk and the carcass agree.
    /// </remarks>
    public bool KeptWorkingForItsSecondGood(JobKind kind) =>
        JobsCatalog.LimitedBy(kind) is Goods first
        && LimitIsMet(first)
        && JobsCatalog.AlsoLimitedBy(kind) is Goods second
        && StockLimits.For(second) is int limit
        && HeldAgainstItsLimit(second) < limit
        && SomewhereToPut(second);

    /// <summary>
    /// ⭐ The lodge's card (D1004, call 8 — Joe's lodge card never said why the leather stopped): while its first row is met,
    /// whether its hands hunt on for the hides and leave the meat, or wait with both rows met — null otherwise, and for a
    /// trade with no second good.
    /// </summary>
    public string? SecondGoodCardNote(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (JobsCatalog.LimitedBy(workplace.Kind) is not Goods first || JobsCatalog.AlsoLimitedBy(workplace.Kind) is not Goods second
            || !LimitIsMet(first) || StockLimits.For(first) is not int firstLimit || StockLimits.For(second) is not int secondLimit)
        {
            return null;
        }

        string hands = JobsCatalog.PluralOf(workplace.Kind);
        if (KeptWorkingForItsSecondGood(workplace.Kind))
        {
            return $"The village has its {firstLimit.Grouped()} {GoodsCatalog.NameOf(first)} — the {hands} {JobsCatalog.DoingOf(workplace.Kind)} on "
                + $"for the {secondLimit.Grouped()} {GoodsCatalog.NameOf(second)} it asked for ({HeldAgainstItsLimit(second).Grouped()} held), "
                + $"and leave the {GoodsCatalog.NameOf(first)} in the woods.";
        }

        return HeldAgainstItsLimit(second) >= secondLimit
            ? $"The village has its {GoodsCatalog.NameOf(first)} and its {GoodsCatalog.NameOf(second)} — the {hands} wait."
            : null;
    }

    /// <summary>
    /// What a hunter out for the hides says (D708): <i>"the village has its 2,500 meat, but only 120 of the 200 leather it
    /// asked for — hunting for the hides"</i>.
    /// </summary>
    public string SecondGoodNote(JobKind kind)
    {
        Goods first = JobsCatalog.LimitedBy(kind) ?? throw new InvalidOperationException($"{JobsCatalog.NameOf(kind)} names no limited_by");
        Goods second = JobsCatalog.AlsoLimitedBy(kind) ?? throw new InvalidOperationException($"{JobsCatalog.NameOf(kind)} names no also_limited_by");
        string firstHeld = StockLimits.For(first) is int firstLimit ? firstLimit.Grouped() : HeldAgainstItsLimit(first).Grouped();
        int secondLimit = StockLimits.For(second) ?? 0;
        return $"the village has its {firstHeld} {GoodsCatalog.NameOf(first)}, but only {HeldAgainstItsLimit(second).Grouped()} of the "
            + $"{secondLimit.Grouped()} {GoodsCatalog.NameOf(second)} it asked for — {JobsCatalog.DoingOf(kind)} for the {GoodsCatalog.NameOf(second)}";
    }

    /// <summary>
    /// Why the village has stopped wanting food, or null while it still does.
    /// </summary>
    /// <remarks>
    /// <b>For the sentence, not the decision</b> (METHODOLOGY §4, D216). A forager who falls
    /// through to clearing painted ground looks exactly like a forager who has decided timber
    /// matters more than food — which is what Joe read off the screen — and the two have
    /// completely different answers: *raise the limit* against *build a granary*.
    /// </remarks>
    public string? WhyTheVillageWantsNoMoreFood()
    {
        int holds = FoodTheVillageHolds();
        if (TheVillageWantsMoreFood())
        {
            return null;
        }

        // ⭐ THE NUMBER SAYS WHERE IT IS (D394). Joe read *"it has 3092"* on a farm's card beside a
        // bar saying 245 and asked where the food was: the difference was a lodge nobody had
        // carried out. A quoted total that is more than the shelves names the huts.
        if (holds >= TargetFoodForTheGranary() && RoomLeftForFood() > 0)
        {
            return $"the village has the {TargetFoodForTheGranary()} food it needs — {holds} held{WhereTheFoodIs()}";
        }

        return $"every store that takes food is full — {FoodInGranaries()} in the stores, and nowhere to put more";
    }

    /// <summary>The clause after a quoted total: where it is, when any of it is off the shelves.</summary>
    private string WhereTheFoodIs()
    {
        int huts = FoodWaitingInHuts();
        return huts > 0
            ? $" — {FoodInGranaries()} on the shelves and {huts} still in the huts"
            : string.Empty;
    }

    /// <summary>
    /// Whether anybody should go out for food — <b>two questions, each asked of the right
    /// number</b> (D362).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>ONE COMPARISON WAS ASKING BOTH, AND IT STARVED A FISHER BESIDE AN EMPTY GRANARY.</b>
    /// *"Is there enough?"* is asked of everything the village holds, buffers included (D161 — a
    /// farm's buffer is the village's food). *"Is there ROOM?"* is a question about the stores'
    /// shelves, and only what is ON the shelves can fill them — but it was asked of the same
    /// number, so a fishing hut holding 560 fish beside a granary emptied to nothing read as
    /// *"every store that takes food is full — 632 held, and nowhere to put more"*, and the fisher
    /// stood down. Joe's village did the same one building over: a lodge of meat counted against
    /// the food limit, every producer stood down, and the granaries drained to zero.
    /// </para>
    /// <para>
    /// So: the village wants more food while it holds less than it wants (the player's number, or
    /// the derived target) AND its stores have room to put any. Buffers count toward the first and
    /// never toward the second.
    /// </para>
    /// </remarks>
    public bool TheVillageWantsMoreFood()
    {
        // ⭐⭐ THE SHELVES AND THE CUPBOARDS (D399), and leaving the cupboards out is what made
        // the household reason load-bearing without anybody noticing. `TargetFoodForTheGranary`
        // is a winter per head on the shelves — and it is also the bar the birth gate reads
        // (D153). While a forager ALSO went out for their own larder, that second reason produced
        // the surplus that carried a village over the bar; with it gone (Joe, D399) the village
        // produced exactly to a target that IS the bar, ate it, and never crossed — **93 alive
        // → 1 over twelve fixture seeds**, every village stuck at its four founders.
        //
        // ⛔ AND *SOMEWHERE TO PUT IT* INCLUDES A CUPBOARD. The room test is D33/D76's rule — a
        // village cannot want more food than it has somewhere to put — and it read the SHELVES
        // alone, whose room is choked by logs and firewood most of the year (a mixed store keeps
        // half its room for food, D361). Measured: the village said it wanted no more food on
        // **83 % of ticks while holding 119 of 616**. A larder is deliberately outside the number
        // the rules read (D394) and is still a place a load can go.
        // ⛔ NO LONGER THE PLAYER'S NUMBER (D409): there is no food total to set. Each food's own
        // row stops its own trade; what the village needs stays derived.
        int wanted = TargetFoodForTheGranary() + FoodTheLardersWant();
        // ⚠️ THE LEFT SIDE IS WHAT THE RULES READ — the shelves and the huts, never the cupboards
        // (D394, Joe's rule). Counting larders on both sides let a village fill its cupboards and
        // stop with half-empty shelves, and the birth gate reads the shelves (D153): measured, it
        // recovered the collapse only from 1 alive to 17 of a 93 baseline. The village produces
        // until the SHELVES hold what the shelves and the cupboards both want.
        return FoodTheVillageHolds() < wanted
            && RoomLeftForFood() + LarderRoomForFood() > 0;
    }

    /// <summary>Free space across every STORAGE building that would take food (D370: the market is a counter, and its room is not somewhere a producer can put a catch).</summary>
    private int RoomLeftForFood()
    {
        int room = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].IsStorage && AcceptsFood(StoreBuildings[i]))
            {
                room += StoreBuildings[i].Store.FreeSpace;
            }
        }

        return room;
    }
}
