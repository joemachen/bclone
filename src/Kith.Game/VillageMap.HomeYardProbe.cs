using Godot;
using Kith.Sim.World;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>Which of a home yard's things a piece is part of, or null: each bed is its own, a line's posts and cloths are the line's.</summary>
    private static string? YardThingOf(RoofPiece piece) =>
        piece.Part.Contains("shadow", StringComparison.Ordinal) || piece.Points.Length != 4 ? null
        : piece.Part.StartsWith("washing", StringComparison.Ordinal) ? "washing line"
        : piece.Part == "garden bed" ? $"bed {piece.Points[0].X:F1} {piece.Points[0].Y:F1}"
        : piece.Part is "woodpile" or "larder" or "privy" or "woodshed" or "chopping block" or "sundial" or "bench" or "water butt" ? piece.Part : null;

    /// <summary>
    /// The things of a laid home yard that stand on one another, each pair once — asked by points spread over each painting (its clear
    /// margin left out), not by the plan's own test.
    /// </summary>
    internal static List<string> YardClashes(List<RoofPiece> laid)
    {
        (string Thing, Vector2[] Painted)[] things = laid.Select(p => (Thing: YardThingOf(p), Piece: p)).Where(t => t.Thing is not null).Select(t =>
        {
            Vector2 middle = CentreOf(t.Piece.Points);
            float painted = t.Piece.Material == RoofMaterial.YardThings ? 0.84f : 0.98f;
            return (t.Thing!, t.Piece.Points.Select(q => middle + ((q - middle) * painted)).ToArray());
        }).ToArray();
        var clashes = new SortedSet<string>(StringComparer.Ordinal);
        foreach ((string thing, Vector2[] a) in things)
        {
            Vector2[] points = Enumerable.Range(0, 45).Select(i => a[0].Lerp(a[1], (i % 9) / 8f) + ((a[3] - a[0]) * ((i / 9) / 4f))).ToArray();
            foreach ((string other, Vector2[] b) in things)
            {
                if (thing != other && !(IsBed(thing) && IsBed(other)) && points.Any(q => Within(q, b)))
                {
                    clashes.Add(string.CompareOrdinal(thing, other) < 0 ? $"{thing} on {other}" : $"{other} on {thing}");
                }
            }
        }

        return clashes.ToList();

        // Two beds of one garden may touch at a corner where the house is turned: the sim dug them, side by side.
        static bool IsBed(string thing) => thing.StartsWith("bed ", StringComparison.Ordinal);
    }

    /// <summary>
    /// The probe's <c>home yards:</c> line (<c>building-yards.md §4.2</c>): every kind of home in every painted shape, eight ways round, on plots
    /// from one tile to nine, with no bed, one and two — nothing on a bed or on anything else, under the house, over the fence or in the
    /// way in; everything there where there is room, and what is left off left off alone; the same place whatever the levels.
    /// </summary>
    internal string TheHomeYardsHold()
    {
        try
        {
            var faults = new List<string>();
            void Want(bool held, string fault)
            {
                if (!held)
                {
                    faults.Add(fault);
                }
            }

            string[] all = { "bench", "chopping block", "larder", "privy", "washing line", "water butt", "woodpile" };
            var shapes = new HashSet<string>();
            int yards = 0, tight = 0;
            foreach (BuildingKind kind in new[] { BuildingKind.Home, BuildingKind.Cottage, BuildingKind.Manor })
            {
                string[] want = kind == BuildingKind.Manor ? all.Where(t => t != "privy").Append("woodshed").Append("sundial").ToArray() : all;
                foreach ((int count, int beds) in new[] { (1, 0), (1, 1), (2, 2), (4, 0), (4, 2), (6, 2), (9, 0), (9, 2) })
                {
                    for (int seed = 0; seed < 24; seed++)
                    {
                        ushort facing = (ushort)((seed % 8) * 8192);
                        float radians = facing * Mathf.Tau / 65536f;

                        // The yard behind the house, or beside it (a door on its front either way); the beds the farthest tiles, as the sim digs them.
                        bool behind = seed % 3 != 2, square = seed % 2 == 0;
                        float quarter = Mathf.Round(radians / (Mathf.Pi / 2f)) * Mathf.Pi / 2f;
                        Vector2[] plot = Enumerable.Range(0, count).Select(i => behind ? new Vector2((i % 3) - 1f, -1f - (i / 3)) : new Vector2(1.5f + (i / 3), (i % 3) - 1f)).Select(t => t.Rotated(quarter)).ToArray();
                        Vector2[] tiles = plot.OrderByDescending(t => t.LengthSquared()).Select(t => t.Rotated(-radians)).ToArray();
                        string? garden = beds == 0 ? null : $"{(int)Goods.Cabbage}:{new string('R', beds)}";
                        var home = new GridPos(seed / 8, count);
                        List<RoofPiece> Lay(byte level) => RoofDrawing(RoofOf(kind), Vector2.Zero, 1.6f, 0.8f, facing, Colors.White, 1f, null, Vector2.Zero, 9000 + seed, false,
                            new YardState(Stock: level, Stock2: level, Garden: garden), tiles, home);
                        List<RoofPiece> laid = Lay(4);
                        shapes.UnionWith(laid.Where(p => p.Sheet is not null).Select(p => p.Sheet!));
                        string name = $"a {kind} {seed} on {count} tiles with {beds} beds";
                        yards++;

                        List<string> clashes = YardClashes(laid);
                        Want(clashes.Count == 0, $"{name}: {string.Join(", ", clashes)}");

                        // Inside the fence: a tile is square to the valley, and so is this plot (the house's own ground beside it).
                        PlacedShape? shape = PlacedOn(RoofOf(kind), home, 0.8f, 0.4f, new Vector2(0, 1), LayoutOf(RoofOf(kind).Yard, 0.8f, 0.4f, new Vector2(0, 1), new Vector2(0, 0.4f), 9000 + seed));
                        foreach (RoofPiece piece in laid.Where(p => YardThingOf(p) is string t && !t.StartsWith("bed", StringComparison.Ordinal)))
                        {
                            Vector2 middle = CentreOf(piece.Points);
                            foreach (Vector2 corner in piece.Points.Append(middle))
                            {
                                Vector2 q = middle + ((corner - middle) * (piece.Material == RoofMaterial.YardThings ? 0.84f : 0.98f)), own = q.Rotated(-radians);
                                bool inside = plot.Any(t => Mathf.Abs(q.X - t.X) <= 0.5f && Mathf.Abs(q.Y - t.Y) <= 0.5f) || (Mathf.Abs(own.X) <= 1f && Mathf.Abs(own.Y) <= 0.6f);
                                Want(inside, $"{name}: its {piece.Part} is over the fence at {q}");
                                Want(shape is null || (piece.Part == "water butt" && corner != middle) || !shape.Outline.Any(ring => Within(own, ring)), $"{name}: its {piece.Part} is under the house at {own}");
                            }
                        }

                        string[] there = laid.Select(YardThingOf).OfType<string>().Where(t => !t.StartsWith("bed", StringComparison.Ordinal)).Distinct().ToArray();
                        Want(there.All(want.Contains) && laid.Count(p => p.Part == "garden bed") == beds, $"{name} holds {string.Join(", ", there)} and {laid.Count(p => p.Part == "garden bed")} beds");
                        tight += there.Length < want.Length ? 1 : 0;
                        string[] missing = want.Except(there).Where(t => (behind && square) || t is not ("larder" or "water butt")).ToArray();
                        Want(count - beds < 4 || (missing.Length == 0 && (!(behind && square) || laid.Count(p => p.Part == "larder") == 4)), $"{name} has room, and no {string.Join(", ", missing)}; {laid.Count(p => p.Part == "larder")} in its larder");

                        // Emptied, what is left has not moved; and it is not worked out again.
                        int worked = _homeYardsPlanned;
                        List<RoofPiece> empty = Lay(0);
                        Want(_homeYardsPlanned == worked, $"{name} was worked out again though only its levels changed");
                        Want(!empty.Any(p => p.Part is "woodpile" or "larder") && empty.Where(p => YardThingOf(p) is not null).Select(p => p.Points[0])
                            .SequenceEqual(laid.Where(p => YardThingOf(p) is not (null or "woodpile" or "larder")).Select(p => p.Points[0])), $"{name}: a thing moved as its woodpile and larder emptied");
                    }
                }
            }

            Want(shapes.Count >= 9, $"only {shapes.Count} painted shapes of house were asked (want three kinds in three shapes)");
            Want(tight > yards / 10 && tight < yards / 2, $"{tight} of {yards} yards were too tight for everything (want some, not half)");

            // The way in at a door is kept open where the yard is in front of it and crowded; and no way of laying a yard places more than the one taken.
            Vector2[] around = { new(-1f, 1f), new(0f, 1f), new(1f, 1f), new(-1f, 2f), new(0f, 2f), new(1f, 2f) };
            int shorter = 0;
            foreach (int count in new[] { 1, 2, 3, 6 })
            {
                for (int seed = 0; seed < 24; seed++)
                {
                    Vector2[] front = around.OrderBy(t => t.DistanceSquaredTo(new Vector2(0.4f, 0.5f))).Take(count).ToArray();
                    HomeYardPlan Laid(bool tightly, bool blockFirst) => PlanTheHomeYard(BuildingKindTier.Cottage, front, Array.Empty<Vector2>(), 0f, new Vector2(0, 1), new Vector2(0.4f, 0.4f), 0.8f, 0.4f, 9100 + seed, null, tightly, blockFirst);
                    HomeYardPlan plan = HomeYardPlanOf(BuildingKindTier.Cottage, front, 0, 0f, new Vector2(0, 1), new Vector2(0.4f, 0.4f), 0.8f, 0.4f, 9100 + seed, null);
                    foreach ((YardSpot? spot, float deep) in new[] { (plan.Woodpile, 0.18f), (plan.Privy, 0.36f), (plan.Line, 0.17f), (plan.Block, 0.4f), (plan.Bench, 0.08f), (plan.Butt, 0.17f) })
                    {
                        Want(spot is not YardSpot s || !Touch(Box(s.At, s.Length, deep, s.Turn), Box(new Vector2(0.4f, 0.75f), 0.36f, 0.7f, 0f)), $"a yard of {count} in front of its door has a thing in the way in: {spot}");
                    }

                    int most = Math.Max(Laid(true, false).Placed, Laid(true, true).Placed), longOnes = Laid(false, false).Placed;
                    shorter += most > longOnes ? 1 : 0;
                    Want(plan.Placed == Math.Max(most, longOnes), $"a yard of {count} holds {plan.Placed} things where {Math.Max(most, longOnes)} have room");
                }
            }

            Want(shorter > 0, "no yard was too tight for the long woodpile and line and not for short ones");

            int before = _homeYardsPlanned;
            HomeYardPlan first = HomeYardPlanOf(BuildingKindTier.Cottage, around, 0, 0f, new Vector2(0, 1), null, 0.8f, 0.4f, 9200, null);
            HomeYardPlan dug = HomeYardPlanOf(BuildingKindTier.Cottage, around, 2, 0f, new Vector2(0, 1), null, 0.8f, 0.4f, 9200, null);
            Want(_homeYardsPlanned == before + 2 && first != dug, "a yard was not worked out again when its beds were dug");

            return faults.Count == 0
                ? $"[widths] home yards: ✅ {yards} yards at every kind of home in its {shapes.Count} painted shapes, eight ways round, on plots of one tile to nine with no bed, one and two: nothing on a bed or on anything else, under the house, over the fence or in the way in; everything there where four tiles are free, {tight} too tight for all of it with the rest left off; nothing moves as the woodpile and larder empty, and a yard is worked out again only when it changes"
                : $"[widths] home yards: ⛔ {faults.Count}: {string.Join("; ", faults.Take(12))}";
        }
        catch (Exception e)
        {
            return $"[widths] home yards: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
