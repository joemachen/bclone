using Godot;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>river bank:</c> line (D1394).</summary>
public partial class VillageMap
{
    private const int BankPer = ValleyTexture.WeightsPerTile;

    /// <summary>
    /// ⭐ Painted ground and the river's drawn bank, asked at the middle of every texel of the mix, where the share is the mix's own byte and
    /// nothing here is read back from the cut. <b>A river made up</b>, four tiles wide with a cove in its west bank and a point on its east,
    /// homes on both: none of the wash on the water, none of the land bare up to it, no line on the water or along the bank; the plain trace
    /// fails both, by how much; ground away from the water is the same loop; one bank painted leaves the other bare; an island is washed whole;
    /// ground kept dry under a building is reached. <b>This valley's own river</b>, every kind of paint laid along it through the game's trace, against
    /// <see cref="WaterIsDrawnAt"/>. <b>The brush</b> over it: red on all the drawn water under it and on none of the land it may paint.
    /// </summary>
    internal string PaintEndsAtTheDrawnBank()
    {
        var faults = new List<string>();
        (string was, string now) = TheMadeUpRiver(faults);
        string along = AlongThisValleysRiver(faults);
        return faults.Count == 0
            ? $"[widths] river bank: ✅ a made-up river with a cove and a point, both banks painted: {was} by the plain trace, {now} cut at the drawn bank, no line on the water or along it, ground away from it the same loop, the far bank bare, an island whole, the ground under a building reached; {along}"
            : "[widths] river bank: ⛔ " + string.Join("; ", faults);
    }

