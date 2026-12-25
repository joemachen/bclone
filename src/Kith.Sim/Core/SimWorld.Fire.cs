using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>A building a fire touched, until the builders mend it: burnt down, or scorched where a well was near (W8).</summary>
/// <param name="Site">The tile its rebuild or repair site stands on — what <c>Mend</c> is told when it is done.</param>
/// <param name="AtTick">The tick the fire came — the view draws it burning for that day.</param>
/// <param name="Scorched">Put out by the neighbours with a well near: sooted, a repair raised, nothing lost.</param>
public readonly record struct FireMark(GridPos Site, ulong AtTick, bool Scorched);

/// <summary>
/// ⭐ FIRE — W8 piece 2, build B (`specs/fire-and-blight.md §5.2`; Joe's twelve calls, D1016: <i>"All as recommended"</i>; built
/// D1021). A fire is a lesson in where a hearth stands, never a firefighting minigame: nobody is sent and nothing is clicked. It
/// comes only in a dry year's summer — the summer drought has already told — on a hashed day, at a hashed building that keeps a
/// fire, and never to a village with no builder at work (call 7). A well within drought's reach puts it out and the building is
/// only scorched (call 8); without one it burns down with what is inside, is closed as a ruin is, and the builders raise it again
/// at its full price ahead of all other mending; it leaps once to any building touching it that has no well near, and no further
/// — a one-tile gap is a firebreak (call 9). Stone houses do not burn (call 10). Nobody dies of it: a burnt-out family is taken
/// in by the nearest household with a bed free until its house is raised again (call 11). A burnt library loses its records
/// (call 12).
/// </summary>
/// <remarks>
/// <para>
/// State, saved as optional keys (drought's shape, D1011 — no format bump) and hashed behind its own tag only once it exists:
/// <see cref="FireDoneFor"/>, <see cref="FireMarks"/>, <see cref="TakenIn"/> and a rebuild site's
/// <see cref="ConstructionSite.AfterAFire"/>. Which day and which building are hashes of the seed and the year, never an
/// <c>Rng</c> draw (D18). Derived and never hashed (D335): which hearths are at risk.
/// </para>
/// <para>
/// ⭐ <b>A burnt building is closed by the flag a ruin uses</b> (<c>HomeClosed</c>, <c>Closed</c>), so everything that already
/// refuses a ruin refuses it — and <c>Mend</c> opens it again. Its own stamp is the <see cref="FireMark"/>, which the view draws.
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>The dry year whose summer's fire has come (or was passed over, with no builder at work), or 0.</summary>
    public int FireDoneFor { get; set; }

    /// <summary>The buildings a fire burnt down or scorched, until each is mended.</summary>
    public List<FireMark> FireMarks { get; } = new();

    /// <summary>A burnt-out household's id → the household that took it in, until its own house is raised again (call 11).</summary>
    public SortedDictionary<int, int> TakenIn { get; } = new();

    /// <summary>Whether fire is on for this village (the shipped data's; the fixture's off) — it needs drought's dry years.</summary>
    public bool FireOn => Config.FireInDrySummers && DroughtOn;

    private ulong _builderAskedAt = ulong.MaxValue;
    private bool _builderAtWork;

    /// <summary>Whether anybody works at a builder's hut — fire never comes where nothing could be raised again (call 7).</summary>
    /// <remarks>Asked at most once a tick: the cards and the map ask per building, and the answer moves with the staffing.</remarks>
    public bool ABuilderAtWork()
    {
        if (_builderAskedAt == Tick)
        {
            return _builderAtWork;
        }

        _builderAskedAt = Tick;
        _builderAtWork = false;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace w = Workplaces[i];
            if (w.Kind == JobKind.Builder && !w.IsSite && !w.Closed && w.WorkerIds.Count > 0)
            {
                _builderAtWork = true;
                break;
            }
        }

        return _builderAtWork;
    }

    /// <summary>
    /// Whether the risk is shown — a dry year's spring and summer, the fire not yet come, a builder at work. The map's mark and the
    /// cards' line ask this first.
    /// </summary>
    public bool FireRiskShown =>
        FireOn && DryYearNow && (Clock.Season is Season.Spring or Season.Summer) && FireDoneFor != Clock.Year && ABuilderAtWork();

    // ---------------------------------------------------------------
    //  What could burn (derived — once a fire, or once a standing change for the risk index)
    // ---------------------------------------------------------------

    /// <summary>One building as fire sees it: what it is, where it stands, and where its rebuild goes.</summary>
    private sealed record Burnable(object Ref, BuildingKind Kind, BuildingRecipe Whole, BuildingRow Row, Footprint Footprint,
        Point Position, Angle Facing, string Name)
    {
        public GridPos Site => Position.ToTile();
    }

    /// <summary>
    /// Everything standing that a fire could take — open, its row's <c>burns</c>, no demolition on it — homes, workplaces, stores
    /// and libraries, in that order (the order is the hash's: deterministic, never a dictionary's).
    /// </summary>
    private List<Burnable> WhatCouldBurn()
    {
        var all = new List<Burnable>();
        for (int i = 0; i < Households.Count; i++)
        {
            Household h = Households[i];
            if (h.HasHome && !h.HomeClosed && HomeFootprintOf(h) is Footprint house && HomeRowOf(h) is { Burns: true } row)
            {
                all.Add(new Burnable(h, BuildingKind.Home, BuildingRecipe.For(h.HomeKind, Config), row, house, house.Origin,
                    house.Facing, $"the {h.Name} household's house"));
            }
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace w = Workplaces[i];
            if (!w.Closed && RowOf(w) is { Burns: true } row)
            {
                all.Add(new Burnable(w, (BuildingKind)row.Id, BuildingRecipe.For((BuildingKind)row.Id, Config), row, w.Footprint,
                    w.Position, w.Facing, w.Name));
            }
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding s = StoreBuildings[i];
            if (!s.Closed && RowOf(s) is { Burns: true } row)
            {
                all.Add(new Burnable(s, (BuildingKind)row.Id, BuildingRecipe.For((BuildingKind)row.Id, Config), row, s.Footprint,
                    s.Position, s.Facing, s.Name));
            }
        }

        for (int i = 0; i < Libraries.Count; i++)
        {
            Library l = Libraries[i];
            if (!l.Closed && BuildingsCatalog[l.Kind] is { Burns: true } row)
            {
                all.Add(new Burnable(l, l.Kind, BuildingRecipe.For(l.Kind, Config), row, l.Footprint, l.Position, l.Facing, l.Name));
            }
        }

        all.RemoveAll(b => DemolitionSiteAt(b.Site) is not null);

        // ⭐ A roof that never burns (7H, `materials.md §5.5`, call 7): no fire starts there, none leaps to it, no dry summer marks it.
        // Slate's, not every roof's (§13.1): a tiled building burns as thatch does.
        if (RoofsLaid.Count > 0)
        {
            all.RemoveAll(b => RoofNeverBurnsAt(b.Site, b.Kind));
        }
        return all;
    }

    /// <summary>Whether a well (or the river) is within drought's reach of any tile of it — the neighbours can put it out.</summary>
    private bool WaterNear(Footprint footprint)
    {
        List<GridPos> tiles = footprint.CoveredTiles();
        for (int i = 0; i < tiles.Count; i++)
        {
            if (IsWatered(tiles[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether two buildings touch — wall to wall or corner to corner, no tile between (call 9).</summary>
    private static bool Touch(HashSet<GridPos> ring, Footprint other)
    {
        List<GridPos> tiles = other.CoveredTiles();
        for (int i = 0; i < tiles.Count; i++)
        {
            if (ring.Contains(tiles[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A footprint's tiles and every tile beside them, corners too — what a building touching it would cover.</summary>
    private static HashSet<GridPos> TheRingRound(Footprint footprint)
    {
        var ring = new HashSet<GridPos>();
        foreach (GridPos t in footprint.CoveredTiles())
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    ring.Add(new GridPos(t.X + dx, t.Y + dy));
                }
            }
        }

        return ring;
    }

    // ---------------------------------------------------------------
    //  The risk (§5.2.3): derived, an index rebuilt only when the standing or the ground changes — never hashed (D335)
    // ---------------------------------------------------------------

    private HashSet<GridPos>? _hearthsAtRisk;
    private HashSet<GridPos>? _touchingAHearthAtRisk;
    private int _riskBuiltAt = -1;
    private int _riskTerrainAt = -1;

    private void BuildTheRiskIndexIfStale()
    {
        if (_hearthsAtRisk is not null && _riskBuiltAt == StandingGeneration && _riskTerrainAt == TerrainGeneration)
        {
            return;
        }

        _hearthsAtRisk = new HashSet<GridPos>();
        _touchingAHearthAtRisk = new HashSet<GridPos>();
        List<Burnable> all = WhatCouldBurn();
        for (int i = 0; i < all.Count; i++)
        {
            if (!all[i].Row.KeepsAFire || WaterNear(all[i].Footprint))
            {
                continue;
            }

            _hearthsAtRisk.Add(all[i].Site);
            HashSet<GridPos> ring = TheRingRound(all[i].Footprint);
            for (int j = 0; j < all.Count; j++)
            {
                if (all[j].Site != all[i].Site && Touch(ring, all[j].Footprint) && !WaterNear(all[j].Footprint))
                {
                    _touchingAHearthAtRisk.Add(all[j].Site);
                }
            }
        }

        _riskBuiltAt = StandingGeneration;
        _riskTerrainAt = TerrainGeneration;
    }

    /// <summary>
    /// ⭐ Whether the building whose site is this tile is marked on the map in a dry spring and summer (§5.2.3): it keeps a fire,
    /// it burns, and no well is within reach of it.
    /// </summary>
    public bool FireAtRisk(GridPos site)
    {
        if (!FireRiskShown)
        {
            return false;
        }

        BuildTheRiskIndexIfStale();
        return _hearthsAtRisk!.Contains(site);
    }

    /// <summary>The sites of the hearths marked on the map this dry spring and summer — empty when the risk is not shown.</summary>
    public IReadOnlyCollection<GridPos> HearthsAtRisk
    {
        get
        {
            if (!FireRiskShown)
            {
                return Array.Empty<GridPos>();
            }

            BuildTheRiskIndexIfStale();
            return _hearthsAtRisk!;
        }
    }

    /// <summary>Whether a building that keeps no fire stands touching a hearth at risk, with no well near itself (§5.2.7).</summary>
    public bool FireCouldReach(GridPos site)
    {
        if (!FireRiskShown)
        {
            return false;
        }

        BuildTheRiskIndexIfStale();
        return _touchingAHearthAtRisk!.Contains(site) && !_hearthsAtRisk!.Contains(site);
    }

    /// <summary>
    /// The card's line for a building fire has touched or may touch (§5.2.3), or null. <paramref name="site"/> is its site tile —
    /// a workplace's, a store's or a library's position, a house's footprint origin.
    /// </summary>
    public string? FireLineAt(GridPos site, bool isALibrary = false)
    {
        for (int i = 0; i < FireMarks.Count; i++)
        {
            if (FireMarks[i].Site == site)
            {
                return FireMarks[i].Scorched
                    ? "Scorched by a fire the neighbours put out — the builders will mend it."
                    : "Burnt down in the fire — the builders will raise it again before any other mending.";
            }
        }

        if (FireAtRisk(site))
        {
            return $"No well within {CountWord(Config.DroughtWellReachTiles)} tiles — in this dry summer a spark here would burn it down.";
        }

        return FireCouldReach(site)
            ? isALibrary
                ? "It stands touching a hearth with no well near — in this dry summer a fire there would take its records too."
                : "It stands touching a hearth with no well near — in this dry summer a fire there would take it too."
            : null;
    }

    /// <summary>The site tile the cards and the map key a family's house by — its footprint's origin, as its repair's.</summary>
    public GridPos? FireSiteOf(Household household) => HomeFootprintOf(household)?.Origin.ToTile();

    /// <summary>The sentence the dry year's warning gains while fire is on and a builder is at work (§5.2.3).</summary>
    private string FireWarningSentence() =>
        FireOn && ABuilderAtWork()
            ? $" And the thatch is dry as tinder: a hearth with no well within {CountWord(Config.DroughtWellReachTiles)} tiles could burn this summer."
            : "";

    // ---------------------------------------------------------------
    //  The fire (§5.2.1–§5.2.4) — asked every tick, O(1) until its day
    // ---------------------------------------------------------------

    /// <summary>The day of this summer the fire comes on — a hash of the seed and the year.</summary>
    public int FireDayThisYear => 1 + (int)(NameHash.Mix(Seed, Clock.Year, NameHash.FireSalt, 0) % (ulong)Config.DaysPerSeason);

    /// <summary>
    /// From <c>ClockSystem</c>, every tick with anybody alive: in a dry year's summer, on its hashed day, one fire at a hashed
    /// hearth — unless no builder is at work, when the summer passes with none (call 7).
    /// </summary>
    internal void FireAtTheHour()
    {
        if (!FireOn || FireDoneFor == Clock.Year || Clock.Season != Season.Summer || !DryYearNow || Clock.DayOfSeason < FireDayThisYear)
        {
            return;
        }

        FireDoneFor = Clock.Year;
        if (!ABuilderAtWork())
        {
            if (Logs(LogLevel.Debug))
            {
                Log(LogLevel.Debug, "fire", $"No fire this dry summer: nobody is at work as a builder. {Clock.SeasonAndYear()}.");
            }

            return;
        }

        List<Burnable> all = WhatCouldBurn();
        var hearths = all.Where(b => b.Row.KeepsAFire).ToList();
        if (hearths.Count == 0)
        {
            return;
        }

        Burnable start = hearths[(int)(NameHash.Mix(Seed, Clock.Year, NameHash.FireSalt, 1) % (ulong)hearths.Count)];
        StartAFire(start, all);
    }

    /// <summary>A fire at this building: put out with a well near, else burnt down with whatever touches it and has no well near.</summary>
    internal void StartAFire(GridPos site)
    {
        List<Burnable> all = WhatCouldBurn();
        Burnable start = all.FirstOrDefault(b => b.Site == site)
            ?? throw new ArgumentException($"Nothing that could burn stands at {site}.", nameof(site));
        StartAFire(start, all);
    }

    private void StartAFire(Burnable start, List<Burnable> all)
    {
        if (WaterNear(start.Footprint))
        {
            RaiseARepairIfNoneFor(start.Kind, start.Position, start.Name, start.Facing, start.Whole);
            FireMarks.Add(new FireMark(start.Site, Tick, Scorched: true));
            StandingChanged();
            RaiseMoment(
                "Fire put out",
                $"Sparks caught the thatch of {start.Name}, but the well was near and the neighbours put it out. It is scorched — "
                + $"the builders will mend it. {Clock.SeasonAndYear()}.",
                stops: false,
                LogCategory.Warning,
                new[] { MomentMark.Fire },
                MomentTone.Misfortune);
            return;
        }

        // The one step (call 9): what touches the burning building, never what touches that.
        HashSet<GridPos> ring = TheRingRound(start.Footprint);
        var caught = new List<Burnable>();
        var spared = new List<Burnable>();
        var seen = new HashSet<GridPos> { start.Site };
        for (int i = 0; i < all.Count; i++)
        {
            Burnable b = all[i];
            if (seen.Contains(b.Site) || !Touch(ring, b.Footprint))
            {
                continue;
            }

            seen.Add(b.Site);
            (WaterNear(b.Footprint) ? spared : caught).Add(b);
        }

        var lost = new List<string>();
        BurnDown(start, all, lost);
        NoteAHardYear(HardYearKind.Fire); // the chronicle's (`chronicle.md §5.3`) — a fire put out at a well is not one
        for (int i = 0; i < caught.Count; i++)
        {
            BurnDown(caught[i], all, lost);
        }

        string body = $"Fire at {start.Name}! It burned to the ground"
            + (caught.Count == 0 ? "" : $", and {AndListed(caught.Select(c => c.Name).ToList())} against it caught too")
            + "."
            + (spared.Count == 0 ? "" : $" The well kept {AndListed(spared.Select(c => c.Name).ToList())} from catching.")
            + (lost.Count == 0 ? "" : $" With it went the village's written record of {AndListed(lost)}.")
            + $" The builders will raise {(caught.Count == 0 ? "it" : "them")} again before any other mending. {Clock.SeasonAndYear()}.";
        RaiseMoment("Fire", body, stops: false, LogCategory.Warning, new[] { MomentMark.Fire }, MomentTone.Misfortune);
    }

    /// <summary>
    /// Burn one building down — and anything sharing its site (the market's store and stall): closed as a ruin is, emptied, its
    /// family taken in, its records lost, and its rebuild raised at full price ahead of all mending.
    /// </summary>
    private void BurnDown(Burnable building, List<Burnable> all, List<string> recordsLost)
    {
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Site != building.Site)
            {
                continue;
            }

            switch (all[i].Ref)
            {
                case Household family:
                    Empty(family.Stockpile);
                    family.HomeClosed = true;
                    TakeIn(family);
                    // Whoever this family had taken in needs another roof.
                    foreach (int guest in TakenIn.Where(t => t.Value == family.Id).Select(t => t.Key).ToList())
                    {
                        if (Households.FirstOrDefault(h => h.Id == guest) is Household g)
                        {
                            TakeIn(g);
                        }
                    }

                    break;
                case Workplace workplace:
                    Empty(workplace.Store);
                    workplace.Closed = true;
                    ReleaseWorkers(workplace);
                    workplace.ForgetTheHistory(); // a new building when it is raised again (`building-history.md §2.2`, D1178)
                    ForgetTheMarksAt(workplace); // and the place a technique was first worked out is gone with it (§8.2, D1179)
                    break;
                case StoreBuilding store:
                    Empty(store.Store);
                    store.Closed = true;
                    break;
                case Library library:
                    for (int r = 0; r < library.Records.Count; r++)
                    {
                        recordsLost.Add(TechniquesCatalog[library.Records[r].TechniqueId].Name);
                    }

                    library.Records.Clear();
                    library.Closed = true;
                    break;
            }
        }

        // A repair already on it burns with it — its timber too — and the rebuild takes its place.
        if (RepairSiteAt(building.Site) is Workplace mending)
        {
            RetireWorkplace(mending);
        }

        RaiseTheRebuildAfterAFire(building);
        FireMarks.Add(new FireMark(building.Site, Tick, Scorched: false));
        StandingChanged();
    }

    private void Empty(Stockpile stockpile)
    {
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            int held = stockpile[(Goods)id];
            if (held > 0)
            {
                stockpile.TryTake((Goods)id, held);
            }
        }
    }

    /// <summary>The rebuild of what burnt: a repair site at the building's full price, first in the queue (call 9).</summary>
    private void RaiseTheRebuildAfterAFire(Burnable building)
    {
        BuildingRow? row = BuildingsCatalog[building.Kind];
        Workplaces.Add(new Workplace
        {
            Store = NewStockpile(),
            Id = NextWorkplaceId(),
            Kind = JobKind.Builder,
            Name = $"{building.Name} (being raised again)",
            Position = building.Position,
            Capacity = 0,
            ExtentWidth = row?.ExtentWidth ?? 1,
            ExtentHeight = row?.ExtentHeight ?? 1,
            Facing = building.Facing,
            // 7H (`materials.md` call 6): at what the village can pay today, so a fire never leaves a rebuild waiting on a good nobody makes.
            Construction = new ConstructionSite(PricedForTheVillage(building.Whole))
            {
                Kind = building.Kind,
                Name = building.Name,
                Facing = building.Facing,
                Repairing = true,
                AfterAFire = true,
            },
        });
    }

    // ---------------------------------------------------------------
    //  The family taken in (call 11) — never cold, never hungry, for a fire
    // ---------------------------------------------------------------

    /// <summary>
    /// A burnt-out family goes to the nearest household with a bed free — or, with none anywhere, the nearest, crowded in — and
    /// sleeps under its roof and eats from its larder until its own house is raised again.
    /// </summary>
    private void TakeIn(Household family)
    {
        TakenIn.Remove(family.Id);
        int people = LivingMembersOf(family);
        if (people == 0 || family.HomeTile is not GridPos from)
        {
            return;
        }

        Household? roomy = null, nearest = null;
        long roomyAt = long.MaxValue, nearestAt = long.MaxValue;
        for (int i = 0; i < Households.Count; i++)
        {
            Household h = Households[i];
            if (h.Id == family.Id || !h.HasHome || h.HomeClosed || h.HomeTile is not GridPos at || LivingMembersOf(h) == 0)
            {
                continue;
            }

            long dx = at.X - from.X, dy = at.Y - from.Y;
            long d = (dx * dx) + (dy * dy);
            if (d < nearestAt)
            {
                (nearest, nearestAt) = (h, d);
            }

            int beds = HomeRowOf(h).HouseCapacity;
            if (LivingMembersOf(h) + LodgersAt(h) + people <= beds && d < roomyAt)
            {
                (roomy, roomyAt) = (h, d);
            }
        }

        Household? host = roomy ?? nearest;
        if (host is null)
        {
            return;
        }

        TakenIn[family.Id] = host.Id;
        Narrate(
            $"The {family.Name} household, burnt out of their house, are taken in by the {host.Name} household"
            + (roomy is null ? ", crowded in — no house had a bed free —" : "")
            + $" until theirs is raised again. {Clock.SeasonAndYear()}.", LogCategory.Life);
    }

    /// <summary>Whether a household is lodging with another while its burnt house is raised again.</summary>
    public bool IsTakenIn(Household household) => TakenIn.Count > 0 && TakenIn.ContainsKey(household.Id) && household.HomeClosed;

    /// <summary>
    /// ⭐ The household whose house and larder this family lives from: its own — or, burnt out, the one that took it in (call 11).
    /// Where a villager sleeps, eats and carries food home to.
    /// </summary>
    public Household HouseKeptBy(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        if (TakenIn.Count == 0 || !household.HomeClosed || !TakenIn.TryGetValue(household.Id, out int hostId))
        {
            return household;
        }

        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].Id == hostId)
            {
                return Households[i].HasHome && !Households[i].HomeClosed ? Households[i] : household;
            }
        }

        return household;
    }

    /// <summary>The house and larder a villager lives from (<see cref="HouseKeptBy(Household)"/>).</summary>
    public Household HouseKeptBy(Villager villager) => HouseKeptBy(HouseholdOf(villager));

    /// <summary>The living people a household has taken in — mouths its larder feeds besides its own.</summary>
    public int LodgersAt(Household host)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (TakenIn.Count == 0)
        {
            return 0;
        }

        int lodgers = 0;
        foreach ((int family, int by) in TakenIn)
        {
            if (by == host.Id && Households.FirstOrDefault(h => h.Id == family) is Household f && f.HomeClosed)
            {
                lodgers += LivingMembersOf(f);
            }
        }

        return lodgers;
    }

    /// <summary>A scorched building moved takes the mark with it, as its roof (D1388): left behind, it was never mended off either ground.</summary>
    private void CarryTheFireMark(GridPos from, GridPos to)
    {
        for (int i = 0; i < FireMarks.Count; i++)
        {
            if (FireMarks[i].Site == from)
            {
                FireMarks[i] = FireMarks[i] with { Site = to };
            }
        }
    }

    /// <summary>Mended: whatever fire stamped on this site is gone, and a family taken in goes home (from <c>Mend</c>).</summary>
    private void ClearTheFireAt(GridPos site)
    {
        if (FireMarks.Count == 0 && TakenIn.Count == 0)
        {
            return;
        }

        FireMarks.RemoveAll(m => m.Site == site);
        if (HouseholdAt(site) is Household family && TakenIn.Remove(family.Id))
        {
            Narrate($"The {family.Name} household are back under their own roof. {Clock.SeasonAndYear()}.", LogCategory.Life);
        }
    }

    private static string AndListed(List<string> names) => names.Count switch
    {
        0 => "",
        1 => names[0],
        _ => string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1],
    };
}
