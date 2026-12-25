using System.Reflection;
using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class Main
{
    /// <summary>
    /// ⭐ The probe's line for every building's site, raised as the game raises it (A622). ⚠️ <c>site frame:</c> hands the drawing each
    /// look and never asked a site for one, so it stayed green from A565 while no trade's building ever went up as its frame: a site's own
    /// trade is the builders' until it stands. So: on a copy of the village the sim's own <c>RaiseSiteFor</c> puts up a site of every kind
    /// with a row, and its <c>RaiseFinished</c> the building; the site is framed as the building will stand — its look and its colour — and
    /// keeps the box exactly where the building is no roof over walls.
    /// </summary>
    private string TheSitesGoUpAsTheyWillStand()
    {
        System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(_loop, "probe", "probe", "probe");
        SimWorld copy = Kith.Sim.Persistence.SaveGame.Load(
            System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), _loop.World.Config, null).World;

        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        if (typeof(SimWorld).GetMethod("RaiseSiteFor", any) is not { } raiseSite || typeof(SimWorld).GetMethod("RaiseFinished", any) is not { } raiseFinished)
        {
            return "[widths] building stages: ⛔ the sim raises its sites or its buildings by another name now, so nothing here was asked";
        }

        Point at = Point.CentreOf(copy.Map.FoundingSite);
        var faults = new List<string>();
        var framed = new List<BuildingKind>();
        var boxed = new List<BuildingKind>();
        int trades = 0, sides = 0;
        bool wasOn = _map.PaintsBuildings;
        _map.ShowWatercolour(true);
        foreach (BuildingKind kind in Enum.GetValues<BuildingKind>())
        {
            // A house is moved into, not raised with the rest; a bridge, a fence and a road are no building on its own ground.
            bool house = kind is BuildingKind.Home or BuildingKind.Cottage or BuildingKind.Manor;
            if (copy.BuildingsCatalog[kind] is null || kind is BuildingKind.PastureFence || kind.ToString().Contains("Bridge"))
            {
                continue;
            }

            try
            {
                object?[] asked = raiseSite.GetParameters().Select(p => p.Name switch
                {
                    "kind" => kind,
                    "position" => at,
                    "name" => $"the probe's {kind}",
                    "recipe" => copy.BuildingsCatalog.RecipeOf(kind),
                    "forHouseholdId" => 0,
                    _ => p.HasDefaultValue ? p.DefaultValue : null,
                }).ToArray();
                object? raised = raiseSite.Invoke(copy, asked);
                Workplace site = copy.Workplaces.Last(w => ReferenceEquals(w.Construction, raised));
                (RoofLook Look, Color Colour)? shown = _map.FramedAs(copy, site);

                bool drawn = shown is not null && _map.DrawTheSiteFrame(copy, site, site.Construction!, site.ExtentWidth * 0.8f, site.ExtentHeight * 0.8f, 0, false, 1f);
                if (drawn != shown is not null)
                {
                    faults.Add($"a {kind}'s site goes up as {shown!.Value.Look.Form} and its frame is not drawn");
                }

                (RoofLook Look, Color Colour)? stands = null;
                if (!house)
                {
                    int workplaces = copy.Workplaces.Count, stores = copy.StoreBuildings.Count;
                    raiseFinished.Invoke(copy, new object?[] { kind, at, $"the probe's {kind}", default(Angle), site.Id });
                    // The end of its plot it went up at is the end it stands at, and a building nobody saw go up keeps its own.
                    // ⚠️ A barn or a trading post is two: its workplace is asked first, and its store is the one drawn.
                    var up = copy.Workplaces.Skip(workplaces).Select(w => (Of: (object)w, w.Id, On: w.Tile))
                        .Concat(copy.StoreBuildings.Skip(stores).Select(b => (Of: (object)b, b.Id, On: b.Position.ToTile()))).ToList();
                    foreach ((object of, int id, GridPos on) in drawn ? up : new())
                    {
                        int by = _map.LaidOutBy(of, id, 1, on), unseen = _map.LaidOutBy(new object(), id, 1, new GridPos(on.X + 1, on.Y));
                        sides += by == site.Id && unseen == id ? 1 : 0;
                        if (by != site.Id || unseen != id)
                        {
                            faults.Add($"a {kind} built as {site.Id} stands laid out by {by}, and one nobody saw go up by {unseen}, not its own {id}");
                        }
                    }

                    if (copy.Workplaces.Count > workplaces && VillageMap.WorkplaceLookOf(copy.Workplaces[^1]) is { Form: not RoofForm.ByItsStore } look)
                    {
                        stands = (look, SimWorld.IsOrchard(copy.Workplaces[^1]) ? VillageMap.OrchardRoof : VillageMap.ColourOf(copy.Workplaces[^1].Kind));
                        trades += VillageMap.RaisedAsAFrame(look.Form) ? 1 : 0;
                    }
                    else if (copy.StoreBuildings.Count > stores && VillageMap.StoreLookOf(copy.StoreBuildings[^1].Kind, kind) is RoofLook store)
                    {
                        stands = (store, VillageMap.ColourOf(copy.StoreBuildings[^1].Kind));
                    }
                }

                if (stands is null && (house || kind is BuildingKind.Library or BuildingKind.GreatLibrary or BuildingKind.TownHall))
                {
                    stands = (VillageMap.RoofOf(kind), VillageMap.DwellingRoofColourOf(kind));
                }

                if (stands is { } roofed && !VillageMap.RaisedAsAFrame(roofed.Look.Form))
                {
                    stands = null;
                }

                if (shown?.Look != stands?.Look || shown?.Colour != stands?.Colour)
                {
                    faults.Add($"a {kind}'s site ({site.Kind}) goes up as {(shown is { } s ? $"{s.Look.Form} {s.Look.Material} {s.Look.Yard} {s.Colour.ToHtml(false)}" : "the box")} "
                        + $"and stands as {(stands is { } d ? $"{d.Look.Form} {d.Look.Material} {d.Look.Yard} {d.Colour.ToHtml(false)}" : "no roof over walls")}");
                }

                (shown is null ? boxed : framed).Add(kind);
            }
            catch (Exception e)
            {
                faults.Add($"a {kind} could not be raised: {(e.InnerException ?? e).GetType().Name} {(e.InnerException ?? e).Message}");
            }
        }

        _map.ShowWatercolour(wasOn);
        if (sides < 24)
        {
            faults.Add($"only {sides} buildings were asked which end of the plot they stand at (want at least 24)");
        }

        if (trades < 24)
        {
            faults.Add($"only {trades} trades' buildings stood to be asked (want at least 24)");
        }

        return faults.Count == 0
            ? $"[widths] building stages: ✅ {framed.Count} kinds' sites, raised by the sim itself, go up as the building they will be, {trades} of them trades'; {sides} stand at the end of the plot they went up at; {boxed.Count} keep the box, no roof over walls to raise: {string.Join(", ", boxed)}"
            : $"[widths] building stages: ⛔ {string.Join("; ", faults)}";
    }
}
