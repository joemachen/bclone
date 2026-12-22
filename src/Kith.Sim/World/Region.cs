using System.Text.Json.Serialization;

namespace Kith.Sim.World;

/// <summary>
/// Where a neighbour lies, and so how its traders come (D587, `specs/trade.md §4.2`).
/// </summary>
/// <remarks>⛔ Hashed and saved by number: appended, never renumbered.</remarks>
public enum NeighbourDirection
{
    /// <summary>Up the river: its boat comes down from the edge the river enters by.</summary>
    Upriver = 0,

    /// <summary>Down the river: its boat comes up from the edge the river leaves by.</summary>
    Downriver = 1,

    /// <summary>Overland: no trader of its own comes from it — only the wandering carter's road passes through (`caravan.md §5.7`).</summary>
    Overland = 2,
}

/// <summary>
/// A kind of animal a herd is made of — <b>a row, so a modder adds sheep without restructuring</b> (Joe, D588: one kind
/// first; `specs/livestock.md §0`).
/// </summary>
/// <remarks>
/// Commit 1 of `trade.md §11` (D590) states only what it is called. Tiles a head grazes, hay a winter day, the
/// breeding time and what a culled beast gives are measured in commit 2 before they are typed (`livestock.md §10.1`).
/// </remarks>
public sealed record AnimalRow
{
    /// <summary>Its id — the order the region and the herd count animals in.</summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>What one is called, and what many are (<i>cattle</i> is both).</summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>What the herd card calls more than one.</summary>
    [JsonPropertyName("plural")]
    public string Plural { get; init; } = string.Empty;

    // ⭐ THE HERD'S NUMBERS (D592, commit 2 of `trade.md §11`) — Joe's own, from `TECH-EXAMPLE.md §3`, and the hunt's.

    /// <summary>Pasture tiles one head grazes — Joe's <i>"Large Ruminants (Cow) — 5 Tiles"</i> (`TECH-EXAMPLE.md §3`).</summary>
    [JsonPropertyName("pasture_tiles_per_head")]
    public int PastureTilesPerHead { get; init; } = 5;

    /// <summary>Hay one head eats a winter day — Joe's <i>"Large animals (Cows) consume 2 Feed Units/day"</i>.</summary>
    [JsonPropertyName("hay_per_head_per_winter_day")]
    public int HayPerHeadPerWinterDay { get; init; } = 2;

    /// <summary>
    /// Grazing head-days to a new head: the herd's head count is added each grazing day, a beast for every this many.
    /// </summary>
    /// <remarks>
    /// Joe's cow (`TECH-EXAMPLE.md §3`): a 90-day gestation, one calf, 120 days to maturity — on a 120-day year about one
    /// calf a cow a year, and with half the herd cows, half a head a head a year. Grazing is 90 days of the 120, so 240
    /// head-days: a herd of eight grazing a year adds three. One kind, one row, no sexes (`livestock.md §0`).
    /// </remarks>
    [JsonPropertyName("head_days_per_birth")]
    public int HeadDaysPerBirth { get; init; } = 240;

    /// <summary>Meat off one culled head — a hunted animal's, the same beast (`meat_yield`).</summary>
    [JsonPropertyName("meat_per_head")]
    public int MeatPerHead { get; init; } = 900;

    /// <summary>The hide off one culled head — a hunted animal's (`leather_yield`).</summary>
    [JsonPropertyName("leather_per_head")]
    public int LeatherPerHead { get; init; } = 10;

    /// <summary>
    /// Fleeces one head gives at its summer's shearing (W10, `warm-clothing.md §5.3`) — <b>0 for a kind nobody shears</b>
    /// (cattle); a sheep's 1.
    /// </summary>
    [JsonPropertyName("fleece_per_head")]
    public int FleecePerHead { get; init; }

    /// <summary>Fleeces off one culled head (W10) — a sheep's 1, as a cow's hide is its leather.</summary>
    [JsonPropertyName("fleece_on_cull")]
    public int FleeceOnCull { get; init; }

