using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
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

    /// <summary>A builder at a store, loading for the site they serve (D1264), posed directly — who carries what is the case.</summary>
    internal static void LoadMaterialsForTest(SimWorld world, Villager villager) => LoadMaterials(world, villager);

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

    /// <summary>A villager asks for a tool as <c>Decide</c> would, posed directly (D617) — their job, or none for a laborer.</summary>
    internal static bool TryFetchAToolForTest(SimWorld world, Villager villager) =>
        TryFetchATool(world, villager, world.FindWorkplace(villager.WorkplaceId));

    /// <summary>A villager decides what to do next, posed directly (Slice H: where a shopper stands when they set off decides whether the cart goes too).</summary>
    internal static void DecideForTest(SimWorld world, Villager villager) => Decide(world, villager);

    /// <summary>A laborer's carry of a swollen buffer nobody is walking to (D1184, `food-reaches-the-table.md §3.3`).</summary>
    internal static bool TryCarryASwollenBufferForTest(SimWorld world, Villager villager) => TryCarryASwollenBuffer(world, villager);
}
