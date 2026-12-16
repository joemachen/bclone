using System.Text.Json.Nodes;
using Kith.Sim.Persistence;

namespace Kith.Sim.World;

/// <summary>
/// ⭐ 7D — a household's kitchen garden (`specs/fields-garden.md §5.2`; Joe's calls 3–6, D1241: <i>all as recommended</i>): the back
/// of its fenced yard dug into beds, one vegetable a year, sown in spring and lifted in autumn by a member with nothing else to do.
/// </summary>
/// <remarks>
/// ⚠️ <b>Held on the household, never as terrain</b> (§5.2): the field year, the dry year and blight sweep the field's values whoever
/// owns them (7C's lesson, D1235), and a garden is none of theirs. ⛔ State: saved and hashed — sparsely, only a household that has one.
/// </remarks>
public sealed class Garden
{
    /// <summary>The beds, in the order they are sown and lifted — the yard's tiles furthest from the house first.</summary>
    public List<GridPos> Beds { get; } = new();

    /// <summary>This year's vegetable — one a year, the five in turn (call 6).</summary>
    public Goods Vegetable { get; set; }

    /// <summary>The year these beds were dug — what the card reads to say a spring went by unsown.</summary>
    public int Year { get; set; }

    /// <summary>Beds sown this year, in <see cref="Beds"/> order.</summary>
    public int Sown { get; set; }

    /// <summary>Beds ready to lift — the sown, at the ripening; none before it.</summary>
    public int Ready { get; set; }

    /// <summary>Beds lifted this autumn, in <see cref="Beds"/> order.</summary>
    public int Lifted { get; set; }

    /// <summary>What this year's lifting has brought in so far — the last bed's line says it.</summary>
    public int Gathered { get; set; }

    /// <summary>The member on the garden's errand now, or 0 — one at a time, a claim (D370's shape).</summary>
    public int TendedBy { get; set; }

    internal JsonObject ToSave() => new()
    {
        ["beds"] = SaveWriter.GridPositions(Beds),
        ["vegetable"] = SaveWriter.Enum(Vegetable),
        ["year"] = Year,
        ["sown"] = Sown,
        ["ready"] = Ready,
        ["lifted"] = Lifted,
        ["gathered"] = Gathered,
        ["tended_by"] = TendedBy,
    };

    internal static Garden FromSave(SaveReader save)
    {
        var garden = new Garden
        {
            Vegetable = save.Enum<Goods>("vegetable"),
            Year = save.Int("year"),
            Sown = save.Int("sown"),
            Ready = save.Int("ready"),
            Lifted = save.Int("lifted"),
            Gathered = save.Int("gathered"),
            TendedBy = save.Int("tended_by"),
        };
        garden.Beds.AddRange(save.GridPositions("beds"));
        return garden;
    }
}
