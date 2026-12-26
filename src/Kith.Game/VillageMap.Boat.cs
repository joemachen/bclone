using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The trading boat on the river (`specs/trade.md §4.4`, commit 7 — View II): drawn sailing from its edge to the post,
/// tied up there, and on off the far edge — its place derived from the boat's three ticks along a line found once per post.
/// </summary>
public partial class VillageMap
{
    private static readonly Color HullColour = new("#7a5636");
    private static readonly Color HullEdge = new("#4a3320");
    private static readonly Color SailColour = new("#efe6d2");

    /// <summary>The line the boat sails, the post it was found for, and the ropes that tie it up there (A528).</summary>
    private BoatRoute? _boatRoute;

    private (SimWorld? World, int PostId, Vector2 At) _boatRouteFor = (null, -1, Vector2.Zero);

    private List<(Vector2[] Points, Vector2[] Uvs, int[] Indices, Vector2 Stake)> _boatRopes = new();

    /// <summary>What the kept line was last tried against: what stands, and the drawn water — which A526 builds again only when a
    /// building or the water changes, so a crop sown or a tree felled moves neither.</summary>
    private (int Standing, int Dry) _boatRouteTriedAt = (-1, -1);

    /// <summary>How many times the boat's line has been found — the probe's proof that it is once per post (D606) — and the last one's cost.</summary>
    public int BoatRoutesFound { get; private set; }

    /// <summary>How long the last finding, and the last trying of the kept line, took in ms (A528).</summary>
    public (double Found, double Tried) BoatRouteMs { get; private set; }

    /// <summary>
    /// The line for the post that stands, found the first time it is asked for and kept (CLAUDE.md: keep the index, rebuild it only
    /// where the state changes). ⭐ When a building or the water changes the kept line is only <b>tried</b> again (A528), and kept while
    /// it still fits: it was searched for again at every crop sown and tree felled before, and a line found anew in the middle of a
    /// visit would move a tied-up boat.
    /// </summary>
    private BoatRoute? TheBoatsRoute(SimWorld world)
    {
        Workplace? post = null;
        for (int i = 0; i < world.Workplaces.Count && post is null; i++)
        {
            if (world.Workplaces[i] is { Kind: JobKind.Merchant, IsSite: false, Closed: false } standing)
            {
                post = standing;
            }
        }

        if (post is null)
        {
            return null;
        }

        Vector2 at = InViewTiles(post.Position);
        bool same = ReferenceEquals(_boatRouteFor.World, world) && _boatRouteFor.PostId == post.Id && _boatRouteFor.At == at;
        (int, int) ground = (world.SettledStandingGeneration, DryHanded.Rebuilds); // not the trial houses (D1313)
        if (same && ground == _boatRouteTriedAt)
        {
            return _boatRoute;
        }

        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        GeneratedMap map = world.Map;
        Func<Vector2, bool> open = TakenDown(OpenWaterAsDrawn(world), map.MinX, map.MinY, map.Width, map.Height), bridged = p => world.BridgeAt(new GridPos(Mathf.RoundToInt(p.X), Mathf.RoundToInt(p.Y))) is not null;
        _boatRouteTriedAt = ground;
        if (same && _boatRoute is BoatRoute kept && kept.DrySamples(open, 0f, kept.Length) <= _boatRouteDry
            && (kept.AtAnchor || BoatRoute.HullFits(kept.Berth.At, kept.Berth.Heading, p => open(p) && !bridged(p))))
        {
            TieTheBoat(world, kept, at, open); // a building raised over a stake sends it along the bank
            BoatRouteMs = (BoatRouteMs.Found, System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            return kept;
        }

        _boatRouteFor = (world, post.Id, at);
        BoatRoutesFound++;
        var water = new bool[map.Width * map.Height];
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                water[(y * map.Width) + x] = map.TerrainAt(new GridPos(map.MinX + x, map.MinY + y)) == Terrain.Water;
            }
        }

