using System.Reflection;
using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class Main
{
    /// <summary>
    /// ⭐ The probe's <c>bridge stages:</c> line (A627, <c>painted-bridges.md §10</c>). On a copy of the village the sim's own
    /// <c>RaiseSiteFor</c> puts up real sites — a wooden bridge, a stone one, a wooden one set in stone — over crossings the sim itself
    /// allows, short and long and at every turn it finds; each is carried to and worked on by the site's own <c>Deliver</c> and
    /// <c>Work</c> until it is finished, and every picture the map would show on the way is asked: never less built than before, a way
    /// over the old deck all through a rebuild, a raft only on water, a stack only on open ground, the last picture all of the bridge.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): what it looks like is the pictures'.</remarks>
    private string TheBridgesGoUpInStages()
    {
        System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(_loop, "probe", "probe", "probe");
        SimWorld copy = Kith.Sim.Persistence.SaveGame.Load(
            System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), _loop.World.Config, null).World;
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        if (typeof(SimWorld).GetMethod("RaiseSiteFor", any) is not { } raiseSite || typeof(SimWorld).GetMethod("FinishABridge", any) is not { } finish)
        {
            return "[widths] bridge stages: ⛔ the sim raises its sites or finishes its bridges by another name now, so nothing here was asked";
        }

        var faults = new List<string>();
        void Fault(string what)
        {
            if (faults.Count < 8 && !faults.Contains(what))
            {
                faults.Add(what);
            }
        }

        Rect2[] sheet = Enum.GetValues<VillageMap.WorksPart>().Select(VillageMap.WorksBox).ToArray();
        TheWorksSheetIsPainted(sheet, Fault);
        List<(Point Near, Point Far)> spans = CrossingsOfEveryKind(copy);
        int stages = 0, piered = 0, rafts = 0, stacks = 0, footprints = 0, dashed = 0;
        bool canopy = _map.CanopyIsOver;
        bool wasOn = _map.PaintsBuildings;
        _map.ShowWatercolour(true);
        try
        {
            foreach ((Point near, Point far) in spans)
            {
                foreach ((bool stone, bool rebuild) in new[] { (false, false), (true, false), (true, true) })
                {
                    string where = $"a {copy.Map.FoundingSite.ManhattanDistanceTo(near.ToTile())}-off, {Bridge.LengthOf(near, far)}-long {(rebuild ? "rebuild" : stone ? "stone" : "wooden")} site";
                    Bridge? old = null;
                    if (rebuild)
                    {
                        copy.Bridges.Add(old = new Bridge { Near = near, Far = far, Kind = BuildingKind.Bridge, Name = "the probe's bridge", RaisedAtTick = copy.Tick });
                    }

                    BuildingKind kind = stone ? BuildingKind.StoneBridge : BuildingKind.Bridge;
                    int dashes = _map.SitesThroughTheCanopy(copy).Count;
                    object? raised = raiseSite.Invoke(copy, raiseSite.GetParameters().Select(p => p.Name switch
                    {
                        "kind" => (object?)kind,
                        "position" => near,
                        "name" => "the probe's bridge",
                        "recipe" => copy.BridgeRecipe(kind, Bridge.LengthOf(near, far)),
                        "forHouseholdId" => 0,
                        "bridgeTo" => far,
                        "rebuildsBridge" => rebuild,
                        _ => p.HasDefaultValue ? p.DefaultValue : null,
                    }).ToArray());
                    Workplace site = copy.Workplaces.Last(w => ReferenceEquals(w.Construction, raised));
                    ConstructionSite plan = site.Construction!;
                    BridgeSignature sound0 = _map.WorksSignatureOf(copy, site, old);
                    footprints += _map.IsAPaintedBridgeSite(site) ? 1 : 0;
                    if (!_map.IsAPaintedBridgeSite(site) || (old is not null && !ReferenceEquals(_map.RebuildOf(copy, old), site)))
                    {
                        Fault($"{where} is not drawn as its works");
                    }

                    // Dashed through the leaves only where there are leaves: a wood on its line or a tile from it.
                    bool wooded = Enumerable.Range(0, 121).Any(i => Enumerable.Range(0, 9).Any(k =>
                    {
                        Vector2 at = sound0.Near.Lerp(sound0.Far, i / 120f);
                        return copy.Map.TerrainAt(new GridPos(Mathf.FloorToInt(at.X + 0.5f) + (k % 3) - 1, Mathf.FloorToInt(at.Y + 0.5f) + (k / 3) - 1)) == Terrain.Forest;
                    }));
                    int through = _map.SitesThroughTheCanopy(copy).Count - dashes;
                    dashed += through;
                    if (canopy && through != (wooded ? 1 : 0))
                    {
                        Fault($"{where} is dashed through the leaves {through} times, a wood beside it {wooded}");
                    }

                    _map.ShowWatercolour(false);
                    if (_map.IsAPaintedBridgeSite(site))
                    {
                        Fault($"{where} has no box with the watercolour off");
                    }

                    _map.ShowWatercolour(true);

                    // Carried to and worked on by the sim's own hands, every picture once.
                    var pictures = new List<(int Step, List<RoofPiece> Pieces)>();
                    var sound = old is null ? default : VillageMap.BridgeSignatureOf(old, Condition.Sound);
                    void Look()
                    {
                        BridgeSignature s = _map.WorksSignatureOf(copy, site, old);
                        if (pictures.Count == 0 || pictures[^1].Step != s.Step)
                        {
                            pictures.Add((s.Step, VillageMap.BridgeWorksDrawing(s, at => VillageMap.IsWaterInView(copy, at), at => VillageMap.BankIsFree(copy, at))));
                        }
                    }

                    Look();
                    foreach (MaterialCost cost in plan.Recipe.Materials)
                    {
                        for (int i = 0; i < cost.Amount; i++)
                        {
                            plan.Deliver(cost.Goods, 1);
                            Look();
                        }
                    }

                    for (int i = 0; i < plan.Recipe.WorkTicks; i++)
                    {
                        plan.Work();
                        Look();
                    }

                    if (!plan.IsFinished || pictures[0].Step != 0 || pictures[^1].Step != 100)
                    {
                        Fault($"{where} went from {pictures[0].Step} to {pictures[^1].Step} of 100, finished {plan.IsFinished}");
                    }

                    // The bridge the sim then opens, drawn from the same bank, so its last stage fades off it.
                    BridgeSignature last = _map.WorksSignatureOf(copy, site, old);
                    finish.Invoke(copy, new object?[] { site, plan });
                    Bridge up = old ?? copy.Bridges[^1];
                    BridgeSignature stands = VillageMap.BridgeSignatureOf(up, Condition.Sound);
                    if (stands.Near != last.Near || stands.Far != last.Far || stands.Stone != stone || _map.RebuildOf(copy, up) is not null)
                    {
                        Fault($"{where} finished is drawn from {stands.Near} to {stands.Far}, stone {stands.Stone}, its works from {last.Near} to {last.Far}");
                    }

                    TheStagesAreRight(where, copy, pictures, stands, sound, stone, rebuild, Fault, ref piered, ref rafts, ref stacks);
                    TheStagesFadeAsTheyShould(where, last, stands, old is null ? null : sound, Fault);
                    stages += pictures.Count;
                    copy.Bridges.Remove(up);
                }
            }

        }
        catch (Exception e)
        {
            Fault($"{(e.InnerException ?? e).GetType().Name} {(e.InnerException ?? e).Message}");
        }

        _map.ShowWatercolour(wasOn);
        var lengths = spans.Select(s => Bridge.LengthOf(s.Near, s.Far)).Distinct().OrderBy(l => l).ToList();
        if (spans.Count < 8 || lengths.Count < 6 || lengths[0] > 3 || lengths[^1] < 11 || piered == 0 || rafts == 0 || stacks == 0 || !canopy || dashed == 0 || dashed == footprints)
        {
            Fault($"asked over too little: {spans.Count} crossings, {string.Join(", ", lengths)} long, {piered} with a pier, {rafts} rafts, {stacks} stacks, the leaves shown {canopy}, {dashed} of {footprints} sites beside a wood");
        }

        return faults.Count == 0
            ? $"[widths] bridge stages: ✅ {footprints} sites the sim raised over {spans.Count} crossings ({string.Join(", ", lengths)} long; {piered} with a pier) go up in {stages} pictures, never less built than before; "
                + $"the old deck is whole or in stone all through a rebuild; {rafts} rafts, all on water, {stacks} stacks, all on open ground; the {dashed} beside a wood dashed through its leaves, the rest not; the last picture is all of the bridge, and it fades off the one that opens"
            : $"[widths] bridge stages: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// The probe's <c>bridges by yards:</c> line (A626, <c>building-yards.md §4.2</c>). On a copy of the village, a bridge's site over each
    /// crossing: no cart is parked on the way on or off it, nor on its stack; then somebody's yard is claimed under the stack and beside
    /// both ends, and nothing loose of the bridge, going up or finished, is in it.
    /// </summary>
    private string TheBridgesKeepOffTheYards()
    {
        try
        {
            System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(_loop, "probe", "probe", "probe");
            SimWorld copy = Kith.Sim.Persistence.SaveGame.Load(
                System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), _loop.World.Config, null).World;
            MethodInfo raiseSite = typeof(SimWorld).GetMethod("RaiseSiteFor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
            var faults = new List<string>();
            static GridPos TileOf(Vector2 at) => new(Mathf.FloorToInt(at.X + 0.5f), Mathf.FloorToInt(at.Y + 0.5f));
            static bool Loose(RoofPiece p) => p.Part is "footing" or "works footing" or "works peg";
            const int owner = 987_001;
            int sites = 0, stacks = 0, wereOpen = 0, moved = 0, looseBefore = 0, stillLoose = 0;
            foreach ((Point near, Point far) in CrossingsOfEveryKind(copy))
            {
                foreach (BuildingKind kind in new[] { BuildingKind.Bridge, BuildingKind.StoneBridge })
                {
                    string where = $"a {Bridge.LengthOf(near, far)}-long {kind}";
                    Vector2 from = VillageMap.InViewTiles(near), to = VillageMap.InViewTiles(far), along = (to - from).Normalized();
                    var ends = new[] { TileOf(from - along), TileOf(to + along) }.Where(t => copy.Map.Contains(t) && copy.Map.TerrainAt(t) != Terrain.Water).ToList();

                    BridgeSignature Drawn(int step) => new(from, to, kind == BuildingKind.StoneBridge, Condition.Sound, VillageMap.BridgeSeedOf(from), step == 100 ? BridgeWork.None : BridgeWork.New, step == 100 ? 0 : step);
                    List<GridPos> StackAt(List<RoofPiece> pieces) => pieces.Where(p => p.Part == "works stack").SelectMany(p => p.Points).Select(TileOf).Distinct().ToList();
                    List<GridPos> stack = StackAt(VillageMap.BridgePiecesIn(copy, Drawn(12)));
                    wereOpen += stack.Count(t => _map.CartGroundOn(owner, t, copy) != VillageMap.CartGroundKind.Taken);

                    // Its site stands: no cart on its stack, or on the way on and off.
                    object raised = raiseSite.Invoke(copy, raiseSite.GetParameters().Select(p => p.Name switch
                    {
                        "kind" => (object?)kind,
                        "position" => near,
                        "name" => "the probe's bridge",
                        "recipe" => copy.BridgeRecipe(kind, Bridge.LengthOf(near, far)),
                        "forHouseholdId" => 0,
                        "bridgeTo" => far,
                        "rebuildsBridge" => false,
                        _ => p.HasDefaultValue ? p.DefaultValue : null,
                    }).ToArray())!;
                    sites++;
                    stacks += stack.Count > 0 ? 1 : 0;
                    foreach (GridPos tile in stack.Concat(ends).Where(t => _map.CartGroundOn(owner, t, copy) != VillageMap.CartGroundKind.Taken))
                    {
                        faults.Add($"{where}: a cart may be parked at {tile}, on its {(stack.Contains(tile) ? "stack" : "way on or off")}");
                    }

                    copy.Workplaces.Remove(copy.Workplaces.Last(w => ReferenceEquals(w.Construction, raised)));

                    // Somebody's yard under the stack alone: it goes to the next free place, off the yard.
                    copy.Zones.ClaimPlot(owner + sites, stack, Array.Empty<GridPos>());
                    List<GridPos> elsewhere = StackAt(VillageMap.BridgePiecesIn(copy, Drawn(12)));
                    copy.Zones.ReleasePlot(owner + sites);
                    moved += stack.Count > 0 && elsewhere.Count > 0 ? 1 : 0;
                    if (elsewhere.Intersect(stack).Any())
                    {
                        faults.Add($"{where} still has its stack in a yard");
                    }

                    // And under it and on every tile round both ends but the bridge's own.
                    var under = Bridge.TilesUnder(near, far).ToHashSet();
                    List<GridPos> yard = stack.Concat(new[] { from, to }.SelectMany(e => Enumerable.Range(0, 9).Select(i => new GridPos(TileOf(e).X + (i % 3) - 1, TileOf(e).Y + (i / 3) - 1))))
                        .Where(t => copy.Map.Contains(t) && copy.Map.TerrainAt(t) != Terrain.Water && !under.Contains(t) && copy.Zones.PlotOwner(t) == 0).Distinct().ToList();
                    bool InTheYard(RoofPiece p) => p.Points.Any(q => yard.Contains(TileOf(q)));
                    int[] steps = { 5, 12, 60, 100 };
                    looseBefore += steps.Sum(s => VillageMap.BridgePiecesIn(copy, Drawn(s)).Count(p => Loose(p) && InTheYard(p)));
                    copy.Zones.ClaimPlot(owner + sites, yard, Array.Empty<GridPos>());
                    foreach (int step in steps)
                    {
                        List<RoofPiece> laid = VillageMap.BridgePiecesIn(copy, Drawn(step));
                        stillLoose += laid.Count(Loose);
                        if (laid.Where(p => (Loose(p) || p.Part == "works stack") && InTheYard(p)).Select(p => p.Part).Distinct().ToArray() is { Length: > 0 } inIt)
                        {
                            faults.Add($"{where} at {step} has its {string.Join(", ", inIt)} in a yard");
                        }
                    }

                    copy.Zones.ReleasePlot(owner + sites);
                }
            }

            if (sites < 16 || stacks < 6 || wereOpen < 6 || moved == 0 || looseBefore == 0 || stillLoose == 0)
            {
                faults.Add($"asked over too little: {sites} sites, {stacks} stacks on {wereOpen} tiles a cart might have had, {moved} moved over for a yard, {looseBefore} loose pieces in a yard before it was one and {stillLoose} kept outside it");
            }

            return faults.Count == 0
                ? $"[widths] bridges by yards: ✅ {sites} bridges' sites: no cart parked on the way on or off one or on its stack ({wereOpen} tiles a cart might have had); with a yard claimed under them {moved} of {stacks} stacks move over and the rest are left off, "
                    + $"and with one round both ends, of {looseBefore} loose stones and pegs that would lie in it none does, going up or finished"
                : $"[widths] bridges by yards: ⛔ {faults.Count}: {string.Join("; ", faults.Distinct().Take(8))}";
        }
        catch (Exception e)
        {
            return $"[widths] bridges by yards: ⛔ threw {(e.InnerException ?? e).GetType().Name}: {(e.InnerException ?? e).Message}";
        }
    }

    /// <summary>The works' sheet as the spec names it: 1024 × 512, mipmapped, lossless, and paint in every box.</summary>
    private void TheWorksSheetIsPainted(Rect2[] boxes, Action<string> fault)
    {
        const string path = "res://textures/buildings/bridge_works.png";
        CanvasTexture? held = _map.BridgeSheetOf(path);
        if (held?.DiffuseTexture?.ResourcePath != path || held.TextureFilter != CanvasItem.TextureFilterEnum.LinearWithMipmaps)
        {
            fault($"the works draw {held?.DiffuseTexture?.ResourcePath} with {held?.TextureFilter} (want {path}, LinearWithMipmaps)");
            return;
        }

        using Image image = held.DiffuseTexture.GetImage();
        if (image.GetWidth() != 1024 || image.GetHeight() != 512 || !image.HasMipmaps() || image.IsCompressed())
        {
            fault($"the works' sheet is {image.GetWidth()} × {image.GetHeight()}, mipmaps {image.HasMipmaps()}, compressed {image.IsCompressed()} (want 1024 × 512, mipmapped, lossless)");
            return;
        }

        foreach (Rect2 box in boxes)
        {
            int painted = 0, asked = 0;
            for (int y = (int)box.Position.Y + 2; y < (int)box.End.Y; y += 4)
            {
                for (int x = (int)box.Position.X + 2; x < (int)box.End.X; x += 4)
                {
                    asked++;
                    painted += image.GetPixel(x, y).A > 0.5f ? 1 : 0;
                }
            }

            if (painted < asked / 5)
            {
                fault($"the sheet has paint on {painted} of {asked} at {box.Position}");
            }
        }
    }

    private static void TheStagesAreRight(
        string where, SimWorld world, List<(int Step, List<RoofPiece> Pieces)> pictures, BridgeSignature stands, BridgeSignature sound,
        bool stone, bool rebuild, Action<string> fault, ref int piered, ref int rafts, ref int stacks)
    {
        Vector2 along = (stands.Far - stands.Near).Normalized(), across = new(-along.Y, along.X);
        float len = stands.Near.DistanceTo(stands.Far), half = stone ? 0.42f : 0.35f;
        (float A0, float A1, float C0, float C1) Box(RoofPiece p) => (p.Points.Min(q => (q - stands.Near).Dot(along)), p.Points.Max(q => (q - stands.Near).Dot(along)),
            p.Points.Min(q => (q - stands.Near).Dot(across)), p.Points.Max(q => (q - stands.Near).Dot(across)));
        List<RoofPiece> finished = VillageMap.BridgeDrawing(stands, at => VillageMap.IsWaterInView(world, at));
        List<RoofPiece>? wooden = rebuild ? VillageMap.BridgeDrawing(sound, at => VillageMap.IsWaterInView(world, at)) : null;
        int Count(List<RoofPiece> pieces, string part) => pieces.Count(p => p.Part == part);
        float Area(List<RoofPiece> pieces, string part, string? sheet) => pieces.Where(p => p.Part == part && (sheet is null || p.Sheet == sheet)).Select(Box).Sum(b => (b.A1 - b.A0) * (b.C1 - b.C0));
        string deck = stone ? "res://textures/buildings/deck_setts.png" : "res://textures/buildings/deck_planks.png";

        // What is built only grows, what is stacked only goes down — but for the stack being carried there to begin with. A beam or a
        // pier the deck has come over is under it and not drawn: how far the beams reach is asked, and the piers until the first setts.
        float Reach(List<RoofPiece> pieces) => pieces.Where(p => p.Part == "works beam" || (p.Part == "board" && p.Sheet == deck)).Select(p => Box(p).A1).DefaultIfEmpty(0f).Max();
        float[] Built(List<RoofPiece> p) => stone
            ? new[] { Area(p, "board", deck) > 0f ? 99 : Count(p, "works pier"), Count(p, "works nose"), Area(p, "board", deck), Area(p, "works coping", null) }
            : new[] { Count(p, "works pile"), Count(p, "works cap"), Reach(p), Area(p, "board", deck), Area(p, "works rail", null), Count(p, "works post") };
        for (int i = 1; i < pictures.Count; i++)
        {
            float[] was = Built(pictures[i - 1].Pieces), now = Built(pictures[i].Pieces);
            if (was.Zip(now).Any(pair => pair.Second < pair.First - 1e-3f))
            {
                fault($"{where} has less built at {pictures[i].Step} than at {pictures[i - 1].Step}: {string.Join(" ", now.Select(n => n.ToString("0.##")))} after {string.Join(" ", was.Select(n => n.ToString("0.##")))}");
            }

            if (pictures[i - 1].Step >= 10 && Count(pictures[i].Pieces, "works stack") > Count(pictures[i - 1].Pieces, "works stack"))
            {
                fault($"{where}'s stack grows at {pictures[i].Step}");
            }
        }

        // The first picture has nothing of the new bridge; a rebuild's has every piece of the old one.
        if (Built(pictures[0].Pieces).Any(n => n > 0f))
        {
            fault($"{where} has something built before anything was brought");
        }

        foreach (string part in wooden?.Select(p => p.Part).Distinct() ?? Enumerable.Empty<string>())
        {
            if (Count(pictures[0].Pieces, part) < Count(wooden!, part))
            {
                fault($"{where} begins with {Count(pictures[0].Pieces, part)} of the old bridge's {Count(wooden!, part)} {part}");
            }
        }

        // The last has all of it, and nothing left of the works. A painted beam is three pieces: its two ends and what is between.
        List<RoofPiece> end = pictures[^1].Pieces;
        bool whole = Mathf.Abs(Area(end, "board", deck) - Area(finished, "board", null)) < 0.01f
            && (stone
                ? Count(end, "works nose") == Count(finished, "pier") && Mathf.Abs(Area(end, "works coping", null) - (2f * (len + 0.1f) * 0.15f)) < 0.01f
                : Count(end, "works pile") == Count(finished, "pile") && Count(end, "works post") == Count(finished, "post") && Count(end, "works cap") == 3 * Count(finished, "cap"));
        string[] left = end.Select(p => p.Part).Distinct().Where(p => p is "works beam" or "works pier" or "works stack" or "works raft" or "works rig" or "works stake" or "works ground" or "works arch" or "works lagging" or "works peg" or "works cord"
            || (stone && p is "stringer" or "kerb" or "rail" or "post" or "cap" or "pile")).ToArray();
        if (!whole || left.Length > 0)
        {
            fault($"{where}'s last picture is not the bridge: all of it {whole} (deck {Area(end, "board", deck):0.00} of {Area(finished, "board", null):0.00}, "
                + $"piles {Count(end, "works pile")} of {Count(finished, "pile")}, posts {Count(end, "works post")} of {Count(finished, "post")}, caps {Count(end, "works cap") / 3} of {Count(finished, "cap")}, "
                + $"cutwaters {Count(end, "works nose")} of {Count(finished, "pier")}), still there {string.Join(", ", left)}");
        }

        piered += stone && Count(finished, "pier") > 0 ? 1 : 0;
        var seen = new HashSet<string>();
        foreach ((int step, List<RoofPiece> pieces) in pictures)
        {
            foreach (RoofPiece p in pieces)
            {
                seen.Add(p.Part);
                if (p.Points.Any(q => !q.IsFinite()) || (p.Kind == RoofPieceKind.Textured && (p.Sheet is null || p.Uvs is null || p.Uvs.Length != p.Points.Length)))
                {
                    fault($"{where} at {step} lays its {p.Part} nowhere, or from no sheet");
                }

                if (p.Part == "works raft")
                {
                    rafts++;
                    Vector2 middle = p.Points.Aggregate(Vector2.Zero, (s, q) => s + q) / p.Points.Length;
                    if (!p.Points.Append(middle).All(q => VillageMap.IsWaterInView(world, middle + ((q - middle) * 0.98f))))
                    {
                        fault($"{where} at {step} floats its raft on land");
                    }
                }

                if (p.Part == "works stack")
                {
                    stacks++;
                    Vector2 middle = p.Points.Aggregate(Vector2.Zero, (s, q) => s + q) / p.Points.Length;
                    var on = new GridPos(Mathf.FloorToInt(middle.X + 0.5f), Mathf.FloorToInt(middle.Y + 0.5f));
                    if (world.Map.TerrainAt(on) != Terrain.Grass || world.StandsOn(on))
                    {
                        fault($"{where} at {step} stacks its stuff on {world.Map.TerrainAt(on)}, something standing there {world.StandsOn(on)}");
                    }
                }
            }

            // ⭐ The way across: at every step of a rebuild, planks or setts over all the old deck's width, end to end.
            if (rebuild)
            {
                List<(float A0, float A1, float C0, float C1)> floor = pieces.Where(p => p.Part == "board").Select(Box).ToList();
                for (float a = 0.03f; a < len; a += 0.11f)
                {
                    foreach (float c in new[] { -0.33f, -0.15f, -0.01f, 0.01f, 0.15f, 0.33f })
                    {
                        if (!floor.Any(b => a >= b.A0 - 1e-3f && a <= b.A1 + 1e-3f && c >= b.C0 - 1e-3f && c <= b.C1 + 1e-3f))
                        {
                            fault($"{where} at {step} has a hole in its deck {a:0.0} along, {c:0.00} across");
                            a = len;
                            break;
                        }
                    }
                }
            }
        }

        string[] wants = stone
            ? new[] { "works stake", "works ground", "works pier", "works arch", "works lagging", "works coping", "works peg", "works cord", "works footing" }
            : new[] { "works footing", "works pile", "works rig", "works cap", "works beam", "works rail", "works post", "works peg", "works cord" };
        if (!stone && Count(finished, "cap") == 0)
        {
            wants = wants.Except(new[] { "works pile", "works rig", "works cap" }).ToArray(); // so short a crossing stands on its banks alone
        }

        if (wants.Where(w => !seen.Contains(w)).ToArray() is { Length: > 0 } never)
        {
            fault($"{where} never shows its {string.Join(", ", never)}");
        }
    }

    /// <summary>A stage's next hundredth fades nothing; the bridge that opens has its last stage fading off it; a new one fades nothing under it.</summary>
    private void TheStagesFadeAsTheyShould(string where, BridgeSignature last, BridgeSignature stands, BridgeSignature? was, Action<string> fault)
    {
        bool dry(Vector2 at) => false;
        VillageMap.BridgeCache? before = was is { } old ? _map.CachedBridge(old, dry) : null;
        VillageMap.BridgeCache first = _map.CachedBridge(last with { Step = 41 }, dry), next = _map.CachedBridge(last with { Step = 42 }, dry), again = _map.CachedBridge(last with { Step = 42 }, dry);
        VillageMap.BridgeCache end = _map.CachedBridge(last, dry), open = _map.CachedBridge(stands, dry);
        if (!ReferenceEquals(first.Was, before) || !ReferenceEquals(next.Was, before) || !ReferenceEquals(next, again) || !ReferenceEquals(open.Was, end))
        {
            fault($"{where} fades wrongly: from what stood {ReferenceEquals(first.Was, before)}, on through a step {ReferenceEquals(next.Was, before)}, laid once a step {ReferenceEquals(next, again)}, the last stage off the bridge {ReferenceEquals(open.Was, end)}");
        }

        _map.ForgetTheBridgeAt(stands.Near);
    }

    /// <summary>Crossings the sim allows near the founding: eight lengths from the shortest to the longest, each at the first turn that fits, starting each from another.</summary>
    private static List<(Point Near, Point Far)> CrossingsOfEveryKind(SimWorld world)
    {
        static Point At(double x, double y) => new(Fixed.FromRatio((long)Math.Round(x * 1000), 1000), Fixed.FromRatio((long)Math.Round(y * 1000), 1000));
        bool Dry(Point p) => world.Map.Contains(p.ToTile()) && world.Map.TerrainAt(p.ToTile()) != Terrain.Water;
        var found = new List<(Point, Point)>();
        foreach ((double len, int from) in new[] { (1.3, 0), (2.4, 60), (3.6, 200), (4.8, 285), (6.2, 90), (7.4, 330), (9.4, 120), (11.8, 20), (11.8, 250) })
        {
            bool done = false;
            for (int off = 0; off < 360 && !done; off += 15)
            {
                double r = (from + off) * Math.PI / 180;
                for (int ring = 2; ring < 60 && !done; ring++)
                {
                    for (int gx = -ring; gx <= ring && !done; gx++)
                    {
                        for (int gy = -ring; gy <= ring && !done; gy += Math.Abs(gx) == ring ? 1 : 2 * ring)
                        {
                            double x = world.Map.FoundingSite.X + gx + 0.3, y = world.Map.FoundingSite.Y + gy + 0.2;
                            Point near = At(x, y), far = At(x + (len * Math.Cos(r)), y + (len * Math.Sin(r)));
                            if (Dry(near) && Dry(far) && world.BridgeLineFrom(BuildingKind.Bridge, near, far) is { Allowed: true, Rebuilding: null } line)
                            {
                                found.Add((line.Near, line.Far));
                                done = true;
                            }
                        }
                    }
                }
            }
        }

        return found;
    }
}
