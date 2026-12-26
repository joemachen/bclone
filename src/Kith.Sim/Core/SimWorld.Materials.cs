using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ A roof laid on a building that would burn (7H, `materials.md §5.5`, call 7): its site tile (a workplace's, a store's or a
/// library's position, a house's footprint origin — fire's own key), the kind fire knows it as, and the good it was roofed in.
/// </summary>
public readonly record struct RoofMark(GridPos Site, BuildingKind Kind, Goods Roof);

/// <summary>
/// ⭐ 7H — building materials (`specs/materials.md`; every call decided under Joe's overnight word, his to overrule). <i>"What the
/// village can build follows what it has learned to make, and you can see it on the roofs."</i> Planks from a sawpit, cut stone and
/// slate from a mason's yard, clay from a pit fired in a kiln into bricks and roof tiles. The later buildings are priced in them and
/// wait in the bar until they are made; a building that burns can be re-roofed in slate or tile, and then never does.
/// </summary>
public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  The three latches (§5.2) — state, hashed sparsely, saved only when set
    // ---------------------------------------------------------------

    /// <summary>⭐ Whether the village has learned the sawpit (§0 call 4) — set in <see cref="Felled"/> where the count crosses <c>sawpit_unlock_logs</c>.</summary>
    public bool SawpitLearned { get; internal set; }

    /// <summary>
    /// ⭐ Whether the village has learned the mason's yard (§0 call 4) — set where the stone laid in buildings crosses
    /// <c>masons_yard_unlock_stone</c> (D1266; a quarry standing into a spring until then).
    /// </summary>
    public bool MasonsYardLearned { get; internal set; }

    /// <summary>
    /// ⭐ Whether the village has learned the kiln and the clay pit (§0 call 4) — set where the bread ever baked crosses
    /// <c>kiln_unlock_bread</c> (<see cref="Batched"/>): the clay at the oven's mouth baked hard.
    /// </summary>
    public bool KilnLearned { get; internal set; }

    /// <summary>The materials' four trades, in hiring order — the ones whose goods' starting limits wait on their latches (§0 call 11).</summary>
    private static readonly JobKind[] MaterialsTrades = { JobKind.Sawyer, JobKind.Mason, JobKind.ClayDigger, JobKind.Potter };

    /// <summary>Whether a good is made by one of the materials' trades — its starting limit held back from the founding. Asked of a config.</summary>
    internal static bool WaitsOnTheMaterialsIn(Config.SimConfig config, Goods goods)
    {
        for (int i = 0; i < config.BatchRows.Count; i++)
        {
            BatchRow row = config.BatchRows[i];
            if (Array.IndexOf(MaterialsTrades, row.Trade) >= 0 && (row.Output == goods || row.OrOutput == goods))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The starting limits of what <paramref name="trades"/> make — set the day they are learned, never over the player's own.</summary>
    private void SetTheMaterialsStartingLimits(params JobKind[] trades)
    {
        for (int t = 0; t < trades.Length; t++)
        {
            if (Batches.For(trades[t]) is not BatchRow row)
            {
                continue;
            }

            SetAStartingLimit(row.Output);
            if (row.OrOutput is Goods other)
            {
                SetAStartingLimit(other);
            }
        }

        void SetAStartingLimit(Goods goods)
        {
            if (StockLimits.For(goods) is null && Config.StartingStockLimits.TryGetValue(GoodsCatalog.NameOf(goods), out int limit))
            {
                StockLimits.Set(goods, limit);
            }
        }
    }

    /// <summary>Logs have come off a tree (<see cref="Felled"/>): the sawpit learned where the count crosses — once in a village's life.</summary>
    private void TheSawpitIsLearnedIfDue()
    {
        if (SawpitLearned || LogsEverFelled < Config.SawpitUnlockLogs)
        {
            return;
        }

        SawpitLearned = true;
        SetTheMaterialsStartingLimits(JobKind.Sawyer);
        LearnedByDoing(
            "A log sawn into boards",
            $"The village has felled {LogsEverFelled.Grouped()} logs, and somebody has dug a pit and set a log over it to saw into boards. "
            + "Build a sawpit, and its sawyers saw logs into planks — what a church is framed in. "
            + $"{Clock.SeasonAndYear()}.");
    }

    /// <summary>
    /// ⭐ Stone has been laid in a building that now stands (<see cref="Complete"/>): counted, and the mason's yard learned where the
    /// count crosses <c>masons_yard_unlock_stone</c> (D1266, Joe: <i>"All five, as recommended"</i>).
    /// </summary>
    private void StoneWasLaid(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        StoneEverLaid += amount;
        TheMasonsYardIsLearnedIfDue();
    }

    /// <summary>
    /// The mason's yard learned if the stone laid in buildings has crossed <c>masons_yard_unlock_stone</c> — asked where the count
    /// moves, and on a spring's first day (<c>CropSystem</c>) for an older save whose back-filled count already stood past it (D1266).
    /// ⚠️ Until D1266 a quarry standing into a spring taught it: Ravenscar learned it at Year 34 with 30 stone laid that year, and its
    /// masons dressed 200 of the 225 quarried while its cottage waited for stone (`ravenscar-builders-mason.md`).
    /// </summary>
    internal void TheMasonsYardIsLearnedIfDue()
    {
        if (MasonsYardLearned || StoneEverLaid < Config.MasonsYardUnlockStone)
        {
            return;
        }

        MasonsYardLearned = true;
        SetTheMaterialsStartingLimits(JobKind.Mason);
        LearnedByDoing(
            "Stone dressed true",
            $"The village has built with {StoneEverLaid.Grouped()} stone, and somebody has squared a block with a chisel and split a "
            + "slate along its bed. Build a mason's yard, and its masons dress stone into cut stone, or split it into slate for roofs "
            + $"that never burn. {Clock.SeasonAndYear()}.");
    }

    /// <summary>
    /// ⭐ The stone in every building standing, by its row — stone, cut stone, slate, bricks and roof tiles, for what stood in for
    /// each was stone (`until_made`) — what an older save's <see cref="StoneEverLaid"/> is back-filled from (D1266). The gifts are free
    /// (D1223): the town hall and the fountain are not counted, nor the great library.
    /// </summary>
    public int StoneInTheBuildingsStanding()
    {
        int laid = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (!Workplaces[i].IsSite && BuildingKindOf(Workplaces[i]) is BuildingKind kind)
            {
                laid += StoneInTheRowOf(kind);
            }
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (BuildingKindOf(StoreBuildings[i]) is BuildingKind kind)
            {
                laid += StoneInTheRowOf(kind);
            }
        }

        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].HasHome)
            {
                laid += StoneInTheRowOf(Households[i].HomeKind);
            }
        }

        laid += Wells.Count * StoneInTheRowOf(BuildingKind.Well);
        for (int i = 0; i < Libraries.Count; i++)
        {
            if (Libraries[i].Kind != BuildingKind.GreatLibrary)
            {
                laid += StoneInTheRowOf(Libraries[i].Kind);
            }
        }

        return laid;
    }

    private int StoneInTheRowOf(BuildingKind kind)
    {
        if (BuildingsCatalog[kind] is null)
        {
            return 0;
        }

        BuildingRecipe row = BuildingRecipe.For(kind, Config);
        return row.Of(Goods.Stone) + row.Of(Goods.CutStone) + row.Of(Goods.Slate) + row.Of(Goods.Bricks) + row.Of(Goods.RoofTiles);
    }

    /// <summary>Bread has come out of an oven (<see cref="Batched"/>): the kiln and the clay pit learned where the count crosses.</summary>
    private void TheKilnIsLearnedIfDue()
    {
        if (KilnLearned || BreadEverBaked < Config.KilnUnlockBread)
        {
            return;
        }

        KilnLearned = true;
        SetTheMaterialsStartingLimits(JobKind.ClayDigger, JobKind.Potter);
        LearnedByDoing(
            "Clay baked hard",
            $"The ovens have baked {BreadEverBaked.Grouped()} bread, and somebody has seen the clay at an oven's mouth bake as hard as "
            + "stone. Dig a clay pit on the bank and build a kiln, and the potters fire the clay into bricks for a hearth that saves "
            + $"firewood, or into roof tiles that wear for years. {Clock.SeasonAndYear()}.");
    }

    /// <summary>Why a sawpit cannot be marked yet (§5.2), with the count and the knob.</summary>
    private string WhyNoSawpitYet() =>
        $"Nobody here saws timber yet — the village has felled {LogsEverFelled.Grouped()} of the {Config.SawpitUnlockLogs.Grouped()} "
        + "logs it takes to learn.";

    /// <summary>Why a mason's yard cannot be marked yet (§5.2), with the count and the knob (D1266).</summary>
    private string WhyNoMasonsYardYet() =>
        $"Nobody here dresses stone yet — the village has built with {StoneEverLaid.Grouped()} of the "
        + $"{Config.MasonsYardUnlockStone.Grouped()} stone it takes to learn.";

    /// <summary>Why a kiln or a clay pit cannot be marked yet (§5.2), with the count and the knob.</summary>
    private string WhyNoKilnYet() =>
        $"Nobody here fires clay yet — the ovens have baked {BreadEverBaked.Grouped()} of the {Config.KilnUnlockBread.Grouped()} bread it "
        + "takes to learn.";

    // ---------------------------------------------------------------
    //  The two-good workshops (§5.3, call 3)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The batch a mason's yard or a kiln makes now: its row's second good (<see cref="BatchRow.OrOutput"/>) when the village holds
    /// fewer of it than of the first and it is under its limit — or when the first is at its limit. Null keeps the row's own. Asked per
    /// batch, so a hut moves to the other good as soon as the counts cross; ties go to the row's own.
    /// </summary>
    private Batch? OtherOutputBatch(BatchRow row, Batch own)
    {
        if (row.OrOutput is not Goods other || other == own.Output || LimitIsMet(other))
        {
            return null;
        }

        return LimitIsMet(own.Output) || HeldAgainstItsLimit(other) < HeldAgainstItsLimit(own.Output)
            ? own with { Output = other, OneOf = Worded(row.OneOf, other) }
            : null;
    }

    /// <summary>
    /// The card's line for a hut that makes two goods (§4): which it is making and why — or null for any other hut.
    /// </summary>
    public string? WhichOfItsTwo(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        if (hut.IsSite || Batches.For(hut.Kind) is not { OrOutput: Goods other } row || BatchAt(hut) is not Batch batch)
        {
            return null;
        }

        Goods first = row.Output;
        Goods making = batch.Output;
        Goods not = making == first ? other : first;
        string why = LimitIsMet(not)
            ? $"the village has all the {GoodsCatalog.NameOf(not)} you asked it to keep"
            : making == first && HeldAgainstItsLimit(other) == HeldAgainstItsLimit(first)
                ? $"the village holds as much of it as of {GoodsCatalog.NameOf(not)}"
                : $"the village holds fewer of it than of {GoodsCatalog.NameOf(not)}";
        return $"Making {GoodsCatalog.NameOf(making)} — {why}. It makes whichever of the two the village has fewer of.";
    }

    // ---------------------------------------------------------------
    //  What the village can build follows what it makes (§5.4, calls 5–6)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Why a building cannot be marked because the village does not make what it is built of (call 6) — the first such material of
    /// its row, said with its maker's own reason — or null. One rule read off the recipe, so a modder's building priced in planks waits on
    /// the sawpit with no line of code.
    /// </summary>
    private string? WhyTheMaterialsAreNotMade(BuildingKind kind)
    {
        // ⛔ A modder's rows could price a maker in its own good, round a loop: each step asks the next maker's materials, so a loop
        // would never end. Past a depth no shipped chain reaches (the kiln's is two), the material is taken as made.
        if (BuildingsCatalog[kind] is not BuildingRow row || _materialsAsked > 8)
        {
            return null;
        }

        _materialsAsked++;
        try
        {
            return WhyAMaterialIsNotMade(kind, row);
        }
        finally
        {
            _materialsAsked--;
        }
    }

    private int _materialsAsked;

    private string? WhyAMaterialIsNotMade(BuildingKind kind, BuildingRow row)
    {
        for (int i = 0; i < row.Materials.Count; i++)
        {
            Goods good = row.Materials[i].Goods;
            if (KnowsOf(good))
            {
                continue;
            }

            string name = GoodsCatalog.NameOf(good);
            string building = BuildingsCatalog.NameOf(kind);
            return MakerOf(good) is BuildingKind maker && maker != kind && WhyNotYet(maker) is string makers
                ? $"The {building} is built of {name}, and nobody here makes it yet. {makers}"
                : $"The {building} is built of {name}, and nobody here makes it yet.";
        }

        return null;
    }

    /// <summary>Whether a finished workshop stands whose batch makes this good — its row's own output or its second (call 6).</summary>
    private bool AMakerStands(Goods goods)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace w = Workplaces[i];
            if (!w.IsSite && !w.Closed && Batches.For(w.Kind) is BatchRow row && (row.Output == goods || row.OrOutput == goods))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The building whose batch trade makes a good — its row's own output or its second — or null.</summary>
    private BuildingKind? MakerOf(Goods goods)
    {
        for (int i = 0; i < Batches.Rows.Count; i++)
        {
            BatchRow row = Batches.Rows[i];
            if ((row.Output == goods || row.OrOutput == goods) && JobsCatalog.WorksAt(row.Trade) is BuildingKind maker)
            {
                return maker;
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ A recipe as the village can pay it today (call 6): each material no standing workshop makes swapped for that good's raw
    /// stand-in (<see cref="GoodRow.UntilMade"/>: planks are logs, cut stone, bricks and slate are stone), summed where the raw good is
    /// already in it. The net under every site the village raises by itself — a home, a house's rebuild, a fire's rebuild, a chapel's
    /// church — so none can wait on a good nobody makes. Unchanged when a maker of every material stands: 7H's prices, the old prices
    /// before it.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>A maker STANDING, never the good known</b> (found building the tests, D1255): the mason's yard is learned by itself the
    /// first spring a quarry stands, so "known" priced every house rebuild in cut stone the day after — in a village with no mason's
    /// yard, and nobody to build one but the player. ⚠️ A site keeps the price it was raised at: a maker pulled down after leaves its
    /// sites waiting for the player to raise another (said in `materials.md §9`).
    /// </remarks>
    public BuildingRecipe PricedForTheVillage(BuildingRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        bool swaps = false;
        for (int i = 0; i < recipe.Materials.Count && !swaps; i++)
        {
            swaps = GoodsCatalog[recipe.Materials[i].Goods].UntilMade is not null && !AMakerStands(recipe.Materials[i].Goods);
        }

        if (!swaps)
        {
            return recipe;
        }

        var paid = new SortedDictionary<Goods, int>();
        for (int i = 0; i < recipe.Materials.Count; i++)
        {
            MaterialCost m = recipe.Materials[i];
            Goods good = GoodsCatalog[m.Goods].UntilMade is Goods raw && !AMakerStands(m.Goods) ? raw : m.Goods;
            paid[good] = (paid.TryGetValue(good, out int already) ? already : 0) + m.Amount;
        }

        return new BuildingRecipe(recipe.WorkTicks, paid.Select(p => new MaterialCost(p.Key, p.Value)).ToArray());
    }

    // ---------------------------------------------------------------
    //  The roof (§5.5, call 7)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Every building re-roofed, in the order they were roofed (the hash's order) — what each roof does is its good's (§13.1): slate's
    /// never burns (fire leaves the building out), tiles' wear slowly. Forgotten when the building comes down.
    /// </summary>
    public List<RoofMark> RoofsLaid { get; } = new();

    /// <summary>The good the building on <paramref name="site"/> was re-roofed in, or null — its kind as fire knows it (a house is a home).</summary>
    public Goods? RoofAt(GridPos site, BuildingKind kind)
    {
        for (int i = 0; i < RoofsLaid.Count; i++)
        {
            if (RoofsLaid[i].Site == site && RoofsLaid[i].Kind == kind)
            {
                return RoofsLaid[i].Roof;
            }
        }

        return null;
    }

    /// <summary>Whether the building on <paramref name="site"/> is roofed in a good that never burns (§13.1) — slate.</summary>
    public bool RoofNeverBurnsAt(GridPos site, BuildingKind kind) =>
        RoofsLaid.Count > 0 && RoofAt(site, kind) is Goods roof && GoodsCatalog[roof].RoofNeverBurns;

    /// <summary>
    /// What the roof on <paramref name="site"/> spares the building's wear (§13.1): its good's <c>roof_lasts_percent</c>, or 100 — no
    /// roof laid, or one that only never burns. Read by every condition of a building a roof can be laid on.
    /// </summary>
    public int RoofLastsAt(GridPos site, BuildingKind kind) =>
        RoofsLaid.Count > 0 && RoofAt(site, kind) is Goods roof ? Math.Max(100, GoodsCatalog[roof].RoofLastsPercent) : 100;

    /// <summary>What a roof of this good does, in the card's words (§13.1) — the end of its sentence.</summary>
    public string WhatTheRoofDoes(Goods roof) => GoodsCatalog[roof] switch
    {
        { RoofNeverBurns: true, RoofLastsPercent: > 100 } row => $"it will never burn, and it wears {LastsWords(row.RoofLastsPercent)}",
        { RoofNeverBurns: true } => "it will never burn",
        { RoofLastsPercent: > 100 } row => $"it wears {LastsWords(row.RoofLastsPercent)}, but it would burn in a dry summer",
        _ => "it would burn in a dry summer",
    };

    /// <summary>"a third as fast" for 300, "half as fast" for 200 — else "N% as fast".</summary>
    private static string LastsWords(int lastsPercent) => lastsPercent switch
    {
        200 => "half as fast",
        300 => "a third as fast",
        400 => "a quarter as fast",
        _ => $"{10000 / lastsPercent}% as fast",
    };

    /// <summary>Whatever roof was laid on <paramref name="site"/> is gone with the building (a demolition, a pull-down).</summary>
    internal void ForgetTheRoofAt(GridPos site)
    {
        if (RoofsLaid.Count > 0 && RoofsLaid.RemoveAll(r => r.Site == site) > 0)
        {
            StandingChanged();
        }
    }

    /// <summary>
    /// A building moved (`SimWorld.Raising`'s relocation) keeps its roof (7H): the same building, as its name, stores and records are.
    /// ⚠️ Without this the roof stayed behind on the old tile, the moved building thatched again, and the next building of its kind
    /// raised on the old tile came roofed for nothing.
    /// </summary>
    internal void CarryTheRoof(GridPos from, GridPos to)
    {
        for (int i = 0; i < RoofsLaid.Count; i++)
        {
            if (RoofsLaid[i].Site == from)
            {
                RoofsLaid[i] = RoofsLaid[i] with { Site = to };
                StandingChanged();
            }
        }
    }

    /// <summary>The re-roofing standing on a site, or null.</summary>
    public Workplace? ReroofingAt(GridPos site)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is { RoofsIn: not null } && Workplaces[i].Tile == site)
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Whether the village makes a good a roof is laid in (slate, roof tiles) — a standing, open workshop that makes it (call 7: <i>"once
    /// the village makes slate or roof tiles"</i>) — when a card first offers a roof.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Made, never only known</b> (found by the measure, D1255): offered the day the mason's yard was learned, a roof could be asked
    /// for slate nobody makes, and its site — a repair's shape — stood waiting while the house wore on.
    /// </remarks>
    public bool KnowsOfARoof()
    {
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (GoodsCatalog[id] is { Roof: true } && AMakerStands((Goods)id))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>What re-roofing the building on <paramref name="site"/> would cost — zero when nothing there could burn.</summary>
    public int ReroofCostAt(GridPos site, BuildingKind kind) =>
        BuildingThatCouldBurnAt(site, kind) is (Footprint footprint, _, _, _) ? ReroofCost(footprint) : 0;

    /// <summary>What a re-roofing costs on a building of this footprint: <c>reroof_per_tile</c> a tile.</summary>
    public int ReroofCost(Footprint footprint) => Config.ReroofPerTile * footprint.Width * footprint.Height;

    /// <summary>
    /// The goods the building on <paramref name="site"/> may be roofed in now, in id order — empty when it may not: it does not burn,
    /// something else is being done to it (a repair, a rebuild, a demolition, a fire's mending), or the village makes no roof good yet.
    /// A roofed building is offered the other roofs, never its own again (§13.1: tiles to slate to stop the fire, slate to tiles to slow
    /// the wear). <paramref name="kind"/> is the kind fire knows it as (a house is a home).
    /// </summary>
    public IReadOnlyList<Goods> RoofingFor(GridPos site, BuildingKind kind)
    {
        if (BuildingThatCouldBurnAt(site, kind) is null || RepairSiteAt(site) is not null
            || DemolitionSiteAt(site) is not null || ChurchRebuildOn(site) is not null || HouseRebuildOn(site)
            || FireMarkAt(site))
        {
            return Array.Empty<Goods>();
        }

        Goods? laid = RoofAt(site, kind);
        var roofs = new List<Goods>();
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (GoodsCatalog[id] is { Roof: true } && (Goods)id != laid && AMakerStands((Goods)id)) // made, not only known (see KnowsOfARoof)
            {
                roofs.Add((Goods)id);
            }
        }

        return roofs;
    }

    /// <summary>
    /// ⭐ Re-roof the building on <paramref name="site"/> in <paramref name="roof"/> (a player input on its card): a repair-shaped site on
    /// it, <see cref="ReroofCost"/> of the good and <c>reroof_work_ticks</c> of work, worked by the builders as a repair is. Done, the roof
    /// is laid and the building mended. Refused in words when <see cref="RoofingFor"/> does not offer that good.
    /// </summary>
    public PlacementVerdict Reroof(GridPos site, BuildingKind kind, Goods roof)
    {
        ChangedOutsideTheTick();
        if (!RoofingFor(site, kind).Contains(roof) || BuildingThatCouldBurnAt(site, kind) is not (Footprint footprint, Point position, Angle facing, string name))
        {
            return PlacementVerdict.No("That roof cannot be laid there now.");
        }

        BuildingRow? row = BuildingsCatalog[kind];
        StandingChanged();
        Workplaces.Add(new Workplace
        {
            Store = NewStockpile(),
            Id = NextWorkplaceId(),
            Kind = JobKind.Builder,
            Name = $"{name} (being roofed in {GoodsCatalog.NameOf(roof)})",
            Position = position,
            Capacity = 0,
            ExtentWidth = row?.ExtentWidth ?? 1,
            ExtentHeight = row?.ExtentHeight ?? 1,
            Facing = facing,
            Construction = new ConstructionSite(new BuildingRecipe(Config.ReroofWorkTicks, new MaterialCost(roof, ReroofCost(footprint))))
            {
                Kind = kind,
                Name = name,
                Facing = facing,
                Repairing = true,
                RoofsIn = roof,
            },
        });
        Narrate($"{Capitalised(name)} is to be roofed in {GoodsCatalog.NameOf(roof)} — once it is, {WhatTheRoofDoes(roof)}. "
            + $"{Clock.SeasonAndYear()}.", LogCategory.Building);
        return PlacementVerdict.Fine;
    }

    /// <summary>A re-roofing finished (<c>Complete</c>, a repair's finish): the roof is laid, doing what its good does (§13.1).</summary>
    private void LayTheRoof(GridPos site, ConstructionSite plan)
    {
        if (plan.RoofsIn is not Goods roof)
        {
            return;
        }

        RoofsLaid.RemoveAll(r => r.Site == site && r.Kind == plan.Kind);
        RoofsLaid.Add(new RoofMark(site, plan.Kind, roof));
        StandingChanged();
        Narrate($"{Capitalised(plan.Name)} is roofed in {GoodsCatalog.NameOf(roof)} now — {WhatTheRoofDoes(roof)}. {Clock.SeasonAndYear()}.",
            LogCategory.Building);
    }

    /// <summary>The card's line for a building fire could take (§4), or null for one that never burns.</summary>
    public string? RoofLineAt(GridPos site, BuildingKind kind)
    {
        if (ReroofingAt(site) is { Construction.RoofsIn: Goods coming })
        {
            return $"Being roofed in {GoodsCatalog.NameOf(coming)} — once it is, {WhatTheRoofDoes(coming)}.";
        }

        if (RoofAt(site, kind) is Goods roof)
        {
            return $"Roofed in {GoodsCatalog.NameOf(roof)} — {WhatTheRoofDoes(roof)}.";
        }

        return BuildingThatCouldBurnAt(site, kind) is null ? null : "Thatched — it would burn in a dry summer.";
    }

    /// <summary>Whether fire has stamped this site (burnt or scorched) — the rebuild or the mending comes before any roof.</summary>
    private bool FireMarkAt(GridPos site)
    {
        for (int i = 0; i < FireMarks.Count; i++)
        {
            if (FireMarks[i].Site == site)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a house's rebuild stands on this site.</summary>
    private bool HouseRebuildOn(GridPos site)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is { RebuildsHome: true } && Workplaces[i].Tile == site)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The standing building on <paramref name="site"/> of <paramref name="kind"/> whose row burns — its footprint, position, facing and
    /// name — or null. Fire's own reading (<see cref="WhatCouldBurn"/>), asked of one site.
    /// </summary>
    private (Footprint Footprint, Point Position, Angle Facing, string Name)? BuildingThatCouldBurnAt(GridPos site, BuildingKind kind)
    {
        if (kind == BuildingKind.Home)
        {
            return HouseholdAt(site) is Household h && h.HasHome && HomeFootprintOf(h) is Footprint house
                && house.Origin.ToTile() == site && HomeRowOf(h) is { Burns: true }
                ? (house, house.Origin, house.Facing, $"the {h.Name} household's house")
                : null;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace w = Workplaces[i];
            if (!w.IsSite && w.Tile == site && RowOf(w) is { Burns: true } row && (BuildingKind)row.Id == kind)
            {
                return (w.Footprint, w.Position, w.Facing, w.Name);
            }
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding s = StoreBuildings[i];
            if (s.Position.ToTile() == site && RowOf(s) is { Burns: true } row && (BuildingKind)row.Id == kind)
            {
                return (s.Footprint, s.Position, s.Facing, s.Name);
            }
        }

        for (int i = 0; i < Libraries.Count; i++)
        {
            Library l = Libraries[i];
            if (l.Position.ToTile() == site && l.Kind == kind && BuildingsCatalog[l.Kind] is { Burns: true })
            {
                return (l.Footprint, l.Position, l.Facing, l.Name);
            }
        }

        return null;
    }
}
