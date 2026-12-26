using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The brick hearth (`materials.md §13.2`, Joe's Ravenscar queue: <i>"bricks: a brick hearth that cuts winter firewood"</i>). A house
/// not built of bricks may have one built — <c>hearth_bricks</c> bricks and <c>hearth_work_ticks</c> of a builder's work, a repair-shaped
/// site as a roofing is — and then burns <c>hearth_saves_percent</c> less firewood a winter. The house's, as <i>keep this house as it
/// is</i> is: it goes with the house to a family that moves in, is kept through a rebuild as a cottage, and is gone when the house comes
/// down or is rebuilt as a house built of bricks (the manor keeps its bricks — it has its hearth).
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>The good a brick hearth is built of — the kiln's bricks.</summary>
    private const Goods HearthGood = Goods.Bricks;

    /// <summary>A winter's firewood <paramref name="burned"/> as the house burns it — a brick hearth's share off (§13.2).</summary>
    private int ThroughTheHearth(Household household, int burned) => household.BrickHearth ? WithAHearth(burned) : burned;

    /// <summary>A winter's firewood <paramref name="burned"/> through a brick hearth — floored, so a cabin's 24 is 16, a cottage's 12 is 8.</summary>
    private int WithAHearth(int burned) => burned * (100 - Config.HearthSavesPercent) / 100;

    /// <summary>Whether a house of this kind is built of the hearth's good — the manor is; it needs no hearth (§13.2).</summary>
    public bool BuiltWithItsHearth(BuildingKind kind) => BuildingRecipe.For(kind, Config).Of(HearthGood) > 0;

    /// <summary>
    /// Whether the family's house may have a brick hearth built now (§13.2): it stands and is open, has none, is not built of bricks,
    /// nothing else is being done to it (a repair, a roofing, a rebuild, a demolition, a fire's mending), and a kiln stands and is open
    /// to make the bricks (the roof's rule, §5.5).
    /// </summary>
    public bool HearthOffered(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        return household.HasHome && !household.HomeClosed && !household.BrickHearth && !BuiltWithItsHearth(household.HomeKind)
            && AMakerStands(HearthGood) && FireSiteOf(household) is GridPos site && RepairSiteAt(site) is null
            && DemolitionSiteAt(site) is null && !HouseRebuildOn(site) && !FireMarkAt(site);
    }

    /// <summary>The brick hearth being built in the family's house, or null.</summary>
    public Workplace? HearthSiteOf(Household household) =>
        FireSiteOf(household) is GridPos site && RepairSiteAt(site) is { Construction.BuildsAHearth: true } hearth ? hearth : null;

    /// <summary>
    /// ⭐ Build a brick hearth in the family's house (a player input on its card, §13.2): a repair-shaped site on it, of the hearth's bricks
    /// and work, worked by the builders as a repair is. Done, the house has its hearth and is mended. Refused in words when not offered.
    /// </summary>
    public PlacementVerdict BuildAHearth(Household household)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(household);
        if (!HearthOffered(household) || HomeFootprintOf(household) is not Footprint house)
        {
            return PlacementVerdict.No("A brick hearth cannot be built there now.");
        }

        string name = TheHouseOf(household);
        BuildingRow row = HomeRowOf(household);
        StandingChanged();
        Workplaces.Add(new Workplace
        {
            Store = NewStockpile(),
            Id = NextWorkplaceId(),
            Kind = JobKind.Builder,
            Name = $"{name} (a brick hearth being built)",
            Position = house.Origin,
            Capacity = 0,
            ExtentWidth = row.ExtentWidth,
            ExtentHeight = row.ExtentHeight,
            Facing = house.Facing,
            Construction = new ConstructionSite(new BuildingRecipe(Config.HearthWorkTicks, new MaterialCost(HearthGood, Config.HearthBricks)))
            {
                Kind = BuildingKind.Home,
                Name = name,
                Facing = house.Facing,
                Repairing = true,
                BuildsAHearth = true,
            },
        });
        Narrate($"{Capitalised(name)} is to have a brick hearth — then it burns {WithAHearth(WinterFirewoodOf(household))} "
            + $"firewood a winter, not {WinterFirewoodOf(household)}. {Clock.SeasonAndYear()}.", LogCategory.Building);
        return PlacementVerdict.Fine;
    }

    /// <summary>A hearth's site finished (<c>Complete</c>, a repair's finish): the house on its tiles has its brick hearth.</summary>
    private void BuildTheHearth(GridPos site, ConstructionSite plan)
    {
        if (!plan.BuildsAHearth || HouseholdAt(site) is not Household family || BuiltWithItsHearth(family.HomeKind))
        {
            return;
        }

        int burned = WinterFirewoodOf(family);
        family.BrickHearth = true;
        Narrate($"{Capitalised(TheHouseOf(family))} has a brick hearth now — it burns {WinterFirewoodOf(family)} firewood a winter where it "
            + $"burned {burned}. {Clock.SeasonAndYear()}.", LogCategory.Building);
    }

    /// <summary>The card's <i>Hearth:</i> line (§13.2), or null where there is nothing to say: no house, or no hearth to be had.</summary>
    public string? HearthLineOf(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        if (!household.HasHome || BuiltWithItsHearth(household.HomeKind))
        {
            return null;
        }

        int now = WinterFirewoodOf(household);
        if (household.BrickHearth)
        {
            return $"A brick hearth — {now:N0} firewood a winter.";
        }

        if (HearthSiteOf(household) is not null)
        {
            return $"A brick hearth is being built — then {WithAHearth(now):N0} a winter, not {now:N0}.";
        }

        return HearthOffered(household)
            ? $"An open fire — {now:N0} firewood a winter; a brick hearth would burn {WithAHearth(now):N0}."
            : null;
    }
}
