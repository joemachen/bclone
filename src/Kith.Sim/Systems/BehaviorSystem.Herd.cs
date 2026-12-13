using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

/// <summary>
/// ⭐ The herdsman (D593, commit 3 of `specs/trade.md §11`; `specs/livestock.md §0.1`): cut and carry hay in the
/// growing seasons, feed it out in winter, cull what the pasture cannot hold.
/// </summary>
/// <remarks>
/// <para>
/// One trade, two seasonal faces (`livestock.md §6.4`), and the farmer's shapes reused rather than new machinery: a
/// cut tile is a reaped tile (<c>reap_ticks</c>, tool and vigour), and the armful goes home on the ordinary haul errand —
/// hay is kept only by a barn, so the nearest store that takes it is the barn.
/// </para>
/// <para>
/// Each state is one errand, walked and then worked, as the farmer's <c>Reaping</c> is: <c>CuttingHay</c> at a pasture
/// tile, <c>FetchingHay</c> at the barn, <c>FeedingTheHerd</c> out on the pasture — outdoors, where D53's cold counts —
/// and <c>Culling</c> at the barn — and since W10 <c>Shearing</c>, a head at a time, in summer: at the fold since D1064.
/// </para>
/// </remarks>
public sealed partial class BehaviorSystem
{
    /// <summary>A herdsman's day: a cull owed first, then winter's feeding, then the growing seasons' hay.</summary>
    /// <returns>Whether an errand was begun.</returns>
    private static bool TryKeepTheHerd(SimWorld world, Villager villager, Workplace barn)
    {
        // ⭐ Only with room in the barn for what the cull gives (D1184, `food-reaches-the-table.md §3.4`): a full barn waits on the
        // carrying, and he carries it himself below, after the herd's work.
        if (world.CullIsOwed(barn) && world.RoomForTheCull(barn))
        {
            villager.WorkNote = string.Empty;
            villager.State = VillagerState.Culling;
            Travel(world, villager, barn.Position, VillagerState.Culling);
            return true;
        }

        // ⭐ Summer's first work at a sheep barn (W10, §5.3): the shearing, before the hay — as the cull comes first. Out on the
        // pasture (D1059, Joe: *"i havent seen any workers in the sheep field"*), ⭐ AT THE FOLD since D1064 (Joe: *"Yes, the fold"*):
        // he stands at its gate and the next head in the order comes to him — no walk between sheep, one place for him and it.
        if (world.HeadToShear(barn, villager) is not null)
        {
            villager.WorkNote = string.Empty;
            villager.State = VillagerState.Shearing;
            GoToShear(world, villager, barn);
            return true;
        }

        if (world.HerdWantsFeeding(barn))
        {
            villager.WorkNote = string.Empty;
            villager.State = VillagerState.FetchingHay;
            Travel(world, villager, barn.Position, VillagerState.FetchingHay);
            return true;
        }

        if (world.NextPastureToCut(barn) is GridPos tile)
        {
            villager.WorkNote = string.Empty;
            villager.ErrandX = tile.X;
            villager.ErrandY = tile.Y;
            villager.State = VillagerState.CuttingHay;
            Travel(world, villager, tile, VillagerState.CuttingHay);
            return true;
        }

        // ⭐ THEN HE CARRIES THE BARN'S OWN BUFFER (W10, D1044) — the fleeces, the cull's meat and hides — as a hunter, a fisher and
        // a farmer clear theirs (D370: *"first and foremost the fisherman's job"*). Until D1044 only a spare marketer cleared a
        // barn, and in a market village none is ever spare: Joe's Ashbourne, run six years with sheep, held 98 fleeces in its
        // barn and none in any store, so the tailor never sewed a wool coat. Asked last, so the herd's own work comes first.
        if (TryClearOwnBuffer(world, villager, barn, onlyWhenFull: false))
        {
            return true;
        }

        villager.WorkNote = barn.HerdHead <= 0
            ? $"{barn.Name} has no herd yet — a boat brings the first beasts."
            : world.Zones.WorkGroundTiles(barn.Id) == 0
                ? $"{barn.Name} has no pasture — paint some for it."
                : world.Clock.IsWinter
                    ? $"The herd at {barn.Name} has its hay out."
                    : $"The hay for {barn.Name}'s winter is in.";
        return false;
    }

    /// <summary>
    /// ⭐ THE HERDSMAN AMONG HIS HERD (D1060, Joe: *"the herdsmen should 'tend' their livestock"*; `warm-clothing.md §12.4` call 14):
    /// with the herd's work done, he goes home to wait as before — and as a rest spell at home ends, spring to autumn, he walks out
    /// to a beast where it grazes and stands with it a day, then home to rest again: <i>tend, walk back, rest, tend</i>, the
    /// farmer's shape (D511). Cattle and sheep alike. The look only: it makes and changes nothing.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Not straight from the herd's branch, one beast after the next</b> — the first build did that, and on his Ashbourne the
    /// two hands sheared <b>19 of 32</b> (32 without it): always deciding again, a herdsman was the one in his household free every
    /// few ticks, so he took its fetches — 102 of the summer's 238 hand-ticks — which come before any job. Home between tends, the
    /// household's day is what it was.
    /// </remarks>
    /// <returns>Whether he set out.</returns>
    private static bool TryTendTheHerdAfterARest(SimWorld world, Villager villager)
    {
        return villager.State == VillagerState.Resting && TrySetOutToTend(world, villager);
    }

