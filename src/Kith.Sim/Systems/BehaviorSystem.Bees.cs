using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    /// <summary>What a beekeeper helping out says on their card (7C): why they are not at the hives.</summary>
    private const string TheHivesAreLeft = "The hives are left for the cold months — helping out until spring.";

    /// <summary>
    /// ⭐ THE BEEKEEPER'S DAY (7C, `specs/orchards-bees.md §5.6`): honey in their arms goes to the nearest store with room; in spring and
    /// summer, a day at a time at the apiary — the priest's day; ⭐ otherwise false, and they are a laborer between, the groundskeeper's
    /// shape: the seat stays theirs, so the bees still reach.
    /// </summary>
    private static bool TendTheHives(SimWorld world, Villager villager, Workplace apiary)
    {
        if (villager.IsCarrying)
        {
            villager.State = VillagerState.HaulingToStore;
            HaulOrSetDown(world, villager);
            return true;
        }

        if (!world.HivesAreTended)
        {
            return false;
        }

        villager.WorkNote = string.Empty;
        if (villager.Tile == apiary.Tile)
        {
            villager.State = VillagerState.TendingTheHives;
            villager.ActionTicksRemaining = world.Config.TicksPerDay;
            return true;
        }

        villager.ErrandX = apiary.Tile.X;
        villager.ErrandY = apiary.Tile.Y;
        villager.State = VillagerState.WalkingToTheHives;
        Travel(world, villager, apiary.Position, VillagerState.TendingTheHives);
        return true;
    }

    /// <summary>
    /// A day's tending done (7C): the day's honey into the apiary's store, and an armful of it carried away when the store holds one —
    /// to the nearest store with room, the farm's haul. Otherwise the day asked again from the top, as the groundskeeper's is.
    /// </summary>
    private static void TendedADay(SimWorld world, Villager villager)
    {
        if (WorkplaceOf(world, villager) is not { Kind: JobKind.Beekeeper, IsSite: false } apiary)
        {
            villager.State = VillagerState.TravelingHome;
            return;
        }

        world.HoneyFromADay(apiary);
        int armful = Math.Min(world.Config.CarryCapacity, apiary.Store[Goods.Honey]);
        bool full = apiary.Store.FreeSpace < world.Config.HoneyPerDay;
        if (armful > 0 && (armful >= world.Config.CarryCapacity || full || !world.HivesAreTended)
            && apiary.Store.TryTake(Goods.Honey, armful))
        {
            villager.Carried.Add(Goods.Honey, armful);
            villager.State = VillagerState.HaulingToStore;
            HaulOrSetDown(world, villager);
            return;
        }

        Decide(world, villager);
    }

    /// <summary>On the way to the hives (7C): to their apiary, fixed at departure; gone or not theirs, and the day is asked again.</summary>
    private static void WalkToTheHives(SimWorld world, Villager villager)
    {
        villager.ErrandX = 0;
        villager.ErrandY = 0;
        if (WorkplaceOf(world, villager) is { Kind: JobKind.Beekeeper, IsSite: false } apiary && TendTheHives(world, villager, apiary))
        {
            return;
        }

        Decide(world, villager);
    }
}
