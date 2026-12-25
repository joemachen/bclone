using System.Reflection;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class Main
{
    /// <summary>
    /// ⭐ The probe's line for a building whose door moves (D1392, `doors.md §13`): every kind with a door, marked on open ground by the
    /// sim's own way, its door built against while it is a site, again once it stands, then saved and loaded. Each time the door must go to
    /// another wall, and all that is drawn of the building but its step must be, piece for piece, what it was.
    /// </summary>
    /// <remarks>
    /// ⚠️ A cemetery is left out: its gate is its door, and it turns with it (A359). A house is laid out by its plan's front, whatever wall
    /// its door is on (A609), and is not raised by its row. The way it comes about in play is the other way round — what stands before a
    /// front is pulled down, or bridged, for nothing may be built on a door in use (D622) — and it is the same move to the drawing.
    /// </remarks>
    private string ADoorThatMovesTurnsNoBuilding()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        if (typeof(SimWorld).GetMethod("RaiseSiteFor", any) is not { } raiseSite || typeof(SimWorld).GetMethod("RaiseFinished", any) is not { } raiseFinished)
        {
            return "[widths] door moved: ⛔ the sim raises its sites or its buildings by another name now, so nothing here was asked";
        }

        System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(_loop, "probe", "probe", "probe");
        var faults = new List<string>();
        int kinds = 0, frames = 0, wouldTurn = 0, lamps = 0;
        bool wasOn = _map.PaintsBuildings;
        _map.ShowWatercolour(true);
        foreach (BuildingKind kind in Enum.GetValues<BuildingKind>())
        {
            if (kind is BuildingKind.Home or BuildingKind.Cottage or BuildingKind.Manor || _loop.World.BuildingsCatalog[kind] is not BuildingRow row
                || _loop.World.BuildingsCatalog.EmployedBy(kind) == JobKind.Groundskeeper
                || (row.Stores is null && row.Shelves <= 0 && !row.Civic && _loop.World.BuildingsCatalog.EmployedBy(kind) is null))
            {
                continue;
            }

            SimLoop loop = LoadedAgain(document);
            SimWorld world = loop.World;
            if (row.Civic)
            {
                typeof(SimWorld).GetProperty(nameof(SimWorld.TownHall), any)!.SetValue(world, null); // there is one hall
            }

            GridPos? open = OpenGrass(world);
            if (open is not GridPos at)
            {
                faults.Add("no open ground to raise one on");
                break;
            }

            object?[] asked = raiseSite.GetParameters().Select(p => p.Name switch
            {
                "kind" => kind,
                "position" => world.AnchorOn(kind, at),
                "name" => $"the probe's {kind}",
                "recipe" => world.BuildingsCatalog.RecipeOf(kind),
                "forHouseholdId" => 0,
                _ => p.HasDefaultValue ? p.DefaultValue : null,
            }).ToArray();
            object? raised = raiseSite.Invoke(world, asked);
            Workplace site = world.Workplaces.Last(w => ReferenceEquals(w.Construction, raised));
            if (world.DoorOf(site) is not Door door)
            {
                continue; // open on every side: a farmhouse, a barn, a stockpile (D624)
            }

            List<string>? frame = _map.FramePiecesOnTheMap(world, site);
            BuildAgainstTheDoor(world, site.Footprint, door);
            if (world.DoorOf(site)!.Value is not { Shut: false } second || second.Faces == door.Faces)
            {
                faults.Add($"a {kind}'s door did not move, so nothing was asked of it");
                continue;
            }

            List<string>? frameAfter = _map.FramePiecesOnTheMap(world, site);
            frames += frame is null ? 0 : 1;
            if (!(frame ?? new List<string>()).SequenceEqual(frameAfter ?? new List<string>()))
            {
                faults.Add($"a {kind}'s frame turns with its door");
            }

            raiseFinished.Invoke(world, new object?[] { kind, site.Position, $"the probe's {kind}", site.Facing, site.Id });
            world.Workplaces.Remove(site);
            object of(SimWorld one) => one.StoreBuildings.FirstOrDefault(b => b.Position == site.Position)
                ?? one.Workplaces.FirstOrDefault(w => !w.IsSite && w.Position == site.Position)
                ?? one.Libraries.FirstOrDefault(l => l.Position == site.Position) ?? (object)one.TownHall!;
            if (_map.PiecesOnTheMap(world, of(world)) is not { } stands)
            {
                faults.Add($"a {kind} is not drawn");
                continue;
            }

            BuildAgainstTheDoor(world, site.Footprint, second);
            Door third = world.DoorOf(site)!.Value;
            VillageMap.LiesAs now = _map.PiecesOnTheMap(world, of(world))!.Value;
            SimWorld back = LoadedAgain(Kith.Sim.Persistence.SaveGame.Capture(loop, "probe", "probe", "probe")).World;
            VillageMap.LiesAs loaded = _map.PiecesOnTheMap(back, of(back))!.Value;
            if (third.Shut || third.Faces == second.Faces)
            {
                faults.Add($"a standing {kind}'s door did not move, so nothing was asked of it");
                continue;
            }

            if (!now.AllButItsStep.SequenceEqual(stands.AllButItsStep))
            {
                faults.Add($"a {kind} turns with its door, {second.Faces} to {third.Faces}");
            }

            if (!loaded.AllButItsStep.SequenceEqual(now.AllButItsStep) || loaded.Step != now.Step)
            {
                faults.Add($"a {kind} whose door has moved is drawn otherwise after a load");
            }

            if (now.Step is { } step && now.Step == stands.Step)
            {
                faults.Add($"a {kind}'s step stays at {step} when its door goes from {second.Faces} to {third.Faces}");
            }

            if (now.DoorLamp is { } lamp)
            {
                lamps++;
                if (now.Step is not { } by || by.DistanceTo(lamp) > 0.5f)
                {
                    faults.Add($"a {kind}'s lit door is at {lamp} and its step at {now.Step}");
                }
            }

            kinds++;
            wouldTurn += now.WouldTurn ? 1 : 0;
        }

        // A door gone along its own wall: a yard at one end stays, a strip before the door is the same strip, its path to the door it has.
        var today = new Door(new GridPos(6, 5), new GridPos(6, 4), Compass.North, Compass.North, DoorBlock.None, new GridPos(5, 4), false);
        var along = new DoorPlace(new GridPos(4, 5), Compass.North);
        if (VillageMap.LaidBy(YardKind.Smith, today, along) is not { Tile: { X: 4, Y: 5 }, Faces: Compass.North } || VillageMap.LaidBy(YardKind.Herbalist, today, along) is not null
            || VillageMap.LaidBy(YardKind.Herbalist, today, along with { Faces = Compass.East }) is not { Faces: Compass.East }
            || VillageMap.LaidBy(YardKind.Smith, today, null) is not null || VillageMap.LaidBy(YardKind.Smith, today, new DoorPlace(today.Tile, today.Faces)) is not null)
        {
            faults.Add("a door gone along its own wall lays its building out wrongly");
        }

        _map.ShowWatercolour(wasOn);
        if (kinds < 26 || frames < 20 || wouldTurn < 12 || lamps < 2)
        {
            faults.Add($"too little was asked: {kinds} kinds (want 26), {frames} frames (20), {wouldTurn} that would have turned by the door they have (12), {lamps} lit doors (2)");
        }

        return faults.Count == 0
            ? $"[widths] door moved: ✅ {kinds} kinds, built against at their door as a site and again standing: the door goes to another wall and all the rest is drawn where it was, a load later too; {frames} frames the same, {wouldTurn} would have turned by the door they have; {lamps} lit doors are where the door is"
            : $"[widths] door moved: ⛔ {string.Join("; ", faults)}";

        static GridPos? OpenGrass(SimWorld world)
        {
            GridPos centre = world.Map.FoundingSite;
            return Enumerable.Range(0, 101 * 101).Select(i => new GridPos(centre.X + (i % 101) - 50, centre.Y + (i / 101) - 50))
                .OrderBy(at => Math.Abs(at.X - centre.X) + Math.Abs(at.Y - centre.Y))
                .Where(at => Enumerable.Range(0, 81).Select(i => new GridPos(at.X + (i % 9) - 4, at.Y + (i / 9) - 4))
                    .All(t => world.Map.Contains(t) && world.Map.TerrainAt(t) == Terrain.Grass && !world.StandsOn(t)))
                .Select(at => (GridPos?)at).FirstOrDefault();
        }

        // A stockpile on every tile that wall looks onto: one tile each, and it has no door of its own.
        void BuildAgainstTheDoor(SimWorld world, Footprint shape, Door door)
        {
            List<GridPos> tiles = shape.CoveredTiles();
            int dx = door.Doorstep.X - door.Tile.X, dy = door.Doorstep.Y - door.Tile.Y;
            foreach (GridPos step in tiles.Select(t => new GridPos(t.X + dx, t.Y + dy)).Where(t => !tiles.Contains(t)))
            {
                raiseFinished!.Invoke(world, new object?[] { BuildingKind.Pile, world.AnchorOn(BuildingKind.Pile, step), "the probe's stockpile", default(Angle), 0 });
            }
        }
    }
}