        _boatRoute = BoatRoute.Find(map.MinX, map.MinY, map.Width, map.Height, water, at, MapGenerator.CourseOf(world.Config, world.Seed), open, bridged);
        _boatRouteDry = _boatRoute?.DrySamples(open, 0f, _boatRoute.Length) ?? 0;
        TieTheBoat(world, _boatRoute, at, open);
        BoatRouteMs = (System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds, BoatRouteMs.Tried);
        return _boatRoute;
    }

    /// <summary>The ropes and their ribbons for a line just found or tried (A528, A649): staked on the bank, never under a building.</summary>
    private void TieTheBoat(SimWorld world, BoatRoute? route, Vector2 post, Func<Vector2, bool> open)
    {
        List<Footprint> standing = world.EverythingStanding().Select(b => b.Shape).ToList();
        _boatRopes = route is not { AtAnchor: false } tied ? new() : BoatRoute.RopesOf(tied.Berth.At, tied.Berth.Heading, post, open, built: p => standing.Exists(b => BoatRoute.StakeTouches(b, p)))
            .Select(r => (Ribbon: RopeStrip(r.From, r.Stake), r.Stake)).Select(r => (r.Ribbon.Points, r.Ribbon.Uvs, r.Ribbon.Indices, r.Stake)).ToList();
    }

    /// <summary>How many places along the kept line the hull brushes the bank — a river narrower than the boat; 0 nearly always.</summary>
    private int _boatRouteDry;

    /// <summary>
    /// ⭐ Whether a point, in view tiles, is open water <b>as the player sees it</b> (A528): the valley's mix at its eight texels a
    /// tile, where the water's share is a half or more — the line the bank's ink is drawn on — less the ground given back under
    /// the buildings (A524), and clear of every fishing hut's dock and the rowing boat beside it. Off the map the river runs on.
    /// With no watercolour baked, the sim's own water tiles.
    /// </summary>
    private Func<Vector2, bool> OpenWaterAsDrawn(SimWorld world)
    {
        SimConfig config = world.Config;
        int wide = config.MapWidth, tall = config.MapHeight;
        byte[]? mix = _valley?.WeightsBytes is { } held && held.Length == wide * tall * ValleyTexture.WeightsPerTile * ValleyTexture.WeightsPerTile * 4 ? held : null;
        byte[]? dry = ValleyWatercolourLook.Current.DryUnderBuildings > 0f && ReferenceEquals(_dryOf, world) ? _dryBytes : null;
        var docks = new List<(Vector2 From, Vector2 To)>();
        foreach (Workplace hut in world.Workplaces)
        {
            if (hut.Kind == JobKind.Fisher && FishingSpotOf(world, InViewTiles(hut.Position)) is (Vector2 spot, Vector2 way))
            {
                docks.Add((InViewTiles(hut.Position), spot + (way * DockAndBoatPast)));
            }
        }

        return at =>
        {
            foreach ((Vector2 from, Vector2 to) in docks)
            {
                if (Geometry2D.GetClosestPointToSegment(at, from, to).DistanceSquaredTo(at) < DockAndBoatWide * DockAndBoatWide)
                {
                    return false;
                }
            }

            return WaterIsDrawnAt(at.X + 0.5f - config.MapMinX, at.Y + 0.5f - config.MapMinY, wide, tall, mix, dry,
                (x, y) => world.Map.TerrainAt(new GridPos(config.MapMinX + x, config.MapMinY + y)) == Terrain.Water);
        };
    }

    /// <summary>
    /// Pure: a question about the map's points asked once at each of the mix's texels and read back from the answers (A528) — the
    /// search for a line asks some millions of points, a few thousand of them different.
    /// </summary>
    internal static Func<Vector2, bool> TakenDown(Func<Vector2, bool> open, int minX, int minY, int wide, int tall)
    {
        const int per = ValleyTexture.WeightsPerTile;
        var answers = new byte[wide * per * tall * per];
        return at =>
        {
            int x = Mathf.FloorToInt((at.X + 0.5f - minX) * per), y = Mathf.FloorToInt((at.Y + 0.5f - minY) * per);
            if (x < 0 || y < 0 || x >= wide * per || y >= tall * per)
            {
                return true;
            }

            ref byte answer = ref answers[(y * wide * per) + x];
            if (answer == 0)
            {
                answer = (byte)(open(new Vector2(((x + 0.5f) / per) + minX - 0.5f, ((y + 0.5f) / per) + minY - 0.5f)) ? 1 : 2);
            }

            return answer == 1;
        };
    }

    /// <summary>How far past the fisher's standing place a dock and its rowing boat reach, and how far either side, in tiles.</summary>
    private const float DockAndBoatPast = 0.55f, DockAndBoatWide = 0.7f;

    /// <summary>
    /// Pure (A528): whether the valley is drawn as water at a point counted in tiles from the map's corner — as the shader reads it
    /// (<c>terrain_weights</c>): the mix's water share, less what the mask under the buildings gives the land, at a half or more.
    /// </summary>
    internal static bool WaterIsDrawnAt(float x, float y, int wide, int tall, byte[]? mix, byte[]? dry, Func<int, int, bool> waterTile)
    {
        if (x < 0f || y < 0f || x >= wide || y >= tall)
        {
            return true;
        }

        if (mix is null)
        {
            return waterTile((int)x, (int)y);
        }

        // The map's rim tile is read at its middle: the bake mixes the rim's last texels with the paper past it, and the river runs on.
        x = Mathf.Clamp(x, 0.5f, wide - 0.5f);
        y = Mathf.Clamp(y, 0.5f, tall - 0.5f);
        const int per = ValleyTexture.WeightsPerTile;
        float share = mix[((((int)(y * per) * wide * per) + (int)(x * per)) * 4) + 3] / 255f;
        if (dry is not null && share >= 0.5f)
        {
            float under = dry[((int)(y * DryPerTile) * wide * DryPerTile) + (int)(x * DryPerTile)] / 255f;
            share *= 1f - (ValleyWatercolourLook.Current.DryUnderBuildings * Mathf.SmoothStep(0.05f, 0.45f, under));
        }

        return share >= 0.5f;
    }

    /// <summary>The boat, if one is on the water: painted (A439), or the stand-in's hull and sail, turned the way it sails.</summary>
    private void DrawTheBoat()
    {
        SimWorld world = _world!;
        if (world.Boat is not TradeBoat boat || TheBoatsRoute(world) is not BoatRoute route)
        {
            return;
        }

        bool fromUpriver = world.Config.Neighbours[boat.NeighbourId].Direction == NeighbourDirection.Upriver;
        (bool shown, Vector2 at, Vector2 heading) = route.Where(world.Tick + _alpha, boat.AppearsAtTick, boat.DocksAtTick, boat.LeavesAtTick, world.BoatSailTicks, fromUpriver);
        if (!shown)
        {
            return;
        }

        // ⭐ Painted with the watercolour on (A439, VillageMap.BoatPainted.cs); the stand-in otherwise, as it always was.
        if (DrawPaintedBoat(world, boat, at, heading))
        {
            return;
        }

        foreach (Vector2[] part in BoatShape(at, heading))
        {
            Vector2[] screen = part.Select(ToScreen).ToArray();
            DrawColoredPolygon(screen, part.Length == 6 ? HullColour : SailColour);
            DrawPolyline(screen.Append(screen[0]).ToArray(), HullEdge, 1f);
        }
    }

    /// <summary>
    /// <c>boat:</c> (D606) — rivers drawn by hand, west to east and north to south, a post on a bank: the line runs edge to
    /// edge on water and passes the mooring; a boat from upriver is at its edge when it appears, at the mooring while tied
    /// up, past it once it leaves and gone when it has sailed off; one from downriver comes in from the other edge.
    /// </summary>
    /// <remarks>
    /// ⚠️ Not probed: <i>once per post</i> against the live world — the view cannot raise a post (D596). The cache is one
    /// key (<see cref="TheBoatsRoute"/>), read on every frame a boat is out.
    /// </remarks>
    public string TheBoatSailsTheRiver()
    {
        var faults = new List<string>();
        foreach ((string course, bool alongX) in new[] { ("we", true), ("ns", false) })
        {
            const int Long = 30, Wide = 12;
            int width = alongX ? Long : Wide, height = alongX ? Wide : Long;
            var water = new bool[width * height];
            for (int i = 0; i < water.Length; i++)
            {
                int across = alongX ? i / width : i % width;
                water[i] = across >= 4 && across <= 7;
            }

            Vector2 post = alongX ? new Vector2(15f, 2f) : new Vector2(2f, 15f);
            if (BoatRoute.Find(0, 0, width, height, water, post, course) is not BoatRoute route)
            {
                faults.Add($"no line found on a {course} river");
                continue;
            }

            Vector2 first = route.Points[0], last = route.Points[^1];
            bool edgeToEdge = alongX ? first.X == 0f && last.X == width - 1 : first.Y == 0f && last.Y == height - 1;
            int dry = 0;
            for (int k = 0; k + 1 < route.Points.Length; k++)
            {
                for (int q = 0; q < 4; q++)
                {
                    Vector2 at = route.Points[k].Lerp(route.Points[k + 1], q / 4f);
                    int x = Mathf.RoundToInt(at.X), y = Mathf.RoundToInt(at.Y);
                    dry += x < 0 || y < 0 || x >= width || y >= height || !water[(y * width) + x] ? 1 : 0;
                }
            }

            const ulong Appears = 100, Docks = 108, Leaves = 148, Sail = 8;
            (bool inView, Vector2 coming, Vector2 heading) = route.Where(Appears, Appears, Docks, Leaves, Sail, true);
            (_, Vector2 docked, _) = route.Where(Docks + 5, Appears, Docks, Leaves, Sail, true);
            (_, Vector2 going, _) = route.Where(Leaves + (Sail / 2), Appears, Docks, Leaves, Sail, true);
            (bool stillThere, _, _) = route.Where(Leaves + Sail, Appears, Docks, Leaves, Sail, true);
            (bool before, _, _) = route.Where(Appears - 1, Appears, Docks, Leaves, Sail, true);
            (_, Vector2 fromBelow, Vector2 upHeading) = route.Where(Appears, Appears, Docks, Leaves, Sail, false);
            float Along(Vector2 p) => alongX ? p.X : p.Y;
            const float mooring = 15f;
            string? fault = !edgeToEdge ? $"the {course} line runs from {first} to {last}, not edge to edge"
                : dry > 0 ? $"{dry} samples of the {course} line are on land"
                : !inView || before || stillThere ? $"on the {course} river the boat shows {before}/{inView}/{stillThere} before, as it appears and after it has gone"
                : Along(coming) > 0.5f || Along(heading) <= 0f ? $"a boat from upriver on the {course} river appears at {coming} heading {heading}"
                : Mathf.Abs(Along(docked) - mooring) > 1.01f ? $"a boat tied up on the {course} river is at {docked}, not by the post"
                : Along(going) <= mooring + 1f ? $"a boat leaving on the {course} river is at {going}, not past the post"
                : Along(fromBelow) < (alongX ? width : height) - 1.5f || Along(upHeading) >= 0f ? $"a boat from downriver on the {course} river appears at {fromBelow} heading {upHeading}"
                : null;
            if (fault is not null)
            {
                faults.Add(fault);
            }
        }

        // ⛔ A boat never cuts a corner of land: two stretches of water meeting only corner to corner are not a channel
        // (D606's V4 scored zero on straight rivers alone).
        var kinked = new bool[30 * 12];
        for (int i = 0; i < kinked.Length; i++)
        {
            int x = i % 30, y = i / 30;
            kinked[i] = x < 15 ? y >= 2 && y <= 4 : y >= 5 && y <= 7;
        }

        if (BoatRoute.Find(0, 0, 30, 12, kinked, new Vector2(5f, 1f), "we") is not null)
        {
            faults.Add("a river joined only corner to corner is sailed across the land at the corner");
        }

        return faults.Count == 0
            ? "[widths] boat: ✅ on rivers west–east and north–south the line runs edge to edge on water past the post; a boat from upriver appears at its edge, ties up by the post, sails on past it and is gone; one from downriver comes in from the other edge; water meeting only at a corner is not sailed"
            : $"[widths] boat: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>A boat's hull (six points) and sail (three) in tile coordinates, at a place and a heading — pure, for the probe.</summary>
    internal static Vector2[][] BoatShape(Vector2 at, Vector2 heading)
    {
        Vector2 along = heading.Normalized() * 0.65f;
        Vector2 across = new Vector2(-heading.Y, heading.X).Normalized() * 0.22f;
        Vector2[] hull =
        {
            at + along, at + (along * 0.45f) + across, at - (along * 0.85f) + across,
            at - along, at - (along * 0.85f) - across, at + (along * 0.45f) - across,
        };
        Vector2[] sail = { at + (along * 0.35f), at - (along * 0.55f) + (across * 2.2f), at - (along * 0.55f) };
        return new[] { hull, sail };
    }
}
