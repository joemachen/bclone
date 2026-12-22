using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Persistence;

namespace Kith.Sim.World;

/// <summary>Where a drove is walking to (`holding-pen.md §5.8`).</summary>
public enum DroveGoal
{
    /// <summary>A barn's pasture — <see cref="Drove.GoalId"/> is the barn's workplace id.</summary>
    Barn,

    /// <summary>A holding pen — <see cref="Drove.GoalId"/> is the pen's id.</summary>
    Pen,

    /// <summary>Off the valley by its nearest edge (W4) — turning back if room appears before it gets there.</summary>
    Edge,
}

/// <summary>
/// ⭐ A DROVE — beasts of one kind walking on the map on their own (`holding-pen.md §5.8`; Joe's W1, *"the beasts walk on their own"*).
/// </summary>
/// <remarks>
/// <para>
/// <b>Tobin's cart's shape</b> (`caravan.md §5.4`): the route is taken once from the one shared cost field the tick it sets out, each
/// tile's tick kept beside it, and a cursor walks past the tiles whose tick has come. Nothing is re-asked per tick and no path is
/// re-found but when its goal goes (W3) or it turns back from the edge (W4).
/// </para>
/// <para>Saved and hashed, every field: a drove is sim state, a save mid-walk walks on (W10).</para>
/// </remarks>
public sealed class Drove
{
    /// <summary>Its own id, from <see cref="SimWorld.NextDroveId"/> — never reused.</summary>
    public required int Id { get; init; }

    /// <summary>The animal row's id — one kind a drove.</summary>
    public required int Animal { get; init; }

    /// <summary>How many head walk in it.</summary>
    public int Head { get; set; }

    /// <summary>Where it set out from, in words, for the log — <i>"the trading post"</i>, <i>"Barn 1"</i>.</summary>
    public required string From { get; set; }

    /// <summary>Where it is going.</summary>
    public DroveGoal Goal { get; set; }

    /// <summary>The barn's workplace id or the pen's id; 0 for the edge.</summary>
    public int GoalId { get; set; }

    /// <summary>Its road, from the tile it set out on (or last turned at) to the goal's.</summary>
    public List<GridPos> Route { get; set; } = new();

    /// <summary>The tick each tile of <see cref="Route"/> is reached — the first at once.</summary>
    public List<ulong> ReachedAt { get; set; } = new();

    /// <summary>How many tiles of <see cref="Route"/> are reached; the drove stands on the last one reached.</summary>
    public int Reached { get; set; }

    /// <summary>Whether it has reached its goal's tile.</summary>
    public bool There => Reached >= Route.Count;

    /// <summary>The tile it last reached — where it stands, and where a turn sets out from.</summary>
    public GridPos Standing => Route.Count == 0 ? default : Route[Math.Max(0, Math.Min(Reached, Route.Count) - 1)];

    internal JsonObject ToSave() => new()
    {
        ["id"] = Id,
        ["animal"] = Animal,
        ["head"] = Head,
        ["from"] = From,
        ["goal"] = SaveWriter.Enum(Goal),
        ["goal_id"] = GoalId,
        ["route"] = SaveWriter.GridPositions(Route),
        ["leg_from"] = SaveWriter.Hex(ReachedAt.Count == 0 ? 0UL : ReachedAt[0]),
        ["reached_at"] = SaveWriter.Ints(ReachedAt.Select(t => (int)(t - ReachedAt[0]))),
        ["reached"] = Reached,
    };

    internal static Drove FromSave(SaveReader save) => new()
    {
        Id = save.Int("id"),
        Animal = save.Int("animal"),
        Head = save.Int("head"),
        From = save.String("from"),
        Goal = save.Enum<DroveGoal>("goal"),
        GoalId = save.Int("goal_id"),
        Route = save.GridPositions("route"),
        ReachedAt = save.Ints("reached_at").Select(t => save.ULong("leg_from") + (ulong)t).ToList(),
        Reached = save.Int("reached"),
    };
}
