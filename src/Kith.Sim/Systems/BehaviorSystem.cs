using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

/// <summary>
/// Step 7 of the tick order: the villager decides, then acts.
/// </summary>
/// <remarks>
/// <para>
/// Priority order, evaluated top-down every tick. It began as three items — eat, forage,
/// rest — and is now about a dozen: eat, get warm (D45), abandon work the season or a
/// reshuffle has taken away, finish whatever is underway, then the job they hold, then
/// fetch what the household is short of, then rest. <c>ActOne</c> is the list; read it
/// there rather than trusting a copy here.
/// </para>
/// <para>
/// Deliberately a plain top-down if-chain rather than a utility score or behaviour tree,
/// and that constraint has survived every one of those additions. The player has to be
/// able to read <em>why</em> a villager did something (non-negotiable 1); a ranked list
/// of reasons can be explained in one sentence in the UI and a weighted score cannot.
/// </para>
/// </remarks>
public sealed partial class BehaviorSystem : ISimSystem
{
    /// <summary>Scratch for the audit trail's before-and-after. See <see cref="Snapshot"/>.</summary>
    private int[] _carriedBefore = System.Array.Empty<int>();

    public string Name => "behavior";

    public void Execute(SimWorld world)
    {
        // Always in id order — see spec §4b.
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager villager = world.Villagers[i];

            // EVERY CHANGE OF STATE IS RECORDED, from one place.
            //
            // The alternative was a log line inside each of the twenty-odd branches
            // below, which would have been wrong within a week: somebody adds a branch
            // and the audit trail quietly has a hole in exactly the case they were
            // debugging. Taking a before-and-after here catches all of them, including
            // the ones nobody has written yet.
            //
            // Guarded, because building these strings for a sink that discards them
            // would cost real time in the 300-year runs.
            if (!world.Logs(LogLevel.Debug))
            {
                ActOne(world, villager);
                continue;
            }

            VillagerState before = villager.State;
            GridPos wasAt = villager.Tile;

            // ⭐ EVERY GOOD, NOT THE THREE THAT USED TO HAVE A FIELD (D211). A villager can
            // carry stone now, and an audit trail that names three goods would be silent about
            // exactly the load `goods-catalog.md §4.0` found going missing.
            //
            // Into a buffer owned by this system rather than a fresh array per villager per
            // tick: this branch runs for every villager on every tick of a DEBUG run, which is
            // the run somebody is reading a trail out of, and METHODOLOGY §4's rule is that the
            // trail must not cost the thing it is describing.
            int[] had = Snapshot(villager);

            ActOne(world, villager);

            if (villager.State != before)
            {
                world.LogVillager(LogLevel.Debug, villager, "behavior",
                    $"{Describe(before, villager)} -> {Describe(villager.State, villager)} at {villager.Tile}");
            }
            else if (villager.Tile != wasAt)
            {
                world.LogVillager(LogLevel.Trace, villager, "behavior",
                    $"{Describe(villager.State, villager)}, {wasAt} -> {villager.Tile}");
            }

            // Goods changing hands is the other half of an audit: "why is the granary
            // empty" is answered by who carried what, and when.
            LogWhatChangedHands(world, villager, had);
        }
    }

    /// <summary>A state in words rather than an enum name, so the log reads.</summary>
    /// <remarks>
    /// Terse on purpose, and a deliberate second mapping alongside
    /// <see cref="Villager.DescribeState"/>: this writes <em>"idle → gathering"</em> into a
    /// log, that writes <em>"gathering berries"</em> for a person reading a panel. Two
    /// registers for two readers. <b>Internal so a test can walk every value of the enum
    /// through it</b> — the panel's copy of this fell seven states behind before anybody
    /// noticed, and the only reason to keep two is that neither is allowed to rot.
    /// </remarks>
    internal static string Describe(VillagerState state, Villager villager) =>
        villager.BatchWords is BatchWords words && state is VillagerState.TravelingToABatch or VillagerState.WorkingABatch
            ? state == VillagerState.TravelingToABatch ? $"walking to {words.WalkTo}" : words.Working
            : Describe(state);

    /// <summary>A state in words with nobody in it — a batch trade's hut unnamed (see the overload above).</summary>
    internal static string Describe(VillagerState state) => state switch
    {
        VillagerState.Idle => "idle",
        VillagerState.TravelingToFood => "walking to forage",
        VillagerState.Gathering => "gathering",
        VillagerState.Fishing => "fishing",
        VillagerState.TravelingToWater => "walking to the water",
        VillagerState.Hunting => "hunting",
        VillagerState.TravelingToGame => "walking out to the woods",
        VillagerState.TravelingHome => "walking home",
        VillagerState.TravelingToTrees => "walking to the stand",
        VillagerState.Cutting => "felling",
        VillagerState.Resting => "resting",
        VillagerState.Dead => "dead",
        VillagerState.Left => "left",
        VillagerState.TravelingToHut => "walking to the hut",
        VillagerState.MakingFirewood => "splitting logs",
        VillagerState.HaulingToStore => "hauling to a store",
        VillagerState.FetchingFromStore => "fetching from a store",
        VillagerState.SeekingShelter => "going in to get warm",
        VillagerState.CollectingForMarket => "collecting for the market",
        VillagerState.WalkingToTheMarket => "walking to the market for its handcart",
        VillagerState.WalkingToSchool => "walking to the school",
        VillagerState.AtSchool => "at the school",
        VillagerState.Teaching => "teaching at the school",
        VillagerState.FetchingMaterials => "fetching building materials",
        VillagerState.Building => "building",
        VillagerState.ClearingAStore => "clearing out a store",
        VillagerState.Clearing => "clearing painted ground",
        VillagerState.TidyingGround => "fetching a load off the ground",
        VillagerState.ClearingABuffer => "carrying food out of a hut",
        VillagerState.FetchingATool => "fetching a tool from a store",
        VillagerState.FetchingACoat => "fetching a coat from a store",
        VillagerState.TravelingToSmithy => "walking to the smithy",
        VillagerState.Forging => "forging tools",
        VillagerState.TravelingToABatch => "walking to a batch trade's hut",
        VillagerState.WorkingABatch => "working a batch",
        VillagerState.FetchingAHandcart => "fetching a handcart from a store",
        VillagerState.PushingAHandcart => "pushing a handcart home",
        VillagerState.TravelingToQuarry => "walking to the quarry face",
        VillagerState.Quarrying => "cutting stone",
        VillagerState.TravelingToMine => "walking to the mine face",
        VillagerState.Mining => "digging iron",
        VillagerState.TravelingToField => "walking out to the field",
        VillagerState.Sowing => "sowing",
        VillagerState.Reaping => "reaping",
        VillagerState.HaulingToFarm => "carrying the harvest to the farm",
        VillagerState.StockingTheMarket => "stocking the market",
        VillagerState.WalkingToTheWell => "walking to the well",
        VillagerState.DrawingWater => "drawing water",
        VillagerState.WalkingToTheRiver => "walking to the river for water",
        VillagerState.DrawingAtTheRiver => "drawing water at the river",
        VillagerState.WalkingToTheTavern => "walking to the tavern",
        VillagerState.AtTheTavern => "at the tavern",
        VillagerState.FetchingAle => "fetching ale for the tavern",
        VillagerState.CarryingAle => "carrying ale to the tavern",
        VillagerState.KeepingTheTavern => "keeping the tavern",
        VillagerState.FetchingTheDead => "fetching one of the dead",
        VillagerState.CarryingTheDead => "carrying one of the dead to the cemetery",
        VillagerState.Burying => "burying one of the dead",
        VillagerState.KeepingTheCemetery => "keeping the cemetery",
        VillagerState.WalkingToTheGrave => "walking to a grave",
        VillagerState.AtTheGrave => "at a grave",
        VillagerState.SickInBed => "ill in bed",
        VillagerState.WalkingToTheHerbs => "walking out to gather herbs",
        VillagerState.GatheringHerbs => "gathering herbs",
        VillagerState.CarryingHerbs => "carrying herbs to the hut",
        VillagerState.FetchingARemedy => "fetching a remedy",
        VillagerState.WalkingToTheSick => "on the way to someone fevered",
        VillagerState.TendingTheSick => "tending the sick",
        VillagerState.WaitingAtTheHut => "waiting at the hut, ready for the sick",
        VillagerState.FetchingARemedyForHome => "walking to the herbalist's for a remedy",
        VillagerState.BringingARemedyHome => "bringing a remedy home",
        VillagerState.StockingTheBeds => "walking to the herbalist's hut for the infirmary's remedies",
        VillagerState.WalkingToTheLibrary => "walking to the library",
        VillagerState.AtTheLibrary => "at the library",
        VillagerState.WalkingOutToTend => "walking out to tend the field",
        VillagerState.Tending => "tending the field",
        VillagerState.WalkingBackToTheSteading => "walking back to the steading",
        VillagerState.CuttingHay => "cutting hay",
        VillagerState.FetchingHay => "fetching hay from the barn",
        VillagerState.FeedingTheHerd => "feeding the herd",
        VillagerState.Culling => "culling a beast",
        VillagerState.Shearing => "shearing the flock",
        VillagerState.TendingTheHerd => "tending the herd",
        VillagerState.CollectingForThePost => "collecting goods to sell",
        VillagerState.StockingThePost => "carrying goods to the trading post",
        VillagerState.FetchingFromThePost => "bringing goods home from the trading post",
        _ => state.ToString(),
    };

    private static string Change(int delta, string what) =>
        delta == 0 ? string.Empty : $"{(delta > 0 ? "+" : string.Empty)}{delta} {what} ";

    /// <summary>
    /// Everything in somebody's arms, by good id — <b>reused, not allocated</b>.
    /// </summary>
    /// <remarks>
    /// One buffer per <see cref="BehaviorSystem"/>, and a system belongs to one world, which
    /// steps one villager at a time. The suite runs worlds in parallel and this is not shared
    /// between them.
    /// </remarks>
    private int[] Snapshot(Villager villager)
    {
        if (_carriedBefore.Length != villager.Carried.Slots)
        {
            _carriedBefore = new int[villager.Carried.Slots];
        }

        for (int g = 0; g < _carriedBefore.Length; g++)
        {
            _carriedBefore[g] = villager.Carried[(Goods)g];
        }

        return _carriedBefore;
    }

    /// <summary>What moved into or out of somebody's arms this tick, named by the catalogue.</summary>
    private static void LogWhatChangedHands(SimWorld world, Villager villager, int[] had)
    {
        Stockpile carried = villager.Carried;
        bool moved = false;
        for (int g = 0; g < had.Length && !moved; g++)
        {
            moved = carried[(Goods)g] != had[g];
        }

        if (!moved)
        {
            return;
        }

        var change = new System.Text.StringBuilder("carrying ");
        for (int g = 0; g < had.Length; g++)
        {
            change.Append(Change(carried[(Goods)g] - had[g], world.GoodsCatalog.NameOf((Goods)g)));
        }

        change.Append("— now");
        for (int g = 0; g < had.Length; g++)
        {
            if (carried[(Goods)g] > 0)
            {
                change.Append(' ')
                    .Append(carried[(Goods)g])
                    .Append(' ')
                    .Append(world.GoodsCatalog.NameOf((Goods)g));
            }
        }

        world.LogVillager(LogLevel.Debug, villager, "goods", change.ToString());
    }

    private static void ActOne(SimWorld world, Villager villager)
    {
        villager.JustAte = false;

        if (!villager.Alive)
        {
            return;
        }

        // ⭐ A fetch broken off — by the cold, or a household's emergency restock — gives up its claim on the patient at once, so
        // it is asked again when they are free and never blocks another (D961: a restock took a fetcher and the claim stayed).
        ForgetABrokenOffFetch(world, villager);

        if (villager.Rhythm > 0 && villager.CanWork)
        {
            villager.Rhythm--;
            villager.State = VillagerState.Resting;
            return;
        }

        // Eating preempts everything.
        //
        // The obvious ordering — finish the current action, then decide — produces a
        // villager who starves to death mid-gather with a full larder, because a
        // round trip to the berry patch is longer than the gap between meals. That
        // is not a hard survival choice, it is a bug that reads as one, and it would
        // wreck the legibility this phase exists to prove. The stockpile is on hand
        // (spec §11), so pausing for a bite costs one tick and the interrupted
        // action resumes untouched next tick.
        if (TryEat(world, villager))
        {
            return;
        }

        // Then get warm, if the cold has got dangerous (D45).
        //
        // BELOW EATING AND ABOVE EVERYTHING ELSE, and the position is the whole of the
        // rule. Above eating and a villager starves to death in a warm house; below the
        // work branches and it never fires for anybody who has a job, which is everyone
        // it exists to protect.
        //
        // It is a WALK to a fire, not a teleport to safety, and the walk is outdoors —
        // so breaking off early is worth more than breaking off late. That is the
        // decision seek_shelter_percent exists to create, and the reason the threshold
        // is stated as a share of the way to dying rather than as a temperature.
        if (TrySeekWarmth(world, villager))
        {
            return;
        }

        // Then refill a household that has nearly nothing left (D77).
        //
        // ABOVE WORK AND BELOW WARMTH, and the position is the rule. Below the work
        // branches — where the ordinary errand still sits — it never fires for anybody who
        // holds a job, which is everyone it exists to protect: Joe watched a house come
        // through a winter with no firewood at all, its residents walking to the
        // neighbour's fire, while the header read "there is no one spare to send" every
        // tick. An errand that loses exactly when it matters is not an errand.
        //
        // Above warmth would be worse than useless — a villager freezing on the way to
        // collect the fuel they are freezing for.
        if (TryEmergencyRestock(world, villager))
        {
            return;
        }

        // ⭐ Then a remedy for someone fevered at home (Joe's call 16(a), D961): the restock's place and shape — above work, below
        // eating and warmth — and a remedy in arms outside the errand taken on, home or back to a shelf.
        // ⭐ And the founder who knows herbs, from the founders' chest (W6, call 16, D990): the herbalist's visit, before any hut.
        if (TryTendFromTheChest(world, villager))
        {
            return;
        }

        if (TryFetchARemedy(world, villager))
        {
            return;
        }

        // Abandon a foraging trip the moment the season turns.
        //
        // The season is checked in Decide(), but a villager already walking to the
        // patch never returns there, so without this they forage straight through
        // winter — and the life log reports "Foraging stops" and then a gather on
        // the very next line. A log that contradicts itself is worse than no log.
        if (!SeasonRules.IsGatherable(world.Clock.Season)
            && (IsForaging(villager.State) || villager.State is VillagerState.WalkingToTheHerbs or VillagerState.GatheringHerbs))
        {
            GoHome(world, villager);
            return;
        }

        // Abandon an errand for a job you no longer hold.
        //
        // The village shares out its work again once a year (D20), and that can move
        // someone who is already half-way to the old site. Without this they walk on
        // and work it anyway — which is wrong, and, worse, contradicts the sentence
        // the game just told the player about where they work.
        if (IsOnAWorkErrand(villager.State) && !HoldsTheJobFor(world, villager))
        {
            GoHome(world, villager);
            return;
        }

        // ⭐ W4 (`cemetery.md §6.2`): somebody carrying one of the dead who no longer keeps a cemetery sets them down where they
        // stand — the dead lie there and wait again. (A carrier who dies sets them down in `Kill`.)
        if (villager.CarryingTheDead != 0 && WorkplaceOf(world, villager) is not { Kind: JobKind.Groundskeeper, IsSite: false })
        {
            world.SetDownTheDead(villager);
        }

        // Otherwise finish whatever is underway before reconsidering. Without this,
        // a villager could re-decide mid-gather every tick and never finish anything.
        if (villager.ActionTicksRemaining > 0)
        {
            villager.ActionTicksRemaining--;
            if (villager.ActionTicksRemaining == 0)
            {
                CompleteAction(world, villager);
            }

            return;
        }

        switch (villager.State)
        {
            case VillagerState.TravelingToFood:
                // THEIR site, not the one global patch. With several forage sites
                // this is the difference between catchment meaning something and the
                // whole village trooping to the same thicket regardless of where
                // they live.
                //
                // ⛔⛔ AND WHAT THEY DO ON ARRIVAL IS THEIR TRADE'S, NOT ALWAYS A GATHER. This
                // hardcoded `Gathering`, which was true while foraging was the only walk to food
                // — and **silently redirected a fisher into a berry patch** the day fishing
                // shipped: posted, walking, arriving, and gathering nothing because a fishery has
                // no ring. *Two trades share this leg now; the arrival state has to ask which.*
                // ⭐ To the ring tile the trip set off for (D384), remembered in the errand as a
                // forester's is — this leg is entered only from the forager's branch of `Decide`,
                // which set it.
                TravelToThePatch(world, villager, WorkplaceOf(world, villager)!, new GridPos(villager.ErrandX, villager.ErrandY));
                return;

            case VillagerState.WalkingToTheHerbs:
            case VillagerState.CarryingHerbs:
            case VillagerState.FetchingARemedy:
            case VillagerState.WalkingToTheSick:
            case VillagerState.WaitingAtTheHut:
            case VillagerState.StockingTheBeds:
                WalkOnTheHerbalistsErrand(world, villager);
                return;

            case VillagerState.FetchingARemedyForHome:
            case VillagerState.BringingARemedyHome:
                WalkOnTheFetch(world, villager);
                return;

            case VillagerState.TravelingToGame:
                // To the forest tile the hunt set off for (D384), remembered in the errand —
                // this leg is entered only from the hunter's branch of `Decide`, which set it.
                TravelToTheGame(world, villager, WorkplaceOf(world, villager)!, new GridPos(villager.ErrandX, villager.ErrandY));
                return;

            case VillagerState.TravelingToWater:
                Travel(world, villager, WorkplaceOf(world, villager)!.Position, VillagerState.Fishing);
                return;

            case VillagerState.TravelingToTrees:
                // To the tile they set off for when the hut owns ground, otherwise to the
                // stand itself — the same rule as a marketer's leg (D86,
                // `forests-and-gathering.md`). Re-deciding mid-walk would have a forester
                // shuttle between two trees and fell neither.
                Travel(
                    world,
                    villager,
                    WorkplaceOf(world, villager) is { } trees
                        && world.Zones.WorkGroundTiles(trees.Id) > 0
                            ? new GridPos(villager.ErrandX, villager.ErrandY)
                            : WorkplaceOf(world, villager)!.Tile,
                    VillagerState.Cutting);
                return;

            case VillagerState.TravelingToHut:
                Travel(world, villager, WorkplaceOf(world, villager)!.Position, VillagerState.MakingFirewood);
                return;

            case VillagerState.HaulingToStore:
                if (StoreForTheLoad(world, villager) is not StoreBuilding bound)
                {
                    // Nowhere left to carry it — it goes down here, and somebody comes
                    // back for it when there is room (D96).
                    SetDownWhereTheyStand(world, villager);
                    GoHome(world, villager);
                    return;
                }

                Travel(world, villager, bound.Position, VillagerState.HaulingToStore);
                return;

            case VillagerState.FetchingFromStore:
                Travel(world, villager, PlanFetch(world, villager)?.Position ?? RestPointFor(world, villager),
                    VillagerState.FetchingFromStore);
                return;

            case VillagerState.ClearingAStore:
                // ⚠️ RE-ASKED EACH STEP, LIKE THE HOUSEHOLD FETCH ABOVE, because the player can
                // change their mind mid-walk: clearing the request should turn somebody round
                // rather than sending them to a store that is working again. Falling back to their
                // resting place is what `FetchingFromStore` does for the same reason.
                Travel(
                    world,
                    villager,
                    PlanEmptying(world, villager)?.Tile ?? RestPointFor(world, villager).ToTile(),
                    VillagerState.ClearingAStore);
                return;

            case VillagerState.Clearing:
                // To the tree they set off for, not to whatever is nearest from this
                // step — the same rule as a marketer's leg, and for the same reason.
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY),
                    VillagerState.Clearing);
                return;

            case VillagerState.TidyingGround:
                // To the heap they set off for, same rule again (D96).
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY),
                    VillagerState.TidyingGround);
                return;

            case VillagerState.ClearingABuffer:
                // To the hut whose buffer they set off to clear (D362).
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY),
                    VillagerState.ClearingABuffer);
                return;

            case VillagerState.FetchingATool:
                // To the store they set off for (D391) — fixed at departure, same rule.
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY),
                    VillagerState.FetchingATool);
                return;

            case VillagerState.FetchingACoat:
                // The coat's errand (D659), the tool's rule.
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY),
                    VillagerState.FetchingACoat);
                return;

            case VillagerState.FetchingAHandcart:
                // The household's cart (`handcart.md §3`), the coat's rule — the store fixed at departure.
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY),
                    VillagerState.FetchingAHandcart);
                return;

            case VillagerState.PushingAHandcart:
                // The new cart goes to the door it will be parked at — home, never the steading (§3); or the building's,
                // for the works' cart (`handcart.md §13.2`), where the stocking arrival parks it.
                if (villager.CartForTheWorks)
                {
                    if (WorkplaceOf(world, villager) is { IsACartOwner: true } works)
                    {
                        Travel(world, villager, works.Position, StockingStateOf(works));
                        return;
                    }

                    // The seat gone on the walk: the cart counts as back at its building (§13.2), and they go home.
                    LeaveTheWorksCartWhereItCounts(villager);
                    GoHome(world, villager);
                    return;
                }

                Travel(world, villager, world.HomePoint(villager), VillagerState.Idle);
                return;

            case VillagerState.WalkingToTheWell:
                // To the well they set off for (D427), fixed at departure. Pulled down or moved
                // on the way, and they turn for home — the jar is still low, so somebody goes again
                // at the next rest, to whichever well is nearest then (D778).
                if (world.WellCovering(new GridPos(villager.ErrandX, villager.ErrandY)) is not Well toTheWell)
                {
                    GoHome(world, villager);
                    return;
                }

                Travel(world, villager, toTheWell.Position, VillagerState.DrawingWater);
                return;

            case VillagerState.WalkingToTheRiver:
            {
                // To the bank tile they set off for (D779), fixed at departure. Built on since, and they turn for
                // home — the jar is still low, so somebody goes again at the next rest, to whichever is nearest then.
                var bank = new GridPos(villager.ErrandX, villager.ErrandY);
                if (!world.IsBank(bank))
                {
                    GoHome(world, villager);
                    return;
                }

                Travel(world, villager, bank, VillagerState.DrawingAtTheRiver);
                return;
            }

            case VillagerState.WalkingToTheTavern:
            {
                // To the tavern they set off for (W3), fixed at departure. Shut or gone on the way, and a drinker turns for
                // home; a keeper's own day is asked again.
                Workplace? tavern = world.TavernAt(new GridPos(villager.ErrandX, villager.ErrandY));
                bool keeper = tavern is not null && villager.WorkplaceId == tavern.Id;
                if (tavern is null || (!keeper && !world.TavernIsOpen(tavern)))
                {
                    villager.ErrandX = 0;
                    villager.ErrandY = 0;
                    GoHome(world, villager);
                    return;
                }

                Travel(world, villager, tavern.Position, keeper ? VillagerState.KeepingTheTavern : VillagerState.AtTheTavern);
                return;
            }

            case VillagerState.WalkingToTheGrave:
            {
                // To the cemetery they set off for (W4 step 5), fixed at departure. Gone on the way, and they turn for home.
                if (world.WorkplaceCovering(new GridPos(villager.ErrandX, villager.ErrandY)) is not { Kind: JobKind.Groundskeeper, IsSite: false } grave)
                {
                    villager.ErrandX = 0;
                    villager.ErrandY = 0;
                    GoHome(world, villager);
                    return;
                }

                Travel(world, villager, grave.Position, VillagerState.AtTheGrave);
                return;
            }

            case VillagerState.WalkingToTheLibrary:
            {
                // To the library they set off for, fixed at departure. Fallen in or gone on the way, and they turn for home.
                Library? library = world.LibraryAt(new GridPos(villager.ErrandX, villager.ErrandY));
                if (library is null || library.Closed)
                {
                    villager.ErrandX = 0;
                    villager.ErrandY = 0;
                    GoHome(world, villager);
                    return;
                }

                Travel(world, villager, library.Position, VillagerState.AtTheLibrary);
                return;
            }

            case VillagerState.FetchingAle:
            case VillagerState.CarryingAle:
                // The keeper's legs are asked again from where they stand: the store may have emptied, the tavern filled.
                if (WorkplaceOf(world, villager) is { Kind: JobKind.TavernKeeper, IsSite: false } kept)
                {
                    KeepTheTavern(world, villager, kept);
                    return;
                }

                GoHome(world, villager);
                return;

            case VillagerState.WalkingOutToTend:
                // To the tile they set off for (D511), fixed at departure like every field leg.
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY), VillagerState.Tending);
                return;

            case VillagerState.WalkingBackToTheSteading:
                Travel(world, villager, world.RestingPoint(villager), VillagerState.Idle);
                return;

            case VillagerState.TravelingToQuarry:
            case VillagerState.TravelingToMine:
                // To the face they set off for (D434, D449), fixed at departure — re-deciding
                // mid-walk would shuttle between two faces and work neither.
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY),
                    villager.State == VillagerState.TravelingToMine
                        ? VillagerState.Mining
                        : VillagerState.Quarrying);
                return;

            case VillagerState.TravelingToSmithy:
                if (WorkplaceOf(world, villager) is not Workplace forge)
                {
                    GoHome(world, villager);
                    return;
                }

                Travel(world, villager, forge.Position, VillagerState.Forging);
                return;

            case VillagerState.TravelingToABatch:
                // To the batch trade's hut they hold a seat at — the mill, the oven, the tailor's shop, the workshop (D522,
                // D659, D678; one state since W1) — the smith's walk.
                if (WorkplaceOf(world, villager) is not Workplace hut)
                {
                    GoHome(world, villager);
                    return;
                }

                Travel(world, villager, hut.Position, VillagerState.WorkingABatch);
                return;

            case VillagerState.FetchingMaterials:
            case VillagerState.Building:
                // To the spot they set off for, not to whatever looks best from this
                // step — same rule as a marketer's leg, and for the same reason.
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY),
                    villager.State);
                return;

            case VillagerState.WalkingToTheMarket:
                // ⭐ The first leg (`handcart.md §13.2a`): to the market's door for its cart. At the door the day is decided
                // again from here, where `WorkTheMarket` takes the cart (they stand the tick they arrive, a stocker's D373);
                // and the reason can lapse on the way — a colleague took the cart out, the seat went — and then too the
                // day is decided again from where they stand, on foot, as before the leg existed. One rule, no arrival hook:
                // an arrival hook that set them idle scored zero against every guard (§13.8.4) and was not kept.
                if (WorkplaceOf(world, villager) is { Kind: JobKind.Marketer } ownMarket && villager.Tile != ownMarket.Tile
                    && !villager.IsCarrying && !villager.PushingACart && TheWorksCartIsParked(world, ownMarket))
                {
                    Travel(world, villager, ownMarket.Position, VillagerState.WalkingToTheMarket);
                    return;
                }

                Decide(world, villager);
                return;

            case VillagerState.CollectingForMarket:
                // To the pickup they chose when they set off, not to whatever is
                // cheapest from this step. Re-deciding mid-walk let a marketer shuttle
                // between two sources forever and complete nothing, which showed up as
                // stranded goods getting WORSE with a market than without one.
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY),
                    VillagerState.CollectingForMarket);
                return;

            case VillagerState.TravelingToField:
            case VillagerState.Sowing:
            case VillagerState.Reaping:
                // To the tile they set off for, same rule as clearing and the market's leg:
                // the nearest tile is judged from where somebody is standing, so re-deciding
                // mid-walk lets them shuttle between two rows for ever and reach neither.
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY),
                    villager.State == VillagerState.TravelingToField
                        ? (world.MayReapToday()
                            ? VillagerState.Reaping
                            : VillagerState.Sowing)
                        : villager.State);
                return;

            // The merchant's errands (D594): to the store that holds the good, or to the post.
            case VillagerState.CollectingForThePost:
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY), villager.State);
                return;

            case VillagerState.StockingThePost:
            case VillagerState.FetchingFromThePost:
                if (WorkplaceOf(world, villager) is not Workplace tradingPost)
                {
                    HaulOrSetDown(world, villager);
                    return;
                }

                Travel(world, villager, tradingPost.Position, villager.State);
                return;

            // The herdsman's errands (D593): out to a pasture tile, or to the barn.
            case VillagerState.CuttingHay:
            case VillagerState.FeedingTheHerd:
            case VillagerState.TendingTheHerd:
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY), villager.State);
                return;

            // The shearing is out where the sheep grazes (D1059): to the sheep they set off for, as the hay's tile. Asked again, the
            // head would move under them — two hands each counting the other land on one sheep and leave the one before it.
            case VillagerState.Shearing:
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY), villager.State);
                return;

            case VillagerState.FetchingHay:
            case VillagerState.Culling:
                if (WorkplaceOf(world, villager) is not Workplace herdBarn)
                {
                    GoHome(world, villager);
                    return;
                }

                Travel(world, villager, herdBarn.Position, villager.State);
                return;

            case VillagerState.HaulingToFarm:
                if (WorkplaceOf(world, villager) is not Workplace barn)
                {
                    // Their farm was demolished while their arms were full. Not an error —
                    // the load is still real, so it goes to a store or on to the ground.
                    HaulOrSetDown(world, villager);
                    return;
                }

                Travel(world, villager, barn.Position, VillagerState.HaulingToFarm);
                return;

            case VillagerState.StockingTheMarket:
                // ⭐ THE DESTINATION IS FIXED, NOT RE-ASKED (§14.8, D197) — the same reason
                // `HaulingToFarm` is its own state. `HaulingToStore` re-asks *"which store is
                // nearest with room?"* on every tick, so a marketer who picked up at the granary
                // would re-target the granary and put the load straight back.
                //
                // ⚠️ AND A MARKETER WHOSE ARMS ARE EMPTY IS NOT STOCKING ANYTHING — D192's bug
                // on the delivery leg, which this leg would otherwise repeat: a hungry marketer
                // eats the load they are carrying (D10) and then walks the rest of the leg with
                // nothing in their hands.
                // ⭐ Except the market's own cart on its way back (`handcart.md §13.2`): empty arms, a cart behind them.
                if ((!villager.IsCarrying && !villager.CartForTheWorks) || WorkplaceOf(world, villager) is not Workplace stall)
                {
                    Decide(world, villager);
                    return;
                }

                Travel(world, villager, stall.Position, VillagerState.StockingTheMarket);
                return;

            case VillagerState.TravelingHome:
                Travel(world, villager, RestPointFor(world, villager), VillagerState.Idle);
                return;
        }

        Decide(world, villager);
    }

    private static bool IsForaging(VillagerState state) =>
        state is VillagerState.TravelingToFood or VillagerState.Gathering;

    /// <summary>
    /// On a fishing errand — <b>deliberately NOT part of <see cref="IsForaging"/></b>.
    /// </summary>
    /// <remarks>
    /// ⚠️ Keeping the two apart is the whole fix: `IsForaging` is what the winter recall reads,
    /// and a river does not freeze over. A fisher is on a work errand and holds the job for it,
    /// but is not foraging.
    /// </remarks>
    private static bool IsFishing(VillagerState state) =>
        state is VillagerState.TravelingToWater or VillagerState.Fishing;

    /// <summary>
    /// On a hunting errand — <b>also deliberately NOT part of <see cref="IsForaging"/></b>.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The same trap as the fishery, and a stronger reason not to fall into it.</b>
    /// `IsForaging` is what the winter recall reads; D3057 chose hunting over livestock
    /// precisely for *"year-round outdoor work for the 86%-idle winter"*, so a hunter marched
    /// home in December would delete the single best argument for the building.
    /// </remarks>
    private static bool IsHunting(VillagerState state) =>
        state is VillagerState.TravelingToGame or VillagerState.Hunting;

    private static bool IsCutting(VillagerState state) =>
        state is VillagerState.TravelingToTrees or VillagerState.Cutting;

    private static bool IsSplitting(VillagerState state) =>
        state is VillagerState.TravelingToHut or VillagerState.MakingFirewood;

    private static bool IsForging(VillagerState state) =>
        state is VillagerState.TravelingToSmithy or VillagerState.Forging;

    /// <summary>On a batch trade's walk or at its work — every batch trade's, one pair since W1 (D792).</summary>
    private static bool IsAtABatch(VillagerState state) =>
        state is VillagerState.TravelingToABatch or VillagerState.WorkingABatch;

    private static bool IsQuarrying(VillagerState state) =>
        state is VillagerState.TravelingToQuarry or VillagerState.Quarrying;

    private static bool IsMining(VillagerState state) =>
        state is VillagerState.TravelingToMine or VillagerState.Mining;

    private static bool IsTrading(VillagerState state) =>
        state is VillagerState.CollectingForMarket
            or VillagerState.StockingTheMarket
            or VillagerState.WalkingToTheMarket;

    private static bool IsBuilding(VillagerState state) =>
        state is VillagerState.FetchingMaterials or VillagerState.Building;

    private static bool IsFarming(VillagerState state) =>
        state is VillagerState.TravelingToField or VillagerState.Sowing or VillagerState.Reaping
            or VillagerState.HaulingToFarm;

    private static bool IsOnAWorkErrand(VillagerState state) =>
        IsForaging(state) || IsFishing(state) || IsHunting(state) || IsCutting(state)
        || IsSplitting(state) || IsTrading(state) || IsBuilding(state) || IsFarming(state)
        || IsForging(state) || IsQuarrying(state) || IsMining(state) || IsAtABatch(state)
        || IsHerding(state) || IsTradingAtThePost(state);

    /// <summary>The workplace this villager holds a job at, or null.</summary>
    private static Workplace? WorkplaceOf(SimWorld world, Villager villager) =>
        world.FindWorkplace(villager.WorkplaceId);

    /// <summary>
    /// The counter of the market a marketer works at (W14, `market-stand.md §5.2`) — the market or the stall on their
    /// workplace's tile — or null for anyone who is not a marketer.
    /// </summary>
    private static StoreBuilding? OwnCounterOf(SimWorld world, Villager villager) =>
        WorkplaceOf(world, villager) is { Kind: JobKind.Marketer } works && world.StoreAt(works.Tile) is { Kind: StoreKind.Market } counter
            ? counter
            : null;

    /// <summary>The kind of job an errand implies, so state and job can be compared.</summary>
    /// <remarks>
    /// A lookup rather than a two-branch conditional, because there are three kinds
    /// now and there will be more (D19). A conditional that reads "foraging, else
    /// assume timber" is correct only while there are exactly two.
    /// </remarks>
    private static JobKind? ErrandKind(VillagerState state)
    {
        // The herbalist's own legs (W6 piece 2) — never the forager's, whose gathering states these are not.
        if (state is VillagerState.WalkingToTheHerbs or VillagerState.GatheringHerbs or VillagerState.CarryingHerbs
            or VillagerState.FetchingARemedy or VillagerState.WalkingToTheSick or VillagerState.TendingTheSick
            or VillagerState.WaitingAtTheHut or VillagerState.StockingTheBeds)
        {
            return JobKind.Herbalist;
        }

        if (IsForaging(state))
        {
            return JobKind.Forager;
        }

        if (IsFishing(state))
        {
            return JobKind.Fisher;
        }

        // ⛔ D281 IN ONE LINE. Miss this arm and a hunter's errand classifies as somebody
        // else's, `HoldsTheJobFor` goes false, and the recall in `Decide` sends them home on
        // the very next tick — for ever, silently, exactly as it did to Otto the fisherman.
        if (IsHunting(state))
        {
            return JobKind.Hunter;
        }

        if (IsCutting(state))
        {
            return JobKind.Forester;
        }

        if (IsTrading(state))
        {
            return JobKind.Marketer;
        }

        if (IsBuilding(state))
        {
            return JobKind.Builder;
        }

        if (IsFarming(state))
        {
            return JobKind.Farmer;
        }

        if (IsForging(state))
        {
            return JobKind.Smith;
        }

        // ⛔ The batch trades are not here (W1, D792): their state is shared, and whose batch it is is the villager's
        // `BatchTrade` — `HoldsTheJobFor` reads it. D281's lesson was paid four times here (D522, D659, D678) before that.

        // ⛔ D281's lesson, the fifth time: without this arm a herdsman is recalled home every tick.
        if (IsHerding(state))
        {
            return JobKind.Herdsman;
        }

        if (IsTradingAtThePost(state))
        {
            return JobKind.Merchant;
        }

        // ⛔ D281, a fourth time: without this arm a quarrier is recalled home every tick.
        if (IsQuarrying(state))
        {
            return JobKind.Quarrier;
        }

        // ⛔ D281, a fifth time (D449): without this arm a miner is recalled home every tick.
        if (IsMining(state))
        {
            return JobKind.Miner;
        }

        return IsSplitting(state) ? JobKind.Woodcutter : null;
    }

    /// <summary>Whether the job they hold matches the errand they are on.</summary>
    /// <remarks>
    /// ⛔ <b>`HaulingToFarm` is a hunter's errand too (D384, found D386).</b> The carry-back
    /// from the woods reuses the farmer's state — *carrying a load to my own workplace's buffer*
    /// — and `ErrandKind` read it as a farmer's, so this went false on the first tick of every
    /// carry and the recall below sent the hunter home with the meat in their arms. The D384
    /// guard passed on <em>one</em> rise of the lodge in two years — a hunt on the tile beside
    /// it, arriving inside the same call — and D385's store-always rule then walked the meat to
    /// the granary instead, so nothing looked wrong until plots put the hunt tiles further out
    /// and the count read zero. The errand is the holder's when the load is bound for the
    /// building they hold, whichever trade that is.
    /// </remarks>
    private static bool HoldsTheJobFor(SimWorld world, Villager villager)
    {
        JobKind? held = WorkplaceOf(world, villager)?.Kind;
        if (villager.State == VillagerState.HaulingToFarm)
        {
            return held is JobKind.Farmer or JobKind.Hunter;
        }

        // ⛔ A BATCH ERRAND IS THE TRADE IT WAS SET OFF FOR, NOT THE SEAT HELD NOW (W1, D792). The shared state cannot say
        // whose batch it is; the yearly share-out moves a miller to the bakery mid-stint, and reading the seat would walk
        // them on to bake standing at the mill. `BatchTradeTests.ABatchErrandIsRecalledWhenTheSeatIsAnotherTrades`.
        if (IsAtABatch(villager.State))
        {
            return held is JobKind seat && seat == villager.BatchTrade;
        }

        return held == ErrandKind(villager.State);
    }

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
        Goods wantedGood = site.NextMaterialWanted() ?? Goods.Logs;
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
        ConstructionSite? site = world.FindWorkplace(villager.ServingSiteId)?.Construction is { IsFinished: false } set
            ? set
            : world.NextSiteToServe(villager)?.Construction;

        if (site is null)
        {
            villager.State = VillagerState.Idle;
            return;
        }

        // ⭐ WHATEVER THE SITE IS SHORT OF, NOT TIMBER BY NAME (D213). `WorkTheSite` chose the
        // store for this good, so asking the site again here is the same question getting the
        // same answer — and if the queue moved under them mid-errand, picking up for the site
        // they now want is the right outcome anyway (see the remarks above).
        Goods wanted = site.NextMaterialWanted() ?? Goods.Logs;
        int room = Math.Min(site.StillNeeded(wanted), SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity));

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
        for (int extra = world.ToolWorkThisTick(villager); extra > 0; extra--)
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
    /// Take what the household is short of, up to what one person can carry.
    /// </summary>
    /// <remarks>
    /// The load limit is what stops a fetch being a teleport with extra steps: one
    /// trip brings back one armful, so a household far from the granary genuinely
    /// eats worse than one beside it. That is the inequality D32 is built on, and it
    /// only exists if a trip has a size.
    /// </remarks>
    /// <summary>Collecting, exposed so a test can pose the case directly.</summary>
    /// <remarks>
    /// A seam rather than a public API: what a household picks up at a store is worth
    /// asserting on its own, because getting it wrong starves a village quietly and
    /// takes a hundred years of simulation to show up in an acceptance test.
    /// </remarks>
    /// <summary>Whether a fetch is planned at all, exposed so the "worth the trip" bar can
    /// be asserted without waiting for a household to happen to dip.</summary>
    internal static StoreBuilding? PlanFetchForTest(SimWorld world, Villager villager) =>
        PlanFetch(world, villager);

    /// <summary>One step of a walk toward <paramref name="target"/>, exposed so a test can watch the ground a commute treads (D424).</summary>
    internal static void TravelForTest(SimWorld world, Villager villager, GridPos target)
    {
        // Each call is a tick of its own — the test does not step the world between them (D463).
        villager.PacedOnTick = ulong.MaxValue;
        Travel(world, villager, target, VillagerState.Idle);
    }

    internal static void CollectForTest(SimWorld world, Villager villager) =>
        CollectFromStore(world, villager);

    /// <summary>Picking a heap up, exposed so the armful's order can be posed directly (D409).</summary>
    internal static void PickUpFromTheGroundForTest(SimWorld world, Villager villager) =>
        PickUpFromTheGround(world, villager);

    /// <summary>Putting a load down at a store, exposed so a test can pose the case directly.</summary>
    /// <remarks>
    /// The same seam as <see cref="CollectForTest"/>, and for the same reason (D144). An
    /// armful of <em>two</em> goods arriving at a store that will only have one of them is a
    /// case the fixture village does not reliably produce — it depends on who is interrupted
    /// carrying what — so a twenty-year run is not a guard for it. Posed directly, it is three
    /// lines and cannot go vacuous.
    /// </remarks>
    internal static void UnloadAtHomeForTest(SimWorld world, Villager villager) =>
        UnloadAtHome(world, villager);

    internal static void ArriveWithALoadForTest(SimWorld world, Villager villager) =>
        ArriveAt(world, villager, VillagerState.HaulingToStore);

    /// <summary>A builder arriving at their site, posed directly (D154).</summary>
    /// <remarks>
    /// <b>The emergent case could not be reproduced, and that is the reason this seam exists.</b>
    /// The stall needs a builder to arrive carrying less than the site wants, which depends on
    /// what the nearest store happened to hold that tick — in the warm fixture the yard is
    /// always stocked well enough for one trip to finish the job, so a synthetic run passes
    /// however broken the branch is. Joe's audit trail is the evidence that it happens; this is
    /// the invariant that stops it happening again, and unlike a long run it cannot go vacuous.
    /// </remarks>
    internal static void RaiseForTest(SimWorld world, Villager villager) =>
        ArriveAt(world, villager, VillagerState.Building);

    /// <summary>A builder asking the queue for a site, posed directly (D614) — what their note says when none can be reached.</summary>
    internal static bool WorkTheSiteForTest(SimWorld world, Villager villager) => WorkTheSite(world, villager);

    /// <summary>A villager reaching a hearth to thaw, posed directly.</summary>
    /// <remarks>
    /// <b>The same seam as <see cref="RaiseForTest"/>, for the same reason and off the same
    /// evidence.</b> Joe's audit trail shows the jitter plainly — one tick at the fire, out
    /// again the next, for the whole of a winter — and the case needs a villager who is both
    /// cold and holding logs at the moment they arrive, which is a coincidence a long run
    /// produces only on some seeds. Posed directly it is four lines and cannot go vacuous.
    /// </remarks>
    internal static void ArriveAtAFireForTest(SimWorld world, Villager villager) =>
        ArriveAt(world, villager, VillagerState.SeekingShelter);

    /// <summary>Arriving at one's own door, posed directly — the anti-vacuity half.</summary>
    /// <remarks>
    /// Paired with <see cref="ArriveAtAFireForTest"/>: the fire rule is only worth anything if
    /// the <em>home</em> rule still holds, and a fix that stopped re-routing timber for
    /// everybody would revive D30's leak — a log in a larder is a log nobody can spend.
    /// </remarks>
    internal static void ArriveHomeForTest(SimWorld world, Villager villager) =>
        ArriveAt(world, villager, VillagerState.Idle);

    /// <summary>
    /// ⭐ THE TAVERN KEEPER'S DAY (W3, `tavern.md §5.4a`; Joe's calls 3B and 3a): an armful of ale in hand goes into the
    /// tavern; a tavern short of <c>tavern_stock</c> with ale in a store sends them for it; otherwise they keep the tavern.
    /// </summary>
    /// <remarks>
    /// ⛔ A small errand of its own, not the marketer's loop, which is cart-shaped (D693) — a tavern has no cart. An armful
    /// broken off on the way home stays in their arms (ale is not food, `UnloadAtHome`) and is taken back to a store.
    /// </remarks>
    private static void KeepTheTavern(SimWorld world, Villager villager, Workplace tavern)
    {
        if (villager.Carried[Goods.Ale] > 0)
        {
            if (villager.Tile == tavern.Tile)
            {
                PutTheAleIn(world, villager, tavern);
            }
            else
            {
                villager.State = VillagerState.CarryingAle;
                Travel(world, villager, tavern.Position, VillagerState.CarryingAle);
                return;
            }
        }

        if (!villager.IsCarrying && world.TavernWantsAle(tavern) && world.StoreHoldingAle(tavern.Tile) is StoreBuilding store)
        {
            villager.ErrandX = store.Tile.X;
            villager.ErrandY = store.Tile.Y;
            villager.State = VillagerState.FetchingAle;
            Travel(world, villager, store.Position, VillagerState.FetchingAle);
            return;
        }

        if (villager.Tile == tavern.Tile)
        {
            villager.State = VillagerState.KeepingTheTavern;
            villager.ActionTicksRemaining = world.Config.TicksPerDay;
            return;
        }

        villager.ErrandX = tavern.Tile.X;
        villager.ErrandY = tavern.Tile.Y;
        villager.State = VillagerState.WalkingToTheTavern;
        Travel(world, villager, tavern.Position, VillagerState.KeepingTheTavern);
    }

    /// <summary>What a groundskeeper helping out says on their card (D915): why they are not at the graves.</summary>
    private const string NothingToKeep = "Nobody to bury, and the cemetery is kept — helping out until it wants keeping again.";

    /// <summary>
    /// ⭐ THE GROUNDSKEEPER'S DAY (W4, `cemetery.md §6.1–6.2`). Carrying somebody: to the cemetery, and the grave there. Somebody
    /// waiting there is room and a road for: to them. Nobody, and the cemetery wants keeping: a day keeping it. ⭐ Otherwise false,
    /// touching nothing (D915, Joe: <i>"Laborer between"</i>) — the keeper helps out as a laborer does.
    /// </summary>
    private static bool KeepTheCemetery(SimWorld world, Villager villager, Workplace cemetery)
    {
        if (villager.CarryingTheDead != 0)
        {
            villager.WorkNote = string.Empty;
            if (villager.Tile == cemetery.Tile)
            {
                villager.State = VillagerState.Burying;

                // ⭐ Through `BeginWork` since W5 (`skills-for-every-trade.md §2`): a master groundskeeper buries in half the
                // time. The groundskeeper's row carries no tool, so mastery is the only thing this changes.
                villager.ActionTicksRemaining = world.BeginWork(
                    villager, JobKind.Groundskeeper, world.Config.GraveDigTicks + world.Config.GraveFillTicks);
                return true;
            }

            villager.State = VillagerState.CarryingTheDead;
            Travel(world, villager, cemetery.Position, VillagerState.CarryingTheDead);
            return true;
        }

        if (world.NextToBury(cemetery) is Villager dead)
        {
            villager.WorkNote = string.Empty;
            villager.ErrandX = dead.Tile.X;
            villager.ErrandY = dead.Tile.Y;
            villager.State = VillagerState.FetchingTheDead;
            Travel(world, villager, dead.Position, VillagerState.FetchingTheDead);
            return true;
        }

        if (!world.TheCemeteryWantsKeeping(cemetery))
        {
            return false;
        }

        villager.WorkNote = string.Empty;
        if (villager.Tile == cemetery.Tile)
        {
            villager.State = VillagerState.KeepingTheCemetery;
            villager.ActionTicksRemaining = world.Config.TicksPerDay;
            cemetery.TendedDaysThisSeason++; // a day of keeping it: the season's turn reads these (step 6, call 9)
            return true;
        }

        villager.State = VillagerState.KeepingTheCemetery;
        Travel(world, villager, cemetery.Position, VillagerState.KeepingTheCemetery);
        return true;
    }

    /// <summary>
    /// ⭐ THE FAMILY AT THE GRAVE (W4, `cemetery.md §6.3`; Joe's call 4 a): offered where a rest at home would begin, before the
    /// tavern — an adult at their door, empty-handed, with one of their own (the household, or the partner) buried in the last
    /// <c>grave_visit_days</c> whose grave they have not stood at. Once a burial. <b>It changes no number</b>: there to be seen.
    /// </summary>
    private static bool TryVisitTheGrave(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying || villager.State == VillagerState.Left)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (!household.HasHome || villager.Tile != world.HomePlaceOf(villager))
        {
            return false;
        }

        if (world.GraveToVisitFor(villager) is not Workplace cemetery)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        villager.ErrandX = cemetery.Tile.X;
        villager.ErrandY = cemetery.Tile.Y;
        villager.State = VillagerState.WalkingToTheGrave;
        Travel(world, villager, cemetery.Position, VillagerState.AtTheGrave);
        return true;
    }

    private static void ArriveOnTheCemeterysErrand(SimWorld world, Villager villager, VillagerState onArrival)
    {
        if (WorkplaceOf(world, villager) is not { Kind: JobKind.Groundskeeper, IsSite: false } cemetery)
        {
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            world.SetDownTheDead(villager);
            GoHome(world, villager);
            return;
        }

        if (onArrival == VillagerState.FetchingTheDead)
        {
            // Still there, still waiting, and nobody else has them — taken up; otherwise the day is asked again.
            var at = new GridPos(villager.ErrandX, villager.ErrandY);
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            if (world.WaitingAt(at) is Villager dead && villager.CarryingTheDead == 0)
            {
                world.TakeUp(villager, dead);
            }
        }

        // Nothing left to do here (D915): the day asked again from the top, where a keeper with nothing to keep helps out.
        if (!KeepTheCemetery(world, villager, cemetery))
        {
            Decide(world, villager);
        }
    }

    /// <summary>The keeper's armful into the tavern's own store — never the household's larder (the D513 trap).</summary>
    private static void PutTheAleIn(SimWorld world, Villager villager, Workplace tavern)
    {
        int held = villager.Carried[Goods.Ale];
        tavern.Store.Add(Goods.Ale, held);
        villager.Carried.TryTake(Goods.Ale, held);
        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "tavern", $"{villager.Name} carried {held} ale into {tavern.Name}.");
        }
    }

    /// <summary>
    /// ⭐ AN EVENING AT THE TAVERN (W3, `tavern.md §5.4b`) — offered where a rest at home would begin, after the water and the
    /// tend: a working-age adult at their door, empty-handed, whose home is within reach of an open tavern, and who has not
    /// been for <c>tavern_every_days</c>.
    /// </summary>
    /// <remarks>
    /// ⛔ An errand, never a rest: the walk home after it is the ordinary <see cref="GoHome"/> (HANDOFF's D513 trap). Never
    /// instead of work — it is asked only where the day's work has already said "home".
    /// </remarks>
    private static bool TryGoToTheTavern(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying || villager.State == VillagerState.Left)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (!household.HasHome || villager.Tile != world.HomePlaceOf(villager))
        {
            return false;
        }

        if (villager.LastTavernDay > 0 && world.Today - villager.LastTavernDay < world.Config.TavernEveryDays)
        {
            return false;
        }

        // ⛔ Never their own tavern: a keeper's tavern is their work, not their evening out (`tavern.md §5.4a`).
        if (world.TavernWithinReachOf(villager) is not Workplace tavern || !world.TavernIsOpen(tavern)
            || tavern.Id == villager.WorkplaceId)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        villager.ErrandX = tavern.Tile.X;
        villager.ErrandY = tavern.Tile.Y;
        villager.State = VillagerState.WalkingToTheTavern;
        Travel(world, villager, tavern.Position, VillagerState.AtTheTavern);
        return true;
    }

    /// <summary>
    /// ⭐ Paper from the library (`library-borrowing.md §5.1`; Joe's calls 1 and 3, D865): offered where a rest at home begins, after
    /// the tavern, to any adult at home whose household is writing (<see cref="SimWorld.HouseholdIsWriting"/> — letters on, a spare
    /// bed) and has not taken paper for <c>letter_every_days</c>, with an open library within <c>library_reach_tiles</c> and nobody
    /// of the household already on the walk. An errand, never a rest; the walk home is the ordinary <see cref="GoHome"/>.
    /// </summary>
    private static bool TryFetchPaper(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying || villager.CarryingPaper || villager.State == VillagerState.Left)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (!household.HasHome || villager.Tile != world.HomePlaceOf(villager) || !world.HouseholdIsWriting(household))
        {
            return false;
        }

        if (household.LastLetterDay > 0 && world.Today - household.LastLetterDay < world.Config.LetterEveryDays)
        {
            return false;
        }

        for (int i = 0; i < household.MemberIds.Count; i++)
        {
            if (world.FindVillager(household.MemberIds[i]) is { } other && other.Id != villager.Id
                && (other.CarryingPaper || other.State is VillagerState.WalkingToTheLibrary or VillagerState.AtTheLibrary))
            {
                return false;
            }
        }

        if (world.LibraryWithinReachOf(household) is not Library library)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        villager.ErrandX = library.Tile.X;
        villager.ErrandY = library.Tile.Y;
        villager.State = VillagerState.WalkingToTheLibrary;
        Travel(world, villager, library.Position, VillagerState.AtTheLibrary);
        return true;
    }

    /// <summary>At the library (§5.1): paper taken while it stands open, the day counted on the household; then a short sit.</summary>
    private static void ArriveAtTheLibrary(SimWorld world, Villager villager)
    {
        Library? library = world.LibraryAt(new GridPos(villager.ErrandX, villager.ErrandY));
        if (library is null || library.Closed || !world.LettersEnabled)
        {
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            GoHome(world, villager);
            return;
        }

        villager.CarryingPaper = true;
        world.HouseholdOf(villager).LastLetterDay = world.Today;
        villager.State = VillagerState.AtTheLibrary;
        villager.ActionTicksRemaining = world.Config.LibrarySitTicks;
    }

    /// <summary>Arrived on a tavern's errand (W3): a drinker sits down to a cup; the keeper takes an armful or puts it in.</summary>
    private static void ArriveAtTheTavernsErrand(SimWorld world, Villager villager, VillagerState onArrival)
    {
        switch (onArrival)
        {
            case VillagerState.AtTheTavern:
            {
                Workplace? tavern = world.TavernAt(new GridPos(villager.ErrandX, villager.ErrandY));
                if (tavern is null || !world.TavernIsOpen(tavern))
                {
                    villager.ErrandX = 0;
                    villager.ErrandY = 0;
                    GoHome(world, villager);
                    return;
                }

                tavern.Store.TryTake(Goods.Ale, 1);
                tavern.EveningsThisSeason++;
                villager.LastTavernDay = world.Today;
                villager.TavernEveningsThisSeason++;
                villager.State = VillagerState.AtTheTavern;
                villager.ActionTicksRemaining = world.Config.TavernSitTicks;
                return;
            }

            case VillagerState.FetchingAle:
            {
                StoreBuilding? store = world.StoreAt(new GridPos(villager.ErrandX, villager.ErrandY));
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                if (store is not null && WorkplaceOf(world, villager) is { Kind: JobKind.TavernKeeper, IsSite: false } tavern)
                {
                    int room = world.Config.TavernStock - tavern.Store[Goods.Ale];
                    int take = Math.Min(Math.Min(room, world.Config.CarryCapacity), store.Store[Goods.Ale]);
                    if (take > 0 && store.Store.TryTake(Goods.Ale, take))
                    {
                        villager.Carried.Add(Goods.Ale, take);
                    }

                    KeepTheTavern(world, villager, tavern);
                    return;
                }

                GoHome(world, villager);
                return;
            }

            case VillagerState.CarryingAle:
            case VillagerState.KeepingTheTavern:
                if (WorkplaceOf(world, villager) is { Kind: JobKind.TavernKeeper, IsSite: false } kept)
                {
                    villager.ErrandX = 0;
                    villager.ErrandY = 0;
                    KeepTheTavern(world, villager, kept);
                    return;
                }

                GoHome(world, villager);
                return;
        }
    }

    /// <summary>A villager asks for a tool as <c>Decide</c> would, posed directly (D617) — their job, or none for a laborer.</summary>
    internal static bool TryFetchAToolForTest(SimWorld world, Villager villager) =>
        TryFetchATool(world, villager, world.FindWorkplace(villager.WorkplaceId));

    /// <summary>A villager decides what to do next, posed directly (Slice H: where a shopper stands when they set off decides whether the cart goes too).</summary>
    internal static void DecideForTest(SimWorld world, Villager villager) => Decide(world, villager);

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
