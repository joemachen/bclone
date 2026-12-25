using Kith.Sim.Config;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ W6 — the founders' remedy chest and fever from outside (`specs/health.md §7.11`; Joe's calls 14–19, D990, and his *"hide the
/// health badge until the first fever"*). Joe: *"with the intro of health/fevers/flu/herbalist, it feels a little too difficult and
/// complex at the beginning."* So: <b>fever comes from outside</b> — no fever starts until the village has held
/// <c>fever_arrives_people</c> (15, D993); <b>the founders bring a chest of remedies</b> in their cart,
/// and <b>one of them knows herbs</b> — she sits with the fevered from the chest; <b>the herbalist's hut is learned when the chest runs
/// low, or is gone</b> (D1384), not at the first illness; and <b>nothing of health is shown until the first fever</b>.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// The founder who knows herbs (their id; 0 — none: a village founded before the chest, a warm start, or the chest off). Set once
    /// at the founding; saved; hashed sparsely. Non-zero is also how the world knows it was founded with the chest.
    /// </summary>
    public int FoundersHealerId { get; set; }

    /// <summary>
    /// The tick of the village's first fever (null until then) — from it, health is shown and the run down take to bed. Set once;
    /// saved; hashed sparsely. An old save with a fever on its record reads as past it.
    /// </summary>
    public ulong? FirstFeverTick { get; set; }

    /// <summary>Whether fever comes from outside in this world (`fever_arrives_people` above nought, fever on).</summary>
    internal bool FeverComesFromOutside => Config.FeverOn && Config.FeverArrivesPeople > 0;

    /// <summary>
    /// ⭐ Whether fever may start here yet (Joe, D993: <i>"15 people to give some separation from the 10-people milestone"</i>, the wooden
    /// bridge): always, as built, when it does not come from outside; otherwise once it has come, or the village has held
    /// `fever_arrives_people` (15) — nomads or not. Derived: every part of it is already state (`MostEverAlive` is the peak).
    /// </summary>
    internal bool FeverMayCome =>
        !FeverComesFromOutside || FirstFeverTick is not null || MostEverAlive >= Config.FeverArrivesPeople;

    /// <summary>
    /// ⭐ Whether health is shown — the card's pill, the strip's count, the village's diet warnings (Joe: *"we should hide the health
    /// badge until the first fever"*, D990). Always, as built, when fever does not come from outside.
    /// </summary>
    public bool HealthShown => !FeverComesFromOutside || FirstFeverTick is not null;

    /// <summary>
    /// Since when the herbs have been known — the grace before fever may kill counts from it (Joe's call 3): the founding, in a
    /// world founded with a founder who knows herbs; otherwise the first illness, as piece 2 built it.
    /// </summary>
    internal ulong? HerbsKnownSince => FoundersHealerId != 0 ? 0UL : FirstIllnessTick;

    /// <summary>The remedies left in the founders' chest — the cart's — or none, with the cart gone.</summary>
    public int FoundersRemedies => TheCart?.Store[Goods.Remedy] ?? 0;

    /// <summary>The founder who knows herbs, alive, or null.</summary>
    public Villager? TheFoundersHealer => FoundersHealerId != 0 && FindVillager(FoundersHealerId) is { Alive: true } v ? v : null;

    /// <summary>
    /// ⭐ The chest at the founding (call 15(a)): `founders_remedies` in the cart, and — call 16 — one founder who knows herbs: the
    /// first who came with no trade of their own (the last founder otherwise), seeded as a journeyman herbalist — three quarters of a
    /// master, past the speed step, as every journeyman founder is (D187). No draw: the roster is settled and read in id order.
    /// </summary>
    private void PackTheFoundersChest(SimConfig config, StoreBuilding cart)
    {
        if (!config.FeverOn || config.FoundersRemedies <= 0)
        {
            return;
        }

        cart.Store.Add(Goods.Remedy, config.FoundersRemedies);
        Villager? healer = null;
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager v = Villagers[i];
            if (!v.Founder || !v.CanWork)
            {
                continue;
            }

            healer = v;
            if (v.Skills.Count == 0)
            {
                break;
            }
        }

        if (healer is null || config.Skills.FirstOrDefault(s => s.GrownBy == JobKind.Herbalist) is not SkillRow herbalism)
        {
            return;
        }

        FoundersHealerId = healer.Id;
        SkillProgress progress = healer.ProgressIn(herbalism.Id);
        progress.Work = config.MasteryWorkFor(herbalism) * 3 / 4;
        progress.Ticks = config.MasteryYearsFor(herbalism) * config.TicksPerYear * 3 / 4;
    }

    /// <summary>
    /// ⭐ The chest running low, in a world founded with it (call 16): down to `founders_remedies_low` once fever has come. Asked at a
    /// day's end (<c>HealthSystem</c>).
    /// </summary>
    internal void CheckTheFoundersChest()
    {
        if (FirstFeverTick is not null && FoundersRemedies is > 0 and int left && left <= Config.FoundersRemediesLow)
        {
            LearnTheHerbs("The founders' remedies are nearly gone." + SomeoneWillHaveToGather);
        }
    }

    /// <summary>
    /// ⭐ THE CHEST GONE (D1384; Joe, asked <i>"Let the herbalist's hut be built once the founders' medicine is gone?"</i>: <i>"Yes, do
    /// that"</i>): used up, left with the cart, or nobody alive here who knows the herbs — the hut is learned that moment, fever or no
    /// fever. Asked only where one of the three can happen — a remedy taken, a death, a departure, the cart pulled down — and as a
    /// save from before it loads; never on a clock. So between ticks a chest that is gone has always taught the hut, and a loaded
    /// village is the one that ran on.
    /// </summary>
    /// <param name="cartDown">The cart coming down this moment, said in the same message — the one the log would have had.</param>
    internal void TheChestMayBeGone(string? cartDown = null)
    {
        if (TheCart is null)
        {
            LearnTheHerbs((cartDown ?? "The founders' remedies went with their cart.") + SomeoneWillHaveToGather);
        }
        else if (FoundersRemedies == 0)
        {
            LearnTheHerbs("The founders' remedies are all used." + SomeoneWillHaveToGather);
        }
        else if (TheFoundersHealer is null)
        {
            LearnTheHerbs("Nobody is left who knows the herbs the founders brought. Someone will have to learn them — a herbalist's hut can be built now.");
        }
    }

    private const string SomeoneWillHaveToGather = " Someone will have to gather herbs to make more — a herbalist's hut can be built now.";

    /// <summary>Whether the founders' chest is still what the village has against fever: founded with it, and the hut not learned.</summary>
    private bool TheHerbsAreTheFounders => FoundersHealerId != 0 && FirstIllnessTick is null && Config.FeverOn;

    /// <summary>
    /// The herbalist's hut learned from the chest — once, with its moment. `FirstIllnessTick` is the tick the hut is learned, as
    /// before, so the infirmary's floor counts two years from it (call 18). An empty valley is not stopped for it.
    /// </summary>
    private void LearnTheHerbs(string body)
    {
        if (!TheHerbsAreTheFounders)
        {
            return;
        }

        FirstIllnessTick = Tick;
        RaiseMoment("The founders' remedies", body, stops: Population > 0);
    }

    /// <summary>A remedy out of the founders' chest — the last one teaches the hut (D1384). False with none there.</summary>
    internal bool TakeFromTheChest()
    {
        if (TheCart?.Store.TryTake(Goods.Remedy, 1) != true)
        {
            return false;
        }

        TheChestMayBeGone();
        return true;
    }

    /// <summary>The herbalist's hut's refusal in a world founded with the chest (call 16) — said only while the chest is there (D1384).</summary>
    internal string TheChestWillDo =>
        $"The founders' chest will do for now — {CountWord(FoundersRemedies)} {(FoundersRemedies == 1 ? "remedy" : "remedies")} — the herbs are learned when it runs low.";

    /// <summary>
    /// ⭐ The first hut raised (call 16): what is left in the chest goes to its shelf, and the founder who knows herbs, alive, free and
    /// able, is its first herbalist.
    /// </summary>
    internal void TheFirstHutTakesTheChest(Workplace hut)
    {
        if (FoundersHealerId == 0 || !IsAHut(hut))
        {
            return;
        }

        int left = FoundersRemedies;
        if (left > 0 && TheCart is StoreBuilding cart && cart.Store.TryTake(Goods.Remedy, left))
        {
            hut.Store.Receive(Goods.Remedy, left);
        }

        if (TheFoundersHealer is Villager healer && healer.CanWork && healer.PinnedTrade is null && hut.WorkerIds.Count < hut.Capacity
            && healer.WorkplaceId == 0)
        {
            hut.WorkerIds.Add(healer.Id);
            healer.WorkplaceId = hut.Id;
            Narrate($"{healer.FullName}, who knows the herbs the founders brought, keeps {hut.Name}. {Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>
    /// The cart's line for the chest (call 19): <i>"Mabel knows the herbs the founders brought — six remedies left in the chest."</i>
    /// Null until health is shown (D990) — the cart's goods list still counts the remedies, as it counts its food and tools.
    /// </summary>
    public string? SayTheFoundersChest()
    {
        if (FoundersHealerId == 0 || !HealthShown)
        {
            return null;
        }

        string left = FoundersRemedies == 1 ? "one remedy" : $"{CountWord(FoundersRemedies)} remedies";
        return TheFoundersHealer is Villager healer
            ? $"{healer.Name} knows the herbs the founders brought — {left} left in the chest."
            : $"{Capitalised(left)} left in the founders' chest.";
    }

    /// <summary>
    /// ⭐ The cart's card, once it is closed or emptying with the chest in it (D1256): the chest stays, and why, and what pulling the
    /// cart down does — Joe's card read <i>"9 left to carry out"</i> over a list of dashes. Said before the first fever too: it is
    /// what is in the cart, not a health sign (D990's gate is for the pill, the count and the diet).
    /// </summary>
    public string? SayTheChestStays(StoreBuilding store)
    {
        ArgumentNullException.ThrowIfNull(store);
        int chest = store.Kind == StoreKind.Cart ? store.Store[Goods.Remedy] : 0;
        if (chest <= 0 || store.Stocking == Stocking.Open)
        {
            return null;
        }

        return $"The founders' chest stays in it — {(chest == 1 ? "one remedy" : CountWord(chest) + " remedies")}, which only a herbalist's hut "
            + "keeps. Pull the cart down and the chest goes with it.";
    }

    /// <summary>The first case ever, in a world where fever comes from outside, says how it came (call 19).</summary>
    internal string FeverCameWith() =>
        BandsEverKnocked > 0 ? " The nomads brought a fever with them." : " Strangers brought a fever with them.";
}
