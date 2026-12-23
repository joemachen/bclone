using Kith.Sim.Systems;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ What the card and the page say of widows and orphans (`specs/family.md §3`, D1372) — worked out from what is kept each time it
/// is asked, never kept as text, as the chronicle's readers are (`chronicle.md §3.1`).
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// The widowed's line (§3.1) — <i>"Widowed in Summer, Year 40 — may pair again from Spring, Year 42."</i> — null for anybody
    /// whose last partner is living, or who never paired. Pairing comes at the year's turn, so the date said is the first turn after
    /// the mourning.
    /// </summary>
    public string? WidowedNote(Villager v)
    {
        ArgumentNullException.ThrowIfNull(v);
        if (HouseholdSystem.WidowedAt(this, v) is not ulong died || v.LifeStage == LifeStage.Child)
        {
            return null;
        }

        ulong free = died + ((ulong)Config.RemarryMourningSeasons * (ulong)Config.TicksPerSeason);
        ulong year = (ulong)Config.TicksPerYear;
        ulong turn = (free + year - 1) / year * year;
        string when = turn > Tick ? $"may pair again from {SeasonAndYearOf(turn)}" : "free to pair again at the year's turn";
        return $"Widowed in {SeasonAndYearOf(died)} — {when}.";
    }

    /// <summary>An orphan's line (§3.2) — <i>"Went to live with Mira Ashford, their grandparent, in Spring, Year 40."</i> — or null.</summary>
    public string? TakenInNote(Villager v)
    {
        ArgumentNullException.ThrowIfNull(v);
        if (v.WentToLiveWith == 0 || FindVillager(v.WentToLiveWith) is not Villager with)
        {
            return null;
        }

        return $"Went to live with {with.FullName}, {RelationOf(v, with)}, in {SeasonAndYearOf(v.WentToLiveAtTick)}.";
    }

    /// <summary>
    /// A child with no grown-up at home whom no house could take in (§3.2) — said, not silent (§1.1): <i>"No grown-up is left at
    /// home, and no house in the valley has room to take them in."</i> Null for anybody else.
    /// </summary>
    public string? AloneAtHome(Villager v)
    {
        ArgumentNullException.ThrowIfNull(v);
        if (!v.Alive || v.LifeStage != LifeStage.Child || FindHousehold(v.HouseholdId) is not Household home)
        {
            return null;
        }

        foreach (int id in home.MemberIds)
        {
            if (FindVillager(id) is { CanWork: true } member && member.HouseholdId == home.Id)
            {
                return null;
            }
        }

        return "No grown-up is left at home, and no house in the valley has room to take them in.";
    }

    /// <summary>How an orphan's new household is kin to them, from the parents kept — <i>"a neighbour"</i> when it is not.</summary>
    private string RelationOf(Villager child, Villager with)
    {
        List<Villager> parents = ParentsOf(child);
        if (parents.Any(p => p.ParentIds.First == with.Id || p.ParentIds.Second == with.Id))
        {
            return "their grandparent";
        }

        if (with.ParentIds.First != 0 && Shares(with.ParentIds, child.ParentIds))
        {
            return "their sibling";
        }

        return with.ParentIds.First != 0 && parents.Any(p => p.ParentIds.First != 0 && Shares(with.ParentIds, p.ParentIds))
            ? "their parent's sibling"
            : "a neighbour";
    }

    /// <summary>
    /// ⭐ The page's pairing line with every partner in order (§3.1): <i>"Paired with Mira Cooper in Year 12, widowed in Year 40;
    /// paired with Edda Weaver in Year 44."</i> The former partners only — the last is said by <c>Paired</c> as it always was.
    /// </summary>
    private string FormerPairings(Villager v)
    {
        var said = new List<string>();
        foreach (FormerPartner f in v.FormerPartners)
        {
            if (FindVillager(f.Id) is not Villager was)
            {
                continue;
            }

            string when = f.PairedYear != 0 ? $" in Year {f.PairedYear}" : string.Empty;
            string ended = was.DiedAtTick is ulong died ? $", widowed in Year {SimClock.FromTick(died, Config).Year}" : string.Empty;
            said.Add($"{(said.Count == 0 ? "Paired" : "paired")} with {was.FullName}{when}{ended}");
        }

        return string.Join("; ", said);
    }

    /// <summary>
    /// ⭐ What a child out with a parent is doing, for their card (`family.md §5.1`, D1373): <i>"with Hal at Eastfield"</i>, or
    /// <i>"walking out with Hal to Eastfield"</i> while they walk — or null for anybody else.
    /// </summary>
    public string? SayTheTagAlong(Villager v)
    {
        ArgumentNullException.ThrowIfNull(v);
        if (v.State != VillagerState.TaggingAlong || FindVillager(v.TagAlongWith) is not Villager parent
            || FindWorkplace(parent.WorkplaceId) is not Workplace work)
        {
            return null;
        }

        return v.LegTicks > Fixed.Zero ? $"walking out with {parent.Name} to {work.Name}" : $"with {parent.Name} at {work.Name}";
    }

    /// <summary>
    /// ⭐ The head start, for the page (`family.md §5.1`, Joe's pick 6A, D1373): <i>"As a child, 40 days at a parent's side at their
    /// work — a head start at forestry."</i> One clause a trade, the most days first; null when they never went out.
    /// </summary>
    public string? HeadStartNote(Villager v)
    {
        ArgumentNullException.ThrowIfNull(v);
        var said = new List<string>();
        foreach (SkillProgress p in v.Skills.Where(s => s.AtAParentsSide > 0).OrderByDescending(s => s.AtAParentsSide).ThenBy(s => s.SkillId))
        {
            if (Config.SkillWithId(p.SkillId) is not SkillRow skill)
            {
                continue;
            }

            int days = p.AtAParentsSide / Math.Max(1, Config.TicksPerDay);
            string when = days switch { 0 => "less than a day", 1 => "a day", _ => $"{days} days" };
            said.Add($"{when} at {skill.Name}");
        }

        return said.Count == 0 ? null : $"As a child, out with a parent at their work: {string.Join("; ", said)} — a head start.";
    }
}
