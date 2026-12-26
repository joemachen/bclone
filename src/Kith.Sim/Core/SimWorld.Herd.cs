using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The herd lives (D592) and is kept (D593) — on a barn, once a day; `specs/livestock.md §0` and §0.1.
/// </summary>
/// <remarks>
/// <para>
/// <b>The woodpile's shape a second time</b> (`livestock.md §3`, D53): grazing is free spring to autumn; winter is not,
/// and the honest answer to <i>"why did the cattle die?"</i> is <b>the hay chain failed</b> — one beast for each winter
/// day there is too little hay <i>put out on the pasture</i> (Joe, D60: <i>the herd starves</i>). Since D593 the herd
/// eats only what a herdsman has carried out (<see cref="Workplace.HayPutOut"/>), so <i>nobody fed it out</i> is as
/// true a failure as <i>the barn ran dry</i>.
/// </para>
/// <para>
/// ⭐ <b>Once a day, never per tick</b>, on the day's first tick (the hearth's beat). The pasture is read from
/// <c>ZoneMap.WorkGroundTiles</c>, a count kept where the paint changes — never a walk of the ground (CLAUDE.md).
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>
    /// ⭐ The kind of animal a barn keeps (W10, `warm-clothing.md §5.1`): its pick, and cattle for a barn never picked —
    /// every herd before W10. <b>Every herd number is read off this row</b>, so a third kind (7F) is a row, not a system.
    /// Null only when the config has no animals at all.
    /// </summary>
    public AnimalRow? AnimalOf(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        int id = barn.HerdKind ?? 0;
        return id >= 0 && id < Config.Animals.Count ? Config.Animals[id] : null;
    }

    /// <summary>
    /// Pick the kind a barn keeps (W10, a player input on the barn's card). ⛔ Refused while it holds head of another kind
    /// — a barn keeps one kind, and a second kind wants a second barn (`warm-clothing.md` call 3). Null unpicks an empty
    /// barn. A change clears the growth toward the next head, which was the old kind's.
    /// </summary>
    public PlacementVerdict SetHerdKind(Workplace barn, int? kind)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(barn);
        if (barn.Kind != JobKind.Herdsman)
        {
            return PlacementVerdict.No("Only a barn keeps a herd.");
        }

        if (kind is int wanted && (wanted < 0 || wanted >= Config.Animals.Count))
        {
            return PlacementVerdict.No("The village knows no such animal.");
        }

        if ((kind ?? 0) != (barn.HerdKind ?? 0) && barn.HerdHead > 0 && AnimalOf(barn) is AnimalRow keeps)
        {
            return PlacementVerdict.No(
                $"{barn.Name} keeps {keeps.Plural} — a barn keeps one kind, so it can change only once its herd is gone. "
                + "Raise a second barn for another.");
        }

        if (barn.HerdKind != kind)
        {
            barn.HerdKind = kind;
            barn.HerdGrowth = 0;
        }

        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// How many head a barn's pasture holds: its painted tiles over the tiles a head of its kind grazes — a pig's wooded tiles only
    /// (7F, `farmyard.md §5.2`, pannage).
    /// </summary>
    public int PastureFor(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return AnimalOf(barn) is AnimalRow animal ? GrazedTilesOf(barn) / animal.PastureTilesPerHead : 0;
    }

    /// <summary>The store a barn keeps its hay in — the barn's own building, on its own tile.</summary>
    public StoreBuilding? BarnStoreOf(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return StoreAt(barn.Tile) is { Kind: StoreKind.Barn } store ? store : null;
    }

    /// <summary>
    /// The hay a barn should hold by winter: its pasture's full herd's winter, with the larder's margin — for a kind slaughtered in
    /// autumn, the winter stock's (7F, `farmyard.md §5.3`).
    /// </summary>
    public int WinterHayWanted(Workplace barn) =>
        AnimalOf(barn) is AnimalRow animal ? WinterStock(barn) * VillageEconomy.HayOneHeadEatsAWinter(Config, animal) : 0;

    /// <summary>The hay a barn holds — in its store and already put out on the pasture.</summary>
    public int HayHeldFor(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return (BarnStoreOf(barn)?.Store[Goods.Hay] ?? 0) + barn.HayPutOut;
    }

    /// <summary>
    /// Whether the barn's winter hay is short and pasture is left to go over this year — the quota's question, with no
    /// walk of the ground (it is asked every tick; the tile itself is found when the herdsman decides).
    /// </summary>
    public bool HayIsShort(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return !Clock.IsWinter && barn.HerdHead > 0 && HayHeldFor(barn) < WinterHayWanted(barn) && !MayNotStore(barn)
            && barn.HayCutThisYear < Zones.WorkGroundTiles(barn.Id);
    }

    /// <summary>
    /// The next pasture tile to cut this year, or null when the herd's winter is in or the pasture has been gone over —
    /// the pasture's own order and a cursor (<see cref="Workplace.HayCutThisYear"/>), never a per-tile memory (D593).
    /// </summary>
    /// <remarks>
    /// ⚠️ A tile painted once may since stand under a house, or lie where nobody can walk: it is passed over, never
    /// walked at for ever (a herdsman stalled a whole autumn on one such tile before this, D593).
    /// </remarks>
    public GridPos? NextPastureToCut(Workplace barn)
    {
        if (!HayIsShort(barn))
        {
            return null;
        }

        IReadOnlyList<int> owned = Zones.WorkGroundOf(barn.Id);
        for (int i = barn.HayCutThisYear; i < owned.Count; i++)
        {
            GridPos tile = Zones.PositionOf(owned[i]);
            if (IsWorkablePasture(tile))
            {
                return tile;
            }
        }

        return null;
    }

    /// <summary>Move the cursor past the tile just cut — whatever unworkable tiles lay between (D593).</summary>
    internal void PassTheCutTile(Workplace barn, GridPos cut)
    {
        IReadOnlyList<int> owned = Zones.WorkGroundOf(barn.Id);
        for (int i = barn.HayCutThisYear; i < owned.Count; i++)
        {
            if (Zones.PositionOf(owned[i]) == cut)
            {
                barn.HayCutThisYear = i + 1;
                return;
            }
        }

        barn.HayCutThisYear++;
    }

    /// <summary>Grass or wood, nothing standing on it, and the village can walk there.</summary>
    private bool IsWorkablePasture(GridPos tile) =>
        Map.TerrainAt(tile) is Terrain.Grass or Terrain.Forest or Terrain.Sapling
        && !StandsOn(tile)
        && TravelCost.CanReach(FirstHomeOrFoundingSite(), tile);

    /// <summary>Whether the barn's store has no room left for another armful (or no store at all).</summary>
    private bool MayNotStore(Workplace barn) =>
        BarnStoreOf(barn) is not StoreBuilding store || store.Store.Held + Config.CarryCapacity > store.Store.Capacity;

    /// <summary>
    /// Where a herdsman puts the hay out: the workable pasture tile nearest the barn (D623), a tie to the pasture's own order.
    /// </summary>
    /// <remarks>
    /// ⛔ It was the pasture's FIRST workable tile, in map order — its top row, wherever that lay. Since doors the
    /// herdsman's winter round starts and ends at his own house's door (`doors.md §4.4`), and the lap out to the top row and
    /// home to warm was long enough that the hay out ran dry behind him: six head into winter, none out
    /// (`AHerdsmanFeedsTheHerdThroughWinter`; six before doors). The barn has no door (D624), so the nearest is by the walk's
    /// ruler from its middle; sorted once and asked in that order, so the cost field is asked of the first few tiles, not of
    /// the whole pasture.
    /// </remarks>
    public GridPos? WhereTheHayGoesOut(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        IReadOnlyList<int> owned = Zones.WorkGroundOf(barn.Id);
        var nearest = new List<(int Distance, int Order)>(owned.Count);
        for (int i = 0; i < owned.Count; i++)
        {
            nearest.Add((barn.Tile.ManhattanDistanceTo(Zones.PositionOf(owned[i])), i));
        }

        nearest.Sort();
        for (int i = 0; i < nearest.Count; i++)
        {
            GridPos tile = Zones.PositionOf(owned[nearest[i].Order]);
            if (IsWorkablePasture(tile))
            {
                return tile;
            }
        }

        return null;
    }

    /// <summary>Whether any pasture tile is workable — <see cref="WhereTheHayGoesOut"/>'s question without its sort, for the per-tick ask.</summary>
    private bool AnyPastureToFeedOn(Workplace barn)
    {
        IReadOnlyList<int> owned = Zones.WorkGroundOf(barn.Id);
        for (int i = 0; i < owned.Count; i++)
        {
            if (IsWorkablePasture(Zones.PositionOf(owned[i])))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether the herd needs hay carried out: winter — or its last <c>hay_feed_ahead_days</c> of autumn, so the herd does
    /// not meet the first frost with nothing out — a herd, less than that many days of it on the pasture, and hay in the
    /// barn to carry.
    /// </summary>
    public bool HerdWantsFeeding(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        bool feedingTime = Clock.IsWinter
            || (Clock.Season == Season.Fall && Clock.DayOfSeason > Config.DaysPerSeason - Config.HayFeedAheadDays);
        if (!feedingTime || barn.HerdHead <= 0 || AnimalOf(barn) is not AnimalRow animal || !AnyPastureToFeedOn(barn))
        {
            return false;
        }

        int ahead = barn.HerdHead * animal.HayPerHeadPerWinterDay * Config.HayFeedAheadDays;
        return barn.HayPutOut < ahead && (BarnStoreOf(barn)?.Store[Goods.Hay] ?? 0) > 0;
    }

    /// <summary>Whether a beast born to a full pasture is waiting to be culled — or the autumn's slaughter is owed (7F, §5.3).</summary>
    public bool CullIsOwed(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return barn.HerdHead > PastureFor(barn) || SlaughterIsOwed(barn);
    }

    /// <summary>
    /// ⭐ Whether the barn's own buffer has room for what one cull gives — its meat, its leather, its fleece (D1184,
    /// `food-reaches-the-table.md §3.4`). A full barn makes the cull wait: the beast above the pasture stays, the calves wait on it
    /// (D593), and nothing is culled that has nowhere to go down.
    /// </summary>
    public bool RoomForTheCull(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return AnimalOf(barn) is AnimalRow animal
            && barn.Store.FreeSpace >= animal.MeatPerHead + animal.LeatherPerHead + animal.FleeceOnCull;
    }

    /// <summary>Whether the barn's own buffer has room for one fleece (D1184, §3.4) — the shearing waits on it as the cull does.</summary>
    public bool RoomForAFleece(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return AnimalOf(barn) is AnimalRow animal && barn.Store.FreeSpace >= animal.FleecePerHead;
    }

    /// <summary>Salts a herd's scatter apart from the trees' and the game's — the view's number since D596, the sim's since D1059.</summary>
    public const int HerdScatterSalt = 0x4E7D;

    /// <summary>
    /// ⭐ THE ONE COPY OF WHERE HEAD <paramref name="head"/> OF A BARN STANDS (D1059, `warm-clothing.md §12.4` call 13) — a scramble of
    /// the barn and the head's number, the view's since D596 (<c>VillageMap.HerdSpots</c>) and moved here unchanged so the herdsman can
    /// walk to the very sheep the view draws. Pure integer arithmetic of two ids: nothing kept, nothing hashed.
    /// </summary>
    public static uint HerdScatter(int barnId, int head)
    {
        unchecked
        {
            uint h = (uint)(((barnId + HerdScatterSalt) * 73856093) ^ (head * 19349663));
            h ^= h >> 13;
            h *= 0x85EBCA6Bu;
            h ^= h >> 16;
            return h;
        }
    }

    /// <summary>
    /// The pasture tile head <paramref name="head"/> of a barn's herd grazes around (D1059) — null with no pasture. The view drifts the
    /// beast round it; the herdsman shears and tends it there. A read of the barn's own tile list (the zone map's index), never a walk.
    /// </summary>
    public GridPos? HerdHomeTile(Workplace barn, int head)
    {
        ArgumentNullException.ThrowIfNull(barn);
        IReadOnlyList<int> owned = Zones.WorkGroundOf(barn.Id);
        return owned.Count == 0 ? null : Zones.PositionOf(owned[(int)(HerdScatter(barn.Id, head) % (uint)owned.Count)]);
    }

    /// <summary>The shearing's strips are this many map rows deep (D1059) — the order the flock is shorn in, at the fold since D1064.</summary>
    private const int ShearStrip = 3;

    /// <summary>
    /// ⭐ A head's place in the shearing's order (D1059): <b>across the pasture in strips</b> three map rows deep, each strip the other
    /// way from the last, down one column and up the next, then by the head's number — so the next sheep is a step or none from the
    /// last. Shorn in the flock's own numbering, the next was anywhere on the pasture: on his Ashbourne (32 head, two hands) only 23
    /// were shorn by the summer's end, every hand's summer spent walking (32 by day 20 in strips). With no pasture, by number alone.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>Kept at the fold (D1064)</b>: every head is shorn at <see cref="ShearingFold"/> now, so the order no longer saves a step —
    /// it is which sheep leaves the fold next, and the shorn go back to the grass strip by strip. Kept rather than renumbered because
    /// <see cref="Workplace.ShearFrontier"/> is saved in these keys: a save made mid-summer goes on shearing the same sheep.
    /// </remarks>
    public long ShearKey(Workplace barn, int head)
    {
        ArgumentNullException.ThrowIfNull(barn);
        if (HerdHomeTile(barn, head) is not GridPos at)
        {
            return head;
        }

        long row = at.Y - Config.MapMinY;
        long strip = row / ShearStrip;
        long across = (strip & 1) == 0 ? at.X - Config.MapMinX : Config.MapWidth - 1 - (at.X - Config.MapMinX);
        long down = (across & 1) == 0 ? row % ShearStrip : ShearStrip - 1 - (row % ShearStrip);
        return (strip << 40) | (across << 20) | (down << 16) | (uint)(head & 0xFFFF);
    }

    /// <summary>
    /// ⭐ Whether the view draws a head shorn (D1059, the art lane's seam): behind the shearing's frontier. A sheep once drawn shorn
    /// stays shorn all summer — a lamb born behind the frontier is drawn shorn and never sheared that year.
    /// </summary>
    public bool IsShorn(Workplace barn, int head)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return ShearKey(barn, head) < barn.ShearFrontier;
    }

    /// <summary>The <paramref name="n"/>th head (from 0) at or past the frontier, in the shearing's order — null when there are fewer.</summary>
    private int? NthUnshorn(Workplace barn, int n)
    {
        long floor = barn.ShearFrontier;
        int? found = null;
        for (int k = 0; k <= n; k++)
        {
            found = null;
            long best = long.MaxValue;
            for (int head = 0; head < barn.HerdHead; head++)
            {
                long key = ShearKey(barn, head);
                if (key >= floor && key < best)
                {
                    best = key;
                    found = head;
                }
            }

            if (found is null)
            {
                return null;
            }

            floor = best + 1;
        }

        return found;
    }

    /// <summary>Whether a head is still to shear this year — past the frontier, and fewer shorn than stand (a save from before D1059).</summary>
    private bool AHeadIsUnshorn(Workplace barn) => barn.HerdHead > barn.ShornThisYear && NthUnshorn(barn, 0) is not null;

    /// <summary>
    /// ⭐ The head a herdsman shears next (D1059, call 13): the next in the shearing's order that no other hand of the barn is already
    /// shearing — so two herdsmen take two sheep, never one. Null when every head left is someone's already, or none is owed.
    /// </summary>
    /// <remarks>
    /// ⚠️ With two at it, the one on the later head may finish first: the frontier passes the earlier sheep while it is still being
    /// shorn — a few ticks, a head, and the fleeces right. The per-head memory that would close it is what §5.9 refuses.
    /// </remarks>
    public int? HeadToShear(Workplace barn, Villager shearer)
    {
        ArgumentNullException.ThrowIfNull(barn);
        ArgumentNullException.ThrowIfNull(shearer);
        if (!ShearIsOwed(barn) || !RoomForAFleece(barn))
        {
            return null;
        }

        int others = 0;
        for (int i = 0; i < barn.WorkerIds.Count; i++)
        {
            if (barn.WorkerIds[i] != shearer.Id && FindVillager(barn.WorkerIds[i]) is { State: VillagerState.Shearing })
            {
                others++;
            }
        }

        return NthUnshorn(barn, others);
    }

    /// <summary>The folds asked since the counters last moved, by barn. Derived, never hashed, never saved (D335).</summary>
    private Dictionary<int, GridPos?>? _folds;

    private int _foldsZones = -1;
    private int _foldsStanding = -1;
    private int _foldsWalls = -1;
    private int _foldsTerrain = -1;

    /// <summary>
    /// How many folds have been worked out rather than remembered — what <c>TheFoldIsWorkedOutOncePerChangeNotPerAsk</c> reads;
    /// nothing in the sim does.
    /// </summary>
    internal int FoldsWorkedOut { get; private set; }

    /// <summary>
    /// ⭐ THE FOLD (D1064, `warm-clothing.md §13`, Joe: <i>"Yes, the fold"</i>; his calls F1 A, F2 A): where a barn's flock is shorn —
    /// <b>every head, by every hand</b>. The hurdles go up on the barn's own pasture tile nearest the barn (the barn has no door,
    /// D624), the very tile the winter's hay goes out on (<see cref="WhereTheHayGoesOut"/>), and the herdsman stands at it while the
    /// unshorn come to him. Null with no workable pasture: then he shears at the barn, as before. ⭐ <b>The one answer to "where is
    /// the fold"</b>: the sim sends him here and the view draws the hurdles and the gathered flock here.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>Not where each sheep grazes</b> (D1059, retired): the sim sent him to a strip's middle row while the view drew the sheep
    /// up to 0.9 of a tile from its own — two answers to <i>where is this sheep</i>, up to two tiles apart, which no easing could
    /// hide: he dashed to it (A409) or it slid to him (A410, <i>"sucked to the herdsman like a magnet"</i>).
    /// </para>
    /// <para>
    /// ⛔ <b>Never worked out per frame or per tick</b> (CLAUDE.md): remembered per barn until the paint, the buildings, the walls
    /// or the ground move — the counters <see cref="IsWorkablePasture"/> reads through. The view asks it every frame of a summer.
    /// </para>
    /// </remarks>
    public GridPos? ShearingFold(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        if (_folds is null
            || _foldsZones != Zones.Edits
            || _foldsStanding != StandingGeneration
            || _foldsWalls != Zones.WallGeneration
            || _foldsTerrain != _terrainGeneration)
        {
            _folds = new Dictionary<int, GridPos?>();
            _foldsZones = Zones.Edits;
            _foldsStanding = StandingGeneration;
            _foldsWalls = Zones.WallGeneration;
            _foldsTerrain = _terrainGeneration;
        }

        if (!_folds.TryGetValue(barn.Id, out GridPos? fold))
        {
            fold = WhereTheHayGoesOut(barn);
            _folds[barn.Id] = fold;
            FoldsWorkedOut++;
        }

        return fold;
    }

    /// <summary>Where a herdsman tends head <paramref name="head"/> (D1060): its own tile — null when it cannot be worked.</summary>
    public GridPos? WhereToTend(Workplace barn, int head)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return HerdHomeTile(barn, head) is GridPos tile && IsWorkablePasture(tile) ? tile : null;
    }

    /// <summary>
    /// ⭐ Whether a barn's flock is owed its shearing (W10, `warm-clothing.md §5.3`): summer, a kind that gives a fleece, and a head
    /// still past the frontier (D1059) — a lamb born ahead of the shearing is shorn too, while summer lasts; one born behind it is not.
    /// </summary>
    public bool ShearIsOwed(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return Clock.Season == Season.Summer && AnimalOf(barn) is { FleecePerHead: > 0 } && AHeadIsUnshorn(barn);
    }

    /// <summary>A head shorn at the fold (W10; D1064): its fleece into the barn's buffer, carried away as the cull's leather is.</summary>
    internal bool ShearAHead(Workplace barn)
    {
        if (!ShearIsOwed(barn) || !RoomForAFleece(barn) || AnimalOf(barn) is not AnimalRow animal || NthUnshorn(barn, 0) is not int next)
        {
            return false;
        }

        // The next in the order, whichever hand finished: two at it, the later may finish first (HeadToShear's remark).
        barn.ShearFrontier = ShearKey(barn, next) + 1;
        barn.ShornThisYear++;
        barn.Store.Add(Goods.Wool, animal.FleecePerHead);
        HeldWool(animal.FleecePerHead);
        MadeAt(barn, Goods.Wool, animal.FleecePerHead);
        if (!AHeadIsUnshorn(barn))
        {
            Narrate($"The {animal.Plural} at {barn.Name} are shorn — {barn.ShornThisYear} fleeces this summer. {Clock.SeasonAndYear()}.");
        }

        return true;
    }

    /// <summary>The head past the frontier — unshorn this year, lambs born behind it apart; no more than stand unshorn by the count.</summary>
    private int UnshornHead(Workplace barn)
    {
        int unshorn = 0;
        for (int head = 0; head < barn.HerdHead; head++)
        {
            unshorn += ShearKey(barn, head) >= barn.ShearFrontier ? 1 : 0;
        }

        return Math.Min(unshorn, barn.HerdHead - barn.ShornThisYear);
    }

    /// <summary>A day's grazing, feeding, growth and starvation for every herd — on the day's first tick only.</summary>
    internal void TendTheHerds()
    {
        if (Config.Animals.Count == 0 || Tick % (ulong)Config.TicksPerDay != 0UL)
        {
            return;
        }

        bool winter = Clock.IsWinter;
        bool newYear = Clock.Season == Season.Spring && Clock.DayOfSeason == 1;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace barn = Workplaces[i];
            if (barn.Kind != JobKind.Herdsman || barn.IsSite)
            {
                continue;
            }

            // The grass comes back with the year: every tile may be cut again.
            if (newYear)
            {
                barn.HayCutThisYear = 0;
                barn.ShornThisYear = 0;
                barn.ShearFrontier = 0;
            }

            // ⭐ The summer gone with the flock unshorn (W10, §5.3): that year's fleeces are lost, and said — no beast dies of it.
            if (Clock.Season == Season.Fall && Clock.DayOfSeason == 1 && AnimalOf(barn) is { FleecePerHead: > 0 } flock
                && AHeadIsUnshorn(barn))
            {
                Narrate(barn.ShornThisYear == 0
                    ? $"Nobody sheared the {flock.Plural} at {barn.Name} this summer — no wool from them this year. {Clock.SeasonAndYear()}."
                    : $"{UnshornHead(barn)} of the {flock.Plural} at {barn.Name} went unshorn this summer. {Clock.SeasonAndYear()}.");
            }

            if (barn.HerdHead <= 0 || AnimalOf(barn) is not AnimalRow animal)
            {
                continue;
            }

            if (Clock.Season == Season.Fall && Clock.DayOfSeason == 1)
            {
                WarnOfAHungryWinter(barn, animal);
            }

            if (winter)
            {
                FeedTheHerd(barn, animal);
            }
            else
            {
                GrazeAndGrow(barn, animal);
                LayTheDay(barn, animal); // ⭐ 7F (`farmyard.md §5.4`): the hens' spring and summer
            }
        }

        TendThePens(); // ⭐ `holding-pen.md §5.2`, §5.4: the pens' winter, the word in autumn, a barn taking from a pen
        if (Droves.Count > 0)
        {
            JudgeTheDrovesGoals(edgesToo: true); // ⭐ §5.8, W4: a barn or pen fallen in, and a drove turning back from the edge
        }

        LandOwedBeastsWithRoom(); // ⭐ call 9: Tobin's beasts to the first barn or pen with room, the day it has it
    }

    /// <summary>
    /// ⭐ A herd nobody will cut hay for, told a season ahead (D1223, Joe's walk, gate item 6): at Fall's first day, a barn with
    /// beasts, less hay than their winter eats and nobody seated to cut more says so — what it holds, what winter wants, and
    /// what answers it. Two sheep landed in a barn with no herdsman one summer and starved at the first snow, and the village
    /// log said nothing until the first was dead; only the barn's card had. A barn with a herdsman seated is not told: he has
    /// the autumn to cut the rest (`livestock.md §0.3`), and the card counts it.
    /// </summary>
    private void WarnOfAHungryWinter(Workplace barn, AnimalRow animal)
    {
        int aDay = barn.HerdHead * animal.HayPerHeadPerWinterDay;
        int held = HayHeldFor(barn);
        if (barn.WorkerIds.Count > 0 || aDay <= 0 || held >= aDay * Config.DaysPerSeason)
        {
            return;
        }

        int days = held / aDay;
        string lasts = days == 0
            ? "no hay for the winter"
            : $"hay for only {days} of winter's {Config.DaysPerSeason} days";
        Narrate(
            $"The {animal.Plural} at {barn.Name} have {lasts}, and nobody is seated at the barn to cut more — put a herder "
            + $"there before the snow, or they will starve. {Clock.SeasonAndYear()}.",
            LogCategory.Warning);
    }

    /// <summary>
    /// A winter day: the herd eats the hay put out on its pasture — a kept herd the rest from the barn (D647) — and if
    /// there is too little a beast is lost.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>The barn's hay is the herdsman's slack, not a replacement for him</b> (`livestock.md §0.3`, Joe: <i>"Barn
    /// feeds them"</i>). D646 read every death in a posed village: each had hay in the barn and a herdsman seated, out on
    /// some other errand longer than the feed window. With somebody seated the herd makes up the day from the barn, and
    /// the log says nobody carried it out. With nobody seated D593 stands, the same seat as <see cref="GrazeAndGrow"/>'s.
    /// </remarks>
    private void FeedTheHerd(Workplace barn, AnimalRow animal)
    {
        int wanted = barn.HerdHead * animal.HayPerHeadPerWinterDay;
        if (barn.HayPutOut >= wanted)
        {
            barn.HayPutOut -= wanted;
            return;
        }

        StoreBuilding? store = BarnStoreOf(barn);
        if (barn.WorkerIds.Count > 0 && store is not null)
        {
            int owed = wanted - barn.HayPutOut;
            barn.HayPutOut = 0;
            if (store.Store.TryTake(Goods.Hay, owed))
            {
                Narrate(
                    $"The {animal.Plural} at {barn.Name} ate from the barn — nobody had carried hay out. {Clock.SeasonAndYear()}.");
                return;
            }

            // Not enough to make up the day: they eat every straw there is, and a beast starves all the same.
            store.Store.TakeAll(Goods.Hay);
        }

        bool inTheBarn = (store?.Store[Goods.Hay] ?? 0) > 0;
        barn.HayPutOut = 0;
        barn.HerdHead--;
        Narrate(
            inTheBarn
                ? $"One of the {animal.Plural} at {barn.Name} starved with hay still in the barn — nobody carried it out. "
                    + $"{barn.HerdHead} left. {Clock.SeasonAndYear()}."
                : $"One of the {animal.Plural} at {barn.Name} starved — the barn ran out of hay. "
                    + $"{barn.HerdHead} left. {Clock.SeasonAndYear()}.",
            LogCategory.Warning);
    }

    /// <summary>
    /// A grazing day: the herd grows by its head count, a beast for every <c>head_days_per_birth</c>, while the pasture
    /// has room — and one more beyond it, which waits for a herdsman to cull it (D593). With nobody seated at the barn,
    /// a herd larger than its pasture loses its extra to the overgrazed ground, a beast a day and no yield.
    /// </summary>
    private void GrazeAndGrow(Workplace barn, AnimalRow animal)
    {
        int pasture = PastureFor(barn);

        // ⭐ W6 (`holding-pen.md`): with nobody seated, the beasts a pasture has no grass for go to a barn or pen with room before any starves.
        if (barn.HerdHead > pasture && barn.WorkerIds.Count == 0)
        {
            int kind = barn.HerdKind ?? 0;
            int extra = barn.HerdHead - pasture;
            var went = new List<(string Name, int Head)>();
            int housed = RoomElsewhere(kind, barn, null);
            if (housed > 0)
            {
                int sent = Math.Min(extra, housed);
                barn.HerdHead -= sent;
                _ = HouseTheBeasts(kind, sent, GateOf(barn), $"{barn.Name}'s pasture", went, notBarn: barn);
                Narrate($"The {sent} {PluralOf(kind)} {barn.Name}'s pasture had no grass for set off for {WentTo(went)}. "
                    + $"{Clock.SeasonAndYear()}.", LogCategory.Life);
            }
        }

        if (barn.HerdHead > pasture && barn.WorkerIds.Count == 0)
        {
            barn.HerdHead--;
            Narrate(
                $"One of the {animal.Plural} at {barn.Name} starved on overgrazed ground — nobody is keeping the herd. "
                + $"{barn.HerdHead} left. {Clock.SeasonAndYear()}.",
                LogCategory.Warning);
            return;
        }

        // ⭐ 7F (`farmyard.md §5.3`): a kind slaughtered before winter bears nothing in autumn — the season is the slaughter's.
        if (animal.SlaughteredInAutumn && Clock.Season == Season.Fall)
        {
            return;
        }

        int toABirth = HeadDaysToABirth(animal); // ⭐ 7F (§5.6): a known selective breeding's quarter sooner
        barn.HerdGrowth += barn.HerdHead;
        while (barn.HerdGrowth >= toABirth)
        {
            if (barn.HerdHead > pasture)
            {
                // A cull is already owed: the next calf waits on it.
                barn.HerdGrowth = toABirth;
                return;
            }

            barn.HerdGrowth -= toABirth;
            barn.HerdHead++;
        }
    }

    /// <summary>
    /// The herdsman's cull at the barn (D593): one beast above the pasture into meat and leather in the barn's buffer —
    /// the laborers carry it away as any buffer's. False when no cull is owed.
    /// </summary>
    internal bool CullABeast(Workplace barn)
    {
        if (!CullIsOwed(barn) || !RoomForTheCull(barn) || AnimalOf(barn) is not AnimalRow animal)
        {
            return false;
        }

        barn.HerdHead--;
        barn.Store.Add(animal.MeatGood, animal.MeatPerHead); // ⭐ 7F (§5.1): a pig's pork, a hen's chicken
        barn.Store.Add(Goods.Leather, animal.LeatherPerHead);
        HeldLeather(animal.LeatherPerHead);
        MadeAt(barn, Goods.Leather, animal.LeatherPerHead);
        if (animal.FleeceOnCull > 0)
        {
            barn.Store.Add(Goods.Wool, animal.FleeceOnCull);
            HeldWool(animal.FleeceOnCull);
            MadeAt(barn, Goods.Wool, animal.FleeceOnCull);
        }

        FirstOfTheFarmyard(animal.MeatGood); // ⭐ 7F: a farmyard good's starting limit, the day the first is had
        RecordFoodProduced(animal.MeatGood, animal.MeatPerHead);
        MadeAt(barn, animal.MeatGood, animal.MeatPerHead);
        SayTheSlaughterIsDone(barn, animal);
        return true;
    }
}
