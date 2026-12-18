using System.Text.Json.Nodes;
using Kith.Sim.Persistence;
using Kith.Sim.Core;

namespace Kith.Sim.World;

/// <summary>
/// A monument — <b>a building that stands and is named</b> (W12, `specs/gifts.md §5.2`, D1114): the Shining Rock.
/// </summary>
/// <remarks>
/// <para>
/// <b>⭐ AN EIGHTH THING A BUILDING CAN BE</b> — not a store, a workplace, a home, a library, the hall, a well or a bridge.
/// Nobody works, lives, stores or draws water there. What it does is <b>be heard of</b>: while one stands, the carter has
/// word to answer and bands come more often (`nomads_rock_years_between_floor`). The well's shape, for the well's reason: a
/// list with a kind on each, so a modder's monument reports its own row.
/// </para>
/// <para>
/// ⚠️ <b>It does not wear.</b> Stone set up to be looked at is not a roof anybody sleeps under; nothing reads a condition
/// off it, and it is never closed.
/// </para>
/// </remarks>
public sealed class Monument
{
    private Point _position;

    /// <summary>Where it stands. <c>init</c> for raising it, <see cref="MoveTo"/> for moving it.</summary>
    public required Point Position { get => _position; init => _position = value; }

    /// <summary>Which tile it is filed under — derived, never stored (D329).</summary>
    public GridPos Tile => _position.ToTile();

    /// <summary>Which way it is turned.</summary>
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

    /// <summary>Which row it was raised from — read from the catalogue, never assumed.</summary>
    public required BuildingKind Kind { get; init; }

    /// <summary>The tick it was finished.</summary>
    public ulong RaisedAtTick { get; set; }

    internal JsonObject ToSave() => new()
    {
        ["at"] = SaveWriter.Point(Position),
        ["facing"] = SaveWriter.Angle(Facing),
        ["width"] = ExtentWidth,
        ["height"] = ExtentHeight,
        ["name"] = Name,
        ["kind"] = SaveWriter.Enum(Kind),
        ["raised_at"] = SaveWriter.Hex(RaisedAtTick),
    };

    /// <param name="save">The object in the save.</param>
    /// <param name="buildings">Today's catalogue — the Shining Rock saved as <i>"Shining Rock 1"</i> reads <i>"Shining Rock"</i> (D1296).</param>
    internal static Monument FromSave(SaveReader save, BuildingsCatalog buildings) => new()
    {
        Position = save.Point("at"),
        Facing = save.Angle("facing"),
        ExtentWidth = save.Int("width"),
        ExtentHeight = save.Int("height"),
        Name = buildings.NameAsItReadsToday(save.Enum<BuildingKind>("kind"), save.String("name")),
        Kind = save.Enum<BuildingKind>("kind"),
        RaisedAtTick = save.ULong("raised_at"),
    };
}
