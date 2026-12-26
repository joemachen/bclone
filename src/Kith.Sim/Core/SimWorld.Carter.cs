using System.Text;
using System.Text.Json.Nodes;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The wandering carter (W11, `specs/caravan.md`, D1104–D1106; Joe: <i>"he comes once in a blue moon or when certain
/// conditions are met. and he brings something that only he can bring … it should feel like a bit of an event"</i>).
/// </summary>
/// <remarks>
/// <para>
/// One ageless man, <c>carter_name</c> in every seed (D1105). He comes 15–25 years after the founding or his last visit, or when
/// word of what the village did reaches the road — a tavern stands, wheat alone for 6 summers with barley unknown, a technique
/// lost — each heard once, never twice in 8 years, never onto the map while a boat or the minstrel is on it, spring to summer. He drives in by a
/// side unlike last time's along the one cost field's route, kept as state; each tile he reaches is trodden to the wear ceiling
/// and marked as made by wheels, and a tree or sapling on it is cut. He stands at the post (else the hall's doorstep, else the
/// camp) until greeted, however long; greeted, three wares are laid out and the village may take one, paid from the stores; 5
/// days on he drives out by any side.
/// </para>
/// <para>
/// ⭐ <b>He is the village's historian</b> (D1105): each visit's record (<see cref="CarterMemory"/>) is taken at his stand, and the
/// next visit recalls what in it is true now. ⛔ <b>Nothing here draws on <c>Rng</c></b>: every choice is a hash of the seed and
/// his visits, so a village he never visits hashes as before — and with <c>carter_comes</c> off nothing here runs at all.
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>The carter on the map, or null. Saved and hashed while there is one.</summary>
    public CarterVisit? Carter { get; set; }

    /// <summary>⭐ His notebook (D1105) — a record a visit, oldest first; its count is the visits he has made. Saved and hashed.</summary>
    public List<CarterMemory> CarterRecord { get; } = new();

    /// <summary>The calls heard and not yet answered, a bit a <see cref="CarterCall"/>. Saved and hashed.</summary>
    public int CarterCallsHeard { get; internal set; }

    /// <summary>The calls answered — each brings him once in a run. Saved and hashed.</summary>
    public int CarterCallsSpent { get; internal set; }

    /// <summary>The technique whose loss called him, or −1. Saved and hashed.</summary>
    public int CarterLostTechnique { get; internal set; } = -1;

    /// <summary>Summers counted of wheat alone with barley unknown (§5.2). Saved and hashed.</summary>
    public int CarterOneCropSummers { get; internal set; }

    /// <summary>
    /// The year his blue moon counts from when one came with nothing he could offer (the clock rolls on, §5.2); 0 while it counts
    /// from the founding or his last visit. Saved and hashed.
    /// </summary>
    public int CarterClockFrom { get; internal set; }

    /// <summary>Who he taught which technique (§5.5) — they know it as a master would until they die. Saved and hashed.</summary>
    public List<(int Technique, int Villager)> CarterTaught { get; } = new();

    /// <summary>Whether he taught the village to keep beasts — the barn before the town hall (§5.5). Saved and hashed.</summary>
    public bool CarterTaughtTheBarn { get; internal set; }

    /// <summary>Head bought of him that no barn has had room for yet, by animal. Saved and hashed.</summary>
    private int[]? _carterOwed;

    /// <summary>Which of his sides — 0 north, 1 south, 2 west, 3 east — in the village's words.</summary>
    private static readonly string[] SideNames = { "north", "south", "west", "east" };

    /// <summary>Head of <paramref name="kind"/> bought of the carter and waiting for a barn with room.</summary>
    public int CarterOwes(int kind) => _carterOwed is int[] owed && kind >= 0 && kind < owed.Length ? owed[kind] : 0;

    /// <summary>
    /// ⭐ The beasts bought of him that no barn has room for yet, in words — or null when there are none (D1223, Joe's walk:
    /// <i>"i cant recall whether i have sheep or cattle available - where in the UI should I see that?"</i>). They were held
    /// nowhere the player could see: the purchase said only the price. Said when they are bought without a barn to take
    /// them, on the barn's build card and on an empty barn's card. Of <paramref name="kind"/> only when one is named.
    /// </summary>
    public string? BeastsWaitingForABarn(int? kind = null)
    {
        var waiting = new List<string>();
        for (int k = 0; k < Config.Animals.Count; k++)
        {
            int head = CarterOwes(k);
            if (head > 0 && (kind is null || kind == k))
            {
                waiting.Add($"{head} {(head == 1 ? Config.Animals[k].Name : Config.Animals[k].Plural).ToLowerInvariant()}");
            }
        }

        return waiting.Count == 0
            ? null
            : $"{string.Join(" and ", waiting)} bought of {CarterCalled(capital: false)} wait for room — "
              + "they come to the first barn that keeps them, or a holding pen with room, the day there is one."; // `holding-pen.md` call 9
    }

    /// <summary>What the village calls him — <i>a stranger with a cart</i> the first time, <i>old Tobin</i> after.</summary>
    public string CarterCalled(bool capital) =>
        CarterRecord.Count == 0 ? (capital ? "A stranger with a cart" : "a stranger with a cart") : (capital ? "Old " : "old ") + Config.CarterName;

    /// <summary>Whether he stands at his stand waiting, not yet greeted — what the view draws and the chip offers.</summary>
    public bool CarterWaiting => Carter is { Arrived: true, Greeted: false, Leaving: false };

    /// <summary>Whether the boat is on the map — sailing in, tied up, or sailing out.</summary>
    private bool BoatOnTheMap => Boat is TradeBoat boat && Tick >= boat.AppearsAtTick && Tick < boat.LeavesAtTick + BoatSailTicks;

    /// <summary>The year he last came, or 0.</summary>
    private int CarterLastYear => CarterRecord.Count == 0 ? 0 : CarterRecord[^1].Year;

    /// <summary>
    /// The blue moon's year (§5.2): 15 + 0..10 years by the seed, from his last visit or a visit that was not — and the first, from the
    /// founding, no sooner than <see cref="Kith.Sim.Config.SimConfig.CarterFirstYear"/> (24 + 0..10: Joe's Larkspur, *"tobin should not arrive before year
    /// 25"*, D1353). The seed's spread is the same roll; only the first floor moved.
    /// </summary>
    public int CarterBlueMoonYear()
    {
        int from = Math.Max(Math.Max(1, CarterLastYear), CarterClockFrom);
        int spread = (int)(NameHash.Mix(Seed, CarterRecord.Count, NameHash.CarterSalt, from) % (ulong)(Config.CarterBlueMoonSpread + 1));
        bool first = CarterRecord.Count == 0 && CarterClockFrom == 0;
        int floor = first ? Math.Max(Config.CarterBlueMoonFloor, Config.CarterFirstYear - from) : Config.CarterBlueMoonFloor;
        return from + floor + spread;
    }

    /// <summary>
    /// The first year he may come: the blue moon's, or with a call heard, as soon as 8 years since his last visit allow — and never
    /// before <see cref="Kith.Sim.Config.SimConfig.CarterFirstYear"/>, whatever calls him (D1353): a tavern raised in Year 10 is heard, and waits.
    /// </summary>
    public int CarterDueYear()
    {
        int allowed = CarterLastYear == 0 ? Math.Max(1, Config.CarterFirstYear) : CarterLastYear + Config.CarterYearsBetween;
        return CarterCallsHeard != 0 ? allowed : Math.Max(allowed, CarterBlueMoonYear());
    }

    /// <summary>
    /// ⭐ Word reaches the road (§5.2): a call is heard once in a run — kept until he can come, then spent when he does. Called where
    /// the thing happens (a technique lost, in <c>KnowledgeSystem</c>), or at a season's turn.
    /// </summary>
    internal void HearTheCarterCall(CarterCall call, int technique = -1)
    {
        int bit = 1 << (int)call;
        if (!Config.CarterComes || call == CarterCall.BlueMoon || ((CarterCallsHeard | CarterCallsSpent) & bit) != 0)
        {
            return;
        }

        CarterCallsHeard |= bit;
        if (call == CarterCall.KnowledgeLost)
        {
            CarterLostTechnique = technique;
        }

        if (Logs(LogLevel.Info))
        {
            Log(LogLevel.Info, "carter", $"Word reaches the road: {call}{(technique >= 0 ? $" ({TechniquesCatalog[technique]?.Name})" : string.Empty)}.");
        }
    }

    /// <summary>
    /// Every tick, from <c>RegionSystem</c>: the carter on the map drives, stands or leaves; off it, the calls are listened for at
    /// a season's turn and he comes on a day turn of spring or summer when he is due. Returns at once with the switch off.
    /// </summary>
    internal void TendTheCarter()
    {
        if (!Config.CarterComes)
        {
            return;
        }

        if (Carter is CarterVisit visit)
        {
            DriveTheCarter(visit);
            return;
        }

        if (Tick == 0UL || Tick % (ulong)Config.TicksPerDay != 0UL)
        {
            return;
        }

        if (Tick % (ulong)Config.TicksPerSeason == 0UL)
        {
            ListenAtTheSeasonsTurn();
        }

        if (Population == 0 || Clock.Season is not (Season.Spring or Season.Summer) || Clock.Year < CarterDueYear() || BoatOnTheMap || Minstrel?.Visit is not null)
        {
            return;
        }

        // The day of spring he means to come, by the seed and the year; a boat in the way, or a call heard later, and he comes the
        // next day that is free — never after summer.
        int day = (int)(NameHash.Mix(Seed, CarterRecord.Count, NameHash.CarterSalt, 1000 + Clock.Year) % (ulong)Config.DaysPerSeason);
        if (Clock.Season == Season.Spring && Clock.DayOfSeason - 1 < day)
        {
            return;
        }

        Come();
    }

    /// <summary>At a season's turn: the tavern standing, the barns owed their beasts, and at summer's turn the one-crop count.</summary>
    private void ListenAtTheSeasonsTurn()
    {
        bool tavern = false, farm = false;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { IsSite: false } standing)
            {
                tavern |= standing.Kind == JobKind.TavernKeeper;
                farm |= standing.Kind == JobKind.Farmer && !IsOrchard(standing);
            }
        }

        if (tavern)
        {
            HearTheCarterCall(CarterCall.Tavern);
        }

        // ⭐ Word on the roads (W12, `specs/gifts.md §5.2`): the season a monument stands, he hears of it.
        if (AMonumentStands)
        {
            HearTheCarterCall(CarterCall.ShiningRock);
        }

        if (Clock.Season == Season.Summer && farm && !BarleyLearned && (CarterCallsSpent & (1 << (int)CarterCall.OneCrop)) == 0)
        {
            CarterOneCropSummers++;
            if (CarterOneCropSummers >= Config.CarterOneCropSummers)
            {
                HearTheCarterCall(CarterCall.OneCrop);
            }
        }

        LandWhatTheCarterOwes();
    }

    /// <summary>He comes onto the map: the call he answers, his wares, his stand, his side and his road — and the game stops.</summary>
    private void Come()
    {
        CarterCall call = CarterCall.BlueMoon;
        for (int c = 1; c <= (int)CarterCall.ShiningRock; c++)
        {
            if ((CarterCallsHeard & (1 << c)) != 0)
            {
                call = (CarterCall)c;
                break;
            }
        }

        int calledFor = call == CarterCall.KnowledgeLost ? CarterLostTechnique : -1;
        List<CarterWare> wares = CarterWaresFor(call, calledFor);
        if (call != CarterCall.BlueMoon)
        {
            CarterCallsHeard &= ~(1 << (int)call);
            CarterCallsSpent |= 1 << (int)call;
        }

        // ⭐ Nothing on offer, nothing to come for (§5.2): the call is spent, or the blue moon's clock rolls on.
        if (wares.Count == 0)
        {
            if (call == CarterCall.BlueMoon)
            {
                CarterClockFrom = Clock.Year;
            }

            Log(LogLevel.Info, "carter", $"The carter had nothing to bring for {call}; he does not come.");
            return;
        }

        GridPos stand = CarterStand(out string where);
        int lastIn = CarterRecord.Count == 0 ? -1 : CarterRecord[^1].InSide;
        int first = (int)(NameHash.Mix(Seed, CarterRecord.Count, NameHash.CarterSalt, 2000) % 4UL);
        int side = -1;
        GridPos edge = stand;
        for (int k = 0; k < 4 && side < 0; k++)
        {
            int s = (first + k) % 4;
            if (s != lastIn && CheapestEdgeOn(s, stand) is GridPos found)
            {
                side = s;
                edge = found;
            }
        }

        // An island, or every other side cut off: the side he came in by last time, else he is simply there.
        if (side < 0 && lastIn >= 0 && CheapestEdgeOn(lastIn, stand) is GridPos again)
        {
            side = lastIn;
            edge = again;
        }

        var visit = new CarterVisit { Call = call, CalledFor = calledFor, InSide = Math.Max(0, side), Stand = stand, OnAt = Tick };
        visit.Wares.AddRange(wares);
        SetTheCarterOnHisRoad(visit, edge, stand);
        Carter = visit;

        string title = (CarterRecord.Count == 0 ? "A stranger's cart" : $"Old {Config.CarterName}'s cart") + $" is on the {SideNames[visit.InSide]} road";
        var body = new StringBuilder();
        body.Append(WhyHeComes(call, calledFor)).Append(' ');
        body.Append($"He will draw up {where} and wait to be greeted. {Clock.SeasonAndYear()}.");
        if (CarterRecord.Count > 0)
        {
            CarterMemory last = CarterRecord[^1];
            int years = Clock.Year - last.Year;
            body.Append(Moment.ParagraphBreak).Append($"The first time he has come since Year {last.Year}, {years} years ago.");
            if (WhatHeRecalls(last) is { Length: > 0 } recalled)
            {
                body.Append(' ').Append($"“{recalled}”");
            }
        }

        RaiseMoment(title, body.ToString(), stops: true, LogCategory.Discovery, new[] { MomentMark.Carter });
    }

    /// <summary>Why he is on the road, in the moment's first sentence.</summary>
    private string WhyHeComes(CarterCall call, int technique) => call switch
    {
        CarterCall.Tavern => $"Word of the tavern at {Name} has reached the roads: a bed and a beer for a carter.",
        CarterCall.OneCrop => $"Word has reached the roads of a village that sows nothing but wheat, and he carries barley seed.",
        CarterCall.KnowledgeLost =>
            $"Word has reached the roads that {Name} has lost {TechniquesCatalog[technique]?.Name.ToLowerInvariant() ?? "something it knew"}, "
            + "and he remembers how it was done.",
        CarterCall.ShiningRock => ShiningRockRow() is BuildingRow rock
            ? $"Word of the {rock.Name} at {Name} has reached the roads, and he has come to see it for himself."
            : "Word of a stone that shines has reached the roads, and he has come to see it for himself.",
        _ => "Nobody sent for him; he is passing through, as he does once in a blue moon.",
    };

    /// <summary>
    /// Where he stands (§5.3): the open post's doorstep, else the town hall's, else beside the founders' cart where bands camp, else the
    /// founding site.
    /// </summary>
    private GridPos CarterStand(out string where)
    {
        if (TheOpenPost() is StoreBuilding post)
        {
            where = "at the trading post";
            return DoorOf(post)?.Doorstep ?? post.Tile;
        }

        if (TownHall is TownHall hall)
        {
            where = "at the town hall";
            return DoorOf(hall)?.Doorstep ?? hall.Tile;
        }

        where = WhereTheBandCamps;
        return TheCart is StoreBuilding cart ? BesideTheCart(cart.Tile) : BandCamp.ToTile();
    }

    /// <summary>
    /// ⭐ The nearest free ground beside the founders' cart (Joe's Larkspur, 2026-12-21: <i>"his cart stopped on top of the existing cart -
    /// revise"</i>): walkable, nothing standing or growing there, nobody's yard, doorstep or fenced pasture, no bridge's way on — nearest
    /// first, then the row's order, so it is the same tile every run. Until then he stood on the cart's own tile and his wagon was drawn
    /// over it. The cart's tile itself only when nothing within three tiles is free.
    /// </summary>
    private GridPos BesideTheCart(GridPos cart)
    {
        GridPos? best = null;
        int nearest = int.MaxValue;
        for (int dy = -3; dy <= 3; dy++)
        {
            for (int dx = -3; dx <= 3; dx++)
            {
                int far = (dx * dx) + (dy * dy);
                var tile = new GridPos(cart.X + dx, cart.Y + dy);
                if (far == 0 || far >= nearest || !Map.Contains(tile) || !TerrainRules.IsPassable(Map.TerrainAt(tile)) || SomethingStandsAt(tile)
                    || Zones.PlotOwner(tile) != 0 || Zones.IsLane(tile) || WhoseDoorstep(tile) is not null || FencedPastureAt(tile) is not null
                    || OnABridgesApproach(tile))
                {
                    continue;
                }

                nearest = far;
                best = tile;
            }
        }

        return best ?? cart;
    }

    /// <summary>The tile on one side of the valley the one field reaches <paramref name="goal"/> from most cheaply, or null.</summary>
    private GridPos? CheapestEdgeOn(int side, GridPos goal)
    {
        int maxX = Map.MinX + Map.Width - 1;
        int maxY = Map.MinY + Map.Height - 1;
        int count = side < 2 ? Map.Width : Map.Height;
        GridPos? best = null;
        int cheapest = TravelCostField.Unreachable;
        for (int i = 0; i < count; i++)
        {
            GridPos edge = side switch
            {
                0 => new GridPos(Map.MinX + i, Map.MinY),
                1 => new GridPos(Map.MinX + i, maxY),
                2 => new GridPos(Map.MinX, Map.MinY + i),
                _ => new GridPos(maxX, Map.MinY + i),
            };
            if (!TerrainRules.IsPassable(Map.TerrainAt(edge)))
            {
                continue;
            }

            int cost = TravelCost.Cost(edge, goal);
            if (cost != TravelCostField.Unreachable && cost < cheapest)
            {
                cheapest = cost;
                best = edge;
            }
        }

        return best;
    }

    /// <summary>
    /// ⭐ His road, taken the tick he sets off along it and kept (§5.4): the one field's route, each tile's tick at a tile of plain
    /// ground a tick (D1101's pace). The tile he starts on is reached at once.
    /// </summary>
    private void SetTheCarterOnHisRoad(CarterVisit visit, GridPos from, GridPos to)
    {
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

        visit.Route = route;
        visit.ReachedAt = reached;
        visit.Reached = 0;
        visit.Felled = 0;
    }

    /// <summary>Each tick he is on the map: the tiles reached, then standing, waiting, staying, leaving, gone.</summary>
    private void DriveTheCarter(CarterVisit visit)
    {
        while (visit.Reached < visit.Route.Count && visit.ReachedAt[visit.Reached] <= Tick)
        {
            MarkTheCartersTrack(visit, visit.Route[visit.Reached]);
            visit.Reached++;
        }

        if (visit.Reached < visit.Route.Count)
        {
            return;
        }

        if (!visit.Leaving && !visit.Arrived)
        {
            visit.Arrived = true;
            CarterRecord.Add(TakeTheRecord(visit));
            string felled = visit.Felled > 0
                ? $" His carters cut {visit.Felled} {(visit.Felled == 1 ? "tree" : "trees")} to make his way through the wood."
                : string.Empty;
            Narrate($"{CarterCalled(capital: true)} has drawn up {WhereHeStands(visit)} and stands waiting to be greeted.{felled}", LogCategory.Life);
            return;
        }

        if (!visit.Leaving)
        {
            if (visit.Greeted && Tick >= visit.GreetedAt + (ulong)(Config.CarterStaysDays * Config.TicksPerDay))
            {
                SetOffOut(visit);
            }

            return;
        }

        Carter = null;
        CarterMemory record = CarterRecord[^1];
        string sold = record.Sold is CarterWare ware
            ? $" He sold {record.SoldTo} {WareName(ware)}."
            : " The village took nothing from him.";
        string cut = visit.Felled > 0 ? $" He cut {visit.Felled} {(visit.Felled == 1 ? "tree" : "trees")} on his way out." : string.Empty;
        Narrate($"Old {Config.CarterName} left by the {SideNames[visit.OutSide]} road.{sold}{cut} {Clock.SeasonAndYear()}.", LogCategory.Life);
    }

    /// <summary>Where the carter stands, in words — empty while he is off the map.</summary>
    public string WhereTheCarterStands => Carter is CarterVisit visit ? WhereHeStands(visit) : string.Empty;

    /// <summary>Where he stands, in words, read off the stand he chose.</summary>
    private string WhereHeStands(CarterVisit visit) =>
        TheOpenPost() is StoreBuilding post && (DoorOf(post)?.Doorstep ?? post.Tile) == visit.Stand ? "at the trading post"
        : TownHall is TownHall hall && (DoorOf(hall)?.Doorstep ?? hall.Tile) == visit.Stand ? "at the town hall"
        : NearTheBandsCamp(visit.Stand) ? WhereTheBandCamps
        : "by the roadside"; // the post or the hall he drew up at has moved, or come down (D1388)

    /// <summary>Whether a stand is the one beside the cart, or on the founding site (<see cref="BesideTheCart"/>: within three tiles).</summary>
    private bool NearTheBandsCamp(GridPos stand)
    {
        GridPos camp = BandCamp.ToTile();
        return Math.Abs(stand.X - camp.X) <= 3 && Math.Abs(stand.Y - camp.Y) <= 3;
    }

    /// <summary>He sets off out by any side, by the seed — the same as he came in by, or another.</summary>
    private void SetOffOut(CarterVisit visit)
    {
        int first = (int)(NameHash.Mix(Seed, CarterRecord.Count, NameHash.CarterSalt, 3000) % 4UL);
        GridPos edge = visit.Stand;
        int side = visit.InSide;
        for (int k = 0; k < 4; k++)
        {
            int s = (first + k) % 4;
            if (CheapestEdgeOn(s, visit.Stand) is GridPos found)
            {
                side = s;
                edge = found;
                break;
            }
        }

        visit.OutSide = side;
        visit.Leaving = true;
        SetTheCarterOnHisRoad(visit, visit.Stand, edge);
        Narrate($"{CarterCalled(capital: true)} has hitched his oxen and set off by the {SideNames[side]} road.", LogCategory.Life);
    }

    /// <summary>
    /// ⭐ A tile his cart reaches (§5.4): trodden to the wear ceiling, marked as made by wheels — only his cart marks it — and a
    /// tree or a sapling on it cut. Never a building, a crop, a stone or a bridge.
    /// </summary>
    private void MarkTheCartersTrack(CarterVisit visit, GridPos tile)
    {
        Paths.Tread(tile, Config.PathWearCeiling);
        Paths.Wheel(tile);
        if (Map.TerrainAt(tile) is Terrain.Forest or Terrain.Sapling && !SomethingStandsAt(tile) && !IsFarmGround(tile))
        {
            SetTerrain(tile, Terrain.Grass);
            visit.Felled++;
        }
    }

    // ---------------------------------------------------------------
    //  The historian (D1105, `caravan.md §5.1a`)
    // ---------------------------------------------------------------

    /// <summary>The kinds he does not remember by number — a heap, a cabin, a fence, a road are not news on the road.</summary>
    private static bool Unremarkable(BuildingKind kind) =>
        kind is BuildingKind.Pile or BuildingKind.Home or BuildingKind.PastureFence or BuildingKind.GravelRoad or BuildingKind.CobbledRoad;

    /// <summary>What stands and what is going up, by kind — what he takes down at his stand.</summary>
    internal (int[] Standing, int[] GoingUp) CountTheBuildings()
    {
        int kinds = Enum.GetValues<BuildingKind>().Length;
        var standing = new int[kinds];
        var goingUp = new int[kinds];
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace w = Workplaces[i];
            if (w.Construction is ConstructionSite site)
            {
                if (!IsAPavingSite(w) && !StandsOnABuilding(w))
                {
                    goingUp[(int)site.Kind]++;
                }
            }
            else if (BuildingKindOf(w) is BuildingKind kind)
            {
                standing[(int)kind]++;
            }
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (BuildingKindOf(StoreBuildings[i]) is BuildingKind kind)
            {
                standing[(int)kind]++;
            }
        }

        for (int i = 0; i < Households.Count; i++)
        {
            if (HomeFootprintOf(Households[i]) is not null)
            {
                standing[(int)Households[i].HomeKind]++;
            }
        }

        standing[(int)BuildingKind.Library] += Libraries.Count;
        standing[(int)BuildingKind.TownHall] += TownHall is null ? 0 : 1;
        for (int i = 0; i < Wells.Count; i++)
        {
            standing[(int)Wells[i].Kind]++;
        }

        for (int i = 0; i < Monuments.Count; i++)
        {
            standing[(int)Monuments[i].Kind]++;
        }

        for (int i = 0; i < Pens.Count; i++)
        {
            standing[(int)Pens[i].Kind]++;
        }

        for (int i = 0; i < Bridges.Count; i++)
        {
            standing[(int)Bridges[i].Kind]++;
        }

        return (standing, goingUp);
    }

    /// <summary>The record of this visit, taken the tick he reaches his stand.</summary>
    private CarterMemory TakeTheRecord(CarterVisit visit)
    {
        Villager? elder = null;
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i].Alive && (elder is null || Villagers[i].AgeYears > elder.AgeYears))
            {
                elder = Villagers[i];
            }
        }

        (int[] standing, int[] goingUp) = CountTheBuildings();
        return new CarterMemory
        {
            Year = Clock.Year,
            Call = visit.Call,
            InSide = visit.InSide,
            Souls = Population,
            Elder = elder?.Name,
            Standing = standing,
            GoingUp = goingUp,
        };
    }

    /// <summary>
    /// ⭐ What he recalls of his last visit that is true now (§5.1a) — up to three lines, picked by the seed, in his voice. Empty
    /// when nothing he wrote down has changed.
    /// </summary>
    public string WhatHeRecalls(CarterMemory last)
    {
        ArgumentNullException.ThrowIfNull(last);
        var lines = new List<string>();
        int souls = Population;
        int near = Math.Max(5, (last.Souls + 2) / 5 * 5);
        if (souls > last.Souls && last.Souls > 0)
        {
            lines.Add($"Last time I came through, this place only had near {near} souls.");
        }
        else if (souls < last.Souls)
        {
            lines.Add($"There were near {near} souls here last time I came through. Fewer now.");
        }

        (int[] standing, _) = CountTheBuildings();
        var grown = new List<string>();
        var raised = new List<string>();
        for (int k = 0; k < standing.Length && k < last.Standing.Length; k++)
        {
            var kind = (BuildingKind)k;
            if (Unremarkable(kind) || BuildingsCatalog[kind] is null || standing[k] <= last.Standing[k])
            {
                continue;
            }

            string name = BuildingsCatalog.NameOf(kind).ToLowerInvariant();
            if (last.GoingUp[k] > 0)
            {
                raised.Add($"The {name} was still going up, last I came through.");
            }
            else
            {
                grown.Add(last.Standing[k] == 0
                    ? $"I was here before you had {WithArticle(name)} at all."
                    : $"I was here before your {Ordinal(last.Standing[k] + 1)} {name} went up.");
            }
        }

        if (raised.Count > 0)
        {
            lines.Add(raised[(int)(NameHash.Mix(Seed, CarterRecord.Count, NameHash.CarterSalt, 4000) % (ulong)raised.Count)]);
        }

        if (grown.Count > 0)
        {
            lines.Add(grown[(int)(NameHash.Mix(Seed, CarterRecord.Count, NameHash.CarterSalt, 4001) % (ulong)grown.Count)]);
        }

        if (last.Elder is string elder)
        {
            lines.Add($"{elder} was the village elder back then … Year {last.Year}, was it?");
        }

        if (last.Sold is CarterWare sold && last.SoldTo is string buyer)
        {
            lines.Add($"I sold {buyer} {WareName(sold)}, that time.");
        }

        // Three at most, by the seed, kept in the order above so the words run souls, buildings, the elder, the sale.
        while (lines.Count > 3)
        {
            lines.RemoveAt((int)(NameHash.Mix(Seed, CarterRecord.Count, NameHash.CarterSalt, 5000 + lines.Count) % (ulong)lines.Count));
        }

        return string.Join(" ", lines);
    }

    // ---------------------------------------------------------------
    //  His wares (§5.5)
    // ---------------------------------------------------------------

    /// <summary>
    /// The wares he lays out for a call (§5.5): what answers it first, the rest by the seed from what the village can use — three
    /// at most, fewer when fewer can be. Empty when he has nothing the village can use.
    /// </summary>
    private List<CarterWare> CarterWaresFor(CarterCall call, int calledFor)
    {
        var eligible = new List<CarterWare>();
        IReadOnlyList<CarterWareRow> rows = Config.CarterWares;
        int technique = -1;
        List<int> techniques = TechniquesHeCanTeach();
        if (techniques.Count > 0)
        {
            technique = techniques.Contains(calledFor)
                ? calledFor
                : techniques[(int)(NameHash.Mix(Seed, CarterRecord.Count, NameHash.CarterSalt, 6000) % (ulong)techniques.Count)];
        }

        for (int r = 0; r < rows.Count; r++)
        {
            CarterWareRow row = rows[r];
            bool can = row.Kind switch
            {
                // ⭐ W9 (`holding-pen.md`): only with room somewhere, barn or pen — once the village keeps beasts at all; before it, his
                // pair is how it learns the barn and the pen, and they wait for the first one built (call 9).
                CarterWareKind.Beasts => HeadKept(row.Animal) == 0 && CarterOwes(row.Animal) == 0
                    && (!IsUnlocked(BuildingKind.Barn) || RoomElsewhere(row.Animal, null, null) >= row.Head),
                CarterWareKind.Barley => !BarleyLearned,
                _ => technique >= 0,
            };
            if (can)
            {
                eligible.Add(new CarterWare(r, row.Kind == CarterWareKind.Technique ? technique : -1));
            }
        }

        var laid = new List<CarterWare>();
        CarterWareKind? answers = call switch
        {
            CarterCall.OneCrop => CarterWareKind.Barley,
            CarterCall.KnowledgeLost => CarterWareKind.Technique,
            _ => null,
        };
        for (int i = 0; i < eligible.Count; i++)
        {
            if (answers is CarterWareKind kind && rows[eligible[i].Row].Kind == kind)
            {
                laid.Add(eligible[i]);
                eligible.RemoveAt(i);
                break;
            }
        }

        int pick = 0;
        while (laid.Count < 3 && eligible.Count > 0)
        {
            int at = (int)(NameHash.Mix(Seed, CarterRecord.Count, NameHash.CarterSalt, 7000 + pick++) % (ulong)eligible.Count);
            laid.Add(eligible[at]);
            eligible.RemoveAt(at);
        }

        return laid;
    }

    /// <summary>The techniques the village does not know whose trade somebody living works (§5.5), by id.</summary>
    private List<int> TechniquesHeCanTeach()
    {
        var can = new List<int>();
        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            if (TechniquesCatalog[id] is TechniqueRow row && KnowledgeStates[id] == KnowledgeState.Unknown && MostSkilledIn(row.Skill) is not null)
            {
                can.Add(id);
            }
        }

        return can;
    }

    /// <summary>The living villager furthest along in a skill — the one he teaches — or null when nobody has worked it.</summary>
    public Villager? MostSkilledIn(int skillId)
    {
        Villager? best = null;
        int most = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i].Alive && Villagers[i].FindProgressIn(skillId) is { Ticks: > 0 } progress && progress.Ticks > most)
            {
                best = Villagers[i];
                most = progress.Ticks;
            }
        }

        return best;
    }

    /// <summary>A ware in words — <i>a pair of cattle</i>, <i>barley seed</i>, <i>the secret of good hay</i>.</summary>
    public string WareName(CarterWare ware)
    {
        CarterWareRow row = Config.CarterWares[ware.Row];
        return row.Kind switch
        {
            CarterWareKind.Beasts => $"a pair of {Config.Animals[row.Animal].Plural.ToLowerInvariant()}",
            CarterWareKind.Barley => "barley seed",
            _ => $"the secret of {TechniquesCatalog[ware.Technique]?.Name.ToLowerInvariant() ?? "a craft"}",
        };
    }

    /// <summary>What a ware does, said on it before it is taken (§5.5).</summary>
    public string WhatTheWareDoes(CarterWare ware)
    {
        CarterWareRow row = Config.CarterWares[ware.Row];
        switch (row.Kind)
        {
            case CarterWareKind.Beasts:
                string plural = Config.Animals[row.Animal].Plural.ToLowerInvariant();
                return TownHall is null && !CarterTaughtTheBarn
                    ? $"He will show the village how to keep {plural}: it can build a barn before its town hall, and the pair go to it."
                    : $"The pair go to the first barn with room for {plural}.";
            case CarterWareKind.Barley:
                return "The village can sow barley from next spring, and brew with it.";
            default:
                string who = TechniquesCatalog[ware.Technique] is TechniqueRow t && MostSkilledIn(t.Skill) is Villager v ? v.Name : "the best of its trade";
                return $"He will teach it to {who}, who will know it as a master does — until they die, if nobody else learns it.";
        }
    }

    /// <summary>
    /// ⭐ His price for a ware, from the stores, made goods first (§5.5): each good in <c>carter_takes</c> in turn, as much as it
    /// takes, the last unit rounding up. <c>Short</c> is what is left unpaid when the stores run out — 0 when they pay.
    /// </summary>
    public (List<(Goods Goods, int Units)> Paid, int Short) CarterPriceOf(CarterWare ware)
    {
        int owed = Config.CarterWares[ware.Row].Worth;
        var paid = new List<(Goods, int)>();
        for (int i = 0; i < Config.CarterTakes.Count && owed > 0; i++)
        {
            Goods goods = Config.CarterTakes[i];
            int worth = Math.Max(1, GoodsCatalog[goods]?.TradeWorth ?? 1);
            int units = Math.Min(InStores(goods), (owed + worth - 1) / worth);
            if (units > 0)
            {
                paid.Add((goods, units));
                owed -= units * worth;
            }
        }

        return (paid, Math.Max(0, owed));
    }

    /// <summary>A price in words — <i>40 ale, 60 bread and 20 iron tools</i>.</summary>
    public string PriceInWords(List<(Goods Goods, int Units)> paid)
    {
        ArgumentNullException.ThrowIfNull(paid);
        var parts = paid.Select(p => $"{p.Units} {GoodsCatalog.NameOf(p.Goods).ToLowerInvariant()}").ToList();
        return parts.Count switch
        {
            0 => "nothing",
            1 => parts[0],
            _ => string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[^1],
        };
    }

    /// <summary>
    /// The player greets him (a click on him or the chip, D1101's way): his wares are laid out. Returns whether he stood waiting.
    /// </summary>
    public bool GreetTheCarter()
    {
        ChangedOutsideTheTick();
        if (Carter is not CarterVisit visit || !visit.Arrived || visit.Greeted || visit.Leaving)
        {
            return false;
        }

        visit.Greeted = true;
        visit.GreetedAt = Tick;
        string wares = string.Join("; ", visit.Wares.Select(WareName));
        Narrate($"The village greeted {CarterCalled(capital: false)}. He has laid out {wares}.", LogCategory.Life);
        return true;
    }

    /// <summary>
    /// ⭐ The village takes one of his wares (§5.5): the price taken from the stores, every unit, and the ware's effect. Returns null
    /// when it is done, else why not — not greeted, gone, already taken, or the stores short.
    /// </summary>
    public string? TakeFromTheCarter(int index)
    {
        ChangedOutsideTheTick();
        if (Carter is not CarterVisit visit || !visit.Arrived || !visit.Greeted || visit.Leaving)
        {
            return "He is not laying out his wares.";
        }

        if (visit.Taken >= 0)
        {
            return "The village has taken its one ware this visit.";
        }

        if (index < 0 || index >= visit.Wares.Count)
        {
            return "He has no such ware.";
        }

        CarterWare ware = visit.Wares[index];
        (List<(Goods Goods, int Units)> paid, int shortBy) = CarterPriceOf(ware);
        if (shortBy > 0)
        {
            return $"The stores are short of his price by {shortBy} in trade.";
        }

        for (int i = 0; i < paid.Count; i++)
        {
            int left = paid[i].Units;
            for (int s = 0; s < StoreBuildings.Count && left > 0; s++)
            {
                if (StoreBuildings[s].Gives(paid[i].Goods))
                {
                    int take = Math.Min(left, StoreBuildings[s].Store[paid[i].Goods]);
                    if (take > 0 && StoreBuildings[s].Store.TryTake(paid[i].Goods, take))
                    {
                        left -= take;
                    }
                }
            }

            if (left != 0)
            {
                throw new InvalidOperationException($"The carter's price of {paid[i].Units} {paid[i].Goods} could not be taken ({left} left).");
            }
        }

        visit.Taken = index;
        string soldTo = HandOverTheWare(ware);
        CarterMemory record = CarterRecord[^1];
        record.Sold = ware;
        record.SoldTo = soldTo;
        Narrate($"The village took {WareName(ware)} from {CarterCalled(capital: false)}, for {PriceInWords(paid)}. {Clock.SeasonAndYear()}.",
            LogCategory.Discovery);

        // ⭐ And beasts with no barn to go to say where they are (D1223).
        if (Config.CarterWares[ware.Row].Kind == CarterWareKind.Beasts
            && BeastsWaitingForABarn(Config.CarterWares[ware.Row].Animal) is string waiting)
        {
            Narrate($"{waiting[..1].ToUpperInvariant()}{waiting[1..]} {Clock.SeasonAndYear()}.", LogCategory.Warning);
        }

        return null;
    }

    /// <summary>The ware's effect (§5.5). Returns who it went to, by name, for his record.</summary>
    private string HandOverTheWare(CarterWare ware)
    {
        CarterWareRow row = Config.CarterWares[ware.Row];
        switch (row.Kind)
        {
            case CarterWareKind.Beasts:
                CarterTaughtTheBarn = true;
                _carterOwed ??= new int[Config.Animals.Count];
                _carterOwed[row.Animal] += row.Head;
                LandWhatTheCarterOwes();
                return Name;
            case CarterWareKind.Barley:
                BarleyLearned = true;
                Narrate($"{CarterCalled(capital: true)}'s barley seed is in the stores. {WhatTheFindMeansHere("barley")}", LogCategory.Discovery);
                return Name;
            default:
                TechniqueRow technique = TechniquesCatalog[ware.Technique]!;
                Villager taught = MostSkilledIn(technique.Skill)!;
                CarterTaught.Add((ware.Technique, taught.Id));
                KnowledgeStates[ware.Technique] = KnowledgeState.Known;
                RememberKnowerOf(ware.Technique, taught);
                Narrate($"{CarterCalled(capital: true)} has taught {taught.Name} {technique.Name.ToLowerInvariant()}. "
                    + $"{Said(technique.DiscoveryLine, taught.Name)}", LogCategory.Discovery);
                return taught.Name;
        }
    }

    private static string Said(string line, string who) => line.Length == 0 ? string.Empty : string.Format(System.Globalization.CultureInfo.InvariantCulture, line, who);

    /// <summary>Whether he taught <paramref name="villager"/> this technique — they carry it as a master would while they live.</summary>
    public bool CarterTaughtThem(int technique, int villager)
    {
        for (int i = 0; i < CarterTaught.Count; i++)
        {
            if (CarterTaught[i].Technique == technique && CarterTaught[i].Villager == villager)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The first living villager he taught this technique, or null — a knower to <c>KnowledgeSystem</c>.</summary>
    internal Villager? LivingTaughtKnowerOf(int technique)
    {
        for (int i = 0; i < CarterTaught.Count; i++)
        {
            if (CarterTaught[i].Technique == technique && FindVillager(CarterTaught[i].Villager) is { Alive: true } v)
            {
                return v;
            }
        }

        return null;
    }

    /// <summary>
    /// The beasts bought of him to wherever has room (§5.5; `holding-pen.md` W2, call 9): barns of their kind in id order — an empty barn
    /// never picked takes the pair's kind — then the nearest holding pen. The moment they are bought, and every day after on the herd's beat,
    /// so the first barn or pen with room takes them the day it has it (until the pen, only at a season's turn).
    /// </summary>
    private void LandWhatTheCarterOwes()
    {
        if (_carterOwed is not int[] owed)
        {
            return;
        }

        GridPos from = Carter is CarterVisit visit ? visit.Stand : FirstHomeOrFoundingSite();
        for (int kind = 0; kind < owed.Length && kind < Config.Animals.Count; kind++)
        {
            if (owed[kind] <= 0)
            {
                continue;
            }

            // ⭐ They walk there (`holding-pen.md §5.8`); the barn nobody keeps says so the day they land (D1223), at the drove's arrival.
            int housed = RoomElsewhere(kind, null, null);
            if (housed <= 0)
            {
                continue; // they wait, owed, for the first barn or pen with room — never walked off the valley
            }

            int sent = Math.Min(owed[kind], housed);
            var went = new List<(string Name, int Head)>();
            _ = HouseTheBeasts(kind, sent, from, $"{Config.CarterName}'s cart", went);
            owed[kind] -= sent;
            Narrate($"The {PluralOf(kind)} bought of {Config.CarterName} set off for {WentTo(went)}. {Clock.SeasonAndYear()}.", LogCategory.Life);
        }
    }

    /// <summary>The herd's daily beat takes what is owed the day a barn or pen has room (`holding-pen.md` call 5, call 9).</summary>
    internal void LandOwedBeastsWithRoom()
    {
        if (_carterOwed is int[] owed && owed.Any(h => h > 0))
        {
            LandWhatTheCarterOwes();
        }
    }

    // ---------------------------------------------------------------
    //  Save
    // ---------------------------------------------------------------

    /// <summary>Whether the carter has left any trace — the save's key and the hash's tag are written only then.</summary>
    internal bool CarterHasHistory =>
        Carter is not null || CarterRecord.Count > 0 || CarterCallsHeard != 0 || CarterCallsSpent != 0 || CarterOneCropSummers != 0
        || CarterClockFrom != 0 || CarterTaught.Count > 0 || CarterTaughtTheBarn || (_carterOwed?.Any(h => h != 0) ?? false);

    /// <summary>The head owed, by animal — for the hash and the save.</summary>
    internal IReadOnlyList<int> CarterOwedHead => _carterOwed ?? Array.Empty<int>();

    private JsonObject CarterToSave() => new()
    {
        ["heard"] = CarterCallsHeard,
        ["spent"] = CarterCallsSpent,
        ["lost"] = CarterLostTechnique,
        ["one_crop"] = CarterOneCropSummers,
        ["clock_from"] = CarterClockFrom,
        ["barn"] = CarterTaughtTheBarn,
        ["owed"] = SaveWriter.Ints(CarterOwedHead),
        ["taught"] = SaveWriter.Ints(CarterTaught.SelectMany(t => new[] { t.Technique, t.Villager })),
        ["record"] = new JsonArray(CarterRecord.Select(m => (JsonNode)new JsonObject
        {
            ["year"] = m.Year,
            ["call"] = (int)m.Call,
            ["in_side"] = m.InSide,
            ["souls"] = m.Souls,
            ["elder"] = m.Elder,
            ["standing"] = SaveWriter.Ints(m.Standing),
            ["going_up"] = SaveWriter.Ints(m.GoingUp),
            ["sold_row"] = m.Sold?.Row,
            ["sold_technique"] = m.Sold?.Technique,
            ["sold_to"] = m.SoldTo,
        }).ToArray()),
        ["visit"] = Carter is CarterVisit v ? new JsonObject
        {
            ["call"] = (int)v.Call,
            ["called_for"] = v.CalledFor,
            ["in_side"] = v.InSide,
            ["out_side"] = v.OutSide,
            ["stand"] = SaveWriter.GridPos(v.Stand),
            ["on_at"] = SaveWriter.Hex(v.OnAt),
            ["route"] = SaveWriter.GridPositions(v.Route),
            ["leg_from"] = SaveWriter.Hex(v.ReachedAt.Count == 0 ? 0UL : v.ReachedAt[0]),
            ["reached_at"] = SaveWriter.Ints(v.ReachedAt.Select(t => (int)(t - v.ReachedAt[0]))),
            ["reached"] = v.Reached,
            ["leaving"] = v.Leaving,
            ["felled"] = v.Felled,
            ["arrived"] = v.Arrived,
            ["greeted"] = v.Greeted,
            ["greeted_at"] = SaveWriter.Hex(v.GreetedAt),
            ["wares"] = SaveWriter.Ints(v.Wares.SelectMany(w => new[] { w.Row, w.Technique })),
            ["taken"] = v.Taken,
        } : null,
    };

    private void CarterFromSave(SaveReader save)
    {
        CarterCallsHeard = save.Int("heard");
        CarterCallsSpent = save.Int("spent");
        CarterLostTechnique = save.Int("lost");
        CarterOneCropSummers = save.Int("one_crop");
        CarterClockFrom = save.Int("clock_from");
        CarterTaughtTheBarn = save.Bool("barn");
        int[] owed = save.Ints("owed").ToArray();
        _carterOwed = owed.Length == 0 ? null : owed;
        List<int> taught = save.Ints("taught");
        for (int i = 0; i + 1 < taught.Count; i += 2)
        {
            CarterTaught.Add((taught[i], taught[i + 1]));
        }

        foreach (SaveReader m in save.Objects("record"))
        {
            var memory = new CarterMemory
            {
                Year = m.Int("year"),
                Call = (CarterCall)m.Int("call"),
                InSide = m.Int("in_side"),
                Souls = m.Int("souls"),
                Elder = m.NullableString("elder"),
                Standing = m.Ints("standing").ToArray(),
                GoingUp = m.Ints("going_up").ToArray(),
                SoldTo = m.NullableString("sold_to"),
            };
            if (m.NullableInt("sold_row") is int row)
            {
                memory.Sold = new CarterWare(row, m.NullableInt("sold_technique") ?? -1);
            }

            CarterRecord.Add(memory);
        }

        if (save.NullableObject("visit") is not SaveReader v)
        {
            return;
        }

        var visit = new CarterVisit
        {
            Call = (CarterCall)v.Int("call"),
            CalledFor = v.Int("called_for"),
            InSide = v.Int("in_side"),
            OutSide = v.Int("out_side"),
            Stand = v.GridPos("stand"),
            OnAt = v.ULong("on_at"),
            Route = v.GridPositions("route"),
            ReachedAt = v.Ints("reached_at").Select(t => v.ULong("leg_from") + (ulong)t).ToList(),
            Reached = v.Int("reached"),
            Leaving = v.Bool("leaving"),
            Felled = v.Int("felled"),
            Arrived = v.Bool("arrived"),
            Greeted = v.Bool("greeted"),
            GreetedAt = v.ULong("greeted_at"),
            Taken = v.Int("taken"),
        };
        List<int> wares = v.Ints("wares");
        for (int i = 0; i + 1 < wares.Count; i += 2)
        {
            visit.Wares.Add(new CarterWare(wares[i], wares[i + 1]));
        }

        Carter = visit;
    }
}
