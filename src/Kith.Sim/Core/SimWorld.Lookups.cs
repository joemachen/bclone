using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>Whether any of the four tiles around this one is the ground named.</summary>
    /// <remarks>
    /// <b>Orthogonal, not diagonal</b>, and the same shape as <c>RegrowthSystem.TouchesWood</c> —
    /// which is the only other adjacency question in the sim, so the two agree about what
    /// "touching" means rather than each deciding for itself.
    /// </remarks>
    private bool Touches(GridPos position, Terrain terrain)
    {
        return Is(position.X + 1, position.Y) || Is(position.X - 1, position.Y)
            || Is(position.X, position.Y + 1) || Is(position.X, position.Y - 1);

        bool Is(int x, int y)
        {
            var at = new GridPos(x, y);
            return Map.Contains(at) && Map.TerrainAt(at) == terrain;
        }
    }

    /// <summary>What the village calls a kind of ground, for a refusal a person can act on.</summary>
    private static string NameOfTerrain(Terrain terrain) => terrain switch
    {
        Terrain.Water => "water",
        Terrain.Forest => "woodland",
        Terrain.Rock => "stone",
        Terrain.IronDeposit => "an iron seam",
        _ => terrain.ToString().ToLowerInvariant(),
    };

    /// <summary>What kind of building stands on a tile, or null.</summary>
    public BuildingKind? WhatStandsAt(GridPos tile)
    {
        if (StoreAt(tile) is StoreBuilding store)
        {
            return BuildingKindOf(store);
        }

        if (LibraryCovering(tile) is Library library)
        {
            return library.Kind;
        }

        if (TownHallCovers(tile))
        {
            return BuildingKind.TownHall;
        }

        if (WellCovering(tile) is Well well)
        {
            return well.Kind;
        }

        if (MonumentCovering(tile) is Monument monument)
        {
            return monument.Kind;
        }

        if (PenCovering(tile) is Pen pen)
        {
            return pen.Kind;
        }

        if (StandingWorkplaceCovering(tile) is Workplace workplace)
        {
            return BuildingKindOf(workplace);
        }

        return null;
    }

    /// <summary>
    /// The building a store was raised as — <see cref="StoreBuilding.RaisedAs"/>, or, for the
    /// founders' stores that were never raised, the row that stores its kind (D455).
    /// </summary>
    public BuildingKind? BuildingKindOf(StoreBuilding store)
    {
        ArgumentNullException.ThrowIfNull(store);

        return store.RaisedAs ?? BuildingsCatalog.ThatStores(store.Kind);
    }

    /// <summary>
    /// The building a workplace stands in — <see cref="Workplace.RaisedAs"/> when it was raised as something other than its
    /// trade's own building (a marketer's stall, W14), and its trade's <c>works_at</c> otherwise. ⭐ The one door: every
    /// question about a standing workplace's building (its row, its door, its seam, its name) asks this, so a trade that
    /// works at two buildings is never read as the first.
    /// </summary>
    public BuildingKind? BuildingKindOf(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        return workplace.RaisedAs ?? JobsCatalog.WorksAt(workplace.Kind);
    }

    /// <summary>What the building on a tile is called, or "it".</summary>
    /// <summary>
    /// ⭐ Where a villager arriving on this tile should STAND — the <see cref="Point"/> of whatever
    /// stands there, or nothing if the tile is bare ground (gridless slice 3, D354).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A free-placed hut stands at (3.3, 7.6); its anchor tile's centre is (3.5, 7.5). Before this
    /// slice every arrival stood at the centre, half a tile from the door of the thing they had
    /// walked to. The walk is still tile to tile through the cost field; this is only the last
    /// step, asked once per journey at arrival, never per tick.
    /// </para>
    /// <para>
    /// Asked in the order <see cref="WhatStandsAt"/> asks, so a market — a store and a stall at one
    /// position (D36's seam) — answers with one point rather than two. A home is asked last because
    /// a house never shares a tile with anything else (<c>CanBuildAt</c> refuses the ground).
    /// </para>
    /// </remarks>
    public Point? StandingPlaceAt(GridPos tile)
    {
        if (StoreAt(tile) is StoreBuilding store)
        {
            return store.Position;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Footprint.Covers(tile))
            {
                return Workplaces[i].Position;
            }
        }

        if (LibraryCovering(tile) is Library library)
        {
            return library.Position;
        }

        if (TownHall is { } hall && TownHallCovers(tile))
        {
            return hall.Position;
        }

        if (WellCovering(tile) is Well well)
        {
            return well.Position;
        }

        if (MonumentCovering(tile) is Monument monument)
        {
            return monument.Position;
        }

        if (PenCovering(tile) is Pen pen)
        {
            return pen.Position;
        }

        return HouseholdAt(tile)?.HomePosition;
    }

    /// <summary>
    /// ⭐ The workplace half of a building that is a store too — a barn, a market, a market stall, a trading post — or null (D1388). Both
    /// halves are raised on the one <see cref="Point"/>, and nothing else may stand there, so the point is the pairing.
    /// </summary>
    internal Workplace? TheWorkplaceIn(StoreBuilding store)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is null && Workplaces[i].Position == store.Position)
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>The store half of a building that is a workplace too, or null: <see cref="TheWorkplaceIn"/>, asked from the other side (D1389). A site has none.</summary>
    internal StoreBuilding? TheStoreIn(Workplace workplace) =>
        workplace.IsSite ? null : StoreBuildings.Find(s => s.Position == workplace.Position);

    /// <summary>
    /// ⭐ A save from before D1389 may hold two names for one building: a rename changed only the half whose card it was typed on. Read,
    /// both halves take the name that was typed.
    /// </summary>
    /// <remarks>⛔ Only where one was: two different typed names are left as they are, since nothing saved says which came later.</remarks>
    private void GiveBothHalvesTheTypedName()
    {
        foreach (StoreBuilding store in StoreBuildings)
        {
            if (TheWorkplaceIn(store) is not Workplace work || (store.GivenName is null) == (work.GivenName is null))
            {
                continue;
            }

            string typed = store.GivenName ?? work.GivenName!;
            Log(LogLevel.Info, "save", $"{store.BornAs} was called {typed} on one of its two cards: both say it now.");
            store.Rename(typed);
            work.Rename(typed);
        }
    }

    /// <summary>
    /// ⭐ A save from before D1388 may hold a building whose store was moved and whose workplace was left on the old ground. Read, the
    /// workplace joins its store (`move-revamp.md §6`).
    /// </summary>
    /// <remarks>
    /// ⛔ Only where there is nothing to guess: a store stands on its very point and faces another way; or none does, and one store alone
    /// — of the same kind, born with the same name on the same tick — stands without a workplace. Anything else is left as it was saved.
    /// </remarks>
    private void PutSplitBuildingsTogether()
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace left = Workplaces[i];
            if (left.IsSite || BuildingKindOf(left) is not BuildingKind kind || BuildingsCatalog.StoresAs(kind) is null)
            {
                continue;
            }

            // Turned where it stood: the store on the same point, facing another way.
            StoreBuilding? its = TheStoreIn(left);
            if (its is null)
            {
                List<StoreBuilding> gone = StoreBuildings.FindAll(s => BuildingKindOf(s) == kind && s.BornAs == left.BornAs
                    && s.RaisedAtTick == left.RaisedAtTick && TheWorkplaceIn(s) is null);
                its = gone.Count == 1 ? gone[0] : null;
            }

            if (its is null || (its.Position == left.Position && its.Facing == left.Facing))
            {
                continue;
            }

            Log(LogLevel.Info, "save", $"{left.Name}'s workplace stood at {left.Position} and its store at {its.Position}: put together at the store.");
            left.MoveTo(its.Position, its.Facing);
            left.RaisedFromSiteId = its.RaisedFromSiteId;
            StandingChanged();
            TravelCost.Forget();
        }
    }

    public string NameOnTheTile(GridPos tile) => NameOfWhatStandsAt(tile);

    private string NameOfWhatStandsAt(GridPos tile)
    {
        if (StoreAt(tile) is StoreBuilding store)
        {
            return store.Name;
        }

        if (LibraryCovering(tile) is Library library)
        {
            return library.Name;
        }

        if (TownHall is { } civic && TownHallCovers(tile))
        {
            return civic.Name;
        }

        if (WellCovering(tile) is Well well)
        {
            return well.Name;
        }

        if (MonumentCovering(tile) is Monument monument)
        {
            return monument.Name;
        }

        if (PenCovering(tile) is Pen pen)
        {
            return pen.Name;
        }

        if (StandingWorkplaceCovering(tile) is Workplace workplace)
        {
            return workplace.Name;
        }

        // A house and a site have names too (D383's "that would wall off X" needs them).
        if (HouseholdAt(tile) is Household home)
        {
            return $"the {home.Name} house";
        }

        if (WorkplaceCovering(tile) is Workplace site)
        {
            return site.Name;
        }

        return "it";
    }

    /// <summary>The store standing on a tile, or null.</summary>
    /// <summary>
    /// ⭐⭐ The five footprint-aware finders every "what is on this tile?" question goes through (D326).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ TWELVE METHODS WERE ASKING THIS QUESTION AND ONLY ONE KNEW ABOUT FOOTPRINTS.</b>
    /// <c>SomethingStandsAt</c> was converted in D321 and D325; its siblings were not, so a
    /// longhouse could be seen by the placement rules and be invisible to selection, demolition,
    /// naming and shelter on two of its three tiles.
    /// </para>
    /// <para>
    /// ⛔⛔ <b><c>MarkDemolition</c> disagreed with ITSELF</b>: <c>FacingOfWhatStandsAt</c> found the
    /// building and <c>NameOfWhatStandsAt</c> two lines later did not, so it answered *"There is
    /// nothing there to pull down"* about a building whose angle it had just measured.
    /// </para>
    /// <para>
    /// ⭐ <b>One finder per collection, and every caller goes through them</b> — the half-conversion
    /// has now happened twice, and it happened because each site owned its own loop.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>AND D326 ONLY GOT HALFWAY: TEN CALLERS STILL WALKED THEIR OWN COLLECTIONS</b>, found
    /// while scoping free placement (D328). Only <see cref="StoreAt"/> and <see cref="HouseholdAt"/>
    /// were actually being reused. <b>The one that mattered was <c>MoveWhatStandsAt</c>, which
    /// compared <c>Position ==</c></b> — harmless on a tile grid and <em>silently never true</em>
    /// the moment a position is a 64-bit fraction. *A half-conversion that is about to become a
    /// continuous coordinate is a bug with a fuse on it.*
    /// </para>
    /// <para>
    /// ⚠️ <b>Workplaces need FOUR finders, not one, because a workplace has four lives</b> — any at
    /// all (occupancy), standing and finished (naming, demolition, moving), an unfinished site, and
    /// a demolition site. **Named rather than given a boolean**, because a caller passing
    /// <c>false</c> does not say which question it is asking.
    /// </para>
    /// </remarks>
    public Workplace? WorkplaceCovering(GridPos tile)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Footprint.Covers(tile))
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>The finished workplace standing on a tile — not a site. </summary>
    public Workplace? StandingWorkplaceCovering(GridPos tile)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Footprint.Covers(tile) && !Workplaces[i].IsSite)
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    public Library? LibraryCovering(GridPos tile)
    {
        for (int i = 0; i < Libraries.Count; i++)
        {
            if (Libraries[i].Footprint.Covers(tile))
            {
                return Libraries[i];
            }
        }

        return null;
    }

    public bool TownHallCovers(GridPos tile) => TownHall?.Footprint.Covers(tile) == true;

    /// <summary>
    /// The nearest well within <c>home_well_reach_tiles</c> of a tile, by the one cost field, and
    /// how many tiles' walk it is — or null (D427).
    /// </summary>
    /// <remarks>
    /// ⭐ <b>One answer for the trip, the siting term, the daily walks and the card</b>, so the
    /// four cannot disagree about which well a household uses or whether it is in reach. Ties go
    /// to the earlier-placed well: the list is walked in order and only a strictly shorter walk
    /// replaces the best.
    /// </remarks>
    public Well? NearestWell(GridPos from, out int tiles)
    {
        Well? best = null;
        tiles = int.MaxValue;
        for (int i = 0; i < Wells.Count; i++)
        {
            // A well that has fallen in draws no water (`building-condition.md §4.5`).
            if (Wells[i].Closed)
            {
                continue;
            }

            int cost = TravelCost.Cost(from, Wells[i].Tile);
            if (cost == TravelCostField.Unreachable)
            {
                continue;
            }

            int walk = cost / TravelCostField.BaseTileCost;
            if (walk <= Config.HomeWellReachTiles && walk < tiles)
            {
                tiles = walk;
                best = Wells[i];
            }
        }

        return best;
    }

    /// <summary>The monument standing on a tile, or null (W12).</summary>
    public Monument? MonumentCovering(GridPos tile)
    {
        for (int i = 0; i < Monuments.Count; i++)
        {
            if (Monuments[i].Footprint.Covers(tile))
            {
                return Monuments[i];
            }
        }

        return null;
    }

    /// <summary>The holding pen standing on a tile, or null (`specs/holding-pen.md`).</summary>
    public Pen? PenCovering(GridPos tile)
    {
        for (int i = 0; i < Pens.Count; i++)
        {
            if (Pens[i].Footprint.Covers(tile))
            {
                return Pens[i];
            }
        }

        return null;
    }

    /// <summary>The pen with this id, or null when it is gone.</summary>
    public Pen? FindPen(int id)
    {
        for (int i = 0; i < Pens.Count; i++)
        {
            if (Pens[i].Id == id)
            {
                return Pens[i];
            }
        }

        return null;
    }

    /// <summary>The well standing on a tile, or null (D427).</summary>
    public Well? WellCovering(GridPos tile)
    {
        for (int i = 0; i < Wells.Count; i++)
        {
            if (Wells[i].Footprint.Covers(tile))
            {
                return Wells[i];
            }
        }

        return null;
    }

    public StoreBuilding? StoreAt(GridPos tile)
    {
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Footprint.Covers(tile))
            {
                return StoreBuildings[i];
            }
        }

        return null;
    }

    /// <summary>The household whose house stands on a tile, or null.</summary>
    public Household? HouseholdAt(GridPos tile)
    {
        for (int i = 0; i < Households.Count; i++)
        {
            if (HomeFootprintOf(Households[i]) is Footprint home && home.Covers(tile))
            {
                return Households[i];
            }
        }

        return null;
    }

    /// <summary>Distance from a tile to the nearest place anyone forages.</summary>
    private int NearestForageDistance(GridPos from)
    {
        int nearest = int.MaxValue;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Kind != JobKind.Forager)
            {
                continue;
            }

            int distance = from.ManhattanDistanceTo(Workplaces[i].Tile);
            if (distance < nearest)
            {
                nearest = distance;
            }
        }

        return nearest == int.MaxValue ? 0 : nearest;
    }

    /// <summary>
    /// Where "the village" is, for anything that needs one point to measure from.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The first household that has actually got a roof — <b>not merely the first
    /// household</b>. At the founding they all exist and none of them are anywhere yet
    /// (D70), and <em>"where is the village?"</em> then has exactly one honest answer: where
    /// they landed.
    /// </para>
    /// <para>
    /// <b>One method because two callers wanted it</b> — reachability in
    /// <see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/> and the placement ring the map draws. They had the same
    /// three lines each, which is the shape D57 spent a session deleting: a rule written
    /// twice is a rule that gets corrected once.
    /// </para>
    /// </remarks>
    public GridPos FirstHomeOrFoundingSite()
    {
        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].HomeTile is GridPos standing)
            {
                return standing;
            }
        }

        return Map.FoundingSite;
    }
}
