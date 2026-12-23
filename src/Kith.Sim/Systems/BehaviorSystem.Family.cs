using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

/// <summary>
/// ⭐ CHILDHOOD (`specs/family.md §5`, Joe's picks 5A and 7A, D1373): a child out with a parent — to the parent's work, and to
/// midsummer, the midwinter fire and the chapel. Never the tavern. Asked where a rest at home would begin, after every grown-up's
/// errand from the door, so it never takes a child from school and nothing above it changes for anybody grown.
/// </summary>
public sealed partial class BehaviorSystem
{
    /// <summary>
    /// A child at their door goes out with a parent: to a gathering the parent has set out for, else to the parent's work.
    /// False, touching nothing, otherwise.
    /// </summary>
    private static bool TryGoOutWithAParent(SimWorld world, Villager child) =>
        MayGoOutWithAParent(world, child) && (TryFollowToAGathering(world, child) || TryTagAlong(world, child));

    /// <summary>
    /// A child of <c>tag_along_age</c> to grown, well, empty-handed, at their own door in a house of their own — the one who may go
    /// out with a parent at all.
    /// </summary>
    private static bool MayGoOutWithAParent(SimWorld world, Villager child)
    {
        if (!child.Alive || child.CanWork || child.AgeYears < world.Config.TagAlongAge || child.SickDays > 0 || child.IsCarrying)
        {
            return false;
        }

        Household household = world.HouseholdOf(child);
        return household.HasHome && child.Tile == world.HomePlaceOf(child);
    }

    /// <summary>
    /// ⭐ §5.2: to midsummer, the midwinter fire or a service, behind a parent of this house who has set out for it or is there —
    /// once each, as a grown-up goes once, to the same place by the same walk. The arrival is the grown-ups' (a day stood, the
    /// crowd counted); the comfort is not a child's (contentment is an adult's, D802).
    /// </summary>
    private static bool TryFollowToAGathering(SimWorld world, Villager child)
    {
        Household household = world.HouseholdOf(child);
        for (int p = 0; p < 2; p++)
        {
            int parentId = p == 0 ? child.ParentIds.First : child.ParentIds.Second;
            if (parentId == 0 || world.FindVillager(parentId) is not { Alive: true } parent || parent.HouseholdId != child.HouseholdId)
            {
                continue;
            }

            switch (parent.State)
            {
                case VillagerState.WalkingToTheFountain or VillagerState.AtTheGathering
                    when (child.LastMidsummerDay == 0 || world.Today - child.LastMidsummerDay >= world.Config.DaysPerSeason)
                    && world.FountainWithinMidsummerReachOf(household) is Well fountain:
                    child.TagAlongWith = 0;
                    child.ErrandX = fountain.Tile.X;
                    child.ErrandY = fountain.Tile.Y;
                    child.State = VillagerState.WalkingToTheFountain;
                    Travel(world, child, world.PlaceAt(fountain, child), VillagerState.AtTheGathering);
                    return true;

                case VillagerState.WalkingToTheMidwinterFire or VillagerState.AtTheMidwinterFire
                    when world.TheMidwinterFireBurns
                    && (child.LastMidwinterFireDay == 0 || world.Today - child.LastMidwinterFireDay >= world.Config.DaysPerSeason)
                    && world.TheFireWithinReachOf(household) is GridPos fire
                    && !TooColdForTheWalk(world, child, fire):
                    child.TagAlongWith = 0;
                    child.ErrandX = fire.X;
                    child.ErrandY = fire.Y;
                    child.State = VillagerState.WalkingToTheMidwinterFire;
                    Travel(world, child, world.PlaceAtTheFire(fire, child), VillagerState.AtTheMidwinterFire);
                    return true;

                case VillagerState.WalkingToTheService or VillagerState.AtTheService
                    when (child.LastServiceDay == 0 || world.Today - child.LastServiceDay >= world.Config.ChapelEveryDays)
                    && world.ChapelWithinReachOf(child) is Workplace chapel && world.ChapelIsOpen(chapel):
                    child.TagAlongWith = 0;
                    child.ErrandX = chapel.Tile.X;
                    child.ErrandY = chapel.Tile.Y;
                    child.State = VillagerState.WalkingToTheService;
                    Travel(world, child, chapel.Position, VillagerState.AtTheService);
                    return true;
            }
        }

        return false;
    }

