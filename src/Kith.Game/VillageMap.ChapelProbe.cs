using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>chapel and its bell:</c> line (A493, <c>specs/chapel-art.md §4</c>) — every expectation named from the spec, never
/// read back from the code's own tables (art traps 17, 25). Rides on the painted buildings' line.
/// </remarks>
public partial class VillageMap
{
    internal string TheChapelAndItsBellHold()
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

            // §2: the chapel and the church are looks of their own, the chapel shingled and the church slate.
            RoofLook chapel = RoofOf(JobKind.Priest);
            Want(chapel.Form == RoofForm.Chapel && chapel.Material == RoofMaterial.Shingle, $"the chapel is a {chapel.Form} in {chapel.Material} (want its own, shingled)");
            Want(ChurchLook.Form == RoofForm.Church && ChurchLook.Material == RoofMaterial.Slate, $"the church is a {ChurchLook.Form} in {ChurchLook.Material} (want its own, slate)");

            // The 3×2 ground at 0.8, a door on a long side (north, at no turn), drawn at 40 px a tile.
            const float ppt = 40f, wide = 2.4f, deep = 1.6f;
            var centre = new Vector2(500f, 500f);
            var door = new Door(default, default, Compass.North, Compass.North, DoorBlock.None, default, false);
            Color trade = TradeGlyph.ColourOf(JobKind.Priest);
            List<RoofPiece> Draw(RoofLook look, bool fallenIn) => RoofDrawing(look, centre, wide, deep, 0, trade, ppt, door, centre, 7, fallenIn);
            bool Has(List<RoofPiece> pieces, string part) => pieces.Any(p => p.Part == part);
            string Missing(List<RoofPiece> pieces, params string[] parts) => string.Join(", ", parts.Where(part => !Has(pieces, part)));

            List<RoofPiece> c = Draw(chapel, false), ch = Draw(ChurchLook, false), cRuin = Draw(chapel, true), chRuin = Draw(ChurchLook, true);
            string lack = Missing(c, "nave", "chancel", "porch", "bell-cote", "belfry", "hub", "hung bell");
            Want(lack.Length == 0 && !Has(c, "tower"), $"the chapel lacks {lack} or has a tower");
            lack = Missing(ch, "nave", "chancel", "porch", "tower", "spire", "belfry", "hub", "hung bell");
            Want(lack.Length == 0 && !Has(ch, "bell-cote"), $"the church lacks {lack} or has a bell-cote");

            // Ruined: no bell, no spire; the bell-cote's stump and the tower's open well stay.
            Want(!Has(cRuin, "hung bell") && !Has(cRuin, "hub") && Has(cRuin, "bell-cote"), "a ruined chapel keeps its bell, or loses its bell-cote's stump");
            Want(!Has(chRuin, "hung bell") && !Has(chRuin, "spire") && Has(chRuin, "tower"), "a ruined church keeps its bell or spire, or loses its tower");

            // Everything on its ground: no point of the nave, the porch, the tower or the bell past the whole 3 × 2 tiles it stands on
            // (drawn at 0.8 of them), the shadows and the step aside — every building's fall past its edge.
            float reachX = wide / 0.8f / 2f * ppt, reachY = deep / 0.8f / 2f * ppt;
            foreach ((string name, List<RoofPiece> pieces) in new[] { ("chapel", c), ("church", ch) })
            {
                string[] off = pieces.Where(p => !p.Part.StartsWith("shadow") && p.Part != "step" && p.Points.Any(q => Mathf.Abs(q.X - centre.X) > reachX || Mathf.Abs(q.Y - centre.Y) > reachY))
                    .Select(p => p.Part).Distinct().ToArray();
                Want(off.Length == 0, $"the {name}'s {string.Join(", ", off)} off its ground");
            }

            // The bell hangs at the front — below the bell-cote's or tower's middle on screen — and only the bell swings: a run of its
            // own, its headstock still. The church's bell at the west end: left of the nave's middle at no turn.
            foreach ((string name, List<RoofPiece> pieces, string hangsIn) in new[] { ("chapel", c, "bell-cote"), ("church", ch, "tower") })
            {
                Vector2 holder = MiddleOf(pieces.Where(p => p.Part == hangsIn));
                Vector2 bell = MiddleOf(pieces.Where(p => p.Part == "hung bell"));
                Want(bell.Y > holder.Y && Mathf.Abs(bell.X - holder.X) < 0.05f * ppt, $"the {name}'s bell hangs at {bell - holder} from its {hangsIn}'s middle (want below it, under it)");
                Want(holder.X < centre.X, $"the {name}'s {hangsIn} at {holder.X - centre.X} from the middle (want the west end)");
                List<RoofRun> runs = RoofRuns(pieces, ppt);
                Want(runs.Count(r => r.Turns) >= 1 && pieces.Where(Swings).All(p => p.Part == "hung bell"), $"the {name}'s bell is no run of its own, or something else swings with it");
                Want(pieces.FirstOrDefault(p => p.Part == "hub") is RoofPiece hub && !Swings(hub), $"the {name}'s headstock is missing or swings with the bell");
            }

