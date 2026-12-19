using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's questions of what D1313 keeps between frames (<c>view-speed.md §3</c>): each kept answer is the one asked afresh.</summary>
public partial class VillageMap
{
    /// <summary>⭐ What is kept is what would be made again, and is made again when it should be — <b>a probe line</b> (D1313).</summary>
    public string WhatIsKeptIsWhatItWas()
    {
        var faults = new List<string>();
        SimWorld world = _world!;

        // A market is a workplace and a store in one place: the workplace's look takes no slot, so the store's stays laid.
        var at = new Vector2(-9998f, -9998f);
        var asStore = new RoofSignature(new RoofLook(RoofForm.Market, RoofMaterial.Shingle), at, 2f, 2f, 0, Colors.Orange, false, null, at, 5);
        RoofSignature asWork = asStore with { Look = new RoofLook(RoofForm.ByItsStore, RoofMaterial.Shingle), Seed = 6 };
        int before = RoofLayings;
        RoofCache first = CachedRoof(asStore);
        RoofCache work = CachedRoof(asWork);
        RoofCache again = CachedRoof(asStore);
        int laid = RoofLayings - before;
        _roofCache.Remove(at);
        if (laid != 1 || !ReferenceEquals(first, again) || again.Was is not null || work.Runs.Count != 0)
        {
            faults.Add($"a market drawn by its store and its workplace: {laid} layings, the store's kept {ReferenceEquals(first, again)}, drawn over an older look {again.Was is not null}, the workplace's {work.Runs.Count} runs (want 1, true, false, 0)");
        }

        // One family's plot moves, and only its own yard is laid again.
        Dictionary<int, List<GridPos>> plots = _plotTilesByOwner.ToDictionary(p => p.Key, p => p.Value);
        Dictionary<int, int> versions = _plotVersions.ToDictionary(p => p.Key, p => p.Value);
        _plotTilesByOwner.Clear();
        _plotTilesByOwner[1] = new List<GridPos> { new(1, 1), new(2, 1) };
        _plotTilesByOwner[2] = new List<GridPos> { new(5, 5), new(6, 5) };
        TakeThePlots(new Dictionary<int, List<GridPos>> { [1] = new() { new(1, 1), new(2, 1) }, [2] = new() { new(5, 5) }, [3] = new() { new(9, 9) } });
        (int same, int moved, int gone) = (Moved(1), Moved(2), Moved(3));
        _plotTilesByOwner.Clear();
        foreach ((int owner, List<GridPos> tiles) in plots)
        {
            _plotTilesByOwner[owner] = tiles;
        }

        _plotVersions.Clear();
        foreach ((int owner, int version) in versions)
        {
            _plotVersions[owner] = version;
        }

        if (same != 0 || moved != 1 || gone != 1)
        {
            faults.Add($"the plots' versions: an unmoved plot's moved {same}, a grown one's {moved}, a lost one's {gone} (want 0, 1, 1)");
        }

        // What is drawn over a tile, kept, against every building asked.
        _drawnOverAt = default;
        int wrong = 0, over = 0;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < world.Map.Tiles.Count; i++)
            {
                var tile = new GridPos(world.Map.MinX + (i % world.Map.Width), world.Map.MinY + (i / world.Map.Width));
                object? asked = LookUpWhatIsDrawnOver(world, tile);
                wrong += ReferenceEquals(WhatIsDrawnOver(tile), asked) ? 0 : 1;
                over += asked is null ? 0 : 1;
            }
        }

        // A house handed on with nothing raised: the family that left it is not kept as its holder.
        // ⚠️ The probe's village has no house yet, so one is posed on open ground and taken away.
        Household family = world.Households[0];
        Point? was = family.HomePosition;
        GridPos open = world.Map.FoundingSite;
        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            var tile = new GridPos(world.Map.MinX + (i % world.Map.Width), world.Map.MinY + (i / world.Map.Width));
            if (world.Map.Tiles[i] == Terrain.Grass && LookUpWhatIsDrawnOver(world, tile) is null)
            {
                open = tile;
                break;
            }
        }

        _drawnOverAt = default;
        family.HomePosition = Point.CentreOf(open);
        bool lived = ReferenceEquals(WhatIsDrawnOver(open), family);
        family.HomePosition = null;
        bool handedOn = WhatIsDrawnOver(open) is null;
        family.HomePosition = was;

        _drawnOverAt = default;
        if (wrong != 0 || over == 0 || !lived || !handedOn)
        {
            faults.Add($"what is drawn over a tile: {wrong} answers kept wrong of {over} tiles drawn over; a house its family's {lived}, and not once they have left it {handedOn} (want 0 of some, true, true)");
        }

        // The points under a building, asked of the ones near the tile, against every building asked: round each building, wherever it
        // stands. ⚠️ The dry banks' own line asks only the shore, and the probe's village has nothing there: a reach of 0 passed it.
        Kith.Sim.Config.SimConfig config = world.Config;
        Dictionary<int, List<(Footprint Shape, bool Dry)>> nearEach = WhatStandsNearEachTile(world, config);
        int disagree = 0, under = 0;
        foreach ((Footprint shape, _) in world.EverythingStanding())
        {
            GridPos middle = shape.Origin.ToTile();
            for (int y = Math.Max(0, middle.Y - config.MapMinY - 4); y <= Math.Min(config.MapHeight - 1, middle.Y - config.MapMinY + 4); y++)
            {
                for (int x = Math.Max(0, middle.X - config.MapMinX - 4); x <= Math.Min(config.MapWidth - 1, middle.X - config.MapMinX + 4); x++)
                {
                    for (int p = 0; p < DryPerTile * DryPerTile; p++)
                    {
                        bool slow = UnderADryBuilding(world, config, x, y, p % DryPerTile, p / DryPerTile);
                        disagree += slow == UnderADryBuildingNear(nearEach, config, x, y, p % DryPerTile, p / DryPerTile) ? 0 : 1;
                        under += slow ? 1 : 0;
                    }
                }
            }
        }

        if (disagree != 0 || under == 0)
        {
            faults.Add($"the ground under the buildings: {disagree} points answered otherwise than every building asked, {under} points under one (want 0 of some)");
        }

        // The paths laid in bands of rows, against one pass; and a mix of two fields against the sum itself.
        var lanes = new[]
        {
            new TrailNetwork.Lane(new[] { new Vector2(0.5f, 0.5f), new Vector2(4f, 3.5f), new Vector2(11f, 9.5f) }, new byte[] { 1, 2, 2 }, false, true, true),
            new TrailNetwork.Lane(new[] { new Vector2(0.5f, 9f), new Vector2(11f, 1f) }, new byte[] { 2, 1 }, false, true, true),
        };
        (Vector2, byte)[] meets = { (new Vector2(5f, 5f), 2) };
        byte[] banded = PathField(lanes, meets, 0, 0, 12, 11, rows: 3);
        byte[] whole = PathField(lanes, meets, 0, 0, 12, 11, rows: int.MaxValue / 2);
        bool bandsHold = banded.AsSpan().SequenceEqual(whole) && whole.Distinct().Count() > 8;
        var from = new byte[300_000];
        var to = new byte[from.Length];
        for (int i = 0; i < from.Length; i++)
        {
            from[i] = (byte)(i * 7);
            to[i] = (byte)(i % 3 == 0 ? from[i] : i * 13);
        }

        byte[] mixed = LerpPathField(from, to, 0.37f);
        int unmixed = 0;
        for (int i = 0; i < mixed.Length; i++)
        {
            unmixed += mixed[i] == (byte)Math.Clamp(MathF.Round(from[i] + ((to[i] - from[i]) * 0.37f)), 0f, 255f) ? 0 : 1;
        }

        if (!bandsHold || unmixed != 0)
        {
            faults.Add($"the paths' field in bands as in one pass {bandsHold}, a mix of two fields wrong in {unmixed} bytes (want true, 0)");
        }

        // The pen: Godot's own widths; a picture inside a picture is one, and nothing is left on the pen.
        (float, float)[] strokes = { StrokeOf(1f), StrokeOf(2.5f), StrokeOf(5f), StrokeOf(8f) };
        (float, float)[] godots = { (0.5f, 0.625f), (1.25f, 1.25f), (4.375f, 1.25f), (7.375f, 1.25f) };
        int held, left;
        _penDepth++;
        _penDepth++;
        PenFill(new[] { Vector2.Zero, Vector2.Right, Vector2.One }, Colors.White);
        PenLine(Vector2.Zero, Vector2.One, Colors.White, 2f);
        _penDepth--;
        LayThePen();
        held = _penCorners.Count;
        _penDepth--;
        int lifted = LiftThePen().Corners.Length;
        left = _penPoints.Count + _penColours.Count + _penCorners.Count + _penDepth;
        if (!strokes.SequenceEqual(godots) || held != 9 + 54 || lifted != held || left != 0)
        {
            faults.Add($"the pen: strokes {string.Join(" ", strokes)} (want {string.Join(" ", godots)}), {held} corners held in an open picture and {lifted} lifted (want 63), {left} left after (want 0)");
        }

        return faults.Count == 0
            ? $"[widths] what is kept: ✅ a market is laid once for its two owners; a plot that moves lays its own yard again and no other; what is drawn over a tile is every building's answer ({over / 2} tiles), a house handed on too; so is the ground under them ({under} points); paths in bands and mixes are one pass's bytes; the pen's strokes are Godot's and nothing stays on it"
            : $"[widths] what is kept: ⛔ {string.Join("; ", faults)}";

        int Moved(int owner) => _plotVersions.GetValueOrDefault(owner) - versions.GetValueOrDefault(owner);
    }
}
