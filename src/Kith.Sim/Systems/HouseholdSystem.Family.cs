using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

/// <summary>
/// ⭐ Widows and orphans (`specs/family.md §3`, Joe's picks 1A and 2A, D1372: <i>"all as recommended"</i>) — a second marriage after
/// a year's mourning, and children left with no grown-up taken in by kin, else by the nearest couple with room.
/// </summary>
/// <remarks>
/// Both are ordered as pairing always was (D15): villagers and households in id order, the first that fits taken, no score and no
/// roll — so the answer to <i>"why them?"</i> is one sentence, and the log line says it.
/// </remarks>
public sealed partial class HouseholdSystem
{
    /// <summary>
    /// ⭐ Widowed, and their mourning over (`family.md §3.1`): alive, grown, their last partner dead, and
    /// <c>remarry_mourning_seasons</c> past the death. One definition for the year's turn and the card's line.
    /// </summary>
    public static bool MayPairAgain(SimWorld world, Villager villager, SimConfig config)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(villager);
        ArgumentNullException.ThrowIfNull(config);
        return WidowedAt(world, villager) is ulong died && villager.LifeStage != LifeStage.Child
            && world.Tick >= died + ((ulong)config.RemarryMourningSeasons * (ulong)config.TicksPerSeason);
    }

    /// <summary>When a living villager's last partner died — null for the never paired, the still paired, and the dead.</summary>
    internal static ulong? WidowedAt(SimWorld world, Villager villager) =>
        villager.Alive && villager.IsPaired && world.FindVillager(villager.PartnerId) is { Alive: false, DiedAtTick: ulong died }
            ? died
            : null;

    /// <summary>
    /// ⭐ THE SECOND PASS AT THE YEAR'S TURN (§3.1) — after the first pairings, so it never takes from anybody what today's pass
    /// gives them: a widowed villager, in id order, pairs with the first free adult — widowed past mourning, or never paired and
    /// still seeking — from another household, within <c>remarry_age_gap_years</c> of their age, and not kin. A match whose house
    /// has no room for all of them is passed over for the next; a widow whom nobody suits stays widowed, as all did before.
    /// </summary>
    private static void PairTheWidowed(SimWorld world, SimConfig config, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Villager seeker = world.Villagers[i];
            if (!MayPairAgain(world, seeker, config))
            {
                continue;
            }

            for (int j = 0; j < count; j++)
            {
                Villager other = world.Villagers[j];
                if (MayPairWith(world, seeker, other, config) && TryPairAgain(world, seeker, other, config))
                {
                    break;
                }
            }
        }
    }

    /// <summary>Whether <paramref name="other"/> is someone a widowed <paramref name="seeker"/> may pair with (§3.1).</summary>
    internal static bool MayPairWith(SimWorld world, Villager seeker, Villager other, SimConfig config) =>
        other.Id != seeker.Id
        && other.HouseholdId != seeker.HouseholdId
        && (MayPairAgain(world, other, config) || IsSeekingAHome(other, config))
        && Math.Abs(other.AgeYears - seeker.AgeYears) <= config.RemarryAgeGapYears
        && !world.AreKin(seeker, other)
        && !IsParentOf(seeker, other)
        && !IsParentOf(other, seeker);

    private static bool IsParentOf(Villager parent, Villager child) =>
        child.ParentIds.First == parent.Id || child.ParentIds.Second == parent.Id;

    /// <summary>
    /// Pair two who may, in the house §3.1 says — or refuse, changing nothing, when it has no bed for everybody coming.
    /// </summary>
    private static bool TryPairAgain(SimWorld world, Villager a, Villager b, SimConfig config)
    {
        (Villager keeper, Villager mover) = WhoKeepsTheHouse(world, a, b);
        Household home = world.HouseholdOf(keeper);
        Household left = world.HouseholdOf(mover);

        // The never paired come alone, as a child leaving home always has; the widowed bring their household with them.
        var family = new List<Villager>();
        if (mover.IsPaired)
        {
            foreach (int id in left.MemberIds)
            {
                if (id != mover.Id && world.FindVillager(id) is { Alive: true } member && member.HouseholdId == left.Id)
                {
                    family.Add(member);
                }
            }
        }

        if (world.LivingMembersOf(home) + world.LodgersAt(home) + 1 + family.Count > world.HomeRowOf(home).HouseCapacity)
        {
            return false;
        }

        string keeperWas = keeper.FullName;
        string moverWas = mover.FullName;
        Remember(keeper, config);
        Remember(mover, config);

        int food = mover.IsPaired ? 0 : TakeDowry(world, left, home.Stockpile, config);
        Point? door = home.HomePosition;
        MoveIn(world, mover, home, door);
        foreach (Villager child in family)
        {
            MoveIn(world, child, home, door, keepTheirName: true);
        }

        // ⭐ A house the widowed leave empty brings its larder with them: it is theirs, and the empty house is the next couple's.
        if (world.LivingMembersOf(left) == 0)
        {
            food += CarryTheLarder(world, left, home);
        }

        keeper.PartnerId = mover.Id;
        mover.PartnerId = keeper.Id;
        keeper.PairedAtTick = world.Tick;
        mover.PairedAtTick = world.Tick;

        string widowed = WhoWasWidowed(keeperWas, moverWas, keeper, mover);
        string bringing = family.Count == 0 ? string.Empty : $" with {NamesOf(family)}";
        string larder = food > 0 ? $", bringing {food} food" : string.Empty;
        world.Narrate(
            $"{widowed}: {moverWas} moved into the {home.Name} house{bringing}{larder} — {world.Clock.SeasonAndYear()}.",
            LogCategory.Life);
        return true;
    }

    /// <summary>
    /// Whose house they live in (§3.1): a widowed one's — never the never-paired's, which is their parents'; of two widowed, the one
    /// with family at home, and of two with family or two without, the elder's (D467).
    /// </summary>
    internal static (Villager Keeper, Villager Mover) WhoKeepsTheHouse(SimWorld world, Villager a, Villager b)
    {
        if (!b.IsPaired)
        {
            return (a, b);
        }

        if (!a.IsPaired)
        {
            return (b, a);
        }

        bool aHas = HasFamilyAtHome(world, a);
        bool bHas = HasFamilyAtHome(world, b);
        if (aHas != bHas)
        {
            return aHas ? (a, b) : (b, a);
        }

        Villager elder = TheElderOf(a, b);
        return (elder, ReferenceEquals(elder, a) ? b : a);
    }

    private static bool HasFamilyAtHome(SimWorld world, Villager v) => world.LivingMembersOf(world.HouseholdOf(v)) > 1;

    /// <summary>The last partner, kept in order before a new one is taken (§3.1) — nothing for the never paired.</summary>
    private static void Remember(Villager v, SimConfig config)
    {
        if (v.PartnerId != 0)
        {
            int year = v.PairedAtTick != 0 ? SimClock.FromTick(v.PairedAtTick, config).Year : 0;
            v.FormerPartners.Add(new FormerPartner(v.PartnerId, year));
        }
    }

    private static string WhoWasWidowed(string keeperWas, string moverWas, Villager keeper, Villager mover) =>
        (keeper.FormerPartners.Count > 0, mover.FormerPartners.Count > 0) switch
        {
            (true, true) => $"{keeperWas} and {moverWas}, both widowed, paired",
            (true, false) => $"{keeperWas}, widowed, paired with {moverWas}",
            _ => $"{moverWas}, widowed, paired with {keeperWas}",
        };

    // ---------------------------------------------------------------
    //  Orphans taken in (§3.2)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ THE DAY A HOUSE HAS NO GROWN-UP LEFT (§3.2) — nobody of <c>adult_age</c> alive in it, only children — the children go to
    /// live with kin, else with the nearest couple with room: one log line, a line on each child's page. Asked every day with the
    /// roofless, since a death can come on any; it leaves a household at its first grown-up, which is nearly always its first member.
    /// </summary>
    internal static void TakeInTheOrphans(SimWorld world, SimConfig config)
    {
        for (int h = 0; h < world.Households.Count; h++)
        {
            Household house = world.Households[h];
            if (world.LivingMembersOf(house) == 0)
            {
                continue;
            }

            List<Villager>? children = null;
            bool aGrownUp = false;
            foreach (int id in house.MemberIds)
            {
                if (world.FindVillager(id) is not { Alive: true } member || member.HouseholdId != house.Id)
                {
                    continue;
                }

                if (member.CanWork)
                {
                    aGrownUp = true;
                    break;
                }

                (children ??= new List<Villager>()).Add(member);
            }

            if (!aGrownUp && children is not null)
            {
                TakeIn(world, house, children, config);
            }
        }
    }

    /// <summary>
    /// Siblings together to the first house in §3.2's order with a bed for each — a grandparent's, an aunt's or uncle's, a grown
    /// sibling's, then the nearest couple's; split only when no house can take them all, the youngest first, each to the first with a
    /// bed. A child no house can take stays, and their page says so (<see cref="SimWorld.AloneAtHome"/>).
    /// </summary>
    private static void TakeIn(SimWorld world, Household house, List<Villager> children, SimConfig config)
    {
        children.Sort(static (x, y) => x.BirthTick != y.BirthTick ? x.BirthTick.CompareTo(y.BirthTick) : x.Id.CompareTo(y.Id));
        List<(Household Home, Villager With, string Who)> takers = TakersFor(world, house, children);
        var placed = new List<(Household Home, Villager With, string Who, List<Villager> Children)>();

        foreach ((Household Home, Villager With, string Who) taker in takers)
        {
            if (BedsFree(world, taker.Home) >= children.Count)
            {
                placed.Add((taker.Home, taker.With, taker.Who, new List<Villager>(children)));
                break;
            }
        }

        if (placed.Count == 0)
        {
            for (int c = children.Count - 1; c >= 0; c--)
            {
                foreach ((Household Home, Villager With, string Who) taker in takers)
                {
                    int already = placed.Where(p => p.Home.Id == taker.Home.Id).Sum(p => p.Children.Count);
                    if (BedsFree(world, taker.Home) - already >= 1)
                    {
                        int at = placed.FindIndex(p => p.Home.Id == taker.Home.Id);
                        if (at < 0)
                        {
                            placed.Add((taker.Home, taker.With, taker.Who, new List<Villager>()));
                            at = placed.Count - 1;
                        }

                        placed[at].Children.Insert(0, children[c]);
                        break;
                    }
                }
            }
        }

        if (placed.Count == 0)
        {
            // Said once, on the day the last grown-up of the house died — not every day after.
            if (LastGrownUpDiedToday(world, house, config))
            {
                world.Narrate(
                    $"{NamesOf(children)} {(children.Count == 1 ? "is" : "are")} left alone in the {house.Name} house, and no house in "
                    + $"the valley has room to take {(children.Count == 1 ? "them" : "them all")} in — {world.Clock.SeasonAndYear()}.",
                    LogCategory.Warning);
            }

            return;
        }

        string why = WhyAlone(world, children[0]);
        foreach ((Household home, Villager with, string _, List<Villager> going) in placed)
        {
            foreach (Villager child in going)
            {
                MoveIn(world, child, home, home.HomePosition, keepTheirName: true);
                child.WentToLiveWith = with.Id;
                child.WentToLiveAtTick = world.Tick;
            }
        }

        // The larder goes to the first house that took them, once the house is left empty — a child no house could take keeps it.
        // The empty house stands for the next couple, as any does (FindAnEmptyHome).
        int food = world.LivingMembersOf(house) == 0 ? CarryTheLarder(world, house, placed[0].Home) : 0;
        for (int p = 0; p < placed.Count; p++)
        {
            string larder = p == 0 && food > 0 ? $", with the {food} food left in their larder" : string.Empty;
            world.Narrate(
                $"{NamesOf(placed[p].Children)} went to live with {placed[p].Who}{larder}, {why} — {world.Clock.SeasonAndYear()}.",
                LogCategory.Life);
        }
    }

    /// <summary>
    /// The houses that might take a household's children in, in §3.2's order, each once: whose, and how the page says them.
    /// </summary>
    internal static List<(Household Home, Villager With, string Who)> TakersFor(SimWorld world, Household house, List<Villager> children)
    {
        var takers = new List<(Household, Villager, string)>();
        var seen = new HashSet<int> { house.Id };
        void Offer(Villager? person, string who)
        {
            if (person is { CanWork: true } && seen.Add(person.HouseholdId) && world.FindHousehold(person.HouseholdId) is Household home)
            {
                takers.Add((home, person, who));
            }
        }

        var parents = new List<Villager>();
        foreach (Villager child in children)
        {
            foreach (int id in new[] { child.ParentIds.First, child.ParentIds.Second })
            {
                if (id != 0 && world.FindVillager(id) is Villager parent && !parents.Contains(parent))
                {
                    parents.Add(parent);
                }
            }
        }

        var grandparents = new List<Villager>();
        foreach (Villager parent in parents)
        {
            foreach (int id in new[] { parent.ParentIds.First, parent.ParentIds.Second })
            {
                if (id != 0 && world.FindVillager(id) is Villager grandparent && !grandparents.Contains(grandparent))
                {
                    grandparents.Add(grandparent);
                }
            }
        }

        foreach (Villager g in grandparents)
        {
            Offer(g, $"their grandparent {g.FullName}");
        }

        foreach (Villager g in grandparents)
        {
            foreach (int id in world.ChildrenOf(g.Id))
            {
                if (world.FindVillager(id) is Villager aunt && !parents.Contains(aunt))
                {
                    Offer(aunt, $"{aunt.FullName}, their parent's sibling");
                }
            }
        }

        foreach (Villager parent in parents)
        {
            foreach (int id in world.ChildrenOf(parent.Id))
            {
                if (world.FindVillager(id) is Villager sibling)
                {
                    Offer(sibling, $"their grown sibling {sibling.FullName}");
                }
            }
        }

        // Then the nearest couple with a roof, by the tile between the doors, the lower id on a tie.
        GridPos? from = house.HomeTile;
        var couples = new List<(long At, int Id, Household Home, Villager Elder)>();
        for (int i = 0; i < world.Households.Count; i++)
        {
            Household h = world.Households[i];
            if (seen.Contains(h.Id) || !h.HasHome || h.HomeClosed || h.HomeTile is not GridPos at || CoupleOf(world, h) is not Villager elder)
            {
                continue;
            }

            long dx = from is GridPos f ? at.X - f.X : 0, dy = from is GridPos g ? at.Y - g.Y : 0;
            couples.Add(((dx * dx) + (dy * dy), h.Id, h, elder));
        }

        couples.Sort(static (x, y) => x.At != y.At ? x.At.CompareTo(y.At) : x.Id.CompareTo(y.Id));
        foreach ((long _, int _, Household home, Villager elder) in couples)
        {
            seen.Add(home.Id);
            takers.Add((home, elder, $"the {home.Name} household"));
        }

        return takers;
    }

    /// <summary>The elder of a household's living couple — both grown, both under its roof — or null.</summary>
    private static Villager? CoupleOf(SimWorld world, Household household)
    {
        foreach (int id in household.MemberIds)
        {
            if (world.FindVillager(id) is { Alive: true, CanWork: true } member && member.HouseholdId == household.Id
                && world.FindVillager(member.PartnerId) is { Alive: true, CanWork: true } partner && partner.HouseholdId == household.Id)
            {
                return TheElderOf(member, partner);
            }
        }

        return null;
    }

    private static int BedsFree(SimWorld world, Household home) =>
        world.HomeRowOf(home).HouseCapacity - world.LivingMembersOf(home) - world.LodgersAt(home);

    private static bool LastGrownUpDiedToday(SimWorld world, Household house, SimConfig config)
    {
        ulong since = world.Tick >= (ulong)config.TicksPerDay ? world.Tick - (ulong)config.TicksPerDay : 0;
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager v = world.Villagers[i];
            if (v.HouseholdId == house.Id && v.DiedAtTick is ulong died && died > since && v.LifeStage != LifeStage.Child)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>"after both their parents died", or the last grown-up's death when the parents are not both kept.</summary>
    private static string WhyAlone(SimWorld world, Villager child) =>
        world.FindVillager(child.ParentIds.First) is { Alive: false } && world.FindVillager(child.ParentIds.Second) is { Alive: false }
            ? "after both their parents died"
            : "after the last grown-up in their house died";

    /// <summary>Everything a larder holds into another, as much as it takes — never produced, only changing hands.</summary>
    private static int CarryTheLarder(SimWorld world, Household from, Household into)
    {
        int food = world.FoodIn(from.Stockpile);
        for (int g = 0; g < from.Stockpile.Slots; g++)
        {
            Goods goods = (Goods)g;
            int held = from.Stockpile[goods];
            if (held > 0)
            {
                from.Stockpile.TryTake(goods, into.Stockpile.Receive(goods, held));
            }
        }

        return food - world.FoodIn(from.Stockpile);
    }

    private static string NamesOf(List<Villager> people) => people.Count switch
    {
        1 => people[0].FullName,
        2 => $"{people[0].FullName} and {people[1].FullName}",
        _ => $"{string.Join(", ", people.Take(people.Count - 1).Select(p => p.FullName))} and {people[^1].FullName}",
    };
}
