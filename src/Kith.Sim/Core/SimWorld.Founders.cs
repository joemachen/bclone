using Kith.Sim.Config;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ W6 — the founders' remedy chest and fever from outside (`specs/health.md §7.11`; Joe's calls 14–19, D990, and his *"hide the
/// health badge until the first fever"*). Joe: *"with the intro of health/fevers/flu/herbalist, it feels a little too difficult and
/// complex at the beginning."* So: <b>fever comes from outside</b> — no fever starts until the village has held
/// <c>fever_arrives_people</c> (15, D993); <b>the founders bring a chest of remedies</b> in their cart,
/// and <b>one of them knows herbs</b> — she sits with the fevered from the chest; <b>the herbalist's hut is learned when the chest runs
/// low, or is gone</b> (D1384), not at the first illness; and <b>nothing of health is shown until the first fever</b>. The cart
/// pulled down, <b>the chest goes home with that founder</b> (D1385, `§7.11e`) — it is never lost.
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

    /// <summary>
    /// ⭐ The founders' remedies out of the cart (D1385; Joe: <i>"yes, save it - where can it be temp stored?"</i>) — kept by the founder
    /// who knows herbs from the day the cart is pulled down until a herbalist's hut takes them. A count of the world's and in no store
    /// or larder, so nobody eats it, hauls it or counts it, and no fire or pull-down of a home takes it. Saved; hashed sparsely.
    /// </summary>
    public int FoundersChestKept { get; set; }

    /// <summary>
    /// The household that has the kept chest since the founder who knows herbs died or left; 0 while they live (it is wherever their
    /// household is) and while nothing is kept. Saved; hashed sparsely.
    /// </summary>
    public int FoundersChestHousehold { get; set; }

    /// <summary>The remedies left in the founders' chest — in the cart, or kept at a founder's (D1385).</summary>
    public int FoundersRemedies => (TheCart?.Store[Goods.Remedy] ?? 0) + FoundersChestKept;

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
    /// that"</i>): used up, or nobody alive here who knows the herbs — the hut is learned that moment, fever or no fever. ⭐ Pulling the
    /// cart down is not the chest gone (D1385). Asked only where one of the two can happen — a remedy taken, a death, a departure — and
    /// as a save from before it loads; never on a clock. So between ticks a chest that is gone has always taught the hut, and a loaded
    /// village is the one that ran on.
    /// </summary>
    /// <param name="loading">A save being opened: one from before D1385 whose cart is down lost its chest with it, and is told so.</param>
    internal void TheChestMayBeGone(bool loading = false)
    {
        SettleTheChest();
        if (FoundersRemedies == 0)
        {
            LearnTheHerbs((loading && TheCart is null ? "The founders' remedies went with their cart." : "The founders' remedies are all used.")
                + SomeoneWillHaveToGather);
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
            if (FoundersChestKept <= 0)
            {
                return false;
            }

            FoundersChestKept--;
        }

        TheChestMayBeGone();
        return true;
    }

    /// <summary>The herbalist's hut's refusal in a world founded with the chest (call 16) — said only while the chest is there (D1384).</summary>
    internal string TheChestWillDo =>
        $"The founders' chest will do for now — {Remedies(FoundersRemedies)} — the herbs are learned when it runs low.";

    /// <summary><i>"one remedy"</i>, <i>"six remedies"</i>, <i>"10 remedies"</i>.</summary>
    private static string Remedies(int count) => count == 1 ? "one remedy" : $"{CountWord(count)} remedies";

    // ---------------------------------------------------------------
    //  ⭐ The chest out of the cart (D1385, `health.md §7.11e`) — at the home of the founder who knows herbs, until a hut takes it.
    // ---------------------------------------------------------------

    /// <summary>
    /// The household that has the kept chest: the living healer's own; since their death, the one it was left with. Null while nothing
    /// is kept.
    /// </summary>
    private Household? TheChestsHousehold =>
        FoundersChestKept <= 0 ? null
            : TheFoundersHealer is Villager healer ? HouseholdOf(healer)
            : FindHousehold(FoundersChestHousehold);

    /// <summary>
    /// Where a remedy is fetched from while no hut stands: the cart while it has the chest; then the home of the household that keeps it
    /// (the one that took them in, burnt out) — or, with no home, the ground they sleep on. Null with no remedies left.
    /// </summary>
    internal Point? TheChestAt =>
        TheCart is StoreBuilding cart && cart.Store[Goods.Remedy] > 0 ? cart.Position
            : TheChestsHousehold is Household family
                ? HouseKeptBy(family).HomePosition ?? TheCart?.Position ?? Point.CentreOf(Map.FoundingSite)
            : null;

    /// <summary>Whether the founder who knows herbs has the chest with them, their household having no home (Joe's rule): used on the spot.</summary>
    internal bool TheHealerHasTheChestByThem =>
        TheFoundersHealer is not null && TheChestsHousehold is Household family && !HouseKeptBy(family).HasHome;

    /// <summary>
    /// ⭐ The cart pulled down with the chest in it: the chest is kept, and the one line saying who has it. The hut is not learned — the
    /// medicine is not gone. Nobody alive to take it, it is put by for whoever comes.
    /// </summary>
    private string TheChestLeavesTheCart(int remedies)
    {
        FoundersChestKept += remedies;
        SettleTheChest(says: false);
        string many = Remedies(remedies);
        if (Population == 0 || TheChestsHousehold is not Household family)
        {
            return $"and the founders' chest is put by for whoever comes next — {many}";
        }

        bool housed = HouseKeptBy(family).HasHome;
        return TheFoundersHealer is Villager healer
            ? housed ? $"and {healer.FullName} took the founders' chest home — {many}"
                : $"and {healer.FullName} keeps the founders' chest by them until they have a home — {many}"
            : housed ? $"and {FamilyWords.TheFamily(family.Name)} took the founders' chest home — {many}"
                : $"and {FamilyWords.TheFamily(family.Name)} keep the founders' chest by them until they have a home — {many}";
    }

    /// <summary>
    /// ⭐ WHO HAS THE CHEST, settled where that can change (a death, a departure, the last of a family moving, a re-founding), never on a
    /// clock: the founder who knows herbs, wherever they live; then the household they left it in while anyone of it lives; then another
    /// founder's; then any with somebody living. An empty valley leaves it where it is, for whoever comes next.
    /// </summary>
    internal void SettleTheChest(bool says = true)
    {
        if (FoundersChestKept <= 0 || TheFoundersHealer is not null)
        {
            FoundersChestHousehold = 0;
            return;
        }

        int before = FoundersChestHousehold;
        int from = before != 0 ? before : FindVillager(FoundersHealerId)?.HouseholdId ?? 0;
        int to = FindHousehold(from) is Household left && LivingMembersOf(left) > 0 ? from
            : (Villagers.Find(v => v.Alive && v.Founder) ?? Villagers.Find(v => v.Alive))?.HouseholdId ?? from;
        if (to == before)
        {
            return;
        }

        FoundersChestHousehold = to;
        if (says && Population > 0 && FindHousehold(to) is Household keeps)
        {
            Narrate($"The founders' chest {(to == from ? "stays with" : "passes to")} {FamilyWords.TheFamily(keeps.Name)} — "
                + $"{Remedies(FoundersChestKept)}. {Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>Somebody has moved house: the last of the household that had the chest takes it along, rather than leaving it in an empty one.</summary>
    internal void TheChestMayMoveWith(Villager mover, Household from)
    {
        if (FoundersChestKept <= 0 || from.Id != FoundersChestHousehold || mover.HouseholdId == from.Id || LivingMembersOf(from) > 0)
        {
            return;
        }

        FoundersChestHousehold = mover.HouseholdId;
        Narrate($"{mover.FullName} took the founders' chest along — {Remedies(FoundersChestKept)}. {Clock.SeasonAndYear()}.");
    }

    /// <summary>
    /// The household's card while it has the chest: <i>"The founders' chest is kept here — nine remedies, and Mabel knows the herbs."</i>
    /// On the card of the house it is in, so a burnt-out family's is on their hosts'. Null for every other.
    /// </summary>
    public string? SayTheChestIsKeptAt(Household home)
    {
        ArgumentNullException.ThrowIfNull(home);
        if (TheChestsHousehold is not Household family || HouseKeptBy(family) != home)
        {
            return null;
        }

        return (home.HasHome ? "The founders' chest is kept here" : "They keep the founders' chest by them")
            + $" — {Remedies(FoundersChestKept)}"
            + (TheFoundersHealer is Villager healer ? $", and {healer.Name} knows the herbs." : ", until a herbalist's hut stands.");
    }

    /// <summary>The healer's own card while the chest is with them, no home to put it in: <i>"Keeps the founders' chest by them — nine remedies."</i></summary>
    public string? SayTheChestIsWith(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.Id == FoundersHealerId && TheHealerHasTheChestByThem
            ? $"Keeps the founders' chest by them — {Remedies(FoundersChestKept)}." : null;
    }

    /// <summary>What pulling the cart down does with the chest in it — <i>"Pull the cart down and Mabel keeps it until one stands."</i></summary>
    private string WhoWouldKeepTheChest(StoreBuilding cart) =>
        $"Pull {cart.Name} down and {(TheFoundersHealer is Villager healer ? healer.Name + " keeps it" : Population > 0 ? "a family keeps it" : "it is put by")} "
        + "until one stands.";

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

        int left = TheCart?.Store[Goods.Remedy] ?? 0;
        if (left > 0 && TheCart is StoreBuilding cart && cart.Store.TryTake(Goods.Remedy, left))
        {
            hut.Store.Receive(Goods.Remedy, left);
        }

        // ⭐ And from the home it was kept at, the cart long down (D1385).
        if (FoundersChestKept > 0)
        {
            hut.Store.Receive(Goods.Remedy, FoundersChestKept);
            FoundersChestKept = 0;
            SettleTheChest();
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
        if (FoundersHealerId == 0 || !HealthShown || FoundersChestKept > 0) // kept at home (D1385): a later cart has none of it
        {
            return null;
        }

        string left = Remedies(FoundersRemedies);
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

        return $"The founders' chest stays in it — {Remedies(chest)}, which only a herbalist's hut keeps. {WhoWouldKeepTheChest(store)}";
    }

    /// <summary>The first case ever, in a world where fever comes from outside, says how it came (call 19).</summary>
    internal string FeverCameWith() =>
        BandsEverKnocked > 0 ? " The nomads brought a fever with them." : " Strangers brought a fever with them.";
}
