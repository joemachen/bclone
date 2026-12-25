using System.Text.Json.Serialization;
using Kith.Sim.Config;
using Kith.Sim.Core;

namespace Kith.Sim.World;

/// <summary>What a tech-tree node waits on (`tech-tree-map.md §3.1`).</summary>
/// <remarks>Read from data by name (<c>"StoneDug"</c>) through the loader's global enum converter.</remarks>
public enum TechCondition
{
    /// <summary>Stone dug by hand — <see cref="SimWorld.StoneEverDug"/> against <c>quarry_unlock_stone</c>.</summary>
    StoneDug,

    /// <summary>Iron dug by hand — <see cref="SimWorld.IronEverDug"/> against <c>smithy_unlock_iron</c>.</summary>
    IronDug,

    /// <summary>Years since the first granary was raised, against <c>literacy_years</c>.</summary>
    KeptGranaryYears,

    /// <summary>The founders dead — <see cref="SimWorld.SaidTheFoundersAreGone"/>.</summary>
    FoundersGone,

    /// <summary>The horizon: nobody in this valley knows how yet. In sight, never known.</summary>
    NotYet,

    /// <summary>Iron tools forged — <see cref="SimWorld.IronToolsEverForged"/> against <c>mine_unlock_iron_tools</c> (D449).</summary>
    IronToolsForged,

    /// <summary>Wheat reaped — <see cref="SimWorld.WheatEverReaped"/> against <c>mill_unlock_wheat</c> (D522).</summary>
    WheatReaped,

    /// <summary>The most people ever alive at once — <see cref="SimWorld.MostEverAlive"/> against <c>bridge_unlock_population</c> (D546, SCALE).</summary>
    VillageSize,

    /// <summary>Crossings walked over bridges — <see cref="SimWorld.BridgeCrossings"/> against <c>stone_bridge_unlock_crossings</c> (D546).</summary>
    CrossingsWalked,

    /// <summary>Leather ever held — <see cref="SimWorld.LeatherEverHeld"/> against <c>tailor_unlock_leather</c> (D659).</summary>
    LeatherHeld,

    /// <summary>
    /// Logs ever felled — <see cref="SimWorld.LogsEverFelled"/> against <c>workshop_unlock_logs</c> (D678). ⚠️ The gate
    /// itself reads <see cref="SimWorld.WorkshopLearned"/>, set where the counter crosses; the map reads the counter
    /// so it can say how far (`workshop-and-the-carpenter.md §4.1a`).
    /// </summary>
    LogsFelled,

    /// <summary>
    /// The stone cottage's family tree (`house-tiers.md §4.4`, D721): <c>cottage_unlock_generation</c> born in the valley
    /// and <c>cottage_unlock_population</c> held — <see cref="SimWorld.DeepestGenerationBorn"/> and
    /// <see cref="SimWorld.MostEverAlive"/>. ⚠️ Known reads <see cref="SimWorld.CottageLearned"/>, the latch.
    /// </summary>
    CottageFamilyTree,

    /// <summary>The insulated manor's family tree (§4.4) — the cottage learned first, then its own two factors; the latch is <see cref="SimWorld.ManorLearned"/>.</summary>
    ManorFamilyTree,

    /// <summary>
    /// A library stands (D754, `school-and-education.md §11.3` call 1) — the latch is <see cref="SimWorld.SchoolLearned"/>,
    /// set where a library is raised. Not learned by doing with the hands, so it does not introduce the map.
    /// </summary>
    LibraryStands,

    /// <summary>
    /// ⭐ Forage gathered from the wild — barley's road (W7, D824): known on <c>SimWorld.BarleyLearned</c>, the latch set
    /// where the count crosses <c>barley_unlock_forage</c>; the bar reads the count and the knob.
    /// </summary>
    ForageGathered,

    /// <summary>
    /// ⭐ The long walk (W14, `market-stand.md §5.4`, D852) — households that have walked far to shop against
    /// <c>market_stall_households</c>; known on <see cref="SimWorld.MarketStallLearned"/>, the latch. Learned by the village's
    /// own feet, so it introduces the map.
    /// </summary>
    LongWalk,

    /// <summary>
    /// ⭐ Forage gathered, a later find (7C, `orchards-bees.md §5.4`, D1236) — the count against <c>orchard_unlock_forage</c>;
    /// known on <see cref="SimWorld.OrchardLearned"/>, the latch. The foragers' own hands, so it introduces the map.
    /// </summary>
    OrchardForage,

    /// <summary>
    /// ⭐ A death (W4, `cemetery.md §5.1`, D395) — known once anybody of the village has died (<see cref="SimWorld.DeathsEver"/>,
    /// derived). Not learned by doing: its moment is the first death's, and it never introduces the map.
    /// </summary>
    SomebodyDied,

    /// <summary>
    /// ⭐ Every technique there is known (W5, D922) — the latch is <see cref="SimWorld.GreatLibraryLearned"/>; the bar counts
    /// the techniques known now of the catalogue's.
    /// </summary>
    EveryTechniqueKnown,

    /// <summary>
    /// ⭐ A TIER-2 GIFT: the village finds its middle (W12, `specs/gifts.md §5.1`) — known on <see cref="SimWorld.FountainLearned"/>,
    /// the latch set when the last of its boxes (<see cref="TechNodeRow.All"/>) ticks.
    /// </summary>
    VillageFindsItsMiddle,

    /// <summary>⭐ A TIER-2 GIFT: the master's eye (§5.2) — known on <see cref="SimWorld.ShiningRockFound"/>, set at a master miner's dig.</summary>
    MastersEye,

    /// <summary>A box: the hall, a market and a tavern within <c>fountain_square_tiles</c> of each other (§5.1).</summary>
    TownSquare,

    /// <summary>A box: <c>fountain_town_people</c> alive with every lived-in home's water in reach, at once (§5.1).</summary>
    TownWithWater,

    /// <summary>A box: <c>shining_rock_iron</c> out of the ground, by hand and at the mine (§5.2).</summary>
    IronMined,

    /// <summary>A box: the town hall stands (§5.2).</summary>
    HallStands,

    /// <summary>A box, and a moment rather than a count: a master miner's dig once the others are ticked (§5.2).</summary>
    MasterMinerDig,

    /// <summary>
    /// ⭐ A quarry stands — <see cref="SimWorld.GravelKnown"/>, the gravel road's own gate (D1210, `paving.md §11.4`). Read live, so
    /// the node goes back when the last quarry is pulled down: with the next, the first nodes whose known can go back.
    /// </summary>
    QuarryStands,

    /// <summary>
    /// ⭐ The village knows the technique that unlocks the node's own building — known or written down (D1210, `paving.md §11.4`):
    /// <i>Cobbled roads</i> on <i>setting cobbles</i>. Lost with its last carrier unless a library has it; the bar is the nearest
    /// living worker of its skill not yet a master (<see cref="TechTree.NearestTo"/>).
    /// </summary>
    KnowsTechnique,

    /// <summary>
    /// ⭐ The village's dead buried — <see cref="SimWorld.BurialsEver"/> against <c>church_unlock_burials</c> (the church; 7B,
    /// `faith-chapel.md §0`, D1232). The count, never a latch: it goes N−1 → N once in a village's life. Appended.
    /// </summary>
    Burials,

