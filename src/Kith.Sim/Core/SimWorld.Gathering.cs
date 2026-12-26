using Kith.Sim.Config;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// Wooded tiles inside a workplace's ring — what its trips are worth
    /// (`specs/forests-and-gathering.md`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Counted once per terrain change, not once per gather.</b> A ring of radius eight is a
    /// hundred and forty-five tiles and this is asked by every gatherer on every trip; D87 is
    /// the recorded case of what that costs. The count is kept on the workplace and thrown away
    /// by <see cref="SetTerrain"/>.
    /// </para>
    /// <para>
    /// <b>Water and rock count against the hut, and that is the design.</b> The denominator is
    /// the whole ring, so a hut with the river through its ground genuinely feeds fewer people —
    /// a real, visible trade-off about where you site it, rather than a hidden exemption.
    /// </para>
    /// </remarks>
    public int WoodedTilesAround(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (workplace.GatheringRadius <= 0)
        {
            return 0;
        }

        if (workplace.CachedAtTerrainGeneration == _terrainGeneration)
        {
            return workplace.CachedWoodedTiles;
        }

        int radius = workplace.GatheringRadius;
        int wooded = 0;

        for (int dy = -radius; dy <= radius; dy++)
        {
            int span = radius - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(workplace.Tile.X + dx, workplace.Tile.Y + dy);
                if (Map.Contains(at) && Map.TerrainAt(at) == Terrain.Forest)
                {
                    wooded++;
                }
            }
        }

        workplace.CachedWoodedTiles = wooded;
        workplace.CachedAtTerrainGeneration = _terrainGeneration;
        return wooded;
    }

    /// <summary>
    /// Ground shared by more than one hut is worth less to each — <b>rings compete</b> (D260, Joe).
    /// </summary>
    /// <returns>
    /// The ring's wooded tiles weighted by how many huts draw on each, in <see cref="ShareScale"/>ths
    /// of a tile.
    /// </returns>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THIS IS THE HALF THAT MAKES A SEAT CAP MEAN ANYTHING</b> (Joe, 2026-08-29): *"the
    /// player has to build more if it wants more forest — but a 2nd hut should 'compete' with the
    /// first hut for gathered food resources if they are too close."* ⛔ **Without it, capping the
    /// seats is a tax rather than a decision**: two huts on the same copse each counted every tree
    /// twice and doubled the village's food for the price of some timber. *"Build another hut" was
    /// the answer to every food problem, and where you put it did not matter at all.*
    /// </para>
    /// <para>
    /// <b>⛔ A TREE IS ONE TREE. Split evenly between the huts that reach it</b>, so two overlapping
    /// rings are worth what one was and the overlap is pure waste. **Spreading out is the whole
    /// skill the cap is meant to ask for**, and the player can see the rings, so the decision is
    /// legible before it is made rather than discovered afterwards (`DESIGN.md §1`).
    /// </para>
    /// <para>
    /// ⚠️ <b>Fixed point at 2,520 — the least common multiple of one through ten — so an even split
    /// stays EXACT for up to ten overlapping huts.</b> Integer division at a smaller scale would
    /// round a third of a tree away each time and quietly make crowding cheaper than it is.
    /// </para>
    /// <para>
    /// <b>⛔⛔ DELIBERATELY NOT CACHED, AND THE FIRST VERSION WAS.</b> <see cref="WoodedTilesAround"/>
    /// beside it caches against the terrain generation, because what it counts depends only on the
    /// ground. **This depends on WHO ELSE IS STANDING NEARBY**, so it goes stale on a second door —
    /// a hut raised, moved or pulled down — and *the cached version returned the uncontested number
    /// for ever with nothing looking wrong.* ⭐ **A guard caught it in one run**: two huts stacked on
    /// one copse reported the first still holding every tree.
    /// </para>
    /// <para>
    /// ⚠️ <b>The cost is a ring sweep times the standing huts, and it is affordable because of WHO
    /// ASKS.</b> A gather completes about every fifteen ticks per forager, and the panel asks once a
    /// frame — this is not a per-tick, per-villager question. *A cache that can be wrong is worse
    /// than a loop that is slow, when the loop is this small.*
    /// </para>
    /// <para>
    /// <b>⚠️ Asked of standing gathering workplaces, not of forager huts by name.</b> Anything with
    /// a ring competes with anything else with a ring, so a modder's building is in the rule the day
    /// it exists. **Sites do not compete** — a hut that is still a footprint has nobody working it.
    /// </para>
    /// </remarks>
    public int WoodedShareAround(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (workplace.GatheringRadius <= 0)
        {
            return 0;
        }

        int radius = workplace.GatheringRadius;
        int share = 0;

        for (int dy = -radius; dy <= radius; dy++)
        {
            int span = radius - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(workplace.Tile.X + dx, workplace.Tile.Y + dy);
                if (!Map.Contains(at) || Map.TerrainAt(at) != Terrain.Forest)
                {
                    continue;
                }

                share += ShareScale / SharersOf(at);
            }
        }

        return share;
    }

    /// <summary>
    /// How many forest tiles lie within <paramref name="reach"/> of a spot — <b>what a lodge has
    /// to hunt</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>DELIBERATELY NOT <see cref="WoodedShareAround"/>, AND THE DIFFERENCE IS THE WHOLE
    /// DESIGN.</b> That one divides each tile by <c>SharersOf</c> — D260's rule that *a tree two
    /// huts can both reach is one tree*. <b>This counts trees whole</b>, because a lodge is not
    /// competing for wood with anybody: nobody FELLS anything here, the trees are where the game
    /// lives, and a forager picking berries under them takes nothing a hunter wanted.
    /// </para>
    /// <para>
    /// ⚠️ <b>Two lodges sharing a wood is a different question, and it belongs to slice 2.</b>
    /// Game depletes and recovers (`specs/hunting.md §4`), so what two lodges share is the
    /// ABUNDANCE, not the tiles — and that number does not exist yet. Dividing by sharers here
    /// would be the right answer to the wrong question, and would silently make a second lodge
    /// worthless before there is anything for it to run out of.
    /// </para>
    /// <para>
    /// ⭐ <b>Asked of a POSITION rather than a workplace</b>, because placement asks it before any
    /// workplace exists — *"is there anything to hunt here?"* is a question about the ground.
    /// </para>
    /// </remarks>
    public int ForestTilesWithin(GridPos centre, int reach)
    {
        if (reach <= 0)
        {
            return 0;
        }

        int trees = 0;
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(centre.X + dx, centre.Y + dy);
                if (Map.Contains(at) && Map.TerrainAt(at) == Terrain.Forest)
                {
                    trees++;
                }
            }
        }

        return trees;
    }

    /// <summary>Fixed-point denominator for a shared tile. LCM of 1..10, so ties divide exactly.</summary>
    public const int ShareScale = 2520;

    /// <summary>How many standing gathering places reach a tile. Never below one for its own ring.</summary>
    private int SharersOf(GridPos tile)
    {
        int sharers = 0;

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace other = Workplaces[i];
            if (other.GatheringRadius <= 0 || other.IsSite)
            {
                continue;
            }

            int distance = Math.Abs(other.Tile.X - tile.X) + Math.Abs(other.Tile.Y - tile.Y);
            if (distance <= other.GatheringRadius)
            {
                sharers++;
            }
        }

        // ⚠️ A hut asking about its own ring is always at least one sharer — but the caller may be
        // a SITE, which does not count itself. Floored so a preview never divides by zero.
        return sharers < 1 ? 1 : sharers;
    }

    /// <summary>
    /// Where a forager gathers this trip: a wooded tile of the hut's ring within
    /// <see cref="SimConfig.GatherWalkTiles"/> of the hut, or the hut itself when the near ring is
    /// bald (D384, `specs/trades-visibly-work.md §3`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The candidates are the forest tiles of the diamond, in row order, that nothing stands on;
    /// the one taken is picked by a hash of the villager and their trip count, so the same
    /// forager spreads over the near ring trip by trip and two foragers at one hut do not walk
    /// in step. ⛔ Never an <c>Rng</c> draw: a look must not reshuffle every seed (D355's rule
    /// for plots). A candidate nobody can walk to (a pocket, a bank) is passed over for the
    /// next in order — one cached field a candidate, and the ring's fields outlive the trip.
    /// </para>
    /// <para>
    /// The yield is still the ring's (<see cref="GatherYieldAt"/>): the tile is where the
    /// forager is seen, not a per-tile larder.
    /// </para>
    /// </remarks>
    public GridPos AGatheringTileFor(Workplace hut, Villager villager)
    {
        ArgumentNullException.ThrowIfNull(hut);
        ArgumentNullException.ThrowIfNull(villager);

        int reach = Math.Min(Config.GatherWalkTiles, hut.GatheringRadius);
        if (reach <= 0)
        {
            return hut.Tile;
        }

        var candidates = new List<GridPos>();
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                if (Map.Contains(at) && Map.TerrainAt(at) == Terrain.Forest && !StandsOn(at))
                {
                    candidates.Add(at);
                }
            }
        }

        if (candidates.Count == 0)
        {
            return hut.Tile;
        }

        uint mix = unchecked(((uint)villager.Id * 2654435761u) ^ ((uint)villager.TotalGathers * 2246822519u));
        mix ^= mix >> 15;
        mix = unchecked(mix * 2654435761u);
        mix ^= mix >> 13;
        int first = (int)(mix % (uint)candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            GridPos pick = candidates[(first + i) % candidates.Count];
            if (TravelCost.CanReach(hut.Tile, pick))
            {
                return pick;
            }
        }

        return hut.Tile;
    }

    /// <summary>
    /// What one gathering trip at this place is worth, before vigour.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Linear in the wooded fraction of the ring, and with no floor</b> (Joe:
    /// *"less trees = less food available to gather"*). *"Half the trees, half the food"* is a
    /// sentence a player can hold in their head while deciding whether to fell the wood beside
    /// their hut, which is the whole point of the mechanic (§1.6). A floor would be kinder and
    /// would make **no forest, no food** untrue, which is the rule Joe asked for by name.
    /// </para>
    /// <para>
    /// <b>Zero trees yields zero food.</b> The safety is that it is <em>visible</em> — the hut's
    /// panel says what its ring holds and what that is worth — not that it is softened.
    /// </para>
    /// <para>
    /// <b>Every gathering place has a ring now</b> (slice 5). The arm for one that did not was
    /// the berry patch, which yielded a flat <c>gather_yield</c> wherever it stood; with the
    /// patches retired there is nothing left that gathers without a ring, so a radius of zero
    /// is a hut with no reach and correctly worth nothing.
    /// </para>
    /// </remarks>
    public int GatherYieldAt(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        // ⭐ THE SHARED COUNT, NOT THE RAW ONE (D260). A tree two huts can both reach is one tree,
        // and each of them gets half of it — so crowding two rings together buys nothing and the
        // player has to spread out to feed more people.
        int ring = VillageEconomy.TilesInRing(workplace.GatheringRadius);
        int perTrip = ring <= 0
            ? 0
            : Config.GatherYield * WoodedShareAround(workplace) / (ring * ShareScale);

        // Tended patches, if anybody alive knows the woods that well (Phase 4). Applied here so
        // the panel and the sim quote the same number: the hut says what a trip is worth, and a
        // village that knows the technique is told the truth about it.
        return YieldWithTechnique(JobKind.Forager, perTrip);
    }

    /// <summary>
    /// What one tile of crop is worth — <c>crop_yield_per_tile</c>, with the village's technique.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>THE SAME ON EVERY TILE OF THE VALLEY (D395, built in D470).</b> Joe: <em>"remove the
    /// 'ground' quality functionality from the game entirely — it's going to complicate things too
    /// much."</em> It was the farm's half of per-site yield (D178): a multiplier on the soil byte
    /// around a reference, so a field on rich ground reaped more. The overlay, the <c>G</c> key,
    /// the inspector's ground sentence and the soil term here went together; a farm's place still
    /// matters through the walk, which is the half of D58 that was always legible.
    /// </para>
    /// <para>
    /// <see cref="GatherYieldAt"/> keeps its per-site shape — a gatherer's hut is worth the trees
    /// in its ring, which the player can see.
    /// </para>
    /// </remarks>
    public int CropYield() =>
        // Crop rotation, if anybody alive knows to rest a field (Phase 4) — DESIGN.md §2.7's own
        // worked example.
        YieldWithTechnique(JobKind.Farmer, Config.CropYieldPerTile);

    /// <summary>
    /// Where a hunter hunts this trip: a forest tile of the lodge's range within
    /// <see cref="SimConfig.HuntWalkTiles"/> of the lodge, or the lodge itself when there is none
    /// (D384, `specs/trades-visibly-work.md §4`).
    /// </summary>
    /// <remarks>
    /// The forager's rule one trade over (<see cref="AGatheringTileFor"/>): the forest tiles of
    /// the diamond in row order, nothing standing on them, the one taken picked by a hash of the
    /// villager and the tick the trip is decided, a tile nobody can walk to passed over for the
    /// next. ⛔ Never an <c>Rng</c> draw. The yield is still the range's
    /// (<see cref="HuntYieldAt"/>): the tile is where the hunter is seen.
    /// </remarks>
    public GridPos AGameTileFor(Workplace lodge, Villager villager, bool forTheHides = false)
    {
        ArgumentNullException.ThrowIfNull(lodge);
        ArgumentNullException.ThrowIfNull(villager);

        int range = BuildingsCatalog[BuildingKind.HunterLodge]?.HuntingRadius ?? 0;
        int reach = Math.Min(Config.HuntWalkTiles, range);
        if (reach <= 0)
        {
            return lodge.Tile;
        }

        var candidates = new List<GridPos>();
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                // ⭐ 7E (`wild-split.md §5.2`): every tile some hunted kind lives on — the wood's two, the riverbank, the fields once
                // the hunters trap — and only the wood's while the hunt is for the hides (D708). Until 7E, forest tiles alone.
                var at = new GridPos(lodge.Tile.X + dx, lodge.Tile.Y + dy);
                if (Map.Contains(at) && GameOn(WildGroundAt(at), forTheHides) is not null && !StandsOn(at))
                {
                    candidates.Add(at);
                }
            }
        }

        if (candidates.Count == 0)
        {
            return lodge.Tile;
        }

        uint mix = unchecked(((uint)villager.Id * 2654435761u) ^ ((uint)Tick * 2246822519u));
        mix ^= mix >> 15;
        mix = unchecked(mix * 2654435761u);
        mix ^= mix >> 13;
        int first = (int)(mix % (uint)candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            GridPos pick = candidates[(first + i) % candidates.Count];
            if (TravelCost.CanReach(lodge.Tile, pick))
            {
                return pick;
            }
        }

        return lodge.Tile;
    }

    /// <summary>
    /// What one hunt is worth at this lodge — <b>the yield, thinned by how wooded the range is</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>The forager's shape, one building over.</b> <c>GatherYieldAt</c> prices a trip by the
    /// wooded share of a ring; this prices a hunt by the wooded share of a range, so **where the
    /// player puts a lodge is the decision** and a lodge in thin scrub is honestly worth less.
    /// </para>
    /// <para>
    /// ⛔ <b>It counts trees WHOLE, where the forager divides them</b> — see
    /// <see cref="ForestTilesWithin"/>. Nobody fells anything here and a forager under the same
    /// trees takes nothing a hunter wanted, so D260's shared-count rule has nothing to divide.
    /// </para>
    /// </remarks>
    public int HuntYieldAt(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        int reach = BuildingsCatalog[BuildingKind.HunterLodge]?.HuntingRadius ?? 0;
        if (reach <= 0)
        {
            return 0;
        }

        int range = VillageEconomy.TilesInRing(reach);
        return range <= 0
            ? 0
            : Config.MeatYield * ForestTilesWithin(workplace.Tile, reach) / range;
    }

    private IdleReason? ForesterIdleReason(Workplace hut)
    {
        if (Zones.WorkGroundTiles(hut.Id) == 0)
        {
            return new IdleReason(IdleKind.NoGround, $"{hut.Name} has no ground to work — paint some for it.");
        }

        // Still something to fell or something to plant: it is working.
        if (NextGroundToWork(hut, hut.Tile) is not null)
        {
            return null;
        }

        // ⭐ Winter, with bare ground it would otherwise be planting: the frost is the reason, whatever else holds (D728).
        if (!SeasonRules.IsPlanting(Clock.Season) && HasGroundToPlant(hut))
        {
            return new IdleReason(IdleKind.WaitingOutTheWinter,
                $"{hut.Name} is waiting out the winter — its ground is frozen, and planting waits for spring.");
        }

        if (hut.Mode != WorkMode.PlantOnly && LimitIsMet(Goods.Logs))
        {
            return new IdleReason(IdleKind.EnoughAlready, $"{hut.Name} has stopped — you asked the village to keep "
                + $"{StockLimits.For(Goods.Logs)?.Grouped()} logs and it has {HeldAgainstItsLimit(Goods.Logs).Grouped()} stored.");
        }

        if (hut.Mode == WorkMode.PlantOnly)
        {
            return new IdleReason(IdleKind.EnoughAlready, $"{hut.Name} is resting its wood, and its ground is wooded again.");
        }

        return new IdleReason(IdleKind.NoGround, $"{hut.Name} has nothing left to fell or to plant on its ground.");
    }

    private IdleReason? WoodcutterIdleReason(Workplace hut)
    {
        if (LimitIsMet(Goods.Firewood))
        {
            return new IdleReason(IdleKind.EnoughAlready, $"{hut.Name} has stopped — you asked the village to keep "
                + $"{StockLimits.For(Goods.Firewood)?.Grouped()} firewood and it has {HeldAgainstItsLimit(Goods.Firewood).Grouped()} stored.");
        }

        if (!TheVillageWantsMoreFirewood())
        {
            return new IdleReason(IdleKind.EnoughAlready, $"{hut.Name} has stopped — the homes have the firewood they want, "
                + $"and the stores hold {FirewoodTheVillageHas()}.");
        }

        return NearestStoreAccepting(
                hut.Tile, Goods.Logs, store => store.Store.Logs >= Config.LogsPerSplit)
            is null
            ? new IdleReason(IdleKind.GoodMissing, $"{hut.Name} has no logs to split — no store in reach holds the "
                + $"{Config.LogsPerSplit} a batch needs.", Goods.Logs)
            : null;
    }

    private IdleReason? ForagerIdleReason(Workplace hut)
    {
        // Winter is not a fault, and marking it would teach the player to ignore the marker.
        if (!SeasonRules.IsGatherable(Clock.Season))
        {
            return null;
        }

        return GatherYieldAt(hut) == 0
            ? new IdleReason(IdleKind.NoGround, $"{hut.Name} has no trees left in its ring, so a trip brings back nothing.")
            : null;
    }

    /// <summary>
    /// Seats at forester's huts that still own ground with no tree on it — <b>the village's
    /// demand for planting</b>, as opposed to for timber.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>What a capped hut is wanted for (D146).</b> When a Logs limit is met the village
    /// stops wanting timber, and <c>LabourQuota</c> used to zero the foresters outright — which
    /// left <see cref="MayFell"/> sending nobody to bare ground, because the allocator had
    /// emptied the building. <b>A staffing number is a ceiling, not a summons</b>, so the
    /// demand has to say what the hands are <em>for</em>.
    /// </para>
    /// <para>
    /// <b>Derived, and it falls to zero by itself</b> (D16): once every painted tile is wooded
    /// again there is nothing to plant, this is zero, and the hands become laborers — which is
    /// Joe's ordering, <i>replant until the painted area is maxed out, then extra hands</i>,
    /// expressed as a quantity rather than as a rule.
    /// </para>
    /// <para>
    /// Counted in <see cref="Workplace.Places"/> rather than <c>Capacity</c>, so a hut the
    /// player has turned down does not ask for hands it would refuse.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Every seat the village has to gather from — <b>the ceiling on how many can feed it</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE QUOTA HAD NO IDEA THE SEATS COULD RUN OUT, AND CAPPING THE HUT AT TWO IS WHAT
    /// EXPOSED IT (D262).</b> <c>LabourQuota</c> took as many hands as it needed to feed everyone
    /// and left the rest to farm, cut timber and mind the market. **With seven seats a hut, "as
    /// many as it needs" was always seatable.** With two, the quota reserves five hands for a job
    /// that has room for two — and **the other three do nothing at all**, because they were spent
    /// from the pool before farming or timber was asked.
    /// </para>
    /// <para>
    /// <b>⛔ SO A VILLAGE SHORT OF FOOD FROZE ITS OWN WORKFORCE.</b> Measured before the fix:
    /// *"nobody was ever posted to the forester's hut"*, markets unstaffed, farms sowing with
    /// hands that had been booked for a hut they could not get into. **Hands the food work cannot
    /// use must go back to the pool**, or the cap is a labour bug wearing a design's clothes.
    /// </para>
    /// <para>
    /// ⚠️ <b>It bounds what is TAKEN, never what is WANTED.</b> <c>ForagersToFeedEveryone</c> stays
    /// the honest need, so the panel can still say *"the village wants five"* while only two can
    /// sit down — which is the sentence that tells the player to build another hut.
    /// </para>
    /// <para>
    /// ⛔ <b>COUNTED IN <see cref="Workplace.Places"/>, NOT <c>Capacity</c>, and the first cut of
    /// this method got it wrong.</b> `Places` is the override reconciled with what physically
    /// fits, and its own doc names the reason: *an override cannot be honoured by half the code
    /// and ignored by the other half — which is this project's most repeated bug.* Asking
    /// `Capacity` here would have the quota book hands for seats **the player has already turned
    /// off**, which is the same bug this method was written to end, one field over.
    /// </para>
    /// </remarks>
    public int GatheringSeats()
    {
        int seats = 0;

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace place = Workplaces[i];
            if (place.GatheringRadius > 0 && !place.IsSite)
            {
                seats += place.Places;
            }
        }

        return seats;
    }

    /// <summary>Whether a forester could put a sapling on this ground.</summary>
    /// <remarks>
    /// <b>Grass only — asked once, so the seats and the errand cannot drift (D448's small fix).</b>
    /// The planting demand used to count every owned tile that was not woodland, while the
    /// errand only ever planted grass: a hut whose paint covered a seam, or whose ground was
    /// already planted and growing, asked for seats nobody could use (found D434). Rock, iron,
    /// water and a sapling are not bare ground, and <see cref="Plant"/> keeps the same restraint.
    /// </remarks>
    public static bool IsGroundToPlant(Terrain terrain) => terrain == Terrain.Grass;

    /// <summary>Seats at forester's huts that still have bare ground of their own to plant — the planting demand.</summary>
    /// <remarks>
    /// <b>Zero in winter (D728)</b>, as <see cref="FarmerSeatsWithGroundToWork"/> is out of season: nothing is planted
    /// in frozen ground, so a capped hut's hands are spare until spring and wanted again then.
    /// </remarks>
    public int ForesterSeatsWithGroundToPlant()
    {
        if (!SeasonRules.IsPlanting(Clock.Season))
        {
            return 0;
        }

        int seats = 0;

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace workplace = Workplaces[i];
            if (workplace.Kind == JobKind.Forester && !workplace.IsSite && HasGroundToPlant(workplace))
            {
                seats += workplace.Places;
            }
        }

        return seats;
    }

    /// <summary>Whether any of this workplace's own ground is bare grass a forester could plant.</summary>
    /// <remarks>
    /// The season is not asked here: it is the ground's question. The seat count asks the season; the notes ask both,
    /// to say <i>frozen</i> only of a hut that would otherwise be planting (D728).
    /// </remarks>
    public bool HasGroundToPlant(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        IReadOnlyList<int> owned = Zones.WorkGroundOf(workplace.Id);
        for (int t = 0; t < owned.Count; t++)
        {
            GridPos at = Zones.PositionOf(owned[t]);
            if (IsGroundToPlant(Map.TerrainAt(at)) && !SomethingStandsAt(at))
            {
                return true;
            }
        }

        return false;
    }

    public GridPos? NextGroundToWork(Workplace workplace, GridPos from)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        IReadOnlyList<int> owned = Zones.WorkGroundOf(workplace.Id);
        if (owned.Count == 0)
        {
            return null;
        }

        // ⭐ PLANTING IS ALWAYS ON; FELLING IS THE TOGGLE (Joe, D146). Painting ground for a hut
        // is already the instruction to keep it wooded, so the question the player actually
        // answers is whether they are taking timber out of this wood or letting it come back.
        //
        // So: **fell while anything is standing, and plant the bare tiles whenever felling is
        // not allowed or nothing is left to fell.** `MayFell` is the single place that answers
        // "is felling allowed here, right now", and it folds the toggle together with a met
        // Logs limit — a cap is simply felling switched off for a while.
        bool mayFell = MayFell(workplace);
        bool anyStanding = false;

        if (mayFell)
        {
            for (int i = 0; i < owned.Count && !anyStanding; i++)
            {
                anyStanding = Map.TerrainAt(Zones.PositionOf(owned[i])) == Terrain.Forest;
            }
        }

        bool wantsTrees = mayFell && anyStanding;

        // ⭐ NOTHING BARE IS WORKED IN WINTER (D728): the ground is frozen. Felling goes on — timber is cut all year — so
        // a forester with trees to fell fells, and one with only bare ground is a spare hand until spring, as a farmer is.
        if (!wantsTrees && !SeasonRules.IsPlanting(Clock.Season))
        {
            return null;
        }

        GridPos? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < owned.Count; i++)
        {
            GridPos at = Zones.PositionOf(owned[i]);
            bool wooded = Map.TerrainAt(at) == Terrain.Forest;

            if (wooded != wantsTrees)
            {
                continue;
            }

            // Planting needs bare ground, and rock or water is not bare ground — it is
            // ground nothing will ever grow on.
            if (!wantsTrees && !IsGroundToPlant(Map.TerrainAt(at)))
            {
                continue;
            }

            // ⛔ Nor where anything stands (D1126, Joe's call): under a roof the saplings grew into trees nobody could see — the
            // fountain's square (D1116) was the first place it showed.
            if (!wantsTrees && SomethingStandsAt(at))
            {
                continue;
            }

            int cost = TravelCost.Cost(from, at);
            if (cost < bestCost)
            {
                best = at;
                bestCost = cost;
            }
        }

        return best;
    }

    /// <summary>
    /// Change what a tile is made of, and tell everything that had cached an opinion
    /// about it. Returns whether anything changed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The only way terrain should change during a run</b>
    /// (`specs/mutable-terrain.md §4.1`). A felled stand, a paved road, a bridge (D40) all
    /// come through here, so there is one place that knows the valley moved.
    /// </para>
    /// <para>
    /// <b>The cache is dropped on a change of passability, not on a change of terrain</b>,
    /// and that distinction is doing real work rather than being fussy. Every cached route is
    /// a full Dijkstra over the valley, one per destination, and a logger fells several times
    /// a year — dropping them all on every fell would rebuild the village's whole routing
    /// repeatedly for a change that moves no route. Grass and forest cost the same to cross,
    /// so felling genuinely changes nothing about travel; <b>that is now a rule with a test
    /// on it rather than the coincidence the cache had been relying on</b> (§12.3 of
    /// `building-placement.md` calls it luck, correctly).
    /// </para>
    /// <para>
    /// <b>Logged, because a valley changing shape is a thing an audit should be able to
    /// see</b> (METHODOLOGY §4) — and the route-affecting case says so at a level a player's
    /// bug report would carry.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Set one tile of a hut's ring back to sapling — <b>what a worked copse costs</b> (D257).
    /// </summary>
    /// <returns>Where it thinned, or null if the ring had no mature wood left to take.</returns>
    /// <remarks>
    /// <para>
    /// <b>⭐ NEAREST FIRST, SCANNING OUT FROM THE HUT, AND THAT IS BOTH THE DIEGETIC AND THE
    /// DETERMINISTIC ANSWER.</b> Foragers work the wood by the door before the wood at the edge, so
    /// the ring thins from the middle outward and the rim stays dark — **the hut's reach becomes
    /// something the player can see being used up.** ⛔ It also means **no RNG draw**: a seeded roll
    /// would have moved the draw order of every other system and every golden with it, for reasons
    /// that have nothing to do with foraging.
    /// </para>
    /// <para>
    /// <b>⚠️ Returning null is a real answer, not a failure.</b> A ring with no mature wood left is
    /// a hut already yielding nothing (<c>GatherYieldAt</c> reads the same tiles), and there is
    /// nothing further to take from it. *"No forest, no food" is already the rule; this cannot make
    /// it more true.*
    /// </para>
    /// </remarks>
    internal GridPos? ThinTheRingOf(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        int radius = workplace.GatheringRadius;
        if (radius <= 0)
        {
            return null;
        }

        for (int r = 0; r <= radius; r++)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                int dx = r - Math.Abs(dy);
                for (int side = 0; side < 2; side++)
                {
                    int offset = side == 0 ? -dx : dx;
                    var at = new GridPos(workplace.Tile.X + offset, workplace.Tile.Y + dy);

                    if (Map.Contains(at) && Map.TerrainAt(at) == Terrain.Forest
                        && SetTerrain(at, Terrain.Sapling))
                    {
                        return at;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// What to call the next building of a kind — <b>numbered, and unique for the run</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Joe's call (2026-08-10): <em>"name them numerically — gatherer's hut 1,
    /// gatherer's hut 2 — eventually we will let the user rename them."</em></b> Every
    /// building of a kind used to be called the same thing, so two gatherer's huts both
    /// reported as <em>"a gatherer's hut"</em> and no sentence in the game could tell them
    /// apart. That is D56's collision arriving from the other side: the generated places it
    /// fixed have retired, and the player-placed buildings that replaced them never had
    /// names of their own.
    /// </para>
    /// <para>
    /// <b>It overturns D56's "Forage Site 3 is a row in a table", and the difference is who
    /// chose the place.</b> A bearing gave identity to somewhere the generator dropped and
    /// the player had no relationship with. A building the player sited needs no help being
    /// remembered — and a bearing would collide again anyway, since there are eight of them,
    /// and would be wrong the moment renaming lands. <b>A number is the honest placeholder
    /// for a name somebody is going to type.</b>
    /// </para>
    /// <para>
    /// <b>⚠️ Counted per kind and never reused, which is the whole correctness of it.</b>
    /// Numbering from how many are currently standing looks simpler and is broken: pull down
    /// hut 2 of three, build another, and it would be christened <em>hut 3</em> alongside the
    /// hut 3 already there. A monotonic counter cannot do that, and the gap it leaves behind
    /// is the truth — hut 2 was pulled down, and the log still says so.
    /// </para>
    /// <para>
    /// Not hashed, like every other name: it is derived from the order the player marked
    /// things, which is hashed already through the buildings themselves.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Where a warm start puts its gatherer's hut — <b>in the wood, not in the clearing</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ MEASURED, AND THE FIXED OFFSET IT REPLACES BROKE 105 TESTS.</b> The obvious way
    /// to found a hut is at a configured offset from the village, the way every other founding
    /// building is placed. That puts it <b>inside the founding glade</b> — the clearing D112
    /// skips woodland over so the opening is not blocked by trees — and a gatherer's hut in a
    /// clearing is worth almost nothing: measured, a ring of 145 tiles yielding <b>3 food a
    /// trip against a full-woodland 51</b>. The village starved, and a hundred and five tests
    /// failed with things like <em>"nobody ever split a log"</em>, because nobody had eaten.
    /// </para>
    /// <para>
    /// <b>So it is sited the way a player would site it: where the trees are.</b> That is not
    /// a workaround, it is the mechanic — <em>less trees, less food</em> is the whole rule, and
    /// a warm start that ignored it would hand every test in the suite a village standing on a
    /// special case the game itself does not have.
    /// </para>
    /// <para>
    /// <b>Bounded by the economy's own budget, walked</b> (D471), so the hut cannot wander off to
    /// the finest wood in the valley — or sit across a river a ruler says is near — and leave the
    /// homes beyond the walk the food economy is derived against. Deterministic and draw-free: a full scan with ties broken by distance and then
    /// by position, so two runs of one seed cannot disagree (D15).
    /// </para>
    /// </remarks>
    private GridPos? WhereTheTreesAre(BuildingKind kind, GridPos origin, SimConfig config, bool clearOfOtherRings = false)
    {
        int reach = VillageEconomy.MaxHomeToWorkTiles(config);
        int ring = config.GathererHutRingTiles;

        GridPos? best = clearOfOtherRings ? null : origin;
        int bestTrees = -1;
        int bestDistance = int.MaxValue;

        for (int dy = -reach; dy <= reach; dy++)
        {
            for (int dx = -reach; dx <= reach; dx++)
            {
                var at = new GridPos(origin.X + dx, origin.Y + dy);
                int distance = origin.ManhattanDistanceTo(at);

                // ⚠️ MANHATTAN, NOT PER-AXIS, and the difference is the whole point of the
                // bound. Bounding dx and dy separately let the hut sit fourteen tiles from
                // the village on a budget of eight — which is the economy's assumption about
                // the walk to work being false before the first tick.
                // ⚠️ THE REACHABILITY QUESTION IS ASKED THE OTHER WAY ROUND, AND IT IS THE
                // DIFFERENCE BETWEEN ONE DIJKSTRA AND THREE HUNDRED. `TravelCost` caches a
                // flow field per DESTINATION, so `CanReach(origin, at)` builds a fresh field
                // for every candidate tile — 289 of them, on every world this suite
                // constructs. Asked as `CanReach(at, origin)` it builds one field to the
                // founding site and answers every candidate off it.
                //
                // Reachability is symmetric — passability is a property of the ground, not of
                // the direction — so this is the same question, and it is the trap
                // `building-placement.md` records `CanBuildAt` falling into at 22 seconds a
                // test. **Rank on the cheap question first.**
                if (distance > reach
                    || !Map.Contains(at)
                    || Map.TerrainAt(at) == Terrain.Water
                    || SomethingStandsAt(at)
                    || !TravelCost.CanReach(at, origin))
                {
                    continue;
                }

                // ⛔ AND BY WALKING, NOT WITH A RULER — THE FOURTH SITE OF D111's BUG (D471). A
                // ruler inside the budget said nothing about the river: on a valley whose river
                // runs a tile from the founding, a hut "nine tiles" off sat across the water, and
                // the families walked 25 round to it (`EveryValleyMeetsTheEconomysDistanceBudget`,
                // seed 24 under per-stage seeds). Open ground is four-neighbour at one base cost a
                // step, so on dry ground with nothing in the way the walk IS the Manhattan
                // distance and nothing moves; it refuses exactly the tiles the ruler lied about.
                // One flow field, to the founding site, answers every candidate. ⚠️ Its red check
                // scores ZERO since D472 keeps the founding off the bank: no valley of the guard's
                // thirty puts a hut across water now. Kept; the zero is written down (D326).
                distance = TravelCost.Cost(at, origin) / TravelCostField.BaseTileCost;
                if (distance > reach)
                {
                    continue;
                }

                // ⭐ A SECOND HUT MUST NOT SHARE THE FIRST'S TREES (D260). Rings are diamonds of
                // radius r, so two centres more than 2r apart cannot overlap at all.
                if (clearOfOtherRings && OverlapsAGatheringRing(at, ring))
                {
                    continue;
                }

                int trees = WoodedTilesWithin(at, ring, origin);
                if (trees < bestTrees || (trees == bestTrees && distance >= bestDistance))
                {
                    continue;
                }

                // ⛔ AND NOT WHERE IT WOULD WALL SOMETHING IN (D383) — asked only of a candidate
                // that would win, so it is a handful of sweeps and not three hundred. Seed 42's
                // forester's hut took the one land tile beside the forager's hut on its spit,
                // and a village whose only food tap nobody could reach had nowhere to build.
                if (WhatThisWouldWallOff(FootprintOf(kind, at)) is not null)
                {
                    continue;
                }

                {
                    best = at;
                    bestTrees = trees;
                    bestDistance = distance;
                }
            }
        }

        return best;
    }

    /// <summary>
    /// Give a warm start's forester's hut the wood around it to work.
    /// </summary>
    /// <remarks>
    /// <b>As much as its hands can actually keep, and no more</b> — the allowance D86 derives
    /// (`WorkGroundAllowanceFor`), so a founded village is never born already overstretched
    /// and carrying the warning that says so. Nearest wood first, in a fixed scan order, so
    /// two runs of a seed give the hut the same ground.
    /// </remarks>
    /// <summary>
    /// Whether a ring centred here would share trees with one already standing (D260).
    /// </summary>
    /// <remarks>
    /// <b>Rings are diamonds, so two centres more than twice the radius apart cannot share a
    /// tile.</b> ⚠️ It is a bound on the CENTRES, not a tile-by-tile test — the cheap question,
    /// asked of a candidate list, exactly as <see cref="WhereTheTreesAre"/>'s own comment insists
    /// for reachability.
    /// </remarks>
    private bool OverlapsAGatheringRing(GridPos centre, int radius)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace other = Workplaces[i];
            if (other.GatheringRadius <= 0)
            {
                continue;
            }

            // ⚠️ HALF A RING APART, NOT A WHOLE ONE, AND THAT IS FORCED BY THE COMMUTE.
            // `MaxHomeToWorkTiles` IS the ring (the economy is anchored on it), so two huts with
            // NO overlap would be 2r apart — twice as far as anybody may walk to work. **A hut
            // nobody can reach is not a second hut.** So the rule is separation, not disjointness:
            // far enough that most of each ring is its own, near enough to be worked.
            if (centre.ManhattanDistanceTo(other.Tile) <= radius)
            {
                return true;
            }
        }

        return false;
    }

    private void GiveItTheWoodAroundIt(Workplace hut, SimConfig config, GridPos origin)
    {
        // ⚠️ AGAINST THE SEATS, NOT AGAINST THE WORKERS. `WorkGroundAllowanceFor` prices
        // ground by the hands **actually assigned** (D86), and at the founding a hut has
        // none — so asking it here gave the forester **zero tiles**, and the measurement
        // said so: the valley kept all 2,662 of its trees while the village dwindled to
        // nothing for want of timber. It was not deforestation, it was a hut that had never
        // been given anything to fell.
        //
        // The ground a FULL hut could keep is what a player would hand it, and the
        // allowance check still applies from the next tick — so if the village never staffs
        // it, the overstretched warning fires and says exactly that.
        int allowance = hut.Capacity * config.WorkGroundTilesPerWorker;
        int given = 0;

        // ⭐ NOT THE FOUNDERS' HOME GROUND (D1355). A house never stands on work ground now (Joe's Larkspur: home paint on 8 of the
        // forester's tiles), and in a village founded with its buildings the founders' homes are painted round the cart after this:
        // wood given inside that diamond took the middle of the village from its houses — eleven survival guards went red. So the hut fells outside it, its ring reaching as far past
        // its own as the diamond is wide, so a hut beside the cart is still given a full allowance.
        int homes = config.FoundingBuildings ? config.StartingResidentialRadius : -1;
        int reach = config.GathererHutRingTiles + Math.Max(0, homes);
        for (int radius = 1; radius <= reach && given < allowance; radius++)
        {
            for (int dy = -radius; dy <= radius && given < allowance; dy++)
            {
                for (int dx = -radius; dx <= radius && given < allowance; dx++)
                {
                    // Only the ring being added this pass, so nearer wood is always taken
                    // before further wood.
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                    {
                        continue;
                    }

                    // ⛔ AND ONLY WOOD THE VILLAGE CAN WALK TO (D544) — D110's mistake, latent until D543's seams
                    // reshuffled the fixture's seed 7: every one of the 72 tiles it was given lay across the river, no
                    // log was ever felled, and the four founders froze in Year 1. Seven valleys in 64 were given some.
                    var tile = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                    if (!Map.Contains(tile)
                        || Map.TerrainAt(tile) != Terrain.Forest
                        || Zones.WorkGroundOwner(tile) != 0
                        || tile.ManhattanDistanceTo(origin) <= homes
                        || !TravelCost.CanReach(tile, origin))
                    {
                        continue;
                    }

                    Zones.SetWorkGround(tile, hut.Id);
                    given++;
                }
            }
        }
    }

    /// <summary>
    /// Wooded tiles inside a radius of a point <b>that the village at <paramref name="origin"/> can walk to</b>. Counts
    /// the ground, not a cache.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>REACHABLE, SINCE D544 — D110's MISTAKE, FOUND IN THE WARM START.</b> It counted every tree inside the ring,
    /// so a warm-start hut ranked a spot by wood across the river as gladly as by wood beside it. Asked the cheap way
    /// round (<c>CanReach(tile, origin)</c>: one flow field, to the founding, answers every tile).
    /// </remarks>
    private int WoodedTilesWithin(GridPos centre, int radius, GridPos origin)
    {
        int count = 0;
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                if ((dx * dx) + (dy * dy) > radius * radius)
                {
                    continue;
                }

                var tile = new GridPos(centre.X + dx, centre.Y + dy);
                if (Map.Contains(tile) && Map.TerrainAt(tile) == Terrain.Forest && TravelCost.CanReach(tile, origin))
                {
                    count++;
                }
            }
        }

        return count;
    }
}
