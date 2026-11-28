using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

/// <summary>
/// ⭐ THE HERBALIST'S YEAR (W6 piece 2, `specs/health.md §6.2–6.3`; Joe's calls 7, 8 and 10, D954): herbs carried home first;
/// then a remedy made while the hut has herbs and the shelf room; then, spring to autumn, herbs gathered in the woods of the
/// hut's ring while under their limit; otherwise a laborer between (the groundskeeper's shape, D915). The tending comes first
/// of all in winter (step 4).
/// </summary>
public sealed partial class BehaviorSystem
{
    /// <summary>What a herbalist helping out says on their card: why they are not at the hut.</summary>
    internal const string NothingForTheHerbalist =
        "The shelf is stocked and the herbs are in — helping out until the hut wants them again.";

    /// <summary>The herbalist's day — true when it found them something of the hut's to do; otherwise false, touching nothing.</summary>
    private static bool KeepTheHerbs(SimWorld world, Villager villager, Workplace hut)
    {
        // ⭐ The fevered first, in any season (step 4): the one already chosen, or the next.
        if (TendTheSick(world, villager, hut))
        {
            return true;
        }

        // Herbs in hand — or a remedy nobody needed after all — go to the shelf before anything else.
        if (villager.Carried[Goods.Herbs] > 0 || villager.Carried[Goods.Remedy] > 0)
        {
            villager.WorkNote = string.Empty;
            if (villager.Tile == hut.Tile)
            {
                PutTheHerbsAway(villager, hut);
            }
            else
            {
                villager.State = VillagerState.CarryingHerbs;
                Travel(world, villager, hut.Position, VillagerState.CarryingHerbs);
                return true;
            }
        }

        // A remedy, while the hut has herbs for one and the shelf room (W1's row, kept at the hut).
        if (world.WhyTheBatchWaits(hut) is null)
        {
            villager.WorkNote = string.Empty;
            world.SetBatchOf(villager, JobKind.Herbalist);
            if (villager.Tile == hut.Tile)
            {
                BeginBatches(world, villager);
            }
            else
            {
                villager.State = VillagerState.TravelingToABatch;
                Travel(world, villager, hut.Position, VillagerState.WorkingABatch);
            }

            return true;
        }

        // Herbs, spring to autumn, while the village wants more and the ring has woods to give them.
        if (SeasonRules.IsGatherable(world.Clock.Season) && !world.LimitIsMet(Goods.Herbs) && world.HerbsAGatherAt(hut) > 0)
        {
            villager.WorkNote = string.Empty;
            GridPos patch = world.AGatheringTileFor(hut, villager);
            villager.ErrandX = patch.X;
            villager.ErrandY = patch.Y;
            if (villager.Tile == patch)
            {
                BeginGatheringHerbs(world, villager);
            }
            else
            {
                villager.State = VillagerState.WalkingToTheHerbs;
                if (patch == hut.Tile)
                {
                    Travel(world, villager, hut.Position, VillagerState.GatheringHerbs);
                }
                else
                {
                    Travel(world, villager, patch, VillagerState.GatheringHerbs);
                }
            }

            return true;
        }

        // ⭐ In winter, while fever is on, never a laborer between: at the hut, ready (Joe's call 13(a), D960 — "Yes, (a)"). D959
        // measured why: two thirds of a fever's wait was the herbalist's walk back from helping out to fetch a remedy.
        if (world.Config.FeverOn && world.Clock.Season == Season.Winter)
        {
            villager.WorkNote = string.Empty;
            if (villager.Tile == hut.Tile)
            {
                WaitAtTheHut(villager);
            }
            else
            {
                villager.State = VillagerState.WaitingAtTheHut;
                Travel(world, villager, hut.Position, VillagerState.WaitingAtTheHut);
            }

            return true;
        }

        return false;
    }

    /// <summary>A tick's wait at the hut — asked again on the next, so a fever is seen the tick it begins (call 13).</summary>
    private static void WaitAtTheHut(Villager villager)
    {
        villager.State = VillagerState.WaitingAtTheHut;
        villager.ActionTicksRemaining = 1;
    }