    private static (string Was, string Now) TheMadeUpRiver(List<string> faults)
    {
        const int wide = 24, tall = 20, minX = -12, minY = -10;
        static bool Water(int x, int y) =>
            (x is >= 10 and <= 13 || (x is 8 or 9 && y is >= 8 and <= 10)) && !(x == 13 && y is >= 7 and <= 11) && !(x == 12 && y is >= 9 and <= 10);
        byte[] mix = AMixOf(Water, wide, tall);
        var bank = new DrawnBank(mix, null, 0f, wide, tall, minX, minY, Water);

        // Rows 2 to 17, both banks to four tiles from the map's side; and a square of its own far from the water.
        HashSet<Vector2I> west = Cells((x, y) => x is >= 4 and < 12 && y is >= 2 and <= 17 && !Water(x, y));
        HashSet<Vector2I> both = Cells((x, y) => x is >= 4 and <= 19 && y is >= 2 and <= 17 && !Water(x, y));
        HashSet<Vector2I> inland = Cells((x, y) => x is >= 0 and <= 2 && y is >= 4 and <= 7);
        HashSet<Vector2I> Cells(Func<int, int, bool> tile)
        {
            var cells = new HashSet<Vector2I>();
            for (int i = 0; i < wide * tall * SubTile.PerTile * SubTile.PerTile; i++)
            {
                int x = i % (wide * SubTile.PerTile), y = i / (wide * SubTile.PerTile);
                if (tile(x / SubTile.PerTile, y / SubTile.PerTile))
                {
                    cells.Add(new Vector2I(x + (minX * SubTile.PerTile), y + (minY * SubTile.PerTile)));
                }
            }

            return cells;
        }

        float Share(int i) => mix[(i * 4) + 3] / 255f;
        (int Wet, int Bare) Count(List<Vector2[]> loops, Func<int, int, bool> asked)
        {
            bool[] washed = Washed(ZoneOutline.Fill(loops).Select(p => InTileSpace(p, SubTile.PerTile)).ToArray(), wide, tall, minX, minY);
            int wet = 0, bare = 0;
            for (int i = 0; i < washed.Length; i++)
            {
                wet += washed[i] && Share(i) > 0.52f ? 1 : 0;
                bare += !washed[i] && Share(i) < 0.48f && asked(i % (wide * BankPer) / BankPer, i / (wide * BankPer) / BankPer) ? 1 : 0;
            }

            return (wet, bare);
        }

        // Asked a tile inside the paint's own ends, where only the river can leave the land bare.
        static bool Between(int x, int y) => x is >= 5 and <= 18 && y is >= 3 and <= 16;
        (int wetWas, int bareWas) = Count(ZoneOutline.Trace(both, SubTile.PerTile), Between);
        (List<Vector2[]> loops, List<Vector2[]> lines) = bank.Cut(ZoneOutline.Trace(bank.Carried(both), SubTile.PerTile), both);
        (int wetNow, int bareNow) = Count(loops, Between);
        if (wetWas < 20 || bareWas < 20)
        {
            faults.Add($"the made-up river does not show the fault: the plain trace lays {wetWas} texels on the water and leaves {bareWas} bare");
        }

        if (wetNow != 0 || bareNow != 0)
        {
            faults.Add($"cut at the bank, {wetNow} texels of the wash are on the water and {bareNow} of the land beside it are bare (want 0 and 0)");
        }

        int onWater = lines.Sum(l => l.Count(p => bank.ShareAt(p) > 0.53f));
        int along = lines.Sum(l => Enumerable.Range(1, l.Length - 1).Count(i => Mathf.Abs(bank.ShareAt(l[i]) - 0.5f) < 0.01f && Mathf.Abs(bank.ShareAt(l[i - 1]) - 0.5f) < 0.01f));
        int ends = lines.Sum(l => new[] { l[0], l[^1] }.Count(p => Mathf.Abs(bank.ShareAt(p) - 0.5f) < 0.02f));
        if (lines.Count != 2 || onWater != 0 || along != 0 || ends != 4)
        {
            faults.Add($"its edge is {lines.Count} lines (want 2, one a bank), {onWater} points on the water, {along} pieces along the bank, {ends} of 4 ends at it");
        }

        List<Vector2[]> away = ZoneOutline.Trace(bank.Carried(inland), SubTile.PerTile), plain = ZoneOutline.Trace(inland, SubTile.PerTile);
        (List<Vector2[]> kept, List<Vector2[]> edge) = bank.Cut(away, inland);
        if (kept.Count != 1 || edge.Count != 1 || !kept[0].AsSpan().SequenceEqual(plain[0]) || !edge[0].AsSpan().SequenceEqual(plain[0]))
        {
            faults.Add("ground away from the water is not the loop it was");
        }

        // A brook a tile wide, drawn a little to one side of its tile, from 11.2 to 12.2: the paint is carried to its middle, 12.5, past the far bank.
        static bool Brook(int x, int y) => x == 12;
        var thin = new byte[mix.Length];
        for (int i = 0; i < thin.Length / 4; i++)
        {
            float cx = ((i % (wide * BankPer)) + 0.5f) / BankPer;
            thin[(i * 4) + 3] = (byte)Mathf.RoundToInt(255f * Mathf.Clamp(1f - Mathf.Abs(cx - 11.7f), 0f, 1f));
        }

        var brook = new DrawnBank(thin, null, 0f, wide, tall, minX, minY, Brook);
        HashSet<Vector2I> near = Cells((x, y) => x is >= 4 and < 12 && y is >= 2 and <= 17);
        List<Vector2[]> oneBank = brook.Cut(ZoneOutline.Trace(brook.Carried(near), SubTile.PerTile), near).Loops;
        float farthest = oneBank.Max(l => l.Max(p => InTileSpace(p, SubTile.PerTile).X)) - minX + 0.5f;
        if (oneBank.Count != 1 || farthest > 11.25f)
        {
            faults.Add($"one bank of a brook painted, the wash is {oneBank.Count} pieces and reaches {farthest:F2} (want 1, to the near bank at 11.2)");
        }

        // An island three tiles square in a lake, painted: the lake's bank goes round it, and its ground is no water.
        static bool Island(int x, int y) => x is >= 10 and <= 12 && y is >= 8 and <= 10;
        static bool Lake(int x, int y) => x is >= 6 and <= 16 && y is >= 4 and <= 14 && !Island(x, y);
        mix = AMixOf(Lake, wide, tall);
        HashSet<Vector2I> isle = Cells(Island);
        var lake = new DrawnBank(mix, null, 0f, wide, tall, minX, minY, Lake);
        (List<Vector2[]> isleLoops, List<Vector2[]> isleLines) = lake.Cut(ZoneOutline.Trace(lake.Carried(isle), SubTile.PerTile), isle);
        (int isleWet, int isleBare) = Count(isleLoops, Island);
        if (isleLoops.Count != 1 || isleLines.Count != 0 || isleWet != 0 || isleBare != 0)
        {
            faults.Add($"an island painted is {isleLoops.Count} pieces with {isleLines.Count} lines (want 1, and none: its bank is its edge), {isleWet} texels on the water and {isleBare} bare");
        }

        // A building two tiles square standing out over the water from the west bank, its ground kept dry.
        var dry = new byte[wide * tall * DryPerTile * DryPerTile];
        for (int i = 0; i < dry.Length; i++)
        {
            int x = i % (wide * DryPerTile) / DryPerTile, y = i / (wide * DryPerTile) / DryPerTile;
            dry[i] = x is >= 9 and <= 10 && y is >= 14 and <= 15 ? (byte)255 : (byte)0;
        }

        mix = AMixOf(Water, wide, tall);
        var built = new DrawnBank(mix, dry, 1f, wide, tall, minX, minY, Water, bank);
        (List<Vector2[]> round, List<Vector2[]> roundEdge) = built.Cut(ZoneOutline.Trace(built.Carried(west), SubTile.PerTile), west);
        if (roundEdge.Count != 1)
        {
            faults.Add($"round a building at the bank the edge is {roundEdge.Count} lines (want 1, none left along the bank)");
        }

        bool[] under = Washed(ZoneOutline.Fill(round).Select(p => InTileSpace(p, SubTile.PerTile)).ToArray(), wide, tall, minX, minY);
        int reached = 0;
        for (int y = 14 * BankPer; y < 16 * BankPer; y++)
        {
            for (int x = 10 * BankPer; x < (10 * BankPer) + 6; x++)
            {
                reached += under[(y * wide * BankPer) + x] ? 1 : 0;
            }
        }

        if (reached != 2 * BankPer * 6)
        {
            faults.Add($"of the ground kept dry under a building at the bank, {reached} of {2 * BankPer * 6} texels are washed");
        }

        return ($"{wetWas} texels on the water and {bareWas} of the land bare", $"{wetNow} and {bareNow}");
    }

