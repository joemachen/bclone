using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The door each building had as it was raised (D1392, `doors.md §13`; one of the four small faults Joe asked for first: a door
/// may move, and its building does not turn round with it). A door is derived and moves with the ground round it (§4.3); a
/// roof does not, so what the view lays a building out by is kept with the building.
/// </summary>
/// <remarks>
/// ⛔ Saved and never hashed, as <see cref="Workplace.RaisedFromSiteId"/> is (D1387): nothing in the sim reads it. ⛔ Written once, on the
/// day the building is marked, raised or read from a save without it, and never kept up with the door.
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>
    /// Every building without one is given the door it has today: a site as it is marked, a founders' building or one laid out free as it
    /// stands, and all of an older save's as it is read — so they go on looking as they look.
    /// </summary>
    private void KeepTheDoorsAsRaised()
    {
        foreach (Workplace workplace in Workplaces)
        {
            workplace.DoorAsRaised ??= PlaceOf(DoorOf(workplace));
        }

        foreach (StoreBuilding store in StoreBuildings)
        {
            store.DoorAsRaised ??= PlaceOf(DoorOf(store));
        }

        foreach (Library library in Libraries)
        {
            library.DoorAsRaised ??= PlaceOf(DoorOf(library));
        }

        if (TownHall is TownHall hall)
        {
            hall.DoorAsRaised ??= PlaceOf(DoorOf(hall));
        }

        static DoorPlace? PlaceOf(Door? door) => door is Door d ? new DoorPlace(d.Tile, d.Faces) : null;
    }
}