            // The swing: up over seconds, not at once; a toll lower than a call; at rest after its seconds; held while paused; still at rest.
            float rising = BellHeightOn(0f, true, false, 1.0);
            Want(rising > 0f && rising < 1f, $"the bell jumps to its swing ({rising:F2} after a second; want between)");
            Want(Mathf.IsEqualApprox(BellHeightOn(0f, true, false, BellRingUpSeconds), 1f), "a call does not reach its full swing in its seconds");
            Want(Mathf.IsEqualApprox(BellHeightOn(0f, false, true, BellRingUpSeconds), BellTollShare) && BellTollShare < 1f, "a toll does not settle lower than a call");
            Want(Mathf.IsEqualApprox(BellHeightOn(1f, false, false, BellRestSeconds), 0f) && BellHeightOn(1f, false, false, 1.0) > 0f, "the bell does not come to rest, or stops dead");
            Want(Mathf.IsEqualApprox(BellHeightOn(0.4f, true, false, 0.0), 0.4f), "the bell moves while paused");
            Want(BellSwingAt(0f, 1.3) == 0f && BellRingAt(0f, 1.3).Strength == 0f, "a bell at rest swings or rings");
            (float near, float loud) = BellRingAt(1f, (Mathf.Pi / 2.0) + 0.05);
            (float far, float faint) = BellRingAt(1f, (Mathf.Pi / 2.0) + 2.5);
            Want(loud > faint && far > near, $"the rings do not spread and fade from a strike ({near:F2} {loud:F2} → {far:F2} {faint:F2})");

            // The roofs their own colour a quarter toward the priest's — not the trade's near-black — and weathered as every roof.
            Color chapelRoof = ChapelRoofColour(false, trade), churchRoof = ChapelRoofColour(true, trade);
            Want(chapelRoof.Luminance > trade.Luminance + 0.12f && churchRoof.Luminance > trade.Luminance + 0.12f,
                $"the roofs are near the priest's dark ({chapelRoof.Luminance:F2}, {churchRoof.Luminance:F2} against {trade.Luminance:F2})");
            Color worn = ChapelRoofColour(false, Weathered(trade, Condition.Worn));
            Want(!worn.IsEqualApprox(chapelRoof), "a worn chapel's roof is as fresh as a sound one's");

            // The priest: the dark robe, its sleeves the same cloth, the head always bare, the stole — whoever they are, and old.
            int strays = 0;
            for (int id = 1; id <= 60; id++)
            {
                LifeStage stage = id % 5 == 0 ? LifeStage.Elder : LifeStage.Adult;
                PersonPainter.Dress dress = PersonPainter.DressOf(
                    new FigureKey(id, stage, JobKind.Priest, FigurePose.Front, false, FigureHold.None, false, false, null, false, false, false));
                if (dress.Gown != PersonPainter.PriestRobe || dress.Sleeve != PersonPainter.PriestRobe.Shade(0.86f) || dress.Head != PersonPainter.Head.Bare || dress.Hood is not null || !dress.Stoled)
                {
                    strays++;
                }
            }

            Want(strays == 0, $"{strays} of 60 priests are not in the dark robe, its sleeves, bare-headed and stoled");
            bool farmerStoled = PersonPainter.DressOf(new FigureKey(3, LifeStage.Adult, JobKind.Farmer, FigurePose.Front, false, FigureHold.None, false, false, null, false, false, false)).Stoled;
            Want(!farmerStoled, "a farmer wears the stole");

            return faults.Count == 0
                ? "[widths] chapel and its bell: ✅ the chapel its own look, shingled, the church slate; each a nave, a chancel and a porch on the door's long side, the chapel's bell-cote and the church's tower and spire at the west end; ruined, no bell or spire; all on its ground; the bell hung at the front, only it swinging about a still headstock; up over seconds, a toll lower than a call, to rest in its seconds, still while paused, rings spreading and fading; the roofs their own and weathered; 60 priests dark-robed, bare-headed and stoled, and nobody else stoled"
                : $"[widths] chapel and its bell: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"[Kith] the chapel and its bell probe threw: {e}");
            return $"[widths] chapel and its bell: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }

    private static Vector2 MiddleOf(IEnumerable<RoofPiece> pieces)
    {
        Vector2 sum = Vector2.Zero;
        int n = 0;
        foreach (RoofPiece piece in pieces)
        {
            foreach (Vector2 p in piece.Points)
            {
                sum += p;
                n++;
            }
        }

        return n == 0 ? new Vector2(float.NaN, float.NaN) : sum / n;
    }
}
