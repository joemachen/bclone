using System.Text.Json.Nodes;
using Kith.Sim.Persistence;
using Kith.Sim.Core;

namespace Kith.Sim.World;

/// <summary>
/// The hall the village raised to the people who founded it (`specs/town-hall.md`, D251, D252).
/// </summary>
/// <remarks>
/// <para>
/// <b>⭐ A FIFTH THING A BUILDING CAN BE</b> — not a store, not a workplace, not a home, not a
/// library. It holds no goods, employs nobody, houses nobody and shelves no techniques.
/// <b>Its entire output is information about the village itself</b>, which is why the sim's copy
/// of it is this small: <em>everything the tabs will show is already in the world</em>, and the
/// building is the door rather than the filing cabinet.
/// </para>
/// <para>
/// <b>⛔ ONE, EVER</b> (D38 — `building-placement.md` has listed the town hall as <em>the</em>
/// example of a build-once building since long before one existed). It is therefore held as a
/// nullable field on <c>SimWorld</c> rather than in a list: <b>a list that can only hold one thing
/// is a list somebody will eventually put two things in.</b>
/// </para>
/// <para>
/// ⚠️ <b>Nothing here grants anything, and that is load-bearing rather than a scope choice</b>
/// (`tech-tree.md §7f.1`). The day this type gains a property the sim reads for a bonus, the
/// collections have become the ratchet §11 exists to prevent.
/// </para>
/// </remarks>
public sealed class TownHall
{
    private Point _position;

    /// <summary>Where it stands.</summary>
    /// <remarks>
    /// <b>⚠️ <c>init</c> for building it, <see cref="MoveTo"/> for moving it</b> — the same split
    /// the library carries. <b>Moving it is the answer to putting it in the wrong place</b>, and
    /// the reason demolishing it does not re-offer the gift: <em>the founders only die once.</em>
    /// </remarks>
    public required Point Position { get => _position; init => _position = value; }

    /// <summary>Which tile this building is filed under — derived, never stored (D329).</summary>
    /// <remarks>
    /// ⛔ <b>Everything that asks the cost field or the map asks THIS.</b> Terrain, zones and
    /// travel cost stay tile-indexed for ever and deliberately (`specs/gridless.md §10.2`, Joe's
    /// call), so the grid did not go away — it stopped being where things ARE and became what the
    /// ground is like. <b>Derived rather than stored, or it is a second copy to keep in step</b>,
    /// which is this project's recurring bug.
    /// </remarks>
    public GridPos Tile => _position.ToTile();

    /// <summary>Which way it is turned, and the ground it stands on (D325).</summary>
    /// <remarks>
    /// ⭐ Given for the same reason a workplace and a store have one: **so a multi-tile row of this
    /// kind works the day a modder types it**, rather than being the one building class that
    /// silently ignores its own `extent` column. One tile and unturned today.
    /// </remarks>
    public Angle Facing { get => _facing; init => _facing = value; }

    private Angle _facing;

    public int ExtentWidth { get; init; } = 1;

    public int ExtentHeight { get; init; } = 1;

    public Footprint Footprint => new()
    {
        Origin = _position,
        Width = ExtentWidth,
        Height = ExtentHeight,
        Facing = Facing,
    };

    /// <summary>Move it. Only a finished relocation may.</summary>
    internal void MoveTo(Point to, Angle facing) => (_position, _facing) = (to, facing);

    /// <summary>What the village calls it.</summary>
    public required string Name { get; init; }

    /// <summary>The tick it began standing.</summary>
    /// <remarks>
    /// <b>The one fact about the building that is not about the village</b>, and it is here because
    /// the collections tab (slice 2) is a list of dates and this is the date the list itself
    /// begins. ⚠️ It is <b>not</b> the date the founders died — that is
    /// <c>SimWorld.SaidTheFoundersAreGone</c>'s moment, and the two are separated by however long
    /// the player took to place it and the builders took to raise it.
    /// </remarks>
    public required ulong RaisedAtTick { get; init; }

    /// <summary>
    /// ⭐ The door it had as it was raised, or as it was moved to where it stands (D1392, `doors.md §13`): the view lays it out by this, so a
    /// door that goes to another wall turns no roof round. None for a building with no door.
    /// </summary>
    /// <remarks>⛔ Saved and never hashed: nothing in the sim reads it (`SimWorld.DoorAsRaised.cs`).</remarks>
    public DoorPlace? DoorAsRaised { get; internal set; }

    /// <summary>The tick the builders last mended it, or 0 never (`building-condition.md §4.1`). The hall's row never wears; kept so every standing thing answers the same questions.</summary>
    public ulong RepairedAtTick { get; set; }

    internal JsonObject ToSave() => new()
    {
        ["at"] = SaveWriter.Point(Position),
        ["facing"] = SaveWriter.Angle(Facing),
        ["width"] = ExtentWidth,
        ["height"] = ExtentHeight,
        ["name"] = Name,
        ["raised_at"] = SaveWriter.Hex(RaisedAtTick),
        ["repaired_at"] = SaveWriter.Hex(RepairedAtTick),
        ["door_as_raised"] = DoorPlace.ToSave(DoorAsRaised), // D1392: optional, so an older save reads none
    };

    /// <param name="save">The hall's object in the save.</param>
    /// <param name="buildings">Today's catalogue — a hall saved as <i>"town hall 1"</i> reads <i>"town hall"</i> (D1296).</param>
    internal static TownHall FromSave(SaveReader save, BuildingsCatalog buildings) => new()
    {
        Position = save.Point("at"),
        Facing = save.Angle("facing"),
        ExtentWidth = save.Int("width"),
        ExtentHeight = save.Int("height"),
        Name = buildings.NameAsItReadsToday(BuildingKind.TownHall, save.String("name")),
        RaisedAtTick = save.ULong("raised_at"),
        RepairedAtTick = save.ULong("repaired_at"),
        DoorAsRaised = DoorPlace.FromSave(save),
    };
}