    /// <summary>
    /// ⭐ STAYING OUT WITH THE FLOCK (D1065, Joe: <i>"stay out with the flock"</i>; <c>herd_stays_out</c>): with nothing owed his herd,
    /// spring to autumn, a herdsman goes on to another beast where it grazes instead of walking home — so he is seen among his herd
    /// whenever its work is done, not only as a rare rest at home ends (D1060 measured none in a year on the save Joe played).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>His household's ordinary errands are kept off him while he is out</b> (<see cref="IsOutWithTheFlock"/>): D1060's first
    /// build, deciding again every few ticks, took his household's fetches and sheared 19 of 32. Eating, the cold and a house about to
    /// run dry still reach him wherever he stands — they are asked before any of this (<c>ActOne</c>).
    /// </remarks>
    /// <returns>Whether he went on to a beast.</returns>
    private static bool TryStayOutWithTheFlock(SimWorld world, Villager villager) =>
        world.Config.HerdStaysOut && TrySetOutToTend(world, villager);

    /// <summary>Whether a herdsman has just stood a day with a beast, with <c>herd_stays_out</c> on — so the errands are not his.</summary>
    private static bool IsOutWithTheFlock(SimWorld world, Villager villager) =>
        world.Config.HerdStaysOut && villager.State == VillagerState.TendingTheHerd;

    /// <summary>
    /// ⭐ KEPT FOR THE SHEARING (D1066, Joe: <i>"Build both"</i>; <c>shear_errand_hold_days</c>): a herdsman of a fleeced flock takes
    /// no household errand from that many days before summer until the flock is shorn. On his Ashbourne's second summer both hands
    /// set off in spring's last days for a store across the valley — two trips back to back for one — and the shearing waited for
    /// them until summer's day 22: 21 of 33 shorn.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Only a new errand is refused</b>: one under way (<c>FetchingFromStore</c> re-plans in <c>ActOne</c>) goes on, and an
    /// armful bound home goes home. The household's others fetch instead (<c>PlanFetch</c>'s spare hand first), and the hunger
    /// emergency (<c>TryEmergencyRestock</c>) is asked before any of this, so a herdsman living alone still eats.
    /// </remarks>
    private static bool KeptForTheShearing(SimWorld world, Villager villager)
    {
        int days = world.Config.ShearErrandHoldDays;
        if (days <= 0 || WorkplaceOf(world, villager) is not { Kind: JobKind.Herdsman, IsSite: false, HerdHead: > 0 } barn
            || world.AnimalOf(barn) is not { FleecePerHead: > 0 })
        {
            return false;
        }

        SimClock clock = world.Clock;
        return world.ShearIsOwed(barn)
            || (clock.Season == Season.Spring && clock.DayOfSeason > world.Config.DaysPerSeason - days);
    }

    /// <summary>Out to a beast of his herd where it grazes, to stand a day with it — spring to autumn, empty-handed, a herd to tend.</summary>
    private static bool TrySetOutToTend(SimWorld world, Villager villager)
    {
        if (world.Config.HerdTendTicks <= 0 || world.Clock.IsWinter || !villager.CanWork
            || villager.IsCarrying || WorkplaceOf(world, villager) is not { Kind: JobKind.Herdsman, IsSite: false, HerdHead: > 0 } barn)
        {
            return false;
        }

        // A beast of the herd by the hand and the tick, scattered — the same every run, another each time. (A plain sum of the two
        // fell in step with his walk-and-rest and sent him to one beast all summer.) ⭐ One standing where he cannot work (a few of
        // a flock do), the next in the flock's numbering (D1066): he gave up and walked home, a sixth of the time on the tests' barn.
        int first = (int)(SimWorld.HerdScatter(villager.Id, unchecked((int)world.Tick)) % (uint)barn.HerdHead);
        GridPos? found = null;
        for (int k = 0; k < barn.HerdHead && found is null; k++)
        {
            found = world.WhereToTend(barn, (first + k) % barn.HerdHead);
        }

        if (found is not GridPos beast)
        {
            return false;
        }

        villager.WorkNote = string.Empty;
        villager.ErrandX = beast.X;
        villager.ErrandY = beast.Y;
        villager.State = VillagerState.TendingTheHerd;
        Travel(world, villager, beast, VillagerState.TendingTheHerd);
        return true;
    }

    /// <summary>
    /// To the fold to shear the next head (D1064) — or the barn, with no workable pasture. The spot is the errand, so a broken-off
    /// walk goes back to it; already there, he arrives at once and the next sheep is under his hands.
    /// </summary>
    private static void GoToShear(SimWorld world, Villager villager, Workplace barn)
    {
        GridPos spot = world.ShearingFold(barn) ?? barn.Tile;
        villager.ErrandX = spot.X;
        villager.ErrandY = spot.Y;
        Travel(world, villager, spot, VillagerState.Shearing);
    }