    /// <summary>
    /// A mix as the bake lays one: each texel's water the share of water tiles in a round kernel a tile across the half, smooth to its rim.
    /// </summary>
    private static byte[] AMixOf(Func<int, int, bool> water, int wide, int tall)
    {
        var mix = new byte[wide * BankPer * tall * BankPer * 4];
        for (int i = 0; i < mix.Length / 4; i++)
        {
            float cx = ((i % (wide * BankPer)) + 0.5f) / BankPer, cy = ((i / (wide * BankPer)) + 0.5f) / BankPer;
            float wet = 0f, all = 0f;
            for (int y = (int)cy - 2; y <= (int)cy + 2; y++)
            {
                for (int x = (int)cx - 2; x <= (int)cx + 2; x++)
                {
                    float far = new Vector2(x + 0.5f - cx, y + 0.5f - cy).Length();
                    float w = 1f - Mathf.SmoothStep(0f, 1.5f, far);
                    all += w;
                    wet += water(Math.Clamp(x, 0, wide - 1), Math.Clamp(y, 0, tall - 1)) ? w : 0f;
                }
            }

            mix[(i * 4) + 3] = (byte)Mathf.RoundToInt(255f * wet / all);
        }

        return mix;
    }

    /// <summary>Which texels' middles lie under triangles in tile space — a hair off the middle, which a cell's own diagonal runs through.</summary>
    private static bool[] Washed(Vector2[] triangles, int wide, int tall, int minX, int minY)
    {
        int across = wide * BankPer, down = tall * BankPer;
        var washed = new bool[across * down];
        var corner = new Vector2(minX - 0.5f, minY - 0.5f) + (new Vector2(0.013f, 0.029f) / BankPer);
        for (int t = 0; t + 2 < triangles.Length; t += 3)
        {
            Vector2 a = ((triangles[t] - corner) * BankPer) - new Vector2(0.5f, 0.5f), b = ((triangles[t + 1] - corner) * BankPer) - new Vector2(0.5f, 0.5f),
                c = ((triangles[t + 2] - corner) * BankPer) - new Vector2(0.5f, 0.5f);
            Vector2 least = a.Min(b).Min(c), most = a.Max(b).Max(c);
            for (int y = Math.Max(0, Mathf.CeilToInt(least.Y)); y <= Math.Min(down - 1, Mathf.FloorToInt(most.Y)); y++)
            {
                for (int x = Math.Max(0, Mathf.CeilToInt(least.X)); x <= Math.Min(across - 1, Mathf.FloorToInt(most.X)); x++)
                {
                    var p = new Vector2(x, y);
                    float ab = (b - a).Cross(p - a), bc = (c - b).Cross(p - b), ca = (a - c).Cross(p - c);
                    if ((ab >= 0f && bc >= 0f && ca >= 0f) || (ab <= 0f && bc <= 0f && ca <= 0f))
                    {
                        washed[(y * across) + x] = true;
                    }
                }
            }
        }

        return washed;
    }

