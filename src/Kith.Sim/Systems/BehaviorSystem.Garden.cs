using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    /// <summary>
    /// ⭐ THE KITCHEN GARDEN'S ERRAND (7D, `specs/fields-garden.md §5.2`; Joe's call 4, D1241): asked where a member has declined
    /// every work of their own this tick — fallback work, D357's words — so it never takes a hand from a workplace. Out through the
    /// gate to the next bed in season, one member at a time (the household's claim). False: nothing to do in the garden.
    /// </summary>
    private static bool TryTendTheGarden(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (world.TheNextBed(household, villager) is not GridPos bed)
        {
            return false;
        }

        household.Garden!.TendedBy = villager.Id;
        GoToTheBed(world, villager, bed);
        return true;
    }

    private static void GoToTheBed(SimWorld world, Villager villager, GridPos bed)
    {
        villager.ErrandX = bed.X;
        villager.ErrandY = bed.Y;
        villager.State = VillagerState.WalkingToTheGarden;
        Travel(world, villager, bed, VillagerState.InTheGarden);
    }

    /// <summary>At the bed (7D): still this bed's turn and still in season, and the work begins — a sowing's or a reaping's ticks.</summary>
    private static void ArriveInTheGarden(SimWorld world, Villager villager)
    {
        var bed = new GridPos(villager.ErrandX, villager.ErrandY);
        Household household = world.HouseholdOf(villager);
        if (world.TheNextBed(household, villager) != bed)
        {
            LeaveTheGarden(household, villager);
            Decide(world, villager);
            return;
        }

        villager.State = VillagerState.InTheGarden;
        villager.ActionTicksRemaining = world.Clock.Season == Season.Spring ? world.Config.SowTicks : world.Config.ReapTicks;
    }

    /// <summary>
    /// A bed done (7D): sown, or lifted into their arms — <c>garden_yield_per_bed</c> scaled by vigour as every reap is. On to the next
    /// bed while their arms have room for it; then the lift to the nearest store with room (call 5, D385), or home to decide again.
    /// </summary>
    private static void GardenBedDone(SimWorld world, Villager villager)
    {
        var bed = new GridPos(villager.ErrandX, villager.ErrandY);
        Household household = world.HouseholdOf(villager);
        if (household.Garden is not Garden garden || world.TheNextBed(household, villager) != bed)
        {
            LeaveTheGarden(household, villager);
            Decide(world, villager);
            return;
        }

        int lift = Math.Max(1, world.Config.GardenYieldPerBed * villager.Vigour / 100);
        if (world.Clock.Season == Season.Spring)
        {
            garden.Sown++;
        }
        else
        {
            garden.Lifted++;
            world.LiftedFromTheGarden(household, villager, lift);
        }

        if (world.TheNextBed(household, villager) is GridPos next
            && (world.Clock.Season == Season.Spring || villager.Carried.Held + lift <= world.Config.CarryCapacity))
        {
            GoToTheBed(world, villager, next);
            return;
        }

        LeaveTheGarden(household, villager);
        if (villager.IsCarrying)
        {
            villager.State = VillagerState.HaulingToStore;
            HaulOrSetDown(world, villager);
            return;
        }

        Decide(world, villager);
    }

    /// <summary>On the way to a bed (7D): to the bed fixed at departure, the tidy errand's rule.</summary>
    private static void WalkToTheGarden(SimWorld world, Villager villager) =>
        Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY), VillagerState.InTheGarden);

    /// <summary>The errand ends: the bed forgotten, and the household's claim let go if it was theirs.</summary>
    private static void LeaveTheGarden(Household household, Villager villager)
    {
        villager.ErrandX = 0;
        villager.ErrandY = 0;
        if (household.Garden is Garden garden && garden.TendedBy == villager.Id)
        {
            garden.TendedBy = 0;
        }
    }
}
