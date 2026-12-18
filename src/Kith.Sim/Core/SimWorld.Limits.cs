using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// A tile of this workplace's own ground for it to work next, or null if there is none.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>One question, two answers, decided by <see cref="MayFell"/></b>
    /// (`forests-and-gathering.md`): a forester that may fell wants a wooded tile of its ground
    /// while any is standing, and one that may not wants a bare one to put a tree back on.
    /// Written as one method because they are the same walk to the same ground for the same
    /// person — two methods would be two places to teach about a third mode.
    /// </para>
    /// <para>
    /// <b>Nearest by travel cost, from where the worker stands</b> — the same rule every other
    /// errand in this game uses, off the one shared cost field (§2.6), so a forester works
    /// outward from where they are rather than criss-crossing their own wood.
    /// </para>
    /// <para>
    /// <b>Walks the owned tiles, never the valley.</b> `ZoneMap` keeps a per-owner list, so a
    /// hut with forty tiles looks at forty — not at 9,600, which is the mistake
    /// <see cref="NearestHarvest(GridPos)"/> had to be rescued from when the valley became wooded.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Whether this workplace is allowed to take a tree down at this moment.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE ONE DOOR (D146), and it exists because D145 had just finished writing down why
    /// controls need one.</b> Two separate things can stop a forester felling — the player's
    /// per-hut toggle, and a met Logs limit — and they are the same instruction seen from two
    /// distances: <em>stop taking timber out</em>. Answering them in one place is what stops the
    /// tile-picker, the action's duration and its outcome from ever disagreeing about which job
    /// is being done, which is the exact bug D142 spent a session on.
    /// </para>
    /// <para>
    /// <b>Planting is not gated by either of them</b> (Joe): <i>"a capped hut can replant.
    /// Priority should be replant → extra-hands labour. It just shouldn't fell if it has met its
    /// cap."</i> So a hut that may not fell is not idle — it puts its ground back, and only
    /// falls through to spare work once there is nothing bare left to plant.
    /// </para>
    /// </remarks>
    public bool MayFell(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        return workplace.Mode == WorkMode.FellAndPlant && MayTake(Goods.Logs);
    }

    /// <summary>
    /// Whether the village still wants more of a good — <b>the limit's one door</b> (D212).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ D146 cut this door for the forester and for nobody else.</b> <see cref="MayFell"/>
    /// asked the Logs limit by name, so the <em>hut</em> obeyed the player and the
    /// <em>harvest brush</em> did not — and the brush is the only source of stone and iron the
    /// game has. A player could type <em>"keep 100 stone"</em>, watch every seam in the valley
    /// come out of the ground, and get no sentence explaining it.
    /// </para>
    /// <para>
    /// <b>⚠️ It reads <see cref="InStores"/> for every good, and that is not a widening of what
    /// <see cref="MayFell"/> counted.</b> `stock-limits-and-laborers.md §4.1` is emphatic that a
    /// limit must read the same supply the good's demand function reads — D29 froze a village to
    /// extinction on the other reading. <c>InStores(Goods.Logs)</c> and <see cref="LogsInWarehouses"/>
    /// are the same sum over the same stores (<c>store.Logs</c> <em>is</em>
    /// <c>store[Goods.Logs]</c>), so the forester's question is unchanged to the byte. The spec's
    /// own answer for a good with no demand function yet — stone, iron, tools — is <em>"the limit
    /// reads village stores"</em>, which is this.
    /// </para>
    /// <para>
    /// <b>⛔ Nothing switches on a good by name here</b>, which is `goods-catalog.md §2.1`'s rule
    /// and the reason a mod-added good is limited the day it is added.
    /// </para>
    /// </remarks>
    /// <remarks>⭐ 7E (`wild-split.md §5.4`): a good counted as another asks that row — venison the meat row, nuts the forage row.</remarks>
    public bool MayTake(Goods goods)
    {
        Goods row = GoodsCatalog.LimitRowOf(goods);
        return !StockLimits.IsMet(row, HeldAgainstItsLimit(row));
    }

    /// <summary>
    /// ⭐⭐ What a good's stock limit is met against — <b>one number per good, read by the rule, the
    /// panel and the ⚠️ on the bar alike</b> (D409).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The stores, the heaps, and — for anything edible — the huts' buffers.</b> Each half is a
    /// ruling this game already paid for, now read the same way for every good instead of by name:
    /// the heaps are D407's (a split with the stores full went down on the ground and every count
    /// read the stores alone, so a woodcutter split into a heap of 718); the buffers are D161's (a
    /// farm's buffer is food the village has — Joe's lodge held 2,103 meat behind a bar that read
    /// 245).
    /// </para>
    /// <para>
    /// ⭐ <b>The heaps are what make Joe's rule on logs hold</b> (D408): *"if the user paints an area
    /// for tree harvest and the village limit for logs is reached, the laborers should not harvest
    /// the trees."* A cold start's cart takes no logs and its pile is small, so a limit met against
    /// the stores alone was never met — the laborers cleared into heaps, 19,818 on shipped seed 1.
    /// </para>
    /// <para>
    /// ⛔ <b>No food total any more</b> (Joe, 2026-09-26: *"i dont think it makes sense to have a
    /// 'food' overall limit + individual limits for each sub category"*). Forage, wheat, fish and
    /// meat each have their own row and each stops its own trade.
    /// </para>
    /// <para>
    /// ⭐⭐ <b>AND A LOAD ON ITS WAY TO STORAGE, AND EVERY GOOD'S BUFFER</b> (D420, Joe: *"loads in
    /// transit should count and the market's shelf should count toward the limit too"* — the market
    /// already did, through <see cref="InStores"/>). A villager carries no flag saying what a load
    /// is for, so the state is the signal and the rule is an inclusion list:
    /// <c>HaulingToStore</c> ends in storage, <c>HaulingToFarm</c> in the hut's buffer, which counts.
    /// A household's fetch rides home as <c>TravelingHome</c> — the state an interrupted producer
    /// walks home in too — which is why this is not "everything in anyone's arms". The dead keep
    /// their arms and are nobody's haul. The buffers count for every good now because the hide goes
    /// into the lodge (`stock-limits-and-laborers.md §4.5`).
    /// </para>
    /// </remarks>
    public int HeldAgainstItsLimit(Goods goods)
    {
        // ⭐ 7E (`wild-split.md §5.4`, call 3): ONE ROW, MANY GOODS — the meat row holds the herd's meat and the hunter's venison, boar,
        // rabbit and wildfowl; the forage row holds nuts and roots. A row with nothing counted as it is its own good alone, as before.
        // Asked of a counted good, it answers for that good's row — the limit it is met against, as `MayTake` reads it.
        IReadOnlyList<Goods> row = GoodsCatalog.HeldWith(GoodsCatalog.LimitRowOf(goods));
        if (row.Count == 1)
        {
            return HeldOfOneGood(row[0]);
        }

        int all = 0;
        for (int k = 0; k < row.Count; k++)
        {
            all += HeldOfOneGood(row[k]);
        }

        return all;
    }

    /// <summary>One good's share of <see cref="HeldAgainstItsLimit"/>: the stores, the heaps, the buffers and the loads on their way.</summary>
    private int HeldOfOneGood(Goods goods)
    {
        int held = InStores(goods) + OnTheGround(goods);
        for (int i = 0; i < Workplaces.Count; i++)
        {
            held += Workplaces[i].Store[goods];
        }

        for (int i = 0; i < Villagers.Count; i++)
        {
            if (CarriesAgainstTheLimit(Villagers[i]))
            {
                held += Villagers[i].Carried[goods];
            }
        }

        return held;
    }

    /// <summary>
    /// ⭐ Whether what a villager carries counts against the limits: a load on its way to storage or a buffer (D420).
    /// ⭐ And a load going back into its hut (§5a, D1280): `ClearingABuffer` is otherwise the walk out with empty arms.
    /// </summary>
    private static bool CarriesAgainstTheLimit(Villager villager) =>
        villager.Alive && villager.State is VillagerState.HaulingToStore or VillagerState.HaulingToFarm or VillagerState.ClearingABuffer
            or VillagerState.CarryingAle or VillagerState.CarryingToThePot or VillagerState.CarryingHerbs or VillagerState.WalkingToTheSick
            or VillagerState.FetchingARemedyForHome or VillagerState.BringingARemedyHome;

    /// <summary>
    /// ⭐ <see cref="HeldOfOneGood"/> for every good in one sweep — the stores, the heaps, the buffers and the loads walked once
    /// rather than once a good (D1284, the code review's finding 7): <c>NearestHarvest</c> asked it of every limited good, 54 of
    /// them since 7H, on every idle adult's look at the painted ground. Sums of whole numbers, so the order changes nothing.
    /// </summary>
    internal int[] HeldOfEveryGood()
    {
        int count = GoodsCatalog.Count;
        var held = new int[count];
        for (int g = 0; g < count; g++)
        {
            held[g] = OnTheGround((Goods)g);
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding store = StoreBuildings[i];
            for (int g = 0; g < count; g++)
            {
                if (store.Gives((Goods)g))
                {
                    held[g] += store.Store[(Goods)g];
                }
            }
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Stockpile buffer = Workplaces[i].Store;
            for (int g = 0; g < count; g++)
            {
                held[g] += buffer[(Goods)g];
            }
        }

        for (int i = 0; i < Villagers.Count; i++)
        {
            if (CarriesAgainstTheLimit(Villagers[i]))
            {
                Stockpile carried = Villagers[i].Carried;
                for (int g = 0; g < count; g++)
                {
                    held[g] += carried[(Goods)g];
                }
            }
        }

        return held;
    }

    /// <summary><see cref="HeldAgainstItsLimit"/> read from <see cref="HeldOfEveryGood"/>'s sweep (D1284).</summary>
    internal int HeldAgainstItsLimitFrom(Goods goods, int[] heldOfEach)
    {
        IReadOnlyList<Goods> row = GoodsCatalog.HeldWith(GoodsCatalog.LimitRowOf(goods));
        int all = 0;
        for (int k = 0; k < row.Count; k++)
        {
            all += heldOfEach[(int)row[k]];
        }

        return all;
    }

    /// <summary>
    /// ⭐ The number the bar shows for a good (D1161): what the stores hold — or, for a good no store building keeps (herbs and remedies,
    /// kept at a herbalist's hut, <see cref="StoreKind.Hut"/>), every one the village holds, the limit's own count. ⛔ The stores alone
    /// for every good until D1161: Joe's <i>more</i> list read remedy 0 beside a hut that said <i>"has 10 stored"</i>.
    /// </summary>
    public int HeldForTheBar(Goods goods) =>
        GoodsCatalog[goods].StoredBy is [StoreKind.Hut] ? HeldAgainstItsLimit(goods) : InStores(goods);

    /// <summary>Whether the player's limit on this good is set and met — the ⚠️ on the bar (D409).</summary>
    public bool LimitIsMet(Goods goods) => !MayTake(goods);

    /// <summary>
    /// ⭐ The ⚠️'s sentence: who a met limit has stopped, and how to undo it — or null while the
    /// limit is not met (D408, D409).
    /// </summary>
    /// <remarks>
    /// Joe: *"there should be a message or signal somewhere visible for the user in the UI to
    /// indicate that the limit for logs is reached and that is why more aren't being generated."*
    /// The trades are the ones whose job names this good (<c>limited_by</c>) and the harvest paint is
    /// named when the good is taken from painted ground — both read from the rows, never by name.
    /// </remarks>
    public string? WhyTheLimitIsMet(Goods goods)
    {
        if (!LimitIsMet(goods) || StockLimits.For(goods) is not int limit)
        {
            return null;
        }

        var stopped = new List<string>();
        for (int id = 0; id < JobsCatalog.Count; id++)
        {
            // The smith's good is what the smithies are set to forge (§9.3), not the row's alone.
            if (LabourQuota.GoodTheTradeMakes(this, (JobKind)id) == goods)
            {
                stopped.Add(JobsCatalog.PluralOf((JobKind)id));
            }
        }

        string who = stopped.Count > 0
            ? $"the {string.Join(" and the ", stopped)} have stopped"
            : "nothing more is made";
        string paint = GoodsCatalog.YieldPerTileOf(goods) > 0
            ? $", and ground painted for harvest in {GoodsCatalog.SourceNameOf(goods)} is left standing"
            : string.Empty;
        return $"At your limit of {limit.Grouped()} {LimitRowNameOf(goods)} ({HeldAgainstItsLimit(goods).Grouped()} stored, not counting home larders) — "
            + $"{who}{paint}. Raise it under Stock limits." + (goods == Goods.Firewood ? TheWinterOutgrewTheLimit() is string winter ? " " + winter : string.Empty : string.Empty);
    }

    /// <summary>
    /// ⭐ When the player's firewood limit is what keeps the village short of its winter (D600) — said in those words, or
    /// null. The limit is met, so the woodcutters have stopped; and the winter the homes are about to burn, with their
    /// larders topped up, is more than the stores hold (<c>LabourQuota.FirewoodShortfall</c>, the one copy of that sum).
    /// </summary>
    /// <remarks>
    /// Joe's village (D600, willowdale-dove-flint-67, Year 70): a limit of 600 set when it was small, 37 households
    /// needing 1,631 — short by 1,011 for ever, its smithy cold (iron tools burn firewood and wait on that shortfall) and its
    /// people "dangerously cold" each winter, while the limit's own sentence said only that the woodcutters had stopped.
    /// </remarks>
    public string? TheWinterOutgrewTheLimit()
    {
        int short_ = LabourQuota.FirewoodShortfall(this);
        if (short_ <= 0 || !LimitIsMet(Goods.Firewood) || StockLimits.For(Goods.Firewood) is not int limit)
        {
            return null;
        }

        int homes = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            homes += LivingMembersOf(Households[i]) > 0 ? 1 : 0;
        }

        return $"The village has outgrown it: {homes} households need {(HeldAgainstItsLimit(Goods.Firewood) + short_).Grouped()} "
            + $"firewood for the winter and the limit of {limit.Grouped()} stops the woodcutters {short_.Grouped()} short.";
    }

    /// <summary>
    /// The food limits added up — <b>the most food the village will ever keep</b> — or null while
    /// any food has no limit, which is no ceiling at all (D409).
    /// </summary>
    public int? FoodLimitsCeiling()
    {
        int sum = 0;
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (GoodsCatalog.CategoryOf((Goods)id) != GoodCategory.Food)
            {
                continue;
            }

            if (StockLimits.For((Goods)id) is not int limit)
            {
                return null;
            }

            sum += limit;
        }

        return sum;
    }

    /// <summary>
    /// ⭐ What the birth gate asks the village to hold for a village of this size — <b>one door</b>,
    /// read by <see cref="Systems.HouseholdSystem"/> and by the Food heading's ⚠️ (D409).
    /// </summary>
    /// <remarks>
    /// The tension D409 opened: with no food total, the food rows can add up to less than the next
    /// child needs, and births stop there however hard anybody works. Measured: forage at 1,000
    /// held every cold start at about ten people. The heading says so when it happens.
    /// </remarks>
    public int FoodABirthNeeds(int population) =>
        Config.StockpileTarget * population * Config.BirthFoodPercent / 100;

    public PlacementVerdict SetStockLimit(Goods goods, int? limit)
    {
        if (!StockLimits.Set(goods, limit))
        {
            return PlacementVerdict.Fine;
        }

        if (limit is null)
        {
            return PlacementVerdict.Fine;
        }

        int floor = VillageEconomy.SurvivalFloorFor(Config, goods, Population, Households.Count);
        if (limit.Value >= floor)
        {
            return PlacementVerdict.Fine;
        }

        // ⭐ One of the two places that carried these three words; the other was `Stockpile.Name`,
        // with identical arms. D148 and D188's finding in code (D210).
        string name = GoodsCatalog.NameOf(goods);

        return PlacementVerdict.Yes(
            $"The village needs {floor} {name} to see the year out and you have asked it to "
            + $"stop at {limit.Value}. It will do as you say.");
    }
}
