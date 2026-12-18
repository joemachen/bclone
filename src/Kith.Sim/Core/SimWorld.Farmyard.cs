using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ 7F, THE FARMYARD (`specs/farmyard.md`; decided under Joe's overnight word, his to overrule) — pigs on the woods, hens that lay,
/// the autumn's slaughter and selective breeding: each the herd's own rule (<c>SimWorld.Herd.cs</c>) asked of a column on the animal
/// row, never a second herd system (W10's promise, `warm-clothing.md §5.1`).
/// </summary>
/// <remarks>
/// No state of its own is saved or hashed (§7): the wooded count is derived and kept per barn until the paint or the ground moves;
/// laying reads the day and the head; the slaughter is the herd's cull; breeding reads <see cref="KnowledgeStates"/>.
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>The wooded tiles of each barn's pasture, since the counters last moved. Derived, never hashed, never saved (D335).</summary>
    private Dictionary<int, int>? _woodedPasture;

    private int _woodedZones = -1;
    private int _woodedTerrain = -1;

    /// <summary>How many wooded counts have been taken rather than remembered — what the guard reads; nothing in the sim does.</summary>
    internal int WoodedPasturesCounted { get; private set; }

    /// <summary>
    /// ⭐ How many laborers may carry a buffer at once (D1251, `farmyard.md §5.3`): D1184's one claim, or D1189's room's worth over its
    /// room — and at a barn whose kind is slaughtered, one for each whole part of its room held in food, in <c>slaughter_carriers</c>
    /// parts.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The slaughter stalled on one claim.</b> Joe's Hollowmere, posed with pigs: a pig slaughter puts some 3,000 pork into a
    /// barn of 2,700, and one carrier at a time — the herdsman, or one laborer while 24 rested — drained it slower than the year
    /// filled it. The backlog carried over, the next autumn's kill waited on room with 7 of 16 pigs left, and the pigs above the
    /// stock ate the hay laid in for 4. Cattle and sheep keep the one claim: their cull comes a beast at a time.
    /// </remarks>
    public int CarriersAllowedAt(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        return Math.Max(CarriersAllowed(hut.Store), SlaughterPartsHeld(hut));
    }

    /// <summary>
    /// ⭐ Whether a laborer may walk to a buffer at all (D1251): a swollen one (D1184) — or a slaughter barn holding a whole part of its
    /// room in food, so the year's pork is carried as it comes and the autumn's kill finds the barn's room free.
    /// </summary>
    /// <remarks>
    /// ⛔ The swollen gate alone left Hollowmere's pig barn at 1,100–1,300 pork all year — under half its room, so only the herdsman
    /// carried it — and the autumn's kill began with less than half the barn to fill: the kill stopped at 9 of 17 even with three
    /// carriers at once.
    /// </remarks>
    public bool LaborersMayCarry(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        return BufferIsSwollen(hut) || SlaughterPartsHeld(hut) > 0;
    }

    /// <summary>
    /// The whole parts of a slaughter barn's room its food fills, at most <c>slaughter_carriers</c> — 0 for any other building. The
    /// food, as <see cref="BufferIsSwollen"/> counts it: the hay laid in is the barn's own and nobody carries it out.
    /// </summary>
    private int SlaughterPartsHeld(Workplace hut)
    {
        if (hut.Kind != JobKind.Herdsman || hut.Store.Capacity <= 0 || AnimalOf(hut) is not { SlaughteredInAutumn: true })
        {
            return 0;
        }

        int parts = Config.SlaughterCarriers;
        return (int)Math.Min(parts, (long)FoodIn(hut.Store) * parts / hut.Store.Capacity);
    }

    /// <summary>
    /// ⭐ The wooded tiles of a barn's pasture (§5.2, pannage). ⛔ <b>Never a walk of the pasture per ask</b> (CLAUDE.md): it is asked
    /// every tick through <see cref="PastureFor"/>, so the count is kept per barn and taken again only when the paint
    /// (<c>Zones.Edits</c>) or the ground (a felling, a sapling grown — <see cref="TerrainGeneration"/>) has moved — the fold's shape
    /// (<see cref="ShearingFold"/>, D1064).
    /// </summary>
    public int WoodedPastureOf(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        if (_woodedPasture is null || _woodedZones != Zones.Edits || _woodedTerrain != _terrainGeneration)
        {
            _woodedPasture = new Dictionary<int, int>();
            _woodedZones = Zones.Edits;
            _woodedTerrain = _terrainGeneration;
        }

        if (!_woodedPasture.TryGetValue(barn.Id, out int wooded))
        {
            IReadOnlyList<int> owned = Zones.WorkGroundOf(barn.Id);
            for (int i = 0; i < owned.Count; i++)
            {
                wooded += Map.TerrainAt(Zones.PositionOf(owned[i])) == Terrain.Forest ? 1 : 0;
            }

            _woodedPasture[barn.Id] = wooded;
            WoodedPasturesCounted++;
        }

        return wooded;
    }

    /// <summary>
    /// ⭐ Whether a good is the farmyard's own (§0 call 8): an animal's <c>meat_good</c> or what it <c>lays</c> — pork, chicken, eggs —
    /// and not <c>Meat</c>, which cattle, sheep and goats give and which was known before any herd. A modder's farmyard good waits too.
    /// </summary>
    public bool IsAFarmyardGood(Goods goods) => IsAFarmyardGoodIn(Config, goods);

    /// <summary><see cref="IsAFarmyardGood"/> asked of a config — at the founding, before the catalogues stand (the orchard's way).</summary>
    private static bool IsAFarmyardGoodIn(Config.SimConfig config, Goods goods)
    {
        if (goods == Goods.Meat)
        {
            return false;
        }

        for (int i = 0; i < config.Animals.Count; i++)
        {
            if (config.Animals[i].MeatGood == goods || config.Animals[i].Lays == goods)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐ The first of a farmyard good had (§5.7): its starting limit — the eggs' 1,000 — held back from the founding and set now, as
    /// the orchard's are set when it is learned (D1236): a limit is state the hash mixes, so a village that never keeps hens mixes no
    /// limit for eggs it can never hold. Only a limit the player has not set already. Asked before the good is recorded as made.
    /// </summary>
    private void FirstOfTheFarmyard(Goods goods)
    {
        if (IsAFarmyardGood(goods) && FoodEverProducedOf(goods) == 0 && StockLimits.For(goods) is null
            && Config.StartingStockLimits.TryGetValue(GoodsCatalog[goods].Name, out int limit))
        {
            StockLimits.Set(goods, limit);
        }
    }

    /// <summary>
    /// ⭐ A limit row's name as this village says it (§5.7): <see cref="GoodsCatalog.LimitRowName"/> with the farmyard's goods left out
    /// until one has been had — <i>"meat and game"</i> for a village without pigs or hens, <i>"meat, game, pork and chicken"</i> once both.
    /// </summary>
    public string LimitRowNameOf(Goods row) => GoodsCatalog.LimitRowName(row, g => !IsAFarmyardGood(g) || KnowsOf(g));

    /// <summary>The first kind that grazes steep ground (§5.5) — the goats — named in the steep refusal; null when none does.</summary>
    internal AnimalRow? AGrazerOfSteepGround()
    {
        for (int i = 0; i < Config.Animals.Count; i++)
        {
            if (Config.Animals[i].GrazesSteep)
            {
                return Config.Animals[i];
            }
        }

        return null;
    }

    /// <summary>The pasture's tiles that feed this barn's kind (§5.2): every painted tile, or a pig's wooded ones alone.</summary>
    public int GrazedTilesOf(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return AnimalOf(barn) is { Grazes: Grazing.Wood } ? WoodedPastureOf(barn) : Zones.WorkGroundTiles(barn.Id);
    }

    /// <summary>
    /// ⭐ The head a barn keeps through winter (§5.3): its pasture's head × <c>kept_over_winter_percent</c>, at least a pair to breed
    /// from — or the whole pasture for a kind nobody slaughters (cattle, sheep, goats).
    /// </summary>
    public int WinterStock(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        int pasture = PastureFor(barn);
        return AnimalOf(barn) is { SlaughteredInAutumn: true } animal
            ? Math.Min(pasture, Math.Max(2, pasture * animal.KeptOverWinterPercent / 100))
            : pasture;
    }

    /// <summary>
    /// ⭐ Whether the autumn's slaughter is owed (§5.3): autumn, a kind killed before winter, and more head than the winter stock — the
    /// herdsman's cull, first in his day as every cull is. ⭐ <b>And on into winter until the stock is reached</b> (D1249, measured on
    /// Joe's Hollowmere posed with pigs): nine pigs' pork fills a barn's buffer, one herdsman carries it off a load at a time, and
    /// autumn ended at 9 of 16 with the hay laid in for 4 — so a slaughter not finished in autumn is finished in winter.
    /// </summary>
    public bool SlaughterIsOwed(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        return Clock.Season is Season.Fall or Season.Winter && AnimalOf(barn) is { SlaughteredInAutumn: true }
            && barn.HerdHead > WinterStock(barn);
    }

    /// <summary>
    /// ⭐ The largest share of the head-days to a birth a known technique takes off (§5.6) — <i>selective breeding</i>'s 25 while
    /// someone living or written down knows it; 0 otherwise. Read off <see cref="KnowledgeStates"/> (<see cref="TrapsKnown"/>'s shape).
    /// </summary>
    public int BirthsSoonerPercent
    {
        get
        {
            int best = 0;
            for (int id = 0; id < TechniquesCatalog.Count; id++)
            {
                if (TechniquesCatalog[id] is { BirthsSoonerPercent: > 0 } row && KnowledgeStates[id] != KnowledgeState.Unknown)
                {
                    best = Math.Max(best, row.BirthsSoonerPercent);
                }
            }

            return best;
        }
    }

    /// <summary>Grazing head-days to a new head of this kind (§5.6): its row's, a known breeding's share fewer, at least one.</summary>
    public int HeadDaysToABirth(AnimalRow animal)
    {
        ArgumentNullException.ThrowIfNull(animal);
        return Math.Max(1, animal.HeadDaysPerBirth * (100 - BirthsSoonerPercent) / 100);
    }

    /// <summary>
    /// ⭐ How many of <paramref name="head"/> lay on this day (§5.4): head <c>h</c> lays on the days where <c>(day + h) % every == 0</c>
    /// — so a flock lays an even share each day and no counter is kept. Pure.
    /// </summary>
    public static int LayingToday(long day, int head, int every)
    {
        if (head <= 0 || every < 1)
        {
            return 0;
        }

        int first = (int)((every - (day % every)) % every);
        return head > first ? ((head - 1 - first) / every) + 1 : 0;
    }

    /// <summary>
    /// ⭐ A spring or summer day's laying at a barn whose kind lays (§5.4) — into its buffer while a herdsman is seated (nobody seated,
    /// nobody gathers them) and only as much as it has room for (nothing is lost from a store; the herdsman clears the buffer).
    /// </summary>
    internal void LayTheDay(Workplace barn, AnimalRow animal)
    {
        if (animal.Lays is not Goods laid || barn.WorkerIds.Count == 0
            || Clock.Season is not (Season.Spring or Season.Summer) || !SomebodyTakesTheLaid(laid))
        {
            return;
        }

        long day = (long)(Tick / (ulong)Config.TicksPerDay);
        int eggs = Math.Min(LayingToday(day, barn.HerdHead, animal.DaysPerLay), barn.Store.FreeSpace);

        // ⭐ A MILK NEVER TAKES THE CULL'S ROOM (the economy review's F6, D1292): the cows are milked while less than an armful of it
        // waits in the barn. On Elderwood with a creamery, 1,246 milk filled a barn the herdsman carries from after the hay (D1044),
        // a full barn made the cull wait (D1184), and the beef went 2,700 → 0 → 0 while the cheese made up half of it. The milk
        // past an armful is the milk nobody had carried yet; the herdsman's day is unchanged.
        if (IsAMilk(laid))
        {
            eggs = Math.Min(eggs, Math.Max(0, Config.CarryCapacity - barn.Store[laid]));
        }

        if (eggs <= 0)
        {
            return;
        }

        barn.Store.Add(laid, eggs);
        if (GoodsCatalog.Edible(laid))
        {
            // ⭐ A milk is not food (7G, `kitchen.md §0` call 1): neither counted as food made nor a first of the farmyard — its limit
            // is the creamery's, set when that is learned.
            FirstOfTheFarmyard(laid);
            RecordFoodProduced(laid, eggs);
        }

        MadeAt(barn, laid, eggs);
    }

    /// <summary>The autumn's slaughter done (§5.3): said once, as the last owed head is killed — the stock kept, and why.</summary>
    private void SayTheSlaughterIsDone(Workplace barn, AnimalRow animal)
    {
        if (Clock.Season is not (Season.Fall or Season.Winter) || !animal.SlaughteredInAutumn || barn.HerdHead != WinterStock(barn))
        {
            return;
        }

        Narrate(animal.Lays is null
            ? $"The {animal.Plural} at {barn.Name} are killed for the winter — {barn.HerdHead} kept to breed from in spring. {Clock.SeasonAndYear()}."
            : $"The {animal.Plural} at {barn.Name} are thinned for the winter — {barn.HerdHead} kept to lay in spring. {Clock.SeasonAndYear()}.");
    }

    /// <summary>
    /// ⭐ What a herdsman of the farmyard is doing (§4) — <i>"at the slaughter at Hollin Barn"</i>, <i>"gathering the eggs at …"</i> — or
    /// null, and the person's card says what it always did (<see cref="Villager.DescribeState"/>).
    /// </summary>
    public string? SayTheFarmyardWork(Villager villager, string? barnName)
    {
        ArgumentNullException.ThrowIfNull(villager);
        if (!villager.Alive || villager.JustAte || FindWorkplace(villager.WorkplaceId) is not { Kind: JobKind.Herdsman } barn
            || AnimalOf(barn) is not AnimalRow animal)
        {
            return null;
        }

        string where = string.IsNullOrEmpty(barnName) ? barn.Name : barnName;
        return villager.State switch
        {
            VillagerState.Culling when Clock.Season is Season.Fall or Season.Winter && animal.SlaughteredInAutumn => $"at the slaughter at {where}",
            VillagerState.TendingTheHerd when animal.Lays is Goods laid && Clock.Season is Season.Spring or Season.Summer
                && SomebodyTakesTheLaid(laid)
                => string.IsNullOrEmpty(animal.LaidWork) ? $"gathering the {GoodsCatalog.NameOf(laid)} at {where}" : $"{animal.LaidWork} at {where}",
            _ => null,
        };
    }
}
