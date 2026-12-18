using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// Whether a workplace's own buffer is <b>full enough to be worth a marketer's walk</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>BOTH HALVES OF THIS WERE FARM-SHAPED AND NEITHER COULD SEE A FISHERY</b>
    /// (2026-09-03). It asked <c>workplace.Store[Goods.Produce] &gt; 0</c>, so a hut brimming with **fish**
    /// read as empty; and it measured "nearly full" against <c>crop_yield_per_tile</c>, which is
    /// what one tile of a FARM gives up. *A farmhouse was the only building with a buffer when
    /// this was written, and it was written as though it always would be.*
    /// </para>
    /// <para>
    /// ⭐ It asks the catalogue now (D277's <c>EdibleGoods</c> door) and measures the room against
    /// <b>what this workplace puts down in one go</b>, so the farm's own answer is unchanged and a
    /// fishery gets the same rule honestly rather than by coincidence.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>AND FOOD IN A BUFFER IS FOOD NOBODY CAN EAT UNTIL SOMEBODY CARRIES IT — SO AN ARMFUL
    /// OF IT IS WORTH THE WALK WHENEVER A STORE HAS ROOM</b> (D362). "Nearly full" was written when
    /// the only buffer was a farm's hundred; D290, D293 and D361 made the fishing hut and the
    /// lodge three loads deep, and Joe's village starved beside 1,780 meat: seven hunts filled the
    /// lodge, `FoodTheVillageHolds` counted it (D161, correctly — it IS the village's food), every
    /// food producer's Wants went to 0, one marketer moved 40 an armful, and the moment the lodge
    /// was a load short of full it was *"not worth clearing"* — so fifteen people rested for two
    /// years while the granaries drained to nothing. Thirteen starved in Fall of Year 31. A
    /// buffer is a pass-through, and D161's count is honest only while it behaves like one.
    /// </para>
    /// </remarks>
    public bool BufferWorthClearing(Workplace workplace) => GoodWorthClearing(workplace) is not null;

    /// <summary>
    /// The good in a workplace's buffer worth somebody's walk — <b>food first, then any other good</b>
    /// (D420) — or null when there is none.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>Every good, because the hide goes into the lodge now</b> (D420,
    /// `stock-limits-and-laborers.md §4.5`). A buffer that only its food could leave would fill with
    /// hides until the meat had no room — the room is shared. Food is asked first, so a hut holding
    /// food answers exactly as it did.
    /// </para>
    /// <para>
    /// ⭐ AN ARMFUL, AND SOMEWHERE TO PUT IT — asked of STORAGE (D370). The first draft of D362 asked
    /// every store, market included, and the code's own comment at `StoreForTheLoad` describes what
    /// two finders that disagree about "room" do: a carrier takes an armful because the market has
    /// space, is sent to a granary because only storage may take it, finds it full, sets the load
    /// down at the door and goes home — and comes back for it. The "nearly full" arm this used to
    /// end with is gone: a buffer below an armful is not worth anybody's walk, full or not.
    /// </para>
    /// </remarks>
    public Goods? GoodWorthClearing(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        // ⭐ The tavern's cups and its pot are its own (7G, `kitchen.md §5.4`): nobody carries them off to a store.
        if (workplace.IsSite || workplace.Kind == JobKind.TavernKeeper)
        {
            return null;
        }

        // ⭐ A SHOP STARVING FOR ITS INPUT OUTRANKS A ROUTINE FOOD ARMFUL (D665): one armful of hides for the tailor, then
        // the meat again. Joe's Greyford lodge held 1,800 meat the whole year with the hunters at work, so "food first"
        // named the meat on every trip and 16 hides waited as they had before D664. One armful of hides between meat
        // armfuls locks no food in (D362's fear); a coat's worth is 5.
        for (int g = 0; g < workplace.Store.Slots; g++)
        {
            var goods = (Goods)g;
            if (AStandingShopIsShortOf(goods, workplace.Store[goods]) && SomewhereToPut(goods))
            {
                return goods;
            }
        }

        // ⭐ EVERY FOOD IS ASKED (D665). Until then the first food held decided for all of them and a `break` followed —
        // so 11 forage a hunter had put down with his catch (he puts down everything he carries, D420) kept 2,622 meat in
        // Joe's lodge for a season with an empty granary set to meat beside it: nobody came, because the first food was
        // short of an armful and the meat was never asked. A food short of an armful keeps nothing in — not the meat,
        // not the hides.
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            if (WorthTheWalk(edible[i]))
            {
                return edible[i];
            }
        }

        for (int g = 0; g < workplace.Store.Slots; g++)
        {
            var goods = (Goods)g;
            if (!GoodsCatalog.Edible(goods) && WorthTheWalk(goods))
            {
                return goods;
            }
        }

        return null;

        // ⭐ An armful — or, for a hide, a coat's worth when the tailor has nothing to sew (D664, rule B).
        bool WorthTheWalk(Goods goods) =>
            (workplace.Store[goods] >= Config.CarryCapacity || AStandingShopIsShortOf(goods, workplace.Store[goods]))
            && SomewhereToPut(goods);
    }

    /// <summary>
    /// ⭐ Whether a standing batch workplace takes this good as its input and the stores hold less than one batch of it
    /// (D664, `clothing.md §3.5`) — then a buffer holding a batch's worth is worth the walk short of an armful. Joe's
    /// Year-54 village: 50 hides in the lodge, none in any store, a tailor with nothing to sew, for two years. This is
    /// the one case D370's <i>below an armful is nobody's walk</i> gives way, and it is named: a good a standing shop
    /// is starving for. Never a food — a hungry village is the food floor's business (D362), not a shop's.
    /// </summary>
    /// <remarks>
    /// <para>Asked when a carrier decides and when the quota counts the marketer's errands — never per tick.</para>
    /// <para>
    /// ⛔ <b>"Short" is the shop's own question: no store it can reach holds a batch</b> (D713, <see cref="StoreHoldingABatchOf"/>).
    /// It was the stores' TOTAL against a batch, and the two disagreed in Joe's Elderwood for forty years: 1 leather in the
    /// stockpile and 1 in the warehouse made 2, a coat's worth, so the 77 hides in the lodge were "not needed" — while
    /// the tailor, who fetches a batch from one store, found none and sewed nothing from Year 70.
    /// </para>
    /// </remarks>
    public bool AStandingShopIsShortOf(Goods goods, int held)
    {
        // ⭐ Nothing held is never a batch's worth (every batch takes at least one, refused at load otherwise) — so the
        // shops are not walked for a good the buffer has none of (D1284, the code review's finding 2: `GoodWorthClearing`
        // asked every one of 54 goods of every shop, and since D1255 each shop's batch is built afresh).
        if (held <= 0 || GoodsCatalog.Edible(goods))
        {
            return false;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace shop = Workplaces[i];
            // ⭐ A dug batch (7H) takes nothing from a store, so nothing is carried to one for it.
            if (shop.IsSite || Batches.For(shop.Kind) is null or { Dug: true })
            {
                continue;
            }

            // The shop's own batch — a tailor's shop's the coat its card is set to (D1057), so the fleeces in a barn's buffer go to a
            // store for a shop set to wool, and to none for a village whose shops all sew leather.
            if (BatchAt(shop) is not Batch batch || batch.Input != goods)
            {
                continue;
            }

            return held >= batch.InputPerBatch && StoreHoldingABatchOf(shop.Tile, batch) is null;
        }

        return false;
    }

    /// <summary>
    /// ⭐⭐ Whether any STORAGE building would take this good right now — <b>the one answer to
    /// "is there room?"</b> (D370).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe: *"when the granary is full and there is no more food storage on the map, the villagers
    /// will constantly bounce back and forth between their home and the granary."* Four
    /// predicates asked the question and disagreed — the heap fetch and the buffer rule asked
    /// every store, the market included; the load's destination asked storage only (D199, the
    /// market is a counter) and then fell back to a granary full or not (D48/D80). This is the
    /// door they all go through now: storage only, room for the good, the market never.
    /// </para>
    /// <para>
    /// A marketer stocking the counter asks <c>NearestCounterWithRoomFor</c> instead; that is
    /// the trade's own leg and the market's own cap (D358).
    /// </para>
    /// </remarks>
    public bool SomewhereToPut(Goods goods)
    {
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].IsStorage && StoreBuildings[i].HasRoomFor(goods))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐ How much of a good the storage has room for, all of it together — Σ <c>RoomFor</c> over the storage buildings
    /// <see cref="SomewhereToPut"/> says yes to, so the two never disagree (`food-in-the-huts.md §5a`, D1280). What a hut is
    /// emptied by when the load goes to storage: Ravenscar's fishing hut sent its cart of 240 to a granary with room for 20, and
    /// the rest was set down at the door. Asked once a carry, never per tick.
    /// </summary>
    public int StorageRoomFor(Goods goods)
    {
        int room = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].IsStorage && StoreBuildings[i].HasRoomFor(goods))
            {
                room += StoreBuildings[i].RoomFor(goods);
            }
        }

        return room;
    }

    /// <summary>The nearest storage building with room for the good, by travel cost — or null. See <see cref="SomewhereToPut"/>.</summary>
    public StoreBuilding? NearestStorageWithRoomFor(GridPos from, Goods goods) =>
        NearestStoreAccepting(from, goods, store => store.IsStorage && store.HasRoomFor(goods));

    /// <summary>
    /// Whether a producer's hut can no longer take what one more cast, kill or reap puts in it —
    /// <b>the moment the buffer becomes the producer's own errand</b> (D370).
    /// </summary>
    /// <remarks>
    /// Joe: *"it should only be 1) the fisherman (when its full) and 2) the marketer (when they have
    /// nothing more pressing). it is first and foremost the fisherman's job."*
    /// </remarks>
    public bool HutCannotTakeAnotherLoad(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return !workplace.IsSite && workplace.Store.FreeSpace < OneLoadFrom(workplace);
    }

    /// <summary>
    /// The fish a fisher brings in at a cast — the Phase 1 fishery's flat catch (Joe: <i>"a consistent source of food that does not
    /// run out"</i>), scaled by vigour, then the village's technique and the fisher's tool; never under one. Deterministic, so a cast
    /// can be asked about before it is made (F8, D1304).
    /// </summary>
    public int NextCatchOf(Villager fisher)
    {
        ArgumentNullException.ThrowIfNull(fisher);
        int caught = YieldFor(fisher, JobKind.Fisher, Config.FishYield * fisher.Vigour / 100);
        return caught < 1 ? 1 : caught;
    }

    /// <summary>
    /// ⭐ Whether the hut cannot take the whole of this fisher's next catch (the economy review's F8, `food-in-the-huts.md §5b`,
    /// D1304) — when it cannot, the fisher carries the hut in or stands down, and never casts a catch that would go on the grass.
    /// </summary>
    public bool TheNextCatchWillNotFit(Workplace hut, Villager fisher)
    {
        ArgumentNullException.ThrowIfNull(hut);
        return !hut.IsSite && hut.Store.FreeSpace < NextCatchOf(fisher);
    }

    /// <summary>
    /// What a fisher stood down by a full hut says (F8, D1304): the hut being carried in, or the catch with nowhere to go and the
    /// ground's own reason why (<see cref="WhyItLiesOnTheGround"/> — the one store set to take it full, the others set not to).
    /// </summary>
    public string WhyTheCatchWaits() => SomewhereToPut(Goods.Fish)
        ? "The hut is full — waiting for it to be carried in."
        : $"The hut is full and the catch has nowhere to go — {WhyItLiesOnTheGround(Goods.Fish)}.";

    /// <summary>
    /// Whether somebody is already on their way to clear this hut's buffer — <b>a positional
    /// claim, no new state</b> (D370).
    /// </summary>
    /// <remarks>
    /// A villager walking to a buffer carries its tile as their errand, whether they are the
    /// producer (<c>ClearingABuffer</c>) or a marketer (<c>CollectingForMarket</c>); so "is
    /// somebody clearing it?" is a read of what is already hashed. Without it two marketers would
    /// pick the same nearest hut on the same tick and one would walk for nothing.
    /// </remarks>
    /// <summary>
    /// How many are walking to clear or collect from the buffer at <paramref name="hut"/> — <see cref="SomebodyIsClearing"/>'s count,
    /// for a buffer over its room, which takes one laborer per room's worth (D1189, `food-reaches-the-table.md §3.3`).
    /// </summary>
    public int CarriersAt(GridPos hut)
    {
        int carriers = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            if (villager.Alive
                && villager.State is VillagerState.ClearingABuffer or VillagerState.CollectingForMarket
                && villager.ErrandX == hut.X && villager.ErrandY == hut.Y)
            {
                carriers++;
            }
        }

        return carriers;
    }

    /// <summary>
    /// How many may walk to a buffer at once: one, or for a buffer over its room — only an old save's, from before every food
    /// buffer had room (D1184) — one per room's worth it holds, rounded up (D1189, Joe: <i>"b - more carriers"</i>).
    /// </summary>
    public static int CarriersAllowed(Stockpile buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        int room = buffer.Capacity;
        int held = buffer.Held;
        return room <= 0 || held <= room ? 1 : (int)(((long)held + room - 1) / room);
    }

    public bool SomebodyIsClearing(GridPos hut)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            if (villager.Alive
                && villager.State is VillagerState.ClearingABuffer or VillagerState.CollectingForMarket
                && villager.ErrandX == hut.X && villager.ErrandY == hut.Y)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// What a workplace puts into its own buffer in one go — <b>the measure of "nearly full"</b>.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>Asked of the trade rather than the building's name</b>, so a modder's building
    /// inherits it through the job that works there. The farm's number is unchanged, which is the
    /// thing the guards check: a change that alters the farm is this change leaking.
    /// </remarks>
    private int OneLoadFrom(Workplace workplace) => workplace.Kind switch
    {
        JobKind.Fisher => Config.FishYield,
        JobKind.Hunter => Config.MeatYield,
        _ => Config.CropYieldPerTile,
    };
}