    /// <summary>
    /// A live head's worth in barter (D595, `trade.md §4.3`) — the goods' <c>trade_worth</c> scale. ⚠️ Provisional and
    /// Joe's to tune: a third of what its carcass gives (900 meat at 1, 10 leather at 3), so a hall-era village's spare
    /// buys its first beasts in one visit.
    /// </summary>
    [JsonPropertyName("trade_worth")]
    public int TradeWorth { get; init; } = 300;

    /// <summary>
    /// The chance, in percent, that a boat from a neighbour keeping this kind carries any (Joe, D1046: <i>"There should be a
    /// probability that they are available for purchase from a trade boat"</i> — half the boats, `warm-clothing.md §11`).
    /// Rolled per visit and kind from the seed in <c>SimWorld.CargoOf</c>, never hashed. ⚠️ <b>100 skips the roll</b>, so
    /// cattle's cargo is exactly what it was before the chance.
    /// </summary>
    [JsonPropertyName("boat_chance_percent")]
    public int BoatChancePercent { get; init; } = 100;

    // ⭐ 7F, THE FARMYARD (`specs/farmyard.md §5.1`; decided under Joe's overnight word, his to overrule) — each a column absent on
    // cattle and sheep, so nothing of theirs moves: W10's promise that a third kind is a row, never a second herd system.

    /// <summary>What a cull gives as its meat — <c>Meat</c> (cattle, sheep, goats); a pig's <c>Pork</c>, a hen's <c>Chicken</c>.</summary>
    [JsonPropertyName("meat_good")]
    public Goods MeatGood { get; init; } = Goods.Meat;

    /// <summary>
    /// Which of the pasture's tiles count toward its head (§5.2): <see cref="Grazing.Any"/> every painted tile, as always;
    /// <see cref="Grazing.Wood"/> only the wooded ones — the pig's pannage, so a wood felled out of its pasture is pigs lost.
    /// </summary>
    [JsonPropertyName("grazes")]
    public Grazing Grazes { get; init; }

    /// <summary>Whether a barn keeping this kind may have its pasture on steep ground, which D814 refuses every other (§5.5) — goats.</summary>
    [JsonPropertyName("grazes_steep")]
    public bool GrazesSteep { get; init; }

    /// <summary>
    /// The share of the pasture's head kept through winter (§5.3): <b>100, none slaughtered</b> (cattle, sheep, goats); under it, in
    /// autumn none are born and the herd above this share is owed the slaughter — the pig's 25, the hen's 50. At least two are kept.
    /// </summary>
    [JsonPropertyName("kept_over_winter_percent")]
    public int KeptOverWinterPercent { get; init; } = 100;

    /// <summary>A good this kind lays into its barn each spring and summer day while a herdsman is seated (§5.4) — the hen's eggs. Null: none.</summary>
    [JsonPropertyName("lays")]
    public Goods? Lays { get; init; }

    /// <summary>A head lays one of <see cref="Lays"/> every this many days of spring and summer (§5.4) — the hen's 2.</summary>
    [JsonPropertyName("days_per_lay")]
    public int DaysPerLay { get; init; }

    /// <summary>
    /// ⭐ The herdsman's laying work in a few words (7G, `kitchen.md §5.2`) — <i>"milking"</i> for the cattle's and the goats' milk. Empty:
    /// <i>"gathering the {laid}"</i>, the hens' <i>"gathering the eggs"</i>.
    /// </summary>
    [JsonPropertyName("laid_work")]
    public string LaidWork { get; init; } = string.Empty;

    /// <summary>Whether this kind is slaughtered down to a winter stock in autumn (§5.3).</summary>
    [JsonIgnore]
    public bool SlaughteredInAutumn => KeptOverWinterPercent < 100;
}

/// <summary>Which of a pasture's tiles feed a kind (7F, `farmyard.md §5.2`). ⛔ Read from the file by name.</summary>
public enum Grazing
{
    /// <summary>Every painted tile — grass, wood or sapling — as every herd before 7F.</summary>
    Any = 0,

