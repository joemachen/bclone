using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>painted stall:</c> line (A429, <c>specs/market-stall-art.md §4</c>), named from the spec (art traps 17, 25) — it
/// rides on <c>building yards:</c>'s return after the herbalist's hut's (trap 73), so a crash there loses every line after it.
/// </remarks>
public partial class VillageMap
{
    internal string TheMarketStallHolds()
    {
        try
        {
            var faults = new List<string>();
            const float ppt = 40f;
            var centre = new Vector2(500f, 500f);
            Color colour = new("#c8743c");
            static int Count(List<RoofPiece> pieces, string part) => pieces.Count(p => p.Part == part && p.Kind == RoofPieceKind.Fill);
            static Vector2 Middle(RoofPiece p) => p.Points.Aggregate(Vector2.Zero, (a, b) => a + b) / p.Points.Length;
            Vector2 Local(Vector2 at, ushort facing)
            {
                float a = facing * Mathf.Tau / 65536f;
                Vector2 d = (at - centre) / ppt;
                return new Vector2((d.X * Mathf.Cos(a)) + (d.Y * Mathf.Sin(a)), (-d.X * Mathf.Sin(a)) + (d.Y * Mathf.Cos(a)));
            }

            // §0: the stall's look is its own; a store raised as a stall asks for it, the market and every other store do not.
            RoofLook stall = RoofOf(BuildingKind.MarketStall);
            if (stall.Form != RoofForm.Stall || stall.Yard != YardKind.Market)
            {
                faults.Add($"the stall's look is {stall.Form} reading {stall.Yard} (want Stall reading Market)");
            }

            foreach ((StoreKind kind, BuildingKind? raised, RoofForm want) in new (StoreKind, BuildingKind?, RoofForm)[]
            {
                (StoreKind.Market, BuildingKind.MarketStall, RoofForm.Stall), (StoreKind.Market, BuildingKind.Market, RoofForm.Market),
                (StoreKind.Market, null, RoofForm.Market), (StoreKind.Granary, BuildingKind.Granary, RoofForm.Roof),
            })
            {
                if (StoreLookOf(kind, raised)?.Form != want)
                {
                    faults.Add($"a {kind} raised as {raised?.ToString() ?? "nothing"} is drawn as {StoreLookOf(kind, raised)?.Form} (want {want})");
                }
            }

            Goods[] shelf = { Goods.Produce, Goods.Fish, Goods.Bread, Goods.Clothing, Goods.Cheese };
            List<RoofPiece> Draw(float wide, float deep, ushort facing, int kinds) =>
                RoofDrawing(stall, centre, wide, deep, facing, colour, ppt, null, centre, 3, false, new YardState(Piles: string.Join(",", shelf.Take(kinds).Select(g => $"{(int)g}.3"))));

            // §2: one awning, striped, its hem and two posts, over one counter — and none of the market's three.
            List<RoofPiece> full = Draw(1.6f, 0.8f, 0, 4);
            if (Count(full, "awning") != 1 || Count(full, "awning stripe") < 5 || Count(full, "hem") < 5 || Count(full, "pole") != 2
                || Count(full, "counter") != 1 || Count(full, "stall") + Count(full, "stall stripe") > 0)
            {
                faults.Add($"the stall has {Count(full, "awning")} awnings, {Count(full, "awning stripe")} stripes, {Count(full, "hem")} scallops, "
                    + $"{Count(full, "pole")} posts, {Count(full, "counter")} counters, {Count(full, "stall")} of the market's awnings "
                    + "(want 1, 5 or more, 5 or more, 2, 1, 0)");
            }

            // §2: the awning the market's own — its cream and its stripes the colours the market draws its front faces with.
            List<RoofPiece> market = RoofDrawing(RoofOf(StoreKind.Market)!.Value, centre, 1.6f, 1.6f, 0, colour, ppt, null, centre, 3, false);
            bool Among(string stallPart, string marketPart) =>
                full.Where(p => p.Part == stallPart && p.Kind == RoofPieceKind.Fill)
                    .All(p => market.Any(m => m.Part == marketPart && m.Kind == RoofPieceKind.Fill && m.Colour.IsEqualApprox(p.Colour)));
            if (!Among("awning", "stall") || !Among("awning stripe", "stall stripe"))
            {
                faults.Add($"the stall's awning is not the market's (cream {Among("awning", "stall")}, stripes {Among("awning stripe", "stall stripe")})");
            }

            // A442: the goods it holds as themselves on the counter — none, one, two … four of five, each good's own painting.
            for (int kinds = 0; kinds <= 5; kinds++)
            {
                List<RoofPiece> drawn = Draw(1.6f, 0.8f, 0, kinds);
                int shown = shelf.Count(g => drawn.Any(p => p.Part == g.ToString() && p.Kind == RoofPieceKind.Textured));
                if (shown != Mathf.Min(kinds, 4))
                {
                    faults.Add($"holding {kinds} goods the counter shows {shown} (want {Mathf.Min(kinds, 4)})");
                }
            }

            // §2: the counter on the long side nearest the door, the awning behind it — four doors, long across and long down.
            var frame = new RoofFrame(Vector2.Zero, 0, 1f);
            foreach ((float hw, float hd, Vector2 door) in new[]
            {
                (0.8f, 0.4f, new Vector2(0, 1)), (0.8f, 0.4f, new Vector2(0, -1)), (0.4f, 0.8f, new Vector2(1, 0)), (0.4f, 0.8f, new Vector2(-1, 0)),
            })
            {
                var pieces = new List<RoofPiece>();
                Stall(pieces, frame, hw, hd, colour, false, 3, door, null);
                RoofPiece? counter = pieces.FirstOrDefault(p => p.Part == "counter" && p.Kind == RoofPieceKind.Fill);
                RoofPiece? awning = pieces.FirstOrDefault(p => p.Part == "awning" && p.Kind == RoofPieceKind.Fill);
                float c = counter is null ? float.NaN : Middle(counter).Dot(door);
                float a = awning is null ? float.NaN : Middle(awning).Dot(door);
                if (!(c > 0.1f) || !(a < c))
                {
                    faults.Add($"a {hw * 2:0.0} × {hd * 2:0.0} stall with its door to {door}: the counter at {c:0.00}, the awning at {a:0.00} toward it "
                        + "(want the counter past 0.1, the awning behind it)");
                }
            }

            // Every thing on its ground — the extent, the drawn size ÷ 0.8 — at four turns, long across and long down.
            foreach ((float w, float d) in new[] { (1.6f, 0.8f), (0.8f, 1.6f) })
            {
                foreach (ushort facing in new ushort[] { 0, 10000, 30000, 50000 })
                {
                    float gw = (w / 0.8f / 2f) + 0.03f;
                    float gd = (d / 0.8f / 2f) + 0.03f;
                    string[] outside = Draw(w, d, facing, 4)
                        .Where(p => !p.Part.Contains("shadow", StringComparison.Ordinal))
                        .Where(p => p.Points.Any(q => Mathf.Abs(Local(q, facing).X) > gw || Mathf.Abs(Local(q, facing).Y) > gd))
                        .Select(p => p.Part).Distinct().ToArray();
                    if (outside.Length > 0)
                    {
                        faults.Add($"the stall {w / 0.8f:0} × {d / 0.8f:0} at turn {facing} has {string.Join(", ", outside)} off its ground");
                        break;
                    }
                }
            }

            return faults.Count == 0
                ? "[widths] painted stall: ✅ a stall's look its own, reading the market's yard — a store raised as a stall drawn with it, the market, an unraised market and the granary not; one striped awning, its hem and two posts over one counter, none of the market's three; its cream and stripes the market's; each good it holds as itself, four at most; the counter on the long side nearest the door at four doors, the awning behind it; every thing on its ground at four turns, long across and long down (A429)"
                : $"[widths] painted stall: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] painted stall: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