    /// <summary>
    /// ⭐ A small cemetery's worth buried — <see cref="SimWorld.BurialsEver"/> against <see cref="SimWorld.SmallCemeteryHolds"/>, the
    /// small's own graves (the large cemetery and the chapel; Joe, D1232: <i>"the small cemetery becoming full should unlock the
    /// large cemetery and the chapel"</i>). Appended.
    /// </summary>
    SmallCemeteryFull,

    /// <summary>
    /// ⭐ A dry year told (7D, `fields-garden.md §5.1`; Joe's call 1, D1241) — known on <see cref="SimWorld.RyeLearned"/>, the latch
    /// set where the first dry year is told, at the thaw or by a schooled reader the winter before. Not learned by the hands, so it
    /// does not introduce the map. Appended.
    /// </summary>
    DryYearTold,

    /// <summary>
    /// ⭐ Milk beasts kept (7G, `kitchen.md §0` call 6) — known on <see cref="SimWorld.CreameryLearned"/>, the latch set at a spring's
    /// first day when a standing barn keeps a kind that gives milk with a herdsman seated. Learned by the hands. Appended.
    /// </summary>
    MilkBeastsKept,

    /// <summary>
    /// ⭐ Meat and fish brought in (7G, `kitchen.md §0` call 6) — <see cref="SimWorld.SmokeableEver"/> against
    /// <c>smokehouse_unlock_food</c>, known on <see cref="SimWorld.SmokehouseLearned"/>, the latch set where the count crosses. Appended.
    /// </summary>
    MeatAndFishBrought,

    /// <summary>
    /// ⭐ Logs felled for the sawpit (7H, `materials.md §0` call 4) — <see cref="SimWorld.LogsEverFelled"/> against <c>sawpit_unlock_logs</c>,
    /// known on <see cref="SimWorld.SawpitLearned"/>, the latch set where the count crosses. Learned by the hands. Appended.
    /// </summary>
    SawpitLogs,

    /// <summary>
    /// ⭐ Stone laid (D1266) — <see cref="SimWorld.StoneEverLaid"/> against <c>masons_yard_unlock_stone</c>, known on
    /// <see cref="SimWorld.MasonsYardLearned"/>, the latch set where the count crosses. Learned by the hands. Appended (7H, call 4, as
    /// <c>QuarryKept</c>: a quarry standing into a spring, until D1266).
    /// </summary>
    StoneLaid,

    /// <summary>
    /// ⭐ Bread baked (7H, call 4) — <see cref="SimWorld.BreadEverBaked"/> against <c>kiln_unlock_bread</c>, known on
    /// <see cref="SimWorld.KilnLearned"/>, the latch set where the count crosses: the clay pit and the kiln together. Appended.
    /// </summary>
    BreadBaked,

    /// <summary>
    /// ⭐ A HIDDEN GIFT (D1324, `minstrels-and-bonfire.md §3.4`): the midwinter fire — known once one has burned
    /// (<see cref="SimWorld.MidwinterFire"/>). It unlocks nothing and shows no bar: a riddle until it happens, what did it after. Appended.
    /// </summary>
    WoodpileNobodyCameBackFor,

    /// <summary>⭐ A HIDDEN GIFT (D1324, §3.4): the minstrel — known once they have come (<see cref="SimWorld.Minstrel"/>). Appended.</summary>
    NameThatFitsTheWork,
}

/// <summary>Where a node stands for this village (`tech-tree-map.md §3.2`).</summary>
public enum TechState
{
    /// <summary>Not yet seen — a silhouette, no name.</summary>
    Fogged,

    /// <summary>A node it hangs from is known, or its own progress is above nought.</summary>
    InSight,

    /// <summary>Its condition is met.</summary>
    Known,
}

/// <summary>One node of the tech-tree map — a row, so a modder adds one in data (D440).</summary>
public sealed record TechNodeRow
{
    /// <summary>A stable id the <see cref="Requires"/> of other rows name.</summary>
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    /// <summary>The name as the player reads it.</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>The building it puts in the menu, or none for a horizon node.</summary>
    [JsonPropertyName("unlocks")]
    public BuildingKind? Unlocks { get; init; }

    /// <summary>
    /// ⭐ The crop it lets a farm sow — a crop row's id — or none (W7, `barley.md §9.1`). A node unlocks a building or a
    /// crop; a horizon node neither. A crop no known node unlocks is sown from the founding, as wheat is.
    /// </summary>
    [JsonPropertyName("unlocks_crop")]
    public int? UnlocksCrop { get; init; }

    /// <summary>What it waits on.</summary>
    [JsonPropertyName("condition")]
    public TechCondition Condition { get; init; }

    /// <summary>The ids of the nodes it hangs from — the map's edges.</summary>
    [JsonPropertyName("requires")]
    public IReadOnlyList<string> Requires { get; init; } = Array.Empty<string>();

    /// <summary>What it takes, in the village's words.</summary>
    [JsonPropertyName("says")]
    public string Says { get; init; } = string.Empty;

    /// <summary>
    /// ⭐ The trunk whose lane it sits in (`lore-panel.md`) — a <see cref="TechTrunkRow.Id"/>. Set on a chain's first node;
    /// a node without one follows its first parent (<see cref="TechTree.TrunkOf"/>).
    /// </summary>
    [JsonPropertyName("trunk")]
    public string? Trunk { get; init; }

    /// <summary>
    /// ⭐ A tier-2 node's checklist (W12, `specs/gifts.md §5.0`) — the boxes, each a <see cref="TechCondition"/>, that must all have
    /// held, each ticking the first time it does and never unticking. Empty for a tier-1 node, which waits on its one
    /// <see cref="Condition"/>. <see cref="TechTree.BoxOf"/> reads each.
    /// </summary>
    [JsonPropertyName("all")]
    public IReadOnlyList<TechCondition> All { get; init; } = Array.Empty<TechCondition>();
}

/// <summary>One trunk of the tree (`tech-tree.md §9`) — one lane of Lore (`lore-panel.md`). The list's order is the lanes'.</summary>
public sealed record TechTrunkRow
{
    /// <summary>A stable id a node's <see cref="TechNodeRow.Trunk"/> names.</summary>
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    /// <summary>The lane's name as the player reads it.</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }
}

