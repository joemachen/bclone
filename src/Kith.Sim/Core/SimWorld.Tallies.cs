using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>Logs ever felled — counted at the stump, the tick they leave the tree (D382).</summary>
    /// <remarks>
    /// <para>
    /// ⚠️ <b>Not <see cref="LifetimeLogsFelled"/>, which is not a felling count at all.</b> That sums
    /// every store's <c>Produced(Logs)</c>, and a store's produced counter rises on every
    /// <c>Add</c> — a log carried warehouse → woodyard counts twice, a log set down on the ground
    /// (D134) never counts, and a demolished store takes its count with it. The firewood
    /// conservation guard was written against it and passed on the fixture's slack for a year;
    /// D382's bigger stores changed the fixture's growth and the slack went. These two are the
    /// real numbers, and the guard reads them.
    /// </para>
    /// <para>
    /// Statistics, not state: nothing in the sim reads them, so they are not hashed. ⚠️ <b>Since D678 the workshop's
    /// flag is set from this one where it moves (<see cref="Felled"/>), and the flag is the state</b> — the gate reads
    /// <see cref="WorkshopLearned"/>, never this counter, so this stays a statistic (`workshop-and-the-carpenter.md
    /// §4.1a`, choice 2; the gap is written beside the flag in `StateHash.cs`).
    /// </para>
    /// </remarks>
    public int LogsEverFelled { get; internal set; }

    /// <summary>Logs ever taken from a yard to be split — counted at the block (D382).</summary>
    public int LogsEverSplit { get; internal set; }

    /// <summary>Stone ever dug out of a seam by hand — the whole tile's, carried or left (`quarry.md §3.2`).</summary>
    /// <remarks>
    /// ⛔ <b>State, not a statistic, and hashed</b> — unlike <see cref="LogsEverFelled"/> beside it:
    /// the quarry's unlock reads it (D434), so two villages that differ here differ in what the
    /// player may build. Sparsely, so a village that never dug stone hashes as it did.
    /// </remarks>
    public int StoneEverDug { get; internal set; }

    /// <summary>
    /// ⭐ Stone laid in buildings — the stone, cut stone and slate carried into every site that has stood, counted the day it stands
    /// (D1266, `materials.md §5.2`). What teaches the mason's yard at <c>masons_yard_unlock_stone</c>.
    /// </summary>
    /// <remarks>
    /// A statistic, not hashed — the workshop's shape (D678): the yard's latch is the state, set from this where it moves
    /// (<see cref="Complete"/>), and the latch is hashed. An older save carries none, so it is back-filled at load from the buildings
    /// standing (<see cref="StoneInTheBuildingsStanding"/>).
    /// </remarks>
    public int StoneEverLaid { get; internal set; }

    /// <summary>Iron ever dug out of a seam by hand — what the smithy gift counts (D395, D434).</summary>
    /// <remarks>Hashed sparsely, for <see cref="StoneEverDug"/>'s reason.</remarks>
    public int IronEverDug { get; internal set; }

    /// <summary>
    /// ⭐ Iron ever out of the ground, by hand and at the mine — what the Shining Rock's first box counts (W12, `specs/gifts.md
    /// §5.2`). A statistic, not hashed: the box it ticks is the state (<see cref="ShiningRockTicks"/>), the workshop's shape
    /// (D678). An older save is seeded from what it shows (§5.5).
    /// </summary>
    public int IronEverMined { get; internal set; }

    /// <summary>Tools ever forged at a smithy — counted at the anvil (D391). A statistic, not hashed.</summary>
    public int ToolsEverForged { get; internal set; }

    /// <summary>Iron tools ever forged — what the mine's unlock counts (D449, `iron-mine.md §3.4`).</summary>
    /// <remarks>
    /// ⛔ <b>State, and hashed sparsely</b> — unlike <see cref="ToolsEverForged"/> beside it: it decides
    /// what the player may build. A village that never forged iron hashes as it did.
    /// </remarks>
    public int IronToolsEverForged { get; internal set; }

    /// <summary>Wheat ever reaped from a field — what the mill's unlock counts (D522, `food-chain.md §7`).</summary>
    /// <remarks>
    /// ⛔ <b>State, and hashed sparsely</b>: it decides what the player may build. Only the reap counts —
    /// wheat that arrives in a cart or a gift is not wheat the village grew.
    /// </remarks>
    public int WheatEverReaped { get; internal set; }

    /// <summary>
    /// Leather the village has ever taken in — the hunt's hide and the cull's (`clothing.md §3.6`, D659). The
    /// tailor's shop is learned when it crosses <c>tailor_unlock_leather</c>.
    /// </summary>
    /// <remarks>⛔ <b>State, and hashed sparsely</b>: it decides what the player may build. ⚠️ It moves the Phase 5
    /// golden, whose posed lodge and herd make leather (`phase-5-golden.md §11`) — proved to move for this alone.</remarks>
    public int LeatherEverHeld { get; internal set; }

    /// <summary>
    /// Wool the village has ever taken in — shorn, off a cull, or left by a boat (W10, `warm-clothing.md §5.5`). The tailor sews
    /// wool coats from the day it reaches <c>wool_coat_unlock_wool</c>, and wool shows in the lists from its first fleece (§5.6).
    /// </summary>
    /// <remarks>⛔ State, and hashed sparsely (0xA5): it decides what the tailor may sew, as <see cref="LeatherEverHeld"/>.</remarks>
    public int WoolEverHeld { get; internal set; }

    /// <summary>Wool has come in — <paramref name="amount"/> fleeces shorn, off a cull, or off a boat (W10).</summary>
    internal void HeldWool(int amount)
    {
        if (amount > 0)
        {
            WoolEverHeld += amount;
        }
    }

    /// <summary>Coats ever sewn at a tailor's shop — a statistic, not hashed, as <see cref="FlourEverGround"/>.</summary>
    public int CoatsEverSewn { get; internal set; }

    /// <summary>
    /// A hide has come in — <paramref name="amount"/> leather off a hunt or a cull — and the tailor's shop is learned
    /// when the count crosses <c>tailor_unlock_leather</c> (D659): a stop like the mill's, paid for, no gift.
    /// </summary>
    internal void HeldLeather(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        bool knewHow = IsUnlocked(BuildingKind.TailorShop);
        LeatherEverHeld += amount;
        if (!knewHow && IsUnlocked(BuildingKind.TailorShop))
        {
            LearnedByDoing(
                "The village learned to sew",
                $"The village has handled {LeatherEverHeld} leather, and somebody has worked out how to cut and sew it "
                + "into a coat — a roof you wear, that keeps the open ground in winter as kind as a roof. Build a "
                + $"tailor's shop. {Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>
    /// Flour ever ground at a mill — counted at the stones (D522). A statistic, not hashed, as
    /// <see cref="BreadEverBaked"/>: since D523 the bakery is learned with the mill, so nothing reads it.
    /// </summary>
    public int FlourEverGround { get; internal set; }

    /// <summary>Bread ever baked — counted at the oven (D522). A statistic, not hashed, as <see cref="ToolsEverForged"/>.</summary>
    public int BreadEverBaked { get; internal set; }

    /// <summary>
    /// A field has given up <paramref name="amount"/> of <paramref name="grain"/> — counted at the reap,
    /// and the mill and the bakery learned together when the wheat crosses <c>mill_unlock_wheat</c> (D523).
    /// </summary>
    internal void Reaped(Goods grain, int amount)
    {
        if (grain != Goods.Wheat || amount <= 0)
        {
            return;
        }

        bool knewHow = IsUnlocked(BuildingKind.Mill);
        WheatEverReaped += amount;
        if (!knewHow && IsUnlocked(BuildingKind.Mill))
        {
            // ⭐ A STOP, LIKE THE QUARRY'S (D442) — learned by doing, paid for, no gift.
            LearnedByDoing(
                "The village learned to mill and bake",
                $"The village has reaped {WheatEverReaped} wheat, and somebody has worked out what to do with "
                + "it: millstones to grind it into flour, and an oven to bake the flour into bread — which keeps "
                + "a villager full for longer than a meal of grain. Build a mill and a bakery. "
                + $"{Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>
    /// The smith at <paramref name="smithy"/> has forged <paramref name="tools"/> of <paramref name="made"/> — counted at the anvil,
    /// and the mine learned on the first iron tool (D449, `iron-mine.md §3.4`).
    /// </summary>
    internal void Forged(Workplace smithy, Goods made, int tools)
    {
        ToolsEverForged += tools;
        MadeAt(smithy, made, tools); // the smithy's history, beside the village's count (D1172)
        if (made != Goods.IronTools)
        {
            return;
        }

        bool knewHow = IsUnlocked(BuildingKind.Mine);
        IronToolsEverForged += tools;
        if (!knewHow && IsUnlocked(BuildingKind.Mine))
        {
            // ⭐ A STOP, LIKE THE QUARRY'S (D442) — learned by doing, paid for, no gift.
            LearnedByDoing(
                "The village learned to mine",
                "The smith has worked iron, and the village knows good ore when it sees it. Build an "
                + "iron mine beside an iron seam and give it the seam — a mine's face never runs out. "
                + $"{Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>Tools ever taken out of a store into somebody's hands (D391). A statistic, not hashed.</summary>
    public int ToolsEverTaken { get; internal set; }

    /// <summary>Logs ever felled, wherever they ended up.</summary>
    public int LifetimeLogsFelled()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += store.LifetimeLogsFelled;
        }

        return total;
    }

    /// <summary>Firewood ever split, wherever it ended up.</summary>
    public int LifetimeFirewoodCut()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += store.LifetimeFirewoodCut;
        }

        return total;
    }
}