    /// <summary>Only the wooded tiles: the pig's pannage.</summary>
    Wood = 1,
}

/// <summary>
/// A neighbouring settlement off the map (D587, `specs/trade.md §4.2`): what it has plenty of and what it is short of.
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>Neighbours with reasons</b> (Joe, D587 call 7): a boat brings what its neighbour has plenty of, and the rates
/// follow what it is short of — so the region panel can say why.
/// </para>
/// <para>
/// ⭐ A size is half the shipped starting limit of its good (D594, `trade.md §8.4`) — what a hall-era village at its
/// limits has to sell with a <i>keep</i> at half. Asleep until a post stands; stepped at each season turn after.
/// Its name is <c>SimWorld.NeighbourName</c>: the town names after the village's own.
/// </para>
/// </remarks>
public sealed record NeighbourRow
{
    /// <summary>Its id — the order the world keeps neighbours' stocks in.</summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>Which way it lies.</summary>
    [JsonPropertyName("direction")]
    public NeighbourDirection Direction { get; init; }

    /// <summary>What it makes, and how much of each it keeps when it is well stocked.</summary>
    [JsonPropertyName("makes")]
    public IReadOnlyList<MaterialCost> Makes { get; init; } = Array.Empty<MaterialCost>();

    /// <summary>How many head it keeps when it is well stocked; 0 for a neighbour that sells no animals.</summary>
    [JsonPropertyName("makes_animals")]
    public int MakesAnimals { get; init; }

    /// <summary>What it is short of, and how much of each it would take.</summary>
    [JsonPropertyName("wants")]
    public IReadOnlyList<MaterialCost> Wants { get; init; } = Array.Empty<MaterialCost>();

    /// <summary>
    /// The herds it keeps of kinds after cattle (W10, `warm-clothing.md §5.7`: the hills' 8 sheep) — cattle stay
    /// <see cref="MakesAnimals"/>, as every save and golden before W10 has them.
    /// </summary>
    [JsonPropertyName("makes_herds")]
    public IReadOnlyList<HerdSize> MakesHerds { get; init; } = Array.Empty<HerdSize>();

    /// <summary>How many head of <paramref name="kind"/> it keeps when it is well stocked: cattle its
    /// <see cref="MakesAnimals"/>, any other kind its <see cref="MakesHerds"/> row, or none.</summary>
    public int HeadMadeOf(int kind)
    {
        if (kind == 0)
        {
            return MakesAnimals;
        }

        for (int i = 0; i < MakesHerds.Count; i++)
        {
            if (MakesHerds[i].Animal == kind)
            {
                return MakesHerds[i].Head;
            }
        }

        return 0;
    }
}

/// <summary>A herd a neighbour keeps of one kind after cattle (W10): the animal's id, and its head when well stocked.</summary>
public sealed record HerdSize
{
    /// <summary>The animal — an id in <c>SimConfig.Animals</c>, after cattle.</summary>
    [JsonPropertyName("animal")]
    public int Animal { get; init; }

    /// <summary>Its head when the neighbour is well stocked.</summary>
    [JsonPropertyName("head")]
    public int Head { get; init; }
}

/// <summary>
/// What one neighbour holds today (D590) — a fact about the world, so hashed and saved; the rates are derived from it
/// and are neither (D335).
/// </summary>
/// <remarks>
/// All zero until the region wakes, which is the season the first trading post stands (`trade.md §11.1`): a village
/// that never builds one mixes nothing for it, and the goldens hold.
/// </remarks>
public sealed class NeighbourStock
{
    /// <summary>A neighbour's stock for a run with <paramref name="goods"/> goods and <paramref name="kinds"/> kinds of animal.</summary>
    public NeighbourStock(int goods, int kinds = 1)
    {
        Held = new int[goods];
        OverSince = new int[goods];
        Herds = new int[Math.Max(0, kinds - 1)];
    }