/// <summary>
/// ⭐ The tech-tree map's reader (`tech-tree-map.md`, D440) — <b>pure, over state the sim already
/// keeps</b>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Nothing here unlocks anything.</b> The gates are the sim's own (<see cref="SimWorld.WhyNotYet"/>,
/// <see cref="SimWorld.HasLiteracy"/>, <see cref="SimWorld.SaidTheFoundersAreGone"/>); the map reads
/// the same numbers, so it cannot say a building is known while <c>Mark</c> refuses it.
/// </para>
/// <para>
/// ⛔ Not hashed and not kept — derived on asking. The view asks when the panel opens and once a
/// season while it is open, never per frame.
/// </para>
/// </remarks>
public static class TechTree
{
    /// <summary>The ten trunks of `tech-tree.md §9`, in its order — Lore's lanes, top to bottom.</summary>
    public static IReadOnlyList<TechTrunkRow> DefaultTrunks() => new[]
    {
        new TechTrunkRow { Id = "ground", Name = "Ground" },
        new TechTrunkRow { Id = "woods", Name = "Woods" },
        new TechTrunkRow { Id = "herd", Name = "Herd" },
        new TechTrunkRow { Id = "fire", Name = "Fire and materials" },
        new TechTrunkRow { Id = "keeping", Name = "Keeping" },
        new TechTrunkRow { Id = "building", Name = "Building and ground works" },
        new TechTrunkRow { Id = "bodies", Name = "Bodies" },
        new TechTrunkRow { Id = "knowing", Name = "Knowing" },
        new TechTrunkRow { Id = "cloth", Name = "Cloth and hide" },
        new TechTrunkRow { Id = "gathering", Name = "Gathering-in" },

        // ⭐ The second tier (W12, `specs/gifts.md §5.0`): gifts earned by several things at once, each a checklist.
        new TechTrunkRow { Id = "gifts", Name = "Gifts" },
    };

    /// <summary>The trunk a node sits in: its own, or its first parent's (`lore-panel.md`).</summary>
    public static string? TrunkOf(IReadOnlyList<TechNodeRow> nodes, TechNodeRow node)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(node);
        for (TechNodeRow? at = node; at is not null;)
        {
            if (at.Trunk is not null)
            {
                return at.Trunk;
            }

            TechNodeRow? parent = null;
            if (at.Requires.Count > 0)
            {
                for (int j = 0; j < nodes.Count; j++)
                {
                    if (nodes[j].Id == at.Requires[0])
                    {
                        parent = nodes[j];
                        break;
                    }
                }
            }

            at = parent;
        }

