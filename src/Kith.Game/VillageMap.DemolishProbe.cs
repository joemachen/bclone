using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>The probe's <c>demolish:</c> line (D782).</remarks>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ THE TOOLS FIND WHAT IS DRAWN (D782, Joe: <i>"the game isnt letting me demolish this stockpile … it says there's nothing
    /// to pull down"</i>): a pile marked a quarter-tile off a tile's centre, and Demolish clicked on its drawing over the
    /// neighbouring tile — the part its footprint does not claim (D319's centre rule) — must cancel it, as a click there already
    /// opens its card (D338).
    /// </summary>
    internal string TheDemolishFindsWhatIsDrawn()
    {
        SimWorld world = _world!;
        if (world.BuildingsCatalog.ThatStores(StoreKind.Pile) is not BuildingKind pile)
        {
            return "[widths] demolish: ⛔ no building stores a pile";
        }

        GridPos founding = world.Map.FoundingSite;
        Fixed off = Fixed.FromRatio(72, 100);
        // ⚠️ A pile is free (it owes nothing to raise), so marking one puts it up at once, a store, never a site — and
        // comes down at once (`MarkDemolition`'s no-work arm). The first mark allowed is the one; the loop stops on it.
        StoreBuilding? site = null;
        int storesBefore = world.StoreBuildings.Count;
        bool allowed = false;
        for (int r = 3; r <= 12 && !allowed; r++)
        {
            for (int dy = -r; dy <= r && !allowed; dy++)
            {
                for (int dx = -r; dx <= r && !allowed; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r)
                    {
                        continue;
                    }

                    var at = new Point(Fixed.FromInt(founding.X + dx) + off, Fixed.FromInt(founding.Y + dy) + off);
                    allowed = world.GroundIsClearAt(at.ToTile()) && world.Mark(pile, at).Allowed;
                }
            }
        }

        if (world.StoreBuildings.Count == storesBefore + 1 && world.StoreBuildings[^1].Kind == StoreKind.Pile)
        {
            site = world.StoreBuildings[^1];
        }

        if (site is null)
        {
            return $"[widths] demolish: ⛔ a pile marked near the founding did not stand at once (allowed {allowed}, "
                + $"stores {storesBefore} → {world.StoreBuildings.Count}, workplaces {world.Workplaces.Count})";
        }

        Point origin = site.Footprint.Origin;
        GridPos anchor = origin.ToTile();
        Point onTheDrawing = origin + new Point(Fixed.FromRatio(4, 10), Fixed.FromRatio(4, 10));
        Vector2 screen = ToScreen(onTheDrawing);
        Vector2 inView = ToTile(screen);
        var rounded = new GridPos(Mathf.RoundToInt(inView.X), Mathf.RoundToInt(inView.Y));
        string? fault = null;
        if (!site.Footprint.Covers(onTheDrawing) || rounded == anchor)
        {
            fault = $"the pose missed: {onTheDrawing} on the pile {site.Footprint.Covers(onTheDrawing)}, its tile {rounded} against the anchor {anchor}";
        }

        (MapTool tool, BuildingKind? building, HarvestBrush? harvest, int groundFor, int brush) =
            (Tool, _building, _harvestMode, _groundFor, _brush);
        try
        {
            SetTool(MapTool.Demolishing);
            PlaceOrPullDown(screen);
        }
        finally
        {
            SetTool(tool, building, harvest, groundFor, brush);
        }

        if (world.StoreBuildings.Contains(site))
        {
            fault ??= $"Demolish on the pile's drawing over {rounded} left it standing (its own tile is {anchor})";
            world.Demolish(site);
        }

        return fault is null
            ? $"[widths] demolish: ✅ a pile marked at {origin} is cancelled by Demolish on its "
                + $"drawing over {rounded}, not its own tile {anchor}"
            : $"[widths] demolish: ⛔ {fault}";
    }

    /// <summary>
    /// ⭐ BETWEEN TWO DRAWINGS, THE NEARER (D1022, Joe: <i>"i couldn't demolish the well by the smithy - it chose the smithy
    /// when i clicked on the well."</i>): two piles a quarter-tile apart — A at x + 0.30, owning tile x; B at x + 1.55,
    /// owning x + 1 — and Demolish clicked at x + 0.97, on neither drawing. That rounds to A's tile, and B is drawn nearer
    /// (0.08 against 0.17): B comes down and A stands.
    /// </summary>
    internal string TheDemolishTakesTheNearerDrawing()
    {
        SimWorld world = _world!;
        if (world.BuildingsCatalog.ThatStores(StoreKind.Pile) is not BuildingKind pile)
        {
            return "[widths] demolish between: ⛔ no building stores a pile";
        }

        GridPos founding = world.Map.FoundingSite;
        Fixed half = Fixed.FromRatio(1, 2);
        StoreBuilding? a = null;
        StoreBuilding? b = null;
        for (int r = 3; r <= 14 && b is null; r++)
        {
            for (int dy = -r; dy <= r && b is null; dy++)
            {
                for (int dx = -r; dx <= r && b is null; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r
                        || !world.GroundIsClearAt(new GridPos(founding.X + dx, founding.Y + dy))
                        || !world.GroundIsClearAt(new GridPos(founding.X + dx + 1, founding.Y + dy)))
                    {
                        continue;
                    }

                    Fixed x = Fixed.FromInt(founding.X + dx);
                    Fixed y = Fixed.FromInt(founding.Y + dy) + half;
                    int before = world.StoreBuildings.Count;
                    if (!world.Mark(pile, new Point(x + Fixed.FromRatio(30, 100), y)).Allowed || world.StoreBuildings.Count != before + 1)
                    {
                        continue;
                    }

                    a = world.StoreBuildings[^1];
                    if (world.Mark(pile, new Point(x + Fixed.FromRatio(155, 100), y)).Allowed && world.StoreBuildings.Count == before + 2)
                    {
                        b = world.StoreBuildings[^1];
                    }
                    else
                    {
                        world.Demolish(a);
                        a = null;
                    }
                }
            }
        }

        if (a is null || b is null)
        {
            return "[widths] demolish between: ⛔ no ground near the founding took two piles a quarter-tile apart";
        }

        Point gap = new(a.Footprint.Origin.X + Fixed.FromRatio(67, 100), a.Footprint.Origin.Y);
        Vector2 screen = ToScreen(gap);
        Vector2 inView = ToTile(screen);
        var rounded = new GridPos(Mathf.RoundToInt(inView.X), Mathf.RoundToInt(inView.Y));
        string? fault = null;
        if (world.WhatStandsUnder(gap) is not null || !a.Footprint.Covers(rounded))
        {
            fault = $"the pose missed: {gap} under {world.WhatStandsUnder(gap)}, rounding to {rounded}, A's {a.Footprint.Covers(rounded)}";
        }

        (MapTool tool, BuildingKind? building, HarvestBrush? harvest, int groundFor, int brush) =
            (Tool, _building, _harvestMode, _groundFor, _brush);
        try
        {
            SetTool(MapTool.Demolishing);
            PlaceOrPullDown(screen);
        }
        finally
        {
            SetTool(tool, building, harvest, groundFor, brush);
        }

        bool aStands = world.StoreBuildings.Contains(a);
        bool bStands = world.StoreBuildings.Contains(b);
        if (!aStands || bStands)
        {
            fault ??= $"Demolish in the gap took {(aStands ? "" : "A (the tile's owner, drawn further) ")}{(bStands ? "" : "B")}"
                + $"{(bStands ? "nothing of B" : "")}";
        }

        foreach (StoreBuilding left in new[] { a, b })
        {
            if (world.StoreBuildings.Contains(left))
            {
                world.Demolish(left);
            }
        }

        return fault is null
            ? $"[widths] demolish between: ✅ Demolish at {gap}, on neither pile and rounding to A's tile {rounded}, took B "
                + $"at {b.Footprint.Origin} (drawn nearer), not A at {a.Footprint.Origin}"
            : $"[widths] demolish between: ⛔ {fault}";
    }
}
