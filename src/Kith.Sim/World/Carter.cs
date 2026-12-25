using System.Text.Json.Serialization;

namespace Kith.Sim.World;

/// <summary>
/// ⭐ What brings the wandering carter (W11, `specs/caravan.md §5.2`, D1104): once in a blue moon, or word of something the
/// village has done reaching the road. Each call but the blue moon is heard once in a run.
/// </summary>
public enum CarterCall
{
    /// <summary>Nothing called him — 15 to 25 years after the founding or his last visit, by the seed.</summary>
    BlueMoon = 0,

    /// <summary>A tavern stands: a bed and a beer on the road.</summary>
    Tavern = 1,

    /// <summary>The fields have grown wheat alone for years, barley unknown — he brings barley seed.</summary>
    OneCrop = 2,

    /// <summary>A technique's last knower died — he remembers it.</summary>
    KnowledgeLost = 3,

    /// <summary>⭐ A monument stands — word of the Shining Rock, and he comes to see it (W12, `specs/gifts.md §5.2`). Appended.</summary>
    ShiningRock = 4,
}

/// <summary>What a ware of his does when the village takes it (§5.5) — each from a system already built.</summary>
public enum CarterWareKind
{
    /// <summary>A pair of beasts, and the barn before the town hall.</summary>
    Beasts = 0,

    /// <summary>Barley seed: the forager's latch set at once.</summary>
    Barley = 1,

    /// <summary>A technique the village does not know, taught to the most skilled living worker of its trade.</summary>
    Technique = 2,
}

/// <summary>
/// One of the carter's wares, as the data lists them (§5.5) — a modder adds a row, and Phase 7's species come through him as rows.
/// </summary>
public sealed record CarterWareRow
{
    /// <summary>A word for the row — the save keeps it by its place, the log by this.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>What it does.</summary>
    [JsonPropertyName("kind")]
    public CarterWareKind Kind { get; init; }

    /// <summary>For beasts: the animal's id in <c>animals</c>.</summary>
    [JsonPropertyName("animal")]
    public int Animal { get; init; }

    /// <summary>For beasts: how many head (a pair).</summary>
    [JsonPropertyName("head")]
    public int Head { get; init; }

    /// <summary>His price, on the goods' <c>trade_worth</c> scale, paid from the stores (§5.5).</summary>
    [JsonPropertyName("worth")]
    public int Worth { get; init; }
}

/// <summary>A ware laid out: the row in <c>carter_wares</c>, and for a technique which one (else −1).</summary>
public readonly record struct CarterWare(int Row, int Technique);

/// <summary>
/// ⭐ The carter's record of one visit — the historian's notebook (D1105, `specs/caravan.md §5.1a`; Joe: <i>"he's the unofficial
/// historian"</i>). Taken the tick he reaches his stand; the sale added when a ware is taken. State: saved and hashed, a fact of
/// the run that nothing else could give back.
/// </summary>
public sealed class CarterMemory
{
    /// <summary>The year he came.</summary>
    public required int Year { get; init; }

    /// <summary>What called him.</summary>
    public required CarterCall Call { get; init; }

    /// <summary>The side he came in by — the next visit comes in by another.</summary>
    public required int InSide { get; init; }

    /// <summary>The souls living when he reached his stand.</summary>
    public required int Souls { get; init; }

    /// <summary>The village elder then — the oldest living villager — by name, or null with nobody alive.</summary>
    public required string? Elder { get; init; }

    /// <summary>How many of each kind of building stood, by <see cref="BuildingKind"/>.</summary>
    public required int[] Standing { get; init; }

    /// <summary>How many of each kind was going up — a builders' site raising it — by <see cref="BuildingKind"/>.</summary>
    public required int[] GoingUp { get; init; }

    /// <summary>The ware the village took, or null.</summary>
    public CarterWare? Sold { get; set; }

    /// <summary>Who it went to, by name — the buyer, or the one taught.</summary>
    public string? SoldTo { get; set; }
}

/// <summary>
/// ⭐ The carter on the map (§5.4, §5.6): driving in along a route kept as state, standing at the post waiting to be greeted,
/// his wares laid out, then driving out. Null while he is off the map.
/// </summary>
public sealed class CarterVisit
{
    /// <summary>What called him this time.</summary>
    public required CarterCall Call { get; init; }

    /// <summary>For a lost technique, which one; else −1.</summary>
    public required int CalledFor { get; init; }

    /// <summary>The side he came in by — 0 north, 1 south, 2 west, 3 east.</summary>
    public required int InSide { get; init; }

    /// <summary>The side he leaves by, chosen as he sets off out; −1 until then.</summary>
    public int OutSide { get; set; } = -1;

    /// <summary>Where he stands — the post's doorstep, else the hall's, else the camp. Changed only when it moves as he comes (D1388).</summary>
    public required GridPos Stand { get; set; }

    /// <summary>The tick he came onto the map.</summary>
    public required ulong OnAt { get; init; }

    /// <summary>
    /// The road he is on — in from his edge to his stand, then out from his stand to his edge — the one cost field's, taken the
    /// tick he sets off along it and kept until he is off it (§5.4).
    /// </summary>
    public List<GridPos> Route { get; set; } = new();

    /// <summary>The tick he reaches each tile of <see cref="Route"/>, by a tile of plain ground a tick.</summary>
    public List<ulong> ReachedAt { get; set; } = new();

    /// <summary>How many tiles of <see cref="Route"/> he has reached — each trodden and marked as he reaches it.</summary>
    public int Reached { get; set; }

    /// <summary>Whether he is on his way out.</summary>
    public bool Leaving { get; set; }

    /// <summary>Trees and saplings cut on the leg he is on.</summary>
    public int Felled { get; set; }

    /// <summary>Whether he stands at his stand now (in, and not yet gone).</summary>
    public bool Arrived { get; set; }

    /// <summary>Whether the player has greeted him.</summary>
    public bool Greeted { get; set; }

    /// <summary>The tick he was greeted — he leaves <c>carter_stays_days</c> after it.</summary>
    public ulong GreetedAt { get; set; }

    /// <summary>The three laid out (fewer when fewer can be), the called-for ware first.</summary>
    public List<CarterWare> Wares { get; } = new();

    /// <summary>The place in <see cref="Wares"/> the village took, or −1.</summary>
    public int Taken { get; set; } = -1;
}
