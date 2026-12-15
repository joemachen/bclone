using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    /// <summary>
    /// ⭐ THE PRIEST'S DAY (7B, `specs/faith-chapel.md §5.3`): at the chapel a day at a time — the tavern keeper's day with nothing to
    /// carry. A chapel with a priest seated holds its services whether or not the priest stands in it (the tavern's rule); the day
    /// there is what the card and the map show, and what grows the priest's years.
    /// </summary>
    private static void LeadTheServices(SimWorld world, Villager villager, Workplace chapel)
    {
        villager.WorkNote = string.Empty;
        if (villager.Tile == chapel.Tile)
        {
            villager.State = VillagerState.LeadingTheServices;
            villager.ActionTicksRemaining = world.Config.TicksPerDay;
            return;
        }

        // The walk there is the congregation's walk, its chapel fixed at departure — the tavern keeper's own shape (`KeepTheTavern`).
        villager.ErrandX = chapel.Tile.X;
        villager.ErrandY = chapel.Tile.Y;
        villager.State = VillagerState.WalkingToTheService;
        Travel(world, villager, chapel.Position, VillagerState.LeadingTheServices);
    }

    /// <summary>
    /// ⭐ A SERVICE AT THE CHAPEL (7B, `faith-chapel.md §5.4`) — offered where a rest at home would begin, after the grave and before
    /// the tavern: a working-age adult at their door, empty-handed, whose home is within reach of an open chapel or church that is
    /// not their own work, and who has not been for <c>chapel_every_days</c>.
    /// </summary>
    /// <remarks>
    /// ⛔ An errand, never a rest: the walk home after it is the ordinary <see cref="GoHome"/> (HANDOFF's D513 trap). Never instead
    /// of work — asked only where the day's work has already said "home". With no chapel standing it asks nothing of the world but
    /// the walk's first test, so a village without one steps exactly as it did.
    /// </remarks>
    private static bool TryGoToTheService(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying || villager.State == VillagerState.Left)
        {
            return false;
        }

        if (villager.LastServiceDay > 0 && world.Today - villager.LastServiceDay < world.Config.ChapelEveryDays)
        {
            return false;
        }

        Household household = world.HouseholdOf(villager);
        if (!household.HasHome || villager.Tile != world.HomePlaceOf(villager))
        {
            return false;
        }

        // ⛔ Never their own chapel: a priest's chapel is their work, not their evening (the keeper's rule, `tavern.md §5.4a`).
        if (world.ChapelWithinReachOf(villager) is not Workplace chapel || !world.ChapelIsOpen(chapel)
            || chapel.Id == villager.WorkplaceId)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        villager.ErrandX = chapel.Tile.X;
        villager.ErrandY = chapel.Tile.Y;
        villager.State = VillagerState.WalkingToTheService;
        Travel(world, villager, chapel.Position, VillagerState.AtTheService);
        return true;
    }

    /// <summary>
    /// The walk to a service, a tick on (7B): to the chapel they set off for, fixed at departure. Shut or gone on the way — the
    /// priest stood down, the chapel fallen in — and the congregation turns for home; the priest's own walk to their chapel goes on.
    /// </summary>
    private static void WalkToTheService(SimWorld world, Villager villager)
    {
        Workplace? chapel = world.ChapelAt(new GridPos(villager.ErrandX, villager.ErrandY));
        bool priest = chapel is not null && villager.WorkplaceId == chapel.Id;
        if (chapel is null || (!priest && !world.ChapelIsOpen(chapel)))
        {
            villager.ErrandX = 0;
            villager.ErrandY = 0;
            GoHome(world, villager);
            return;
        }

        Travel(world, villager, chapel.Position, priest ? VillagerState.LeadingTheServices : VillagerState.AtTheService);
    }

    /// <summary>
    /// Arrived on the chapel's errand (7B): a villager sits through the service, counted; the priest begins a day at their chapel.
    /// False for any other arrival.
    /// </summary>
    private static bool ArriveAtTheChapel(SimWorld world, Villager villager, VillagerState onArrival)
    {
        switch (onArrival)
        {
            case VillagerState.AtTheService:
            {
                Workplace? chapel = world.ChapelAt(new GridPos(villager.ErrandX, villager.ErrandY));
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                if (chapel is null || !world.ChapelIsOpen(chapel))
                {
                    GoHome(world, villager);
                    return true;
                }

                world.AttendTheService(villager, chapel);
                villager.State = VillagerState.AtTheService;
                villager.ActionTicksRemaining = world.Config.ChapelSitTicks;
                return true;
            }

            case VillagerState.LeadingTheServices:
                villager.ErrandX = 0;
                villager.ErrandY = 0;
                if (WorkplaceOf(world, villager) is { Kind: JobKind.Priest, IsSite: false } chapelOfTheirs)
                {
                    LeadTheServices(world, villager, chapelOfTheirs);
                    return true;
                }

                GoHome(world, villager);
                return true;

            default:
                return false;
        }
    }
}
