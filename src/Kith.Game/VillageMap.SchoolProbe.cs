using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>school yard and the ward:</c> line (A445, <c>specs/building-yards.md §3.5</c>, <c>specs/infirmary-art.md §7</c>) — every
/// expectation named from the specs, never read back from the code's own tables (art traps 17, 25). Rides on the painted buildings' line.
/// </remarks>
public partial class VillageMap
{
    internal string TheSchoolYardAndTheWardHold()
    {
        try
        {
            var faults = new List<string>();
            void Want(bool ok, string what)
            {
                if (!ok)
                {
                    faults.Add(what);
                }
            }

            // §3.5: the school's look — its shingle and its stove's one chimney as before, and now a yard of its own.
            RoofLook school = RoofOf(JobKind.Teacher);
            Want(school.Yard == YardKind.School && school.Material == RoofMaterial.Shingle && school.Chimneys == 1,
                $"the school is {school.Material}, {school.Chimneys} chimneys, yard {school.Yard} (want shingle, 1, the school's)");

            // §3.5: the yard reads the school's firewood, and nothing else, by level.
            (StockRead stock, StockRead stock2, bool whileWorking) = StockReadOf(YardKind.School);
            var store = new Stockpile(Enum.GetValues<Goods>().Length);
            store.Add(Goods.Firewood, 7);
            store.Add(Goods.Logs, 30);
            int read = Read(store, stock, Array.Empty<Goods>());
            Want(stock2 == StockRead.None && !whileWorking && read == 7, $"the school's yard reads {read} of a store holding 7 firewood and 30 logs (want 7, by its store, not while working)");

            // §3.5: the roof at the back, shallower than a granary's (0.6 of the depth), the playground in front, clear of it — at four doors.
            const float half = 0.8f;
            foreach (Vector2 way in new[] { new Vector2(0, 1), new Vector2(1, 0), new Vector2(0, -1), new Vector2(-1, 0) })
            {
                YardLayout l = LayoutOf(YardKind.School, half, half, way, way * half, 5);
                bool wayIsX = Mathf.Abs(way.X) > 0.5f;
                float roofDepth = wayIsX ? l.RoofHw : l.RoofHd;
                float roofFront = l.RoofAt.Dot(way) + roofDepth;
                float yardBack = l.YardAt.Dot(way) - l.YardShort;
                Want(l.RoofAt.Dot(way) < 0f && l.YardAt.Dot(way) > 0f && yardBack > roofFront && Mathf.IsEqualApprox(roofDepth, half * 0.6f, 0.001f),
                    $"door {way}: the roof at {l.RoofAt}, {roofDepth:0.000} deep, the yard at {l.YardAt} from {yardBack:0.00} (want the roof behind, 0.480 deep, the yard in front clear of its front at {roofFront:0.00})");
            }

            // §3.5: the dressing always; the wood only while held, longer by level; one flue; everything on its 2 × 2 ground and off the roof.
            const float ppt = 40f;
            var centre = new Vector2(500f, 500f);
            static int Fills(List<RoofPiece> pieces, string part) => pieces.Count(p => p.Part == part && p.Kind == RoofPieceKind.Fill);
            static int Lines(List<RoofPiece> pieces, string part) => pieces.Count(p => p.Part == part && p.Kind is RoofPieceKind.Line or RoofPieceKind.Lines);
            float lastWood = 0f;
            for (byte level = 0; level <= 4; level++)
            {
                List<RoofPiece> drawn = RoofDrawing(school, centre, 2f * half, 2f * half, 0, new Color("#c98a3c"), ppt, null, centre, 5, false, new YardState(Stock: level));
                int flues = drawn.Count(p => p.Part == "chimney" && p.Kind == RoofPieceKind.Fill && p.Colour == ChimneyFlue);
                RoofPiece? wood = drawn.FirstOrDefault(p => p.Part == "school firewood" && p.Kind is RoofPieceKind.Fill or RoofPieceKind.Textured); // A562: painted
                float woodLong = wood is null ? 0f : Mathf.Max(wood.Points.Max(q => q.X) - wood.Points.Min(q => q.X), wood.Points.Max(q => q.Y) - wood.Points.Min(q => q.Y)) / ppt;
                Want(Lines(drawn, "hopscotch") == 1 && Lines(drawn, "hopscotch home") == 1 && Fills(drawn, "pebble") == 1 && Lines(drawn, "hoop") == 2
                    && Lines(drawn, "hoop stick") == 1 && Fills(drawn, "ball") == 1 && Fills(drawn, "bell") == 1 && Fills(drawn, "bell post") == 2 && flues == 1,
                    $"level {level}: hopscotch {Lines(drawn, "hopscotch")}+{Lines(drawn, "hopscotch home")}, pebble {Fills(drawn, "pebble")}, hoop {Lines(drawn, "hoop")}, stick {Lines(drawn, "hoop stick")}, ball {Fills(drawn, "ball")}, bell {Fills(drawn, "bell")}, posts {Fills(drawn, "bell post")}, flues {flues} (want 1+1, 1, 2, 1, 1, 1, 2, 1)");
                Want((wood is null) == (level == 0) && (level == 0 || woodLong > lastWood),
                    $"level {level}: the wood {(wood is null ? "not drawn" : $"{woodLong:0.00} long")} (want none at 0, longer at each level after {lastWood:0.00})");
                lastWood = woodLong;

                string[] outside = drawn.Where(p => !p.Part.Contains("shadow", StringComparison.Ordinal) && !p.Part.StartsWith("ground", StringComparison.Ordinal))
                    .Where(p => p.Points.Any(q => Mathf.Abs(q.X - centre.X) > 1.03f * ppt || Mathf.Abs(q.Y - centre.Y) > 1.03f * ppt))
                    .Select(p => p.Part).Distinct().ToArray();
                Want(outside.Length == 0, $"level {level}: {string.Join(", ", outside)} off its 2 × 2 ground");
            }

            // §3.5 at four turns: the playground's things are all in the yard, none on the roof.
            foreach (ushort facing in new ushort[] { 0, 16384, 32768, 49152 })
            {
                List<RoofPiece> drawn = RoofDrawing(school, centre, 2f * half, 2f * half, facing, new Color("#c98a3c"), ppt, null, centre, 5, false, new YardState(Stock: 4));
                float a = facing * Mathf.Tau / 65536f;
                Vector2 Local(Vector2 at)
                {
                    Vector2 d = (at - centre) / ppt;
                    return new Vector2((d.X * Mathf.Cos(a)) + (d.Y * Mathf.Sin(a)), (-d.X * Mathf.Sin(a)) + (d.Y * Mathf.Cos(a)));
                }

                // The door is (0, 1) in the frame with none given: the roof's front at −0.8 + 2 × 0.48 = 0.16.
                string[] onRoof = drawn.Where(p => p.Part is "hopscotch" or "hopscotch home" or "pebble" or "hoop" or "hoop stick" or "ball" or "bell" or "bell post" or "bell beam" or "school firewood")
                    .Where(p => p.Points.Any(q => Local(q).Y < 0.16f)).Select(p => p.Part).Distinct().ToArray();
                Want(onRoof.Length == 0, $"turn {facing}: {string.Join(", ", onRoof)} on the roof");
            }

            // infirmary-art.md §7: a bed at an infirmary is a roof — a patient with no home of their own in one, and the herbalist tending
            // them, are inside it (not drawn, so no face over a head); out of a bed and homeless, still seen.
            Want(UnderARoof(true, false) && UnderARoof(false, true) && !UnderARoof(false, false), "a home or an infirmary's bed is not a roof, or nothing is");
            bool inTheWard = HousedFor(VillagerState.SickInBed, ownHome: AsksForAHouse(VillagerState.SickInBed) && UnderARoof(false, true), patientHome: false);
            bool tending = HousedFor(VillagerState.TendingTheSick, ownHome: false, patientHome: UnderARoof(false, true));
            bool outdoors = HousedFor(VillagerState.SickInBed, ownHome: AsksForAHouse(VillagerState.SickInBed) && UnderARoof(false, false), patientHome: false);
            Want(!ShownAsAPerson(VillagerState.SickInBed, inTheWard) && !ShownAsAPerson(VillagerState.TendingTheSick, tending),
                "a homeless patient in the ward's bed, or the herbalist tending them, is drawn at its door");
            Want(ShownAsAPerson(VillagerState.SickInBed, inTheWard, arrived: false), "a homeless patient walking to the ward's bed is not seen on the way");
            Want(ShownAsAPerson(VillagerState.SickInBed, outdoors), "a homeless patient lying where they sleep, with no bed, is not seen");

            return faults.Count == 0
                ? "[widths] school yard and the ward: ✅ the school shingle with its one chimney and a yard of its own; the yard reads its firewood (7 of 7, not the logs); the roof at the back 0.48 deep and the playground in front, clear of it, at four doors; at every level the hopscotch, its home and pebble, the hoop and stick, the ball and the bell on two posts, one flue; the wood none at 0 and longer at each level; everything on its 2 × 2 ground, none of the playground on the roof at four turns; an infirmary's bed a roof — a homeless patient in it and the herbalist tending them inside, seen on the way, and seen with no bed"
                : $"[widths] school yard and the ward: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"[Kith] the school yard and the ward probe threw: {e}");
            return $"[widths] school yard and the ward: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
