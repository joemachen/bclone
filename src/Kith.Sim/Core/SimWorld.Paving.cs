using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <remarks>
/// ⭐ W9, PAVING (`specs/paving.md`, `DESIGN.md §2.6`): the player's half of desire paths. The village wears its paths in; the
/// player stakes out a worn one with the paving brush, gravel or cobble; once a day the stakes no site has taken are gathered
/// into stretches of up to <c>paving_tiles_per_site</c>, each a builders' site in among its tiles that its stone is hauled to
/// (Joe, A337); each tile turns to stone as its share of the work is done; a laid tile costs what it is made of to cross
/// (<c>TravelCostField.WearCostToEnter</c>) and never fades, while its wear goes on counting beneath (S6).
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>
    /// ⭐ Whether the village can lay gravel — while a quarry stands (Joe, A336: <i>"gravel unlocked once a quarry exists"</i>):
    /// its chippings are the gravel. Read off the standing quarries, so it is no new state — no hash, no save, and an old save
    /// with a quarry can gravel at once. ⚠️ Assumed overnight (`paving.md §6` A2): a quarry pulled down takes gravel with it.
    /// </summary>
    public bool GravelKnown => AQuarryStands();

    /// <summary>
    /// ⭐ Whether the village can set cobbles — while it knows <i>setting cobbles</i>, worked out by a master builder of its own
    /// and kept while one lives, or for good once a library has it written down (D1210, `paving.md §11.3`; Joe's <i>"Yes, library
    /// keeps it"</i>). Until D1210 this was a living master builder alone (A336). Read off <see cref="KnowledgeStates"/>, so it is
    /// no new state — the gate, Lore and Records ask one thing.
    /// </summary>
    public bool CobbleKnown => KnowsTheTechniqueFor(BuildingKind.CobbledRoad);

    /// <summary>The technique that unlocks this building (<see cref="TechniqueRow.Unlocks"/>), or null — at most one does.</summary>
    public TechniqueRow? TechniqueFor(BuildingKind kind)
    {
        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            if (TechniquesCatalog[id] is { } row && row.Unlocks == kind)
            {
                return row;
            }
        }

        return null;
    }

    /// <summary>Whether the village knows the technique this building waits on — known or written down; false where none does.</summary>
    public bool KnowsTheTechniqueFor(BuildingKind kind) =>
        TechniqueFor(kind) is { } row && KnowledgeStates[row.Id] != KnowledgeState.Unknown;

    /// <summary>
    /// ⭐ <i>What's here</i>'s sentence for a road on this tile (D1162, Joe's Willowdale note 2) — laid, or staked to be — or null where
    /// there is neither. A laid tile is its road, never the packed trail its wear beneath still counts (S6): the view leaves the
    /// trail line off where this names a laid road. A sentence about a tile the sim's state changes belongs to the sim (D1096).
    /// </summary>
    public string? SayTheRoad(GridPos tile)
    {
        string gravel = BuildingsCatalog.NameOf(BuildingKind.GravelRoad);
        string cobble = BuildingsCatalog.NameOf(BuildingKind.CobbledRoad);
        string? road = Paths.PavedAt(tile) switch
        {
            PathWear.Gravel => $"{WithArticleFirst(gravel)} — the quarry's chippings, laid and rolled: quicker underfoot than any trail, and it never grows back.",
            PathWear.Cobble => $"{WithArticleFirst(cobble)} — set stone, the quickest going in the valley, and it never grows back.",
            _ => null,
        };

        byte staked = Paths.StakedAt(tile);
        if (staked == 0)
        {
            return road;
        }

        string what = staked == PathWear.Cobble ? cobble : gravel;
        string who = Paths.StakeIsClaimed(tile) ? "the builders have it in hand" : "waiting for the builders";
        return road is null ? $"Staked out for {WithArticle(what)} — {who}." : $"{road} Staked to be {what} over it — {who}.";
    }

    /// <summary>Why this road may not be staked yet — or null. Read by <see cref="WhyNotYet"/>.</summary>
    private string? WhyNoRoadYet(BuildingKind kind) => kind switch
    {
        BuildingKind.GravelRoad when !GravelKnown =>
            "Nobody here lays gravel yet — it comes with a quarry's chippings, once a quarry stands.",
        BuildingKind.CobbledRoad when !CobbleKnown =>
            "Nobody here can set cobbles — a master builder works it out, and none living knows it and no library has it written down.",
        _ => null,
    };

    /// <summary>The road a grade is laid as.</summary>
    internal static BuildingKind RoadOf(byte grade) => grade == PathWear.Cobble ? BuildingKind.CobbledRoad : BuildingKind.GravelRoad;

    /// <summary>A site laying a stretch of road (W9) — no shape on the ground, no door, no clearing to wait on.</summary>
    internal static bool IsAPavingSite(Workplace workplace) => workplace.Construction is { PavesTiles: not null };

    /// <summary>
    /// ⭐ The paving brush, one tile (`paving.md §4.4`): stake <paramref name="road"/> out here — a worn path only, never placed
    /// blind (§2.6's thesis). Refused with the reason; a drag over mixed ground skips what it cannot take.
    /// </summary>
    public PlacementVerdict PaintPaving(GridPos tile, BuildingKind road)
    {
        PlacementVerdict may = CanPaintPaving(tile, road);
        byte grade = (byte)BuildingsCatalog[road]!.Paves;
        if (may.Allowed && Paths.StakedAt(tile) != grade)
        {
            Paths.Stake(tile, grade);
        }

        return may;
    }

    /// <summary>What the paving brush would say of this tile, staking nothing — the brush's preview asks it under the cursor.</summary>
    public PlacementVerdict CanPaintPaving(GridPos tile, BuildingKind road)
    {
        if (BuildingsCatalog[road] is not { Paves: > 0 } row)
        {
            throw new ArgumentOutOfRangeException(nameof(road), road, "That is not a road.");
        }

        if (WhyNotYet(road) is string notYet)
        {
            return PlacementVerdict.No(notYet);
        }

        if (WhyNotPaved(tile, (byte)row.Paves) is string why)
        {
            return PlacementVerdict.No(why);
        }

        if (Paths.StakedAt(tile) != row.Paves && Paths.StakeIsClaimed(tile))
        {
            return PlacementVerdict.No("A stretch is being laid there already — take its stakes up first.");
        }

        return PlacementVerdict.Fine;
    }

    /// <summary>Why <paramref name="grade"/> may not be staked on this tile — or null. The ground's half of the brush's rule.</summary>
    public string? WhyNotPaved(GridPos tile, byte grade)
    {
        if (!Map.Contains(tile))
        {
            return "That is outside the valley.";
        }

        if (Paths.PavedAt(tile) >= grade)
        {
            return Paths.PavedAt(tile) == PathWear.Cobble ? "That is cobbled already." : "That is gravelled already.";
        }

        if (Map.TerrainAt(tile) != Terrain.Grass || IsFarmGround(tile))
        {
            return "Only a worn path on open ground is paved — not a field, a wood, rock or water.";
        }

        if (SomethingStandsAt(tile) || BridgeLandsOn(tile))
        {
            return "Something stands there.";
        }

        // ⭐ THE PLAYER PAVES WHAT THE VILLAGE ALREADY PROVED MATTERS (§2.6): a worn or packed path, or a road laid already.
        if (Paths.PavedAt(tile) == 0 && Paths.ClassAt(tile) == 0)
        {
            return "Only a worn path is paved — the village has not walked here enough to wear one.";
        }

        return null;
    }

    /// <summary>
    /// The paving brush's take-back, one tile: a stake no site has taken comes up; one a site has taken calls that whole
    /// stretch off — what was delivered for its unlaid tiles comes back, and its laid tiles stay.
    /// </summary>
    public void ErasePaving(GridPos tile)
    {
        if (Paths.StakedAt(tile) == 0)
        {
            return;
        }

        ChangedOutsideTheTick();
        if (Paths.StakeIsClaimed(tile) && PavingSiteOver(tile) is Workplace site)
        {
            CancelConstruction(site);
            return;
        }

        Paths.Unstake(tile);
    }

    /// <summary>
    /// ⭐ <i>Take up road</i>, one tile (S7, `paving.md §4.6`): the stone comes up at once and <c>demolition_returns_percent</c>
    /// of it goes back to store; the tile is the worn track its own wear says, and the routes are told today. A stake there
    /// comes up too.
    /// </summary>
    public PlacementVerdict LiftPaving(GridPos tile)
    {
        byte laid = Paths.PavedAt(tile);
        if (laid == 0)
        {
            if (Paths.StakedAt(tile) != 0)
            {
                ErasePaving(tile);
                return PlacementVerdict.Fine;
            }

            return PlacementVerdict.No("No road is laid there.");
        }

        ChangedOutsideTheTick();
        Paths.Unpave(tile);
        Paths.HandPavingToTheRoutes();
        string back = ReturnToStore(tile, RefundFor(BuildingRecipe.For(RoadOf(laid), Config)));
        Log(LogLevel.Info, "placement", $"The {BuildingsCatalog.NameOf(RoadOf(laid))} at {tile} was taken up — {back} back to store.");
        return PlacementVerdict.Fine;
    }

    /// <summary>The unfinished paving site whose stretch holds this tile, or null.</summary>
    public Workplace? PavingSiteOver(GridPos tile)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is { PavesTiles: { } tiles } && tiles.Contains(tile))
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ A day's turn (`PathWearSystem`): gather the stakes no site has taken into stretches. Asked only when there are any —
    /// the count is kept where a stake is put down or taken up, never counted per tick.
    /// </summary>
    internal void TendThePaving()
    {
        if (Paths.UnclaimedStakes > 0)
        {
            RaiseThePavingSites();
        }
    }

    private bool AQuarryStands()
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Kind == JobKind.Quarrier && Workplaces[i].Construction is null)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The eight neighbours, edges first, in a fixed order — the grouping's walk, the same on every machine.</summary>
    private static readonly (int Dx, int Dy)[] PavingNeighbours =
        { (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) };

    /// <summary>
    /// Gather every unclaimed stake into stretches: from the first in map order, the stakes of its grade it touches, breadth
    /// first, up to <c>paving_tiles_per_site</c> — laid in that order — and a builders' site at the stretch's middle tile.
    /// </summary>
    internal void RaiseThePavingSites()
    {
        int index = Paths.NextUnclaimedStake(0);
        while (index >= 0)
        {
            GridPos first = Paths.PositionOf(index);
            byte grade = Paths.StakedAt(first);
            var stretch = new List<GridPos> { first };
            var seen = new HashSet<GridPos> { first };
            for (int head = 0; head < stretch.Count && stretch.Count < Config.PavingTilesPerSite; head++)
            {
                for (int n = 0; n < PavingNeighbours.Length && stretch.Count < Config.PavingTilesPerSite; n++)
                {
                    var next = new GridPos(stretch[head].X + PavingNeighbours[n].Dx, stretch[head].Y + PavingNeighbours[n].Dy);
                    int at = Paths.IndexOfTile(next);
                    if (at >= 0 && seen.Add(next) && Paths.IsUnclaimedStakeOf(at, grade))
                    {
                        stretch.Add(next);
                    }
                }
            }

            RaiseAPavingSite(stretch, grade);
            index = Paths.NextUnclaimedStake(index + 1);
        }
    }

    /// <summary>One stretch's site: priced per tile from its road's row, standing on the stretch's middle tile.</summary>
    private void RaiseAPavingSite(List<GridPos> stretch, byte grade)
    {
        BuildingKind road = RoadOf(grade);
        BuildingRecipe each = BuildingRecipe.For(road, Config);
        var priced = new MaterialCost[each.Materials.Count];
        for (int i = 0; i < priced.Length; i++)
        {
            priced[i] = new MaterialCost(each.Materials[i].Goods, each.Materials[i].Amount * stretch.Count);
        }

        // The middle: the tile nearest the stretch's mean, ties to the first laid — integers only.
        long sumX = 0, sumY = 0;
        for (int i = 0; i < stretch.Count; i++)
        {
            sumX += stretch[i].X;
            sumY += stretch[i].Y;
        }

        GridPos middle = stretch[0];
        long best = long.MaxValue;
        for (int i = 0; i < stretch.Count; i++)
        {
            long dx = (stretch[i].X * (long)stretch.Count) - sumX, dy = (stretch[i].Y * (long)stretch.Count) - sumY;
            long d = (dx * dx) + (dy * dy);
            if (d < best)
            {
                best = d;
                middle = stretch[i];
            }
        }

        for (int i = 0; i < stretch.Count; i++)
        {
            Paths.ClaimStake(stretch[i]);
        }

        string name = BuildingsCatalog.NameOf(road);
        var recipe = new BuildingRecipe(each.WorkTicks * stretch.Count, priced);

        // ⭐ NOT `RaiseSiteFor`: a stretch is no shape on the ground, so it moves no standing generation and forgets no route —
        // its builders walk the path it lies on, which stays open while it is laid.
        BuildingGeneration++;
        Workplaces.Add(new Workplace
        {
            Store = NewStockpile(),
            Id = NextWorkplaceId(),
            Kind = JobKind.Builder,
            Name = $"{name} (being laid)",
            Position = Point.CentreOf(middle),
            Capacity = 0,
            Construction = new ConstructionSite(recipe)
            {
                Kind = road,
                Name = name,
                PavesTiles = stretch,
            },
        });

        Log(LogLevel.Info, "placement",
            $"A stretch of {name} was staked out — {(stretch.Count == 1 ? "1 tile" : $"{stretch.Count} tiles")}, {recipe.Describe(GoodsCatalog)} and {recipe.WorkTicks} "
            + $"ticks of work. {Clock.SeasonAndYear()}.");
        if (!HasABuildersHut())
        {
            Narrate($"A stretch of {name} is staked out, but nobody in the village builds — put up a builder's hut, or it will "
                + $"never be laid. {Clock.SeasonAndYear()}.", LogCategory.Warning);
        }
    }

    /// <summary>⭐ Each tile turns to stone as its share of the work is done — called after a builder's work on a stretch.</summary>
    internal void LayWhatIsWorked(Workplace site)
    {
        if (site.Construction is not { PavesTiles: { } tiles } plan || BuildingsCatalog[plan.Kind] is not { Paves: > 0 } row)
        {
            return;
        }

        int worked = plan.TilesWorked;
        for (int i = 0; i < worked; i++)
        {
            if (Paths.StakeIsClaimed(tiles[i]) && Paths.PavedAt(tiles[i]) < row.Paves)
            {
                Paths.Pave(tiles[i], (byte)row.Paves);
            }
        }
    }

    /// <summary>A stretch is finished: every tile laid, the site gone, and the routes told today — the road opens when done.</summary>
    private void FinishAStretch(Workplace site, ConstructionSite plan)
    {
        LayWhatIsWorked(site);
        RetireWorkplace(site);
        Paths.HandPavingToTheRoutes();
        // "1 tiles" no more (D1223, Joe's walk log).
        int laid = plan.PavesTiles!.Count;
        Narrate($"A stretch of {plan.Name} is laid — {(laid == 1 ? "1 tile" : $"{laid} tiles")} the village will walk quicker from "
            + $"today, and that will not grow back. {Clock.SeasonAndYear()}.", LogCategory.Building);
    }

    /// <summary>A stretch called off: its stakes not yet laid come up with it.</summary>
    private void UnstakeTheUnlaid(ConstructionSite plan)
    {
        IReadOnlyList<GridPos> tiles = plan.PavesTiles!;
        for (int i = 0; i < tiles.Count; i++)
        {
            if (Paths.StakeIsClaimed(tiles[i]))
            {
                Paths.Unstake(tiles[i]);
            }
        }
    }

    /// <summary>What a stretch hands back when called off: what was delivered, less the laid tiles' share.</summary>
    private static IReadOnlyList<MaterialCost> TheUnlaidShare(int count, int laid, IReadOnlyList<MaterialCost> delivered)
    {
        if (laid == 0)
        {
            return delivered;
        }

        var back = new List<MaterialCost>();
        for (int i = 0; i < delivered.Count; i++)
        {
            int share = delivered[i].Amount * (count - laid) / count;
            if (share > 0)
            {
                back.Add(new MaterialCost(delivered[i].Goods, share));
            }
        }

        return back;
    }

    /// <summary>
    /// ⛔ A building is never marked over a road or its stakes (S8, `paving.md §4.6`) — the stone is taken up first, with the
    /// paving brush's <i>Take up road</i>. Null when this tile is clear of both.
    /// </summary>
    private string? RoadUnder(GridPos tile) =>
        Paths.PavedAt(tile) != 0 ? "A road is laid there — take it up first."
        : Paths.StakedAt(tile) != 0 ? "A road is staked out there — take its stakes up first."
        : null;
}
