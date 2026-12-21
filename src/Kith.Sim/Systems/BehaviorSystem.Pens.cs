using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

/// <summary>
/// ⭐ THE FEED ERRAND (`specs/holding-pen.md §5.3`; Joe's call 8: <i>nobody seated — laborers carry the hay</i>). A laborer walks to the
/// nearest store with feed to spare — hay first (a post's, or a barn's above its own winter, P5), else barley, else wheat above the
/// village's own winter (P6) — takes an armful, and puts it out in the pen with the fewest winter days of feed.
/// </summary>
/// <remarks>
/// ⭐ <b>Spoken for</b> (`laborers-day.md §3.1`): a laborer sets out only while the pen still wants more than is held and on its way
/// (<see cref="SimWorld.FeedStillWanted"/>), so two never carry the same armful's shortfall. The store is chosen at departure and judged
/// again on arrival, as a builder's site is (D108).
/// </remarks>
public sealed partial class BehaviorSystem
{
    /// <summary>A laborer with empty arms sets off for a pen's feed, if any pen wants it and anything can be spared.</summary>
    private static bool TryCarryFeedToAPen(SimWorld world, Villager villager)
    {
        if (!villager.IsLaborer || villager.IsCarrying || world.FeedErrandFor(villager.Tile) is not var (pen, from, _))
        {
            return false;
        }

        villager.WorkNote = string.Empty;
        villager.FeedPenId = pen.Id;
        villager.ErrandX = from.Tile.X;
        villager.ErrandY = from.Tile.Y;
        villager.State = VillagerState.FetchingFeed;
        Travel(world, villager, from.Position, VillagerState.FetchingFeed);
        return true;
    }

    /// <summary>At the store: an armful of the feed it can spare — hay before barley before wheat — then off to the pen.</summary>
    private static void TakeTheFeed(SimWorld world, Villager villager)
    {
        Pen? pen = world.FindPen(villager.FeedPenId);
        StoreBuilding? store = world.StoreAt(new GridPos(villager.ErrandX, villager.ErrandY));
        int wanted = pen is null ? 0 : world.PenFeedWanted(pen) - pen.FeedHeld;
        if (pen is null || store is null || wanted <= 0)
        {
            villager.FeedPenId = 0;
            villager.State = VillagerState.Idle;
            return;
        }

        int room = Math.Min(world.Config.CarryCapacity, wanted);
        foreach (Goods feed in new[] { Goods.Hay, Goods.Barley, Goods.Wheat })
        {
            int take = Math.Min(room, world.SpareFeedIn(store, feed));
            if (take > 0 && store.Store.TryTake(feed, take))
            {
                villager.Carried.Receive(feed, take);
                break; // one kind an armful: the pen's log says which it ate
            }
        }

        if (!villager.IsCarrying)
        {
            villager.FeedPenId = 0;
            villager.State = VillagerState.Idle;
            return;
        }

        villager.ErrandX = pen.Tile.X;
        villager.ErrandY = pen.Tile.Y;
        villager.State = VillagerState.CarryingFeed;
        Travel(world, villager, pen.Position, VillagerState.CarryingFeed);
    }

    /// <summary>At the pen: the armful put out. A pen gone meanwhile — the load goes to a store, as any load in someone's arms.</summary>
    private static void PutOutTheFeed(SimWorld world, Villager villager)
    {
        Pen? pen = world.FindPen(villager.FeedPenId);
        villager.FeedPenId = 0;
        if (pen is null)
        {
            HaulOrSetDown(world, villager);
            return;
        }

        world.PutOutFeed(pen, villager.Carried);
        villager.State = VillagerState.Idle;
    }
}
