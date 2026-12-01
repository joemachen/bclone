using System.Text.Json.Nodes;
using Kith.Sim.Persistence;

namespace Kith.Sim.World;

/// <summary>
/// ⭐ What a hunt for the hide leaves where the animal fell (`store-limits-by-trade.md §4.2`, D1004; Joe: <i>"they should still
/// hunt for leather and discard the meat if the leather cap isn't reached"</i>) — the meat the village did not want, lying in the
/// woods until it rots.
/// </summary>
/// <remarks>
/// ⛔ <b>Not a <see cref="GroundStack"/>.</b> A heap is the village's: it counts against its row (<c>OnTheGround</c>) and whoever
/// is spare carries it to a store. A carcass is neither — it is not food, not counted and not fetched — so it is its own record,
/// and the player sees the waste the row makes rather than a number going nowhere.
/// </remarks>
public sealed class Carcass
{
    /// <summary>The tile the hunter stood on when the hunt finished.</summary>
    public required GridPos Position { get; init; }

    /// <summary>The meat left on it — for the tile's card, never counted.</summary>
    public required int Meat { get; init; }

    /// <summary>The tick it is gone.</summary>
    public required ulong RotsAtTick { get; init; }

    internal JsonObject ToSave() => new()
    {
        ["at"] = SaveWriter.GridPos(Position),
        ["meat"] = Meat,
        ["rots_at"] = SaveWriter.Hex(RotsAtTick),
    };

    internal static Carcass FromSave(SaveReader save) => new()
    {
        Position = save.GridPos("at"),
        Meat = save.Int("meat"),
        RotsAtTick = save.ULong("rots_at"),
    };
}