    private static void BeginGatheringHerbs(SimWorld world, Villager villager)
    {
        villager.State = VillagerState.GatheringHerbs;
        villager.ActionTicksRemaining = world.BeginWork(villager, JobKind.Herbalist, world.Config.GatherTicks);
    }

    /// <summary>A gather done: the herbs the ring is worth into their arms, as much as their strength brings, and back to the hut.</summary>
    private static void FinishGatheringHerbs(SimWorld world, Villager villager)
    {
        if (WorkplaceOf(world, villager) is not { Kind: JobKind.Herbalist, IsSite: false } hut)
        {
            GoHome(world, villager);
            return;
        }

        int perTrip = world.HerbsAGatherAt(hut);
        int herbs = perTrip * villager.Vigour / 100;
        if (herbs < 1 && perTrip > 0)
        {
            herbs = 1;
        }

        villager.Carried.Receive(Goods.Herbs, herbs);
        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "behavior", $"{villager.Name} gathered {herbs} herbs for {hut.Name} — {world.Clock}.");
        }

        villager.State = VillagerState.CarryingHerbs;
        Travel(world, villager, hut.Position, VillagerState.CarryingHerbs);
    }

    private static void PutTheHerbsAway(Villager villager, Workplace hut)
    {
        foreach (Goods kept in new[] { Goods.Herbs, Goods.Remedy })
        {
            int held = villager.Carried[kept];
            if (held > 0 && villager.Carried.TryTake(kept, held))
            {
                hut.Store.Receive(kept, held);
            }
        }
    }

    /// <summary>On arrival: at the ring tile, the gather begun; at the hut with herbs, put on the shelf and the day goes on.</summary>
    private static bool ArriveOnTheHerbalistsErrand(SimWorld world, Villager villager, VillagerState onArrival)
    {
        if (onArrival == VillagerState.GatheringHerbs)
        {
            BeginGatheringHerbs(world, villager);
            return true;
        }

        if (onArrival is VillagerState.FetchingARemedy or VillagerState.WaitingAtTheHut)
        {
            Decide(world, villager);
            return true;
        }

        if (onArrival is VillagerState.WalkingToTheSick)
        {
            if (world.FindVillager(villager.TendingWhom) is Villager patient && NeedsTending(patient))
            {
                SitWith(world, villager, patient);
            }
            else
            {
                villager.TendingWhom = 0;
                Decide(world, villager);
            }

            return true;
        }

        if (onArrival != VillagerState.CarryingHerbs)
        {
            return false;
        }

        if (WorkplaceOf(world, villager) is { Kind: JobKind.Herbalist, IsSite: false } hut)
        {
            PutTheHerbsAway(villager, hut);
        }

        Decide(world, villager);
        return true;
    }

    /// <summary>
    /// ⭐ TENDING (step 4, `health.md §6.3`; Joe's call 6): someone fevered and untended, nobody on the way to them, and a remedy on
    /// the shelf or in hand — the weak first, then the soonest to their crisis, then the nearest. A remedy fetched from the hut,
    /// carried to their home, a day at the bedside.
    /// </summary>
    private static bool TendTheSick(SimWorld world, Villager villager, Workplace hut)
    {
        Villager? patient = villager.TendingWhom != 0 ? world.FindVillager(villager.TendingWhom) : null;
        if (patient is not null && !NeedsTending(patient))
        {
            patient = null;
        }

        bool carrying = villager.Carried[Goods.Remedy] > 0;
        if (patient is null && (carrying || hut.Store[Goods.Remedy] > 0))
        {
            patient = TheNextToTend(world, villager);
        }

        if (patient is null)
        {
            villager.TendingWhom = 0;
            return false;
        }

        villager.TendingWhom = patient.Id;
        villager.WorkNote = string.Empty;
        if (!carrying)
        {
            if (villager.Tile != hut.Tile)
            {
                villager.State = VillagerState.FetchingARemedy;
                Travel(world, villager, hut.Position, VillagerState.FetchingARemedy);
                return true;
            }

            if (!hut.Store.TryTake(Goods.Remedy, 1))
            {
                villager.TendingWhom = 0;
                return false;
            }

            villager.Carried.Receive(Goods.Remedy, 1);
        }

        Point home = world.RestingPoint(patient);
        if (villager.Tile == home.ToTile())
        {
            SitWith(world, villager, patient);
            return true;
        }

        villager.State = VillagerState.WalkingToTheSick;
        Travel(world, villager, home, VillagerState.WalkingToTheSick);
        return true;
    }

    private static bool NeedsTending(Villager patient) => patient.Alive && patient.FeverDay > 0 && patient.TendedBy == 0;

    /// <summary>The weak before the well, then the soonest to their crisis (the longest fevered), then the nearest, then by id.</summary>
    private static Villager? TheNextToTend(SimWorld world, Villager herbalist)
    {
        var taken = new HashSet<int>();
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            if (world.Villagers[i] is { Alive: true, TendingWhom: > 0 } other && other.Id != herbalist.Id)
            {
                taken.Add(other.TendingWhom);
            }
        }

        Villager? best = null;
        (int Weak, int Day, int Walk, int Id) bestKey = default;
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager v = world.Villagers[i];
            if (!NeedsTending(v) || taken.Contains(v.Id))
            {
                continue;
            }

            int walk = world.TravelCost.TicksBetween(herbalist.Tile, world.RestingPoint(v).ToTile());
            var key = (world.IsWeakAgainstFever(v) ? 0 : 1, -v.FeverDay, walk, v.Id);
            if (best is null || key.CompareTo(bestKey) < 0)
            {
                best = v;
                bestKey = key;
            }
        }

        return best;
    }

    /// <summary>
    /// ⭐ At the bedside: the remedy given, the patient tended — up in half the time left, and never dying of it — and a day sat
    /// with them (a master in less, `WorkTicksFor`).
    /// </summary>
    private static void SitWith(SimWorld world, Villager herbalist, Villager patient)
    {
        herbalist.Carried.TryTake(Goods.Remedy, 1);
        if (NeedsTending(patient))
        {
            patient.TendedBy = herbalist.Id;
            int daysLeft = Math.Max(0, world.Config.FeverDays - patient.FeverDay);
            int halved = daysLeft * world.TendedDaysLeftPercent() / 100;
            patient.FeverDay = world.Config.FeverDays - halved;
            if (patient.State == VillagerState.SickInBed)
            {
                patient.ActionTicksRemaining = Math.Min(patient.ActionTicksRemaining, (halved + 1) * world.Config.TicksPerDay);
            }

            world.SayTheyAreTended(herbalist, patient);
        }

        herbalist.State = VillagerState.TendingTheSick;
        herbalist.ActionTicksRemaining = world.BeginWork(herbalist, JobKind.Herbalist, world.Config.TicksPerDay);
    }

    /// <summary>Mid-walk: the herbalist's legs, re-asked from where they stand (the ring tile fixed at departure).</summary>
    private static bool WalkOnTheHerbalistsErrand(SimWorld world, Villager villager)
    {
        switch (villager.State)
        {
            case VillagerState.WalkingToTheHerbs:
                Travel(world, villager, new GridPos(villager.ErrandX, villager.ErrandY), VillagerState.GatheringHerbs);
                return true;

            case VillagerState.CarryingHerbs:
            case VillagerState.FetchingARemedy:
            case VillagerState.WaitingAtTheHut:
                if (WorkplaceOf(world, villager) is { Kind: JobKind.Herbalist, IsSite: false } hut)
                {
                    Travel(world, villager, hut.Position, villager.State);
                }
                else
                {
                    GoHome(world, villager);
                }

                return true;

            case VillagerState.WalkingToTheSick:
                if (world.FindVillager(villager.TendingWhom) is Villager patient && NeedsTending(patient))
                {
                    Travel(world, villager, world.RestingPoint(patient), VillagerState.WalkingToTheSick);
                }
                else
                {
                    villager.TendingWhom = 0;
                    Decide(world, villager);
                }

                return true;

            default:
                return false;
        }
    }
}
