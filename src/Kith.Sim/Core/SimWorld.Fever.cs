using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ W6 piece 2 (`specs/health.md §6.1`, D952–D954): fever — who is weak against it, giving one, its words on the card and in the
/// log, and its epitaph. The draws themselves are <c>HealthSystem</c>'s.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// ⭐ Weak against fever: the <b>run down</b>, the <b>old</b> (frail — <see cref="LifeStage.Elder"/>) and children under
    /// <c>fever_young_age</c> (5). Only the weak may die of it; they also start one and catch one more readily (§6.1).
    /// </summary>
    public bool IsWeakAgainstFever(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return IsRunDown(villager) || villager.LifeStage == LifeStage.Elder || villager.AgeYears < Config.FeverYoungAge;
    }

    /// <summary>Run down by the plain seasons alone — whatever else they are (ill, fevered) at the moment.</summary>
    internal bool IsRunDown(Villager villager) => Config.HealthOn && villager.PlainSeasons >= Config.HealthRunDownSeasons;

    /// <summary>
    /// A fever starts today: its first day, this winter's, <c>fever_days</c> in bed once home (<see cref="Villager.SickDays"/>,
    /// as piece 1's illness); the village's first illness remembered if it is one; the log told.
    /// </summary>
    public void GiveAFever(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        villager.FeverDay = 1;
        villager.FeverYear = Clock.Year;
        villager.SickDays = Config.FeverDays;
        // The first fever, where it comes from outside (D990) — kept nowhere else, so a world without the gate hashes as before.
        if (FeverComesFromOutside)
        {
            FirstFeverTick ??= Tick;
        }

        // ⭐ With the founders' chest the hut is learned when it runs low (call 16, D990), not at the first illness.
        if (FoundersHealerId == 0)
        {
            LearnHerbalism(villager);
        }

        Narrate($"{villager.FullName} has a fever. {Clock.SeasonAndYear()}.");
    }

    /// <summary>
    /// ⭐ A herbalist who catches the fever doses themselves from their own shelf (D959): tended from its first day — so they never
    /// die of it, and are up in the time a tending leaves — if a remedy is there. Found measuring: in a run-down village the
    /// herbalist, as run down as the rest, caught it, and nobody was left to tend anyone.
    /// </summary>
    internal void DoseTheirOwnFever(Villager villager)
    {
        if (villager.FeverDay == 0 || villager.TendedBy != 0)
        {
            return;
        }

        // ⭐ The founder who knows herbs doses herself from the founders' chest while no hut stands (D990).
        bool fromTheChest = villager.Id == FoundersHealerId && !Workplaces.Exists(IsAHut) && TakeFromTheChest();
        if (!fromTheChest && (FindWorkplace(villager.WorkplaceId) is not { Kind: JobKind.Herbalist, IsSite: false } hut
            || !hut.Store.TryTake(Goods.Remedy, 1)))
        {
            return;
        }

        villager.TendedBy = villager.Id;
        int kept = Math.Max(0, Config.FeverDays - villager.FeverDay) * TendedDaysLeftPercent() / 100;
        villager.FeverDay = Config.FeverDays - kept;
        villager.SickDays = Math.Max(1, kept + 1);
        Narrate($"{villager.FullName} has taken a remedy for their own fever. {Clock.SeasonAndYear()}.");
    }

    /// <summary>The herbalist's hut's refusal until the village's first illness (§6.3).</summary>
    internal const string NobodyHasBeenIllYet = "Nobody here has fallen ill yet — the herbs are learned at the first illness.";

    /// <summary>
    /// ⭐ The first illness — piece 1's or a fever — teaches the herbalist's hut (Joe's call 5), as the first death teaches the
    /// cemetery: remembered once, with its moment. Only while there is fever for it to answer (D955's ablation).
    /// </summary>
    internal void LearnHerbalism(Villager villager)
    {
        if (!Config.FeverOn || FirstIllnessTick is not null)
        {
            return;
        }

        FirstIllnessTick = Tick;
        RaiseMoment(
            "The first illness",
            $"{villager.FullName} is the first to fall ill here. Someone who knows the herbs could see the village through its "
                + "fevers — a herbalist's hut can be built now.");
    }

    /// <summary>
    /// Herbs a gather brings in at <paramref name="hut"/> — <c>herbs_per_gather</c> at a ring of full woods, the forager's wooded
    /// share of it, and never none while any wood stands in the ring (call 7: a hut with no woods near gathers nothing).
    /// </summary>
    public int HerbsAGatherAt(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        int ring = VillageEconomy.TilesInRing(hut.GatheringRadius);
        if (ring <= 0)
        {
            return 0;
        }

        int share = WoodedShareAround(hut);
        return share <= 0 ? 0 : Math.Max(1, Config.HerbsPerGather * share / (ring * ShareScale));
    }

    /// <summary>What this keeper brings home from one gather: <see cref="HerbsAGatherAt"/> by their strength, never none of some.</summary>
    internal int HerbsATripBy(Villager keeper, Workplace hut)
    {
        int gather = HerbsAGatherAt(hut);
        return gather <= 0 ? 0 : Math.Max(1, gather * keeper.Vigour / 100);
    }

    private const string NoWoodsForTheHerbs = "No woods grow within reach of the hut, so it gathers no herbs.";

    /// <summary>
    /// ⭐ Why a staffed herbalist's hut is stopped, or null while its keeper's day goes on (D1397, `health.md §6.3`).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Not <see cref="WhyTheBatchWaits"/>, which asks whether a remedy can be made this minute.</b> One is made the moment there are
    /// herbs for it, so that answer is <i>"holds 1 herbs, and a remedy takes 2"</i> most of a good year, and Joe's hut wore the badge
    /// for missing herbs while its keeper was out gathering them. This reads on down `KeepTheHerbs`' order: a remedy, a heap to
    /// fetch, herbs to gather, the winter's wait. Said only; the keeper never asks it.
    /// </remarks>
    private IdleReason? HerbalistIdleReason(Workplace hut)
    {
        // A remedy can be made, or the village has as many as it was asked to keep.
        if (BatchIdleReason(hut) is not IdleReason waits)
        {
            return null;
        }

        if (waits.Kind == IdleKind.EnoughAlready)
        {
            return waits;
        }

        // In winter the keeper waits there for the sick (D960), and nothing the player does would bring herbs: the gatherer's rule.
        if (!SeasonRules.IsGatherable(Clock.Season))
        {
            return null;
        }

        // The keeper can gather more, or a remedy's herbs are coming in some other way.
        bool noWoods = HerbsAGatherAt(hut) <= 0;
        if ((!noWoods && !LimitIsMet(Goods.Herbs)) || HerbsAreOnTheirWay(hut))
        {
            return null;
        }

        if (noWoods)
        {
            return new IdleReason(IdleKind.NoGround, NoWoodsForTheHerbs);
        }

        // ⭐ The herbs limit met, and too few on the shelf for a remedy: they are missing and nobody will fetch more. Never "enough
        // already": the village is short of remedies, and the limit is what the player can change.
        return waits with
        {
            Note = $"{waits.Note} No more are gathered: you asked the village to keep {StockLimits.For(Goods.Herbs)?.Grouped()} "
                + $"{GoodsCatalog.NameOf(Goods.Herbs)} and it has {HeldAgainstItsLimit(Goods.Herbs).Grouped()}.",
        };
    }

    /// <summary>Whether a remedy's herbs are coming to the hut whatever the limit says: in its keeper's arms, or in a heap to fetch.</summary>
    private bool HerbsAreOnTheirWay(Workplace hut)
    {
        int held = hut.Store[Goods.Herbs];
        for (int i = 0; i < hut.WorkerIds.Count; i++)
        {
            held += FindVillager(hut.WorkerIds[i])?.Carried[Goods.Herbs] ?? 0;
        }

        return held >= HerbsARemedyTakes(hut) || AHeapForTheHut(hut) is not null;
    }

    private int HerbsARemedyTakes(Workplace hut) => BatchAt(hut)?.InputPerBatch ?? 0;

    /// <summary>⛔ Whether fever may kill here yet (Joe's call 3): a full <c>fever_grace_years</c> since the village's first illness.</summary>
    internal bool FeverCanKill =>
        HerbsKnownSince is ulong first && Tick >= first + ((ulong)Config.FeverGraceYears * (ulong)Config.TicksPerYear);

    /// <summary>The village's line, once a winter on its first case: <i>"Fever has come to Fernhollow with the winter."</i></summary>
    internal void SayFeverHasCome() =>
        Narrate($"Fever has come to {Name} with the winter.{(FeverComesFromOutside && FirstFeverTick is null ? FeverCameWith() : string.Empty)} "
            + $"{Clock.SeasonAndYear()}.", LogCategory.Warning);

    /// <summary><i>"Ada Fern's fever has broken."</i> — said as they get out of bed.</summary>
    internal void SayTheFeverHasBroken(Villager villager) =>
        Narrate($"{villager.FullName}'s fever has broken. {Clock.SeasonAndYear()}.");

    /// <summary>
    /// The card's sentence for a fever: <i>"Ada has a fever, four days in. Nobody has tended them yet."</i>; on the way, <i>"…
    /// Mabel is on the way."</i>; tended, <i>"Ada has a fever; Mabel has tended them, and they'll be up in three days."</i>
    /// </summary>
    private string FeverNoteFor(Villager villager)
    {
        string days = villager.FeverDay == 1 ? "a day" : $"{CountWord(villager.FeverDay)} days";
        // ⭐ W6 piece 3 (`health.md §7.5`): a bed at the infirmary, or the walk there, said where the fever is.
        string at = InfirmaryBedOf(villager) is null ? string.Empty
            : villager.State == VillagerState.SickInBed ? ", in a bed at the infirmary" : ", on the way to the infirmary";
        string fever = $"{villager.Name} has a fever, {days} in{at}.";
        if (villager.TendedBy != 0)
        {
            int left = Math.Max(1, Config.FeverDays - villager.FeverDay + 1);
            string who = FindVillager(villager.TendedBy)?.Name ?? "The herbalist";
            return $"{villager.Name} has a fever{at}; {who} has tended them, and they'll be up in {(left == 1 ? "a day" : $"{CountWord(left)} days")}.";
        }

        return HerbalistOnTheWayTo(villager) is not Villager coming ? $"{fever} Nobody has tended them yet."
            : IsAHerbalist(coming) ? $"{fever} {coming.Name} is on the way."
            : $"{fever} {coming.Name} has gone to the herbalist's for a remedy.";
    }

    /// <summary>The herbalist on the way to <paramref name="patient"/>, if one is.</summary>
    private Villager? HerbalistOnTheWayTo(Villager patient)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i] is { Alive: true } v && v.TendingWhom == patient.Id)
            {
                return v;
            }
        }

        return null;
    }

    /// <summary>
    /// The share of a fever's days left a tended patient keeps — half, or what a known technique says (<i>the old remedies</i>,
    /// 25, W6 piece 2 step 5).
    /// </summary>
    public int TendedDaysLeftPercent()
    {
        int percent = 50;
        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            if (TechniquesCatalog[id] is { TendedDaysLeftPercent: > 0 } row && KnowledgeStates[id] != KnowledgeState.Unknown)
            {
                percent = Math.Min(percent, row.TendedDaysLeftPercent);
            }
        }

        return percent;
    }

    /// <summary>⭐ Whether someone fevered has been tended — the art lane's read for the remedy jar beside the face (A331).</summary>
    public bool IsTended(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.Alive && villager.FeverDay > 0 && villager.TendedBy != 0;
    }

    /// <summary>
    /// ⭐ FORETOLD AT AUTUMN'S TURN (§6.1b; Joe's call 4): said once, only when the village has weak people and a herbalist could not
    /// see them all through — none standing and kept, not remedies enough on the shelves for the weak, or the weak beyond the herbs'
    /// reach (D1222) — and only to a village run down or big (call 17(a), D962), or one where fever can kill this winter (D1222).
    /// Derived each autumn, latched nowhere. ⭐ Never before the hut can be built (D1384, Joe's Hollowmere: <i>"why does the game tell
    /// me about a herbalist when i cant build one yet?"</i>) — until then the founders' chest is the village's answer.
    /// </summary>
    internal void ForetellTheFever()
    {
        // ⭐ Nothing foretold before fever can come (Joe's call 14(a), D990).
        if (!FeverMayCome || !IsUnlocked(BuildingKind.HerbalistsHut))
        {
            return;
        }

        int runDown = 0, old = 0, small = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager v = Villagers[i];
            if (!v.Alive)
            {
                continue;
            }

            if (IsRunDown(v))
            {
                runDown++;
            }
            else if (v.LifeStage == LifeStage.Elder)
            {
                old++;
            }
            else if (v.AgeYears < Config.FeverYoungAge)
            {
                small++;
            }
        }

        int weak = runDown + old + small;
        if (weak == 0)
        {
            return;
        }

        // ⭐ Only to a village run down, or big (Joe's call 17(a), D962): a small, well-fed village's few fever deaths are not
        // changed by a herbalist (measured, `health.md §6.7c`), so it is not told to build one — ⭐ until fever can kill before the
        // coming winter is out (Joe, D1222: *"Yes, build both"*; the gate's finding 1, D1220 — Millbrook, 44 well fed, lost one to
        // a fever no autumn had foretold, the grace running out weeks into the winter).
        if (runDown == 0 && Population < Config.FeverWarningVillageSize && !FeverCanKillThisWinter)
        {
            return;
        }

        int herbalists = 0, remedies = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { Kind: JobKind.Herbalist, IsSite: false, Closed: false } hut)
            {
                herbalists += hut.WorkerIds.Count;
                remedies += hut.Store[Goods.Remedy];
            }
        }

        string body;
        if (herbalists == 0)
        {
            var parts = new List<string>();
            if (runDown > 0) { parts.Add($"{Spelled(runDown)} {(runDown == 1 ? "is" : "are")} run down"); }
            if (old > 0) { parts.Add($"{Spelled(old)} {(old == 1 ? "is" : "are")} old"); }
            if (small > 0) { parts.Add($"{Spelled(small)} {(small == 1 ? "is" : "are")} small"); }
            string who = parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[^1];
            body = $"Fever comes with the winter. Here {who}; a herbalist could save some of them.";
        }
        else if (remedies < weak)
        {
            string r = remedies == 0 ? "no remedies" : remedies == 1 ? "one remedy" : $"{CountWord(remedies)} remedies";
            body = $"Fever comes with the winter. The {(herbalists == 1 ? "herbalist has" : "herbalists have")} {r} for the "
                + $"{Spelled(weak)} here who could die of it.";
        }
        else if (WeakBeyondTheHerbs() is int far and > 0)
        {
            // ⭐ Remedies enough, but not the reach (Joe, D1222; the gate's finding 2, D1220): every fever death traced on his
            // Willowdale and Ashbourne with a herbalist standing lived beyond `fever_crisis_day` − 2 days' walk of every hut, the
            // herbalists well and the shelves full — the reach the hut's card already counts (`HomesTooFarFrom`).
            int days = Math.Max(1, Config.FeverCrisisDay - 2);
            body = $"Fever comes with the winter. The {(herbalists == 1 ? "herbalist has" : "herbalists have")} remedies enough, but "
                + $"{Spelled(far)} of the weak here {(far == 1 ? "lives" : "live")} more than "
                + $"{(days == 1 ? "a day's" : $"{CountWord(days)} days'")} walk from the herbs; a hut nearer them could save them.";
        }
        else
        {
            return;
        }

        RaiseMoment("Fever comes with the winter", body, stops: false, LogCategory.Warning);
    }

    /// <summary>
    /// ⭐ Whether fever may kill before the coming winter is out (D1222): the grace (<see cref="FeverCanKill"/>) runs out before
    /// two seasons from now — asked at autumn's turn, so the winter's last tick.
    /// </summary>
    internal bool FeverCanKillThisWinter =>
        HerbsKnownSince is ulong first
        && Tick + (2UL * (ulong)Config.DaysPerSeason * (ulong)Config.TicksPerDay)
            > first + ((ulong)Config.FeverGraceYears * (ulong)Config.TicksPerYear);

    /// <summary>
    /// ⭐ The weak — run down, old or small, as the autumn counts them — whose homes are more than <c>fever_crisis_day</c> − 2 days'
    /// walk from every standing herbalist's hut (D1222): the card's reach (<see cref="HomesTooFarFrom"/>), counted in people.
    /// Read once an autumn, never kept (D335).
    /// </summary>
    internal int WeakBeyondTheHerbs()
    {
        int ticks = Math.Max(1, Config.FeverCrisisDay - 2) * Config.TicksPerDay;
        int far = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager v = Villagers[i];
            if (!v.Alive || !(IsRunDown(v) || v.LifeStage == LifeStage.Elder || v.AgeYears < Config.FeverYoungAge)
                || FindHousehold(v.HouseholdId)?.HomeTile is not GridPos home)
            {
                continue;
            }

            bool reached = false;
            for (int h = 0; h < Workplaces.Count && !reached; h++)
            {
                reached = Workplaces[h] is { Kind: JobKind.Herbalist, IsSite: false, Closed: false } hut
                    && TravelCost.TicksBetween(hut.Tile, home) <= ticks;
            }

            if (!reached)
            {
                far++;
            }
        }

        return far;
    }

    private static string Spelled(int n) => n == 1 ? "one" : CountWord(n);

    /// <summary>
    /// ⭐ The herbalist's hut's card (§6.3; Joe's call 11): who keeps it and who they are with — and the homes more than a walk of
    /// <c>fever_crisis_day</c> − 2 days away, where a fever's crisis comes before the herbalist can (D843's trap: a reach counted on
    /// the card). <i>"Mabel is gathering herbs. Each trip brings back 1, because the woods here are thin. A remedy takes 2. Four homes
    /// are more than three days' walk from here; fever turns dangerous on its fifth day."</i>
    /// </summary>
    /// <remarks>
    /// ⭐ Kept, it is stopped exactly when <see cref="IdleReasonOf"/> has a reason, in that reason's words (D1397), so the card's light and the
    /// badge over the roof are one answer; otherwise how the herbs are coming in.
    /// </remarks>
    public (bool Working, string Sentence) SayTheHerbalistsHut(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        Villager? keeper = null;
        for (int i = 0; i < Villagers.Count && keeper is null; i++)
        {
            if (Villagers[i] is { Alive: true } v && v.WorkplaceId == hut.Id)
            {
                keeper = v;
            }
        }

        if (keeper is null)
        {
            return (false, "Nobody keeps it — the village wants a herbalist here.");
        }

        string doing = keeper.TendingWhom != 0 && FindVillager(keeper.TendingWhom) is Villager patient
            ? $"{keeper.Name} is with {patient.Name}, who has a fever."
            : IsAnInfirmary(hut) ? $"{keeper.Name} keeps the beds." : $"{keeper.Name} {HowTheHerbsAreKept(keeper)}.";
        // ⭐ Call 7's promise: a hut with no woods in its ring gathers nothing, and says so (D959 — found measuring: one hut among
        // his cleared homes made not a remedy in five years, and nothing told the player why).
        // ⭐ And a hut that is stopped says why, one that is not how it goes (D1397).
        IdleReason? stopped = IsAnInfirmary(hut) ? null : HerbalistIdleReason(hut);
        string why = stopped is IdleReason reason && reason.Kind != IdleKind.NoGround ? $" {reason.Note}" : string.Empty;
        string herbs = IsAnInfirmary(hut) ? string.Empty
            : HerbsAGatherAt(hut) <= 0 ? $" {NoWoodsForTheHerbs}"
            : stopped is null ? HowTheHerbsComeIn(keeper, hut)
            : string.Empty;
        int far = HomesTooFarFrom(hut);
        int days = Math.Max(1, Config.FeverCrisisDay - 2);
        string reach = far == 0
            ? string.Empty
            : $" {Capitalised(Spelled(far))} {(far == 1 ? "home is" : "homes are")} more than {(days == 1 ? "a day's" : $"{CountWord(days)} days'")} walk "
                + $"from here; fever turns dangerous on its {Ordinal(Config.FeverCrisisDay)} day.";
        return (stopped is null, BedsLineOf(hut) + doing + why + herbs + reach);
    }

    /// <summary>Whose rings lie over this hut's: the one hut by its name, so the player can see which to move, or <i>"other huts gather"</i>.</summary>
    private string WhoSharesTheWoodsOf(Workplace hut)
    {
        Workplace? one = null;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace other = Workplaces[i];
            if (other.Id == hut.Id || other.IsSite || other.GatheringRadius <= 0
                || Math.Abs(other.Tile.X - hut.Tile.X) + Math.Abs(other.Tile.Y - hut.Tile.Y) > other.GatheringRadius + hut.GatheringRadius)
            {
                continue;
            }

            if (one is not null)
            {
                return "other huts gather";
            }

            one = other;
        }

        return one is null ? "other huts gather" : $"{one.Name} gathers";
    }

    /// <summary>What the keeper is at, for the hut's card: <i>"is gathering herbs"</i>; asleep, eating or helping out, <i>"keeps the herbs"</i>.</summary>
    private static string HowTheHerbsAreKept(Villager keeper) => keeper.State switch
    {
        _ when IsGatheringHerbs(keeper) => "is gathering herbs",
        VillagerState.FetchingHerbsOffTheGround => "is fetching herbs off the ground",
        VillagerState.TravelingToABatch or VillagerState.WorkingABatch => "is making a remedy",
        VillagerState.WaitingAtTheHut => "is at the hut, ready for the sick",
        _ => "keeps the herbs",
    };

    /// <summary>Out for herbs, picking them, or on the way home with them — a remedy nobody needed goes home in the same state.</summary>
    private static bool IsGatheringHerbs(Villager keeper) => keeper.State is VillagerState.WalkingToTheHerbs or VillagerState.GatheringHerbs
        || (keeper.State == VillagerState.CarryingHerbs && keeper.Carried[Goods.Herbs] > 0);

    /// <summary>
    /// ⭐ What a trip brings back, why so little, and what a remedy takes (D1397) — so a shelf that never fills explains itself: <i>" Each
    /// trip brings back 1, because the woods here are thin. A remedy takes 2."</i> In winter, when herbs are gathered again; at the
    /// herbs limit, nothing.
    /// </summary>
    private string HowTheHerbsComeIn(Villager keeper, Workplace hut)
    {
        if (!SeasonRules.IsGatherable(Clock.Season))
        {
            return IsGatheringHerbs(keeper) ? string.Empty : " Herbs are gathered again in spring."; // the autumn's last trip
        }

        if (LimitIsMet(Goods.Herbs))
        {
            return string.Empty;
        }

        // Under half of what full woods give: the ring's own trees are few, or other huts' rings lie over them (D260's share).
        string little = HerbsAGatherAt(hut) * 2 >= Config.HerbsPerGather ? string.Empty
            : ForestTilesWithin(hut.Tile, hut.GatheringRadius) * 2 < VillageEconomy.TilesInRing(hut.GatheringRadius) ? ", because the woods here are thin"
            : $", because {WhoSharesTheWoodsOf(hut)} in the same woods";
        return $" Each trip brings back {HerbsATripBy(keeper, hut)}{little}. A remedy takes {HerbsARemedyTakes(hut)}.";
    }

    /// <summary>
    /// Homes more than <c>fever_crisis_day</c> − 2 days' walk from <paramref name="hut"/> (three, at the shipped five) — read when a
    /// card asks, never kept (D335).
    /// </summary>
    public int HomesTooFarFrom(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        int ticks = Math.Max(1, Config.FeverCrisisDay - 2) * Config.TicksPerDay;
        int far = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            Household household = Households[i];
            if (household.HomeTile is GridPos home && LivingMembersOf(household) > 0 && TravelCost.TicksBetween(hut.Tile, home) > ticks)
            {
                far++;
            }
        }

        return far;
    }

    private static string Ordinal(int n) => n switch
    {
        1 => "first", 2 => "second", 3 => "third", 4 => "fourth", 5 => "fifth", 6 => "sixth", 7 => "seventh",
        8 => "eighth", 9 => "ninth", 10 => "tenth",
        _ => $"{n}th",
    };

    /// <summary><i>"Mabel Fern is tending Ada Fern."</i></summary>
    /// <summary>Whether <paramref name="v"/> keeps a herbalist's hut — the one on the way is the herbalist, not a housemate.</summary>
    private bool IsAHerbalist(Villager v) => v.WorkplaceId != 0 && FindWorkplace(v.WorkplaceId) is { Kind: JobKind.Herbalist };

    /// <summary><i>"Tom Fern walked to the herbalist's for a remedy for Ada Fern."</i> (call 16(a), D961)</summary>
    internal void SayTheyHaveGoneForARemedy(Villager fetcher, Villager patient) =>
        Narrate($"{fetcher.FullName} walked to the herbalist's for a remedy for {patient.FullName}. {Clock.SeasonAndYear()}.");

    /// <summary><i>"Tom Fern brought Ada Fern a remedy from the herbalist's."</i></summary>
    internal void SayTheyBroughtARemedy(Villager fetcher, Villager patient) =>
        Narrate($"{fetcher.FullName} brought {patient.FullName} a remedy from the herbalist's. {Clock.SeasonAndYear()}.");

    internal void SayTheyAreTended(Villager herbalist, Villager patient) =>
        Narrate($"{herbalist.FullName} is tending {patient.FullName}. {Clock.SeasonAndYear()}.");

    /// <summary>
    /// ⭐ The epitaph (§6.1): who they were and that nobody came — <i>"Mabel Fern died of fever at 68, Winter, Year 12, in bed.
    /// They had eaten nothing but forage for six years. Nobody tended them."</i>; the old <i>"They were old and frail."</i> Written
    /// before the death is recorded, while they are still in bed.
    /// </summary>
    internal string FeverEpitaph(Villager villager)
    {
        bool atTheInfirmary = InfirmaryBedOf(villager) is not null;
        string where = villager.State == VillagerState.SickInBed
            ? atTheInfirmary ? "in the infirmary" : "in bed"
            : atTheInfirmary ? "on the way to the infirmary" : "on the way home to bed";
        string why = IsRunDown(villager)
            ? $" They had eaten nothing but {FoodGroups.Word(villager.PlainOn)} for {YearsWord(villager.PlainSeasons)}."
            : villager.LifeStage == LifeStage.Elder ? " They were old and frail." : string.Empty;
        string nobody = HerbalistOnTheWayTo(villager) is not Villager coming ? " Nobody tended them."
            : IsAHerbalist(coming) ? " The herbalist was still on the road."
            : $" {coming.Name} was still on the road with a remedy.";

        // ⭐ W6 piece 3 (`health.md §7.5`): where the infirmary failed them, said — an empty shelf, or its beds full.
        nobody = InfirmaryClauseFor(villager) ?? nobody;
        return $"{villager.FullName} died of fever at {villager.AgeYears}, {Clock}, {where}.{why}{nobody}";
    }
}