    private string AlongThisValleysRiver(List<string> faults)
    {
        if (_world is not SimWorld world || TheBankAsDrawn() is null || _valley.WeightsBytes is not byte[] mix)
        {
            faults.Add("no watercolour river to paint along");
            return string.Empty;
        }

        SimConfig config = world.Config;
        ZoneMap zones = world.Zones;
        int wide = config.MapWidth, tall = config.MapHeight;
        bool Water(int x, int y) => x < 0 || y < 0 || x >= wide || y >= tall || world.Map.TerrainAt(new GridPos(config.MapMinX + x, config.MapMinY + y)) == Terrain.Water;
        bool ByTheWater(int x, int y, int reach)
        {
            for (int i = 0; i < ((2 * reach) + 1) * ((2 * reach) + 1); i++)
            {
                int nx = x - reach + (i % ((2 * reach) + 1)), ny = y - reach + (i / ((2 * reach) + 1));
                if (nx >= 0 && ny >= 0 && nx < wide && ny < tall && Water(nx, ny))
                {
                    return true;
                }
            }

            return false;
        }

        var land = new List<GridPos>();
        for (int i = 0; i < wide * tall; i++)
        {
            var tile = new GridPos(config.MapMinX + (i % wide), config.MapMinY + (i / wide));
            if (!Water(i % wide, i / wide) && ByTheWater(i % wide, i / wide, 3) && !world.StandsOn(tile)
                && zones.WorkGroundOwner(tile) == 0 && !zones.IsResidential(tile) && !zones.IsHarvest(tile) && !zones.IsDestroy(tile))
            {
                land.Add(tile);
            }
        }

        const int nobody = 987_654; // two grounds no workplace answers for, side by side in strips: traced as a wood's is, with no field's or face's lines
        int WhoseStrip(GridPos t) => nobody + (((t.X - config.MapMinX) / 7) & 1);
        var laid = land.ToHashSet();
        byte[]? dry = ValleyWatercolourLook.Current.DryUnderBuildings > 0f && ReferenceEquals(_dryOf, world) ? _dryBytes : null;
        var said = new List<string>();
        foreach ((Layer layer, string name) in new[] { (Layer.Residential, "homes"), (Layer.WorkGround, "a wood"), (Layer.Harvest, "harvest"), (Layer.Destroy, "destroy") })
        {
            void Paint(GridPos t, bool on)
            {
                switch (layer)
                {
                    case Layer.Residential: zones.SetResidential(t, on); break;
                    case Layer.WorkGround: zones.SetWorkGround(t, on ? WhoseStrip(t) : 0); break;
                    case Layer.Harvest: zones.SetHarvest(t, on); break;
                    default: zones.SetDestroy(t, on); break;
                }
            }

            try
            {
                foreach (GridPos t in land)
                {
                    Paint(t, true);
                }

                TraceTheZonesIfTheyMoved(zones);
                Vector2[] wash = _zoneFills.Where(f => f.Layer == layer && (layer != Layer.WorkGround || f.Owner >= nobody)).SelectMany(f => f.Triangles).ToArray();
                bool[] washed = Washed(wash, wide, tall, config.MapMinX, config.MapMinY);
                bool[] theirs = Washed(_zoneFills.Where(f => f.Layer == Layer.WorkGround && f.Owner == nobody + 1).SelectMany(f => f.Triangles).ToArray(), wide, tall, config.MapMinX, config.MapMinY);
                bool[] ours = Washed(_zoneFills.Where(f => f.Layer == Layer.WorkGround && f.Owner == nobody).SelectMany(f => f.Triangles).ToArray(), wide, tall, config.MapMinX, config.MapMinY);
                int wet = 0, bare = 0, asked = 0, both = 0;
                for (int i = 0; i < washed.Length; i++)
                {
                    int tx = i % (wide * BankPer) / BankPer, ty = i / (wide * BankPer) / BankPer;
                    if (Mathf.Abs((mix[(i * 4) + 3] / 255f) - 0.5f) < 0.02f || tx == 0 || ty == 0 || tx == wide - 1 || ty == tall - 1 || dry is not null && NearAMark(dry, i))
                    {
                        continue; // the bank itself, the map's rim, and the edge of a building's dry ground, whose wobble only the shader and the cut read
                    }

                    bool drawnWater = WaterIsDrawnAt(((i % (wide * BankPer)) + 0.5f) / BankPer, ((i / (wide * BankPer)) + 0.5f) / BankPer, wide, tall, mix, null, Water);
                    wet += washed[i] && drawnWater ? 1 : 0;
                    both += ours[i] && theirs[i] ? 1 : 0;

                    // the land of a painted tile whose neighbours are all painted or water, so nothing but the river edges it
                    if (!drawnWater && AllPaintedOrWater(tx, ty))
                    {
                        asked++;
                        bare += washed[i] ? 0 : 1;
                    }
                }

                if (wet != 0 || bare != 0 || both != 0 || asked < 1000)
                {
                    faults.Add($"{name} painted along this valley's river: {wet} texels on the water, {bare} of {asked} of the land beside it bare, {both} washed twice where two grounds meet");
                }

                said.Add($"{name} {asked}");
                if (layer == Layer.Residential)
                {
                    TheBrushEndsThere(faults, land, mix, Water);
                }
            }
            finally
            {
                foreach (GridPos t in land)
                {
                    Paint(t, false);
                }

                TraceTheZonesIfTheyMoved(zones);
            }
        }

        ABuildingBesideItMovesIt(faults);
        return $"painted along this valley's river, none on the water and none of the land at it bare ({string.Join(", ", said)} texels); the brush red on the drawn water alone";

        bool AllPaintedOrWater(int x, int y)
        {
            GridPos first = Enumerable.Range(0, 9).Select(i => new GridPos(config.MapMinX + x - 1 + (i % 3), config.MapMinY + y - 1 + (i / 3))).FirstOrDefault(laid.Contains);
            for (int i = 0; i < 9; i++)
            {
                int nx = x - 1 + (i % 3), ny = y - 1 + (i / 3);
                var tile = new GridPos(config.MapMinX + nx, config.MapMinY + ny);

                // the harvest wash is two fills, work and waiting, each rounded where they meet: asked where all is the one
                if (!Water(nx, ny) && (!laid.Contains(tile) || _spentMarks.Contains(tile) != _spentMarks.Contains(first)))
                {
                    return false;
                }
            }

            return !Water(x, y) || ByLaid(x, y);
        }

        // A water tile with some painted land beside it: the bank swings out over it, and the wash with it.
        bool ByLaid(int x, int y) => new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Any(d => laid.Contains(new GridPos(config.MapMinX + x + d.Item1, config.MapMinY + y + d.Item2)));

        bool NearAMark(byte[] mask, int texel)
        {
            int px = texel % (wide * BankPer) * DryPerTile / BankPer, py = texel / (wide * BankPer) * DryPerTile / BankPer;
            for (int i = 0; i < 25; i++)
            {
                int x = px - 2 + (i % 5), y = py - 2 + (i / 5);
                if (x >= 0 && y >= 0 && x < wide * DryPerTile && y < tall * DryPerTile && mask[(y * wide * DryPerTile) + x] != 0)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// The ground kept dry under a building beside the river moves the bank, and the zones are traced again to it; the mask made again as it
    /// was moves nothing. Posed on the mask itself, put back after.
    /// </summary>
    private void ABuildingBesideItMovesIt(List<string> faults)
    {
        if (_dryBytes is null || ValleyWatercolourLook.Current.DryUnderBuildings <= 0f)
        {
            faults.Add("no mask of the ground kept dry under buildings to pose one on");
            return;
        }

        byte[] was = (byte[])_dryBytes.Clone();
        ZoneMap zones = _world!.Zones;
        TraceTheZonesIfTheyMoved(zones);
        (DrawnBank? bank, int traced) = (TheBankAsDrawn(), _zoneTraceVersion);
        try
        {
            MadeAgain();
            bool still = ReferenceEquals(TheBankAsDrawn(), bank);
            TraceTheZonesIfTheyMoved(zones);
            still &= _zoneTraceVersion == traced;
            _dryBytes.AsSpan(_dryBytes.Length / 2, 64).Fill(255);
            MadeAgain();
            bool moved = !ReferenceEquals(TheBankAsDrawn(), bank);
            TraceTheZonesIfTheyMoved(zones);
            moved &= _zoneTraceVersion == traced + 1;
            if (!still || !moved)
            {
                faults.Add($"the dry ground made again as it was leaves the bank and the trace {still}; a building beside the river moves both {moved}");
            }
        }
        finally
        {
            was.CopyTo(_dryBytes, 0);
            MadeAgain();
            TraceTheZonesIfTheyMoved(zones);
        }

        void MadeAgain() => DryHanded = DryHanded with { Rebuilds = DryHanded.Rebuilds + 1 };
    }

    /// <summary>The homes' brush held over a stretch of the bank: its red against the drawn water, texel by texel.</summary>
    private void TheBrushEndsThere(List<string> faults, List<GridPos> land, byte[] mix, Func<int, int, bool> water)
    {
        SimWorld world = _world!;
        SimConfig config = world.Config;
        int wide = config.MapWidth, tall = config.MapHeight;
        (int radiusWas, BrushShape shapeWas, SubTile hoveredWas) = (_brushRadius, _brushShape, _hoveredSub);
        try
        {
            _brushShape = BrushShape.Round;
            _brushRadius = 14;
            BeginPainting(1);

            // where the sim would refuse nothing but the water, so all the red is the river's
            GridPos at = land.FirstOrDefault(t => world.Map.Contains(new GridPos(t.X - 5, t.Y - 5)) && world.Map.Contains(new GridPos(t.X + 5, t.Y + 5))
                && Ring(t, 1).Any(Wet) && Ring(t, 4).All(n => Wet(n) || world.CanPaintResidential(n).Allowed));
            if (at == default)
            {
                faults.Add("no stretch of bank here to hold the brush over");
                return;
            }

            _hoveredSub = SubTile.Of(at, 2, 2);
            (HashSet<Vector2I> under, HashSet<Vector2I> refused) = TheBrushfulUnderTheCursor(1);
            (_, Vector2[] fill, Vector2[] no) = TheBrushfulTraced(under, refused);
            bool kept = ReferenceEquals(no, TheBrushfulTraced(new HashSet<Vector2I>(under), new HashSet<Vector2I>(refused)).No);
            bool[] all = Washed(fill.Select(p => InTileSpace(p, SubTile.PerTile)).ToArray(), wide, tall, config.MapMinX, config.MapMinY);
            bool[] red = Washed(no.Select(p => InTileSpace(p, SubTile.PerTile)).ToArray(), wide, tall, config.MapMinX, config.MapMinY);
            int redOnLand = 0, notRed = 0, reds = 0;
            for (int i = 0; i < red.Length; i++)
            {
                float share = mix[(i * 4) + 3] / 255f;
                redOnLand += red[i] && share < 0.48f ? 1 : 0;
                notRed += all[i] && !red[i] && share > 0.52f ? 1 : 0;
                reds += red[i] ? 1 : 0;
            }

            if (redOnLand != 0 || notRed != 0 || reds < 50 || !kept)
            {
                faults.Add($"the brush over the bank at {at}: {redOnLand} texels red on the land, {notRed} of the water under it not red, {reds} red; kept while nothing under it moves {kept}");
            }
        }
        finally
        {
            PutTheToolDown();
            (_brushRadius, _brushShape, _hoveredSub) = (radiusWas, shapeWas, hoveredWas);
        }

        bool Wet(GridPos t) => water(t.X - config.MapMinX, t.Y - config.MapMinY);
        static IEnumerable<GridPos> Ring(GridPos t, int reach) =>
            Enumerable.Range(0, ((2 * reach) + 1) * ((2 * reach) + 1)).Select(i => new GridPos(t.X - reach + (i % ((2 * reach) + 1)), t.Y - reach + (i / ((2 * reach) + 1))));
    }
}
