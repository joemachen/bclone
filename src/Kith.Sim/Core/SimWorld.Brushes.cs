using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  The residential brush (D42)
    // ---------------------------------------------------------------

    /// <summary>
    /// Paint one tile as somewhere the village may build homes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Painting is <b>permissive about where and firm about what</b>: water and ground
    /// outside the valley are simply never painted, so the shape the player gets is the
    /// shape they can actually use, and no home is ever promised on a tile that could
    /// not hold one.
    /// </para>
    /// <para>
    /// <b>The distance check happens here, once</b>, rather than on every house the
    /// village later builds inside it (D42). That is the whole reason zoning was the
    /// better answer than per-house placement: one considered warning about a
    /// neighbourhood, instead of a nag the player learns to click past.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Whether this tile would take residential paint, <b>and what the player should be told</b>
    /// — pure (D198).
    /// </summary>
    /// <remarks>
    /// <b>The <see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/> / <see cref="Mark(BuildingKind, GridPos)"/> split, applied to the brush.</b> The
    /// view could show a ghost under the cursor for a *building* and could show nothing at all
    /// for a *brush*, because every paint method mixed the test with the doing — so the only way
    /// to ask *"would this tile take?"* was to paint it. Joe, playing: *"when I'm painting I
    /// don't see an outline of the area I'm about to paint. I just have to point and click and
    /// hope."*
    /// <para>
    /// <b>One condition, two callers</b> (D142's three call sites, D148's two meanings):
    /// <see cref="PaintResidential(GridPos)"/> asks this and then acts, so the preview and the paint can
    /// never disagree about which tiles are in.
    /// </para>
    /// </remarks>
    public PlacementVerdict CanPaintResidential(GridPos tile)
    {
        if (!Map.Contains(tile))
        {
            return PlacementVerdict.No("That is outside the valley.");
        }

        if (Map.TerrainAt(tile) == Terrain.Water)
        {
            return PlacementVerdict.No("Nobody can live on the water.");
        }

        // ⛔ NOR ON STEEP GROUND (D814): a house is a building. Paint already there stays; the chooser will not raise a house
        // on its steep tiles either (`Household.TilesClippedOff`).
        if (TooSteepToBuild(tile))
        {
            return PlacementVerdict.No(TooSteepSentence);
        }

        // ⛔ NOR ON ANOTHER BUILDING'S GROUND (D1355; Joe's Larkspur, 2026-12-21: homes painted over a fence, fields and the forester's
        // ground — his note; then *"All as recommended"*). The brush skips it; paint already there stays (existing homes are
        // left alone until he says otherwise), and the house chooser will not stand a new house on it (`Household.TilesClippedOff`).
        if (AnotherBuildingsGround(tile))
        {
            return PlacementVerdict.No(Zones.WorkGroundOwner(tile) is int owner and not 0 && FindWorkplace(owner) is Workplace holder
                ? $"That ground is the {BuildingNameFor(holder.Kind)}'s — homes are not painted over ground a building works."
                : "That is inside a barn's fence — homes are not painted there.");
        }

        // ⚠️ Asked BEFORE the tile is painted and it does not read the zone, so the answer is
        // the same either side of the stroke — which is what makes it safe to show in advance.
        int budget = VillageEconomy.MaxHomeToWorkTiles(Config);

        // ⭐ BY THE WALK TO THE NEAREST SHOP (D744; D668 outcome 2): since D385 a household eats from a store, never from the
        // forage, and that walk was a fifth of every adult's ticks in Joe's villages with the brush measuring the wrong one.
        // Until the village has a shop, the forage is still the honest question.
        if (NearestShopWalk(tile) is int toShop)
        {
            return toShop > budget
                ? PlacementVerdict.Yes(
                    $"That corner is {toShop} tiles from the nearest shop; the village budgets {budget}. " +
                    "Families there will spend their days walking for food.")
                : PlacementVerdict.Fine;
        }

        int toWork = NearestForageDistance(tile);
        return toWork > budget
            ? PlacementVerdict.Yes(
                $"That corner is {toWork} tiles from the nearest food; the village budgets " +
                $"{budget}. Families there will go hungry.")
            : PlacementVerdict.Fine;
    }

    public PlacementVerdict PaintResidential(GridPos tile)
    {
        PlacementVerdict verdict = CanPaintResidential(tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetResidential(tile, true);
        CancelDemolition(tile);
        return verdict;
    }

    /// <summary>
    /// ⭐⭐ The same act, at the resolution the brush now works in (D336).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The VERDICT is asked of the tile and the PAINT is laid on the sub-tile</b>, and that
    /// split is the whole design. Whether ground may be painted is a question about terrain, and
    /// terrain is tiled — *a quarter of a tile is not under water on its own.* Where the player
    /// chose to paint is finer than that, and it is the only thing that got finer.
    /// </remarks>
    public PlacementVerdict PaintResidential(SubTile at)
    {
        PlacementVerdict verdict = CanPaintResidential(at.Tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetResidential(at, true);

        // REPAINTING IS A REAL UNDO, RIGHT UP UNTIL SOMEBODY SWINGS A HAMMER (Joe, 2026-08-26):
        // "if the user repaints the residential area before the house is demolished, then the
        // house is no longer marked for demolition. But if the house is mid-demolition when the
        // area is re-painted, the demolishing job should finish."
        //
        // CancelDemolition returns false once any work is done, so this one line is both halves
        // of that rule and neither is special-cased here. A half-demolished house is no longer a
        // house, and the family rebuilds on the ground now painted for them -- which costs them
        // half the timber and a few cold seasons for the dithering.
        CancelDemolition(at.Tile);
        return verdict;
    }

    // ---------------------------------------------------------------
    //  The harvest brush (D87)
    // ---------------------------------------------------------------

    /// <summary>
    /// Paint one tile as somewhere the village means to take what is standing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Painting harvest is <em>taking</em>; a forester's ground is <em>keeping</em></b>
    /// (D87). This is the brush the opening runs on: the founders mark the trees they mean
    /// to fell, and the hands no workplace wants go and fell them. The forester's hut is
    /// what answers running out, and it comes later on purpose — the pressure first, the
    /// sustainable answer second, which is the argument §12.7 already makes about planting.
    /// </para>
    /// <para>
    /// <b>Permissive about where and firm about what</b>, like
    /// <see cref="PaintResidential(GridPos)"/>: a tile with nothing on it to take is simply never
    /// painted, so the shape the player gets is work that actually exists rather than a
    /// promise the village cannot keep.
    /// </para>
    /// </remarks>
    /// <summary>Whether this tile would take harvest paint — pure (D198).</summary>
    /// <remarks>
    /// <b>The preview's door, and the paint's</b> — see <see cref="CanPaintResidential"/> for why
    /// the split exists. <b>This is the brush where it matters most</b>: the mode is a filter
    /// (D90), so half the tiles under a stroke routinely refuse it, and *"the brush is set to
    /// fell trees and that is a stone seam"* is a sentence the player should be able to see
    /// coming rather than discover by clicking.
    /// </remarks>
    public PlacementVerdict CanPaintHarvest(
        GridPos tile, HarvestBrush brush = HarvestBrush.Everything)
    {
        if (!Map.Contains(tile))
        {
            return PlacementVerdict.No("That is outside the valley.");
        }

        Goods? standing = TerrainRules.Yields(Map.TerrainAt(tile));
        if (standing is null)
        {
            return PlacementVerdict.No("There is nothing standing there to take.");
        }

        // One instruction per tile (D493): a red mark is taken back with the destroy brush's
        // right-click, not painted over in orange.
        if (Zones.IsDestroy(tile))
        {
            return PlacementVerdict.No("That is marked to be destroyed — take the mark back first.");
        }

        if (IsFace(tile))
        {
            Workplace holder = FindWorkplace(Zones.WorkGroundOwner(tile))!;
            return PlacementVerdict.No(
                $"That {FaceWord(Map.TerrainAt(tile))} is the {BuildingNameFor(holder.Kind)}'s — it is "
                + "worked there, never cleared.");
        }

        Goods? takes = WhatTheBrushTakes(brush);
        return takes is not null && standing.Value != takes.Value
            ? PlacementVerdict.No(
                $"The brush is set to {Describe(brush)}, and that is {Describe(standing.Value)}.")
            : PlacementVerdict.Fine;
    }

    /// <remarks>
    /// ⭐ <b>THE MODE IS A FILTER AND IS THEN FORGOTTEN</b> (D90, Joe's call of two). A marked
    /// tile is simply marked; what a laborer gets from it is whatever is standing there. So
    /// *"clear the stone and leave the wood"* works by the wood never taking the paint, rather
    /// than by storing three layers and letting a tile be marked for a good it does not have.
    /// <para>
    /// <b>The whole test lives in <see cref="CanPaintHarvest"/></b>, so the preview under the
    /// cursor and the paint under the click are the same answer (D198).
    /// </para>
    /// </remarks>
    public PlacementVerdict PaintHarvest(GridPos tile, HarvestBrush brush = HarvestBrush.Everything)
    {
        PlacementVerdict verdict = CanPaintHarvest(tile, brush);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetHarvest(tile, true);
        return WithTheLastRockWarning(verdict, tile);
    }

    /// <summary>
    /// ⭐⭐ The same act, at the resolution the brush now works in (D336).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The VERDICT is asked of the tile and the PAINT is laid on the sub-tile</b>, and that
    /// split is the whole design. Whether ground may be painted is a question about terrain, and
    /// terrain is tiled — *a quarter of a tile is not under water on its own.* Where the player
    /// chose to paint is finer than that, and it is the only thing that got finer.
    /// </remarks>
    public PlacementVerdict PaintHarvest(SubTile at, HarvestBrush brush = HarvestBrush.Everything)
    {
        PlacementVerdict verdict = CanPaintHarvest(at.Tile, brush);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetHarvest(at, true);
        return WithTheLastRockWarning(verdict, at.Tile);
    }

    /// <summary>
    /// ⭐ The stroke that marks the last rock the village can walk to says so (`quarry.md §3.8`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A quarry is cut only into rock (D434) and a laborer clears rock for good (D84), so a valley
    /// whose reachable rock is all marked is a valley that can never quarry. **A warning, never a
    /// refusal** — D86's shape: a player who clears it anyway has decided, and now knows.
    /// </para>
    /// <para>
    /// ⛔ Asked only when the tile is rock, and it stops at the first other rock it finds — so a
    /// stroke over trees costs nothing and a valley with rock left pays for a handful of tiles.
    /// Reach is one cached field toward the founding site (<c>Cost(rock, founding)</c>), never a
    /// field per tile. It is asked at the stroke, never per tick.
    /// </para>
    /// </remarks>
    private PlacementVerdict WithTheLastRockWarning(PlacementVerdict verdict, GridPos tile)
    {
        // ⭐ ROCK AND IRON ALIKE SINCE D449 (`iron-mine.md §3.5`): any seam a trade works as a face
        // is a seam a valley can strand itself out of.
        Terrain seam = Map.TerrainAt(tile);
        if (TheTradeThatWorks(seam) is not JobKind trade || AnyOtherSeamLeftToReach(tile, seam))
        {
            return verdict;
        }

        return PlacementVerdict.Yes(
            $"This is the last {FaceWord(seam)} the village can reach. Cleared, it is gone for good — "
            + $"and {ABuildingFor(trade)} can only be cut into {Describe(seam)}.");
    }

    /// <summary>The trade that works this seam as a face, or null — the first by id.</summary>
    private JobKind? TheTradeThatWorks(Terrain seam)
    {
        for (int id = 0; id < JobsCatalog.Count; id++)
        {
            if (JobsCatalog.FaceOf((JobKind)id) == seam)
            {
                return (JobKind)id;
            }
        }

        return null;
    }

    /// <summary>Whether any of this seam the village can walk to is left unmarked, besides this tile.</summary>
    private bool AnyOtherSeamLeftToReach(GridPos except, Terrain seam)
    {
        for (int i = 0; i < Map.Tiles.Count; i++)
        {
            if (Map.Tiles[i] != seam)
            {
                continue;
            }

            GridPos at = Zones.PositionOf(i);
            if (at != except
                && !Zones.IsHarvest(at)
                && !Zones.IsDestroy(at)
                && TravelCost.Cost(at, Map.FoundingSite) != TravelCostField.Unreachable)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The good a brush setting will accept, or null for "anything".</summary>
    private static Goods? WhatTheBrushTakes(HarvestBrush brush) => brush switch
    {
        HarvestBrush.Trees => Goods.Logs,
        HarvestBrush.Stone => Goods.Stone,
        HarvestBrush.Iron => Goods.Iron,
        _ => null,
    };

    private static string Describe(HarvestBrush brush) => brush switch
    {
        HarvestBrush.Trees => "fell trees",
        HarvestBrush.Stone => "clear stone",
        HarvestBrush.Iron => "dig iron",
        _ => "clear everything",
    };

    // ⭐ Was a switch naming three goods; the words live in the row now (D210). The fallback to
    // the good's own name is preserved inside `SourceNameOf`, so every sentence this writes is
    // unchanged.
    private string Describe(Goods goods) => GoodsCatalog.SourceNameOf(goods);

    /// <summary>
    /// ⛔⛔ Take the harvest mark off ground a building now stands on — <b>and this
    /// is NOT a reversal of D127</b> (D344).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, at an orange smudge he had not painted: *"is that the area the laborers cleared to
    /// be able to build the gatherers hut? i didnt mark it for harvest… lets solve for this
    /// thing that shouldn't even show up."*</b> D100 paints a tile for harvest when a building is
    /// marked on ground that yields something, so the laborers clear the site — *the village
    /// asked for that, not the player* — and until now **nothing ever took it off again.**
    /// </para>
    /// <para>
    /// ⛔ <b>D127 is the reason this needs an argument at all.</b> That decision — Joe's
    /// — is that cleared painted ground keeps its mark, because *"with regrowth, a bare
    /// painted tile is not finished work, it is work that is waiting."* **That reasoning is about
    /// ground that will grow back.** Nothing grows back under a building: the tile is occupied
    /// for as long as the building stands, so a harvest mark on it can never again mean work
    /// waiting. ⭐ *It is inert, and that is why removing it needs no provenance and cannot
    /// erase a standing order the player meant.*
    /// </para>
    /// <para>
    /// ⚠️ <b>Every covered tile, not just the anchor</b>, though D100 only ever paints
    /// the anchor. The superset is free and it is correct: none of a building's ground can be
    /// harvested while it stands there.
    /// </para>
    /// </remarks>
    private void RetireTheClearingMark(Footprint shape)
    {
        foreach (GridPos tile in shape.CoveredTiles())
        {
            Zones.SetHarvest(tile, false);
        }
    }

    /// <summary>Un-paint a tile the village had meant to clear.</summary>
    public bool EraseHarvest(GridPos tile) => Zones.SetHarvest(tile, false);

    /// <summary>Rub out one sub-tile of the marking (D336).</summary>
    public bool EraseHarvest(SubTile at) => Zones.SetHarvest(at, false);

    // ---------------------------------------------------------------
    //  The destroy brush (D493, `specs/destroy-brush.md §3.1–§3.2`)
    // ---------------------------------------------------------------

    /// <summary>What the destroy brush takes: a tree, a sapling, a rock or an iron seam.</summary>
    public static bool IsDestroyable(Terrain terrain) =>
        terrain is Terrain.Forest or Terrain.Sapling or Terrain.Rock or Terrain.IronDeposit;

    /// <summary>Whether this tile would take the destroy brush — pure (D198), the preview's door and the paint's.</summary>
    /// <remarks>
    /// <b>The red brush MARKS; the village does the work</b> (Joe's call, D491 — D100's rule: the
    /// village clears the ground, not the player). Refused: outside, a tile something stands on,
    /// a quarry's or mine's working face, and ground with nothing on it to destroy (water and a
    /// field included — taking a farm's ground back already returns it to grass).
    /// </remarks>
    public PlacementVerdict CanPaintDestroy(GridPos tile)
    {
        if (!Map.Contains(tile))
        {
            return PlacementVerdict.No("That is outside the valley.");
        }

        if (SomethingStandsAt(tile))
        {
            return PlacementVerdict.No("Something stands there — demolish it first.");
        }

        if (IsFace(tile))
        {
            Workplace holder = FindWorkplace(Zones.WorkGroundOwner(tile))!;
            return PlacementVerdict.No(
                $"That {FaceWord(Map.TerrainAt(tile))} is the {BuildingNameFor(holder.Kind)}'s — take it back "
                + "from the building first.");
        }

        return IsDestroyable(Map.TerrainAt(tile))
            ? PlacementVerdict.Fine
            : PlacementVerdict.No("There is nothing there to destroy.");
    }

    /// <summary>Mark one tile for the village to destroy what stands on it.</summary>
    public PlacementVerdict PaintDestroy(GridPos tile)
    {
        PlacementVerdict verdict = CanPaintDestroy(tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        // ⭐ The red brush overrides the orange (D493): one instruction per tile, the later one —
        // a tree marked both to fell and to destroy would ask a laborer to keep the logs and lose them.
        Zones.SetHarvest(tile, false);
        Zones.SetDestroy(tile, true);
        return WithTheLastRockWarning(verdict, tile);
    }

    /// <summary>The same at the brush's resolution (D336): the verdict of the tile, the mark on the sub-tile.</summary>
    public PlacementVerdict PaintDestroy(SubTile at)
    {
        PlacementVerdict verdict = CanPaintDestroy(at.Tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetHarvest(at, false);
        Zones.SetDestroy(at, true);
        return WithTheLastRockWarning(verdict, at.Tile);
    }

    /// <summary>Take a destroy mark back off one tile.</summary>
    public bool EraseDestroy(GridPos tile) => Zones.SetDestroy(tile, false);

    /// <summary>Take a destroy mark back off one sub-tile (D336).</summary>
    public bool EraseDestroy(SubTile at) => Zones.SetDestroy(at, false);

    /// <summary>
    /// ⭐ Destroy what stands on a tile — <b>the goods are lost, and the ground is laid bare</b>
    /// (Joe, B4: *"the village loses the goods"*; *"trees do not grow back"*). A laborer's work,
    /// called when their errand ends (<c>BehaviorSystem</c>, <c>Clearing</c>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>No counter moves</b>: not <see cref="LogsEverFelled"/>, not <see cref="StoneEverDug"/>,
    /// not <see cref="IronEverDug"/>. The quarry and the smith are earned by digging (`quarry.md
    /// §3.2`); a brush that unlocked them by deleting seams would be a shortcut round the knowledge
    /// tree (Non-Negotiable 1, DESIGN §2.7).
    /// </para>
    /// <para>
    /// Laid bare, the tile never seeds again (<see cref="GeneratedMap.IsLaidBare"/>) until a
    /// forester plants it. On a farm's ground it is ploughed at once, as a felled farm tree is
    /// (D491). The mark retires through <see cref="SetTerrain"/>: grass has nothing to destroy.
    /// </para>
    /// </remarks>
    /// <returns>Whether anything was destroyed — false if the tile had nothing left on it.</returns>
    public bool Destroy(GridPos tile)
    {
        if (!IsDestroyable(Map.TerrainAt(tile)))
        {
            Zones.SetDestroy(tile, false);
            return false;
        }

        SetTerrain(tile, Terrain.Grass);
        Map.LayBare(tile);

        if (IsFarmGround(tile))
        {
            Zones.SetHarvest(tile, false);
            Plough(tile);
        }

        return true;
    }

    /// <summary>
    /// Un-paint a tile, and pull down the house standing on it. Returns the household turned out.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE BRUSH IS THE ONLY CONTROL HOUSING HAS, AND THAT IS NOW TRUE IN BOTH DIRECTIONS</b>
    /// (Joe, 2026-08-26): *"houses should not be relocatable. The way to demolish a house is to
    /// 'unpaint' the residential area underneath. And then the user paints another area to
    /// 'relocate' houses."* D42 settled that the player paints the neighbourhood and the sim picks
    /// the tile — so **the removal control has to be the brush too**, or housing would be the one
    /// thing you place with one tool and unplace with another. <b>A house is the one building the
    /// player never sited, so it is the one building they should not have to move by hand.</b>
    /// </para>
    /// <para>
    /// <b>⛔ THIS OVERTURNS WHAT THIS METHOD USED TO SAY, AND THE OBJECTION IT MADE WAS RIGHT:</b>
    /// <em>"Erasing is about where the village may build next, not a demolition order. Pulling
    /// houses down because somebody adjusted a brush would be a cruel reading of an undo."</em>
    /// **That is correct about an accident and wrong about an intent** — so the difference is made
    /// visible in the view rather than argued away here: erasing over occupied ground warns, names
    /// how many households it would turn out, and takes a second deliberate action (the arming
    /// pattern the demolish brush already uses).
    /// </para>
    /// <para>
    /// <b>⭐ "Relocating" a neighbourhood then needs no new mechanism at all</b> — unpaint here,
    /// paint there, and <c>HouseholdSystem.HouseTheRoofless</c> re-sites the family on whatever
    /// painted ground remains, exactly as it does for a new couple. **The timber is refunded at
    /// <c>demolition_returns_percent</c> like any other demolition**, so moving a neighbourhood
    /// costs half its houses — which is what keeps it a decision rather than a free redraw.
    /// </para>
    /// </remarks>
    public Household? EraseResidential(GridPos tile)
    {
        Zones.SetResidential(tile, false);

        Household? turnedOut = HouseholdAt(tile);
        if (turnedOut is null)
        {
            return null;
        }

        // ⭐⭐ MARKED, NOT LEVELLED (Joe, 2026-08-26). Unpainting is an *instruction*, and a
        // builder carries it out over the following seasons — *"reverse-construction, essentially."*
        // **The family lives there until the crew arrive**, which is what makes repainting a real
        // undo rather than a condolence.
        MarkDemolition(tile);
        return turnedOut;
    }
}
