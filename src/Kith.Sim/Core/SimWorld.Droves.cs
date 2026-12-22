using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ THE DROVE (`specs/holding-pen.md §5.8`, slice B; Joe's W1–W10, <i>"All as recommended"</i>, D1343) — beasts walking on the map on
/// their own, from where they were to the barn or pen the one door chose, or off the valley by its nearest edge.
/// </summary>
/// <remarks>
/// <para>
/// ⛔ <b>Nothing re-found per tick.</b> A drove's road is taken once, Tobin's way (<see cref="SetTheCarterOnHisRoad"/>); each tick the
/// cursor walks past the tiles whose tick has come. A goal is judged again only when <see cref="BuildingGeneration"/> or
/// <see cref="ZoneMap.Edits"/> has moved since the droves last looked (the fold's guard), and once a day on the herd's beat — a barn or
/// pen falling in moves neither counter, and the edge's turn back (W4) is a daily question. Judging is idempotent — a goal still good is
/// left alone — so the guard is neither saved nor hashed (D335): a load that looks again changes nothing.
/// </para>
/// <para>
/// <b>Room is spoken for</b>: a barn's or pen's room counts the head walking to it (<see cref="WalkingTo"/>), so two droves never fill one
/// place twice. A walk of the droves — a handful — when room is asked, which is never per tick.
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>Every drove on the map, in the order they set out. Saved and hashed.</summary>
    public List<Drove> Droves { get; } = new();

    /// <summary>The next drove's id — never reused. Saved.</summary>
    internal int NextDroveId { get; set; } = 1;

    /// <summary>How many roads droves have taken — for the test that no road is re-found per tick. Neither saved nor hashed.</summary>
    internal int DroveRoutesTaken { get; private set; }

    private int _drovesSawBuildings = -1;
    private int _drovesSawZones = -1;

    /// <summary>The head walking to a barn or pen — its room is spoken for (§5.8).</summary>
    internal int WalkingTo(DroveGoal goal, int id)
    {
        int head = 0;
        for (int i = 0; i < Droves.Count; i++)
        {
            if (Droves[i].Goal == goal && Droves[i].GoalId == id)
            {
                head += Droves[i].Head;
            }
        }

        return head;
    }

    /// <summary>Where beasts walk to at a barn: its pasture's gate, else its door, else its tile.</summary>
    private GridPos GateOf(Workplace barn) => barn.FenceGate ?? DoorOf(barn)?.Doorstep ?? barn.Tile;

    /// <summary>The edge tile the one field reaches most cheaply from <paramref name="from"/>, any side — or null if none can be.</summary>
    private GridPos? NearestEdgeFrom(GridPos from)
    {
        GridPos? best = null;
        int cheapest = TravelCostField.Unreachable;
        for (int side = 0; side < 4; side++)
        {
            if (CheapestEdgeOn(side, from) is GridPos edge)
            {
                int cost = TravelCost.Cost(edge, from);
                if (cost < cheapest)
                {
                    cheapest = cost;
                    best = edge;
                }
            }
        }

        return best;
    }

    /// <summary>A drove sets out — its road taken once, now.</summary>
    private void SetADroveOff(int kind, int head, GridPos from, string fromWords, DroveGoal goal, int goalId, GridPos to)
    {
        var drove = new Drove { Id = NextDroveId++, Animal = kind, Head = head, From = fromWords, Goal = goal, GoalId = goalId };
        RouteTheDrove(drove, from, to);
        Droves.Add(drove);
    }

    /// <summary>Beasts that nothing takes walk off the valley by its nearest edge (W4) — or, with no edge to be reached, are gone here.</summary>
    private bool WalkThemOff(int kind, int head, GridPos from, string fromWords)
    {
        if (head <= 0 || NearestEdgeFrom(from) is not GridPos edge)
        {
            return false;
        }

        SetADroveOff(kind, head, from, fromWords, DroveGoal.Edge, 0, edge);
        return true;
    }

    /// <summary>The carter's road (<see cref="SetTheCarterOnHisRoad"/>) for a drove — the one field's route, its ticks kept beside it.</summary>
    private void RouteTheDrove(Drove drove, GridPos from, GridPos to)
    {
        DroveRoutesTaken++;
        var route = new List<GridPos> { from };
        if (from != to)
        {
            route.AddRange(TravelCost.RouteFrom(from, to));
        }

        var reached = new List<ulong>(route.Count);
        int cost = 0;
        for (int i = 0; i < route.Count; i++)
        {
            if (i > 0)
            {
                cost += TravelCost.CostToEnter(route[i]);
            }

            reached.Add(Tick + (ulong)((cost + TravelCostField.BaseTileCost - 1) / TravelCostField.BaseTileCost));
        }

        drove.Route = route;
        drove.ReachedAt = reached;
        drove.Reached = 0;
    }

    /// <summary>Each tick, from the herd's system: goals judged again if anything moved, the cursors walk on, arrivals land.</summary>
    internal void DriveTheDroves()
    {
        if (Droves.Count == 0)
        {
            return;
        }

        if (BuildingGeneration != _drovesSawBuildings || Zones.Edits != _drovesSawZones)
        {
            _drovesSawBuildings = BuildingGeneration;
            _drovesSawZones = Zones.Edits;
            JudgeTheDrovesGoals(edgesToo: false);
        }

        for (int i = 0; i < Droves.Count;)
        {
            Drove drove = Droves[i];
            while (drove.Reached < drove.Route.Count && drove.ReachedAt[drove.Reached] <= Tick)
            {
                drove.Reached++;
            }

            if (!drove.There)
            {
                i++;
                continue;
            }

            Droves.RemoveAt(i);
            Arrive(drove);
        }
    }

    /// <summary>
    /// W3, W4: a drove whose goal has gone — pulled down, fallen in, no longer keeping the kind, cut off — turns from the tile it has reached
    /// to the next place with room; and, asked daily, one walking off the valley turns back when room has appeared.
    /// </summary>
    private void JudgeTheDrovesGoals(bool edgesToo)
    {
        for (int i = 0; i < Droves.Count;)
        {
            Drove drove = Droves[i];
            bool good = drove.Goal switch
            {
                DroveGoal.Barn => FindWorkplace(drove.GoalId) is { Kind: JobKind.Herdsman, IsSite: false, Closed: false } barn
                    && (barn.HerdKind ?? 0) == drove.Animal,
                DroveGoal.Pen => FindPen(drove.GoalId) is Pen pen && !pen.Closed && PenIsReachable(pen),
                _ => !edgesToo || RoomElsewhere(drove.Animal, null, null) == 0,
            };
            if (good)
            {
                i++;
                continue;
            }

            Droves.RemoveAt(i);
            bool turnedBack = drove.Goal == DroveGoal.Edge;
            var went = new List<(string Name, int Head)>();
            int left = HouseTheBeasts(drove.Animal, drove.Head, drove.Standing, drove.From, went);
            string plural = PluralOf(drove.Animal);
            string why = turnedBack ? "turned back from the valley's edge" : "lost the place they were walking to";
            string where = went.Count == 0 ? string.Empty : $" and set off for {WentTo(went)}";
            string rest = left == 0 ? string.Empty
                : went.Count == 0 ? (turnedBack ? string.Empty : ", and are walking off the valley — there is no room anywhere")
                : $"; {left} are walking off the valley";
            if (turnedBack && went.Count == 0)
            {
                continue; // no room after all: the drove was set off again for the edge, and nothing is said twice
            }

            Narrate($"The {drove.Head} {plural} from {drove.From} {why}{where}{rest}. {Clock.SeasonAndYear()}.",
                left > 0 ? LogCategory.Warning : LogCategory.Life);
        }
    }

    /// <summary>A drove at its goal: as many as there is room for land; the rest walk on to the next place with room.</summary>
    private void Arrive(Drove drove)
    {
        string plural = PluralOf(drove.Animal);
        if (drove.Goal == DroveGoal.Edge)
        {
            Narrate($"The {drove.Head} {plural} from {drove.From} walked off the valley — there was no room for them anywhere. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Warning);
            return;
        }

        int landed = 0;
        string place = string.Empty;
        string note = ".";
        if (drove.Goal == DroveGoal.Barn && FindWorkplace(drove.GoalId) is Workplace barn)
        {
            landed = Math.Min(drove.Head, BarnRoomFor(barn, drove.Animal));
            if (landed > 0)
            {
                if (barn.HerdKind is null && barn.HerdHead == 0)
                {
                    barn.HerdKind = drove.Animal == 0 ? null : drove.Animal;
                }

                barn.HerdHead += landed;
                place = $"{barn.Name}'s pasture";

                // ⭐ And a barn nobody keeps says so the day they land (D1223): no herder, no hay, and the first snow kills them.
                if (barn.WorkerIds.Count == 0)
                {
                    note = " — nobody is seated at the barn yet: put a herder there to cut their hay before winter.";
                }
            }
        }
        else if (drove.Goal == DroveGoal.Pen && FindPen(drove.GoalId) is Pen pen)
        {
            landed = Math.Min(drove.Head, RoomIn(pen));
            if (landed > 0)
            {
                pen.AddHead(drove.Animal, landed);
                place = pen.Name;
            }
        }

        if (landed > 0)
        {
            Narrate($"The {landed} {plural} from {drove.From} reached {place}{note} {Clock.SeasonAndYear()}.", LogCategory.Life);
        }

        int rest = drove.Head - landed;
        if (rest > 0)
        {
            var went = new List<(string Name, int Head)>();
            int left = HouseTheBeasts(drove.Animal, rest, drove.Standing, drove.From, went);
            string where = went.Count == 0 ? "are walking off the valley — there is no room anywhere" : $"set off for {WentTo(went)}";
            Narrate($"{rest} of the {plural} from {drove.From} found no room when they got there and {where}"
                + (left > 0 && went.Count > 0 ? $"; {left} are walking off the valley" : string.Empty) + $". {Clock.SeasonAndYear()}.",
                left > 0 ? LogCategory.Warning : LogCategory.Life);
        }
    }
}
