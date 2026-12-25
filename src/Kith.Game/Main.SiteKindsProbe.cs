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
    /// <para>⭐ And it stands at the end of its plot its frame stood at (A630): the day it is done, after a save and a load, and after
    /// a move the sim itself marks and finishes; the founders' and an older save's stand as they did, by their own number; and a mill,
    /// a bell, a copper and a tavern are still asked what they are doing by their own id, not by the number they are laid out by.</para>
    /// </summary>
    private string TheSitesGoUpAsTheyWillStand()
    {
        System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(_loop, "probe", "probe", "probe");
        SimLoop copied = LoadedAgain(document);
        SimWorld copy = copied.World;

        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        if (typeof(SimWorld).GetMethod("RaiseSiteFor", any) is not { } raiseSite || typeof(SimWorld).GetMethod("RaiseFinished", any) is not { } raiseFinished)
        {
            return "[widths] building stages: ⛔ the sim raises its sites or its buildings by another name now, so nothing here was asked";
        }

        Point at = Point.CentreOf(copy.Map.FoundingSite);
        var faults = new List<string>();
        var framed = new List<BuildingKind>();
        var boxed = new List<BuildingKind>();
        int trades = 0, sides = 0, jumped = 0;
        var stood = new List<(BuildingKind Kind, bool Store, int Id, VillageMap.StandsBy Frame)>();
        var busy = new List<string>();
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

                VillageMap.StandsBy? frame = _map.FrameOnTheMap(copy, site);
                bool drawn = frame is not null;
                if (drawn != shown is not null)
                {
                    faults.Add($"a {kind}'s site goes up as {shown!.Value.Look.Form} and its frame is not drawn");
                }

                (RoofLook Look, Color Colour)? stands = null;
                if (!house)
                {
                    int workplaces = copy.Workplaces.Count, stores = copy.StoreBuildings.Count;
                    raiseFinished.Invoke(copy, new object?[] { kind, at, $"the probe's {kind}", default(Angle), site.Id });
                    // ⚠️ A barn, a market or a trading post is two on one ground, and one of them is drawn: both are asked.
                    foreach (object of in copy.Workplaces.Skip(workplaces).Concat<object>(copy.StoreBuildings.Skip(stores)).ToList())
                    {
                        int id = of is StoreBuilding b ? b.Id : ((Workplace)of).Id;
                        if (frame is { } went && _map.OnTheMap(copy, of) is { } now)
                        {
                            stood.Add((kind, of is StoreBuilding, id, went));
                            sides++;
                            jumped += went.RoofAt(id).DistanceTo(went.RoofAt()) > 0.01f ? 1 : 0;
                            if (now != went)
                            {
                                faults.Add($"a {kind} went up as {went} and stands as {now}");
                            }
                        }

                        if (of is Workplace w && _map.AtWorkOnTheMap(copy, w, id) is { } doing)
                        {
                            busy.Add(doing.What);
                            if (!doing.Shown || _map.AtWorkOnTheMap(copy, w, site.Id) is { Shown: true })
                            {
                                faults.Add($"a {kind} at work is asked by {(doing.Shown ? "its site's number as well as" : "another number than")} its own id: the {doing.What} {(doing.Shown ? "moves for the site's" : "is still")}");
                            }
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

        // ⭐ The same village saved and loaded, and the same save with the numbers taken out: one from before the sim kept them.
        System.Text.Json.Nodes.JsonObject kept = Kith.Sim.Persistence.SaveGame.Capture(copied, "probe", "probe", "probe");
        SimWorld back = LoadedAgain(kept).World;
        int taken = WithoutTheSitesNumbers(kept);
        SimWorld older = LoadedAgain(kept).World;
        foreach ((BuildingKind kind, bool store, int id, VillageMap.StandsBy went) in stood)
        {
            object Of(SimWorld world) => store ? world.StoreBuildings.Single(b => b.Id == id) : world.Workplaces.Single(w => w.Id == id);
            // ⚠️ They all stand on one spot, and a door goes to another wall when its own is built against: so each against itself as it was saved.
            VillageMap.StandsBy? saved = _map.OnTheMap(copy, Of(copy)), now = _map.OnTheMap(back, Of(back)), before = _map.OnTheMap(older, Of(older));
            if (now is null || now != saved || now.Value.Number != went.Number)
            {
                faults.Add($"a {kind} built as {went.Number} is saved as {saved} and after a load stands as {now}");
            }

            if (before is null || before != saved!.Value with { Number = id })
            {
                faults.Add($"a {kind} saved before its site's number was kept stands as {before}, not by its own {id}");
            }
        }

        int founders = 0;
        foreach (object of in _loop.World.StoreBuildings.Where(b => b.RaisedFromSiteId == 0).Concat<object>(_loop.World.Workplaces.Where(w => !w.IsSite && w.RaisedFromSiteId == 0)))
        {
            int id = of is StoreBuilding b ? b.Id : ((Workplace)of).Id;
            if (_map.OnTheMap(_loop.World, of) is { } now)
            {
                founders++;
                if (now.Number != id)
                {
                    faults.Add($"a building with no site, number {id}, is laid out by {now.Number}");
                }
            }
        }

        string moved = AMovedOneStandsWhereItsFrameStood(document, raiseFinished, faults);
        _map.ShowWatercolour(wasOn);
        if (jumped < 4 || taken < sides || founders == 0)
        {
            faults.Add($"too little was asked: {jumped} buildings would have changed ends by their own number (want at least 4), {taken} numbers were in the save for {sides} buildings, {founders} standing have no site");
        }

        foreach (string what in new[] { "Mill", "Chapel", "Church", "Brewery", "Tavern" }.Where(w => !busy.Contains(w)))
        {
            faults.Add($"no {what} was asked what it is doing");
        }

        if (sides < 24)
        {
            faults.Add($"only {sides} buildings were asked which end of the plot they stand at (want at least 24)");
        }

        if (trades < 24)
        {
            faults.Add($"only {trades} trades' buildings stood to be asked (want at least 24)");
        }

        return faults.Count == 0
            ? $"[widths] building stages: ✅ {framed.Count} kinds' sites, raised by the sim itself, go up as the building they will be, {trades} of them trades'; {sides} stand where their frames stood, on the day and after a load ({jumped} would have changed ends by their own number), an older save's and the {founders} with no site by their own; {moved}; {busy.Count} at work asked by their own id; {boxed.Count} keep the box, no roof over walls to raise: {string.Join(", ", boxed)}"
            : $"[widths] building stages: ⛔ {string.Join("; ", faults)}";
    }

    private SimLoop LoadedAgain(System.Text.Json.Nodes.JsonObject document) => Kith.Sim.Persistence.SaveGame.Load(
        System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), _loop.World.Config, null);

    /// <summary>Takes every kept site's number out of a save, as one from before D1387 has none, and says how many there were.</summary>
    private static int WithoutTheSitesNumbers(System.Text.Json.Nodes.JsonNode? node) => node switch
    {
        System.Text.Json.Nodes.JsonArray list => list.Sum(WithoutTheSitesNumbers),
        System.Text.Json.Nodes.JsonObject read => (read.Remove("raised_from_site", out System.Text.Json.Nodes.JsonNode? number) && number is not null ? 1 : 0) + read.Sum(p => WithoutTheSitesNumbers(p.Value)),
        _ => 0,
    };

    /// <summary>
    /// ⭐ A building with its door in the middle, moved: the sim marks the move and finishes it, and where it lands it stands as the move's
    /// frame stood, a load later too. A bakery is a workplace; a barn is drawn by its store. Each twice, so one of the two moves changes ends.
    /// </summary>
    private string AMovedOneStandsWhereItsFrameStood(System.Text.Json.Nodes.JsonObject document, MethodInfo raiseFinished, List<string> faults)
    {
        MethodInfo? complete = typeof(SimWorld).GetMethod("Complete", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        int moves = 0, changed = 0;
        foreach (BuildingKind kind in new[] { BuildingKind.Bakery, BuildingKind.Barn })
        {
            SimLoop loop = LoadedAgain(document);
            SimWorld world = loop.World;
            GridPos centre = world.Map.FoundingSite;
            // Open grass, or the site keeps the box until its trees are down.
            bool Open(GridPos at) => Enumerable.Range(0, 25).Select(i => new GridPos(at.X + (i % 5) - 2, at.Y + (i / 5) - 2))
                .All(t => world.Map.Contains(t) && world.Map.TerrainAt(t) == Terrain.Grass);
            GridPos? Spot(Func<GridPos, bool> free) => Enumerable.Range(0, 61 * 61).Select(i => new GridPos(centre.X + (i % 61) - 30, centre.Y + (i / 61) - 30))
                .Where(at => Open(at) && free(at)).Select(at => (GridPos?)at).FirstOrDefault();
            if (complete is null || Spot(at => world.CanBuildAt(kind, at).Allowed) is not GridPos from)
            {
                faults.Add($"no {kind} could be raised to be moved");
                continue;
            }

            raiseFinished.Invoke(world, new object?[] { kind, world.AnchorOn(kind, from), $"the probe's {kind}", default(Angle), 0 });
            for (int turn = 0; turn < 4; turn++)
            {
                object Of(SimWorld of) => kind == BuildingKind.Barn ? of.StoreBuildings[^1] : of.Workplaces.Last(w => !w.IsSite);
                int before = _map.OnTheMap(world, Of(world))!.Value.Number;
                if (Spot(at => at != from && world.CanMoveTo(from, world.AnchorOn(kind, at), default).Allowed) is not GridPos to
                    || !world.MarkRelocation(from, world.AnchorOn(kind, to), default).Allowed)
                {
                    faults.Add($"a {kind} had nowhere to be moved to");
                    break;
                }

                Workplace site = world.Workplaces.Last(w => w.Construction?.MovingFrom is not null);
                VillageMap.StandsBy? frame = _map.FrameOnTheMap(world, site);
                while (site.Construction!.WorkDone < site.Construction.Recipe.WorkTicks)
                {
                    int done = site.Construction.WorkDone;
                    site.Construction.Work();
                    if (site.Construction.WorkDone == done)
                    {
                        break;
                    }
                }

                complete.Invoke(world, new object?[] { site });
                VillageMap.StandsBy? now = _map.OnTheMap(world, Of(world));
                SimWorld back = LoadedAgain(Kith.Sim.Persistence.SaveGame.Capture(loop, "probe", "probe", "probe")).World;
                if (frame is not { } went || now != frame || _map.OnTheMap(back, Of(back)) != frame)
                {
                    faults.Add($"a {kind} moved by {site.Id} had its frame at {frame}, stands as {now}, and after a load as {_map.OnTheMap(back, Of(back))}");
                    break;
                }

                moves++;
                changed += went.RoofAt(before).DistanceTo(went.RoofAt()) > 0.01f ? 1 : 0;
                from = to;
            }
        }

        if (moves < 8 || changed < 2)
        {
            faults.Add($"only {moves} moves were asked, {changed} of them to the plot's other end (want 8, and at least 2)");
        }

        return $"{moves} moves stand where the move's frame stood, {changed} of them at the plot's other end";
    }
}