    /// <summary>On arriving for a herdsman's errand: begin the work there, or take the armful.</summary>
    /// <returns>Whether this was a herdsman's arrival.</returns>
    private static bool ArriveToKeepTheHerd(SimWorld world, Villager villager, VillagerState onArrival)
    {
        switch (onArrival)
        {
            case VillagerState.CuttingHay:
                villager.State = VillagerState.CuttingHay;
                villager.ActionTicksRemaining = world.BeginWork(villager, JobKind.Herdsman, world.Config.ReapTicks);
                return true;

            case VillagerState.Culling:
                villager.State = VillagerState.Culling;
                villager.ActionTicksRemaining = world.BeginWork(villager, JobKind.Herdsman, world.Config.CullTicks);
                return true;

            case VillagerState.Shearing:
                villager.State = VillagerState.Shearing;
                villager.ActionTicksRemaining = world.BeginWork(villager, JobKind.Herdsman, world.Config.ShearTicks);
                return true;

            case VillagerState.FetchingHay:
                if (WorkplaceOf(world, villager) is not Workplace barn
                    || world.BarnStoreOf(barn) is not StoreBuilding store
                    || world.WhereTheHayGoesOut(barn) is not GridPos pasture)
                {
                    Decide(world, villager);
                    return true;
                }

                int armful = Math.Min(SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity), store.Store[Goods.Hay]);
                if (armful <= 0 || !store.Store.TryTake(Goods.Hay, armful))
                {
                    Decide(world, villager);
                    return true;
                }

                villager.Carried.Receive(Goods.Hay, armful);
                villager.ErrandX = pasture.X;
                villager.ErrandY = pasture.Y;
                villager.State = VillagerState.FeedingTheHerd;
                Travel(world, villager, pasture, VillagerState.FeedingTheHerd);
                return true;

            case VillagerState.FeedingTheHerd:
                villager.State = VillagerState.FeedingTheHerd;
                villager.ActionTicksRemaining = world.BeginWork(villager, JobKind.Herdsman, world.Config.HayFeedTicks);
                return true;

            // A day among the herd (D1060) — the farmer's tending's shape (D511): no work begun, no skill, nothing made. Winter
            // come while he walked, the hay is the herd's work: the day asked again.
            case VillagerState.TendingTheHerd:
                if (world.Clock.IsWinter)
                {
                    villager.ErrandX = 0;
                    villager.ErrandY = 0;
                    Decide(world, villager);
                    return true;
                }

                villager.State = VillagerState.TendingTheHerd;
                villager.ActionTicksRemaining = world.Config.HerdTendTicks;
                return true;

            default:
                return false;
        }
    }

    /// <summary>When a herdsman's work is done: the cut armful goes home, the hay is out, the beast is culled.</summary>
    /// <returns>Whether this was a herdsman's work.</returns>
    private static bool FinishKeepingTheHerd(SimWorld world, Villager villager)
    {
        switch (villager.State)
        {
            case VillagerState.CuttingHay:
            {
                var cut = new GridPos(villager.ErrandX, villager.ErrandY);
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                if (WorkplaceOf(world, villager) is not Workplace barn || world.NextPastureToCut(barn) is null)
                {
                    Decide(world, villager);
                    return true;
                }

                world.PassTheCutTile(barn, cut);
                int hay = world.YieldFor(villager, JobKind.Herdsman, world.Config.HayPerTile) * villager.Vigour / 100; // good hay (W5)
                villager.Carried.Receive(Goods.Hay, hay < 1 ? 1 : hay);
                world.MadeAt(barn, Goods.Hay, hay < 1 ? 1 : hay);
                villager.State = VillagerState.HaulingToStore;
                HaulOrSetDown(world, villager);
                return true;
            }

            case VillagerState.FeedingTheHerd:
            {
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                int hay = villager.Carried.TakeAll(Goods.Hay);
                if (WorkplaceOf(world, villager) is Workplace barn)
                {
                    barn.HayPutOut += hay;
                }

                Decide(world, villager);
                return true;
            }

            case VillagerState.Culling:
                if (WorkplaceOf(world, villager) is Workplace herd)
                {
                    world.CullABeast(herd);
                }

                Decide(world, villager);
                return true;

            // Tended — then the day asked again: the herd's work if any has come, else another beast.
            case VillagerState.TendingTheHerd:
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                Decide(world, villager);
                return true;

            // A head shorn, then the day asked again — the next head if the flock is still owed and nothing comes first.
            case VillagerState.Shearing:
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                if (WorkplaceOf(world, villager) is Workplace flock)
                {
                    world.ShearAHead(flock);
                }

                Decide(world, villager);
                return true;

            default:
                return false;
        }
    }

    private static bool IsHerding(VillagerState state) =>
        state is VillagerState.CuttingHay or VillagerState.FetchingHay or VillagerState.FeedingTheHerd
            or VillagerState.Culling or VillagerState.Shearing or VillagerState.TendingTheHerd;
}
