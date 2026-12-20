using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    // ⭐ D56's PLACE-NAMING IS DELETED HERE, AND IT IS THE RIGHT KIND OF DELETION.
    // `NamePlaces`, `Bearing`, `Further` and `TilesApart` gave the generated forage sites and
    // tree stands distinct names — *"the south-western thicket"* — because a bearing has
    // eight values and the valley had eight places, so two of them shared a phrase and the
    // game could not say which it meant.
    //
    // **Both halves of that problem are gone.** The generated places retired in this slice,
    // and the player-placed buildings that replaced them are numbered (D124), which solves
    // the same collision in the one way that survives the player renaming them later.
    //
    // A hundred and fifty lines removed, and the argument they were written for is recorded
    // in D56 and D124 rather than in code nothing calls.

    /// <summary>
    /// What the tile at <paramref name="at"/> does for somebody standing on it in
    /// winter (D45).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A reader, not a flag</b> — the same discipline as D47's vacancy check. The
    /// answer is computed from the world every time it is asked, so there is nothing to
    /// hash, nothing that can be set and not cleared, and no way for it to drift out of
    /// step with where the buildings actually are. This project's recurring bug is code
    /// reading state from where it used to live.
    /// </para>
    /// <para>
    /// Homes are asked first and win, because a home is the only thing that can hold a
    /// fire. A hut, a market and a warehouse have roofs but no hearth; a berry patch and a
    /// tree stand have neither, which is what makes foraging and logging <em>outdoor
    /// work</em> — the asymmetry clothing later removes (D19/D39).
    /// </para>
    /// </remarks>
    public Shelter ShelterAt(GridPos at)
    {
        // A family with no house shelters nobody, anywhere — including themselves. That
        // is the whole tension of the founding (D70): until somebody raises a roof there
        // is no Shelter.Roof and no Shelter.Fire in the valley, so open ground is the
        // only state there is and winter is counted in days.
        //
        // ⚠️ THIS WAS A COMPONENT-WISE COMPARE, WHICH IS THE SAME DEFECT IN A DIFFERENT
        // SPELLING (D326) — grepping for `Position ==` would never have found it, and a
        // villager standing on the far end of a long building was out in the weather. It goes
        // through the shared finder now (D328) rather than through a fourth copy of the loop.
        if (HouseholdAt(at) is Household household)
        {
            // A house that has fallen in shelters nobody (`building-condition.md §4.5`, D555).
            if (household.HomeClosed)
            {
                return Shelter.Outdoors;
            }

            // An empty house has nobody to keep the fire in, whatever is on its shelf.
            return LivingMembersOf(household) > 0 && household.Stockpile.Firewood > 0
                ? Shelter.Fire
                : Shelter.Roof;
        }

        if (StoreAt(at) is not null)
        {
            return Shelter.Roof;
        }

        // ⛔ TWO COLLECTIONS ARE DELIBERATELY NOT ASKED, AND THE OMISSION IS RECORDED RATHER THAN
        // QUIETLY FIXED (D328). A library and a town hall have roofs, and standing in one ought to
        // count — but `ShelterAt` feeds the cold model, so adding them is a **behaviour** change
        // that would move goldens inside a commit whose whole claim is that none moved. *Measured
        // first, taken separately, or not at all — but not smuggled into a refactor.*
        if (WorkplaceCovering(at) is Workplace workplace)
        {
            // ⭐ A WARM SCHOOL (Joe, D764: "Warm, burns firewood"; `school-and-education.md §12.6`): a roof, and a fire while
            // a teacher is seated and its pile holds wood — the home's own test, one building over. D757 found it open
            // ground, and the teacher standing in the weather all winter.
            // ⭐ AND A WARM TAVERN (W3, `tavern.md §5.4b`: "warm inside, like the school") — the school's stove, one building
            // over: a fire while its keeper is seated and its pile holds wood, a roof otherwise.
            // ⭐ AND A WARM INFIRMARY (W6 piece 3, `health.md §7.4`): the sick lie ten days there in winter — the tavern's stove.
            if ((workplace.Kind is JobKind.Teacher or JobKind.TavernKeeper || IsAnInfirmary(workplace)) && !workplace.IsSite)
            {
                return workplace.WorkerIds.Count > 0 && workplace.Store.Firewood > 0 ? Shelter.Fire : Shelter.Roof;
            }

            // ⭐ AND THE CHAPEL (7B, `faith-chapel.md §5.2`): a roof over the service, no fire kept.
            if (IsUnderCover(workplace.Kind) || (workplace.Kind == JobKind.Priest && !workplace.IsSite))
            {
                return Shelter.Roof;
            }
        }

        // ⭐ AND THE MIDWINTER FIRE (D1324, `specs/minstrels-and-bonfire.md §4`): whoever stands round it stands at a lit hearth, under no roof.
        return WarmedByTheFire(at) ? Shelter.Fire : Shelter.Outdoors;
    }

    /// <summary>Whether working at this kind of place puts a roof over you.</summary>
    /// <remarks>
    /// A woodcutter's hut and a market stall are buildings; a berry patch and a tree
    /// stand are weather. A building site is roofless by definition — it is the roof
    /// that is missing — which is a small cruelty that happens to be true, and it makes
    /// raising a granary in February a real cost rather than a free winter job.
    /// </remarks>
    private static bool IsUnderCover(JobKind kind) =>
        kind is JobKind.Woodcutter or JobKind.Marketer;

    /// <summary>
    /// Whether the works' cart is sleeping at this villager's door (`handcart.md §13.2b`, D700): they hold it, they are
    /// resting, and they stand where they rest. The card's sentence and the map's chip read this one copy; the sim itself
    /// asks nothing of it — a resting holder is two flags it already keeps.
    /// </summary>
    public bool TheWorksCartSleepsWith(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.CartForTheWorks
            && villager.PushingACart
            && villager.State == VillagerState.Resting
            && villager.Tile == RestingPlaceOf(villager);
    }

    /// <summary>
    /// Where a villager <b>lives</b> — their house, or the cart.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Every villager must always have somewhere to be</b>, or the founding is a crash
    /// rather than a hardship (`specs/cold-start.md §8`). Until a family has a roof, that
    /// somewhere is the cart they arrived with: it is where the food is, which keeps D10's
    /// promise that a meal is takeable where you stand, and it puts the founders in one place
    /// so the player can see them.
    /// </para>
    /// <para>
    /// <b>It is emphatically not shelter.</b> <see cref="ShelterAt"/> knows nothing about the
    /// cart, so standing at it is standing outdoors, and the cold counts accordingly. The two
    /// questions — <em>where do I go?</em> and <em>what does this tile cost me?</em> — are
    /// kept apart on purpose; conflating them is how a cart quietly becomes a hearth.
    /// </para>
    /// <para>
    /// <b>⛔ NOT WHERE THEY STOP — THAT IS <see cref="RestingPlaceOf"/>, AND THE TWO ARE DIFFERENT
    /// QUESTIONS (D511).</b> A farmhand stops at the steading through the working year and still
    /// lives here. <c>LabourAllocator</c> costs a job from this one (D15's nearest home wins): read
    /// from where they stop, a farmhand's cost to their own farm would be zero and no reshuffle
    /// would ever move them. One name for two questions is D148's finding.
    /// </para>
    /// </remarks>
    public GridPos HomePlaceOf(Villager villager) => HomePoint(villager).ToTile();

    /// <summary>
    /// The same place as a <see cref="Point"/> — the doorstep itself, the cart itself — so a
    /// villager going home stands ON it (gridless slice 3, D354).
    /// </summary>
    /// <summary>Their house; else the cart, else the founding site — no roof.</summary>
    public Point HomePoint(Villager villager)
    {
        // ⭐ W8 (call 11): a family burnt out of its house sleeps at the door of the household that took it in.
        Household household = HouseKeptBy(villager);
        return household.HomePosition
            ?? TheCart?.Position
            ?? Point.CentreOf(Map.FoundingSite);
    }

    /// <summary>
    /// Where a villager stops when there is nothing to do <b>right now</b> — home, except a
    /// farmhand in the working year, who stops at the steading (D511).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ DERIVED FROM <see cref="RestingPoint"/>, NEVER ANSWERED SEPARATELY.</b> <c>GoHome</c>
    /// walks to the Point and checks arrival against this tile; if the two ever disagreed a villager
    /// would walk to one and be told they had not reached the other — D385's flicker, or somebody
    /// who never gets in. One rule, one answer.
    /// </para>
    /// <para>
    /// <b>It changes where they stop, never whether.</b> Eating, warmth and every trade and chore
    /// are asked before anybody comes here to rest.
    /// </para>
    /// </remarks>
    public GridPos RestingPlaceOf(Villager villager) => RestingPoint(villager).ToTile();

    /// <summary>The same place as a <see cref="Point"/>, which is what a walk stands ON (D354).</summary>
    public Point RestingPoint(Villager villager) =>
        // ⭐ A bed at an infirmary is where a fevered person lies (W6 piece 3, `health.md §7.3`) — and where the sick are visited.
        InfirmaryBedOf(villager) is Workplace bed ? bed.Position
        : RestsAtTheSteading(villager, out Workplace? farm) ? farm!.Position : HomePoint(villager);

    /// <summary>
    /// Whether this villager stops at their farm rather than at home just now (D511,
    /// `specs/work-from-the-steading.md §3`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A farmhand with ground to work, outside winter.</b> Somebody who can work, holds a job at a
    /// standing farm, and that farm has painted ground — a farm with none has nothing to stay out
    /// for, and its panel already tells the player to paint some.
    /// </para>
    /// <para>
    /// <b>⛔ WINTER SENDS EVERYBODY HOME, AND THAT IS WHAT KEEPS IT SAFE.</b> The steading has no
    /// hearth and <see cref="ShelterAt"/> knows nothing of it, so a farmhand staying out in winter
    /// would be standing in the cold D45 built to kill people. The cold only counts in winter
    /// (`HearthSystem.IsHeatingSeason`), so staying out in the other three seasons adds no way to die.
    /// </para>
    /// <para>
    /// Derived, so nothing is stored, hashed or saved: it is a fact about the villager's job, the
    /// farm's ground and the calendar, all of which already are.
    /// </para>
    /// </remarks>
    public bool RestsAtTheSteading(Villager villager) => RestsAtTheSteading(villager, out _);

    private bool RestsAtTheSteading(Villager villager, out Workplace? steading)
    {
        ArgumentNullException.ThrowIfNull(villager);
        steading = null;

        if (Clock.IsWinter || !villager.CanWork || !villager.HasJob)
        {
            return false;
        }

        Workplace? farm = FindWorkplace(villager.WorkplaceId);
        if (farm is null || farm.IsSite || farm.Kind != JobKind.Farmer || Zones.WorkGroundTiles(farm.Id) == 0)
        {
            return false;
        }

        steading = farm;
        return true;
    }
}
