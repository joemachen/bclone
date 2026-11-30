using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>infirmary:</c> line (A364, <c>specs/infirmary-art.md §5</c>), named from the spec (art traps 17, 25) — it rides on
/// <c>herbalist's hut:</c>'s return after the herbalist's poses (trap 73). The infirmary has no <c>BuildingKind</c> in <c>main</c> yet
/// (W6 piece 3 makes it), so the probe draws <see cref="VillageMap.InfirmaryLook"/> itself at the slice's 3 × 2.
/// </remarks>
public partial class VillageMap
{
    internal string TheInfirmaryHolds()
    {
        try
        {
            var faults = new List<string>();
            const float ppt = 40f;
            var centre = new Vector2(500f, 500f);
            Color colour = new("#8b78a6");
            List<RoofPiece> Draw(float wide, float deep, ushort facing, YardState s) =>
                RoofDrawing(InfirmaryLook, centre, wide, deep, facing, colour, ppt, null, centre, 5, false, s);
            Vector2 Local(Vector2 at, ushort facing)
            {
                float a = facing * Mathf.Tau / 65536f;
                Vector2 d = (at - centre) / ppt;
                return new Vector2((d.X * Mathf.Cos(a)) + (d.Y * Mathf.Sin(a)), (-d.X * Mathf.Sin(a)) + (d.Y * Mathf.Cos(a)));
            }

            static int Count(List<RoofPiece> pieces, string part) => pieces.Count(p => p.Part == part && p.Kind == RoofPieceKind.Fill);
            static Vector2 Middle(RoofPiece p) => p.Points.Aggregate(Vector2.Zero, (a, b) => a + b) / p.Points.Length;

            // §5: the ward behind, along the footprint's long axis; the yard in front on the door's side, clear of it — at four doors.
            foreach (Vector2 way in new[] { new Vector2(0, 1), new Vector2(1, 0), new Vector2(0, -1), new Vector2(-1, 0) })
            {
                YardLayout l = LayoutOf(YardKind.Infirmary, 1.2f, 0.8f, way, way * (Mathf.Abs(way.X) > 0.5f ? 1.2f : 0.8f), 5);
                bool wayIsX = Mathf.Abs(way.X) > 0.5f;
                float roofFront = l.RoofAt.Dot(way) + (wayIsX ? l.RoofHw : l.RoofHd);
                float yardBack = l.YardAt.Dot(way) - l.YardShort;
                if (l.RoofAt.Dot(way) >= 0f || l.YardAt.Dot(way) <= 0f || yardBack <= roofFront || l.RoofHw <= l.RoofHd)
                {
                    faults.Add($"door {way}: the ward at {l.RoofAt}, {l.RoofHw:0.00} × {l.RoofHd:0.00}, the yard at {l.YardAt} from {yardBack:0.00} "
                        + $"(want the ward behind and long along x, the yard in front, clear of the ward's front at {roofFront:0.00})");
                }
            }

            string[] garden = { "herb bed", "herb", "garden path", "wattle", "drying rack", "herb bundle" };
            for (byte taken = 0; taken <= InfirmaryBeds; taken++)
            {
                for (byte tended = 0; tended <= taken; tended++)
                {
                    List<RoofPiece> drawn = Draw(2.4f, 1.6f, 0, new YardState(Stock: 3, Stock2: taken, Tended: tended));
                    bool open = taken > 0;
                    int flues = drawn.Count(p => p.Part == "chimney" && p.Kind == RoofPieceKind.Fill && p.Colour == ChimneyFlue);
                    int want = open ? InfirmaryBeds : 0;
                    if (Count(drawn, "ward floor") != (open ? 1 : 0) || Count(drawn, "bed") != want || Count(drawn, "sleeper head") != taken
                        || Count(drawn, "blanket folded") != (open ? InfirmaryBeds - taken : 0) || Count(drawn, "bedside remedy") != tended
                        || (drawn.Any(p => p.Part.StartsWith("louvre", StringComparison.Ordinal)) == open) || flues != 1
                        || Count(drawn, "sheet") != (open ? 4 : 0) || drawn.Any(p => garden.Contains(p.Part)))
                    {
                        faults.Add($"{taken} in, {tended} tended: floor {Count(drawn, "ward floor")}, beds {Count(drawn, "bed")}, sleepers "
                            + $"{Count(drawn, "sleeper head")}, made {Count(drawn, "blanket folded")}, jars by beds {Count(drawn, "bedside remedy")}, "
                            + $"louvre {drawn.Any(p => p.Part.StartsWith("louvre", StringComparison.Ordinal))}, flues {flues}, sheets {Count(drawn, "sheet")}, "
                            + $"garden {drawn.Any(p => garden.Contains(p.Part))} (want {(open ? 1 : 0)}, {want}, {taken}, {(open ? InfirmaryBeds - taken : 0)}, "
                            + $"{tended}, {!open}, 1, {(open ? 4 : 0)}, False)");
                    }
                }
            }

            // §5: the remedies one jar each, to six; the shelf only with a jar on it.
            for (byte held = 0; held <= 8; held++)
            {
                List<RoofPiece> drawn = Draw(2.4f, 1.6f, 0, new YardState(Stock: held));
                int want = Math.Min((int)held, InfirmaryBeds);
                if (Count(drawn, "remedy") != want || (Count(drawn, "remedy shelf") == 1) != (held > 0))
                {
                    faults.Add($"{held} remedies: {Count(drawn, "remedy")} jars, {Count(drawn, "remedy shelf")} shelves (want {want}, {(held > 0 ? 1 : 0)})");
                }
            }

            // At four turns, a full ward: the beds on its floor, none on another or on the stove, the chimney over the stove; and every
            // thing on its building's ground (the extent, the drawn size ÷ 0.8).
            foreach (ushort facing in new ushort[] { 0, 10000, 30000, 50000 })
            {
                List<RoofPiece> drawn = Draw(2.4f, 1.6f, facing, new YardState(Stock: 6, Stock2: InfirmaryBeds, Tended: InfirmaryBeds));
                Rect2 Bounds(RoofPiece p)
                {
                    Vector2[] q = p.Points.Select(x => Local(x, facing)).ToArray();
                    float x0 = q.Min(v => v.X), y0 = q.Min(v => v.Y);
                    return new Rect2(x0, y0, q.Max(v => v.X) - x0, q.Max(v => v.Y) - y0);
                }

                RoofPiece? floor = drawn.FirstOrDefault(p => p.Part == "ward floor" && p.Kind == RoofPieceKind.Fill);
                RoofPiece? stove = drawn.FirstOrDefault(p => p.Part == "stove" && p.Kind == RoofPieceKind.Fill);
                RoofPiece? flue = drawn.FirstOrDefault(p => p.Part == "chimney" && p.Kind == RoofPieceKind.Fill && p.Colour == ChimneyFlue);
                if (floor is null || stove is null || flue is null)
                {
                    faults.Add($"turn {facing}: floor {floor is not null}, stove {stove is not null}, flue {flue is not null}");
                    continue;
                }

                Rect2 room = Bounds(floor).Grow(0.01f);
                Rect2[] beds = drawn.Where(p => p.Part == "bed" && p.Kind == RoofPieceKind.Fill).Select(Bounds).ToArray();
                string[] off = drawn.Where(p => p.Part is "bed" or "blanket" or "blanket folded" or "sleeper" or "sleeper head" or "pillow" or "stool")
                    .Where(p => p.Points.Any(q => !room.HasPoint(Local(q, facing)))).Select(p => p.Part).Distinct().ToArray();
                int crossing = 0;
                for (int i = 0; i < beds.Length; i++)
                {
                    for (int j = i + 1; j < beds.Length; j++)
                    {
                        crossing += beds[i].Grow(-0.01f).Intersects(beds[j].Grow(-0.01f)) ? 1 : 0;
                    }
                }

                bool onStove = beds.Any(b => b.Grow(-0.01f).Intersects(Bounds(stove).Grow(-0.01f)));
                float flueOff = (Local(Middle(flue), facing) - Local(Middle(stove), facing)).Length();
                if (off.Length > 0 || crossing > 0 || onStove || flueOff > 0.08f)
                {
                    faults.Add($"turn {facing}: {string.Join(", ", off)} off the floor, {crossing} beds on beds, a bed on the stove {onStove}, "
                        + $"the flue {flueOff:0.00} from the stove (want none, 0, False, under 0.08)");
                }

                string[] outside = drawn
                    .Where(p => !p.Part.Contains("shadow", StringComparison.Ordinal) && !p.Part.StartsWith("face", StringComparison.Ordinal)
                        && !p.Part.StartsWith("chimney", StringComparison.Ordinal) && !p.Part.StartsWith("ground", StringComparison.Ordinal)
                        && !p.Part.StartsWith("step", StringComparison.Ordinal))
                    .Where(p => p.Points.Any(q => Mathf.Abs(Local(q, facing).X) > 1.53f || Mathf.Abs(Local(q, facing).Y) > 1.03f))
                    .Select(p => p.Part).Distinct().ToArray();
                if (outside.Length > 0)
                {
                    faults.Add($"turn {facing}: {string.Join(", ", outside)} off its 3 × 2 ground");
                }
            }

            // ⭐ A367, the hook-up: the infirmary drawn in its own look and the hut and the stall in theirs; the ward's state to six; the
            // patients counted one at a time; no face over a painted infirmary.
            if (WorkplaceLookOf(JobKind.Herbalist, true) != InfirmaryLook || WorkplaceLookOf(JobKind.Herbalist, false).Yard != YardKind.Herbalist
                || WorkplaceLookOf(JobKind.Marketer, false) != RoofOf(JobKind.Marketer))
            {
                faults.Add($"the looks: an infirmary {WorkplaceLookOf(JobKind.Herbalist, true).Yard}, a hut {WorkplaceLookOf(JobKind.Herbalist, false).Yard} (want Infirmary, Herbalist)");
            }

            YardState big = WardState(9, 8, 9), some = WardState(2, 3, 1), none = WardState(0, 0, 5);
            (int Taken, int Tended) counted = default;
            foreach (bool tended in new[] { true, false, true })
            {
                counted = NoteAPatient(counted, tended);
            }

            if (big != new YardState(Stock: 6, Stock2: 6, Tended: 6) || some != new YardState(Stock: 2, Stock2: 3, Tended: 1) || none.Tended != 0
                || counted != (3, 2) || FaceOverTheInfirmary(true) || !FaceOverTheInfirmary(false))
            {
                faults.Add($"the ward: (9, 8, 9) reads {big.Stock}/{big.Stock2}/{big.Tended}, (2, 3, 1) {some.Stock}/{some.Stock2}/{some.Tended}, "
                    + $"none tended {none.Tended}; three noted {counted}; a face painted {FaceOverTheInfirmary(true)}, unpainted {FaceOverTheInfirmary(false)} "
                    + "(want 6/6/6, 2/3/1, 0; (3, 2); False, True)");
            }

            return faults.Count == 0
                ? "[widths] infirmary: ✅ the ward behind and long, the yard in front clear of it at four doors; nobody in, the roof whole with its louvre, no sheets; 1–6 in, the roof off — six beds, a sleeper in each taken, the rest made, a jar by each tended, four sheets out; one flue, over the stove; no herb garden; the remedies one jar each to six, the shelf only with a jar; at four turns the beds on the floor, apart, off the stove, everything on its 3 × 2 ground (A364); drawn in its own look where the hut and the stall keep theirs, its beds and remedies to six, its patients counted one by one, no face over it painted (A367)"
                : $"[widths] infirmary: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] infirmary: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
