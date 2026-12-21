using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Persistence;

namespace Kith.Sim.World;

/// <summary>
/// ⭐ A HOLDING PEN (`specs/holding-pen.md`, D1342–D1343; Joe, 2026-12-20: <i>"there needs to be a holding pen for animals that dont yet
/// have a barn"</i>). Hurdles the player places: about ten head of any kind wait here for a barn with room. Nobody works, lives or stores
/// anything here — the beasts graze round it spring to autumn, and in winter eat the feed laborers carried in (§5.2, §5.3).
/// </summary>
/// <remarks>
/// <para>
/// <b>Its own list, the well's shape</b> (`Wells`, D427): placed, built, worn and mended, pulled down — never a store, so no logistics
/// rule can move its feed on and no store total counts it. The feed is <b>put out</b>, the barn's <see cref="Workplace.HayPutOut"/> a
/// second time: three counters, not a stockpile.
/// </para>
/// <para>
/// ⭐ <b>An id of its own</b> (unlike a well), because a drove walking to it (§5.8) and the log both need to name it after the list has
/// changed. Given from <see cref="SimWorld"/>'s saved counter, never reused.
/// </para>
/// </remarks>
public sealed class Pen
{
    private Point _position;

    private Angle _facing;

    private int[] _head = Array.Empty<int>();

    /// <summary>Its id — never reused (saved and hashed).</summary>
    public required int Id { get; init; }

    public required Point Position { get => _position; init => _position = value; }

    public GridPos Tile => _position.ToTile();

    public Angle Facing { get => _facing; init => _facing = value; }

    public int ExtentWidth { get; init; } = 1;

    public int ExtentHeight { get; init; } = 1;

    public Footprint Footprint => new()
    {
        Origin = _position,
        Width = ExtentWidth,
        Height = ExtentHeight,
        Facing = Facing,
    };

    internal void MoveTo(Point to, Angle facing) => (_position, _facing) = (to, facing);

    public required string Name { get; init; }

    public required BuildingKind Kind { get; init; }

    /// <summary>The head it holds most — its row's <c>holds_head</c>, kept so a save loads with the number it was built to.</summary>
    public required int Holds { get; init; }

    public ulong RaisedAtTick { get; set; }

    public ulong RepairedAtTick { get; set; }

    /// <summary>Fallen in (D555's word): it keeps its beasts and takes no new ones until the builders mend it (P1).</summary>
    public bool Closed { get; set; }

    /// <summary>Hay put out in the pen — eaten first.</summary>
    public int FeedHay { get; set; }

    /// <summary>Barley put out in the pen — eaten when the hay is gone (Joe: <i>"Grain as a fallback"</i>).</summary>
    public int FeedBarley { get; set; }

    /// <summary>Wheat put out in the pen — eaten last.</summary>
    public int FeedWheat { get; set; }

    /// <summary>The grain the pen has eaten this winter, by the last kind said — so the log says it once a winter (0 none, 1 barley, 2 wheat).</summary>
    public int GrainSaidThisWinter { get; set; }

    /// <summary>Head of animal <paramref name="kind"/> in the pen.</summary>
    public int HeadOf(int kind) => kind >= 0 && kind < _head.Length ? _head[kind] : 0;

    /// <summary>Every head in the pen, of every kind.</summary>
    public int Head
    {
        get
        {
            int all = 0;
            for (int k = 0; k < _head.Length; k++)
            {
                all += _head[k];
            }

            return all;
        }
    }

    /// <summary>The head by kind — for the hash, the save and the view.</summary>
    public IReadOnlyList<int> HeadByKind => _head;

    /// <summary>The feed held, every kind together.</summary>
    public int FeedHeld => FeedHay + FeedBarley + FeedWheat;

    internal void AddHead(int kind, int head)
    {
        if (kind < 0 || head < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(kind), $"{Name} cannot take {head} head of animal {kind}.");
        }

        if (kind >= _head.Length)
        {
            Array.Resize(ref _head, kind + 1);
        }

        _head[kind] += head;
    }

    internal void TakeHead(int kind, int head)
    {
        if (head < 0 || HeadOf(kind) < head)
        {
            throw new InvalidOperationException($"{Name} holds {HeadOf(kind)} head of animal {kind}, not {head}.");
        }

        _head[kind] -= head;
    }

    internal JsonObject ToSave() => new()
    {
        ["id"] = Id,
        ["at"] = SaveWriter.Point(Position),
        ["facing"] = SaveWriter.Angle(Facing),
        ["width"] = ExtentWidth,
        ["height"] = ExtentHeight,
        ["name"] = Name,
        ["kind"] = SaveWriter.Enum(Kind),
        ["holds"] = Holds,
        ["raised_at"] = SaveWriter.Hex(RaisedAtTick),
        ["repaired_at"] = SaveWriter.Hex(RepairedAtTick),
        ["closed"] = Closed,
        ["head"] = SaveWriter.Ints(_head),
        ["hay"] = FeedHay,
        ["barley"] = FeedBarley,
        ["wheat"] = FeedWheat,
        ["grain_said"] = GrainSaidThisWinter,
    };

    internal static Pen FromSave(SaveReader save, BuildingsCatalog buildings)
    {
        var pen = new Pen
        {
            Id = save.Int("id"),
            Position = save.Point("at"),
            Facing = save.Angle("facing"),
            ExtentWidth = save.Int("width"),
            ExtentHeight = save.Int("height"),
            Name = buildings.NameAsItReadsToday(save.Enum<BuildingKind>("kind"), save.String("name")),
            Kind = save.Enum<BuildingKind>("kind"),
            Holds = save.Int("holds"),
            RaisedAtTick = save.ULong("raised_at"),
            RepairedAtTick = save.ULong("repaired_at"),
            Closed = save.Bool("closed"),
            FeedHay = save.Int("hay"),
            FeedBarley = save.Int("barley"),
            FeedWheat = save.Int("wheat"),
            GrainSaidThisWinter = save.Int("grain_said"),
        };
        pen._head = save.Ints("head").ToArray();
        return pen;
    }
}