        return null;
    }

    /// <summary>The built-in nodes: what exists (D440), and a fogged horizon from `tech-tree.md §9`.</summary>
    public static IReadOnlyList<TechNodeRow> DefaultNodes() => new[]
    {
        new TechNodeRow
        {
            Id = "quarry", Trunk = "fire", Name = "The quarry", Unlocks = BuildingKind.Quarry, Condition = TechCondition.StoneDug,
            Says = "Dig stone out of a seam by hand, and somebody works out how to cut a quarry.",
        },
        new TechNodeRow
        {
            Id = "smithy", Trunk = "fire", Name = "The smithy", Unlocks = BuildingKind.Smithy, Condition = TechCondition.IronDug,
            Says = "Dig iron out of a seam by hand, and the smith's craft comes to the village.",
        },
        new TechNodeRow
        {
            Id = "library", Trunk = "knowing", Name = "The library", Unlocks = BuildingKind.Library, Condition = TechCondition.KeptGranaryYears,
            Says = "Keep a granary's count for long enough, and the counting becomes writing.",
        },
        new TechNodeRow
        {
            // ⭐ W5 (D922). One sentence: Lore's band holds it (`tech tree:`).
            Id = "great-library", Name = "The great library", Unlocks = BuildingKind.GreatLibrary,
            Condition = TechCondition.EveryTechniqueKnown, Requires = new[] { "library" },
            Says = "Know every technique there is, and the village raises a library with a shelf for each.",
        },
        new TechNodeRow
        {
            Id = "town-hall", Trunk = "gathering", Name = "The town hall", Unlocks = BuildingKind.TownHall, Condition = TechCondition.FoundersGone,
            Says = "When the last of the founders is gone, the village raises a hall to remember them.",
        },
        new TechNodeRow
        {
            // ⭐ 7H (`materials.md §0` call 4): out of the fog since D789 call 2 — learned at 1,000 stone laid in buildings (D1266).
            Id = "mason", Name = "The mason's yard", Unlocks = BuildingKind.MasonsYard, Condition = TechCondition.StoneLaid, Requires = new[] { "quarry" },
            Says = "Build with a thousand stone, and somebody dresses it into blocks — and splits slate for roofs that never burn.",
        },
        // ⭐ THE FAMILY TREE, BOTH RUNGS (`house-tiers.md §4.4`, D721) — no longer hung from the mason: Joe, D717, *"i dont
        // want it to be stone related. it should feel earned"*. One sentence each: Lore's band holds it (`tech tree:`).
        new TechNodeRow
        {
            Id = "cottage", Trunk = "building", Name = "The stone cottage", Unlocks = BuildingKind.Cottage, Condition = TechCondition.CottageFamilyTree,
            Says = "Raise grandchildren in the valley and grow the village, and it learns to build in stone — half the firewood.",
        },
        new TechNodeRow
        {
            Id = "manor", Name = "The insulated manor", Unlocks = BuildingKind.Manor, Condition = TechCondition.ManorFamilyTree,
            Requires = new[] { "cottage" },
            Says = "Generations more, and a bigger village, and it learns to build tight — a house that barely needs a fire.",
        },
        new TechNodeRow
        {
            Id = "mine", Name = "The iron mine", Unlocks = BuildingKind.Mine, Condition = TechCondition.IronToolsForged,
            Requires = new[] { "smithy" },
            Says = "Let the smith work iron, and the village learns good ore when it sees it — a mine "
                + "that never runs out as a seam does.",
        },
        new TechNodeRow
        {
            Id = "mill", Trunk = "ground", Name = "The mill", Unlocks = BuildingKind.Mill, Condition = TechCondition.WheatReaped,
            Says = "Reap enough wheat, and somebody works out how to set millstones turning — and the bakery "
                + "comes with it.",
        },
        new TechNodeRow
        {
            Id = "bakery", Trunk = "ground", Name = "The bakery", Unlocks = BuildingKind.Bakery, Condition = TechCondition.WheatReaped,
            Says = "Learned with the mill: an oven to bake its flour into bread, which keeps a villager "
                + "full for longer than grain.",
        },
        new TechNodeRow
        {
            Id = "tailor", Trunk = "cloth", Name = "The tailor's shop", Unlocks = BuildingKind.TailorShop, Condition = TechCondition.LeatherHeld,
            // One sentence: Lore's band holds it, and the probe says so (`tech tree:`, `lore-panel.md §3.5`).
            Says = "Handle enough hides, and somebody works out how to cut and sew them into a coat — a roof you wear.",
        },
        new TechNodeRow
        {
            Id = "workshop", Trunk = "woods", Name = "The workshop", Unlocks = BuildingKind.Workshop, Condition = TechCondition.LogsFelled,
            // One sentence, as the tailor's: Lore's band holds it, and the probe says so (`tech tree:`, `lore-panel.md §3.5`).
            Says = "Fell enough timber, and somebody works out the wheelwright's trade — a workshop that makes a household's handcart.",
        },
        new TechNodeRow
        {
            Id = "bridging", Trunk = "building", Name = "The wooden bridge", Unlocks = BuildingKind.Bridge, Condition = TechCondition.VillageSize,
            Says = "Grow the village, and somebody works out how to put a span of timber across the water.",
        },
        new TechNodeRow
        {
            Id = "stone-arch", Name = "The stone bridge", Unlocks = BuildingKind.StoneBridge,
            Condition = TechCondition.CrossingsWalked, Requires = new[] { "bridging" },
            Says = "Cross the wooden bridges often enough, and somebody learns to set the span in stone.",
        },
        new TechNodeRow
        {
            // ⭐ D1210 (`paving.md §11.4`; Joe's Willowdale note 5, *"Go with A"*): the roads in Lore, both in the building lane
            // (`tech-tree.md §9.6` files paving there) — gravel hanging from the quarry across the lanes, known while one stands;
            // cobbles on the builder's technique a library can keep. ⚠️ Gravel in the quarry's own lane branched it into a second
            // row and Lore no longer fit 1280 × 800 at the dial's 150 % (the probe's `tech tree:`). One sentence each: Lore's band
            // holds it (`tech tree:`).
            Id = "gravel-roads", Trunk = "building", Name = "Gravel roads", Unlocks = BuildingKind.GravelRoad,
            Condition = TechCondition.QuarryStands, Requires = new[] { "quarry" },
            Says = "Once a quarry stands, its chippings can be laid over a worn path as gravel — for as long as one stands.",
        },
        new TechNodeRow
        {
            Id = "cobbled-roads", Trunk = "building", Name = "Cobbled roads", Unlocks = BuildingKind.CobbledRoad,
            Condition = TechCondition.KnowsTechnique,
            Says = "A master builder works out how to set cobbles; a library keeps it, or it goes with the last who knows.",
        },
        new TechNodeRow
        {
            // ⭐ Learned once a library stands (D754, call 1); Joe's model, not `tech-tree.md §7d`'s *readers* (D209, D753):
            // what school gives is the person's — full strength longer, and an eye for the year (§11.4).
            Id = "school", Name = "The school", Unlocks = BuildingKind.School, Condition = TechCondition.LibraryStands,
            Requires = new[] { "library" },
            Says = "With a library standing, somebody thinks to teach the young — years at school that pay out for forty.",
        },
        new TechNodeRow
        {
            // ⭐ W7 (`barley.md §9.1`, Joe, D824: *"Yes, the forager's find"*) — a crop, not a building, so it unlocks none;
            // the farm's card is where it is used. One sentence: Lore's band holds it (`tech tree:`).
            Id = "barley", Trunk = "ground", Name = "Barley", UnlocksCrop = 2, Condition = TechCondition.ForageGathered,
            Says = "Gather enough from the wild, and a forager comes home with wild barley — a second grain for the fields.",
        },
        new TechNodeRow
        {
            // ⭐ W3 (`tavern.md §5.5`, Joe's call 2A, D834) — learned with barley, at the find itself; the tavern comes with it,
            // as the bakery comes with the mill. One sentence each: Lore's band holds it (`tech tree:`).
            Id = "brewery", Name = "The brewery", Unlocks = BuildingKind.Brewery, Condition = TechCondition.ForageGathered,
            Requires = new[] { "barley" },
            Says = "Learned with barley: a copper to brew it into ale — and the tavern comes with it.",
        },
        new TechNodeRow
        {
            Id = "tavern", Name = "The tavern", Unlocks = BuildingKind.Tavern, Condition = TechCondition.ForageGathered,
            Requires = new[] { "barley" },
            Says = "Learned with the brewery: a keeper, a hearth, and somewhere to spend an evening over a cup of ale.",
        },
        new TechNodeRow
        {
            // ⭐ 7C (`orchards-bees.md §5.4`; Joe's call 2, D1236) — barley's route, a later find: the foragers' count again. It hangs
            // from the brewery (always learned first, at barley's find; its apples brew into cider): ⚠️ a third child of barley took
            // Lore past the smallest screen at the dial's 150 % in height (the probe's `tech tree:` line). One sentence: Lore's band.
            Id = "orchard", Name = "The orchard", Unlocks = BuildingKind.Orchard, Condition = TechCondition.OrchardForage,
            Requires = new[] { "brewery" },
            Says = "Gather more from the wild, and a forager brings home a graft from a wild apple tree: an orchard, its fruit a generation off, and hives.",
        },
        new TechNodeRow
        {
            // ⭐ 7D (`fields-garden.md §5.1`; Joe's call 1, D1241) — a crop, barley's shape, on the ground trunk; learned when the first
            // dry year is told. One sentence: Lore's band holds it (`tech tree:`).
            Id = "rye", Trunk = "ground", Name = "Rye", UnlocksCrop = 6, Condition = TechCondition.DryYearTold,
            Says = "When the first dry year is told, the old farmers remember rye — a grain that stands a dry summer better.",
        },
        new TechNodeRow
        {
            // ⭐ 7G (`kitchen.md §0` call 6) — learned the spring a barn keeps milk beasts with a herdsman seated. ⚠️ On Cloth and hide,
            // the herd's other goods, NOT on Herd: a new lane took Lore past the smallest screen at the dial's 150 % (the probe's
            // `tech tree:` line, 708 high against 611) — a root on a lane widens it, a new lane deepens the map.
            Id = "creamery", Trunk = "cloth", Name = "The creamery", Unlocks = BuildingKind.Creamery, Condition = TechCondition.MilkBeastsKept,
            Says = "Keep cattle or goats through a winter with a herder to milk them, and somebody thinks to set the milk for cheese.",
        },
        new TechNodeRow
        {
            // ⭐ 7G (`kitchen.md §0` call 6) — learned by the meat and fish the village has brought in. On Fire and materials, not
            // Keeping, for the creamery's reason.
            Id = "smokehouse", Trunk = "fire", Name = "The smokehouse", Unlocks = BuildingKind.Smokehouse, Condition = TechCondition.MeatAndFishBrought,
            Says = "Bring in enough meat and fish, and somebody hangs it over a slow fire: smoked, it is worth twice as much.",
        },
        new TechNodeRow
        {
            // ⭐ 7H (`materials.md §0` call 4) — the workshop's count, twice as far. On Woods, beside it.
            Id = "sawpit", Trunk = "woods", Name = "The sawpit", Unlocks = BuildingKind.Sawpit, Condition = TechCondition.SawpitLogs,
            Says = "Fell timber enough, and somebody saws a log into boards over a pit — planks, for the buildings that want them.",
        },
        new TechNodeRow
        {
            // ⭐ 7H (call 4) — the clay pit and the kiln, learned together on the bread baked, in ONE chip (D1255): two chips, the clay
            // pit and the kiln behind it, took *Fire and materials* to seven columns, and Lore to 1354 wide at the dial's 150 % against
            // the floor's 1078 (the probe's `tech tree:`); hung under the quarry instead, a second row past the floor's 611 high.
            Id = "kiln", Trunk = "fire", Name = "The kiln and the clay pit", Unlocks = BuildingKind.Kiln, Condition = TechCondition.BreadBaked,
            Says = "Bake bread enough, and somebody sees the clay at the oven's mouth bake hard: dig the bank, fire it into bricks for a warmer hearth, or roof tiles that wear slowly.",
        },
        new TechNodeRow
        {
            // ⭐ W14 (`market-stand.md §5.4`, Joe, D839: "The long walk") — learned by the far houses' own feet. One sentence:
            // Lore's band holds it (`tech tree:`).
            Id = "market-stall", Trunk = "gathering", Name = "The market stall", Unlocks = BuildingKind.MarketStall, Condition = TechCondition.LongWalk,
            Says = "When enough households walk far to shop, the far houses ask for a stall of their own.",
        },
        new TechNodeRow
        {
            // ⭐ W4 (`cemetery.md §5.1`, D395, D906) — learned at the village's first death; the small comes with it (until D1232 the
            // three sizes did: now the large has its own node and the medium is retired). One sentence: Lore's band holds it.
            Id = "cemetery", Trunk = "gathering", Name = "The cemetery", Unlocks = BuildingKind.CemeterySmall, Condition = TechCondition.SomebodyDied,
            Says = "Learned at the village's first death: somewhere its dead can lie, and somebody to keep it.",
        },
        new TechNodeRow
        {
            // ⭐ 7B (`faith-chapel.md §0`, §5.5; Joe, D1232) — learned with the large cemetery when a small one is full: a priest, and
            // a service that eases a worry. One sentence: Lore's band holds it (`tech tree:`). ⚠️ The large has no node of its own:
            // one beside the chapel took Lore past the smallest screen at the dial's 150 % (the probe's `tech tree:` line, D1232), so
            // this node names it and the large's own refusal on the bar counts the burials.
            Id = "chapel", Trunk = "gathering", Name = "The chapel", Unlocks = BuildingKind.Chapel, Condition = TechCondition.SmallCemeteryFull,
            Requires = new[] { "cemetery" },
            Says = "Once a small cemetery is full the village lays out a large one, and wants somewhere to mourn: a priest, and a service.",
        },
        new TechNodeRow
        {
            // ⭐ 7B (§5.6; Joe, D1232) — the chapel grown, at the fortieth burial.
            Id = "church", Trunk = "gathering", Name = "The church", Unlocks = BuildingKind.Church, Condition = TechCondition.Burials,
            Requires = new[] { "chapel" },
            Says = "Bury half as many again and the village outgrows its chapel: a church in stone, its services reaching much further.",
        },
        new TechNodeRow
        {
            // ⭐ W12 (`specs/gifts.md §5.1`, Joe's pick F-A, D1114) — the second tier: a checklist, each box ticked once.
            Id = "fountain", Trunk = "gifts", Name = "The fountain", Unlocks = BuildingKind.Fountain,
            Condition = TechCondition.VillageFindsItsMiddle, All = new[] { TechCondition.TownSquare, TechCondition.TownWithWater },
            Says = "When the hall, a market and a tavern stand close together and a town lives with water at every door, the village has found its middle.",
        },
        new TechNodeRow
        {
            // ⭐ W12 (§5.2, Joe's pick R-A, D1114).
            Id = "shining-rock", Trunk = "gifts", Name = "The Shining Rock", Unlocks = BuildingKind.ShiningRock,
            Condition = TechCondition.MastersEye,
            All = new[] { TechCondition.IronMined, TechCondition.HallStands, TechCondition.MasterMinerDig },
            Says = "Dig the iron, raise the hall, and a master miner may see a stone in the mine that is not iron.",
        },
        new TechNodeRow
        {
            // ⭐ D1324 (`minstrels-and-bonfire.md §3.4`; Joe: "i like your riddle concept") — hidden: a riddle until it happens.
            Id = "midwinter-fire", Trunk = "gifts", Name = "The midwinter fire", Condition = TechCondition.WoodpileNobodyCameBackFor,
            Says = "The wood is cut already. Nobody is coming back for it.",
        },
        new TechNodeRow
        {
            Id = "minstrel", Trunk = "gifts", Name = "The minstrel", Condition = TechCondition.NameThatFitsTheWork,
            Says = "A family name, and somebody who bears it doing the work it was first given for.",
        },
    };

    /// <summary>A node's state, and its progress against what it takes (`tech-tree-map.md §3.2–§3.3`).</summary>
    public static (TechState State, int Progress, int Of) StateOf(SimWorld world, TechNodeRow node)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(node);

        (int progress, int of) = ProgressOf(world, node);
        bool known = node.Condition switch
        {
            TechCondition.QuarryStands => world.GravelKnown,
            TechCondition.KnowsTechnique => node.Unlocks is BuildingKind kind && world.KnowsTheTechniqueFor(kind),
            TechCondition.NotYet => false,
            TechCondition.WoodpileNobodyCameBackFor => world.MidwinterFire is not null,
            TechCondition.NameThatFitsTheWork => world.Minstrel is { Visits: > 0 },
            TechCondition.FoundersGone => world.SaidTheFoundersAreGone,
            TechCondition.KeptGranaryYears => world.HasLiteracy,
            TechCondition.CottageFamilyTree => world.CottageLearned,
            TechCondition.ManorFamilyTree => world.ManorLearned,
            TechCondition.LibraryStands => world.SchoolLearned,
            TechCondition.ForageGathered => world.BarleyLearned,
            TechCondition.OrchardForage => world.OrchardLearned,
            TechCondition.DryYearTold => world.RyeLearned,
            TechCondition.MilkBeastsKept => world.CreameryLearned,
            TechCondition.MeatAndFishBrought => world.SmokehouseLearned,
            TechCondition.SawpitLogs => world.SawpitLearned,
            TechCondition.StoneLaid => world.MasonsYardLearned,
            TechCondition.BreadBaked => world.KilnLearned,
            TechCondition.LongWalk => world.MarketStallLearned,
            TechCondition.EveryTechniqueKnown => world.GreatLibraryLearned,
            TechCondition.VillageFindsItsMiddle => world.FountainLearned,
            TechCondition.MastersEye => world.ShiningRockFound,
            _ => of > 0 && progress >= of,
        };

        if (known)
        {
            return (TechState.Known, progress, of);
        }

        // ⭐ A hidden gift is never in the fog (D1324): its riddle is there from the founding, and says nothing of how near it is.
        if (IsHidden(node.Condition))
        {
            return (TechState.InSight, 0, 0);
        }

        bool aParentIsKnown = false;
        IReadOnlyList<TechNodeRow> all = world.Config.TechNodeRows;
        for (int i = 0; i < node.Requires.Count && !aParentIsKnown; i++)
        {
            for (int j = 0; j < all.Count; j++)
            {
                if (all[j].Id == node.Requires[i] && StateOf(world, all[j]).State == TechState.Known)
                {
                    aParentIsKnown = true;
                    break;
                }
            }
        }

        // ⭐ D1210: a node once known and lost stays in sight — it does not go back into the fog it came out of.
        bool lost = node.Condition == TechCondition.KnowsTechnique && TechniqueOf(world, node) is { } technique
            && world.LastKnowerIds[technique.Id] != 0;
        return (aParentIsKnown || progress > 0 || lost ? TechState.InSight : TechState.Fogged, progress, of);
    }

    /// <summary>
    /// A node's progress against what it takes: <see cref="ProgressOf(SimWorld, TechCondition)"/>'s, but for a node on a
    /// technique (D1210) the nearest living worker of its skill not yet a master — their work toward mastery.
    /// </summary>
    public static (int Progress, int Of) ProgressOf(SimWorld world, TechNodeRow node)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(node);
        if (node.Condition != TechCondition.KnowsTechnique)
        {
            return ProgressOf(world, node.Condition);
        }

        if (TechniqueOf(world, node) is not { } technique || SkillOf(world, technique) is not { } skill)
        {
            return (0, 0);
        }

        int of = world.Config.MasteryWorkFor(skill);
        return NearestTo(world, technique) is { } nearest
            ? (Math.Min(nearest.FindProgressIn(skill.Id)!.Work, of), of)
            : (0, of);
    }

    /// <summary>The technique a <see cref="TechCondition.KnowsTechnique"/> node waits on — the one that unlocks its building.</summary>
    public static TechniqueRow? TechniqueOf(SimWorld world, TechNodeRow node)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(node);
        return node.Condition == TechCondition.KnowsTechnique && node.Unlocks is BuildingKind kind ? world.TechniqueFor(kind) : null;
    }

    private static SkillRow? SkillOf(SimWorld world, TechniqueRow technique)
    {
        for (int i = 0; i < world.Config.Skills.Count; i++)
        {
            if (world.Config.Skills[i].Id == technique.Skill)
            {
                return world.Config.Skills[i];
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ The living villager nearest to working this technique out: of those in its skill and not yet masters, the most work
    /// put in, the lowest id breaking a tie — or null (D1210, `paving.md §11.4`). A master who came with the founding never
    /// works it out (D227), so masters are left out: with a master of the village's own living, the node is known anyway.
    /// </summary>
    public static Villager? NearestTo(SimWorld world, TechniqueRow technique)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(technique);
        Villager? nearest = null;
        int most = 0;
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager villager = world.Villagers[i];
            if (villager.Alive && villager.FindProgressIn(technique.Skill) is { Mastered: false, Work: > 0 } progress && progress.Work > most)
            {
                nearest = villager;
                most = progress.Work;
            }
        }

        return nearest;
    }

    /// <summary>
    /// ⭐ Whether a node on a technique is known only in living people — no library has it — so Lore ticks it in the warning ink
    /// (D1210, `paving.md §11.5`). False for any other node.
    /// </summary>
    public static bool HeldOnlyInPeople(SimWorld world, TechNodeRow node) =>
        TechniqueOf(world, node) is { } technique && world.KnowledgeStates[technique.Id] == KnowledgeState.Known;

    /// <summary>
    /// ⭐ Who holds what a node waits on, in one sentence — or null for a node that is not about holding (D1210,
    /// `paving.md §11.5`). The roads: <i>Gravel roads</i> on the standing quarry; <i>Cobbled roads</i> on its technique, written
    /// (the library), known in people (by name), lost (who it went with) or never known (the nearest). From the sim, so Lore,
    /// Records and the log cannot disagree about who knows it.
    /// </summary>
    public static string? HoldingOf(SimWorld world, TechNodeRow node)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(node);
        if (IsHidden(node.Condition))
        {
            return HiddenStands(world, node.Condition);
        }

        if (node.Condition == TechCondition.QuarryStands)
        {
            return world.GravelKnown ? "Known — while a quarry stands. It is in the build menu." : "No quarry stands.";
        }

        if (TechniqueOf(world, node) is not { } technique || SkillOf(world, technique) is not { } skill)
        {
            return null;
        }

        string trade = world.Config.JobsCatalog.FirstOrDefault(j => j.Id == (int)skill.GrownBy)?.Name ?? skill.Name;
        KnowledgeState state = world.KnowledgeStates[technique.Id];
        if (state == KnowledgeState.Established)
        {
            string library = world.Libraries.FirstOrDefault(l => !l.Closed && l.Holds(technique.Id))?.Name ?? "the library";
            return $"Known — written down at {library}. The village keeps it.";
        }

        if (state == KnowledgeState.Known)
        {
            var names = new List<string>();
            for (int i = 0; i < world.Villagers.Count; i++)
            {
                if (world.Carries(world.Villagers[i], technique))
                {
                    names.Add(world.Villagers[i].Name);
                }
            }

            string who = names.Count switch
            {
                0 => "somebody living",
                1 => names[0],
                2 => $"{names[0]} and {names[1]}",
                _ => $"{names[0]}, {names[1]} and {names.Count - 2} others",
            };
            return $"Known to {who} — written down nowhere, so it goes with them.";
        }

        string nearest = NearestTo(world, technique) is { } near
            ? $"The nearest: {near.Name}, {near.FindProgressIn(skill.Id)!.Ticks / world.Config.TicksPerYear} years {skill.YearsPhrase}."
            : $"Nobody here is {SimWorld.WithArticle(trade)} yet.";
        return world.LastKnowerIds[technique.Id] != 0
            ? $"Lost with {world.LastKnowerOf(technique.Id)}. A master {trade} can work it out again. {nearest}"
            : nearest;
    }

    /// <summary>
    /// The gate's own number and its bar — read from the same state and the same config key the sim
    /// gates on, never a second copy (`tech-tree-map.md §3.3`).
    /// </summary>
    public static (int Progress, int Of) ProgressOf(SimWorld world, TechCondition condition)
    {
        ArgumentNullException.ThrowIfNull(world);

        switch (condition)
        {
            case TechCondition.StoneDug:
                return (world.StoneEverDug, world.Config.QuarryUnlockStone);
            case TechCondition.IronDug:
                return (world.IronEverDug, world.Config.SmithyUnlockIron);
            case TechCondition.IronToolsForged:
                return (world.IronToolsEverForged, world.Config.MineUnlockIronTools);
            case TechCondition.WheatReaped:
                return (world.WheatEverReaped, world.Config.MillUnlockWheat);
            case TechCondition.LeatherHeld:
                return (world.LeatherEverHeld, world.Config.TailorUnlockLeather);
            case TechCondition.LogsFelled:
                return (world.LogsEverFelled, world.Config.WorkshopUnlockLogs);
            case TechCondition.ForageGathered:
                return (world.ForagedEver, world.Config.BarleyUnlockForage);
            case TechCondition.OrchardForage:
                return (world.ForagedEver, world.Config.OrchardUnlockForage);
            case TechCondition.DryYearTold:
                return (world.RyeLearned ? 1 : 0, 1);
            case TechCondition.MilkBeastsKept:
                return (world.CreameryLearned ? 1 : 0, 1);
            case TechCondition.MeatAndFishBrought:
                return (world.SmokeableEver, world.Config.SmokehouseUnlockFood);
            case TechCondition.SawpitLogs:
                return (world.LogsEverFelled, world.Config.SawpitUnlockLogs);
            case TechCondition.StoneLaid:
                return (world.StoneEverLaid, world.Config.MasonsYardUnlockStone);
            case TechCondition.BreadBaked:
                return (world.BreadEverBaked, world.Config.KilnUnlockBread);
            case TechCondition.EveryTechniqueKnown:
                return (world.TechniquesKnown(), world.TechniquesCatalog.Count);
            case TechCondition.VillageFindsItsMiddle:
                return (Ticked(world.FountainTicks), 2);
            case TechCondition.MastersEye:
                return (Ticked(world.ShiningRockTicks) + (world.ShiningRockFound ? 1 : 0), 3);
            case TechCondition.TownSquare or TechCondition.TownWithWater or TechCondition.IronMined or TechCondition.HallStands
                or TechCondition.MasterMinerDig:
                return (BoxOf(world, condition).Ticked ? 1 : 0, 1);
            case TechCondition.QuarryStands:
                return (world.GravelKnown ? 1 : 0, 1);
            case TechCondition.SomebodyDied:
                return (Math.Min(world.DeathsEver, 1), 1);
            case TechCondition.SmallCemeteryFull:
                return (Math.Min(world.BurialsEver, world.SmallCemeteryHolds), world.SmallCemeteryHolds);
            case TechCondition.Burials:
                return (Math.Min(world.BurialsEver, world.Config.ChurchUnlockBurials), world.Config.ChurchUnlockBurials);
            case TechCondition.LongWalk:
                return (Math.Min(world.HouseholdsThatWalkedFar, world.Config.MarketStallHouseholds), world.Config.MarketStallHouseholds);
            case TechCondition.VillageSize:
                return (Math.Min(world.MostEverAlive, world.Config.BridgeUnlockPopulation), world.Config.BridgeUnlockPopulation);
            case TechCondition.CrossingsWalked:
                return (world.BridgeCrossings, world.Config.StoneBridgeUnlockCrossings);
            case TechCondition.CottageFamilyTree or TechCondition.ManorFamilyTree:
                // Two factors, one bar: the lesser of the two in hundredths, so the bar is full only when both are.
                // The manor's is nought until the cottage is learned, so it waits in the fog behind it.
                (int generation, int ofGeneration, int people, int ofPeople) = FamilyTreeOf(world, condition);
                if (condition == TechCondition.ManorFamilyTree && !world.CottageLearned)
                {
                    return (0, 100);
                }

                int byGeneration = ofGeneration <= 0 ? 100 : Math.Min(100, generation * 100 / ofGeneration);
                int byPeople = ofPeople <= 0 ? 100 : Math.Min(100, people * 100 / ofPeople);
                return (Math.Min(byGeneration, byPeople), 100);
            case TechCondition.KeptGranaryYears:
                int years = world.FirstGranaryTick == 0 || world.Tick < world.FirstGranaryTick
                    ? 0
                    : (int)((world.Tick - world.FirstGranaryTick) / (ulong)world.Config.TicksPerYear);
                return (Math.Min(years, world.Config.LiteracyYears), world.Config.LiteracyYears);
            case TechCondition.FoundersGone:
                int founders = 0;
                int gone = 0;
                for (int i = 0; i < world.Villagers.Count; i++)
                {
                    if (world.Villagers[i].Founder)
                    {
                        founders++;
                        if (!world.Villagers[i].Alive)
                        {
                            gone++;
                        }
                    }
                }

                return (gone, founders);
            default:
                return (0, 0);
        }
    }

    /// <summary>
    /// ⭐ Whether a node is one of the two hidden gifts (D1324, `minstrels-and-bonfire.md §3.4`; Joe: <i>"i like your riddle concept"</i>):
    /// something that happens to a village rather than something it learns to build. Lore marks it <i>?</i> with its riddle until it does.
    /// </summary>
    public static bool IsHidden(TechCondition condition) =>
        condition is TechCondition.WoodpileNobodyCameBackFor or TechCondition.NameThatFitsTheWork;

    /// <summary>What a node says: its row's words — and, for a hidden gift that has happened, what did it, for good (§3.4).</summary>
    public static string SaysOf(SimWorld world, TechNodeRow node)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(node);
        if (node.Condition == TechCondition.WoodpileNobodyCameBackFor && world.MidwinterFire is MidwinterFire fire)
        {
            string lit = world.FindVillager(fire.LitById) is Villager oldest ? $"{oldest.FullName}, the oldest here, lit it." : "The oldest here lit it.";
            return $"{world.WhatBecameOfThem(fire)}, and their wood was still stacked where they left it. The neighbours carried it out to open ground, and {lit}";
        }

        return node.Condition == TechCondition.NameThatFitsTheWork && world.Minstrel is { Visits: > 0 } minstrel
            ? world.WhoDrewTheMinstrel(minstrel)
            : node.Says;
    }

    /// <summary>The line under a hidden gift: nothing but the one hint before it happens, how it stands after.</summary>
    private static string HiddenStands(SimWorld world, TechCondition condition)
    {
        if (condition == TechCondition.WoodpileNobodyCameBackFor)
        {
            if (world.MidwinterFire is not MidwinterFire fire)
            {
                return string.Empty;
            }

            string lit = $"First lit in Year {fire.FoundYear}; {(fire.Winters == 1 ? "one winter" : $"{fire.Winters} winters")} so far. Whoever is young hears one of the masters there, and learns that trade twice as fast for a year.";
            int lastWinter = world.Clock.Season == Season.Winter ? world.Clock.Year : world.Clock.Year - 1;
            return fire.NoneInYear == 0 || fire.NoneInYear != lastWinter ? lit
                : fire.NoneBecause == NoFireBecause.NoOpenGround ? $"No fire last winter: no open ground near enough to the homes. {lit}"
                : $"No fire last winter: the homes needed the wood. {lit}";
        }

        return world.Minstrel switch
        {
            null => string.Empty,
            { Visits: 0 } => world.AnyTavernOpen ? "Somebody on the road has heard." : "Somebody on the road has heard, and asks if there is an ale to be had.",
            { } m => $"{world.Config.MinstrelName} {(m.Visits == 1 ? "came" : $"has come {m.Visits} times, last")} in Year {m.LastYear}. {(world.WhatTheSongsDo is string does ? $"{does} " : string.Empty)}"
                + (world.Songs.Count == 0 ? string.Empty : $"{world.Songs.Count} songs of {world.Name} are kept in the chronicle."),
        };
    }

    private static int Ticked(int boxes) => System.Numerics.BitOperations.PopCount((uint)boxes);

    /// <summary>
    /// ⭐ One box of a tier-2 checklist (W12, `specs/gifts.md §5.0`): whether it has ticked, and what the card says of it — done,
    /// or how far (<i>"43 of 50 people; 5 homes have no well in reach"</i>). Read from the sim's own state and knobs, never a copy.
    /// </summary>
    public static (bool Ticked, string Says) BoxOf(SimWorld world, TechCondition box)
    {
        ArgumentNullException.ThrowIfNull(world);
        SimConfig config = world.Config;
        switch (box)
        {
            case TechCondition.TownSquare:
            {
                bool ticked = (world.FountainTicks & SimWorld.TheSquareBox) != 0;
                string reach = $"the hall, a market and a tavern within {config.FountainSquareTiles} tiles of each other";
                return ticked
                    ? (true, $"A town square: {reach}.")
                    : (false, world.TheSquaresWidestWalk() is int widest
                        ? $"A town square: {reach} — the widest walk between them is {widest} tiles now."
                        : $"A town square: {reach} — the village has not yet a hall, a market and a tavern.");
            }

            case TechCondition.TownWithWater:
            {
                bool ticked = (world.FountainTicks & SimWorld.ATownWithWaterBox) != 0;
                string want = $"A town with water: {config.FountainTownPeople} people, and every home with a well in reach";
                if (ticked)
                {
                    return (true, want + ".");
                }

                int dry = world.HomesWithoutWater();
                return (false, $"{want} — {world.Population} people now"
                    + (dry == 0 ? ", and every home has water." : $", and {dry} {(dry == 1 ? "home has" : "homes have")} no well in reach."));
            }

            case TechCondition.IronMined:
            {
                bool ticked = (world.ShiningRockTicks & SimWorld.TheIronBox) != 0;
                return (ticked, $"{config.ShiningRockIron} iron out of the ground, by hand and at the mine"
                    + (ticked ? "." : $" — {Math.Min(world.IronEverMined, config.ShiningRockIron)} so far."));
            }

            case TechCondition.HallStands:
            {
                bool ticked = (world.ShiningRockTicks & SimWorld.TheHallBox) != 0;
                return (ticked, ticked ? "The town hall stands." : "The town hall stands — not yet.");
            }

            case TechCondition.MasterMinerDig:
                return (world.ShiningRockFound, $"A master miner's eye: {world.WhereTheMastersEyeStands()}");

            default:
                (int progress, int of) = ProgressOf(world, box);
                return (of > 0 && progress >= of, string.Empty);
        }
    }

    /// <summary>
    /// The family tree's two factors, each against its number (`house-tiers.md §4.4`) — what the card says beside the bar:
    /// the deepest generation born, and the most people ever held.
    /// </summary>
    public static (int Generation, int OfGeneration, int People, int OfPeople) FamilyTreeOf(SimWorld world, TechCondition condition)
    {
        ArgumentNullException.ThrowIfNull(world);
        return condition == TechCondition.ManorFamilyTree
            ? (world.DeepestGenerationBorn, world.Config.ManorUnlockGeneration, world.MostEverAlive, world.Config.ManorUnlockPopulation)
            : (world.DeepestGenerationBorn, world.Config.CottageUnlockGeneration, world.MostEverAlive, world.Config.CottageUnlockPopulation);
    }

    /// <summary>Whether a condition is the village learning by DOING with its hands — the kind that introduces the map (Joe, D440).</summary>
    /// <remarks>The family tree is said through <c>LearnedByDoing</c> at a birth (D721), so it introduces the map too.</remarks>
    public static bool IntroducesTheMap(TechCondition condition) =>
        condition is TechCondition.StoneDug or TechCondition.IronDug or TechCondition.IronToolsForged
            or TechCondition.WheatReaped or TechCondition.LeatherHeld or TechCondition.LogsFelled
            or TechCondition.CottageFamilyTree or TechCondition.ManorFamilyTree or TechCondition.ForageGathered
            or TechCondition.LongWalk or TechCondition.OrchardForage or TechCondition.MilkBeastsKept
            or TechCondition.MeatAndFishBrought or TechCondition.SawpitLogs or TechCondition.StoneLaid or TechCondition.BreadBaked;

    /// <summary>How deep a node sits — the longest chain of <see cref="TechNodeRow.Requires"/> above it.</summary>
    public static int DepthOf(IReadOnlyList<TechNodeRow> nodes, TechNodeRow node)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(node);

        int deepest = 0;
        for (int i = 0; i < node.Requires.Count; i++)
        {
            for (int j = 0; j < nodes.Count; j++)
            {
                if (nodes[j].Id == node.Requires[i])
                {
                    deepest = Math.Max(deepest, 1 + DepthOf(nodes, nodes[j]));
                }
            }
        }

        return deepest;
    }

    /// <summary>
    /// ⭐ What a technique is learned together with (`lore-panel.md §3.4`): every other node on the same condition, in the
    /// data's order — the same moment by <see cref="StateOf"/>'s own rule, so the mark cannot disagree with the sim. Derived,
    /// never typed. A horizon node is learned with nothing.
    /// </summary>
    public static IReadOnlyList<TechNodeRow> LearnedWith(IReadOnlyList<TechNodeRow> nodes, TechNodeRow node)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(node);
        return node.Condition == TechCondition.NotYet
            ? Array.Empty<TechNodeRow>()
            : nodes.Where(n => n.Condition == node.Condition && !ReferenceEquals(n, node) && n.Id != node.Id).ToArray();
    }

    /// <summary>
    /// Refuse a tree that cannot be drawn honestly: repeated ids, unknown parents, a cycle — and since `lore-panel.md §3.1`,
    /// a trunk list with a blank or repeated id, a node in no trunk the list has, or a chain's first node with no trunk.
    /// </summary>
    public static void Validate(IReadOnlyList<TechNodeRow> nodes, IReadOnlyList<TechTrunkRow> trunks)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(trunks);

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (TechNodeRow node in nodes)
        {
            if (string.IsNullOrWhiteSpace(node.Id) || !ids.Add(node.Id))
            {
                throw new SimConfigException($"tech_nodes repeats or blanks an id (\"{node.Id}\").");
            }
        }

        foreach (TechNodeRow node in nodes)
        {
            foreach (string parent in node.Requires)
            {
                if (!ids.Contains(parent))
                {
                    throw new SimConfigException($"tech node \"{node.Id}\" requires \"{parent}\", which is no node.");
                }
            }

            bool unlocksSomething = node.Unlocks is not null || node.UnlocksCrop is not null;
            if (unlocksSomething == (node.Condition == TechCondition.NotYet || IsHidden(node.Condition)))
            {
                throw new SimConfigException(
                    $"tech node \"{node.Id}\" must unlock a building or a crop unless it is on the horizon (not_yet) or a hidden gift, and only then.");
            }

            if (node.Unlocks is not null && node.UnlocksCrop is not null)
            {
                throw new SimConfigException($"tech node \"{node.Id}\" unlocks a building and a crop; a node unlocks one thing.");
            }
        }

        foreach (TechNodeRow node in nodes)
        {
            Climb(node, new HashSet<string>(StringComparer.Ordinal));
        }

        // The lanes (`lore-panel.md §3.1`) — after the cycle check, which TrunkOf's climb leans on.
        var trunkIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (TechTrunkRow trunk in trunks)
        {
            if (string.IsNullOrWhiteSpace(trunk.Id) || !trunkIds.Add(trunk.Id))
            {
                throw new SimConfigException($"tech_trunks repeats or blanks an id (\"{trunk.Id}\").");
            }
        }

        foreach (TechNodeRow node in nodes)
        {
            string? trunk = TrunkOf(nodes, node);
            if (trunk is null)
            {
                throw new SimConfigException(
                    $"tech node \"{node.Id}\" sits in no trunk: a chain's first node names its trunk, and the rest follow it.");
            }

            if (!trunkIds.Contains(trunk))
            {
                throw new SimConfigException($"tech node \"{node.Id}\" sits in trunk \"{trunk}\", which tech_trunks does not list.");
            }
        }

        void Climb(TechNodeRow node, HashSet<string> above)
        {
            if (!above.Add(node.Id))
            {
                throw new SimConfigException($"tech_nodes has a cycle through \"{node.Id}\".");
            }

            foreach (string parent in node.Requires)
            {
                foreach (TechNodeRow row in nodes)
                {
                    if (row.Id == parent)
                    {
                        Climb(row, new HashSet<string>(above, StringComparer.Ordinal));
                    }
                }
            }
        }
    }
}
