using System.Text.Json.Nodes;
using Kith.Sim.Persistence;
using Kith.Sim.Core;

namespace Kith.Sim.World;

/// <summary>
/// A well — <b>where households walk for water</b> (D427, `specs/organic-housing.md §9.12`).
/// </summary>
/// <remarks>
/// <para>
/// <b>⭐ ITS OWN KIND OF THING, FOR THE LIBRARY'S REASON.</b> A finished building becomes a store, a
/// workplace, a home, a library or the hall, and a well is none of them: it holds nothing, nobody
/// works there and nobody lives in it. What it does is be walked to — every household in reach sends
/// somebody on its water trip, and the lane their feet wear is the point (P6).
/// </para>
/// <para>
/// ⚠️ <b>No water yet.</b> Nothing is carried home and nothing is drunk; that is Phase 6, and this is
/// the type it attaches to.
/// </para>
/// </remarks>
public sealed class Well
{
    private Point _position;

    /// <summary>Where it stands. <c>init</c> for building it, <see cref="MoveTo"/> for moving it.</summary>
    public required Point Position { get => _position; init => _position = value; }

    /// <summary>Which tile this building is filed under — derived, never stored (D329).</summary>
    public GridPos Tile => _position.ToTile();

    /// <summary>Which way it is turned.</summary>
    public Angle Facing { get => _facing; init => _facing = value; }

    private Angle _facing;

    public int ExtentWidth { get; init; } = 1;

    public int ExtentHeight { get; init; } = 1;

    /// <summary>
    /// ⭐ How wide its walkable ring is, in tiles (D1116) — its row's <c>walkable_border</c> when raised: the fountain's paved
    /// square. 0 for every other well, whose whole footprint is the obstacle.
    /// </summary>
    public int Border { get; init; }

    public Footprint Footprint => new()
    {
        Origin = _position,
        Width = ExtentWidth,
        Height = ExtentHeight,
        Facing = Facing,
    };

    /// <summary>
    /// ⭐ The part of it that cannot be walked through (D1116) — the footprint less its <see cref="Border"/> all round, on the same
    /// centre and facing: the fountain's basin. The whole footprint for a well with no border.
    /// </summary>
    public Footprint Basin => Border <= 0 ? Footprint : new()
    {
        Origin = _position,
        Width = ExtentWidth - (2 * Border),
        Height = ExtentHeight - (2 * Border),
        Facing = Facing,
    };

    /// <summary>Move it. Only a finished relocation may.</summary>
    internal void MoveTo(Point to, Angle facing) => (_position, _facing) = (to, facing);

    /// <summary>What the village calls it.</summary>
    public required string Name { get; init; }

    /// <summary>
    /// Which row it was raised from — <b>read from the catalogue, never assumed</b>, so a modder's
    /// pump reports its own kind to the finders rather than the shipped well's.
    /// </summary>
    public required BuildingKind Kind { get; init; }

    /// <summary>How many times somebody has drawn water here.</summary>
    /// <remarks>
    /// <b>History, and not hashed</b> — nothing in the sim reads it (D258's line for a library's
    /// finder). The card says it.
    /// </remarks>
    public int Draws { get; internal set; }

    /// <summary>The tick this was finished — what its condition is read from (`building-condition.md §4.1`, D552).</summary>
    public ulong RaisedAtTick { get; set; }

    /// <summary>The tick the builders last mended it, or 0 never — the clock starts over from the later stamp.</summary>
    public ulong RepairedAtTick { get; set; }

    /// <summary>
    /// Whether it has fallen in — closed until the builders mend it (`building-condition.md §4.5`, D555). Set by the
    /// season's walk when its condition turns <em>ruin</em>, cleared by the repair; a decision made at a moment, so a
    /// fact (hashed sparsely, saved), not a per-read derivation.
    /// </summary>
    public bool Closed { get; set; }

    internal JsonObject ToSave() => new()
    {
        ["at"] = SaveWriter.Point(Position),
        ["facing"] = SaveWriter.Angle(Facing),
        ["width"] = ExtentWidth,
        ["height"] = ExtentHeight,
        ["border"] = Border,
        ["name"] = Name,
        ["kind"] = SaveWriter.Enum(Kind),
        ["draws"] = Draws,
        ["raised_at"] = SaveWriter.Hex(RaisedAtTick),
        ["repaired_at"] = SaveWriter.Hex(RepairedAtTick),
        ["closed"] = Closed,
    };

    /// <param name="save">The object in the save.</param>
    /// <param name="buildings">Today's catalogue — a fountain saved as <i>"fountain 1"</i> reads <i>"fountain"</i> (D1296).</param>
    internal static Well FromSave(SaveReader save, BuildingsCatalog buildings) => new()
    {
        Position = save.Point("at"),
        Facing = save.Angle("facing"),
        ExtentWidth = save.Int("width"),
        ExtentHeight = save.Int("height"),
        Border = save.HasValue("border") ? save.Int("border") : 0,
        Name = buildings.NameAsItReadsToday(save.Enum<BuildingKind>("kind"), save.String("name")),
        Kind = save.Enum<BuildingKind>("kind"),
        Draws = save.Int("draws"),
        RaisedAtTick = save.ULong("raised_at"),
        RepairedAtTick = save.ULong("repaired_at"),
        Closed = save.HasValue("closed") && save.Bool("closed"),
    };
}
