using System.Text.Json.Nodes;
using Kith.Sim.Persistence;

namespace Kith.Sim.World;

/// <summary>The four ways a tile has neighbours — north is −Y, as everywhere in this game.</summary>
public enum Compass
{
    North = 0,
    East = 1,
    South = 2,
    West = 3,
}

/// <summary>What stands in the way of a building's front (`specs/doors.md §4.3`), or nothing.</summary>
public enum DoorBlock
{
    None,

    /// <summary>The map ends there.</summary>
    Edge,

    /// <summary>Ground nobody can walk — water with no deck over it.</summary>
    Water,

    /// <summary>Something stands on it.</summary>
    Built,

    /// <summary>A fence runs between the building and it.</summary>
    Fence,

    /// <summary>Free ground the village does not reach.</summary>
    Unreached,
}

/// <summary>
/// ⭐ A building's door (D619–D621, `specs/doors.md §4.2–§4.3`): the tile of the building it opens from, the free tile
/// outside it, and which way it faces — <b>derived from the footprint and what stands round it, never stored, never
/// hashed</b> (D335: it restates the world).
/// </summary>
/// <param name="Tile">The building's own tile the door is in.</param>
/// <param name="Doorstep">The tile outside it, one step <paramref name="Faces"/> of <paramref name="Tile"/>.</param>
/// <param name="Faces">Which way the door opens.</param>
/// <param name="Front">Which way the building's front faces — the door's way unless the front could not open.</param>
/// <param name="FrontBlockedBy">Why the front could not open, or <see cref="DoorBlock.None"/>.</param>
/// <param name="FrontStep">The tile in front of the front's middle — the one <paramref name="FrontBlockedBy"/> is about.</param>
/// <param name="Shut">No side opens onto ground the village reaches: the door stands on the front, and nobody can use it.</param>
public readonly record struct Door(
    GridPos Tile,
    GridPos Doorstep,
    Compass Faces,
    Compass Front,
    DoorBlock FrontBlockedBy,
    GridPos FrontStep,
    bool Shut);

/// <summary>
/// Where a building's door was on the day it was raised (D1392, `doors.md §13`): its tile and the way it opened. Kept and saved, where a
/// <see cref="Door"/> is worked out — the view lays the building out by it, so a door that moves turns no roof round.
/// </summary>
public readonly record struct DoorPlace(GridPos Tile, Compass Faces)
{
    internal static JsonObject? ToSave(DoorPlace? door) =>
        door is DoorPlace d ? new JsonObject { ["x"] = d.Tile.X, ["y"] = d.Tile.Y, ["faces"] = SaveWriter.Enum(d.Faces) } : null;

    /// <summary>The building's own, or none: a save from before it was kept (the village gives it the door it has as it is read).</summary>
    internal static DoorPlace? FromSave(SaveReader building) =>
        building.NullableObject("door_as_raised") is SaveReader d ? new DoorPlace(new GridPos(d.Int("x"), d.Int("y")), d.Enum<Compass>("faces")) : null;
}
