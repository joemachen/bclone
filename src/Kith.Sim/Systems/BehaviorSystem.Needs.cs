using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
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

            // ⭐ The midsummer gathering (W12, `specs/gifts.md §5.3`) — once a year, before the grave and the tavern.
            if (TryGoToMidsummer(world, villager))
            {
                return;
            }

            // ⭐ The midwinter fire (D1324) — midsummer's errand in the other half of the year.
            if (TryGoToTheMidwinterFire(world, villager))
            {
                return;
            }

            // ⭐ The family at the grave (W4, `cemetery.md §6.3`) — asked before the tavern, once a burial.
            if (TryVisitTheGrave(world, villager))
            {
                return;
            }

            // ⭐ A service at the chapel (7B, `faith-chapel.md §5.4`) — after the grave, before the tavern.
            if (TryGoToTheService(world, villager))
            {
                return;
            }

            // ⭐ A child out with a parent (`family.md §5`, D1373) — to a gathering behind them, or to their work. Never the tavern.
            if (TryGoOutWithAParent(world, villager))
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
            if (world.Logs(LogLevel.Debug))
            {
                world.LogVillager(LogLevel.Debug, villager, "needs",
                    $"ate {mealCost} from their own arms (hunger was {villager.Hunger})");
            }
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
        if (world.Logs(LogLevel.Debug))
        {
            world.LogVillager(LogLevel.Debug, villager, "needs",
                $"ate {mealCost} from the {world.HouseKeptBy(villager).Name} larder " +
                $"(hunger was {villager.Hunger}, {world.FoodIn(world.HouseKeptBy(villager).Stockpile)} left)");
        }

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
            Travel(world, villager, world.PlaceAt(well, villager), VillagerState.DrawingWater);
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
}
