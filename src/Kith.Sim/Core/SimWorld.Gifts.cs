using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ THE SECOND TIER OF UNLOCKS (W12, `specs/gifts.md §5`, D1114; Joe: <i>"these should be when multiple conditions are met, as
/// a 2nd tier of unlocks"</i>) — the fountain and the Shining Rock, each a gift earned by a checklist.
/// </summary>
/// <remarks>
/// <para>
/// <b>⭐ A BOX TICKS THE FIRST TIME IT HOLDS AND NEVER UNTICKS</b> (§5.0): nothing slips back, so nothing must be kept up. Each
/// gift's boxes are bits of one int, set where they are noticed, hashed sparsely and saved; the gift's latch beside them.
/// </para>
/// <para>
/// ⛔ Asked once a season, from <c>CivicSystem</c> — the square is a few cost-field reads, the water one well search a home —
/// except the Rock's last box, which is a moment, asked at the dig. Nothing here is rebuilt per tick (CLAUDE.md).
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>The fountain's first box: the hall, a market and a tavern within <c>fountain_square_tiles</c> of each other.</summary>
    public const int TheSquareBox = 1;

    /// <summary>The fountain's second: <c>fountain_town_people</c> alive and every lived-in home with a well in reach, at once.</summary>
    public const int ATownWithWaterBox = 2;

    /// <summary>The Rock's first box: <c>shining_rock_iron</c> out of the ground, by hand and at the mine.</summary>
    public const int TheIronBox = 1;

    /// <summary>The Rock's second: the town hall stands.</summary>
    public const int TheHallBox = 2;

    /// <summary>Every box of a two-box checklist ticked.</summary>
    public const int EveryBox = 3;

    /// <summary>The monuments standing — the Shining Rock (W12, §5.2). Placement order, hashed sparsely.</summary>
    public List<Monument> Monuments { get; } = new();

    /// <summary>The holding pens standing (`specs/holding-pen.md`, D1342). Placement order, hashed sparsely.</summary>
    public List<Pen> Pens { get; } = new();

    /// <summary>The next pen's id — saved while any pen has ever stood, never reused.</summary>
    internal int NextPenId { get; set; } = 1;

    /// <summary>The fountain's boxes ticked — <see cref="TheSquareBox"/> and <see cref="ATownWithWaterBox"/>. Hashed, saved.</summary>
    public int FountainTicks { get; internal set; }

    /// <summary>Whether the village has found its middle — every fountain box ticked, once. Never cleared.</summary>
    public bool FountainLearned { get; internal set; }

    /// <summary>The fountain's gift, unplaced — the library's shape: materials free, work owed, exactly one.</summary>
    public bool AFreeFountainIsOwed { get; internal set; }

    /// <summary>The Rock's boxes ticked — <see cref="TheIronBox"/> and <see cref="TheHallBox"/>. Hashed, saved.</summary>
    public int ShiningRockTicks { get; internal set; }

    /// <summary>Whether a master miner has struck the Shining Rock — once, ever. Never cleared.</summary>
    public bool ShiningRockFound { get; internal set; }

    /// <summary>The Rock's gift, unplaced.</summary>
    public bool AFreeShiningRockIsOwed { get; internal set; }

    /// <summary>Who struck it — a villager's id, kept after they die (the dead stay in <see cref="Villagers"/>); null before.</summary>
    public int? ShiningRockFinderId { get; internal set; }

    /// <summary>The tick it was struck — for the card, the log and W13's collections; 0 before.</summary>
    public ulong ShiningRockFoundAtTick { get; internal set; }

    /// <summary>
    /// ⭐ The fountain, once one stands — the first well whose row holds the midsummer gathering. <b>The village's middle</b>:
    /// <c>Home</c> centres on it (§5.1).
    /// </summary>
    public Well? TheFountain
    {
        get
        {
            for (int i = 0; i < Wells.Count; i++)
            {
                if (BuildingsCatalog[Wells[i].Kind]?.Midsummer == true)
                {
                    return Wells[i];
                }
            }

            return null;
        }
    }

    /// <summary>Whether a monument stands — word of it on the roads (§5.2).</summary>
    public bool AMonumentStands => Monuments.Count > 0;

    /// <summary>The row the fountain is raised from — the first that holds midsummer — or null in data with none.</summary>
    internal BuildingRow? FountainRow() => FirstRow(r => r.Midsummer);

    /// <summary>The row the Rock is raised from — the first monument — or null in data with none.</summary>
    internal BuildingRow? ShiningRockRow() => FirstRow(r => r.Monument);

    private BuildingRow? FirstRow(Func<BuildingRow, bool> which)
    {
        for (int id = 0; id < BuildingsCatalog.Count; id++)
        {
            if (BuildingsCatalog.Has(id) && which(BuildingsCatalog[id]))
            {
                return BuildingsCatalog[id];
            }
        }

        return null;
    }

    /// <summary>
    /// At each season's turn (<c>CivicSystem</c>, after this tick's deaths): tick what holds, and give the fountain when its last
    /// box ticks. The Rock's boxes tick here too; its gift waits on a master's dig (<see cref="NoteIronDug"/>).
    /// </summary>
    internal void NoticeTheGiftsAtTheTurn()
    {
        if (Tick == 0UL || Tick % (ulong)Config.TicksPerSeason != 0UL || Population == 0)
        {
            return;
        }

        if (!FountainLearned && FountainRow() is BuildingRow fountain)
        {
            if ((FountainTicks & TheSquareBox) == 0 && TheSquaresWidestWalk() is int widest && widest <= Config.FountainSquareTiles)
            {
                FountainTicks |= TheSquareBox;
                Narrate($"The hall, the market and the tavern stand within a short walk of each other. {Clock.SeasonAndYear()}.",
                    Logging.LogCategory.Discovery);
            }

            if ((FountainTicks & ATownWithWaterBox) == 0 && Population >= Config.FountainTownPeople && HomesWithoutWater() == 0)
            {
                FountainTicks |= ATownWithWaterBox;
                Narrate($"{Population} people live here, and every home has water within reach. {Clock.SeasonAndYear()}.",
                    Logging.LogCategory.Discovery);
            }

            if (FountainTicks == EveryBox)
            {
                FountainLearned = true;
                AFreeFountainIsOwed = true;
                RaiseMoment(
                    "The village has found its middle",
                    "The hall, the market and the tavern stand within a short walk of each other, and "
                    + $"{Population} people live here with water at every door. The village has found its middle. They have cut stone "
                    + $"for {WithArticle(fountain.Name)} — put it at the heart of the square, or wherever you like, and it will cost you nothing."
                    + Moment.ParagraphBreak
                    + $"It is a well. And every midsummer, the families who live within {Config.MidsummerReachTiles} tiles of it "
                    + $"will gather round it for a day. {Clock.SeasonAndYear()}.");
            }
        }

        if (!ShiningRockFound && ShiningRockRow() is not null)
        {
            if ((ShiningRockTicks & TheIronBox) == 0 && IronEverMined >= Config.ShiningRockIron)
            {
                ShiningRockTicks |= TheIronBox;
            }

            if ((ShiningRockTicks & TheHallBox) == 0 && TownHall is not null)
            {
                ShiningRockTicks |= TheHallBox;
            }
        }
    }

    /// <summary>
    /// ⭐ Iron out of the ground (§5.2): by hand (<c>Clearing</c>) or at the mine (<c>BehaviorSystem</c>), counted in
    /// <see cref="IronEverMined"/>. A dig at the mine by a master miner, the Rock's first two boxes ticked, strikes the Rock.
    /// </summary>
    internal void NoteIronDug(int amount, Villager? atTheMine)
    {
        IronEverMined += amount;
        if (atTheMine is null || ShiningRockFound || ShiningRockTicks != EveryBox || !IsAMasterMiner(atTheMine)
            || ShiningRockRow() is not BuildingRow rock)
        {
            return;
        }

        ShiningRockFound = true;
        AFreeShiningRockIsOwed = true;
        ShiningRockFinderId = atTheMine.Id;
        ShiningRockFoundAtTick = Tick == 0UL ? 1UL : Tick;
        RaiseMoment(
            $"{atTheMine.Name} has struck the {rock.Name}",
            $"{atTheMine.Name}, master miner, has struck a stone in the iron mine that is not iron. It shines like nothing in the "
            + $"valley. Only a miner who knows the iron could have seen it. The village will raise it wherever you like, with "
            + $"{atTheMine.Name}'s name cut into it, and it will cost you nothing."
            + Moment.ParagraphBreak
            + "Word of it will travel: the carter will hear of it, and bands on the road will come up the valley more often while "
            + $"it stands. {Clock.SeasonAndYear()}.");
    }

    /// <summary>Whether this person has mastered the iron mine's skill (§5.2's third box).</summary>
    public bool IsAMasterMiner(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.Alive && SkillGrownBy(JobKind.Miner) is SkillRow skill && villager.FindProgressIn(skill.Id) is { Mastered: true };
    }

    /// <summary>
    /// The square's widest walk now (§5.1's first box): over every standing market and tavern, the pair whose widest of the three
    /// walks (hall–market, hall–tavern, market–tavern) is least — in tiles. Null with no hall, no market, no tavern, or none reachable.
    /// </summary>
    public int? TheSquaresWidestWalk()
    {
        if (TownHall is not TownHall hall)
        {
            return null;
        }

        int? best = null;
        for (int m = 0; m < StoreBuildings.Count; m++)
        {
            if (StoreBuildings[m].Kind != StoreKind.Market || Walk(hall.Tile, StoreBuildings[m].Tile) is not int hm)
            {
                continue;
            }

            for (int t = 0; t < Workplaces.Count; t++)
            {
                if (Workplaces[t] is not { Kind: JobKind.TavernKeeper, IsSite: false } tavern
                    || Walk(hall.Tile, tavern.Tile) is not int ht || Walk(StoreBuildings[m].Tile, tavern.Tile) is not int mt)
                {
                    continue;
                }

                int widest = Math.Max(hm, Math.Max(ht, mt));
                if (best is null || widest < best)
                {
                    best = widest;
                }
            }
        }

        return best;

        int? Walk(GridPos a, GridPos b)
        {
            int cost = TravelCost.Cost(a, b);
            return cost == TravelCostField.Unreachable ? null : cost / TravelCostField.BaseTileCost;
        }
    }

    /// <summary>
    /// The fountain within <c>midsummer_reach_tiles</c> of a household's home, open — or null (§5.3). Asked only in the midsummer
    /// days, where a rest at home would begin.
    /// </summary>
    public Well? FountainWithinMidsummerReachOf(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        if (household.HomeTile is not GridPos home || TheFountain is not { Closed: false } fountain)
        {
            return null;
        }

        int cost = TravelCost.Cost(home, fountain.Tile);
        return cost != TravelCostField.Unreachable && cost / TravelCostField.BaseTileCost <= Config.MidsummerReachTiles ? fountain : null;
    }

    /// <summary>A golden angle, as <see cref="Angle"/>'s raw: 65,536 × (1 − 1/φ), rounded — turns that never line up.</summary>
    private const int GoldenAngleRaw = 25033;

    /// <summary>
    /// ⭐ Where somebody stands at a well (D1116; Joe, from play: *"its a little weird that they center on the fountain. they should
    /// gather around it"*) — its middle for a well with no border, as it always was; on the fountain's paved ring, spread round the
    /// basin by who they are: a golden angle's turn a villager, two steps deep, so a crowd stands round it rather than on one
    /// spot. Never on the basin, never off the square; the middle only if no turn finds open paving.
    /// </summary>
    public Point PlaceAt(Well well, Villager villager)
    {
        ArgumentNullException.ThrowIfNull(well);
        ArgumentNullException.ThrowIfNull(villager);
        if (well.Border <= 0)
        {
            return well.Position;
        }

        Footprint basin = well.Basin;
        Fixed half = Fixed.FromRatio(System.Math.Min(basin.Width, basin.Height), 2);
        for (int attempt = 0; attempt < 8; attempt++)
        {
            int k = villager.Id + (attempt * 3);
            Fixed depth = (k & 1) == 0 ? Fixed.FromRatio(2 * well.Border, 5) : Fixed.FromRatio(3 * well.Border, 4);
            Angle turn = Angle.FromRaw(unchecked((ushort)(k * GoldenAngleRaw)));
            Point spot = well.Position + new Point(half + depth, Fixed.Zero).RotatedBy(turn);
            GridPos tile = spot.ToTile();
            if (OnAWellsRing(tile) && well.Footprint.Covers(tile) && IsWalkable(tile))
            {
                return spot;
            }
        }

        return well.Position;
    }

    /// <summary>How many lived-in homes have no well in reach (§5.1's second box) — the water errand's own answer.</summary>
    public int HomesWithoutWater()
    {
        int short_ = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].HomeTile is GridPos home && LivingMembersOf(Households[i]) > 0 && NearestWell(home, out _) is null)
            {
                short_++;
            }
        }

        return short_;
    }

    /// <summary>
    /// The village's best miner toward mastery, for the Rock's card (§5.2): the living miner furthest on, their share of the way in
    /// hundredths, and why their mine stands idle when it does — or null with nobody working a mine.
    /// </summary>
    public (Villager Miner, int Percent, string? Idle)? TheBestMiner()
    {
        if (SkillGrownBy(JobKind.Miner) is not SkillRow skill)
        {
            return null;
        }

        int mastery = Math.Max(1, Config.MasteryWorkFor(skill));
        (Villager Miner, int Percent, string? Idle)? best = null;
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            if (!villager.Alive || FindWorkplace(villager.WorkplaceId) is not { Kind: JobKind.Miner, IsSite: false } mine)
            {
                continue;
            }

            int percent = villager.FindProgressIn(skill.Id) is { } progress
                ? progress.Mastered ? 100 : Math.Min(99, progress.Work * 100 / mastery)
                : 0;
            if (best is null || percent > best.Value.Percent)
            {
                best = (villager, percent, WhyTheFaceIsIdle(mine));
            }
        }

        return best;
    }

    /// <summary>The Rock's third box in the village's words — where the best miner stands, and what stalls them (§5.2).</summary>
    public string WhereTheMastersEyeStands()
    {
        if (ShiningRockFound)
        {
            return ShiningRockFinderId is int id && FindVillager(id) is { } finder
                ? $"Struck by {finder.Name}, master miner, in {SimClock.FromTick(ShiningRockFoundAtTick, Config).SeasonAndYear()}."
                : "Struck.";
        }

        if (TheBestMiner() is not { } best)
        {
            return "Nobody works an iron mine.";
        }

        (Villager miner, int percent, string? idle) = best;

        if (percent >= 100)
        {
            return $"{miner.Name} is a master miner — the Rock waits on their next dig.";
        }

        return $"{miner.Name} is {percent}% of the way to master miner"
            + (idle is null ? "." : $" — the mine stands idle: {char.ToLowerInvariant(idle[0])}{idle[1..]}");
    }
}