    /// <summary>How much of each good it holds, by good id.</summary>
    public int[] Held { get; }

    /// <summary>
    /// ⭐ For a good it wants and holds more of than its size, the season it last held no more than its size — counted from one,
    /// the season of tick 0 (`trade-economy.md §6.2`, D1363); nought while it is within its size. It is how the price says
    /// <i>"these four years"</i>: a fact the count cannot give back afterwards, so it is saved and hashed (sparse).
    /// </summary>
    public int[] OverSince { get; }

    /// <summary>How many head of cattle it holds — every neighbour's beasts before W10.</summary>
    public int Animals { get; set; }

    /// <summary>
    /// How many head of each kind after cattle it holds (W10), at the kind's id less one — hashed and saved only where not
    /// nought, so a region of cattle alone is as it was.
    /// </summary>
    public int[] Herds { get; }

    /// <summary>Head of <paramref name="kind"/> it holds: cattle, or a kind after them; nought for a kind the run lacks.</summary>
    public int HeadOf(int kind) => kind == 0 ? Animals : kind - 1 < Herds.Length ? Herds[kind - 1] : 0;

    /// <summary>Set the head of <paramref name="kind"/> it holds.</summary>
    public void SetHeadOf(int kind, int head)
    {
        if (kind == 0)
        {
            Animals = head;
        }
        else
        {
            Herds[kind - 1] = head;
        }
    }

    /// <summary>Whether it holds nothing at all — as every neighbour does before the region wakes.</summary>
    public bool IsEmpty
    {
        get
        {
            if (Animals != 0 || Array.Exists(Herds, h => h != 0))
            {
                return false;
            }

            for (int i = 0; i < Held.Length; i++)
            {
                if (Held[i] != 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}

/// <summary>
/// The boat on its way, at the post, or leaving (D587 call 6, `specs/trade.md §4.4`): <b>sim state with three ticks</b>.
/// </summary>
/// <remarks>
/// ⭐ Its place on the river between them is <b>derived</b> from the ticks and the river's course — never stepped per
/// tick (CLAUDE.md). <i>Send the boat on</i> moves <see cref="LeavesAtTick"/>, so it is in the hash.
/// </remarks>
public sealed record TradeBoat
{
    /// <summary>Whose boat — an index into the region's neighbours.</summary>
    public int NeighbourId { get; init; }

    /// <summary>The tick it comes onto the map at its neighbour's edge.</summary>
    public ulong AppearsAtTick { get; init; }

    /// <summary>The tick it ties up at the post and the orders are settled.</summary>
    public ulong DocksAtTick { get; init; }

    /// <summary>The tick it casts off and sails on, off the far edge — later each time it is asked to wait (D1364).</summary>
    public ulong LeavesAtTick { get; init; }

    /// <summary>
    /// The days it has been asked to wait this visit (`trade-economy.md §7`, D1364), so the most a visit holds across a save and a
    /// load. Saved; hashed where not nought.
    /// </summary>
    public int WaitedDays { get; init; }

    /// <summary>
    /// ⭐ The beasts still aboard once it has tied up, a head a kind (Joe, D1051: an order set while it is tied up buys from it,
    /// <i>"Any day it's tied up"</i>) — what it carried less what the docking sale bought, less what is bought after. Null
    /// before it ties up, and for a boat loaded from a save before D1051 (which then sells nothing more). Saved; hashed while set.
    /// </summary>
    public int[]? HeadLeftAboard { get; init; }

    /// <summary>
    /// The goods still aboard once it has tied up (D1054, Joe: <i>"cargo bug then W11"</i>) — what it carried less what the
    /// docking sale landed at the post, a count a good. Set with <see cref="HeadLeftAboard"/>, null as it is; saved, hashed while
    /// set. Until D1054 the post's window re-rolled the cargo after docking and named the next boat's.
    /// </summary>
    public int[]? GoodsLeftAboard { get; init; }
}
