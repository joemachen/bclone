using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// A hunt for the hide leaves its meat where the animal fell, to rot in <c>carcass_rot_days</c> (D1004; Joe: <i>"they should still hunt for leather and discard the meat if the leather cap isn't reached"</i>).
    /// </summary>
    public void LeaveACarcass(GridPos at, int meat)
    {
        ChangedOutsideTheTick();
        Carcasses.Add(new Carcass
        {
            Position = at,
            Meat = meat,
            RotsAtTick = Tick + ((ulong)Config.CarcassRotDays * (ulong)Config.TicksPerDay),
        });
        CarcassesLeftThisSeason++;
    }

    /// <summary>How much of one good is lying in heaps across the valley.</summary>
    /// <remarks>
    /// <b>D134: the player could not see this, and it was the whole answer to a bug they could
    /// see.</b> Joe: <i>"it still feels wrong — there's never enough wood but so many trees are
    /// harvested."</i> Measured on his shape of village: **320 logs in store and 5,977 lying on
    /// the ground**, because a valley has one timber store, it fills, and every load after that
    /// is set down outside it and then correctly refused for pickup — there is still nowhere to
    /// put it. The Overview read "Logs 320" and said nothing about the mountain in the yard.
    /// A village drowning in timber that reports a shortage is a §1.1 failure, not a balance
    /// one, so the number exists to be shown.
    /// </remarks>
    public int OnTheGround(Goods goods) => _onTheGround[(int)goods];

    /// <summary>
    /// What lies in heaps, per good — <b>kept where a heap changes, never summed per ask</b> (D409).
    /// </summary>
    /// <remarks>
    /// ⭐ Every stock limit is met against the heaps now (D407's rule for firewood, made general),
    /// and <see cref="MayTake"/> is asked for every good by every idle adult with painted ground
    /// in front of them — a walk of every heap in the valley per good per adult per tick is
    /// exactly what CLAUDE.md's ⛔ rule forbids. <see cref="SetDown"/> and
    /// <see cref="TakeFromGround"/> are the only two places a heap changes, so the count moves
    /// there. ⚠️ A derived index: it restates <see cref="GroundStacks"/>, so it is not hashed (D335).
    /// </remarks>
    private readonly int[] _onTheGround;

    /// <summary>
    /// Put a load down where somebody is standing. The one door in.
    /// </summary>
    /// <remarks>
    /// <b>Last resort, never a choice</b> (D96) — the callers are the ones that have just
    /// found nowhere at all to put a load, and there are only three of them. Merged into a
    /// heap of the same good already on the tile, so a clearing worked over a year is one
    /// pile of logs rather than fifty stacked in the same square.
    /// </remarks>
    public void SetDown(GridPos position, Goods goods, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        SayIfThereIsNowhereAtAllForThis(goods);

        for (int i = 0; i < GroundStacks.Count; i++)
        {
            if (GroundStacks[i].Position == position && GroundStacks[i].Goods == goods)
            {
                GroundStacks[i].Amount += amount;
                _onTheGround[(int)goods] += amount;
                return;
            }
        }

        GroundStacks.Add(new GroundStack { Position = position, Goods = goods, Amount = amount });
        _onTheGround[(int)goods] += amount;
    }

    /// <summary>
    /// Say so, once, when a good is being set down because the village has nowhere for it
    /// at all.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ This is the sentence that keeps D90 step 4 fair.</b> The cart stopped taking logs,
    /// so a founding that paints trees and places no store fells timber into a field where
    /// <c>LogsInWarehouses</c> cannot see it — goods on the ground are supply-invisible by design —
    /// and the hut then reports <em>"no logs here to split"</em> while four hundred logs lie
    /// about. <b>That is D89's silent strangling in a new costume</b>, and D89 is the decision
    /// that named it as a legibility failure before a balance one.
    /// </para>
    /// <para>
    /// <b>Nowhere AT ALL, not merely full.</b> A village whose stores are packed has a problem
    /// it can see in its own stores; a village with no store that will take a good has a
    /// problem it cannot see anywhere, and only the second is worth interrupting for. So this
    /// fires roughly once a game, on the first felled tree of a founding with no pile.
    /// </para>
    /// </remarks>
    private void SayIfThereIsNowhereAtAllForThis(Goods goods)
    {
        if (_saidThereIsNowhereFor[(int)goods])
        {
            return;
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Accepts(goods))
            {
                return;
            }
        }

        _saidThereIsNowhereFor[(int)goods] = true;

        Narrate(
            $"There is nowhere in the village to keep {goods.ToString().ToLowerInvariant()}, "
            + "so it is being left "
            + "on the ground where it falls — and goods on the ground feed nobody and build "
            + $"nothing. A stockpile costs only the cleared ground it stands on. "
            + $"{Clock.SeasonAndYear()}.", LogCategory.Warning);
    }

    /// <summary>Take up to <paramref name="amount"/> off a heap; it goes when it is empty.</summary>
    public int TakeFromGround(GridPos position, Goods goods, int amount)
    {
        if (amount <= 0)
        {
            return 0;
        }

        for (int i = 0; i < GroundStacks.Count; i++)
        {
            GroundStack stack = GroundStacks[i];
            if (stack.Position != position || stack.Goods != goods)
            {
                continue;
            }

            int taken = amount < stack.Amount ? amount : stack.Amount;
            stack.Amount -= taken;
            _onTheGround[(int)goods] -= taken;
            if (stack.Amount == 0)
            {
                GroundStacks.RemoveAt(i);
            }

            return taken;
        }

        return 0;
    }

    /// <summary>How much of one good is lying on a tile.</summary>
    /// <summary>Every heap on a tile, in the order they were set down (D390: a heap is clickable, and the *what's here* window lists it).</summary>
    public List<GroundStack> GroundStacksAt(GridPos position)
    {
        var here = new List<GroundStack>();
        for (int i = 0; i < GroundStacks.Count; i++)
        {
            if (GroundStacks[i].Position == position && GroundStacks[i].Amount > 0)
            {
                here.Add(GroundStacks[i]);
            }
        }

        return here;
    }

    public int GroundStackAt(GridPos position, Goods goods)
    {
        for (int i = 0; i < GroundStacks.Count; i++)
        {
            if (GroundStacks[i].Position == position && GroundStacks[i].Goods == goods)
            {
                return GroundStacks[i].Amount;
            }
        }

        return 0;
    }

    /// <summary>
    /// The nearest heap worth walking to, or null if no trip would achieve anything.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Only a heap a store would actually take.</b> Without that condition somebody
    /// picks up the load beside a full warehouse and carries it straight back to the same full
    /// warehouse, forever. With it, a village whose stores are all full simply leaves its heaps
    /// alone until there is room — which is the self-correcting behaviour D96 predicted, and
    /// it needs no rule telling anybody to.
    /// </para>
    /// <para>
    /// <b>The empty-list guard is not an optimisation.</b> This is asked by every able adult
    /// with nothing else to do, every tick — the same position that took the suite from four
    /// minutes to over ten when <see cref="NearestHarvest(GridPos)"/> shipped without one (D87). A
    /// village that has never dropped anything pays one integer compare.
    /// </para>
    /// </remarks>
    /// <summary>
    /// ⭐ Why a good lies on the ground, in the player's words (D1265, Joe: <i>"All five, as recommended"</i> — C): still to be carried
    /// in, or no room — and whether the stores set to take it are full or the ones with room are set not to take it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>Storage only, never a market — the carrying's own question</b> (<see cref="SomewhereToPut"/>, D199). The view asked every
    /// store that accepts the good, a market's counter included, so Ravenscar's ground read <i>"still to be carried in"</i> over 741
    /// roots while its one granary set to take them was full and four others with room were set not to (Year 36). Nobody carries a
    /// heap to a market; the sentence said they would.
    /// </para>
    /// <para>
    /// The view's own reason before it (D367's panel) had three states for their three remedies — nothing will take it (build or
    /// re-filter a store), something would but is full (empty one, or build another), or somewhere has room and it has not been
    /// carried yet; reporting all three as <i>"no room in store"</i> had sent Joe looking for space he already had.
    /// </para>
    /// <para>
    /// ⚠️ <b>The wording is this session's, under Joe's word, and his to overrule</b> (D1265). Full and unwilling stay apart, as D367's
    /// panel kept them: their remedies differ — empty a store, or change what it takes.
    /// </para>
    /// </remarks>
    public string WhyItLiesOnTheGround(Goods goods)
    {
        int willing = 0;
        int full = 0;
        int unwilling = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding store = StoreBuildings[i];
            if (!store.IsStorage)
            {
                continue;
            }

            if (store.Accepts(goods))
            {
                willing++;
                if (!store.HasRoomFor(goods))
                {
                    full++;
                }
            }
            else if (store.CanEverHold(goods) && !store.Closed)
            {
                unwilling++;
            }
        }

        if (willing > full)
        {
            return "still to be carried in";
        }

        string setNotTo = unwilling switch
        {
            0 => string.Empty,
            1 => "; one more could take it but is set not to",
            _ => $"; {unwilling} more could take it but are set not to",
        };

        return (willing, unwilling) switch
        {
            (1, _) => "no room: the one store set to take it is full" + setNotTo,
            ( > 1, _) => $"no room: all {willing} stores set to take it are full" + setNotTo,
            (_, 1) => "no store is set to take it: one could, but is set not to",
            (_, > 1) => $"no store is set to take it: {unwilling} could, but each is set not to",
            _ => "nothing in the village will take it",
        };
    }

    /// <summary>Whether a reachable storage building has room for this stack's good — the one question a heap fetch asks (D371).</summary>
    public bool HasAShelf(GroundStack stack)
    {
        ArgumentNullException.ThrowIfNull(stack);
        return NearestStorageWithRoomFor(stack.Position, stack.Goods) is not null;
    }

    /// <summary>Whether somebody is already walking to the heap on this tile (D371) — a read of the errand tile, no new state.</summary>
    public bool SomebodyIsFetching(GridPos heap)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            if (villager.Alive && villager.State is VillagerState.TidyingGround or VillagerState.FetchingHerbsOffTheGround
                && villager.ErrandX == heap.X && villager.ErrandY == heap.Y)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐ The nearest heap of herbs or remedies a herbalist could carry to this hut (D1161, Joe's Willowdale note 12), or null: the hut
    /// with room on its shelf, the heap reachable and nobody already on their way to it. No store building takes either good, so
    /// <see cref="NearestGroundStack"/> never offers one; this is the hut's own errand for them. Asked by a herbalist with nothing more
    /// pressing — a village with no heaps pays one compare.
    /// </summary>
    public GroundStack? AHeapForTheHut(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        if (GroundStacks.Count == 0 || hut.Store.FreeSpace <= 0 || OnTheGround(Goods.Remedy) + OnTheGround(Goods.Herbs) == 0)
        {
            return null;
        }

        GroundStack? best = null;
        int bestCost = int.MaxValue;
        for (int i = 0; i < GroundStacks.Count; i++)
        {
            GroundStack stack = GroundStacks[i];
            if (stack.Amount <= 0 || stack.Goods is not (Goods.Remedy or Goods.Herbs) || SomebodyIsFetching(stack.Position))
            {
                continue;
            }

            int cost = TravelCost.Cost(hut.Tile, stack.Position);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = stack;
            }
        }

        return best;
    }

    public GroundStack? NearestGroundStack(GridPos from)
    {
        if (GroundStacks.Count == 0)
        {
            return null;
        }

        GroundStack? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < GroundStacks.Count; i++)
        {
            GroundStack stack = GroundStacks[i];

            // ⛔⛔ THIS STACK, TO A SHELF IT CAN REACH — the same question the haul will ask
            // (D371). D370 asked `SomewhereToPut` (storage with room, anywhere) and it was still
            // the wrong question twice over: it ignored reachability, and the pick-up takes every
            // good on the TILE in id order, so a heap of fish beside a heap of leather at a full
            // granary's door was approved for the leather, the fish was what came up, the full
            // granary was one tile away, and eight villagers cycled *fetching → walking home* at
            // its door every two ticks in Joe's year-41 log with nobody ever picking anything up.
            // `HasAShelf` is what `StoreForTheLoad` will answer for this good from this tile.
            if (!HasAShelf(stack))
            {
                continue;
            }

            // ⭐ AND ONE WALKER PER HEAP (D371) — the `SomebodyIsClearing` shape: a heap somebody
            // is already on their way to is nobody else's errand this tick.
            if (SomebodyIsFetching(stack.Position))
            {
                continue;
            }

            int cost = TravelCost.Cost(from, stack.Position);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = stack;
            }
        }

        return best;
    }
}