    /// <summary>The midwinter fire's own rule (D1324), for a child: nobody is sent who would be dangerously cold on arriving.</summary>
    private static bool TooColdForTheWalk(SimWorld world, Villager child, GridPos fire)
    {
        int dangerous = world.Config.ExposureThreshold * world.Config.SeekShelterPercent / 100;
        return dangerous > 0 && child.Cold + ChillOfTheWalk(world, child, fire) >= dangerous;
    }

    /// <summary>
    /// ⭐ §5.1: out of winter, a child who is not a pupil goes to whichever parent of this house is out on their work, the one whose
    /// work is nearest the door, if that is within <c>tag_along_tiles</c> — and walks beside them from there (<see cref="WalkBesideTheParent"/>).
    /// </summary>
    private static bool TryTagAlong(SimWorld world, Villager child)
    {
        if (child.IsPupil || world.Clock.Season == Season.Winter || ParentToTagAlongWith(world, child) is not Villager parent)
        {
            return false;
        }

        child.TagAlongWith = parent.Id;
        child.State = VillagerState.TaggingAlong;
        WalkBesideTheParent(world, child);
        return true;
    }

    /// <summary>
    /// The parent of this child's house who is out on their trade's work just now, at a standing workplace within
    /// <c>tag_along_tiles</c> of the door by the cost field — the nearest, the lower id on a tie; null when there is none.
    /// </summary>
    internal static Villager? ParentToTagAlongWith(SimWorld world, Villager child)
    {
        if (world.HouseholdOf(child).HomeTile is not GridPos home)
        {
            return null;
        }

        Villager? best = null;
        int bestCost = int.MaxValue;
        for (int p = 0; p < 2; p++)
        {
            int parentId = p == 0 ? child.ParentIds.First : child.ParentIds.Second;
            if (parentId == 0 || world.FindVillager(parentId) is not Villager parent || !IsOutAtTheirWork(world, child, parent))
            {
                continue;
            }

            int cost = world.TravelCost.Cost(home, world.FindWorkplace(parent.WorkplaceId)!.Tile);
            if (cost == TravelCostField.Unreachable || cost / TravelCostField.BaseTileCost > world.Config.TagAlongTiles)
            {
                continue;
            }

            if (cost < bestCost || (cost == bestCost && best is not null && parent.Id < best.Id))
            {
                (best, bestCost) = (parent, cost);
            }
        }

        return best;
    }

    /// <summary>A living grown parent of this child's own house, holding a trade at a standing workplace and out on its work now.</summary>
    private static bool IsOutAtTheirWork(SimWorld world, Villager child, Villager parent) =>
        parent.Alive
        && parent.CanWork
        && parent.HouseholdId == child.HouseholdId
        && parent.HasJob
        && world.FindWorkplace(parent.WorkplaceId) is { IsSite: false }
        && SkillSystem.OutOnTheWork(parent.State);

    /// <summary>
    /// A tick out with the parent (§5.1): walking where they walk — to where their walk ends, so the child takes their road — and,
    /// once the parent stands at the work, standing beside them. Home when the work is done: the parent off it (home, a rest, an
    /// evening anywhere), winter come, the child ill or grown.
    /// </summary>
    private static void WalkBesideTheParent(SimWorld world, Villager child)
    {
        if (world.FindVillager(child.TagAlongWith) is not Villager parent
            || child.CanWork
            || child.SickDays > 0
            || world.Clock.Season == Season.Winter
            || !IsOutAtTheirWork(world, child, parent))
        {
            child.TagAlongWith = 0;
            GoHome(world, child);
            return;
        }

        // Walking: to where the walk ends — beside the place they will stand, once its last leg says where that is.
        if (parent.LegTicks > Fixed.Zero)
        {
            Travel(world, child, parent.LegTarget, VillagerState.TaggingAlong,
                parent.LegTo.ToTile() == parent.LegTarget ? Beside(parent.LegTo) : null);
            return;
        }

        Travel(world, child, parent.Tile, VillagerState.TaggingAlong, Beside(parent.Position));
    }

    /// <summary>A third of a tile to one side of a point, on its own tile — beside whoever stands there, never on them.</summary>
    internal static Point Beside(Point where)
    {
        var aside = new Point(Fixed.FromRatio(1, 3), Fixed.Zero);
        Point right = where + aside;
        return right.ToTile() == where.ToTile() ? right : where - aside;
    }
}
