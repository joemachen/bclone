using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The chapel's questions (7B, `specs/faith-chapel.md`; Joe, D1031–D1033): when it is learned, which chapel a home is near
/// enough to, whether it is open, and what its card says. One copy each, read by the service's offer, its arrival, the hiring,
/// the gate and the card — the tavern's shape (`SimWorld.Tavern.cs`), with nothing to carry.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// How many of the village's dead have been laid in a grave (7B, `faith-chapel.md §5.5`). Derived — the count of
    /// <see cref="Villager.BuriedAtTick"/>, which is saved and hashed — kept where a burial happens and rebuilt on load with
    /// <see cref="GraveGeneration"/>, which is the same number; never saved or hashed itself.
    /// </summary>
    public int BurialsEver => GraveGeneration;

    /// <summary>The chapel is known: the village has buried <c>chapel_unlock_burials</c> of its own (§5.5). The count, no latch.</summary>
    public bool ChapelLearned => BurialsEver >= Config.ChapelUnlockBurials;

    /// <summary>The church is known: the chapel known, and the village has once held <c>church_unlock_population</c> (§5.5).</summary>
    public bool ChurchLearned => ChapelLearned && MostEverAlive >= Config.ChurchUnlockPopulation;

    /// <summary>
    /// ⭐ A burial just made (from <see cref="Bury"/>): at the chapel's number, its moment — once in a village's life, since the
    /// count only rises, and an older save already past it never says it (the first death's shape, D313). With the church already
    /// known, the moment says both.
    /// </summary>
    private void NoticeTheBurials()
    {
        if (BurialsEver != Config.ChapelUnlockBurials)
        {
            return;
        }

        string church = ChurchLearned
            ? " The village is big enough for a church as well — the chapel's services, in stone, reaching further."
            : string.Empty;
        RaiseMoment(
            "The village wants a chapel",
            $"The village has buried {Config.ChapelUnlockBurials} of its own. It wants somewhere to mourn them — a chapel can be "
            + $"built, and a priest will lead its services; the grieving who go are consoled.{church} {Clock.SeasonAndYear()}.");
    }

    /// <summary>
    /// Somebody has joined the village (a birth, or a band settled): if that makes it big enough for the church, with the chapel
    /// known, it says so once — the count only rises past the number once (§5.5).
    /// </summary>
    internal void NoticeTheChurch(bool knewTheChurch)
    {
        if (knewTheChurch || !ChurchLearned)
        {
            return;
        }

        RaiseMoment(
            "The village could build a church",
            $"The village has grown to {MostEverAlive} people — more than a chapel serves. A church can be built, or a chapel "
            + $"rebuilt as one where it stands: the same services, reaching homes {Config.ChurchReachTiles} tiles off where a "
            + $"chapel's reach {Config.ChapelReachTiles}. {Clock.SeasonAndYear()}.");
    }

    /// <summary>Why the chapel or the church may not be marked yet — <see cref="WhyNotYet"/>'s arms — or null when it may.</summary>
    private string? WhyNoChapelYet(BuildingKind kind) => kind switch
    {
        _ when !ChapelLearned =>
            $"Nobody here has asked for a chapel yet — the village has buried {BurialsEver} of the {Config.ChapelUnlockBurials} "
            + "of its own it takes.",
        BuildingKind.Church when !ChurchLearned =>
            $"A church waits until the village outgrows its chapel — it has held {MostEverAlive} people at once, and needs "
            + $"{Config.ChurchUnlockPopulation}.",
        _ => null,
    };

    /// <summary>Whether this workplace is a chapel or a church — the priest's, standing or not.</summary>
    public static bool IsAChapel(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return workplace.Kind == JobKind.Priest;
    }

    /// <summary>Whether this priest's workplace stands as a church (part 2) — raised as one, or rebuilt as one.</summary>
    public static bool IsAChurch(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return workplace.Kind == JobKind.Priest && workplace.RaisedAs == BuildingKind.Church;
    }

    /// <summary>How far a chapel's services reach, in tiles: <c>chapel_reach_tiles</c>, or a church's <c>church_reach_tiles</c>.</summary>
    public int ReachOfTheChapel(Workplace chapel) =>
        IsAChurch(chapel) ? Config.ChurchReachTiles : Config.ChapelReachTiles;

    /// <summary>
    /// The nearest open chapel or church whose reach takes in this adult's home, by the one cost field — or null. The walk, never
    /// a ring (D120). Ties go to the lower id (D15).
    /// </summary>
    public Workplace? ChapelWithinReachOf(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        if (FindHousehold(villager.HouseholdId) is not { HomeTile: GridPos home })
        {
            return null;
        }

        Workplace? best = null;
        int bestCost = int.MaxValue;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace chapel = Workplaces[i];
            if (chapel.Kind != JobKind.Priest || chapel.IsSite || chapel.Closed)
            {
                continue;
            }

            int cost = WalkToTheChapel(home, chapel);
            if (cost < bestCost)
            {
                best = chapel;
                bestCost = cost;
            }
        }

        return best;
    }

    /// <summary>
    /// The walk from a home to a chapel in the one cost field, or <see cref="int.MaxValue"/> beyond its reach or unwalkable —
    /// <b>the one copy of "within reach"</b>, asked by the service's offer and the card's count alike.
    /// </summary>
    private int WalkToTheChapel(GridPos home, Workplace chapel)
    {
        int cost = TravelCost.Cost(home, chapel.Tile);
        return cost != TravelCostField.Unreachable && cost <= ReachOfTheChapel(chapel) * TravelCostField.BaseTileCost
            ? cost
            : int.MaxValue;
    }

    /// <summary>How many lived-in homes are within this chapel's reach, of how many there are — the card's count.</summary>
    public (int Within, int Homes) HomesWithinReachOfTheChapel(Workplace chapel)
    {
        ArgumentNullException.ThrowIfNull(chapel);
        int within = 0;
        int homes = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            Household household = Households[i];
            if (household.HomeTile is not GridPos home || LivingMembersOf(household) == 0)
            {
                continue;
            }

            homes++;
            if (WalkToTheChapel(home, chapel) != int.MaxValue)
            {
                within++;
            }
        }

        return (within, homes);
    }

    /// <summary>The standing chapel or church on this tile (a service's fixed destination), or null.</summary>
    public Workplace? ChapelAt(GridPos tile)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { Kind: JobKind.Priest, IsSite: false } chapel && chapel.Tile == tile)
            {
                return chapel;
            }
        }

        return null;
    }

    /// <summary>⭐ Whether a chapel holds its services: a priest seated (§5.2). One question for the offer, the arrival and the card.</summary>
    public bool ChapelIsOpen(Workplace chapel) => WhyTheChapelIsShut(chapel) is null;

    /// <summary>
    /// Why a chapel holds no services, in a sentence naming what to do — or null while it does. In the order the player can act on
    /// them: not built, fallen in, no priest (and why, when food comes first).
    /// </summary>
    public string? WhyTheChapelIsShut(Workplace chapel)
    {
        ArgumentNullException.ThrowIfNull(chapel);
        string what = IsAChurch(chapel) ? "church" : "chapel";
        if (chapel.IsSite)
        {
            return "Not built yet.";
        }

        if (chapel.Closed)
        {
            return $"It has fallen in — the {what} holds no services until the builders mend it.";
        }

        if (chapel.WorkerIds.Count == 0)
        {
            return SeasonRules.IsGatherable(Clock.Season) && LabourQuota.VillageIsShortOfFood(this)
                ? "No services while the village is short of food — its priest is needed for the food first."
                : $"No priest — the {what} holds no services until somebody leads them.";
        }

        return null;
    }

    /// <summary>
    /// ⭐ The chapel's card sentence (7B): why it holds no services, or — open — how many homes are near enough to come, and when none
    /// is, that nobody comes and why. Open and drawing nobody is not "working" (the tavern's lesson, D843).
    /// </summary>
    public (bool Working, string Sentence) SayTheChapel(Workplace chapel)
    {
        if (WhyTheChapelIsShut(chapel) is string shut)
        {
            return (false, shut);
        }

        (int within, int homes) = HomesWithinReachOfTheChapel(chapel);
        int reach = ReachOfTheChapel(chapel);
        if (within == 0)
        {
            return (false, $"Services held, but no home is within a {reach}-tile walk, so nobody comes. A chapel serves the homes "
                + "around it: build it among them.");
        }

        return (true, within == homes
            ? $"Services every {Config.ChapelEveryDays} days — every home is within a {reach}-tile walk."
            : $"Services every {Config.ChapelEveryDays} days — {within} of {homes} homes are within a {reach}-tile walk.");
    }

    /// <summary>Who leads this chapel's services — <i>"Edith leads the services"</i> — or null with no priest.</summary>
    public string? WhoLeadsTheServices(Workplace chapel)
    {
        ArgumentNullException.ThrowIfNull(chapel);
        return chapel.WorkerIds.Count > 0 && FindVillager(chapel.WorkerIds[0]) is Villager priest
            ? $"{priest.Name} leads the services."
            : null;
    }

    /// <summary>A debug line when a service begins — the tavern's log level.</summary>
    private void LogTheService(Villager villager, Workplace chapel)
    {
        if (Logs(LogLevel.Debug))
        {
            Log(LogLevel.Debug, "chapel", $"{villager.Name} went to the service at {chapel.Name}.");
        }
    }

    /// <summary>A service begun (from the behaviour's arrival): counted on the villager and the chapel's card.</summary>
    internal void AttendTheService(Villager villager, Workplace chapel)
    {
        ArgumentNullException.ThrowIfNull(villager);
        ArgumentNullException.ThrowIfNull(chapel);
        chapel.EveningsThisSeason++;
        villager.LastServiceDay = Today;
        villager.ServicesThisSeason++;
        LogTheService(villager, chapel);
    }

    // -----------------------------------------------------------------
    //  The church (7B part 2, `faith-chapel.md §5.6`): placed fresh, or a chapel rebuilt as one where it stands
    // -----------------------------------------------------------------

    /// <summary>The church rebuild standing on this tile (a chapel's), or null.</summary>
    public Workplace? ChurchRebuildOn(GridPos tile)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is { RebuildsChapel: true } && Workplaces[i].Footprint.Covers(tile))
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Why this chapel may not be rebuilt as a church now, in a sentence — or null when it may. The card's button asks this, and
    /// shows its answer greyed out (Non-Negotiable 1: a refusal says why).
    /// </summary>
    public string? WhyNoChurchRebuild(Workplace chapel)
    {
        ArgumentNullException.ThrowIfNull(chapel);
        if (!IsAChapel(chapel) || chapel.IsSite)
        {
            return "Only a standing chapel can be rebuilt as a church.";
        }

        if (IsAChurch(chapel))
        {
            return "It is a church already.";
        }

        if (ChurchRebuildOn(chapel.Tile) is not null)
        {
            return "It is being rebuilt as a church already.";
        }

        if (DemolitionSiteAt(chapel.Tile) is not null)
        {
            return "It is being pulled down.";
        }

        return WhyNotYet(BuildingKind.Church);
    }

    /// <summary>
    /// ⭐ Mark this chapel to be rebuilt as a church where it stands (§5.6, Joe: <i>"later the chapel can be rebuilt as a church
    /// that reaches further"</i>): the church's whole recipe on the chapel's own ground, the services held meanwhile. An untouched
    /// repair on it is called off — the rebuild mends it. False, and nothing raised, while <see cref="WhyNoChurchRebuild"/> says no.
    /// </summary>
    public bool RebuildAsAChurch(Workplace chapel)
    {
        if (WhyNoChurchRebuild(chapel) is not null)
        {
            return false;
        }

        if (RepairSiteAt(chapel.Tile) is Workplace mending)
        {
            RetireWorkplace(mending);
        }

        RaiseSiteFor(BuildingKind.Church, chapel.Position, $"{chapel.Name}, rebuilt as a church",
            BuildingRecipe.For(BuildingKind.Church, Config), forHouseholdId: 0, facing: chapel.Facing, rebuildsChapel: true);
        Narrate($"{Capitalised(chapel.Name)} is to be rebuilt as a church where it stands — its services go on until the church "
            + $"is finished. {Clock.SeasonAndYear()}.", LogCategory.Building);
        return true;
    }

    /// <summary>
    /// A church rebuild finished: the chapel on its tiles stands as a church now — raised now, never mended, open — with its priest,
    /// its name and its count kept, and the reach of a church.
    /// </summary>
    private void FinishAChurch(Workplace site, ConstructionSite plan)
    {
        GridPos tile = site.Tile;
        RetireWorkplace(site);
        if (ChapelAt(tile) is not Workplace chapel || IsAChurch(chapel))
        {
            Narrate($"{Capitalised(plan.Name)} was finished, but there was no chapel left to rebuild. {Clock.SeasonAndYear()}.",
                LogCategory.Warning);
            return;
        }

        StandingChanged();
        chapel.RaisedAs = BuildingKind.Church;
        chapel.RaisedAtTick = Tick;
        chapel.RepairedAtTick = 0;
        chapel.Closed = false;
        Narrate($"{Capitalised(chapel.Name)} is rebuilt as a church — its services reach homes {Config.ChurchReachTiles} tiles off, "
            + $"where the chapel's reached {Config.ChapelReachTiles}. {Clock.SeasonAndYear()}.", LogCategory.Building);
    }
}
