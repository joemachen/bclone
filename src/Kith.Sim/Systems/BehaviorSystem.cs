using Kith.Sim.Config;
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

    /// <summary>
    /// The one good a trip is <em>for</em>, when somebody is holding more than one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Lowest good id first, which is food, then logs, then firewood</b> — exactly the order
    /// the three-way conditional this replaces asked in, so nothing about the built-in six moves
    /// for the generalisation (D211). What changes is that a seventh good has an answer at all:
    /// the old chain ended in <c>: Goods.Firewood</c>, so somebody carrying nothing but stone was
    /// walked to a store picked for firewood.
    /// </para>
    /// <para>
    /// <b>Empty arms answer <see cref="Goods.Produce"/></b>, as the old chain's fallback answered
    /// firewood: no caller asks this without a load, and a destination for nothing is spent on
    /// nothing either way.
    /// </para>
    /// </remarks>
    private static Goods TheLoad(Villager villager)
    {
        for (int g = 0; g < villager.Carried.Slots; g++)
        {
            if (villager.Carried[(Goods)g] > 0)
            {
                return (Goods)g;
            }
        }

        return Goods.Produce;
    }

    /// <summary>Where a load in someone's arms is going.</summary>
    /// <remarks>
    /// Decided by what they are carrying rather than remembered on the villager: food
    /// goes to the granary, materials to the warehouse, and there is no third answer to get
    /// out of step (D32).
    /// </remarks>
    private static StoreBuilding? StoreForTheLoad(SimWorld world, Villager villager)
    {
        // A TRADER puts it down at the nearest counter that will take it, which is
        // usually the market — and that is the only way the market ever gets stocked,
        // since nothing else in the village has a reason to walk goods there. Without
        // it the market is a building with an empty shelf: households cannot fetch
        // from it, so it shortens nobody's errand and is decoration.
        //
        // Producers are deliberately NOT given this rule. A forager's harvest goes to
        // the granary by name, because the birth gate reads the granary specifically —
        // let the day's gathering land wherever happens to be closest and the village's
        // population ceiling starts depending on where people were standing.
        //
        // ⛔ AND THE COUNTER ONLY TAKES WHAT THE VILLAGE NEEDS (D358). A forager mid-haul with a
        // day's gathering was re-seated as marketer by the allocator and, now a trader, put the
        // whole 91 into the market — the D199 dumping ground by the side door, and it opened the
        // first time desire paths moved the walk's clock so the two ticks lined up. The market's
        // stock is derived from the homes it serves (`MarketStockWanted`); a load that would take it
        // past that goes where a producer's would, whoever is carrying it.
        if (WorkplaceOf(world, villager)?.Kind == JobKind.Marketer)
        {
            Goods carrying = TheLoad(villager);
            StoreBuilding? nearest = NearestCounterWithRoomFor(
                world, villager.Tile, carrying, villager.Carried[carrying]);
            if (nearest is not null)
            {
                return nearest;
            }
        }

        // A producer takes their load to the nearest building OF THE RIGHT KIND, which
        // with one of each is exactly what it did before.
        //
        // Kind still matters, and that is the half worth keeping: a forager's harvest
        // goes to a GRANARY rather than to whatever store is closest, because the birth
        // gate reads granaries. Letting the day's gathering land in the market would
        // make the village's population ceiling depend on where somebody was standing.
        // ⛔ ANYTHING EDIBLE GOES TO A GRANARY, NOT JUST `Goods.Produce`. This read
        // `load == Goods.Produce`, which was correct while food was one good and became a trap the
        // moment a fisher carried a catch: fish is stored by granary, market and cart and NOT by
        // a warehouse, so a fisherman sent to find a warehouse would have walked home holding it.
        // ⭐ The reason for preferring a granary is unchanged and is the reason this is not a
        // tidiness rule — **the birth gate reads granaries** (D33), so letting a day's food land
        // in the market would make the village's population ceiling depend on where somebody
        // happened to be standing.
        Goods load = TheLoad(villager);
        StoreKind wanted = world.GoodsCatalog.Edible(load) ? StoreKind.Granary : StoreKind.Warehouse;

        // THE PREFERRED KIND FIRST, THEN ANYWHERE THAT WILL TAKE IT (D76).
        //
        // The preference is the part worth keeping and is not a tidiness rule: a forager's
        // harvest belongs in a GRANARY because the birth gate reads granaries, and letting
        // the day's gathering land in the market would make the village's population ceiling
        // depend on where somebody happened to be standing (D33).
        //
        // But a preference that cannot be satisfied must not become a refusal, which is what
        // it was: with no warehouse built, a villager holding logs found nothing and this method
        // fell through to the cart by name — one more place that had to be told about each
        // new store. Asking "what will take this?" needs telling about none of them.
        //
        // ⭐ AND ROOM OUTRANKS KIND ONCE THE PREFERRED KIND IS FULL (D96). The middle arm
        // used to be `FirstOfKind(wanted)`, which returns a store of the right kind
        // WHATEVER ITS STATE — so a forager holding berries with every granary full was
        // sent to a full granary while the market stood half empty. That was merely wasteful
        // while the load then evaporated; with goods able to be set down it is a loop: put
        // the food down at the granary door, pick it up again as a spare hand, walk nowhere,
        // put it down again, forever.
        //
        // ⛔ D96 saw the loop and left `FirstOfKind` as the arm below anyway, for D48's case (the
        // only granary across the water). D370 closed the loop at the other end — the fetch asks
        // storage only — and kept the walk to the nearest storage's door (nearest, not first of
        // kind), because a heap at the door is food a tile from the shelf; measured, below.
        // ⛔⛔ AND NEVER THE MARKET, WHICH IS A DISTRIBUTION BUILDING (D199, Joe: *"I want to
        // separate the actual storage buildings — storage pile, granary, warehouse, warehouse — from
        // the market"*). The two fallbacks here ask *"what will take this?"* rather than naming
        // kinds — deliberately, so a new store needs telling nothing — and the market accepts
        // food and firewood. **So a full granary quietly turned the market into the overflow
        // store**: measured over thirty years it sat 600 above what the village's homes need,
        // with none of it carried there on purpose. That is exactly what
        // `market_stock_per_household`'s own comment forbids — *"a short trip, not a second
        // granary."*
        //
        // ⭐ A MARKETER IS UNAFFECTED, because the branch at the top of this method returns
        // before here: a trader may still stock the market and still empty a dead family's
        // larder into it. **The rule is about who is carrying, not about what is carried** —
        // which is what lets household overflow keep arriving there (§14.3's "in" direction is
        // a marketer's leg too).
        // ⛔⛔ AND IT ASKS `Accepts`, WHICH IT DID NOT FOR MONTHS — THE MOST EXPENSIVE BUG THIS
        // PROJECT HAS HAD (2026-08-27, found in Joe's own audit trail at Year 44).
        //
        // `NearestStore` matches on KIND and fullness and never asks what a store will take.
        // Every other finder asks — `NearestStoreAccepting` does, and so does
        // `SimWorld.NearestGroundStack`. **Two finders that disagree about where a good may go**
        // is a livelock rather than an inefficiency:
        //
        //   1. the armful is sent to the warehouse, unasked whether the warehouse takes it;
        //   2. `ArriveAt` asks per good, and the warehouse REFUSES it;
        //   3. `SetDownWhereTheyStand` leaves a heap at the warehouse's own door;
        //   4. `NearestGroundStack` — which DOES ask — sees the pile has room and calls that
        //      heap worth fetching;
        //   5. somebody fetches it, lands back here, and is sent to the same warehouse. Goto 2.
        //
        // ⚠️ **It cost the whole village, not one walk.** Tidying outranked clearing, so the
        // loop ate every spare hand: painted ground stopped being cleared after **Year 3**, and
        // a granary marked out in Year 23 was still an unbuilt site twenty-one years later, in
        // silence. Measured in his log: ~15,000 fetch trips, 1,439 of them to a single tile in
        // the last 900 ticks, by fourteen different villagers.
        //
        // The kind preference above is untouched and still first — a forager's harvest still
        // belongs in a granary. This only stops the preference outranking possibility.
        StoreBuilding? proper =
            world.NearestStore(
                villager.Tile, wanted, store => store.HasRoomFor(load))
            ?? world.NearestStorageWithRoomFor(villager.Tile, load);

        if (proper is not null)
        {
            return proper;
        }

        // ⭐⭐ NOWHERE HAS ROOM: THE LOAD STILL GOES TO THE NEAREST STORAGE, AND IS SET DOWN AT ITS
        // DOOR (D370 — measured, and the first draft got this wrong). The bounce Joe watched —
        // *"villagers constantly bounce back and forth between their home and the granary"* — was
        // never this walk; it was the FETCH: `NearestGroundStack` asked whether any store had room,
        // the market said yes, a spare hand picked the door-heap up, this method sent it back to
        // the full granary, and round again. That fetch now asks `SomewhereToPut` (storage only),
        // so a heap at a full door stays put until room appears — and then it is a tile from the
        // shelf. The first draft dropped this arm too and set loads down where the carrier stood:
        // six played openings fell **43 → 38 people and starved 22 → 31**, because a day's
        // gathering set down at the far edge of a wood is food nobody walks out for until a
        // laborer happens to, while a heap at the granary's door is in the granary the tick a
        // larder takes from it. Joe: *"they should just drop it on the ground until there is more
        // storage available"* — at the store, where it is seen and where it is next needed.
        // (D48/D80's *"somewhere to walk beats a stack trace"* arm, kept for a better reason.)
        StoreBuilding? nearestStorage =
            world.NearestStoreAccepting(villager.Tile, load, static store => store.IsStorage);
        if (nearestStorage is null && world.TheCart is StoreBuilding cart && cart.Accepts(load))
        {
            nearestStorage = cart;
        }

        if (nearestStorage is not null)
        {
            return nearestStorage;
        }

        // GENUINELY NOWHERE, AND THAT IS NO LONGER AN INVARIANT VIOLATION (D96).
        //
        // This threw — "every village must have somewhere to put things" — and that was
        // true only while every village did. A founding whose cart will not take timber is
        // a village with nowhere to put logs until it clears ground for a pile, which is
        // the whole shape of Joe's opening, so the throw would fire on the intended path.
        //
        // Null instead, and the caller sets the load down where they are standing. A
        // village whose stores are all full is a village with a PROBLEM, not a broken
        // world — D80's own words, one level further down than it applied them. Said out
        // loud rather than swallowed (METHODOLOGY §4); the heap is on the map either way.
        world.Log(LogLevel.Debug, "goods",
            $"{villager.Name} has {load} and nowhere in the village will take it — "
            + $"setting it down at {villager.Tile}. {world.Clock}.");

        return null;
    }

    /// <summary>
    /// Put everything in somebody's arms down where they are standing (D96).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Last resort, and the only three callers are the three that have just been told
    /// there is nowhere.</b> Setting down is never a choice — that is the second of D96's
    /// two restraints, and together with supply-invisibility it says one thing: the ground
    /// is where goods <em>end up</em>, never where they are <em>kept</em>.
    /// </para>
    /// <para>
    /// <b>It is also the conservation rule finally being kept.</b> <c>Stockpile.Add</c>
    /// returns what actually fitted and its own remarks say the return value must not be
    /// ignored; <c>ArriveAt</c> ignored it and zeroed the arms, so a load that arrived at a
    /// full store was silently destroyed. Measured over fifty years, both configs spend
    /// roughly a quarter of their ticks with some store full. <b>A heap you can see and
    /// send somebody to fetch is the honest end of that walk.</b>
    /// </para>
    /// </remarks>
    /// <summary>Set off for wherever this load can go — or set it down, if nowhere can.</summary>
    /// <remarks>
    /// The felling and clearing branches both end here. A forester who has just cut timber
    /// the village has nowhere to put leaves it <b>at the stump</b>, which is what a person
    /// does and is the bootstrap D95 needed: the founding can always start moving material,
    /// whether or not a store exists yet.
    /// </remarks>
    private static void HaulOrSetDown(SimWorld world, Villager villager)
    {
        if (StoreForTheLoad(world, villager) is StoreBuilding destination)
        {
            Travel(world, villager, destination.Position, VillagerState.HaulingToStore);
            return;
        }

        SetDownWhereTheyStand(world, villager);
        GoHome(world, villager);
    }

    private static void SetDownWhereTheyStand(SimWorld world, Villager villager)
    {
        // Every good, by index (D211). This named three, so a villager holding stone put down
        // nothing and walked away still holding it — the conservation rule's last line of
        // defence, silent about half the catalogue.
        for (int g = 0; g < villager.Carried.Slots; g++)
        {
            var goods = (Goods)g;
            int held = villager.Carried.TakeAll(goods);
            if (held > 0)
            {
                world.SetDown(villager.Tile, goods, held);
            }
        }
    }

    /// <summary>The nearest store holding a full batch of logs, or null.</summary>
    /// <remarks>
    /// <para>
    /// Asked from the HUT rather than from the woodcutter, because the walk that
    /// matters is the one between the yard and the work — that adjacency is what makes
    /// splitting a job rather than a teleport (D30).
    /// </para>
    /// <para>
    /// <b>Asked by what holds logs, not by which building does (D76).</b> This line named
    /// <see cref="StoreKind.Warehouse"/> and was the fourth site of one bug: Joe marked a
    /// woodcutter's hut, marked no warehouse, and the hut reported <em>"no logs here to split"</em>
    /// while four hundred logs sat in the cart. His village froze around a working hut it
    /// could not feed.
    /// </para>
    /// </remarks>
    private static StoreBuilding? NearestStoreWithLogs(SimWorld world, GridPos hut, int batch) =>
        world.NearestStoreAccepting(hut, Goods.Logs, store => store.Store.Logs >= batch);

    /// <summary>The nearest store that will take this good and has room, or null.</summary>
    /// <summary>
    /// A trader's counter: the nearest store that takes the load — but a MARKET only if the load
    /// leaves it at or under what the village needs of that good (D199, D358).
    /// </summary>
    private static StoreBuilding? NearestCounterWithRoomFor(
        SimWorld world, GridPos from, Goods goods, int amount)
    {
        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (!store.HasRoomFor(goods))
            {
                continue;
            }

            // A counter only up to ITS limit (D358(a), D372) — the player's or the derived one.
            if (store.Kind == StoreKind.Market
                && HeldOf(store.Store, goods) + amount > world.MarketStockLimit(store, goods))
            {
                continue;
            }

            int cost = world.TravelCost.TicksBetween(from, store.Tile);
            if (cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    /// <summary>
    /// The store worth walking to, or null if no trip would achieve anything.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>"Short of it" and "a store has it" have to be one decision, not two.</b>
    /// Splitting them killed a founding household in the first winter: they were short
    /// of food <em>and</em> firewood, the granary was picked because food comes first,
    /// the granary was empty — so they walked there and back for ten days and froze
    /// with a hundred and sixteen firewood sitting in the warehouse.
    /// </para>
    /// <para>
    /// Food before firewood where both are available, because hunger kills in six days
    /// and an unheated house in twenty-five (D45).
    /// </para>
    /// </remarks>
    /// <summary>
    /// Drop everything and refill a household that is nearly out of food or fuel (D77).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Emergency only</b>, at <see cref="SimConfig.RestockEmergencyPercent"/> of what the
    /// household needs. This errand outranks a job, and an errand that outranks a job has to
    /// be rare or it empties the berry patch (D52).
    /// </para>
    /// <para>
    /// <b>Children may go.</b> Carrying is not work, and a family with both adults at the
    /// tree stand still has legs in it — which is why this is not gated on
    /// <see cref="Villager.CanWork"/> the way the ordinary errand is.
    /// </para>
    /// <para>
    /// <b>One at a time, asked rather than recorded.</b> Without the limit a family of five
    /// all down tools for the same armful. It is a <em>reader</em> over the household's
    /// members rather than a flag, because a flag is one more thing that can be set and not
    /// cleared (D66, D71).
    /// </para>
    /// <para>
    /// <b>Judged on distribution, not distance</b> (D78): this raises how far households
    /// walk and takes the time they spend on an empty larder to zero. The second is what the
    /// errand is for, and what the guard measures.
    /// </para>
    /// </remarks>
    private static bool TryEmergencyRestock(SimWorld world, Villager villager)
    {
        SimConfig config = world.Config;
        int share = config.RestockEmergencyPercent;
        if (share <= 0)
        {
            return false;
        }

        // ⭐ Nor one on the way for a remedy (call 16(a), D961): a fever's errand is finished first — their own warmth still comes
        // before it — and the larder is asked again when they are home.
        if (villager.State is VillagerState.FetchingARemedyForHome or VillagerState.BringingARemedyHome)
        {
            return false;
        }

        Household household = world.HouseKeptBy(villager);

        // Already on the way — keep going rather than reconsidering every tick, or they
        // shuttle between the two nearest stores forever.
        bool alreadyGoing = villager.State == VillagerState.FetchingFromStore;

        Goods? wanted = WhatTheHouseholdIsNearlyOutOf(world, household, share);
        if (wanted is null)
        {
            return false;
        }

        if (!alreadyGoing && SomebodyElseIsFetching(world, household, villager))
        {
            return false;
        }

        // ⛔ NOR ONE WITH ANYTHING IN THEIR ARMS (D623) — D372's bug, the rest of it. D372 stopped the emergency sending
        // back a villager carrying the very thing home; carrying anything else, it still sent them. A marketer at the
        // stall, the household out of firewood, was sent to the nearest store holding firewood — the stall they stood on —
        // and collected forage there, which is what the larder took first: arrived at once, still no firewood, sent again
        // next tick. 274 forage in their arms by the fifth tick, and no step home (`NobodyEverCarriesMoreThanAnArmful`;
        // doors moved who stood where when, and a marketer came to stand on the stall in a firewood emergency). Whatever
        // is in the arms is delivered first — a few ticks — and the emergency is asked again with them empty.
        if (!alreadyGoing && villager.IsCarrying)
        {
            return false;
        }

        // ⛔ A VILLAGER CARRYING THE VERY THING HOME IS NOT AN EMERGENCY (D372). This fired again
        // every tick at a villager one tile from the door with the firewood in her arms: Dorcas
        // loaded forty at the warehouse eight ticks running — 320 firewood carried, 630 in a
        // larder that wanted 43 — because the larder read empty until she got home and this
        // sent her back for more before she could. The deliveries used to hide it: a marketer
        // kept every larder above the line year-round, so no household ever met autumn at zero.
        if (Carrying(world, villager, wanted.Value))
        {
            return false;
        }

        StoreBuilding? source = NearestStoreHolding(world, villager.Tile, wanted.Value);
        if (source is null)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        if (!alreadyGoing)
        {
            TakeTheCartFromTheDoorstep(world, villager);
        }

        villager.State = VillagerState.FetchingFromStore;
        Travel(world, villager, source.Position, VillagerState.FetchingFromStore);
        return true;
    }

    /// <summary>
    /// ⭐ A shopper setting out from home takes the household's handcart with them (`handcart.md §4`, Slice H; Joe, D672
    /// call 1: parked at the home, <i>"the shopper takes it from the doorstep — no detour"</i>). Only from the doorstep:
    /// a trip begun at work or at a store goes without it, because a cart kept anywhere but the start of the trip costs
    /// a walk to get it, and that walk is the one this slice exists to remove. One pusher a household at a time.
    /// </summary>
    /// <remarks>
    /// Asked where a shopping trip begins — <c>Decide</c>'s fetch and the emergency restock — never on a re-plan
    /// mid-walk, so a cart is taken once a trip. Parked again when the pusher reaches the door (<c>ArriveAt</c>).
    /// </remarks>
    private static void TakeTheCartFromTheDoorstep(SimWorld world, Villager villager)
    {
        if (!CanTakeTheCartFromTheDoorstep(world, villager))
        {
            return;
        }

        Household household = world.HouseholdOf(villager);
        villager.PushingACart = true;
        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} sets out with the {household.Name} handcart, {household.HandcartUses} trips left in it — {world.Clock}.");
        }
    }

    /// <summary>
    /// Whether a shopper deciding now would leave with the household's cart (`handcart.md §4`): it has one, they stand on
    /// the home's tile, and nobody else is out with it. Read by the take and by the trip's worth, so the two agree.
    /// </summary>
    private static bool CanTakeTheCartFromTheDoorstep(SimWorld world, Villager villager)
    {
        Household household = world.HouseholdOf(villager);
        return household.HandcartUses > 0
            && !villager.PushingACart
            && household.HomePosition is Point door
            && villager.Tile == door.ToTile()
            && !SomebodyIsPushingTheCart(world, household);
    }

    /// <summary>
    /// Whether any living member of the household has <b>its</b> cart in their hands (`handcart.md §4`) — the works' cart in
    /// a marketer's hands is not the household's (§13.2).
    /// </summary>
    private static bool SomebodyIsPushingTheCart(SimWorld world, Household household)
    {
        for (int i = 0; i < household.MemberIds.Count; i++)
        {
            if (world.FindVillager(household.MemberIds[i]) is { Alive: true, PushingACart: true, CartForTheWorks: false })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The household's cart is in their hands — not the works' (`handcart.md §13.2`).</summary>
    private static bool PushingTheHouseholdsCart(Villager villager) => villager.PushingACart && !villager.CartForTheWorks;

    /// <summary>
    /// The pusher is home: the cart is parked at the door (`handcart.md §4`), and a shopping trip wears it a use (§6).
    /// </summary>
    private static void ParkTheCart(SimWorld world, Villager villager)
    {
        Household household = world.HouseholdOf(villager);
        villager.PushingACart = false;

        // ⭐ ONE USE A ROUND TRIP (`handcart.md §6`, Slice H; Joe, D672 call 5): a shopping trip home wears the cart a trip —
        // `TravelingHome` is the back half of a shopping trip; the walk home with a NEW cart from the store
        // (`PushingAHandcart`) wears nothing. At nought the cart is gone and the household fetches another; no repair,
        // because a cart is a good and the condition system (D552) mends buildings.
        if (villager.State == VillagerState.TravelingHome && household.HandcartUses > 0)
        {
            household.HandcartUses--;
            if (household.HandcartUses == 0 && world.Logs(LogLevel.Debug))
            {
                world.Log(LogLevel.Debug, "behavior",
                    $"The {household.Name} handcart is worn through after its last trip — {villager.Name} leaves it at the door; the household will fetch another — {world.Clock}.");
            }
        }

        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} parks the {household.Name} handcart at the door, {household.HandcartUses} trips left in it — {world.Clock}.");
        }
    }

    /// <summary>Food first, then fuel — the one that kills soonest (D45's ordering).</summary>
    private static Goods? WhatTheHouseholdIsNearlyOutOf(
        SimWorld world, Household household, int share)
    {
        if (world.LivingMembersOf(household) == 0)
        {
            return null;
        }

        int foodFloor = world.TargetFoodFor(household) * share / 100;
        if (world.FoodIn(household.Stockpile) < foodFloor)
        {
            return Goods.Produce;
        }

        // Fuel only matters where it is burned. Hauling it about in spring is time not
        // spent on the food store that gets them to the winter they would burn it in.
        if (SeasonRules.IsGatherable(world.Clock.Season) && world.Clock.Season != Season.Fall)
        {
            return null;
        }

        int fuelFloor =
            world.FirewoodWantedFor(household) * share / 100;

        return household.Stockpile.Firewood < fuelFloor ? Goods.Firewood : null;
    }

    /// <summary>Whether a housemate is already away fetching. Asked, never recorded.</summary>
    /// <summary>Whether the villager has this good in their arms — any food, for produce (D372).</summary>
    private static bool Carrying(SimWorld world, Villager villager, Goods goods) =>
        goods == Goods.Produce ? world.FoodIn(villager.Carried) > 0 : villager.Carried[goods] > 0;

    /// <summary>A living, working-age housemate with no seat — the one to send for an armful (D385).</summary>
    private static bool SomebodySpareCouldFetch(SimWorld world, Household household, Villager villager)
    {
        for (int i = 0; i < household.MemberIds.Count; i++)
        {
            int id = household.MemberIds[i];
            if (id == villager.Id)
            {
                continue;
            }

            Villager? housemate = world.FindVillager(id);
            if (housemate is { Alive: true, CanWork: true, HasJob: false })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// What a household's larder will hold once the loads housemates are walking home with are in
    /// — the larder's own count of <paramref name="held"/>, plus what is in their arms (D422).
    /// </summary>
    /// <remarks>
    /// D372's one-fetcher rule lets go the moment the fetcher turns for home, and until D422 the
    /// next member read the larder without that armful in it and went for the same shortfall; the
    /// second load did not fit and was walked back to storage (shipped 12345: 108 arrivals turned
    /// away holding 1,877 food in fifteen years). ⚠️ Counted, not blocked: a far household whose
    /// shortfall is bigger than the armful on its way still sends a second pair of hands — measured,
    /// blocking them made a family 25 ticks from the granary take six trips where it took four.
    /// </remarks>
    private static int HeldOnceHome(
        SimWorld world, Household household, Villager villager, Func<Stockpile, int> held) =>
        held(household.Stockpile) + InHousematesArms(world, household, villager, held);

    /// <summary>What housemates walking home are carrying, as <paramref name="held"/> counts it (D422).</summary>
    private static int InHousematesArms(
        SimWorld world, Household household, Villager villager, Func<Stockpile, int> held)
    {
        // ⚠️ One pass over the villagers, not `FindVillager` per member: that is a scan of everyone
        // who ever lived, and this is asked up to five times a fetch decision (D422's clock).
        int total = 0;
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager housemate = world.Villagers[i];
            if (housemate is { Alive: true, State: VillagerState.TravelingHome }
                && housemate.HouseholdId == household.Id
                && housemate.Id != villager.Id)
            {
                total += held(housemate.Carried);
            }
        }

        return total;
    }

    private static bool SomebodyElseIsFetching(
        SimWorld world, Household household, Villager villager)
    {
        for (int i = 0; i < household.MemberIds.Count; i++)
        {
            int id = household.MemberIds[i];
            if (id == villager.Id)
            {
                continue;
            }

            Villager? housemate = world.FindVillager(id);
            if (housemate is { Alive: true, State: VillagerState.FetchingFromStore })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether a shortfall is big enough to be worth walking for (Joe, 2026-08-16).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THIS IS THE JITTER JOE WATCHED FOR MONTHS, ANSWERED AT ITS CAUSE.</b> A fetch used
    /// to fire the instant a larder dipped below its floor, so a household two firewood short
    /// sent somebody out for two firewood — and with a store one tile from the door that is a
    /// villager bouncing between two squares. D166 measured it in his own audit trail: runs of
    /// four to six flips every thirty-odd ticks, for ever.
    /// </para>
    /// <para>
    /// <b>The smaller of two bars, and both are needed.</b> An armful says what a trip is worth
    /// carrying; the good's own target says what the household is trying to keep. The armful
    /// alone would set a bar of ten on firewood a household only wants eleven of — nobody would
    /// fetch fuel until they were nearly out, in winter, which is how people freeze.
    /// </para>
    /// <para>
    /// <b>⚠️ Never below one</b>, or a village with a tiny target would stop fetching entirely
    /// — the degenerate case D98 keeps warning about, where a derived number reaches zero and
    /// silently switches a system off.
    /// </para>
    /// </remarks>
    private static bool WorthTheTrip(SimConfig config, int shortfall, int wanted)
    {
        int byArmful = config.CarryCapacity * config.FetchWorthThisSharePercent / 100;
        int byTarget = wanted * config.FetchWorthThisSharePercent / 100;

        int bar = byArmful < byTarget ? byArmful : byTarget;
        return shortfall >= (bar < 1 ? 1 : bar);
    }

    /// <summary>
    /// The nearest store the player has asked to be cleared that still has something in it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ NEAREST, AND ONLY IF THERE IS SOMEWHERE FOR THE LOAD TO GO.</b> A village with one
    /// store and no room anywhere else would otherwise send people to fetch armfuls they could
    /// only put back — *"emptying" a store into itself*, for ever. **The errand simply does not
    /// exist when there is nowhere to take things**, which is the honest answer and leaves the
    /// refusal on the relocate button telling the player the truth.
    /// </para>
    /// <para>
    /// ⚠️ <b>Their arms have to be free.</b> Somebody already carrying a harvest has a nearer
    /// obligation, and taking a second load would silently drop the first.
    /// </para>
    /// </remarks>
    private static StoreBuilding? PlanEmptying(SimWorld world, Villager villager)
    {
        if (villager.Carried.Held > 0)
        {
            return null;
        }

        StoreBuilding? nearest = null;
        int best = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (!store.Emptying || store.Store.Held <= 0)
            {
                continue;
            }

            if (!AnywhereElseWouldTakeSomethingFrom(world, store))
            {
                continue;
            }

            int cost = world.TravelCost.Cost(villager.Tile, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < best)
            {
                best = cost;
                nearest = store;
            }
        }

        return nearest;
    }

    /// <summary>Whether any other store would take at least one good out of this one.</summary>
    private static bool AnywhereElseWouldTakeSomethingFrom(SimWorld world, StoreBuilding emptying)
    {
        for (int g = 0; g < world.GoodsCatalog.Count; g++)
        {
            var goods = (Goods)g;
            if (emptying.Store[goods] <= 0)
            {
                continue;
            }

            for (int i = 0; i < world.StoreBuildings.Count; i++)
            {
                StoreBuilding other = world.StoreBuildings[i];
                if (!ReferenceEquals(other, emptying)
                    && other.HasRoomFor(goods))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static StoreBuilding? PlanFetch(SimWorld world, Villager villager)
    {
        Household household = world.HouseKeptBy(villager);
        SimConfig config = world.Config;

        // ⭐ ONE FETCHER PER HOUSEHOLD AT A TIME (D372) — the emergency's own claim, applied to the
        // ordinary trip. Three adults of a household wanting 43 firewood each set off for an
        // armful the same tick and came home with 120; with the top-up flag that is three trips
        // where one would do. The one already out re-plans as before.
        if (villager.State != VillagerState.FetchingFromStore && SomebodyElseIsFetching(world, household, villager))
        {
            return null;
        }

        // ⭐ THE SPARE HAND GOES FIRST (D385). With every gather pooled in the granary the
        // forager's own household shops like every other, and a household's fetch is planned
        // by whichever member decides first — a farmer in autumn as readily as the daughter
        // with no seat. D32's inequality is *hands to send*: a household with somebody spare
        // sends them, and its farmer stays in the field (the farm guards read 58–70 % reaped
        // with the farmer fetching armfuls in autumn). Nobody spare, and the job-holder goes.
        if (villager.State != VillagerState.FetchingFromStore
            && villager.HasJob
            && SomebodySpareCouldFetch(world, household, villager))
        {
            return null;
        }

        // ⭐ AT HALF A LARDER, THEN BACK TO TARGET (D372, Joe: *"when larder items get to 50% of
        // their total maximum, not as soon as it is below 99%"*). This fired below the sharing
        // floor (80%) — a walk for every dip. Now the trigger is `fetch_below_share_percent`,
        // and once it has fired the household keeps fetching, an armful at a time, until the
        // larder is at target: `ToppingUpFood` is the one bit that remembers the trigger fired,
        // so a family of two wanting 190 makes three trips back to back instead of hovering
        // between a half and a half-plus-an-armful for ever. `WorthTheTrip` (D166) is still the
        // bar on the last, small armful; `TryEmergencyRestock` (20%) is still the floor beneath.
        //
        // ⛔ THE HISTORY THE OLD COMMENT CARRIED STILL HOLDS: a low floor once strangled a village
        // — *"households sit at two-thirds of target, and births are gated on the larder"*. The
        // birth gate reads the village's food now, not the larder's (`HouseholdSystem`), and the
        // topping-up is what keeps a larder near target between trips rather than at the floor.
        int foodWanted = world.TargetFoodFor(household);
        int atHome = HeldOnceHome(world, household, villager, world.FoodIn);
        household.ToppingUpFood = StillShort(config, atHome, foodWanted, household.ToppingUpFood);
        // ⭐ A trip's worth is the cart's when the cart goes (`handcart.md §5`): a market stocked for an armful is not stocked
        // for three, so the scrap rule (D372) asks for the load the shopper will actually carry.
        int armfuls = ArmfulsFor(world, villager);
        if (household.ToppingUpFood)
        {
            StoreBuilding? source = FoodShopFrom(world, villager.Tile, ATripsWorth(config, foodWanted - atHome, armfuls));
            if (source is not null)
            {
                return source;
            }
        }

        // Firewood only matters where it is burned, so there is no point hauling fuel
        // about in spring instead of building the food store that gets them through
        // the winter they would be hauling it for.
        if (SeasonRules.IsGatherable(world.Clock.Season) && world.Clock.Season != Season.Fall)
        {
            return null;
        }

        int firewoodFloor = world.FirewoodWantedFor(household);
        int firewoodAtHome = HeldOnceHome(world, household, villager, larder => larder.Firewood);
        household.ToppingUpFirewood = StillShort(
            config, firewoodAtHome, firewoodFloor, household.ToppingUpFirewood);

        return household.ToppingUpFirewood
            ? NearestShopHolding(
                world, villager.Tile, ATripsWorth(config, firewoodFloor - firewoodAtHome, armfuls),
                (store, atLeast) => store.Gives(Goods.Firewood) && HeldOf(store.Store, Goods.Firewood) >= atLeast)
            : null;
    }

    /// <summary>
    /// What a fetch would carry — the shortfall, up to an armful (D372), or up to <c>cart_armfuls</c> of them with the
    /// household's handcart in hand (`handcart.md §5`, Slice H).
    /// </summary>
    internal static int ATripsWorth(SimConfig config, int shortfall, int armfuls)
    {
        int load = config.CarryCapacity * armfuls;
        return shortfall < load ? shortfall : load;
    }

    /// <summary>
    /// ⭐ How many armfuls this shopper's trip can carry (`handcart.md §5`): <c>cart_armfuls</c> with the household's cart in
    /// their hands — already pushing it, or about to take it from the doorstep — and one otherwise. <c>carry_capacity</c>
    /// itself is untouched (D537: one armful, one meaning); the cart is what multiplies it.
    /// </summary>
    private static int ArmfulsFor(SimWorld world, Villager villager) =>
        PushingTheHouseholdsCart(villager) || CanTakeTheCartFromTheDoorstep(world, villager) ? world.Config.CartArmfuls : 1;

    /// <summary>
    /// Whether a household is (still) short enough of a good to go for it — the trigger at
    /// <c>fetch_below_share_percent</c>, or a top-up already under way that has not reached
    /// target, either way for a load worth carrying (D372).
    /// </summary>
    private static bool StillShort(SimConfig config, int held, int wanted, bool toppingUp) =>
        held < wanted
        && WorthTheTrip(config, wanted - held, wanted)
        && (toppingUp || held * 100 <= wanted * config.FetchBelowSharePercent);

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

    // ---------------------------------------------------------------
    //  The market (D14, spec §14)
    // ---------------------------------------------------------------

    /// <summary>One leg of a marketer's round, chosen cost-first from where they stand.</summary>
    /// <param name="Source">Where the goods are picked up — a storehouse for the counter, a dead family's larder, or a producer's buffer.</param>
    /// <param name="Goods">What is being moved.</param>
    /// <remarks>
    /// ⛔ NO LEG CARRIES ANYTHING TO A HOUSE (D372, Joe: *"deliveries go"*). The <c>HouseholdId</c>
    /// and <c>Delivering</c> this record carried from D14 to D371 went with the delivery leg;
    /// what the load is for is derived where it is picked up (<see cref="LoadForTheRound"/>).
    /// </remarks>
    internal readonly record struct MarketErrand(GridPos Source, Goods Goods);

    /// <summary>
    /// What a marketer does next.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A marketer never walks empty-handed</b>, and that single rule is what the
    /// spec's "if the distances make sense" turned into (§14.2). Every leg is picked
    /// cost-first from wherever they are standing <em>right now</em> — the same
    /// principle the labour allocator uses (D15, D23), off the same travel-cost field.
    /// </para>
    /// <para>
    /// So "pick up food from the granary on the way back" is not a special case in
    /// here. After a delivery near the granary, the granary is simply the cheapest next
    /// stop. There is no detour to evaluate and no threshold to tune, because there is
    /// no round trip — only the next-cheapest useful leg.
    /// </para>
    /// </remarks>
    private static void WorkTheMarket(SimWorld world, Villager villager, Workplace job)
    {
        // ⭐ A HANDCART FOR THE MARKET (`handcart.md §13.2`; Joe, 2026-11-05: "one more owner of the same good") — the
        // household's errand one owner over, asked of the marketer when the market has none and they are free.
        if (TryFetchTheWorksCart(world, villager, job))
        {
            return;
        }

        // ⭐ A pusher deciding at the market's door parks its cart first (`handcart.md §13.2`): a round trip ends here.
        if (villager.CartForTheWorks && villager.PushingACart && villager.Tile == job.Tile)
        {
            ParkTheWorksCart(world, villager, job);
        }

        MarketErrand? next = PlanMarketErrand(world, villager);
        if (next is null)
        {
            // ⭐ THE MARKET'S CART GOES HOME WITH THEM (`handcart.md §13.2b`; Joe, 2026-11-06: "can the marketer take the cart
            // home with him at the end of the day so it's there at the beginning of the day?"): a pusher away from the market
            // with nothing left to carry for it — a haul that ended at the granary — pushes it home for the night rather than
            // back to the market's door (D693's empty leg), and tomorrow's errand leaves the doorstep carted. A pusher does
            // no spare work: a cart is parked at a door, never left on a heap's tile.
            if (villager.CartForTheWorks && villager.PushingACart)
            {
                GoHomeWithTheWorksCart(world, villager, job);
                return;
            }

            villager.WorkNote =
                $"Nothing to move — {job.Name} is stocked, and no larder or buffer wants clearing.";

            // ⭐ AND THEN SPARE WORK, AS A STOOD-DOWN FORAGER OR A WOODCUTTER WITH AN EMPTY YARD
            // TAKES IT (D372). The counter is an errand as long as the households draw from it,
            // so a village with one spare hand now keeps a marketer for good — and that hand
            // used to be the laborer who fetched a heap of logs off the ground. Ten logs lay a
            // year beside a pile with room for them (`AGoodTheShedRefusesStillReachesAStoreThatWillHaveIt`).
            if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager))
            {
                // ⭐ And the day ends with the cart (`handcart.md §13.2b`): at the market's door with nothing to do the marketer
                // takes it home for the night; anywhere else they go home as before and the first leg (§13.2a) fetches it tomorrow.
                TakeTheWorksCart(world, villager, job);
                GoHomeWithTheWorksCart(world, villager, job);
            }

            return;
        }

        // ⭐ THE FIRST LEG (`handcart.md §13.2a`; Joe, 2026-11-06: "have the marketer's day begin with a walk to the market so the
        // cart gets used on nearly every trip"): an errand to run, the market's cart parked at its door, and the marketer not
        // there — at home after a rest, or at the store a haul ended at — walks to the market first and sets out from it with
        // the cart. D693 measured half the counter trips beginning away from the door and going on foot under §4's rule. No
        // cart, or a colleague out with it, and the errand starts here on foot, as before.
        if (villager.Tile != job.Tile && !villager.IsCarrying && !villager.PushingACart && TheWorksCartIsParked(world, job))
        {
            villager.WorkNote = string.Empty;
            villager.ErrandX = job.Tile.X;
            villager.ErrandY = job.Tile.Y;
            villager.State = VillagerState.WalkingToTheMarket;
            Travel(world, villager, job.Position, VillagerState.WalkingToTheMarket);
            return;
        }

        villager.WorkNote = string.Empty;
        villager.ErrandX = next.Value.Source.X;
        villager.ErrandY = next.Value.Source.Y;

        // ⭐ THE MARKET'S CART GOES WITH THEM, FROM THE MARKET'S DOOR (`handcart.md §13.2`; §4's rule one owner over): only an
        // errand that starts at the door takes it — a cart kept anywhere but the start of the trip costs a walk to get it.
        TakeTheWorksCart(world, villager, job);
        villager.State = VillagerState.CollectingForMarket;
        Travel(world, villager, next.Value.Source, VillagerState.CollectingForMarket);
    }

    /// <summary>
    /// Offer the leg that <b>puts something in the market</b> (`storage-and-distribution.md
    /// §14.8`, D197; §14.9, D372).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The market is short of a good, and a bigger store has some.</b> No threshold and no
    /// detour arithmetic — one more useful thing to carry, offered on cost like every other leg
    /// (§14.2).
    /// </para>
    /// <para>
    /// <b>⛔ NEVER SOURCED FROM THE MARKET ITSELF</b>, which would be a marketer carrying a load
    /// out of a building and back into it for ever. The store it takes from is the nearest one
    /// holding the good that is <em>not</em> this market.
    /// </para>
    /// <para>
    /// <b>The target is the counter's own limit</b> (D372) — the player's number for this market
    /// and this good, or the derived <c>MarketStockWanted</c> when they have not said — read
    /// through <see cref="SimWorld.CounterShortOf"/>, the one predicate the labour quota reads too.
    /// The derived default is what stops the market quietly becoming the real store as the
    /// village grows, which is the failure `market_stock_per_household` exists to prevent.
    /// </para>
    /// </remarks>
    private static void OfferMarketRestock(
        SimWorld world, Villager villager, ref MarketErrand? best, ref int bestCost)
    {
        // ⭐⭐ THE EMPTIEST SHELF FIRST (Joe, D601) — the good furthest below its counter limit, as a share of the limit
        // (per mille, integers), and only between goods equally short does the nearer store win. Cost-first alone let
        // the nearest good win every trip while every limit stood far above what was held: Joe's market held 545 of the
        // village's 620 firewood, and no meat, with 2,500 in the granaries.
        int bestShare = int.MaxValue;

        // ⭐⭐ THEIR OWN COUNTER FIRST (W14, `market-stand.md §5.2`, Joe's call 1, D852). While the counter of the market
        // this marketer works at wants stocking, only its shelves are offered; once it is at its limits, every market's
        // are, as D601 had it. ⛔ Without it a stall out among the far houses stood with its keeper seated and its shelf
        // empty — the emptiest shelf of ANY market chose the good, the load went to the counter nearest the granary, and
        // Oakhaven's far families walked past it more often than they had walked with no stall (§4.3). With one market a
        // village the two readings are the same counter, which is why no village without a second market moves.
        // ⚠️ THE PLAN IS THE WHOLE RULE: the load already goes to their own counter — `StockingTheMarket` walks to their
        // workplace and `PutItInTheMarket` puts it on the counter they stand at. A first cut also sent a marketer's OTHER
        // loads (a buffer, a dead larder) to their own counter in `StoreForTheLoad`, and moved a one-market village
        // (`MarketTests.TheMarketKeepsLardersFromRunningDry`): that path takes the nearest STORE of any kind with room.
        StoreBuilding? own = OwnCounterOf(world, villager);
        if (own is not null && !world.CounterWantsStocking(own))
        {
            own = null;
        }

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding market = world.StoreBuildings[i];
            if (market.Kind != StoreKind.Market || market.Store.IsFull || (own is not null && market != own))
            {
                continue;
            }

            Goods[] carried = MarketGoodsIn(world);
            for (int g = 0; g < carried.Length; g++)
            {
                Goods goods = carried[g];

                // ⭐⭐ TO THE COUNTER'S LIMIT, NOT TO WHAT THE BUILDING HOLDS — and room for a whole
                // armful, in the shape D165 had to learn on the farm: room for a fraction of a
                // load is not room, and taking it turns one walk into two. Filling the capacity
                // once had a marketer hauling stock for twenty households to a village of five.
                // ⭐ Asked of the world (D185): the same question `MarketersWanted` counts.
                if (!world.CounterShortOf(market, goods))
                {
                    continue;
                }

                // ⛔ FROM STORAGE, NEVER FROM A COUNTER (D372). A market is not a source for a
                // market — that was a load carried out of one shop and into another for ever.
                StoreBuilding? source = NearestStorageHolding(world, villager.Tile, goods);
                if (source is null)
                {
                    continue;
                }

                int cost = world.TravelCost.TicksBetween(villager.Tile, source.Tile);
                int share = market.Store[goods] * 1000 / Math.Max(1, world.MarketStockLimit(market, goods));
                if (share > bestShare || (share == bestShare && cost >= bestCost))
                {
                    continue;
                }

                bestShare = share;
                bestCost = cost;
                best = new MarketErrand(source.Tile, goods);
            }
        }
    }

    /// <summary>Food and firewood — what a market is allowed to hold (D141's filter aside).</summary>
    /// <summary>
    /// What a market is allowed to hold and move — <b>read from the catalogue, not typed here</b>.
    /// </summary>
    /// <remarks>
    /// ⛔⛔ <b>THIS WAS <c>{ Goods.Produce, Goods.Firewood }</c>, AND FISH COULD NEVER REACH A
    /// MARKET</b> (2026-09-03). Worse, <see cref="LoadForTheMarket"/> looped over this array and
    /// then branched <c>if (goods == Goods.Produce) … else … Goods.Firewood</c> inside the loop — so
    /// a third good would have been **picked up as itself and put down as firewood**. *A
    /// two-element array and a two-armed branch agree with each other right up until there are
    /// three.*
    /// </remarks>
    private static Goods[] MarketGoodsIn(SimWorld world)
    {
        var carried = new List<Goods>();
        for (int id = 0; id < world.GoodsCatalog.Count; id++)
        {
            var goods = (Goods)id;
            if (world.GoodsCatalog.StoredBy(goods, StoreKind.Market))
            {
                carried.Add(goods);
            }
        }

        return carried.ToArray();
    }

    /// <summary>
    /// Take an armful for the market's own store (`storage-and-distribution.md §14.8`, D197).
    /// </summary>
    /// <remarks>
    /// <b>Which good is re-derived here rather than carried through the walk</b>, so a load can
    /// never be picked up for a shortage that was filled while the marketer was walking. Whole
    /// armfuls only — D165's rule, learned on the farm: <em>room for a fraction of a load is not
    /// room</em>, and taking it turns one walk into two.
    /// </remarks>
    private static void LoadForTheMarket(SimWorld world, Villager villager, StoreBuilding source)
    {
        StoreBuilding? market = TheMarketNearest(world, villager.Tile);
        if (market is null || ReferenceEquals(market, source))
        {
            GoHome(world, villager);
            return;
        }

        // ⭐ THE CART IS WHAT A CART BUYS, FOR THE COUNTER TOO (`handcart.md §13.3`): with the market's handcart in hand the
        // load is `cart_armfuls` armfuls — whole armfuls only, as many as the counter's room allows (D165's rule, the cart's
        // size); on foot the one armful it always was. `carry_capacity` is untouched (D537).
        int armful = world.Config.CarryCapacity;
        int load = SchoolGives.Load(world.Config, villager, armful) * (villager.CartForTheWorks ? world.Config.CartArmfuls : 1);

        Goods[] carried = MarketGoodsIn(world);
        for (int g = 0; g < carried.Length; g++)
        {
            Goods goods = carried[g];

            // Room under THIS counter's limit (D372), by the one door (D612): the limit less what it holds, within the room.
            int room = market.RoomFor(goods);

            if (!market.Accepts(goods) || room < armful)
            {
                continue;
            }

            int take = Smallest(load, HeldOf(source.Store, goods), room - (room % armful));
            if (take <= 0 || !source.Store.TryTake(goods, take))
            {
                continue;
            }

            // ⛔ THE GOOD THAT WAS ACTUALLY TAKEN. This was an if/else over food and firewood
            // inside a loop over the market's goods — correct while there were exactly two, and a
            // silent corruption the moment there were three: a load of fish would have been taken
            // from the source and received as FIREWOOD.
            villager.Carried.Receive(goods, take);

            villager.State = VillagerState.StockingTheMarket;
            return;
        }

        // The shortage filled itself while they walked. Nothing taken, nothing owed.
        GoHome(world, villager);
    }

    /// <summary>
    /// Put the armful into the market's own store — the end of the restock leg (§14.8, D197).
    /// </summary>
    /// <remarks>
    /// <b>Whatever will not fit goes on by the ordinary path</b> (<see cref="HaulOrSetDown"/>),
    /// which ends in a heap on the ground rather than in goods leaving the world (D96). That
    /// should not happen — the leg is only offered when the market has room for a whole armful —
    /// but *"should not happen"* is exactly what D96 and D144 both destroyed goods on.
    /// </remarks>
    private static void PutItInTheMarket(SimWorld world, Villager villager)
    {
        StoreBuilding? market = TheMarketNearest(world, villager.Tile);

        if (market is not null)
        {
            // ⛔ EVERY GOOD THE MARKET STORES, NOT TWO BY NAME (D348). This deposited produce
            // and firewood and nothing else, while `LoadForTheMarket` loads whatever the market's
            // row says it holds — so an armful of wheat bound for market would have been
            // carried in, not put down, and walked back out again.
            for (int g = 0; g < world.GoodsCatalog.Count; g++)
            {
                var goods = (Goods)g;
                if (villager.Carried[goods] > 0 && world.GoodsCatalog.StoredBy(goods, StoreKind.Market))
                {
                    villager.Carried.TryTake(goods, market.Put(goods, villager.Carried[goods]));
                }
            }
        }

        // ⭐ AND THE MARKET'S CART IS PARKED AT ITS DOOR (`handcart.md §13.2`) — the counter is where its round trip ends.
        if (villager.CartForTheWorks && WorkplaceOf(world, villager) is Workplace works)
        {
            ParkTheWorksCart(world, villager, works);
        }

        // ⭐ AND THE MARKETER STANDS AT THE COUNTER FOR THE TICK THEY STOCK IT (D373) — this
        // went straight to `Decide`, and the next errand's first step, in the arrival's tick.
        villager.State = villager.IsCarrying ? VillagerState.HaulingToStore : VillagerState.Idle;
    }

    /// <summary>Households with somebody still living in them.</summary>
    /// <remarks>
    /// <b>Live count, not the roster</b> — a market should not keep stock for families that no
    /// longer exist, which is the same rule <c>WorkGroundAllowanceFor</c> applies to a farm's
    /// hands (D86).
    /// </remarks>
    /// <summary>The nearest market store, or null where the village has none.</summary>
    private static StoreBuilding? TheMarketNearest(SimWorld world, GridPos from)
    {
        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (store.Kind != StoreKind.Market)
            {
                continue;
            }

            int cost = world.TravelCost.Cost(from, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    /// <summary>The nearest storehouse holding this good — never a counter (D372).</summary>
    private static StoreBuilding? NearestStorageHolding(SimWorld world, GridPos from, Goods goods)
    {
        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (!store.IsStorage || HeldOf(store.Store, goods) <= 0)
            {
                continue;
            }

            int cost = world.TravelCost.Cost(from, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    /// <summary>
    /// The cheapest useful leg from where this marketer is standing, or null.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE COUNTER FIRST (D372, Joe: <em>"the marketer replenishes their market from the
    /// granary"</em>).</b> The restock leg was offered LAST from D197 to D371 — *"once houses are
    /// full"* — behind the deliveries to homes that no longer exist. The market is the shop the
    /// households walk to now, so stocking it is the marketer's first job, not their slack-time
    /// one; then a dead family's larder (§14.3 *in*, D34's promise that no larder is stranded);
    /// then, with nothing more pressing, a producer's buffer to storage (D370).
    /// </para>
    /// <para>
    /// <b>⛔ NO LEG TO A HOUSE.</b> The *out* leg — a store to a household below target,
    /// `DeliveringToHome`, `HandOverAtHome`, and D161's *"a farm counts, but only if it happens
    /// to be nearer"* comparison that fed it — is deleted, not switched off. §14.4's *"switch the
    /// market off and the village survives"* is unchanged and stays the acceptance test: a market
    /// is convenience, never lives.
    /// </para>
    /// <para>
    /// Each stage is sequential, not offered on cost against the others, because they are in
    /// order of what the shop is for. Within a stage the cheapest source from here wins, in id
    /// order on a tie (D15).
    /// </para>
    /// </remarks>
    /// <remarks>Internal for one guard (D601): what a marketer would carry next, asked from where they stand.</remarks>
    internal static MarketErrand? PlanMarketErrand(SimWorld world, Villager villager)
    {
        MarketErrand? best = null;
        int bestCost = int.MaxValue;

        // ⭐⭐ A SWOLLEN FOOD HUT FIRST WHILE THE SHELVES ARE THIN (`food-in-the-huts.md §3`, Joe's "7", D964). Joe's Ravenscar
        // starved the Fullers beside 1,914 meat in the lodge, the shelves at 318: the counter was stocked first and the lodge
        // reached only "when nothing more pressing" (D370) — which, with the families short, it is. D370's carriers are
        // unchanged (the producer, then the marketer); only the marketer's order, and only while the shelves are thin.
        if (world.TheShelvesAreThin(world.Config.MarketHutsFirstPerHead))
        {
            for (int i = 0; i < world.Workplaces.Count; i++)
            {
                Workplace hut = world.Workplaces[i];
                if (SimWorld.IsAFoodHut(hut) && world.BufferIsSwollen(hut) && world.BufferWorthClearing(hut)
                    && !world.SomebodyIsClearing(hut.Tile)
                    && world.GoodWorthClearing(hut) is Goods food && world.GoodsCatalog.Edible(food))
                {
                    Offer(hut.Tile, food);
                }
            }

            if (best is not null)
            {
                return best;
            }
        }

        OfferMarketRestock(world, villager, ref best, ref bestCost);

        // IN: goods in a house with nobody left in it — the stranded larder D34 left behind,
        // which nothing else in the sim can reach.
        //
        // ONLY empty houses. Collecting "surplus" from a living household was the obvious
        // generalisation and it wrecked the village: a home sits above target every time its
        // forager walks in the door, so marketers stripped families the moment they got ahead,
        // carried it off, and the households fetched it straight back. Pure churn — and worse,
        // the granary stopped filling, so the birth gate never opened and the settlement died
        // out at five people. A trader moves what nobody is using, not what somebody has just
        // earned. Only a house can strand goods: a homeless family has no shelf for anything to
        // sit on.
        if (best is null)
        {
            for (int i = 0; i < world.Households.Count; i++)
            {
                Household household = world.Households[i];
                if (world.LivingMembersOf(household) > 0 || household.HomeTile is not GridPos larder)
                {
                    continue;
                }

                if (world.FoodIn(household.Stockpile) > 0)
                {
                    Offer(larder, Goods.Produce);
                }
                else if (household.Stockpile.Firewood > 0)
                {
                    Offer(larder, Goods.Firewood);
                }
            }
        }

        // ⭐ THE BUFFERS LAST — when nothing is more pressing (D370, Joe: *"the marketer (when
        // they have nothing more pressing)"*), and never one somebody is already walking to
        // (the producer clears their own first).
        //
        // ⭐ THE CONDITION IS DERIVED, NOT TUNED (D16, D171): a buffer is worth clearing exactly
        // when it can no longer take a whole armful — which is precisely when `HaulTheHarvest`
        // stops choosing it. Asked of the world (D185) so that `MarketersWanted` counts the same
        // errand: it used to be two lines here and nowhere else, and the village never staffed
        // anybody to run this leg.
        if (best is null)
        {
            for (int i = 0; i < world.Workplaces.Count; i++)
            {
                Workplace workplace = world.Workplaces[i];
                if (!world.BufferWorthClearing(workplace) || world.SomebodyIsClearing(workplace.Tile))
                {
                    continue;
                }

                // ⛔ WHAT THE BUFFER ACTUALLY HOLDS, NOT `Goods.Produce` (2026-09-03): a marketer
                // once walked to a hut brimming with fish and collected nothing, because the errand
                // had asked for something that was not there. The same question the errand's
                // predicate asked — food first, then a hide (D420).
                if (world.GoodWorthClearing(workplace) is Goods holding)
                {
                    Offer(workplace.Tile, holding);
                }
            }
        }

        return best;

        void Offer(GridPos source, Goods goods)
        {
            int cost = world.TravelCost.TicksBetween(villager.Tile, source);
            if (cost < bestCost)
            {
                bestCost = cost;
                best = new MarketErrand(source, goods);
            }
        }
    }

    /// <summary>The nearest store that has some of this good, or null.</summary>
    private static StoreBuilding? NearestStoreHolding(SimWorld world, GridPos from, Goods goods)
    {
        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (!store.Gives(goods) || HeldOf(store.Store, goods) <= 0)
            {
                continue;
            }

            int cost = world.TravelCost.TicksBetween(from, store.Tile);
            if (cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    /// <summary>
    /// How much of a good a store holds — <b>the indexer, which was always the right answer</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THIS WAS A HAND-WRITTEN SWITCH AND ITS DEFAULT ARM WAS WRONG</b> (D210):
    /// <c>Goods.Produce =&gt; store.Food, Goods.Logs =&gt; store.Logs, _ =&gt; store.Firewood</c> —
    /// so *"how much stone?"*, *"how much iron?"* and *"how much in tools?"* all answered with
    /// <b>the firewood count</b>.
    /// </para>
    /// <para>
    /// <b>It was latent rather than live, and that was traced rather than assumed.</b> All six
    /// callers reach it only with food, logs or firewood today — the three it got right. It would
    /// have gone live the moment a builder asked for stone, which is exactly what multi-material
    /// building costs bring (`content-inventory.md` finding 2). *A bug that is unreachable today
    /// and becomes reachable with the next feature is still a bug; it is just one nobody has met.*
    /// </para>
    /// <para>
    /// <b>⭐ And <see cref="Stockpile"/> has had <c>this[Goods]</c> the whole time</b>, handling
    /// every good correctly — the helper you need may already exist. Kept as a named method rather
    /// than inlined at six call sites so the reasoning above has somewhere to live.
    /// </para>
    /// </remarks>
    private static int HeldOf(Stockpile store, Goods goods) => store[goods];

    private static void GoHome(SimWorld world, Villager villager)
    {
        // ⛔ ALREADY HOME WITH NOTHING TO DO IS A REST SPELL, NOT A FLICKER (D385). A trade
        // branch that finds no work says `GoHome`, and a villager already at their door arrived
        // in the same tick as a spell-less `Resting`, re-asked on the next, found nothing again,
        // and so on every tick — the flicker `SomebodyWhoHoldsAJobRestsInSpellsToo` exists to
        // catch, hidden while foragers fed their own larders and rarely ran out of work. Every
        // load to a store (D385) left the fixture's foragers idle under a met limit and the
        // guard read 0 % in a spell. The spell is `Decide`'s own (`rest_ticks`).
        if (villager.Tile == RestPointFor(world, villager).ToTile())
        {
            // ⭐ Home and ill (W6): to bed for the illness's days, before any errand from the door.
            if (villager.SickDays > 0)
            {
                // A fever runs its days from its first, not from the bed (W6 piece 2, D955): the walk home is part of it.
                if (villager.FeverDay > 0)
                {
                    villager.SickDays = Math.Max(1, world.Config.FeverDays - villager.FeverDay + 1);
                }

                villager.State = VillagerState.SickInBed;
                villager.ActionTicksRemaining = villager.SickDays * world.Config.TicksPerDay;
                return;
            }

            // ⭐ A rest at home is where the water trip is offered (D427) — see `TryDrawWater`.
            if (TryDrawWater(world, villager))
            {
                return;
            }

            // ⭐ And a rest at the steading in summer is where a tend is offered (D511).
            if (TryTend(world, villager))
            {
                return;
            }

            // ⭐ And a herdsman's rest at home, spring to autumn, is where his herd's tending is (D1060, the farm's shape).
            if (TryTendTheHerdAfterARest(world, villager))
            {
                return;
            }

            // ⭐ The family at the grave (W4, `cemetery.md §6.3`) — asked before the tavern, once a burial.
            if (TryVisitTheGrave(world, villager))
            {
                return;
            }

            // ⭐ And an evening at the tavern (W3, `tavern.md §5.4b`) — after the water, a need before a comfort.
            if (TryGoToTheTavern(world, villager))
            {
                return;
            }

            // ⭐ And paper from the library for a letter to kin (`library-borrowing.md §5.1`) — the family's errand, last.
            if (TryFetchPaper(world, villager))
            {
                return;
            }

            villager.State = VillagerState.Resting;
            villager.ActionTicksRemaining = world.Config.RestTicks;
            return;
        }

        villager.ActionTicksRemaining = 0;
        villager.State = VillagerState.TravelingHome;
        Travel(world, villager, RestPointFor(world, villager), VillagerState.Idle);
    }

    /// <summary>
    /// Where somebody walking off to rest is going: home with a load, otherwise wherever they rest
    /// just now (D511).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>A load goes home, never to the steading.</b> Arriving to rest unloads into the household's
    /// larder (<c>ArriveAt</c>), and a farmhand who fetched the family's supper and walked it to the
    /// farm would put it in a cupboard on the other side of the valley — the teleport D30 and the
    /// neighbour's-fire fix (D45) both closed once. For everybody but a farmhand in the working year
    /// the two answers are the same place.
    /// </remarks>
    private static Point RestPointFor(SimWorld world, Villager villager) =>
        // A load goes home, and so does the household's cart (`handcart.md §4`): it is parked at the door, never the steading.
        villager.IsCarrying || villager.PushingACart ? world.HomePoint(villager) : world.RestingPoint(villager);

    /// <summary>
    /// Send a summer farmhand out to tend a sown tile of their own field, if a rest spell has just
    /// ended at the steading (D511, `specs/work-from-the-steading.md §5`). False, touching nothing,
    /// otherwise.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>Asked only where a rest would begin, beside the water trip</b> — so every trade, chore and
    /// fetch has already said no, and tending never takes a hand from work done today. That is what
    /// makes it the look only (guarded by <c>TendingNeverTakesAChoreFromAFarmhand</c>).
    /// </para>
    /// <para>
    /// <b>Only as a rest spell ends</b> (<c>State == Resting</c>), and the walk back from a tend
    /// begins a full spell (<c>ArriveAt</c>) — so the summer reads <em>tend, walk back, rest,
    /// tend</em> and nobody tends without a break, with no counter kept to say so.
    /// </para>
    /// </remarks>
    private static bool TryTend(SimWorld world, Villager villager)
    {
        if (world.Config.TendTicks <= 0
            || villager.State != VillagerState.Resting
            || world.Clock.Season != Season.Summer
            || villager.IsCarrying
            || !world.RestsAtTheSteading(villager)
            || WorkplaceOf(world, villager) is not Workplace farm
            || world.ATendingTileFor(farm, villager) is not GridPos field)
        {
            return false;
        }

        // Tending IS their summer work, so the amber "nothing to sow or reap" note is not the
        // sentence for it (§1.1); the next rest's `Decide` writes it again.
        villager.WorkNote = string.Empty;
        villager.ErrandX = field.X;
        villager.ErrandY = field.Y;
        villager.ActionTicksRemaining = 0;
        villager.State = VillagerState.WalkingOutToTend;
        Travel(world, villager, field, VillagerState.Tending);
        return true;
    }

    /// <summary>Off the field and back to the steading, in a state that is not work (D511).</summary>
    /// <remarks>
    /// ⛔ <b>Not <c>GoHome</c></b>, whose walk is <c>TravelingHome</c> — and that one counts as work on
    /// the skill clock (<c>SkillSystem.OutOnTheWork</c>), so a whole summer of tends would have grown
    /// a farmer's skill, and skill bites yield. Somebody who is no longer a farmhand by the time
    /// they finish goes home the ordinary way.
    /// </remarks>
    private static void WalkBackFromTheField(SimWorld world, Villager villager)
    {
        villager.ErrandX = 0;
        villager.ErrandY = 0;
        villager.ActionTicksRemaining = 0;

        if (!world.RestsAtTheSteading(villager))
        {
            GoHome(world, villager);
            return;
        }

        villager.State = VillagerState.WalkingBackToTheSteading;
        Travel(world, villager, world.RestingPoint(villager), VillagerState.Idle);
    }

    // Cutting is deliberately NOT included here. Berries stop in winter; trees do
    // not, so a woodcutter keeps working when a forager cannot.

    /// <summary>
    /// Break off and head for a fire once the cold has got dangerous (D45).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Returns true if this villager spent the tick getting warm, which includes standing
    /// at the fire while they thaw — a villager who turned round the moment they crossed
    /// back under the line would shuttle in and out of the doorway forever.
    /// </para>
    /// <para>
    /// <b>The nearest fire, not their own house.</b> §4.3 of the spec: a neighbour with a
    /// fire lit does not turn a freezing man away, and sending them past a warm door to
    /// die at a cold one of their own would be a cruelty the player cannot act on. If the
    /// village has no fire anywhere then there is nothing to walk to, and they carry on —
    /// standing still in the open would be strictly worse.
    /// </para>
    /// </remarks>
    private static bool TrySeekWarmth(SimWorld world, Villager villager)
    {
        SimConfig config = world.Config;

        int threshold = config.ExposureThreshold;
        if (threshold <= 0 || config.SeekShelterPercent <= 0)
        {
            return false;
        }

        // Once they are here they stay until they are properly warm, not merely until
        // they are back under the line they came in over.
        bool alreadyComingIn = villager.State == VillagerState.SeekingShelter;
        if (villager.Cold == 0)
        {
            return false;
        }

        // ⭐ B(i), SHE READS THE YEAR (Joe, D753; `school-and-education.md §11.4`): a graduate weighs the walk — she goes in
        // when her cold and the chill of the walk to the nearest fire would reach `school_heed_percent`, so she leaves the
        // far wood early and works on beside the village. Everybody else goes in at the halfway line wherever they are.
        bool readsTheYear = ReadsTheYear(config, villager);
        GridPos? fire = readsTheYear || villager.Cold >= threshold * config.SeekShelterPercent / 100 || alreadyComingIn
            ? NearestFire(world, villager.Tile)
            : null;
        int walkChill = readsTheYear && fire is GridPos to ? ChillOfTheWalk(world, villager, to) : 0;
        if (!alreadyComingIn && !GoesInForWarmth(config, villager, readsTheYear, walkChill))
        {
            return false;
        }

        if (fire is null)
        {
            return false;
        }

        // ⭐ Said when she goes, in her own terms (B, D753) — the halfway warning is not hers (`HearthSystem`).
        if (readsTheYear && !alreadyComingIn)
        {
            world.Narrate(
                villager.Cold < threshold * config.SeekShelterPercent / 100
                    ? $"{villager.Name} heads in early — it is a long walk to a fire. {world.Clock.SeasonAndYear()}."
                    : $"{villager.Name} goes in to get warm, the fire near enough to have worked on until now. {world.Clock.SeasonAndYear()}.",
                Logging.LogCategory.Warning);
        }

        villager.ActionTicksRemaining = 0;
        villager.State = VillagerState.SeekingShelter;
        Travel(world, villager, fire.Value, VillagerState.SeekingShelter);
        return true;
    }

    /// <summary>Whether a villager reads the year (B, D753): the knob on, and at least half the term served.</summary>
    internal static bool ReadsTheYear(SimConfig config, Villager villager) =>
        config.SchoolHeedPercent > 0 && config.SchoolTermTicks > 0 && villager.SchoolTicks * 2 >= config.SchoolTermTicks;

    /// <summary>
    /// ⭐ The one rule for when the cold sends somebody in (D45; B, D753) — pure, so the guard asks it directly. Everybody:
    /// at <c>seek_shelter_percent</c> of the way to freezing. A graduate who reads the year: when her cold and
    /// <paramref name="walkChill"/> — what the walk to the fire will add — reach <c>school_heed_percent</c>.
    /// </summary>
    internal static bool GoesInForWarmth(SimConfig config, Villager villager, bool readsTheYear, int walkChill)
    {
        int threshold = config.ExposureThreshold;
        return readsTheYear
            ? villager.Cold + Math.Max(0, walkChill) >= threshold * config.SchoolHeedPercent / 100
            : villager.Cold >= threshold * config.SeekShelterPercent / 100;
    }

    /// <summary>The cold a walk to <paramref name="fire"/> adds — its ticks by the one cost field, at their open-ground rate.</summary>
    private static int ChillOfTheWalk(SimWorld world, Villager villager, GridPos fire)
    {
        SimConfig config = world.Config;
        int cost = world.TravelCost.Cost(villager.Tile, fire);
        if (cost == TravelCostField.Unreachable)
        {
            return 0;
        }

        int ticks = ((cost * config.TravelTicksPerUnit) + TravelCostField.BaseTileCost - 1) / TravelCostField.BaseTileCost;
        int warmth = world.CoatWarmthOf(villager);
        int perTick = warmth >= GoodRow.KeepsTheColdOut ? 0
            : warmth > 0 ? config.ExposurePerTickSheltered : config.ExposurePerTickOutdoors; // W10: a wool coat, no chill on the way
        return ticks * perTick;
    }

    /// <summary>The closest home with somebody in it and firewood still in the pile.</summary>
    /// <remarks>
    /// Households in id order so an exact tie in travel cost always resolves the same
    /// way — an unordered tie is a desync waiting to happen (D15).
    /// </remarks>
    private static GridPos? NearestFire(SimWorld world, GridPos from)
    {
        GridPos? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < world.Households.Count; i++)
        {
            Household household = world.Households[i];
            if (world.LivingMembersOf(household) == 0 || household.Stockpile.Firewood <= 0)
            {
                continue;
            }

            if (household.HomeTile is not GridPos hearth)
            {
                continue;
            }

            int cost = world.TravelCost.TicksBetween(from, hearth);
            if (cost < bestCost)
            {
                bestCost = cost;
                best = hearth;
            }
        }

        return best;
    }

    /// <summary>
    /// Eat if hungry enough and there is food. Returns true if a meal was taken,
    /// which costs the villager this tick.
    /// </summary>
    private static bool TryEat(SimWorld world, Villager villager)
    {
        SimConfig config = world.Config;
        int mealCost = MealCostFor(villager, config);

        if (villager.Hunger < config.EatThreshold)
        {
            return false;
        }

        // Eat out of your own arms first.
        //
        // Obvious once seen, and it was a real regression the moment goods started
        // being carried (D30): a villager walked home from the patch with an armful
        // of food and hunger at maximum, and did not eat, because the meal check runs
        // before they get through the door. Nobody starves holding dinner. This is
        // D10's rule — never kill someone for a scheduling artifact — applied to a
        // scheduling artifact that did not exist when D10 was written.
        // ⛔⛔ ANYTHING EDIBLE, NOT `Goods.Produce` — AND THIS LINE IS WHY FISH WAS DECORATIVE.
        //
        // D277 made *"how much food has the village got"* a capability question and **left the
        // eating naming a good.** So `FoodTheVillageHolds` counted fish — the birth gate and the
        // food limit believed the village fed — while a household holding nothing but fish
        // **starved beside it**. Measured on the fishery guard: *population 3 → 0, five starved.*
        // ⭐ D79's recorded failure by a new road: the granary was full of something the eating
        // code could not see.
        if (world.FoodIn(villager.Carried) >= mealCost)
        {
            world.TakeAMealFrom(villager.Carried, mealCost, villager, out int armsWorth, out Goods armsBest);
            Feed(villager, config, mealCost, armsWorth, armsBest);
            world.LogVillager(LogLevel.Debug, villager, "needs",
                $"ate {mealCost} from their own arms (hunger was {villager.Hunger})");
            return true;
        }

        Stockpile larder = world.HouseKeptBy(villager).Stockpile;
        if (world.FoodIn(larder) < mealCost)
        {
            return false;
        }

        if (!world.TakeAMealFrom(larder, mealCost, villager, out int worth, out Goods best))
        {
            // Unreachable given the check above; if it ever fires, something else
            // is mutating the stockpile and we want to know loudly.
            world.Log(LogLevel.Error, "behavior",
                $"{villager.Name} tried to eat {mealCost} food but only " +
                $"{world.FoodIn(larder)} was available. This is a bug.");
            return false;
        }

        // The ordinary meal, and the one the audit log was missing: only eating from
        // one's own arms was recorded, so the trail showed four meals in a lifetime
        // instead of the several thousand a villager actually eats. A log that reports
        // the rare path and not the common one is worse than none — it invites exactly
        // the wrong conclusion about how often people eat.
        world.LogVillager(LogLevel.Debug, villager, "needs",
            $"ate {mealCost} from the {world.HouseKeptBy(villager).Name} larder " +
            $"(hunger was {villager.Hunger}, {world.FoodIn(world.HouseKeptBy(villager).Stockpile)} left)");

        Feed(villager, config, mealCost, worth, best);
        return true;
    }

    /// <summary>Apply the effect of a meal, wherever it came from.</summary>
    /// <remarks>
    /// ⭐ <b>A meal worth more than it cost holds hunger off</b> (`food-chain.md §3.2`, D522): hunger
    /// falls as it always did, then what the meal was worth beyond a plain meal of the same cost
    /// becomes ticks of <see cref="Villager.FullFor"/> — the extra share of a meal interval, rounded
    /// down. A meal of foods worth one adds nothing, so a village with no bread plays as before.
    /// </remarks>
    private static void Feed(Villager villager, SimConfig config, int cost, int worth, Goods best)
    {
        villager.Hunger -= config.EatReducesHunger;
        if (villager.Hunger < 0)
        {
            villager.Hunger = 0;
        }

        if (worth > cost && cost > 0)
        {
            villager.FullFor += (worth - cost) * VillageEconomy.MealIntervalTicks(config) / cost;
            villager.FullFrom = best;
        }

        villager.TicksAtMaxHunger = 0;
        villager.JustAte = true;
    }

    /// <summary>
    /// Food one meal costs. <b>Dependants — the young and the old — eat a smaller portion</b>
    /// (see <see cref="SimConfig.DependantFoodSharePercent"/>).
    /// </summary>
    /// <remarks>
    /// <b>⭐ ELDERS JOINED CHILDREN HERE ON JOE'S CALL (2026-08-23), AND THE OLD BEHAVIOUR WAS
    /// NEVER A DECISION.</b> This had one branch and it tested for <see cref="LifeStage.Child"/>,
    /// so **an elder ate a full adult portion while producing at <c>vigour_min_percent</c>** —
    /// because the other arm of an <c>if</c> caught them, not because anybody ruled on ageing.
    /// *A number nobody picked is still a number the game is balanced on.*
    /// </remarks>
    public static int MealCostFor(Villager villager, SimConfig config)
    {
        if (villager.LifeStage is not (LifeStage.Child or LifeStage.Elder))
        {
            return config.FoodPerMeal;
        }

        int cost = config.FoodPerMeal * config.DependantFoodSharePercent / 100;
        return cost < 1 ? 1 : cost;
    }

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
        bool theVillageNeedsFood = job is not null
            && world.JobsCatalog.LimitedBy(job.Kind) is Goods made
            && world.GoodsCatalog.Edible(made)
                ? world.WantsMoreOf(made)
                : world.TheVillageWantsMoreFood();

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
            GridPos game = world.AGameTileFor(job!, villager);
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

        if (canFish && TryClearOwnBuffer(world, villager, job!, onlyWhenFull: theVillageNeedsFood))
        {
            return;
        }

        if (theVillageNeedsFood && canFish)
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

        // ⛔ NOT THE BUFFERS (D370). D362 sent every spare hand — laborers, and any job-holder
        // who declined their trade this tick — to clear a buffer at an armful, with no claim; one
        // cast of fish is seven armfuls, and Joe watched *"so many villagers run there to empty
        // it."* A buffer is the producer's (when the hut cannot take another load) and the
        // marketer's (when nothing is more pressing), and nobody else's.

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

        // ⭐ The family at the grave, as a spell begins at home (W4, `cemetery.md §6.3`) — before the tavern.
        if (TryVisitTheGrave(world, villager))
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

    /// <summary>
    /// Go and clear the nearest painted tile, if the village has asked for any.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Never for a child</b> — this is work, not carrying, which is the line D77 drew
    /// when it let children fetch.
    /// </para>
    /// <para>
    /// <b>The tile is remembered on the villager</b> rather than recomputed each step, for
    /// the reason <see cref="Villager.ErrandX"/> already records: the nearest tile is judged
    /// from where somebody is standing, so re-deciding while walking lets them shuttle
    /// between two trees forever without reaching either.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Go and fetch a load somebody left on the ground, if any is worth fetching (D96).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Never for a child</b> and never while already carrying: a pair of arms holds one
    /// load, and picking up a heap on top of a load is how goods get double-counted.
    /// </para>
    /// <para>
    /// <b>Only a heap a store would actually take</b> — the condition lives in
    /// <see cref="SimWorld.NearestGroundStack"/> and is what stops somebody shuttling a load
    /// back and forth to a full warehouse. A village with no room leaves its heaps alone, and
    /// tidies up when it has somewhere to tidy into.
    /// </para>
    /// <para>
    /// <b>The heap is remembered on the villager</b>, like a painted tile and for the reason
    /// <see cref="Villager.ErrandX"/> records: the nearest heap is judged from where somebody
    /// is standing, so re-deciding while walking lets them shuttle between two heaps forever
    /// without reaching either.
    /// </para>
    /// </remarks>
    private static bool TryTidyGround(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying)
        {
            return false;
        }

        GroundStack? stack = world.NearestGroundStack(villager.Tile);
        if (stack is null)
        {
            return false;
        }

        villager.ErrandX = stack.Position.X;
        villager.ErrandY = stack.Position.Y;
        villager.State = VillagerState.TidyingGround;
        Travel(world, villager, stack.Position, VillagerState.TidyingGround);
        return true;
    }

    /// <summary>Standing on a heap: pick up an armful and take it to a store.</summary>
    /// <remarks>
    /// <b>One armful, like every other trip</b> (<c>carry_capacity</c>). That is what stops
    /// tidying being a teleport with extra steps — the same rule that makes a household's
    /// fetch a real journey (D32), applied to the mess.
    /// </remarks>
    /// <summary>
    /// ⭐⭐ Spare hands carry food out of a full buffer — <b>the lodge does not get to starve the
    /// village</b> (D362).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe's game, 2026-09-12: seven hunts filled the lodge, `FoodTheVillageHolds` counted it
    /// (D161, rightly), every food producer stood down, and the only carrier was one marketer at
    /// forty an armful — fifteen people rested for two years while the granaries drained, and
    /// thirteen starved beside 1,780 meat. A buffer is a pass-through; when the marketer cannot keep
    /// it one, the spare hands do, the way they carry a load left on the ground.
    /// </para>
    /// <para>
    /// Nearest buffer worth clearing (`BufferWorthClearing` — an armful of food and a store with
    /// room), off the one cost field. Offered after the ground and before the harvest, because a
    /// load already carried and put down is nearer to being eaten than a tree.
    /// </para>
    /// </remarks>
    /// <summary>
    /// ⭐⭐ A producer carries an armful out of their own hut when it cannot take another load
    /// (D370) — <b>the buffer is theirs first, the marketer's second, and nobody else's</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe, watching a new fishing hut: *"so many villagers ran there to empty it. that is strange!
    /// it should only be 1) the fisherman (when its full) and 2) the marketer (when they have
    /// nothing more pressing). it is first and foremost the fisherman's job."* This replaces
    /// D362's `TryClearABuffer`, which any spare hand reached from six places in `Decide` with no
    /// claim on the hut — a cast of 280 fish is seven armfuls, so seven people came.
    /// </para>
    /// <para>
    /// The hut must be worth clearing (an armful, and storage with room — the one predicate) and
    /// nobody else may already be walking to it. While the village still wants more food the
    /// producer's trade comes first and the buffer is cleared only when the hut cannot take
    /// another load (<paramref name="onlyWhenFull"/>); once the food is enough there is nothing
    /// better to do and every armful goes out — a producer the player keeps seated past the food
    /// limit (a pinned trade, a job limit) drains the hut. Arrival is <c>TakeFromTheBuffer</c>, an
    /// armful to the nearest storage with room.
    /// </para>
    /// </remarks>
    private static bool TryClearOwnBuffer(SimWorld world, Villager villager, Workplace hut, bool onlyWhenFull)
    {
        if (!villager.CanWork || villager.IsCarrying || hut.IsSite)
        {
            return false;
        }

        // ⭐ EVERY HAND AT ONCE WHILE THE BUFFER IS SWOLLEN (D683). D370's one claim per hut was written
        // for a buffer of about one armful, where a second walker finds it empty; Joe's lodge held
        // fifty-five armfuls and one hunter drained it a trip at a time over years while two sat idle.
        // While the hut holds an armful for every seated hand (`EveryHandMayCarry`) the claim is not
        // asked; the marketer's single claim in `PlanMarketErrand` is unchanged.
        if ((onlyWhenFull && !world.HutCannotTakeAnotherLoad(hut))
            || !world.BufferWorthClearing(hut)
            || (!world.EveryHandMayCarry(hut) && world.SomebodyIsClearing(hut.Tile)))
        {
            return false;
        }

        villager.WorkNote = string.Empty;
        villager.ErrandX = hut.Tile.X;
        villager.ErrandY = hut.Tile.Y;
        villager.State = VillagerState.ClearingABuffer;
        Travel(world, villager, hut.Position, VillagerState.ClearingABuffer);
        return true;
    }

    /// <summary>
    /// ⭐⭐ THE ARMFUL IS THE GOOD THAT SENT THE CARRIER (D664, rule A): the one <see cref="SimWorld.GoodWorthClearing"/>
    /// names. A food fills the armful from every food held, as it always did (D362); a hide fills it with hides, and
    /// the meat scraps below an armful stay — a hide goes to a warehouse where meat goes to a granary, one kind of
    /// store per armful (D420).
    /// </summary>
    /// <remarks>
    /// ⛔ Until D664 the pickup took <i>any</i> food first, whatever the amount, and a hide only into an empty armful — so a
    /// carrier the test had sent for 50 hides took 29 meat scraps and left the hides, every time, until the lodge held
    /// exactly no meat (Joe's Year-54 village, two years). D371's lesson, found again: <i>approve the load you will
    /// actually pick up.</i>
    /// </remarks>
    private static void TakeTheArmfulThatSentThem(SimWorld world, Villager villager, Workplace workplace, int room)
    {
        // ⭐ The hides (or any non-food good) the test named: a whole armful of them, and nothing else (D664).
        if (world.GoodWorthClearing(workplace) is Goods named && !world.GoodsCatalog.Edible(named))
        {
            int hides = Smallest(room, room, workplace.Store[named]);
            if (hides > 0 && workplace.Store.TryTake(named, hides))
            {
                villager.Carried.Receive(named, hides);
            }

            return;
        }

        // Otherwise the food, exactly as it always was (D362): every food held, up to the armful — whatever the test
        // says on arrival, as before, so a carrier who set off for food and finds the granary filled meanwhile still
        // carries what they came for (the first draft of D664 sent them home empty, and three harness valleys froze).
        IReadOnlyList<Goods> edible = world.GoodsCatalog.EdibleGoods;
        for (int g = 0; g < edible.Count && room > 0; g++)
        {
            int held = workplace.Store[edible[g]];
            int take = held < room ? held : room;
            if (take > 0 && workplace.Store.TryTake(edible[g], take))
            {
                villager.Carried.Receive(edible[g], take);
                room -= take;
            }
        }
    }

    /// <summary>
    /// Whether a hut holds more than one armful of the good worth clearing (`food-in-the-huts.md §5`): a cart is taken for a
    /// load, never for an armful — on grass it is slower than the arms (§6).
    /// </summary>
    private static bool MoreThanAnArmfulToClear(SimWorld world, Workplace hut, int armful) =>
        world.GoodWorthClearing(hut) is Goods good
        && (world.GoodsCatalog.Edible(good) ? world.FoodIn(hut.Store) : hut.Store[good]) > armful;

    /// <summary>
    /// ⭐ The hut's cart goes back to the hut (`food-in-the-huts.md §5`, D965): the clearing walk with empty arms, whose arrival
    /// (<see cref="TakeFromTheBuffer"/>) parks it — and loads again if the hut holds more. The cart lives where the next carry begins.
    /// </summary>
    private static void ReturnTheHutsCart(SimWorld world, Villager villager, Workplace hut)
    {
        villager.WorkNote = string.Empty;
        villager.ErrandX = hut.Tile.X;
        villager.ErrandY = hut.Tile.Y;
        villager.ActionTicksRemaining = 0;
        villager.State = VillagerState.ClearingABuffer;
        Travel(world, villager, hut.Position, VillagerState.ClearingABuffer);
    }

    /// <summary>An armful out of the buffer — the good that sent the carrier (D664) — and to a store by the ordinary path.</summary>
    private static void TakeFromTheBuffer(SimWorld world, Villager villager)
    {
        var at = new GridPos(villager.ErrandX, villager.ErrandY);
        villager.ErrandX = 0;
        villager.ErrandY = 0;

        // ⭐ THE HUT'S OWN CART (`food-in-the-huts.md §5`, D965): at their own lodge or fishing hut, a cart they push in is
        // parked at its door first — a round trip worn, a new cart's walk in not (§13.2) — and taken again for a load of more
        // than an armful, as the market's is taken at its door (`TakeTheWorksCart`: one pusher a hut).
        Workplace? own = WorkplaceOf(world, villager);
        bool atOwnHut = own is { IsAHutCartOwner: true } && villager.Tile == own.Tile;
        if (atOwnHut && villager.CartForTheWorks && villager.PushingACart)
        {
            ParkTheWorksCart(world, villager, own!);
        }

        Workplace? workplace = atOwnHut ? own : null;
        for (int i = 0; i < world.Workplaces.Count && workplace is null; i++)
        {
            if (world.Workplaces[i].Tile == at && !world.Workplaces[i].IsSite)
            {
                workplace = world.Workplaces[i];
            }
        }

        if (workplace is not null)
        {
            int armful = SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity);
            if (atOwnHut && MoreThanAnArmfulToClear(world, workplace, armful))
            {
                TakeTheWorksCart(world, villager, workplace);
            }

            bool carted = atOwnHut && villager.CartForTheWorks && villager.PushingACart;
            TakeTheArmfulThatSentThem(world, villager, workplace, carted ? armful * world.Config.CartArmfuls : armful);
        }

        if (!villager.IsCarrying)
        {
            // Somebody else got there first, or the hut is gone. Not an error.
            GoHome(world, villager);
            return;
        }

        // ⭐ AND THEY STAND ON THE HUT FOR THE TICK THEY LOAD (D373, Joe: *"it looks like they
        // stop a few pixels before actually going to it and then turn around"*). This called
        // `HaulOrSetDown` here — the first step of the haul in the same tick as the arrival —
        // so at no tick the view could draw was the villager's position the hut's; a hunter
        // whose home stood beside the lodge read home → home-with-meat → cart → home, and on
        // screen walked towards the lodge and turned round short of it. The `HaulingToStore`
        // arm of `Decide` takes the haul up next tick, as it does for every other load.
        villager.State = VillagerState.HaulingToStore;
    }

    private static void PickUpFromTheGround(SimWorld world, Villager villager)
    {
        var at = new GridPos(villager.ErrandX, villager.ErrandY);
        villager.ErrandX = 0;
        villager.ErrandY = 0;

        // ⭐ EVERY GOOD IN THE HEAP, IN ID ORDER (D211). This named three, so a heap of stone
        // was a heap nobody could ever tidy away — and since D211 the clearing path can make
        // one. The order is food, logs, firewood as before, and the armful is still one
        // `carry_capacity` between them: the rule that stops tidying being a teleport.
        // ⛔ ONLY WHAT HAS A SHELF (D371). A good on this tile that no reachable storage will take
        // stays on the ground — picking it up put it straight back down at the full door and
        // sent everybody to fetch it again. `HasAShelf` is the question `NearestGroundStack`
        // asked to send us here, asked of each stack in turn.
        //
        // ⛔⛔ AND SHORTEST FIRST, NOT FOOD FIRST (D409). Id order put forage (id 0) in every armful
        // ahead of everything else on the tile, and a cold start's cart is the one store that
        // takes both food and fuel: forage heaped beside a full cart took every slot a fetch freed,
        // the 428 firewood heaped on the same tile never went in, and homes — which fetch from
        // stores, never from heaps — froze beside it. Five shipped seeds of six, measured. So the
        // armful takes first the good the stores hold least of against the player's own number
        // for it; a good with no limit keeps its place after them, in id order, which is what
        // keeps a village with no limits byte-identical.
        int room = SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity);
        List<Goods> order = OrderToPickUp(world, at, villager.Carried.Slots);
        for (int i = 0; i < order.Count && room > 0; i++)
        {
            Goods goods = order[i];
            int took = world.TakeFromGround(at, goods, room);
            villager.Carried.Receive(goods, took);
            room -= took;
        }

        if (!villager.IsCarrying)
        {
            // Somebody got here first. Not an error — reconsider next tick.
            GoHome(world, villager);
            return;
        }

        villager.State = VillagerState.HaulingToStore;
        HaulOrSetDown(world, villager);
    }

    /// <summary>
    /// The goods on a heap's tile that some store would take, <b>shortest against the player's
    /// limit first</b> (D409) — then the unlimited ones, in id order.
    /// </summary>
    /// <remarks>
    /// Short is <em>what the stores hold, as a share of the limit</em>: stores, because that is what
    /// a home can fetch from, and a share, so 0 of 400 firewood outranks 1,500 of 2,000 forage.
    /// Ties fall to id order, so the answer never depends on anything but the state.
    /// </remarks>
    private static List<Goods> OrderToPickUp(SimWorld world, GridPos at, int slots)
    {
        var limited = new List<(long Share, int Id)>();
        var order = new List<Goods>();
        for (int g = 0; g < slots; g++)
        {
            var goods = (Goods)g;
            if (world.GroundStackAt(at, goods) <= 0 || world.NearestStorageWithRoomFor(at, goods) is null)
            {
                continue;
            }

            if (world.StockLimits.For(goods) is int limit)
            {
                long share = limit <= 0 ? long.MaxValue : (long)world.InStores(goods) * 1_000_000 / limit;
                limited.Add((share, g));
            }
            else
            {
                order.Add(goods);
            }
        }

        limited.Sort(static (a, b) => a.Share != b.Share ? a.Share.CompareTo(b.Share) : a.Id.CompareTo(b.Id));
        var first = new List<Goods>(limited.Count + order.Count);
        for (int i = 0; i < limited.Count; i++)
        {
            first.Add((Goods)limited[i].Id);
        }

        first.AddRange(order);
        return first;
    }

    private static bool TryHelpWithHarvest(SimWorld world, Villager villager)
    {
        if (!villager.CanWork)
        {
            return false;
        }

        GridPos? tile = world.NearestHarvest(villager.Tile, out Goods? heldBackBy);
        if (tile is null)
        {
            // ⭐ AND A LIMIT SAYS SO RATHER THAN LOOKING LIKE NOTHING TO DO (D212). This is
            // D146's finding one control over: *"a hut whose ground is fully wooded because
            // the village stopped felling reads exactly like a hut that has run out of work,
            // and the answer — raise the limit — is nowhere near the panel unless the sentence
            // points at it."* A laborer standing about is the silent stall §1.1 forbids.
            if (heldBackBy is Goods enough)
            {
                villager.WorkNote =
                    $"Nothing left to clear — you asked the village to keep "
                    + $"{world.StockLimits.For(enough)} {world.GoodsCatalog.NameOf(enough)} "
                    + $"and it has {world.InStores(enough)}, so the ground it has painted for "
                    + "that is left standing.";
            }

            return false;
        }

        villager.ErrandX = tile.Value.X;
        villager.ErrandY = tile.Value.Y;
        villager.State = VillagerState.Clearing;
        Travel(world, villager, tile.Value, VillagerState.Clearing);
        return true;
    }

    /// <summary>
    /// Walk to a thing that stands at a <see cref="Point"/> — a building, a door — and stand ON
    /// it when you get there (gridless slice 3, D354).
    /// </summary>
    private static void Travel(SimWorld world, Villager villager, Point destination, VillagerState onArrival) =>
        Travel(world, villager, destination.ToTile(), onArrival, destination);

    /// <summary>Walk one tick's worth, and switch to <paramref name="onArrival"/> if that
    /// completes the journey.</summary>
    /// <remarks>
    /// <para>
    /// ⭐⭐ <b>THE WALK IS A STRAIGHT LINE ACROSS THE TILE ROUTE</b> (gridless slice 4, D356). The
    /// route is still the cost field's staircase — one shared cost field, never two (`CLAUDE.md`) —
    /// and the string is pulled taut over it: a <em>leg</em> runs from where the villager is to the
    /// furthest route tile visible in a straight line (<see cref="LineOfSight"/>, conservative at
    /// corners), and costs its length times the ground's price (clock B, D361).
    /// </para>
    /// <para>
    /// ⭐⭐ <b>STEADY PACE (D463, the stutter).</b> A walker spends exactly one tick of
    /// <see cref="Villager.LegTicks"/> a tick, and a leg that ends inside the tick hands what is left
    /// to the next one, planned there and then — so every walking tick covers the ground's own
    /// stride (1, 1.11 or 1.25 tiles), turning at a waypoint where it falls. ⛔ Until D463 a leg took
    /// <c>round(length × price)</c> whole ticks, never fewer than one: measured on the shipped
    /// village, <b>17–21 % of walking ticks strode further than √2 tiles</b> — anything from 0.55 to
    /// 2.8 where the ground allows 1.25 — and the view, which treats a stride that long as a
    /// teleport, drew every one as a hop and a freeze. That was Joe's skip (D395, D403, D448).
    /// </para>
    /// <para>
    /// ⭐ The last leg ends on the place they will stand (<see cref="PlaceToStand"/>), so arrival
    /// moves nobody — it only changes what they do. ⛔ It used to put them there in one jump, on top
    /// of the last step: <i>"villagers appear at the market."</i>
    /// </para>
    /// <para>
    /// A leg is planned when none is in progress or when the journey's target changes — a villager
    /// sent home mid-walk must not finish walking the wrong way first.
    /// </para>
    /// <para>
    /// ⚠️ <c>travel_ticks_per_unit &gt; 1</c> keeps its old shape — a tick's walk, then the wait,
    /// and arrival on the call after — so a slower pace arrives on the tick it always did.
    /// </para>
    /// </remarks>
    private static void Travel(
        SimWorld world, Villager villager, GridPos target, VillagerState onArrival, Point? standAt = null)
    {
        int extraTicks = world.Config.TravelTicksPerUnit - 1;
        Fixed pace = villager.PacedOnTick == world.Tick ? villager.PaceLeft : Fixed.One;
        bool moved = false;

        for (int legs = 0; ; legs++)
        {
            if ((villager.LegTicks == Fixed.Zero || villager.LegTarget != target) && villager.Tile == target)
            {
                Point place = PlaceToStand(world, target, standAt);
                if (villager.Position == place)
                {
                    villager.LegTicks = Fixed.Zero;
                    villager.LegWalked = Fixed.Zero;
                    if (!moved || extraTicks <= 0)
                    {
                        // What is left of the tick goes with them into whatever they do next.
                        Pace(world, villager, pace);
                        ArriveAt(world, villager, onArrival);
                    }

                    break;
                }

                if (pace == Fixed.Zero)
                {
                    break;
                }

                // Already on the tile and not yet on the thing: the last fraction of a tile is walked
                // like any other leg, at the tile's own price — and a cart's price on grass (`handcart.md §6`).
                int entry = world.TravelCost.CostToEnter(target);
                if (villager.PushingACart && world.TravelCost.IsUnworn(target))
                {
                    entry = entry * world.Config.CartOffPathSlowPercent / 100;
                }

                villager.LegFrom = villager.Position;
                villager.LegTo = place;
                villager.LegTarget = target;
                villager.LegTicks = AtLeastARaw(
                    villager.Position.DistanceTo(place)
                    * Fixed.FromRatio(entry, TravelCostField.BaseTileCost));
                villager.LegWalked = Fixed.Zero;
            }
            else if (pace == Fixed.Zero)
            {
                break;
            }
            else if (villager.LegTicks == Fixed.Zero || villager.LegTarget != target)
            {
                // ⭐ A CHANGE OF MIND RE-PLANS FROM WHERE THEY ACTUALLY STAND (clock B, D361) — every
                // tile under a leg is passable by construction (`LineOfSight`).
                if (!PlanLeg(world, villager, villager.Tile, target, standAt))
                {
                    villager.LegTicks = Fixed.Zero;
                    villager.LegWalked = Fixed.Zero;

                    // A route that vanished under their feet mid-tick is asked about again next tick,
                    // from where they now stand — never a second tick's walk inside this one.
                    if (moved)
                    {
                        break;
                    }

                    // Nowhere to go: the target is across water with no way round. Not an
                    // error — a real state a village can be in before it can build bridges —
                    // so they go home rather than pressing against the bank forever.
                    //
                    // ⛔ AND IF HOME IS WHERE THEY CANNOT GET TO, THEY STAND WHERE THEY ARE (D383).
                    // Buildings are obstacles, so a villager can now be somewhere with no route
                    // home — and `GoHome` → `Travel` → no route → `GoHome` overflowed the stack the
                    // first time the suite met one. A stranded villager is a real state; they wait,
                    // and the next tick's `Decide` asks again with whatever has changed.
                    // ⚠️ Either answer to "where do they rest" (D511): `GoHome` walks a load to the house
                    // and empty arms to the steading, and both must stand still here or recurse.
                    if (onArrival == VillagerState.Idle
                        && (target == world.RestingPlaceOf(villager) || target == world.HomePlaceOf(villager)))
                    {
                        villager.State = VillagerState.Idle;
                        villager.WorkNote = "cannot get home from here";
                        return;
                    }

                    GoHome(world, villager);
                    return;
                }
            }

            // ⛔ Every leg but a journey's first and last costs most of a tile, so a tick passes two or
            // three waypoints at most; one that passes this many is a leg that costs nothing,
            // re-planned for ever. Fail loudly rather than spin.
            if (legs >= MostLegsInATick)
            {
                throw new InvalidOperationException(
                    $"{villager.Name} (#{villager.Id}) planned {legs} legs in one tick toward {target} from "
                    + $"{villager.Position} — a leg that costs nothing is being walked again and again.");
            }

            Point stepFrom = villager.Position;
            Fixed left = villager.LegTicks - villager.LegWalked;
            if (pace < left)
            {
                villager.LegWalked += pace;
                villager.WalkTo(AlongTheLeg(villager.LegFrom, villager.LegTo, villager.LegWalked, villager.LegTicks));
                pace = Fixed.Zero;
            }
            else
            {
                // ⭐ The leg lands EXACTLY on its waypoint — assigned, not computed, so no rounding
                // crumb can leave anybody a hair short of where they were going.
                pace -= left;
                villager.WalkTo(villager.LegTo);
                villager.LegTicks = Fixed.Zero;
                villager.LegWalked = Fixed.Zero;
            }

            moved = true;
            Pace(world, villager, pace);

            // ⭐ EVERY STEP TREADS THE GROUND IT PASSES OVER (§2.6, D358; D424) — the tiles under each
            // straight segment walked, so a trail is worn where people actually walk, not along the
            // staircase they no longer take. ⛔ It trod only the tile it LANDED on until D424, and the
            // lane wore into dashes (Joe's broken lane). `LineOfSight.Footprints` has the whole story.
            int wearPerStep = world.Config.PathWearPerStep;
            // ⭐ ONE PASS BY A CART MAKES A PATH (D587 call 8, Joe; `handcart.md §7`, Slice H): under a handcart every
            // tile the wheels cross is trodden to `path_worn_at` at once — a tile already past it takes the footstep
            // as any walker's. Drawn at the next season's sweep like every path, priced at the next spring (D358),
            // ⛔ never a re-price per pass: every cost change clears every flow field, and carts drive daily.
            bool cartPass = villager.PushingACart;
            int wornAt = world.Config.PathWornAt;
            // ⭐ A BRIDGE'S DECK TAKES NO WEAR, AND A STEP ONTO IT FROM A BANK IS A CROSSING (D546): the
            // deck is a road already, and the crossings are what teach the village to build it in stone.
            GridPos was = stepFrom.ToTile();
            LineOfSight.Footprints(stepFrom, villager.Position, tile =>
            {
                if (world.DeckOn(tile) == 0)
                {
                    int amount = wearPerStep;
                    if (cartPass)
                    {
                        int short_ = wornAt - world.Paths.At(tile);
                        amount = short_ > amount ? short_ : amount;
                    }

                    world.Paths.Tread(tile, amount);
                }
                else if (world.DeckOn(was) == 0)
                {
                    world.CrossedOnto(tile);
                }

                was = tile;
            });

            // travel_ticks_per_unit > 1 means each tick's walk costs extra ticks; the walk is
            // already applied, so the remainder is the extra waiting.
            if (extraTicks > 0)
            {
                villager.ActionTicksRemaining = extraTicks;
                pace = Fixed.Zero;
                Pace(world, villager, pace);
            }
        }
    }

    /// <summary>Write down what is left of this tick's walk (D463) — see <see cref="Villager.PacedOnTick"/>.</summary>
    private static void Pace(SimWorld world, Villager villager, Fixed left)
    {
        villager.PacedOnTick = world.Tick;
        villager.PaceLeft = left;
    }

    /// <summary>How many legs one tick may pass before it is a bug (D463).</summary>
    private const int MostLegsInATick = 8;

    /// <summary>A leg's cost, never zero — zero means "no leg" (D463).</summary>
    private static Fixed AtLeastARaw(Fixed ticks) =>
        ticks > Fixed.Zero ? ticks : Fixed.FromRawBits(1);

    /// <summary>
    /// Where a villager arriving on <paramref name="target"/> stands: the thing they walked to by
    /// reference, else whatever stands on the tile, else its centre.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A caller who walked to a building by reference says where to stand; a caller who walked to
    /// an errand TILE (a site to build, a home to deliver to, a store to collect from — `ErrandX/Y`
    /// are tile ints) is answered by <see cref="SimWorld.StandingPlaceAt"/>. Asked when the last leg
    /// is planned and again on the tile — a couple of times a journey, never per tick of a walk.
    /// </para>
    /// <para>
    /// ⚠️ <b>Only ever within the target tile.</b> A place on another tile would let the walk end
    /// somewhere the cost field never charged for, so it is checked rather than trusted; the guard
    /// `AVillagerStandsOnTheBuildingTheyArriveAt` is what says so.
    /// </para>
    /// </remarks>
    private static Point PlaceToStand(SimWorld world, GridPos target, Point? standAt)
    {
        Point? place = standAt ?? world.StandingPlaceAt(target);
        return place is Point exactly && exactly.ToTile() == target ? exactly : Point.CentreOf(target);
    }

    /// <summary>
    /// Plan the next leg toward <paramref name="target"/>, charged from <paramref name="from"/>: the furthest route tile the villager
    /// can see in a straight line from where they stand. False if there is no route at all.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Greedy along the route: extend while the line stays clear, stop at the first tile it does
    /// not. Once per leg, never per tick — O(route × segment) at worst, and a route is a few dozen
    /// tiles. The adjacent tile is always visible (both passable, sharing an edge), so a planned
    /// leg is never shorter than one step and the walk cannot stall.
    /// </para>
    /// <para>
    /// ⚠️ Planned from the villager's <em>point</em>, not their tile's centre — a re-plan after a
    /// change of mind starts off-centre, and the line-of-sight test takes any point.
    /// </para>
    /// </remarks>
    private static bool PlanLeg(SimWorld world, Villager villager, GridPos from, GridPos target, Point? standAt)
    {
        List<GridPos> route = world.TravelCost.RouteFrom(from, target);
        if (route.Count == 0)
        {
            return false;
        }

        // ⛔ A LEG MAY CROSS THE BUILDING IT LEAVES AND THE ONE IT ARRIVES AT, AND NO OTHER
        // (D383): the route already goes round; the straight line is only allowed to cut the
        // corners the route cut.
        IReadOnlyList<GridPos> leaving = world.FootprintCovering(from);
        IReadOnlyList<GridPos> arriving = world.FootprintCovering(target);
        int furthest = 0;
        Point? deckEnd = null;
        int routeGrass = world.TravelCost.IsUnworn(route[0]) ? 1 : 0;
        for (int i = 1; i < route.Count; i++)
        {
            // ⭐ AND OVER THE WATER OF A BRIDGE DRAGGED PAST ITS BANKS, EVERY LEG IS AIMED (D1009): there a straight line to a
            // deck tile's centre can be clear and still not the bridge's line — it crosses held dry tiles and the deck at its own
            // angle, half a tile off the drawn deck — so the aim is asked at the first water tile, clear or not, and at once by a
            // walker re-planning over the water (turned back for shelter, say). A bridge whose ends meet the water is walked as
            // D705 and D858 left it.
            if (OverTheWaterPastItsBanks(world, route[i])
                || (i == 1 && OverTheWaterPastItsBanks(world, villager.Tile))
                || !LineOfSight.Clear(world.Map, world, villager.Position, Point.CentreOf(route[i]), leaving, arriving))
            {
                // ⭐⭐ A LEG ACROSS A DECK RUNS END TO END (Joe, 2026-11-07: *"they clearly walk in a 'staircase'
                // pattern"*). A slanted deck is a one-wide edge-joined staircase of water tiles made walkable, and the
                // line from here to a deck TILE'S CENTRE has a different slope from the bridge's own line, so it grazes
                // the water beside the deck and is refused — leg after leg, each one axis-aligned, which is the
                // staircase Joe saw. The line between the bridge's two END POINTS is the deck by construction
                // (`Bridge.TilesUnder` is `LineOfSight.TilesCrossed` of that very segment), so aim at those instead.
                deckEnd = AimAlongTheDeck(world, villager, route, i, leaving, arriving, ref furthest);
                break;
            }

            // ⭐⭐ AND A SHORTCUT MAY NOT PUT MORE FEET ON GRASS THAN THE ROUTE IT CUTS (D414). The
            // route already bends onto a worn lane — on grass every staircase costs the same, so any
            // path tile inside the walk's rectangle is cheaper and the field takes it — and the
            // string-pulling above then threw that bend away: on open ground the line sees straight
            // past the lane, and every walker cut their own chord across the grass beside it. That
            // fan was Joe's blobs (*"i want them to look more like thinner walked paths"*). On bare
            // grass nothing changes — a straight line treads no more tiles than the staircase it
            // replaces — so the walk's clock and the Phase 0 pins are untouched by construction.
            if (world.TravelCost.IsUnworn(route[i]))
            {
                routeGrass++;
            }

            if (GrassUnder(world, villager.Position, Point.CentreOf(route[i])) > routeGrass + world.Config.PathShortcutGrassAllowance)
            {
                break;
            }

            furthest = i;
        }

        // ⛔⛔ THE FIRST TILE IS NOT ALWAYS IN SIGHT (D404). "The adjacent tile is always visible"
        // is true of a villager standing on open ground — but a route out of a building steps off
        // whichever of its tiles is cheapest (`TravelCostField.StepOff`), not the one the villager
        // is standing on, and the straight line from a granary's far corner to that tile cut
        // across the builder's hut beside it and the Fletchers' fence round both. Found by
        // `NoStepEverCrossesAWall`. The villager walks through the building they are leaving to the
        // tile the route steps off from, and plans again from there.
        if (deckEnd is null
            && furthest == 0
            && !LineOfSight.Clear(world.Map, world, villager.Position, Point.CentreOf(route[0]), leaving, arriving)
            && ExitToward(world, leaving, route[0]) is GridPos exit
            && exit != villager.Tile)
        {
            villager.LegFrom = villager.Position;
            villager.LegTo = Point.CentreOf(exit);
            villager.LegTarget = target;
            villager.LegTicks = AtLeastARaw(villager.Position.DistanceTo(villager.LegTo));
            villager.LegWalked = Fixed.Zero;
            return true;
        }

        villager.LegFrom = villager.Position;
        villager.LegTo = deckEnd ?? Point.CentreOf(route[furthest]);
        villager.LegTarget = target;

        // What the leg's route tiles cost to enter, and how many are grass — the price the clock below
        // charges, and the lane the last leg must keep to.
        // ⛔ THE ENTRY COSTS OF THE ROUTE TILES THEMSELVES, NOT THE FIELD'S DIFFERENCE (D463). It was
        // `cost[from] − cost[waypoint]`, which is the same sum everywhere but on a building: the
        // field prices a footprint tile as the cheapest tile beside it (`StepOff`, D383), so the
        // first step out of a door cost nothing and a leg out of a house strode two tiles in a tick
        // — hidden for as long as a leg was rounded up to a whole tick.
        int routeSteps = furthest + 1;
        (int walked, int grassToFurthest) = WalkedOver(world, route, furthest, villager.PushingACart);

        // ⭐ THE LAST LEG ENDS WHERE THEY WILL STAND (D463), so arrival is walked, not jumped — if the
        // place is in sight and the line to it keeps to the lane as the line to the centre did
        // (D414). From the target tile's centre it always is, so otherwise the place is reached by a
        // short leg from the centre instead (`Travel`).
        // A leg aimed at a deck's end point already ends on a place to stand inside its tile; the centre would be a
        // different line, and the whole point was to keep to the bridge's own.
        if (deckEnd is null
            && route[furthest] == target
            && PlaceToStand(world, target, standAt) is Point place
            && LineOfSight.Clear(world.Map, world, villager.Position, place, leaving, arriving)
            && GrassUnder(world, villager.Position, place) <= grassToFurthest + world.Config.PathShortcutGrassAllowance)
        {
            villager.LegTo = place;
        }

        // ⭐⭐ CLOCK B — A LEG COSTS THE DISTANCE IT ACTUALLY IS (D361, Joe: "clock b"; `gridless.md
        // §8` slice 5): ticks = straight length × (the route's average entry cost ⁄ BaseTileCost).
        // The second factor is desire paths' (D358), so a worn lane is still quicker than grass
        // under B. On grass it is exactly 1, so a row leg costs its tiles (the Phase 0 pins, 20 and
        // 41, hold by geometry) and a k-tile diagonal costs k√2 in place of the staircase's 2k. ⛔
        // Clock A — charging the route's steps — was the accident this replaces on purpose, and
        // `TheValleyWalksOnThePinnedClock` is where it shows. ⭐ UNROUNDED since D463: the walk
        // spends it a tick at a time and carries the rest into the next leg, so a short leg no
        // longer strides two tiles or crawls half of one.
        Fixed length = villager.Position.DistanceTo(villager.LegTo);
        villager.LegTicks = AtLeastARaw(length * Fixed.FromRatio(walked, routeSteps * TravelCostField.BaseTileCost));
        villager.LegWalked = Fixed.Zero;
        return true;
    }

    /// <summary>
    /// ⭐⭐ Where a leg that the greedy string-pull stopped <em>on a bridge</em> should aim instead — one of the bridge's two
    /// end points — or null to keep the ordinary waypoint (Joe, 2026-11-07, `bridges.md §3.1`, `gridless.md`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Asked only when the line to <c>route[blockedAt]</c>'s centre was refused and the route came onto that tile along
    /// the bridge (the tile before it is the bridge's too — an end or a deck tile). Two cases, one rule:
    /// </para>
    /// <list type="bullet">
    /// <item><b>Standing exactly on one end</b>: the leg runs to the other end, exactly, where the route reaches its
    /// tile — the segment between the two points IS the deck (<see cref="Bridge.TilesUnder"/>), so
    /// <c>LineOfSight.Clear</c> holds for it by construction; it is asked anyway, and a refusal (a fence laid
    /// across an abutment, say) keeps today's leg.</item>
    /// <item><b>Otherwise</b>: the leg runs to the end the route passed last — the point, not its tile's centre — so the
    /// walker stands exactly on the end and plans again from there, where the first case applies.</item>
    /// </list>
    /// <para>
    /// ⭐ <b>The ends are the LANDINGS</b> (D1009, <see cref="SimWorld.LandingsOf"/>): the end points themselves on a bridge
    /// whose end tiles meet the water, otherwise where its line leaves the bank — and on such a bridge two more cases: a walker
    /// in a landing's tile steps to its point, and one re-planning over the water walks to the landing the route reaches next.
    /// </para>
    /// <para>
    /// A re-plan from mid-deck fits neither and keeps today's behaviour. <c>WalkedOver</c> and clock B read
    /// <paramref name="furthest"/> unchanged; the deck still takes no wear; <c>CrossedOnto</c> still fires once, at the
    /// step from land onto the deck. Once per leg, never per tick; <see cref="SimWorld.BridgeAt"/> walks a few bridges'
    /// dozen tiles.
    /// </para>
    /// </remarks>
    private static Point? AimAlongTheDeck(
        SimWorld world, Villager villager, IReadOnlyList<GridPos> route, int blockedAt,
        IReadOnlyList<GridPos> leaving, IReadOnlyList<GridPos> arriving, ref int furthest)
    {
        if (blockedAt < 1
            || world.BridgeAt(route[blockedAt]) is not Bridge bridge
            || !bridge.Holds(route[blockedAt - 1]))
        {
            return null;
        }

        // ⭐ THE ENDS ARE THE LANDINGS (D1009): where the line leaves the bank, which is the end point itself unless the bridge
        // was dragged past its banks — Joe's Ashbourne stone bridge holds two dry tiles inland of the water at each end, walkers
        // came onto those from beside them, passed neither end point, and this aim never fired.
        (Point nearEnd, Point farEnd) = world.LandingsOf(bridge);
        GridPos nearTile = nearEnd.ToTile();
        GridPos farTile = farEnd.ToTile();

        // On one end exactly: straight to the other, where the route reaches it.
        Point? across = villager.Position == nearEnd ? farEnd
            : villager.Position == farEnd ? nearEnd
            : null;
        if (across is Point otherEnd)
        {
            GridPos otherTile = otherEnd.ToTile();
            for (int k = blockedAt; k < route.Count; k++)
            {
                if (route[k] == otherTile)
                {
                    if (!LineOfSight.Clear(world.Map, world, villager.Position, otherEnd, leaving, arriving))
                    {
                        return null;
                    }

                    furthest = k;
                    return otherEnd;
                }
            }

            return null;
        }

        // Otherwise to the end the route passed last — exactly, so the next plan starts on it.
        for (int j = blockedAt - 1; j >= 0; j--)
        {
            if (route[j] == nearTile || route[j] == farTile)
            {
                Point end = route[j] == nearTile ? nearEnd : farEnd;
                if (!LineOfSight.Clear(world.Map, world, villager.Position, end, leaving, arriving))
                {
                    return null;
                }

                furthest = j;
                return end;
            }
        }

        // ⭐ D1009, for a bridge dragged past its banks only (its landings are not its ends): a walker standing in a landing's
        // tile but not on its point — the last leg off the bank ended at the tile's centre — steps to the point first; and one
        // re-planning over the water walks to the landing the route reaches next, on the line, rather than tile by tile.
        if ((nearEnd, farEnd) == (bridge.Near, bridge.Far))
        {
            return null;
        }

        if (villager.Tile == nearTile || villager.Tile == farTile)
        {
            Point end = villager.Tile == nearTile ? nearEnd : farEnd;
            if (!LineOfSight.Clear(world.Map, world, villager.Position, end, leaving, arriving))
            {
                return null;
            }

            furthest = 0;
            return end;
        }

        if (world.Map.TerrainAt(villager.Tile) == Terrain.Water && bridge.Holds(villager.Tile))
        {
            for (int k = blockedAt; k < route.Count; k++)
            {
                if (route[k] == nearTile || route[k] == farTile)
                {
                    Point end = route[k] == nearTile ? nearEnd : farEnd;
                    if (!LineOfSight.Clear(world.Map, world, villager.Position, end, leaving, arriving))
                    {
                        return null;
                    }

                    furthest = k;
                    return end;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Whether this route tile is water under a finished bridge whose landings are not its two ends (D1009) — where a clear line
    /// to the tile's centre is still not the deck's line. O(1) off every deck; a few dozen held tiles on one.
    /// </summary>
    private static bool OverTheWaterPastItsBanks(SimWorld world, GridPos tile) =>
        world.DeckOn(tile) != 0
        && world.Map.TerrainAt(tile) == Terrain.Water
        && world.BridgeAt(tile) is Bridge bridge
        && world.LandingsOf(bridge) != (bridge.Near, bridge.Far);

    /// <summary>
    /// What a leg's route tiles cost to enter, summed to <paramref name="furthest"/>, and how many of them are grass —
    /// the price clock B charges (D361, D463).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>A FAILING DECK SLOWS THE WALK, NOT THE ROUTE</b> (`building-condition.md §4.4`, D546 call 6, D555). The deck
    /// byte is already the dial's maximum, so the slow is charged here, on the leg's ticks: nobody re-routes round a
    /// bridge they can still cross, and the walker is visibly slower on it. Grass is counted before the slow, so a
    /// slowed deck is not mistaken for grass by the lane rule.
    /// </para>
    /// <para>
    /// ⭐ <b>AND A HANDCART IS SLOW ON GRASS, QUICK ON THE PATH</b> (`handcart.md §6`, Slice H; Joe, D672 call 5) — the
    /// same shape one cause over: with <paramref name="pushing"/> a grass tile (one the field charges full price for)
    /// costs <c>cart_off_path_slow_percent</c> of its ticks, a worn or packed tile what it always did. The route is the
    /// walker's route; the cost field stays one (`DESIGN.md §2.6`, CLAUDE.md: never two).
    /// </para>
    /// </remarks>
    internal static (int Walked, int Grass) WalkedOver(SimWorld world, IReadOnlyList<GridPos> route, int furthest, bool pushing = false)
    {
        int walked = 0;
        int grass = 0;
        for (int i = 0; i <= furthest; i++)
        {
            int cost = world.TravelCost.CostToEnter(route[i]);
            bool onGrass = world.TravelCost.IsUnworn(route[i]);
            grass += onGrass ? 1 : 0;
            if (world.DeckIsSlow(route[i]))
            {
                cost = cost * world.Config.FailingDeckSlowPercent / 100;
            }

            if (pushing && onGrass)
            {
                cost = cost * world.Config.CartOffPathSlowPercent / 100;
            }

            walked += cost;
        }

        return (walked, grass);
    }

    /// <summary>
    /// How many of the tiles a straight walk from <paramref name="from"/> to <paramref name="to"/>
    /// would tread are grass — the footprints <c>Travel</c> leaves (D414; D424).
    /// </summary>
    /// <remarks>
    /// ⚠️ The footprints, not the tiles the line touches: <see cref="LineOfSight.TilesCrossed"/> is
    /// conservative at corners and lists both tiles beside every corner a diagonal passes through,
    /// so a 45° walk "crosses" three tiles a step and would lose to its own staircase on bare grass.
    /// <see cref="LineOfSight.Footprints"/> steps through a corner diagonally — and since D424 it is
    /// what <c>Travel</c> treads, so this counts exactly the grass a walk would wear (it sampled one
    /// point a step until then, which undercounted a chord and flattered a shortcut). A generic line
    /// enters |dx| + |dy| tiles, the staircase route's own count, so on bare grass a straight walk
    /// still never loses to the route it replaces. Grass is what the cost field charges full price
    /// for, so a paved road later counts as off the grass for free. Once per candidate waypoint per
    /// leg, never per tick.
    /// </remarks>
    internal static int GrassUnder(SimWorld world, Point from, Point to)
    {
        int grass = 0;
        LineOfSight.Footprints(from, to, tile =>
        {
            if (world.TravelCost.IsUnworn(tile))
            {
                grass++;
            }
        });

        return grass;
    }

    /// <summary>
    /// The tile of the building being left that a route's first step goes out from — beside it,
    /// with no wall between (D404) — or null if none is.
    /// </summary>
    private static GridPos? ExitToward(SimWorld world, IReadOnlyList<GridPos> leaving, GridPos firstStep)
    {
        // ⭐ Out of a doored building by its door (D623): the door tile, and only toward the doorstep.
        if (leaving.Count > 0 && world.DoorCovering(leaving[0]) is Door door)
        {
            return firstStep == door.Doorstep ? door.Tile : null;
        }

        for (int i = 0; i < leaving.Count; i++)
        {
            GridPos tile = leaving[i];
            byte crossing = ZoneMap.EdgeBit(firstStep.X - tile.X, firstStep.Y - tile.Y);
            if (crossing != 0 && (world.WallsOn(tile) & crossing) == 0)
            {
                return tile;
            }
        }

        return null;
    }

    /// <summary>
    /// Where along a leg <paramref name="walked"/> of its <paramref name="ticks"/> lands.
    /// </summary>
    /// <remarks>
    /// <c>from + (to − from) × walked ⁄ ticks</c>, the ratio taken ONCE over the raw difference
    /// (the first draft of D356 multiplied by a ratio and put every villager 2⁻³² off centre), in
    /// <see cref="Int128"/> because a raw distance times a raw tick count does not fit a long, and
    /// floored rather than truncated so a negative delta rounds the way a positive one does (D317's
    /// rule for `Fixed`). Only ever asked mid-leg: the tick that finishes a leg puts the villager on
    /// <see cref="Villager.LegTo"/> outright.
    /// </remarks>
    private static Point AlongTheLeg(Point from, Point to, Fixed walked, Fixed ticks)
    {
        return new Point(
            Fixed.FromRawBits(from.X.RawBits + Share(to.X.RawBits - from.X.RawBits)),
            Fixed.FromRawBits(from.Y.RawBits + Share(to.Y.RawBits - from.Y.RawBits)));

        long Share(long delta)
        {
            Int128 scaled = (Int128)delta * walked.RawBits;
            Int128 quotient = scaled / ticks.RawBits;
            return (long)(scaled % ticks.RawBits != 0 && scaled < 0 ? quotient - 1 : quotient);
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

    /// <summary>Take one armful out of a store being cleared, whatever it happens to hold.</summary>
    /// <remarks>
    /// <b>⭐ IN GOOD ORDER, NOT BY WHAT IS MOST PLENTIFUL</b> — the goods catalogue's own order, so
    /// two runs of one seed empty a store in the same sequence. *An errand whose choice depends on
    /// iteration order is a determinism bug waiting for a second good.*
    /// </remarks>
    private static void TakeALoadOutOf(SimWorld world, Villager villager, StoreBuilding store)
    {
        int room = SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity);

        for (int g = 0; g < world.GoodsCatalog.Count && room > 0; g++)
        {
            var goods = (Goods)g;
            int there = store.Store[goods];
            if (there <= 0)
            {
                continue;
            }

            int took = there < room ? there : room;
            if (store.Store.TryTake(goods, took))
            {
                villager.Carried.Add(goods, took);
                room -= took;
            }
        }
    }

    private static void CollectFromStore(SimWorld world, Villager villager)
    {
        Household household = world.HouseKeptBy(villager);
        SimConfig config = world.Config;

        // ⭐ THE CART IS WHAT A CART BUYS (`handcart.md §5`, Slice H): with the household's handcart in their hands the trip
        // carries `cart_armfuls` armfuls — D668's shopping walk was consumption ÷ armful, and this is the one term the
        // village could change. `carry_capacity` is untouched (D537); the arms are still the arms.
        int load = SchoolGives.Load(config, villager, config.CarryCapacity) * (PushingTheHouseholdsCart(villager) ? config.CartArmfuls : 1);

        // Whatever store they are actually standing at, rather than a plan made
        // before they set off — the village may have changed while they walked.
        StoreBuilding? target = null;
        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            if (world.StoreBuildings[i].Tile == villager.Tile)
            {
                target = world.StoreBuildings[i];
            }
        }

        if (target is null)
        {
            return;
        }

        // WHAT THEY CAME FOR AND WHAT THIS PLACE HAS — not what kind of building it is.
        //
        // This used to read "granary? take food; anything else? take firewood", which
        // was right while only a granary held food. The market holds both (D14), and
        // PlanFetch sends people to the NEAREST store with what they need — so a
        // household nearer the market than the granary walked over for food and came
        // home with firewood, every time, and starved with the granary full. Joe
        // watched it happen: "people seem to not be able to find anything to eat."
        //
        // Food first where both are short, for the same reason PlanFetch prefers it:
        // hunger kills in six days and an unheated house in twenty-five (D45).
        //
        // ⛔⭐ BUT FIRST IS NOT INSTEAD OF, AND CONFLATING THE TWO COST A WHOLE TRIP IN THREE.
        // This used to `return` the moment it had taken any food, so a villager who filled
        // fifteen of their forty carrying food walked home with a free hand and came straight
        // back for two firewood. **Found in Joe's audit trail, in the jitter he reported
        // twice:** Otto fetching 40 food, then 25 food, then 2 firewood from a store one tile
        // from his door — six ticks of a man visibly bouncing between two squares.
        //
        // Priority and exclusivity are different rules and only one of them was wanted. That is
        // D142's shape exactly — a rule that reached some of its call sites — and the fix is
        // the same: both halves in one place, with the second reading what the first left.
        //
        // ⚠️ AND NO MORE FOOD THAN THE LARDER HAS ROOM FOR (D422) — firewood has read the walls
        // since D407 and food did not, so an armful bigger than the room was carried home and
        // walked back to storage.
        //
        // ⚠️ AND A LOAD A HOUSEMATE IS CARRYING HOME IS ALREADY IN THE LARDER, FOR THIS SUM (D422).
        int foodShort = world.TargetFoodFor(household) - HeldOnceHome(world, household, villager, world.FoodIn);
        int foodRoom = household.Stockpile.FreeSpace
            - InHousematesArms(world, household, villager, load => world.FoodIn(load) + load.Firewood);
        int foodTaken = world.MoveFood(target.Store, villager.Carried, Smallest(foodShort, load, foodRoom));
        load -= foodTaken;

        // ⭐⭐ A TOP-UP ENDS WITH THE TRIP THAT FILLS THE LARDER (D422, Joe's loop). This trip
        // carries all the larder was short of — or all it has room for — so the run of trips is
        // over, here at the counter, not when the load lands. D372 cleared the flag only at
        // target, and a trip sized to the shortfall never gets there: the family eats while it is
        // carried home, lands a meal or two short, and that is worth another trip — one household
        // made 54 of them to close 116, bringing in about what it ate on the way. The next run
        // starts where the first did, at half a larder.
        if (foodTaken >= foodShort || foodTaken >= foodRoom)
        {
            household.ToppingUpFood = false;
        }

        // ⭐ THE LONG WALK IS COUNTED HERE, AT THE COUNTER (W14, `market-stand.md §5.4`) — once a collection, never per tick.
        if (foodTaken > 0)
        {
            world.WalkedToShop(household, villager, target);
        }

        // ⚠️ A FREE HAND, NOT A FREE TRIP. If food took the whole armful there is nothing left
        // to carry and this does nothing — the second trip is then carry capacity doing its
        // job (D32), which is the inequality distant households are supposed to feel, and not
        // something to optimise away.
        if (load <= 0)
        {
            return;
        }

        int firewoodShort = world.FirewoodWantedFor(household)
            - HeldOnceHome(world, household, villager, larder => larder.Firewood);

        // ⚠️ NO MORE THAN THE LARDER HAS ROOM FOR (D407). A larder's walls are shared by food and
        // firewood (D399), and a fetch took what the hearth wanted whether or not it would fit once
        // this trip's food was in — the rest stayed in the carrier's arms (D399's rule, nothing
        // destroyed), went foraging with them, and was set down at the granary, which takes no
        // firewood. Found by `AVillageWithRoomNeverSetsAnythingDown` once homes fetched firewood in
        // earnest (the last logs burn now).
        int room = foodRoom - foodTaken;
        int firewood = Smallest(firewoodShort, load, Smallest(target.Store.Firewood, room, room));
        if (firewood > 0 && target.Store.TryTake(Goods.Firewood, firewood))
        {
            villager.Carried.Receive(Goods.Firewood, firewood);
            if (foodTaken == 0)
            {
                world.WalkedToShop(household, villager, target);
            }
        }

        // The same end for the hearth's run (D422): all it was short of, or all there was room for.
        if (firewood >= firewoodShort || firewood >= room)
        {
            household.ToppingUpFirewood = false;
        }
    }


    /// <summary>
    /// Where a household shops: <b>the nearest market holding what they want, unless a storehouse
    /// holding it is nearer by more than <see cref="SimConfig.MarketDetourTicks"/>; a storehouse
    /// also when no market is reachable or none holds it</b> (D372, Joe; <i>nearby</i> given its
    /// number D670–D671).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe: *"villagers should be going to the market and the marketer replenishes their market
    /// from the granary. the villagers should only go to the granary if there is no market nearby
    /// or the market doesnt have any food."* Nearest-of-any-store was §14.5's rule since D14, and
    /// with the granary beside the homes the market never won a trip — his *"bum rushing the
    /// granary"*. Two passes in one loop: a market beats any storehouse; among markets, or among
    /// storehouses, the nearest wins; unreachable never.
    /// </para>
    /// <para>
    /// ⭐ <b><i>Nearby</i> was built as <i>reachable</i>, and D668 measured a fifth of every adult's
    /// ticks as the shopping.</b> D670's sweep of ten of Joe's villages found two kinds of gap: a
    /// market standing beside the granary, 3–4 ticks further for most homes (D372's own layout —
    /// that market must keep winning), and a second granary built out among the homes, 5–17 ticks
    /// nearer for a few. So the margin: a stocked market still beats a storehouse up to
    /// <see cref="SimConfig.MarketDetourTicks"/> one-way ticks further (4), and beyond that the
    /// nearer storehouse wins. ⚠️ Not a fence (D201) — nobody is refused a walk; the margin only
    /// picks between two shops that both hold the good. 0 is nearest-first; a very large number
    /// is D372 as first built. The scrap tier below is untouched by it.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>A SCRAP AT THE COUNTER IS NOT A STOCKED COUNTER.</b> A market "holding the good" is
    /// one holding <paramref name="aTripsWorth"/> of it — the shortfall, up to an armful — while a
    /// storehouse counts with a single unit, as it always did. Written as "any at all" this
    /// captured every trip for the three fish the last fetch left behind, and in a village living
    /// on the edge the granary's last armful was for ever in the marketer's arms on its way to a
    /// counter households then emptied a scrap at a time: the no-seam founding read 11 people
    /// against its control's 28 (`AFoundingThatPaintsNoSeamStillLives`), 23 against 31 with this.
    /// </para>
    /// <para>
    /// ⛔ <c>holding</c> is the caller's predicate because *"holds food"* is not
    /// *"holds produce"*: a granary holding nothing but fish <b>was not a source</b> once, so the
    /// errand never fired and the larders ran down in silence beside it (<see cref="FoodItWillGiveUp"/>).
    /// </para>
    /// </remarks>
    /// <summary>
    /// ⭐ Where a household fetches food from, from <paramref name="from"/>, for a trip of <paramref name="aTripsWorth"/> —
    /// the one rule the shopper walks by and the home card says (D744, `phase-5-exit-gate.md §4`), so the two never disagree.
    /// </summary>
    internal static StoreBuilding? FoodShopFrom(SimWorld world, GridPos from, int aTripsWorth) =>
        NearestShopHolding(world, from, aTripsWorth, (store, atLeast) => FoodItWillGiveUp(world, store) >= atLeast);

    private static StoreBuilding? NearestShopHolding(
        SimWorld world, GridPos from, int aTripsWorth, Func<StoreBuilding, int, bool> holding)
    {
        // Three answers, in order: a market stocked for the trip; a storehouse with any at all; a
        // market with a scrap — the last so that a village whose only food is thirty fish at the
        // counter still eats them (the scrap rule alone read eight guards red for exactly that).
        // Between the first two, the margin (D671): a storehouse STOCKED FOR THE TRIP and nearer by
        // more than market_detour_ticks takes the trip from a stocked market. ⛔ Stocked, not "any at
        // all": written against `storehouse` the first time, a granary out among the homes holding
        // three fish took every trip from a full market four ticks further, and the five-valley
        // ledger lost two people to it — D372's scrap at the counter, moved to the granary.
        StoreBuilding? stockedMarket = null, storehouse = null, stockedStorehouse = null, scrapMarket = null;
        int stockedMarketCost = int.MaxValue, storehouseCost = int.MaxValue, stockedStorehouseCost = int.MaxValue,
            scrapMarketCost = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (!holding(store, 1))
            {
                continue;
            }

            int cost = world.TravelCost.TicksBetween(from, store.Tile);
            if (cost == TravelCostField.Unreachable)
            {
                continue;
            }

            if (store.Kind != StoreKind.Market)
            {
                Take(ref storehouse, ref storehouseCost);
                if (holding(store, aTripsWorth))
                {
                    Take(ref stockedStorehouse, ref stockedStorehouseCost);
                }
            }
            else if (holding(store, aTripsWorth))
            {
                Take(ref stockedMarket, ref stockedMarketCost);
            }
            else
            {
                Take(ref scrapMarket, ref scrapMarketCost);
            }

            void Take(ref StoreBuilding? best, ref int bestCost)
            {
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = store;
                }
            }
        }

        if (stockedMarket != null && stockedStorehouse != null
            && stockedMarketCost > stockedStorehouseCost + world.Config.MarketDetourTicks)
        {
            return stockedStorehouse;
        }

        return stockedMarket ?? storehouse ?? scrapMarket;
    }

    /// <summary>How much food this store is holding that it would actually hand over.</summary>
    private static int FoodItWillGiveUp(SimWorld world, StoreBuilding store)
    {
        IReadOnlyList<Goods> edible = world.GoodsCatalog.EdibleGoods;
        int food = 0;

        for (int i = 0; i < edible.Count; i++)
        {
            if (store.Gives(edible[i]))
            {
                food += store.Store[edible[i]];
            }
        }

        return food;
    }

    private static int Smallest(int a, int b, int c)
    {
        int smallest = a < b ? a : b;
        return smallest < c ? smallest : c;
    }

    /// <summary>
    /// Put down whatever they are carrying, into their own household's store —
    /// <b>except logs</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Logs are never household goods, and letting them become so is a leak that
    /// cannot drain.</b> A house is paid for by the whole village out of a warehouse (D25),
    /// and goods live in buildings (D30) — so `TryTakeBuildingTimber`, the woodcutter
    /// and every builder all read warehouses. Nothing anywhere reads
    /// <c>Household.Stockpile.Logs</c> except the state hash. A log that reaches a
    /// larder is dead for the rest of the run.
    /// </para>
    /// <para>
    /// <b>Measured, because it was killing villages.</b> A villager arrives home still
    /// holding timber whenever a trip is interrupted — the season turns, the yearly
    /// reshuffle takes their job, they stop to eat. Those armfuls accumulated: 240 logs
    /// frozen in two houses for twenty years while a construction site wanted 28 and a
    /// waiting couple wanted 30. Nobody starved and nobody froze; the village simply
    /// could not build, so no new household ever formed and it aged out with a full
    /// granary. This is D25's bug returning by a different road, and D30 was supposed
    /// to have closed it.
    /// </para>
    /// <para>
    /// So the timber stays in their arms and <see cref="ArriveAt"/> turns them round
    /// toward a warehouse. Keeping it on the villager rather than teleporting it is the
    /// point: goods move only by trips people make.
    /// </para>
    /// </remarks>
    private static void UnloadAtHome(SimWorld world, Villager villager)
    {
        if (!villager.IsCarrying)
        {
            return;
        }

        Stockpile larder = world.HouseKeptBy(villager).Stockpile;

        // Received, not produced — the lifetime counters mean "this household made
        // this much", and a fetch is goods changing hands (see Stockpile.Receive).
        // Food carried straight back from a gather IS production, though, so that
        // one is added rather than received.
        // ⛔⛔ TAKE ONLY WHAT THE LARDER ACTUALLY TOOK (D399). A larder has walls now, and this
        // line put the whole armful in and emptied the arms regardless — which with a cap
        // **destroys food**, the one thing `FoodConservationTests` exists to catch. What will not
        // fit stays in their hands; the caller turns anyone still holding something toward a store.
        villager.Carried.TryTake(Goods.Firewood, larder.Receive(Goods.Firewood, villager.CarriedFirewood));

        // ⛔ EVERY EDIBLE, NOT `Goods.Produce` — AND THE COMMENT BELOW IS WHY THIS WAS MISSED.
        // *"Everything else stays in their arms"* is the right rule for a log and the wrong
        // one for a fish, and it read as correct because the sentence is about TIMBER. So a
        // villager fetched fish from the granary, walked home, and **stood in the doorway
        // holding it** — the last link in the chain Joe spotted from the other end: *"I don't
        // see any fish in any home larders."*
        IReadOnlyList<Goods> edible = world.GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            int carried = villager.Carried[edible[i]];
            if (carried > 0)
            {
                villager.Carried.TryTake(edible[i], larder.Add(edible[i], carried));
            }
        }

        // ⭐ EVERYTHING ELSE STAYS IN THEIR ARMS, WHICH IS THE RULE THIS ALWAYS HELD FOR
        // TIMBER (D211). A larder is what a household eats and burns; a log in one is a log
        // nobody can spend, and so is a block of stone. The caller turns anyone still holding
        // something round toward a store.
        //
        // The degenerate case, handled rather than assumed away: a village with nowhere at all
        // to put a good has nowhere to send them, and sending them to a store that does not
        // exist would throw. Put it down and say so loudly — never silently (METHODOLOGY §4).
        for (int g = 0; g < villager.Carried.Slots; g++)
        {
            var goods = (Goods)g;
            int held = villager.Carried[goods];
            // ⛔ Nor a remedy (D961, D959's trap): it has a shelf, and `TryFetchARemedy` takes it home to a patient or back there.
            if (held == 0 || AnywhereToPut(world, goods) || goods == Goods.Remedy)
            {
                continue;
            }

            world.Log(
                LogLevel.Warn,
                "goods",
                $"{villager.Name} came home with {held} {world.GoodsCatalog.NameOf(goods)} and "
                + "the village has nowhere to put them, so they are stranded in the larder "
                + "where nothing can spend them. Build a stockpile or a warehouse.");

            villager.Carried.TryTake(goods, larder.Receive(goods, held));
        }
    }

    /// <summary>
    /// What a harvester could not carry away stays on the tile rather than ceasing to exist.
    /// </summary>
    /// <remarks>
    /// <para>
    /// D133. Called from both felling paths, which had drifted into two copies of the same
    /// arithmetic and the same leak. Goods move only by trips people make (D96) — so the
    /// remainder is set down where it fell, and the tidy-ground errand brings it in.
    /// </para>
    /// <para>
    /// <b>⭐ IT TAKES THE GOOD NOW RATHER THAN ASSUMING TIMBER (D211).</b> Both callers had
    /// already asked <c>world.Harvest</c> what the tile yields and then thrown the answer away
    /// unless it was <see cref="Goods.Logs"/> — which is precisely how a stone seam came to be
    /// spent for nothing.
    /// </para>
    /// </remarks>
    private static void LeaveTheRestOnTheGround(
        SimWorld world, GridPos where, Goods goods, int amount)
    {
        if (amount > 0)
        {
            world.SetDown(where, goods, amount);
        }
    }

    /// <summary>Is there anywhere in the village at all that will take this good?</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ IT ASKS WHAT IT NEEDS TO KNOW, WHICH IS NOT "IS THERE A WAREHOUSE" (D132).</b> This was
    /// <c>AnyShedStanding</c> and it compared <c>Kind == StoreKind.Warehouse</c> — so a village with
    /// a <b>storage pile and no warehouse</b> was told it had nowhere to put timber, and every
    /// interrupted trip emptied its armful into a larder where nothing can spend it. **A pile
    /// takes anything**; it is the one store that does.
    /// </para>
    /// <para>
    /// <b>Joe caught it in his own game:</b> <i>"even with no one cutting wood, and laborers
    /// clearing forest, I can barely get enough logs. Nothing extra is being built."</i> His
    /// village held <b>31 logs in store and 50 in the Thatcher household's larder</b> — more
    /// timber in one family's house than in the whole settlement — while the woodcutter sat
    /// idle for want of the six logs a batch needs. The felling was fine and the hauling was
    /// fine. This is the leak, and it is precisely the failure the comment above already
    /// describes ("240 logs frozen in two houses for twenty years"), returning through a
    /// predicate rather than through the code it guards.
    /// </para>
    /// <para>
    /// <c>Accepts</c> is the question every other timber path already asks —
    /// <see cref="SimWorld.LogsInWarehouses"/> counts by it, <c>HaulOrSetDown</c> falls back to it
    /// (D76). This one place asked by name instead, and needed telling about each new kind of
    /// store. Asking "what will take this?" needs telling about none of them.
    /// </para>
    /// <para>
    /// <b>⭐ And it takes the good now rather than naming timber (D211)</b>, for the same reason
    /// one paragraph up: a villager can come home holding stone, and <c>Goods.Logs</c> would
    /// have answered a question nobody asked.
    /// </para>
    /// </remarks>
    private static bool AnywhereToPut(SimWorld world, Goods goods)
    {
        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            if (world.StoreBuildings[i].Accepts(goods))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A marketer picks up their armful — from a storehouse for the counter, from a producer's
    /// buffer for storage, or from a home with nobody left in it.
    /// </summary>
    /// <remarks>
    /// <b>What the load is for is derived from where they are standing</b>, so there is no flag
    /// on the villager that could be set and not cleared (D47's rule about bookkeeping state).
    /// A store building is uniquely the restock leg; a workplace is uniquely a buffer; a house is
    /// uniquely a stranded larder (D372 — the household legs that once shared these branches are
    /// gone).
    /// </remarks>
    private static void LoadForTheRound(SimWorld world, Villager villager)
    {
        // The cart's load out of a buffer or a dead larder (`handcart.md §13.3`), the counter's rule.
        int load = SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity) * (villager.CartForTheWorks ? world.Config.CartArmfuls : 1);

        // Standing at a storehouse: the counter's own load (§14.8, D197).
        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (store.Tile == villager.Tile)
            {
                LoadForTheMarket(world, villager, store);
                return;
            }
        }

        // ⭐ OR STANDING AT A WORKPLACE WHOSE BUFFER THEY CAME FOR (§3.2a, D171).
        //
        // ⛔ THIS IS THE HALF THAT WOULD HAVE BEEN MISSED, AND D144 IS THE RECORD OF MISSING
        // IT. *"A control tested at its predicate and never at its deposit is a control nobody
        // has tested."* Where it goes is the existing path and deliberately not a new one:
        // falling out of this method carrying something ends in `HaulingToStore` →
        // `HaulOrSetDown` → the nearest storage with room (D370). A second store-finding rule
        // here would be D145's *two ways to do the thing*.
        //
        // ⛔⛔ WHATEVER IS EDIBLE, NOT `Goods.Produce`: a hut holding three hundred fish was once
        // asked for produce, and the marketer went home empty-handed for ever.
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            Workplace workplace = world.Workplaces[i];
            if (workplace.IsSite || workplace.Tile != villager.Tile)
            {
                continue;
            }

            // ⭐ The good that sent the marketer (D664): a food, or the hides — one kind of store per armful (D420).
            TakeTheArmfulThatSentThem(world, villager, workplace, load);
            break;
        }

        // Otherwise they are standing at a home, collecting what it does not need —
        // the direction that unsticks a dead family's larder (spec §14.3).
        for (int i = 0; i < world.Households.Count; i++)
        {
            Household household = world.Households[i];
            if (household.HomeTile != villager.Tile)
            {
                continue;
            }

            // Only ever from a house with nobody in it — see PlanMarketErrand for the
            // village this killed when it also took "surplus" from living families.
            if (world.LivingMembersOf(household) > 0)
            {
                break;
            }

            // Everything, because there is nobody left to keep any of it for.
            int food = world.MoveFood(household.Stockpile, villager.Carried, load);

            int fuel = Smallest(household.Stockpile.Firewood, load - food, household.Stockpile.Firewood);
            if (fuel > 0 && household.Stockpile.TryTake(Goods.Firewood, fuel))
            {
                villager.Carried.Receive(Goods.Firewood, fuel);
            }

            break;
        }

        // Empty-handed after all — whatever was here has gone. Reconsider next tick
        // rather than standing about; the errand is stale, not the job.
        villager.State = villager.IsCarrying
            ? VillagerState.HaulingToStore
            : VillagerState.Idle;
    }

    private static void ArriveAt(SimWorld world, Villager villager, VillagerState onArrival)
    {
        if (onArrival == VillagerState.Gathering)
        {
            BeginGathering(world, villager, world.Config);
            return;
        }

        if (ArriveOnTheHerbalistsErrand(world, villager, onArrival) || ArriveOnTheFetch(world, villager, onArrival))
        {
            return;
        }

        if (ArriveToKeepTheHerd(world, villager, onArrival))
        {
            return;
        }

        if (ArriveToTrade(world, villager, onArrival))
        {
            return;
        }

        // ⚠️ A CAST HAS TO BE STARTED THE SAME WAY A GATHER IS. Arriving in the `Fishing` state
        // is not fishing — without a duration the villager stands on the bank holding the state
        // and `CompleteAction` is never reached, which is exactly what shipped.
        if (onArrival == VillagerState.Fishing)
        {
            villager.State = VillagerState.Fishing;
            villager.ActionTicksRemaining =
                world.BeginWork(villager, JobKind.Fisher, world.Config.FishTicks);
            return;
        }

        // ⚠⚠ AND A HUNT THE SAME WAY. Arriving in the `Hunting` state is not hunting — without
        // a duration the villager stands in the lodge holding the state and `CompleteAction` is
        // never reached. **That is precisely what shipped for the fishery (D279)**, and it is
        // written out here rather than trusted to be remembered.
        if (onArrival == VillagerState.Hunting)
        {
            BeginHunting(world, villager);
            return;
        }

        if (onArrival == VillagerState.HaulingToStore)
        {
            // The load goes into the building, and only then does it exist anywhere
            // the village can spend it. This is the moment goods stopped teleporting.
            //
            // ⭐ WHAT FITS GOES IN AND THE REMAINDER GOES DOWN (D96). Add returns what it
            // actually took — its own remarks say so and say it must not be ignored — and
            // this zeroed the arms regardless, so a load that arrived at a full store was
            // destroyed. RaiseTheBuilding one screen up gets it right and says why:
            // "never dropped, per the conservation rule".
            // ⚠️ AND EACH GOOD IS ASKED ABOUT SEPARATELY (D144). `StoreForTheLoad` chooses on
            // the ONE good it treats as the load — food, else logs, else firewood — so a
            // villager carrying two things walked to a store picked for the first and emptied
            // both arms into it. `Stockpile` is a dumb container and knows nothing of the
            // player's filter, so a pile set to logs-only took the firewood in the other arm.
            // Whatever the destination will not have goes down where they stand, one line
            // below, which is D96's rule already sitting here.
            StoreBuilding? unloadedAt = StoreForTheLoad(world, villager);
            if (unloadedAt is StoreBuilding destination)
            {
                Stockpile store = destination.Store;

                // ⭐ AND IT IS A LOOP OVER THE CATALOGUE NOW, NOT THREE NAMED GOODS (D211). The
                // shape below is D144's — each good asked about separately, because the
                // destination was chosen for one of them and a store the player has filtered
                // may refuse the other. What is new is that the loop covers every good the run
                // has, so a load of stone is put down here rather than carried for ever.
                for (int g = 0; g < villager.Carried.Slots; g++)
                {
                    var goods = (Goods)g;
                    if (villager.Carried[goods] > 0 && destination.Accepts(goods))
                    {
                        // Through the building, not the stockpile: a mixed store keeps half its
                        // room for food (D361), and the planner that chose it asked the same door.
                        villager.Carried.TryTake(goods, destination.Put(goods, villager.Carried[goods]));
                    }
                }
            }

            // ⭐ AND THE REST TO A STORE THAT TAKES IT, BEFORE THE GROUND (D407). A mixed armful was
            // sent to the store for its first good — food to the granary — and whatever that store
            // refused was set down at its door, with a warehouse that would take it standing
            // empty: Agnes set three firewood beside the granary. Walked on when another store has
            // room for what is left; set down only when none has (D96).
            if (villager.IsCarrying
                && StoreForTheLoad(world, villager) is StoreBuilding onward
                && !ReferenceEquals(onward, unloadedAt))
            {
                Travel(world, villager, onward.Position, VillagerState.HaulingToStore);
                return;
            }

            if (villager.IsCarrying)
            {
                SetDownWhereTheyStand(world, villager);
            }

            // ⭐⭐ A FARMER GOES BACK TO THE ROWS, NOT HOME (Joe, 2026-08-16: *"2x farmers
            // planted 20 fields in the spring, and harvested only 9 in the fall — review the
            // efficiencies with planting and harvesting"*).
            //
            // **Measured in his own audit trail, and the circuit is the whole story.** A whole
            // autumn contained exactly five reaping cycles, each of them
            // `home → field → reap → store → home → rest`. **They walked all the way home
            // between every single tile**, and the home leg does nothing at all: `Decide` runs
            // there and sends them straight back out. Five round trips is a hundred and twenty
            // ticks, so the farm brought in five tiles of the seventeen it had sown.
            //
            // ⚠️ **Scoped to the harvest deliberately, and not made a general rule.** Going home
            // between loads is D30's trip model and it is what makes distance cost something
            // for every other job; a forester who felled one tree has no reason to be at the
            // stand again this instant. **A field is different because the work is a block of
            // ground the farmer is part-way through**, and a season is the deadline — a reaper
            // who stops for the walk home after every armful is not a reaper.
            // ⭐ THE HUT'S CART BACK TO THE HUT, NOT HOME (`food-in-the-huts.md §5`, D965): the next carry begins there.
            if (villager.CartForTheWorks && villager.PushingACart && WorkplaceOf(world, villager) is { IsAHutCartOwner: true } hut)
            {
                ReturnTheHutsCart(world, villager, hut);
                return;
            }

            if (world.MayReapToday()
                && WorkplaceOf(world, villager) is { Kind: JobKind.Farmer } farm
                && world.NextFieldToWork(farm, villager.Tile) is not null)
            {
                Decide(world, villager);
                return;
            }

            // And a herdsman with the winter's hay still to cut goes back out to the pasture (D593) — ⭐ or, staying out with the
            // flock (D1065, `herd_stays_out`), back to his herd spring to autumn rather than home: on Joe's Ashbourne the walk home
            // from the far store after each haul was most of the herdsmen's autumn, and no tend is offered on it.
            if (WorkplaceOf(world, villager) is { Kind: JobKind.Herdsman } pastured
                && (world.NextPastureToCut(pastured) is not null
                    || (world.Config.HerdStaysOut && !world.Clock.IsWinter && pastured is { IsSite: false, HerdHead: > 0 })))
            {
                Decide(world, villager);
                return;
            }

            villager.State = VillagerState.TravelingHome;
            return;

        }

        if (onArrival == VillagerState.FetchingFromStore)
        {
            CollectFromStore(world, villager);
            villager.State = VillagerState.TravelingHome;
            return;
        }

        // ⭐ AN ARMFUL OUT OF THE STORE BEING CLEARED, AND THEN THE ORDINARY CARRYING RULES TAKE
        // OVER. Nothing here decides where it goes — `HaulOrSetDown` asks *"which store will have
        // this?"* on the next tick, and the emptying store refuses everything, so it cannot be the
        // answer. **The whole errand is the walk out and one armful.**
        if (onArrival == VillagerState.ClearingAStore)
        {
            if (world.StoreAt(villager.Tile) is StoreBuilding clearing && clearing.Emptying)
            {
                TakeALoadOutOf(world, villager, clearing);

                // The last armful closes the store (D413, Joe) — emptied means shut until the
                // player opens it; D389 reopened it, and it refilled before it could be moved.
                world.CloseTheEmptiedStore(clearing);
            }

            // ⛔ AND THE WALK WITH THE ARMFUL IS A HAUL (D768's own bug, fixed D771). Since D768 set
            // `ClearingAStore` for the walk out, a villager who took their armful kept that state —
            // and its continuation re-plans the walk to a store being cleared, which a full pair of
            // arms refuses, so it turned them towards home every other tick: Joe's Oakmont, Ullow
            // and Wileth stepped one tile and back all summer with 80 firewood each. The woodcut, the
            // dig and the gather set it the same way before theirs.
            villager.State = VillagerState.HaulingToStore;
            HaulOrSetDown(world, villager);
            return;
        }

        if (onArrival == VillagerState.Clearing)
        {
            // Somebody else may have taken it while this one walked, and regrowth or a
            // forester's hut can clear ground from under the paint. Not an error — go
            // and find another, or go home.
            var tile = new GridPos(villager.ErrandX, villager.ErrandY);

            // ⭐ A red mark is the destroy brush's errand (D493): anything destroyable is work —
            // a sapling too, which the harvest brush cannot take — and it costs its own ticks.
            bool destroying = world.Zones.IsDestroy(tile);
            if (destroying ? !SimWorld.IsDestroyable(world.Map.TerrainAt(tile)) : !world.HasSomethingToHarvest(tile))
            {
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                if (!TryHelpWithHarvest(world, villager))
                {
                    GoHome(world, villager);
                }

                return;
            }

            villager.State = VillagerState.Clearing;
            villager.ActionTicksRemaining = world.BeginWork(
                villager, JobKind.Forester, destroying ? world.Config.DestroyTicksPerTile : world.Config.CutTicks);
            return;
        }

        if (onArrival == VillagerState.TidyingGround)
        {
            PickUpFromTheGround(world, villager);
            return;
        }

        if (onArrival == VillagerState.ClearingABuffer)
        {
            TakeFromTheBuffer(world, villager);
            return;
        }

        if (onArrival == VillagerState.FetchingATool)
        {
            TakeATool(world, villager);
            return;
        }

        if (onArrival == VillagerState.FetchingACoat)
        {
            TakeACoat(world, villager);
            return;
        }

        if (onArrival == VillagerState.FetchingAHandcart)
        {
            TakeAHandcart(world, villager);
            return;
        }

        // On the field (D511): tend a while, then back to the steading. A tile reaped, a season
        // turned or a job lost on the way, and they turn round instead.
        if (onArrival == VillagerState.Tending)
        {
            var field = new GridPos(villager.ErrandX, villager.ErrandY);

            // ⛔ AND NOT A TEND THAT WOULD OUTLAST SUMMER (D625): one begun in its last ticks ran on into autumn —
            // `TendingIsSummerOnlyOnTheFarmsOwnSownTiles`, met once doors moved when a hand reached the field. Tending is
            // summer's work; too late to finish, they turn round as for any other reason they cannot tend.
            int leftOfTheSeason = world.Config.TicksPerSeason - (int)(world.Tick % (ulong)world.Config.TicksPerSeason);
            if (world.Clock.Season != Season.Summer
                || leftOfTheSeason <= world.Config.TendTicks
                || world.Map.TerrainAt(field) != Terrain.Sown
                || !world.RestsAtTheSteading(villager))
            {
                WalkBackFromTheField(world, villager);
                return;
            }

            villager.State = VillagerState.Tending;
            villager.ActionTicksRemaining = world.Config.TendTicks;
            return;
        }

        // At the well (D427): stand and draw, then `CompleteAction` sends them home.
        if (onArrival == VillagerState.DrawingWater)
        {
            if (world.WellCovering(new GridPos(villager.ErrandX, villager.ErrandY)) is null)
            {
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                GoHome(world, villager);
                return;
            }

            villager.State = VillagerState.DrawingWater;
            villager.ActionTicksRemaining = world.Config.WellDrawTicks;
            return;
        }

        // At the river bank (D779): the same, if the tile is still a bank.
        if (onArrival == VillagerState.DrawingAtTheRiver)
        {
            if (!world.IsBank(new GridPos(villager.ErrandX, villager.ErrandY)))
            {
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                GoHome(world, villager);
                return;
            }

            villager.State = VillagerState.DrawingAtTheRiver;
            villager.ActionTicksRemaining = world.Config.WellDrawTicks;
            return;
        }

        if (onArrival == VillagerState.Forging)
        {
            BeginForging(world, villager);
            return;
        }

        if (onArrival is VillagerState.AtSchool or VillagerState.Teaching)
        {
            BeginALesson(world, villager, onArrival);
            return;
        }

        // ⭐ THE FAMILY AT THE GRAVE (W4 step 5): a day standing there, if the cemetery still stands; then home.
        if (onArrival == VillagerState.AtTheGrave)
        {
            Workplace? cemetery = world.WorkplaceCovering(new GridPos(villager.ErrandX, villager.ErrandY));
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            if (cemetery is not { Kind: JobKind.Groundskeeper, IsSite: false })
            {
                GoHome(world, villager);
                return;
            }

            villager.LastGraveVisitTick = world.Tick;
            villager.State = VillagerState.AtTheGrave;
            villager.ActionTicksRemaining = world.Config.TicksPerDay;
            return;
        }

        // ⭐ THE CEMETERY (W4): at the dead, taken up; at the cemetery with them, the grave begun; or a day of keeping it.
        if (onArrival is VillagerState.FetchingTheDead or VillagerState.CarryingTheDead or VillagerState.KeepingTheCemetery)
        {
            ArriveOnTheCemeterysErrand(world, villager, onArrival);
            return;
        }

        // ⭐ THE TAVERN (W3): an evening begun, or the keeper's legs — at the store, the armful taken; at the tavern, put in.
        if (onArrival is VillagerState.AtTheTavern or VillagerState.FetchingAle or VillagerState.CarryingAle
            or VillagerState.KeepingTheTavern)
        {
            ArriveAtTheTavernsErrand(world, villager, onArrival);
            return;
        }

        // ⭐ THE LIBRARY (`library-borrowing.md §5.1`): paper taken, if it is still open.
        if (onArrival == VillagerState.AtTheLibrary)
        {
            ArriveAtTheLibrary(world, villager);
            return;
        }

        if (onArrival == VillagerState.WorkingABatch)
        {
            BeginBatches(world, villager);
            return;
        }

        if (onArrival is VillagerState.Quarrying or VillagerState.Mining)
        {
            BeginDigging(world, villager, onArrival);
            return;
        }

        if (onArrival == VillagerState.FetchingMaterials)
        {
            LoadMaterials(world, villager);
            return;
        }

        if (onArrival == VillagerState.Building)
        {
            RaiseTheBuilding(world, villager);
            return;
        }

        if (onArrival == VillagerState.CollectingForMarket)
        {
            LoadForTheRound(world, villager);
            return;
        }

        if (onArrival == VillagerState.StockingTheMarket)
        {
            PutItInTheMarket(world, villager);
            return;
        }

        if (onArrival == VillagerState.MakingFirewood)
        {
            BeginSplitting(world, villager);
            return;
        }

        if (onArrival is VillagerState.Sowing or VillagerState.Reaping)
        {
            ArriveInTheField(world, villager, onArrival);
            return;
        }

        if (onArrival == VillagerState.HaulingToFarm)
        {
            if (WorkplaceOf(world, villager) is { Kind: JobKind.Hunter })
            {
                PutTheCatchInTheLodge(world, villager);
            }
            else
            {
                PutTheHarvestInTheFarm(world, villager);
            }

            return;
        }

        if (onArrival == VillagerState.Cutting)
        {
            // ⭐ THE SEASON IS RE-ASKED ON ARRIVAL (D728), as the field's is (`ArriveInTheField`): a planting walk that set
            // out in autumn and arrives in winter finds the ground frozen, and does not start a stint it may not finish.
            // `SimWorld.Plant` refuses in winter anyway; this keeps the forester from standing on a tile for nothing.
            if (IsPlantingErrand(world, villager) && !SeasonRules.IsPlanting(world.Clock.Season))
            {
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                villager.State = VillagerState.Idle;
                Decide(world, villager);
                return;
            }

            villager.State = VillagerState.Cutting;

            // ⭐ PUTTING A TREE BACK COSTS MORE THAN TAKING ONE DOWN
            // (`forests-and-gathering.md`), which is the number that decides whether
            // over-clearing is a mistake or a shrug. Stated as a multiple of felling rather
            // than as a second tick count, so the two can never drift apart.
            //
            // ⚠️ AND IT IS THE ERRAND THAT COSTS THAT, NOT THE MODE (D142). This asked
            // `Mode == Plant`, which was right while the modes were exclusive and became
            // wrong the moment D137 made planting a second errand and the default: every
            // fell in the village started billing three times its own price, and nobody
            // could see it because the villager still walked to a tree and came back with
            // logs. `IsPlantingErrand` is the one place that decides, so the duration and
            // the outcome cannot disagree about which job is being done.
            villager.ActionTicksRemaining = world.BeginWork(
                villager,
                JobKind.Forester,
                IsPlantingErrand(world, villager)
                    ? VillageEconomy.PlantTicks(world.Config)
                    : world.Config.CutTicks);
            return;
        }

        // ⛔⛔ SOMEBODY WHO CAME IN TO GET WARM STAYS IN, AND THIS IS THE JITTER JOE HAS
        // WATCHED SINCE SHELTER SHIPPED (D45).
        //
        // **Found in his own audit trail, not in the suite** — the same file D154 came out of,
        // and the same shape. `TrySeekWarmth` has hysteresis on purpose: *"once they are here
        // they stay until they are properly warm, not merely until they are back under the line
        // they came in over."* **That promise was being overwritten one line later.** A villager
        // arriving at a hearth fell through to the tail of this method, and anyone still holding
        // logs was flipped straight to `HaulingToStore` and walked back out on the very next
        // tick — so they never thawed at all:
        //
        //   [t 425] Otto: hauling to a store -> going in to get warm at (-1, -1)
        //   [t 426] Otto: going in to get warm -> hauling to a store at (-1, 0)
        //   [t 437] Otto: hauling to a store -> going in to get warm at (-1, -1)
        //   [t 438] Otto: going in to get warm -> hauling to a store at (-1, 0)
        //
        // **One tick at the fire, every time, for the whole of winter.** On the map that is a
        // villager bouncing between two tiles; in the sim it is a man freezing to death beside
        // a lit hearth because his arms were full. Hattie crossed the seek-shelter line upward
        // **every two ticks for sixty ticks** in the same run.
        //
        // ⚠️ AND IT ALSO UNLOADED INTO THE WRONG LARDER. `NearestFire` returns *any* household's
        // hearth (§4.3 — a neighbour with a fire does not turn a freezing man away), while
        // `UnloadAtHome` posts to the villager's OWN household wherever they are standing. So
        // warming up at a neighbour's fire teleported an armful home. Both bugs die here,
        // because the answer to both is the same: **arriving at a fire is not arriving home.**
        if (onArrival == VillagerState.SeekingShelter)
        {
            villager.State = VillagerState.SeekingShelter;
            return;
        }

        // ⭐ BACK FROM A TEND, A WHOLE SPELL (D511). Arriving to rest otherwise lands as a spell-less
        // `Resting` that `Decide` re-asks on the next tick — and `TryTend` is asked as a rest
        // ends, so without this a farmhand would walk back and straight out again all summer.
        if (onArrival == VillagerState.Idle && villager.State == VillagerState.WalkingBackToTheSteading)
        {
            villager.State = VillagerState.Resting;
            villager.ActionTicksRemaining = world.Config.RestTicks;
            return;
        }

        // ⛔ THE STEADING IS NOT HOME (D511). `UnloadAtHome` posts to the household's larder wherever
        // they stand, so a farmhand arriving to rest at the farm must not run it — the neighbour's-
        // fire teleport (above) one building over. `RestPointFor` sends any load home, so this is
        // the guard rather than the route.
        bool atTheSteading = world.RestsAtTheSteading(villager)
            && villager.Tile == world.RestingPlaceOf(villager)
            && world.RestingPlaceOf(villager) != world.HomePlaceOf(villager);

        // Home. Anything in their arms goes into the larder — a gather brought back
        // directly, or an armful fetched from the granary.
        if (!atTheSteading)
        {
            UnloadAtHome(world, villager);

            // ⭐ Paper from the library is a letter once it is home (`library-borrowing.md §5.1`) — at their own door only.
            if (villager.CarryingPaper && villager.Tile == world.HomePlaceOf(villager))
            {
                world.WriteALetter(villager);
            }

            // ⭐ And the household's cart is parked at the door (`handcart.md §4`) — `RestPointFor` sends a pusher home,
            // never to the steading, so this is the one place a cart comes to rest. The works' cart never rests here (§13.2).
            if (PushingTheHouseholdsCart(villager))
            {
                ParkTheCart(world, villager);
            }
        }

        // Except what a larder is not for. Anyone who reaches their door still carrying
        // something turns round and walks it to a store, because a log in a larder is a log
        // nobody can ever spend — see UnloadAtHome for the twenty years this cost. It said
        // `CarriedLogs > 0`, which was the same sentence while logs were the only good that
        // could survive the unload; stone is the second (D211).
        if (villager.IsCarrying)
        {
            villager.State = VillagerState.HaulingToStore;
            return;
        }

        villager.State = onArrival == VillagerState.Idle ? VillagerState.Resting : onArrival;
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
    /// Walk to the nearest store holding a coat, when this adult has none and their hands are empty (D659,
    /// `clothing.md §3.3`) — <see cref="TryFetchATool"/>'s errand one good over, for every adult rather than a
    /// trade's hands. False when they wear one, or there is none to be had. No note: until a tailor stands that is
    /// every adult in the valley, and the card's coat line already says *no coat*.
    /// </summary>
    private static bool TryFetchACoat(SimWorld world, Villager villager)
    {
        // ⭐ From coat_from_age (D767: a child of five walks to school), not only past childhood (D659).
        if (!villager.Alive || villager.AgeYears < world.Config.CoatAge || villager.CoatDays > 0 || villager.IsCarrying)
        {
            return false;
        }

        // The warmest kind in reach they are old enough for, then the longest-lasting, then the nearest store holding it — by the
        // rows, never by name. ⭐ Cut for a grown body (W10, call 6): a child of five to eleven fetches leather.
        StoreBuilding? source = null;
        IReadOnlyList<Goods> coats = world.GoodsCatalog.CoatsBestFirst;
        for (int i = 0; i < coats.Count && source is null; i++)
        {
            if (world.WornFrom(coats[i]) <= villager.AgeYears)
            {
                source = NearestStoreHolding(world, villager.Tile, coats[i]);
            }
        }

        if (source is null)
        {
            return false;
        }

        villager.ErrandX = source.Tile.X;
        villager.ErrandY = source.Tile.Y;
        villager.State = VillagerState.FetchingACoat;
        Travel(world, villager, source.Position, VillagerState.FetchingACoat);
        return true;
    }

    /// <summary>
    /// At the store: put on the longest-lasting coat it still holds (D659). Its winters are the row's, in days of the
    /// season. Gone on the way, and they decide again bare — nothing is conjured.
    /// </summary>
    private static void TakeACoat(SimWorld world, Villager villager)
    {
        StoreBuilding? store = world.StoreAt(new GridPos(villager.ErrandX, villager.ErrandY));
        villager.ErrandX = 0;
        villager.ErrandY = 0;
        IReadOnlyList<Goods> coats = world.GoodsCatalog.CoatsBestFirst;
        for (int i = 0; store is not null && i < coats.Count; i++)
        {
            Goods kind = coats[i];
            if (world.WornFrom(kind) > villager.AgeYears || !store.Store.TryTake(kind, 1))
            {
                continue;
            }

            villager.CoatDays = world.GoodsCatalog[kind].CoatWinters * world.Config.DaysPerSeason;
            villager.CoatGood = kind;
            if (world.Logs(LogLevel.Debug))
            {
                world.Log(LogLevel.Debug, "behavior",
                    $"{villager.Name} took {world.GoodsCatalog.NameOf(kind)} from {store.Name} — {world.Clock}.");
            }

            break;
        }

        villager.State = VillagerState.Idle;
        Decide(world, villager);
    }

    /// <summary>
    /// Walk to the nearest store holding a tool, when this villager's trade wants one and their
    /// hands are empty (D391, `tools-and-the-smith.md §3.5`). False when there is nothing to fetch
    /// or nowhere to fetch it from — and then the note says so.
    /// </summary>
    private static bool TryFetchATool(SimWorld world, Villager villager, Workplace? job)
    {
        if (!villager.CanWork || villager.ToolUses > 0 || villager.IsCarrying
            || (job is not null && !world.JobsCatalog.UsesTool(job.Kind)))
        {
            return false;
        }

        // ⭐ ONCE A SMITHY STANDS (D617, Joe's call): until tools can be made, the founders' few are the trades' that feed and
        // warm the village — a laborer, and a trade whose row says it waits (the builder, the herdsman), take none.
        if ((job is null || world.JobsCatalog.ToolWaitsForTheSmithy(job.Kind)) && !world.ASmithyStands())
        {
            if (LabourQuota.ToolsOnTheShelves(world) > 0)
            {
                villager.WorkNote = "No tool yet — the founders' tools are the trades' until a smithy stands.";
            }

            return false;
        }

        // ⭐ TRADES FIRST (D617): a laborer takes a tool only past the trades' year of cover — one on the shelf for every
        // working pair of hands in a tool trade (`LabourQuota.ToolsTheTradesCanSpare`). Said only when there are tools to
        // say it about.
        if (job is null && LabourQuota.ToolsTheTradesCanSpare(world) <= 0)
        {
            if (LabourQuota.ToolsOnTheShelves(world) > 0)
            {
                villager.WorkNote = "No tool to spare — the trades come first.";
            }

            return false;
        }

        // ⭐ The best kind in reach, then the nearest store holding it (`tools-and-the-smith.md §9.2`):
        // iron before stone, because its row's numbers are higher — never by name.
        StoreBuilding? source = null;
        IReadOnlyList<Goods> tools = world.GoodsCatalog.ToolsBestFirst;
        for (int i = 0; i < tools.Count && source is null; i++)
        {
            source = NearestStoreHolding(world, villager.Tile, tools[i]);
        }

        if (source is null)
        {
            villager.WorkNote = "Working without a tool — none in any store.";
            return false;
        }

        villager.WorkNote = string.Empty;
        villager.ErrandX = source.Tile.X;
        villager.ErrandY = source.Tile.Y;
        villager.State = VillagerState.FetchingATool;
        Travel(world, villager, source.Position, VillagerState.FetchingATool);
        return true;
    }

    /// <summary>A villager asks for a tool as <c>Decide</c> would, posed directly (D617) — their job, or none for a laborer.</summary>
    internal static bool TryFetchAToolForTest(SimWorld world, Villager villager) =>
        TryFetchATool(world, villager, world.FindWorkplace(villager.WorkplaceId));

    /// <summary>A villager decides what to do next, posed directly (Slice H: where a shopper stands when they set off decides whether the cart goes too).</summary>
    internal static void DecideForTest(SimWorld world, Villager villager) => Decide(world, villager);

    /// <summary>
    /// Walk to the nearest store holding a handcart, for the household's own (`handcart.md §3`, Slice H; Joe, D672 call
    /// 1) — <see cref="TryFetchACoat"/>'s errand one good over, and the <b>household's</b> rather than the person's: a
    /// housed household with no cart sends one free member; a roofless family has no door to park one at and sends
    /// nobody. The row's stores only (the warehouse, the founders' cart, the pile — never the market), by the rows.
    /// </summary>
    private static bool TryFetchAHandcart(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying || villager.PushingACart)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (!household.HasHome || household.HandcartUses > 0 || SomebodyIsFetchingTheCart(world, household, villager))
        {
            return false;
        }

        StoreBuilding? source = NearestStoreHolding(world, villager.Tile, Goods.Handcart);
        if (source is null)
        {
            return false;
        }

        villager.ErrandX = source.Tile.X;
        villager.ErrandY = source.Tile.Y;
        villager.State = VillagerState.FetchingAHandcart;
        Travel(world, villager, source.Position, VillagerState.FetchingAHandcart);
        return true;
    }

    /// <summary>Whether a housemate is already out for the household's cart — one fetcher a household (`handcart.md §3`).</summary>
    private static bool SomebodyIsFetchingTheCart(SimWorld world, Household household, Villager villager)
    {
        for (int i = 0; i < household.MemberIds.Count; i++)
        {
            int id = household.MemberIds[i];
            if (id != villager.Id
                && world.FindVillager(id) is { Alive: true, State: VillagerState.FetchingAHandcart or VillagerState.PushingAHandcart })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// At the store: take a handcart off the shelf for the household and push it home (`handcart.md §3`). The cart is the
    /// household's from here (<see cref="Household.HandcartUses"/> filled to <c>handcart_uses</c>); the walk home is the
    /// fetcher's. Gone on the way, or the household carted meanwhile, and they decide again — nothing is conjured.
    /// </summary>
    private static void TakeAHandcart(SimWorld world, Villager villager)
    {
        StoreBuilding? store = world.StoreAt(new GridPos(villager.ErrandX, villager.ErrandY));
        villager.ErrandX = 0;
        villager.ErrandY = 0;

        // ⭐ FOR THE WORKS (`handcart.md §13.2`): the building's count is filled and the cart pushed to its door, where
        // the stocking arrival parks it. The seat lost on the way, or the building carted meanwhile: nothing is conjured.
        if (villager.CartForTheWorks)
        {
            Workplace? works = WorkplaceOf(world, villager);
            if (store is not null && works is { IsACartOwner: true } && works.HandcartUses <= 0 && store.Store.TryTake(Goods.Handcart, 1))
            {
                works.HandcartUses = world.Config.HandcartUses;
                villager.PushingACart = true;
                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior",
                        $"{villager.Name} took a handcart from {store.Name} for {works.Name} — {world.Clock}.");
                }

                villager.State = VillagerState.PushingAHandcart;
                Travel(world, villager, works.Position, StockingStateOf(works));
                return;
            }

            // ⛔ Home, not `Decide` — the household's reason (below), one owner over.
            villager.CartForTheWorks = false;
            GoHome(world, villager);
            return;
        }

        Household household = world.HouseholdOf(villager);
        if (store is not null && household.HasHome && household.HandcartUses <= 0 && store.Store.TryTake(Goods.Handcart, 1))
        {
            household.HandcartUses = world.Config.HandcartUses;
            villager.PushingACart = true;
            if (world.Logs(LogLevel.Debug))
            {
                world.Log(LogLevel.Debug, "behavior",
                    $"{villager.Name} took a handcart from {store.Name} for the {household.Name} household — {world.Clock}.");
            }

            villager.State = VillagerState.PushingAHandcart;
            Travel(world, villager, world.HomePoint(villager), VillagerState.Idle);
            return;
        }

        // ⛔ Home, not `Decide` — a refusal at a shelf they are standing beside would otherwise ask for the same cart in
        // the same tick (the shelf still holds it; the household's own state refused it) and recurse until the stack
        // went: the red-check's mutant did exactly that. The errand is spent; they decide again from their rest.
        GoHome(world, villager);
    }

    /// <summary>
    /// Walk to the nearest store holding a handcart, for the <b>building's</b> own (`handcart.md §13.2`; Joe, 2026-11-05:
    /// <i>"one more owner of the same good"</i>) — <see cref="TryFetchAHandcart"/> one owner over: a standing market or post
    /// with no cart sends one free worker of it to the row's stores (never the market's own counter); one fetcher a building.
    /// </summary>
    private static bool TryFetchTheWorksCart(SimWorld world, Villager villager, Workplace works)
    {
        if (!works.IsACartOwner || works.HandcartUses > 0
            || !villager.CanWork || villager.IsCarrying || villager.PushingACart
            || SomebodyIsFetchingTheWorksCart(world, works, villager))
        {
            return false;
        }

        StoreBuilding? source = NearestStoreHolding(world, villager.Tile, Goods.Handcart);
        if (source is null)
        {
            return false;
        }

        villager.ErrandX = source.Tile.X;
        villager.ErrandY = source.Tile.Y;
        villager.CartForTheWorks = true;
        villager.State = VillagerState.FetchingAHandcart;
        Travel(world, villager, source.Position, VillagerState.FetchingAHandcart);
        return true;
    }

    /// <summary>
    /// A worker setting out from the building's door takes its cart (`handcart.md §13.2`; §4's rule one owner over): the
    /// building has one, they stand on its tile with empty hands, and no worker of it has it out — <b>one pusher a building</b>.
    /// </summary>
    private static void TakeTheWorksCart(SimWorld world, Villager villager, Workplace works)
    {
        if (works.HandcartUses <= 0 || villager.PushingACart || villager.Tile != works.Tile || SomebodyHasTheWorksCartOut(world, works))
        {
            return;
        }

        villager.PushingACart = true;
        villager.CartForTheWorks = true;
        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} sets out with the {works.Name} handcart, {works.HandcartUses} trips left in it — {world.Clock}.");
        }
    }

    /// <summary>
    /// Whether the building's cart stands at its door (`handcart.md §13.2a`): it has one, and no worker of it has it out.
    /// The first leg is walked for exactly this; <see cref="TakeTheWorksCart"/> asks the same two things at the door.
    /// </summary>
    private static bool TheWorksCartIsParked(SimWorld world, Workplace works) =>
        works.HandcartUses > 0 && !SomebodyHasTheWorksCartOut(world, works);

    /// <summary>Whether a worker of the building has its cart in their hands (`handcart.md §13.2`).</summary>
    private static bool SomebodyHasTheWorksCartOut(SimWorld world, Workplace works)
    {
        for (int i = 0; i < works.WorkerIds.Count; i++)
        {
            if (world.FindVillager(works.WorkerIds[i]) is { Alive: true, CartForTheWorks: true, PushingACart: true })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The day ends with the works' cart (`handcart.md §13.2b`; Joe, 2026-11-06: <i>"can the marketer take the cart home with
    /// him at the end of the day so it's there at the beginning of the day?"</i>): a pusher with nothing left to carry for the
    /// building goes home with it and rests with it at the door — <see cref="RestPointFor"/> sends a pusher home — so the
    /// morning's errand leaves the doorstep carted (<see cref="Decide"/>'s works-first clause). Not pushing (the cart parked
    /// at the door, or never taken), this is <see cref="GoHome"/>. The night wears nothing: wear is the round trip's, taken
    /// at the building (§13.2). Until D700 this was <c>ReturnTheWorksCart</c>, the empty leg back to the door (D693).
    /// </summary>
    private static void GoHomeWithTheWorksCart(SimWorld world, Villager villager, Workplace works)
    {
        if (villager.CartForTheWorks && villager.PushingACart && villager.Tile != world.HomePlaceOf(villager) && world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} pushes the {works.Name} handcart home for the night, {works.HandcartUses} trips left in it — {world.Clock}.");
        }

        villager.WorkNote = string.Empty;
        GoHome(world, villager);
    }

    /// <summary>Whether a colleague is already out for the building's cart — one fetcher a building (`handcart.md §13.2`).</summary>
    private static bool SomebodyIsFetchingTheWorksCart(SimWorld world, Workplace works, Villager villager)
    {
        for (int i = 0; i < works.WorkerIds.Count; i++)
        {
            int id = works.WorkerIds[i];
            if (id != villager.Id
                && world.FindVillager(id) is { Alive: true, CartForTheWorks: true, State: VillagerState.FetchingAHandcart or VillagerState.PushingAHandcart })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The pusher is at the building: the works' cart is parked at its door (`handcart.md §13.2`), and a round trip wears it
    /// a use (§6's rule) — the walk in with a NEW cart (<see cref="VillagerState.PushingAHandcart"/>) wears nothing.
    /// </summary>
    private static void ParkTheWorksCart(SimWorld world, Villager villager, Workplace works)
    {
        bool aNewCart = villager.State == VillagerState.PushingAHandcart;
        villager.PushingACart = false;
        villager.CartForTheWorks = false;
        if (!aNewCart && works.HandcartUses > 0)
        {
            works.HandcartUses--;
            if (works.HandcartUses == 0 && world.Logs(LogLevel.Debug))
            {
                world.Log(LogLevel.Debug, "behavior",
                    $"The {works.Name} handcart is worn through after its last trip — {villager.Name} leaves it at the door; a worker will fetch another — {world.Clock}.");
            }
        }

        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} parks the {works.Name} handcart at its door, {works.HandcartUses} trips left in it — {world.Clock}.");
        }
    }

    /// <summary>
    /// The works' cart leaves this person's hands without a walk (`handcart.md §13.2`): the seat gone, the person dead, the
    /// fetch broken off. The building's count is untouched — the cart counts as back at the building, as the household's
    /// counts as home (a cart is a good, not a positioned thing).
    /// </summary>
    private static void LeaveTheWorksCartWhereItCounts(Villager villager)
    {
        villager.CartForTheWorks = false;
        villager.PushingACart = false;
    }

    /// <summary>The leg that ends at a cart owner's door — the market's counter, or the post (`handcart.md §13.2`).</summary>
    /// <remarks>
    /// ⚠️ A hut's new cart walks in under the market's arrival too (`food-in-the-huts.md §5`, D965): <c>PutItInTheMarket</c> parks
    /// any works' cart at its own building's door, so a hut's walk-in of its own scored zero on the red-check and was deleted.
    /// </remarks>
    private static VillagerState StockingStateOf(Workplace works) =>
        works.Kind == JobKind.Merchant ? VillagerState.StockingThePost : VillagerState.StockingTheMarket;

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
    /// Set off for the household's water, if its jar is low — to the nearer of its nearest well and the river bank (D427,
    /// `organic-housing.md §9.12`; D778–D779, `water-need.md §5` steps 2–3). False, touching nothing, when it is not.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>Asked whenever an adult stands at their own door choosing what to do next</b> — first in <c>Decide</c>, ahead
    /// of any work (D782), and still where a rest at home begins (`GoHome`'s already-home arm and <c>Decide</c>'s last line).
    /// Never ahead of eating, warmth or the emergency restock (above the state switch in <c>ActOne</c>), and never off a job
    /// under way. From home, so the lane it wears runs door to well. <i>(Until D782 only where a rest began — when the
    /// adult had run out of work — so a village whose every adult always had work never went: Joe's ran dry for five years.)</i>
    /// </para>
    /// <para>
    /// <b>Who:</b> an adult with empty hands (<c>CanWork</c> — never a child, the line every errand
    /// draws). <b>When:</b> the household's jar cannot cover another day of its living members' drink
    /// (<see cref="WaterIsLow"/>; until D778, a 20-day clock) and nobody from it is on a trip now — <b>the
    /// trip under way is the claim</b>, so a housemate who reaches a rest a tick later stays home, and the
    /// jar is full before the drawer turns for home.
    /// </para>
    /// <para>
    /// ⭐ <b>Where (D779, Joe's call 2A):</b> a well within <c>home_well_reach_tiles</c> whose walk is no longer than the
    /// bank's, and otherwise the bank (<see cref="SimWorld.NearestBank"/>) — so a well's payoff is the walking it saves, and one
    /// built further off than the river is not used. <i>(Until D779 the first test was <c>Wells.Count</c>: a village with no well
    /// never walked for water, which call 2B was and Joe did not pick.)</i>
    /// </para>
    /// </remarks>
    private static bool TryDrawWater(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        // ⚠️ HOME, NOT WHERE THEY REST (D511, Joe: "yes"): the trip is the household's and its lane
        // runs door to well, so a farmhand at the steading is never offered it.
        if (!household.HasHome || villager.Tile != world.HomePlaceOf(villager))
        {
            return false;
        }

        if (!WaterIsLow(world, household) || AHousemateIsAtTheWell(world, household.Id))
        {
            return false;
        }

        return SetOffForWater(world, villager, villager.Tile) is not null;
    }

    /// <summary>
    /// Send <paramref name="villager"/> for water — to the nearer of the nearest well within reach and the river bank, both
    /// judged from <paramref name="home"/> (D779) — and say where: <c>"the well"</c>, <c>"the river"</c>, or null when neither
    /// can be walked to.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>There is no trip ahead of work for a dry jar</b> (Joe, D780: <i>"Say it, don't rush"</i>). Built and measured first:
    /// a dry household sending somebody straight off their job cost 0.56 ± 0.32 alive a valley over 100 valleys and took a
    /// farm's harvest 74 → 69 %, and from rest alone 0.37 ± 0.30 — while an empty jar harms nobody (no thirst, call 3A), so the
    /// rush bought nothing. A dry jar is said (<c>NeedsSystem</c>, the card) and filled at the next rest at home, which is free
    /// (D777). When health makes an empty jar matter, a rush can come back with a reason.
    /// </remarks>
    private static string? SetOffForWater(SimWorld world, Villager villager, GridPos home)
    {
        Well? well = world.NearestWell(home, out int wellWalk);
        GridPos? bank = world.NearestBank(home, out int bankWalk);
        if (well is not null && (bank is null || wellWalk <= bankWalk))
        {
            villager.ActionTicksRemaining = 0;
            villager.ErrandX = well.Tile.X;
            villager.ErrandY = well.Tile.Y;
            villager.State = VillagerState.WalkingToTheWell;
            Travel(world, villager, well.Position, VillagerState.DrawingWater);
            return "the well";
        }

        if (bank is not GridPos river)
        {
            return null;
        }

        villager.ActionTicksRemaining = 0;
        villager.ErrandX = river.X;
        villager.ErrandY = river.Y;
        villager.State = VillagerState.WalkingToTheRiver;
        Travel(world, villager, river, VillagerState.DrawingAtTheRiver);
        return "the river";
    }

    /// <summary>
    /// ⭐ THE JAR SAYS WHEN (D778, D782): empty, or holding <c>water_low_days</c> of its living members' drink or less.
    /// <i>(Until D782 "less than another day's", which a jar of 120 drunk a day at a time never was until it was empty.)</i>
    /// </summary>
    /// <remarks>
    /// ⚠️ Asked at every moment at home, so the villagers are counted only in the jar's last days: every living member is on
    /// the member list (each <c>HouseholdId</c> is set beside an <c>AddMember</c>, and a death leaves the id there), so a
    /// jar that covers the whole list covers the living without counting them.
    /// </remarks>
    private static bool WaterIsLow(SimWorld world, Household household)
    {
        if (household.Water <= 0)
        {
            return true;
        }

        int perDay = world.Config.WaterPerPersonPerDay * world.Config.WaterLowDays;
        if (household.Water > perDay * household.MemberIds.Count)
        {
            return false;
        }

        return household.Water <= perDay * world.LivingMembersOf(household);
    }

    /// <summary>The household's jar filled to the brim where the drawing ends (D778), and the DEBUG line saying where (D779).</summary>
    private static void FillTheJar(SimWorld world, Villager villager, string where)
    {
        Household drewFor = world.HouseholdOf(villager);
        drewFor.Water = world.Config.WaterJar;
        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior",
                $"{villager.Name} drew water at {where} for the {drewFor.Surname} household — the jar holds {drewFor.Water}.");
        }
    }

    /// <summary>Whether anybody from this household is out for water now — at a well or the river bank (D779).</summary>
    /// <remarks>One pass over the villagers, and only when a trip is otherwise due (D422's warning about per-member lookups).</remarks>
    private static bool AHousemateIsAtTheWell(SimWorld world, int householdId)
    {
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager v = world.Villagers[i];
            if (v.HouseholdId == householdId
                && v.State is VillagerState.WalkingToTheWell or VillagerState.DrawingWater
                    or VillagerState.WalkingToTheRiver or VillagerState.DrawingAtTheRiver)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A tool out of the store's count and into their hands, then decide again.</summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>The return of <c>TryTake</c> is read</b> (D96, D144): a store emptied between
    /// departure and arrival hands over nothing, and the villager decides again with empty
    /// hands rather than with a tool that came from nowhere.
    /// </para>
    /// <para>
    /// <b>The best kind this store still holds</b> (§9.2): the errand keeps only the store's tile,
    /// so a store whose iron went on the way hands over its stone rather than nothing.
    /// </para>
    /// </remarks>
    private static void TakeATool(SimWorld world, Villager villager)
    {
        StoreBuilding? store = world.StoreAt(new GridPos(villager.ErrandX, villager.ErrandY));
        villager.ErrandX = 0;
        villager.ErrandY = 0;
        IReadOnlyList<Goods> tools = world.GoodsCatalog.ToolsBestFirst;
        for (int i = 0; store is not null && i < tools.Count; i++)
        {
            Goods kind = tools[i];
            if (!store.Store.TryTake(kind, 1))
            {
                continue;
            }

            villager.ToolGood = kind;
            villager.ToolUses = world.ToolUsesWhenTaken(kind); // tempering's quarter, once known (W5)
            world.ToolsEverTaken++;
            if (world.Logs(LogLevel.Debug))
            {
                world.Log(LogLevel.Debug, "behavior",
                    $"{villager.Name} took {world.GoodsCatalog.NameOf(kind)} from {store.Name} — {world.Clock}.");
            }

            break;
        }

        villager.State = VillagerState.Idle;
        Decide(world, villager);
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
            int intoTheLodge = lodge.Store.Add(Goods.Meat, villager.Carried[Goods.Meat]);
            villager.Carried.TryTake(Goods.Meat, intoTheLodge);
            for (int g = 0; g < villager.Carried.Slots; g++)
            {
                var goods = (Goods)g;
                int into = goods == Goods.Meat ? 0 : lodge.Store.Add(goods, villager.Carried[goods]);
                villager.Carried.TryTake(goods, into);
            }

            if (villager.IsCarrying)
            {
                // To a store, never home (D385) — the forager's rule, one trade over.
                villager.State = VillagerState.HaulingToStore;
                world.Log(LogLevel.Debug, "behavior",
                    $"{villager.Name} put {intoTheLodge} meat down at {lodge.Name}, "
                    + $"{villager.Carried.Held} carried on — {world.Clock}.");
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
            : here == Terrain.Ripe && world.MayReapToday() && world.MayReap(world.Crops.GoodOf(world.Map.CropAt(tile)));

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
                int caught = world.Config.FishYield * villager.Vigour / 100;
                caught = world.YieldFor(villager, JobKind.Fisher, caught);

                caught = caught < 1 ? 1 : caught;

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
                int intoTheHut = at is null ? 0 : at.Store.Add(Goods.Fish, caught);
                int leftOver = caught - intoTheHut;

                if (leftOver <= 0)
                {
                    // ⚠️ STILL AT THE HUT, SO CAST AGAIN. Returning without a state change would
                    // leave them holding `Fishing` with no ticks, and `Decide` re-runs next tick
                    // and sends them back here — which works, but says nothing in the log and
                    // reads as a villager frozen mid-action to anybody watching the panel.
                    villager.ActionTicksRemaining =
                        world.BeginWork(villager, JobKind.Fisher, world.Config.FishTicks);

                    world.Log(LogLevel.Debug, "behavior",
                        $"Caught {caught} fish, put down at {at!.Name} — {world.Clock}.");
                    return;
                }

                // The hut is full: carry what would not fit, the same way a farmer carries a
                // harvest their buffer could not take.
                villager.Carried.Receive(Goods.Fish, leftOver);

                // To a store, never home (D385) — the forager's rule, one trade over.
                villager.State = VillagerState.HaulingToStore;

                world.Log(LogLevel.Debug, "behavior",
                    $"Caught {caught} fish, {intoTheHut} put down and {leftOver} bound for "
                    + $"{StoreForTheLoad(world, villager)?.Name ?? "the ground"}"
                    + $" — {world.Clock}.");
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
                int meat = lodge is null ? 0 : world.HuntYieldAt(lodge);
                meat = meat * villager.Vigour / 100;
                meat = world.YieldFor(villager, JobKind.Hunter, meat);
                meat = meat < 1 ? 1 : meat;

                // ⭐ THE FIRST ACTION IN THE GAME THAT MAKES TWO GOODS, and the hide is why hunting
                // was chosen over livestock (D3057): *"hides for clothing."* Nothing spends leather
                // yet — the tailor does, and does not exist — so it piles up, visibly, which is the
                // honest half of a dependency `specs/clothing.md` has carried since it was written.
                int hide = world.Config.LeatherYield * villager.Vigour / 100;
                hide = hide < 1 ? 1 : hide;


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
                villager.Carried.Receive(Goods.Leather, hide);
                world.HeldLeather(hide);

                // ⭐ A HUNT FOR THE HIDE LEAVES THE MEAT WHERE IT FELL (D1004; Joe: *"they should still hunt for leather and
                // discard the meat if the leather cap isn't reached"*). The meat row is met and the leather row is not — the
                // hide comes home, the meat lies in the woods as a carcass and rots, seen, never counted and never fetched.
                if (world.KeptWorkingForItsSecondGood(JobKind.Hunter))
                {
                    world.LeaveACarcass(villager.Tile, meat);
                    world.Log(LogLevel.Debug, "behavior",
                        $"Took {hide} leather in the woods and left {meat} meat where it fell — the village has its meat. {world.Clock}.");
                }
                else
                {
                    villager.Carried.Receive(Goods.Meat, meat);
                    world.RecordFoodProduced(Goods.Meat, meat);
                }

                if (lodge is null)
                {
                    HaulOrSetDown(world, villager);
                    return;
                }

                world.Log(LogLevel.Debug, "behavior",
                    $"Took {meat} meat and {hide} leather in the woods, bound for {lodge.Name} "
                    + $"— {world.Clock}.");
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
                villager.Carried.Receive(Goods.Produce, yield);

                // ⭐ The ledger and barley's find through one door (W7, D824): `Foraged` records the food and learns
                // barley where the count crosses `barley_unlock_forage`.
                world.Foraged(yield);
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
                world.Log(LogLevel.Debug, "behavior",
                    $"Gathered {yield} food, bound for " +
                    $"{StoreForTheLoad(world, villager)?.Name ?? "the ground"}" +
                    $" — {world.Clock}.");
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
                if (SimWorld.IsSowable(world.Map.TerrainAt(sown)))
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

                if (world.Map.TerrainAt(reaped) != Terrain.Ripe)
                {
                    // Beaten to it, or built over between arriving and finishing. Not an error.
                    Decide(world, villager);
                    return;
                }

                // ⛔ Asked BEFORE the terrain is set back, and asked of the row: this is the
                // only place the reaped good is decided (D348). It was `Goods.Produce` by name.
                Goods grain = world.Crops.GoodOf(world.Map.CropAt(reaped));

                world.SetTerrain(reaped, Terrain.Field);

                // Vigour scales what a day's work brings home, the same way it scales a gather
                // and a fell — so a farm run by an ageing household feeds fewer people, which
                // is D12 arriving in the newest food source rather than being forgotten by it.
                // ⛔ The ground does not (D395, built in D470): a tile of crop is worth the same
                // everywhere in the valley.
                int crop = world.WithTool(villager, JobKind.Farmer, world.CropYield())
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

                villager.Carried.Receive(grain, crop < 1 ? 1 : crop);
                world.RecordFoodProduced(grain, crop < 1 ? 1 : crop);
                world.Reaped(grain, crop < 1 ? 1 : crop);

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
                        world.Log(LogLevel.Debug, "behavior",
                            $"{villager.Name} destroyed what stood at {cleared} — {world.Clock}.");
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

                world.Log(LogLevel.Debug, "behavior",
                    $"{villager.Name} cleared {cleared} for {taken} {goods}"
                    + (left > 0 ? $", leaving {left} on the ground" : string.Empty)
                    + $" — {world.Clock}.");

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

                if (world.Logs(LogLevel.Debug))
                {
                    world.Log(LogLevel.Debug, "behavior",
                        $"{villager.Name} dug {cut} {pace.Name} at ({villager.ErrandX}, {villager.ErrandY}) — {world.Clock}.");
                }

                Workplace? face = WorkplaceOf(world, villager);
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
                bool tookItAll = ironmonger is not null;
                for (int i = 0; tookItAll && i < recipe.Count; i++)
                {
                    tookItAll = ironmonger!.Store.TryTake(recipe[i].Goods, recipe[i].Amount);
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

                world.Forged(made, tools);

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

            // The day at the grave stood (W4 step 5): home, as an evening at the tavern ends.
            case VillagerState.AtTheGrave:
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

                world.LogVillager(LogLevel.Debug, villager, "health", "is up again after an illness");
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

            // The keeper's day kept: asked again — the ale may want fetching; otherwise home, as the teacher goes.
            case VillagerState.KeepingTheTavern:
                if (WorkplaceOf(world, villager) is { Kind: JobKind.TavernKeeper, IsSite: false } keeping
                    && world.TavernWantsAle(keeping) && world.StoreHoldingAle(keeping.Tile) is not null && !villager.IsCarrying)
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
            world.Batched(batch.Output, batch.OutputPerBatch);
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
        bool took = source is not null
            && source.Store[Goods.Firewood] >= firing
            && source.Store.TryTake(batch.Input, batch.InputPerBatch);
        if (took && firing > 0 && !source!.Store.TryTake(Goods.Firewood, firing))
        {
            // Unreachable — the store was found holding both and nothing moved between — but the
            // returns are read (D96, D144): put the input back rather than bake on a cold oven.
            source.Store.Receive(batch.Input, batch.InputPerBatch);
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
        int made = batch.OutputPerBatch;

        StoreBuilding? shelf = world.StoreForTheOutput(villager.Tile, batch.Output, source);
        int shelved = shelf?.Put(batch.Output, made) ?? 0;
        if (shelved < made)
        {
            world.SetDown(villager.Tile, batch.Output, made - shelved);
        }

        world.Batched(batch.Output, made, shelved > 0 ? shelf : null);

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
