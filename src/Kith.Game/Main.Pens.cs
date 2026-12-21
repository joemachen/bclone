using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ THE HOLDING PEN'S CARD AND ITS PROBE LINE (`specs/holding-pen.md §5.9`, §5.10). The card says what the sim says
/// (<see cref="SimWorld.SayThePen"/>); the numbers are the head and the winter's feed.
/// </summary>
public partial class Main
{
    private bool ShowPen(SimWorld world, Card card, Pen pen)
    {
        WritePenCard(card, Titled(pen.Name), world.SayThePen(pen), pen.Head, pen.Holds, pen.FeedHeld, world.PenFeedWanted(pen),
            pen.ExtentWidth, pen.ExtentHeight, pen.Facing.Raw);
        card.Portrait.Paint(_map, pen.Position);
        return true;
    }

    /// <summary>The pen's card from plain facts — so the probe can pose one where none stands.</summary>
    private void WritePenCard(Card card, string name, string sentence, int head, int holds, int feed, int wanted, int wide, int deep, ushort facing)
    {
        Title(card, name, renamable: false);
        card.Numbers.Visible = true;
        card.Storage.Visible = false;
        card.WorkersRow.Visible = false;
        card.PeopleScroll.Visible = false;
        Status(card, working: head > 0, sentence);
        Number(card, 0, $"{head} / {holds}", "head");
        Number(card, 1, $"{feed:N0}", "feed put out");
        Number(card, 2, $"{wanted:N0}", "feed the winter needs");
        card.Portrait.Show(TradeGlyph.ColourOf(JobKind.Herdsman), wide * 0.9f, deep * 0.9f, facing, null);
    }

    /// <summary>
    /// <c>pen:</c> — the pen on the Food strip beside the barn and offered with it; its beasts drawn on its own ground (its tiles and the
    /// ring round them, P3) each in its kind, still on a still clock and moving on a running one; and its card reads the head and the
    /// feed, and fits.
    /// </summary>
    private string ThePenHoldsItsBeasts()
    {
        var faults = new List<string>();
        if (CategoryOf(BuildingKind.Pen, true) != BuildCategory.Food)
        {
            faults.Add($"the pen is on {CategoryOf(BuildingKind.Pen, true)}, not Food");
        }

        bool barnWas = _barnKnown;
        _barnKnown = true;
        bool offeredWithTheBarn = EarnedYet(BuildingKind.Pen);
        _barnKnown = false;
        bool offeredWithout = EarnedYet(BuildingKind.Pen);
        _barnKnown = barnWas;
        if (!offeredWithTheBarn || offeredWithout)
        {
            faults.Add($"the pen offered with the barn {offeredWithTheBarn}, without it {offeredWithout}");
        }

        // A 2 × 2 pen at (20, 20), facing north: its ground is the 4 × 4 square round it.
        var footprint = new Footprint { Origin = new Point(Fixed.FromInt(20), Fixed.FromInt(20)), Width = 2, Height = 2, Facing = Angle.Zero };
        List<GridPos> ground = VillageMap.GroundOf(footprint, _ => true);
        var on = new HashSet<GridPos>(ground);
        int[] head = [4, 3];
        List<(Vector2 At, int Kind)> now = VillageMap.PenSpots(3, head, ground, on.Contains, 1000.0);
        List<(Vector2 At, int Kind)> again = VillageMap.PenSpots(3, head, ground, on.Contains, 1000.0);
        List<(Vector2 At, int Kind)> later = VillageMap.PenSpots(3, head, ground, on.Contains, 1400.0);
        int off = now.Concat(later).Count(s => !on.Contains(new GridPos(Mathf.RoundToInt(s.At.X), Mathf.RoundToInt(s.At.Y))));
        int moved = now.Zip(later).Count(p => p.First.At.DistanceTo(p.Second.At) > 0.05f);
        if (ground.Count != 16)
        {
            faults.Add($"a 2 × 2 pen's ground is {ground.Count} tiles, not 16");
        }

        if (now.Count != 7 || now.Count(s => s.Kind == 0) != 4 || now.Count(s => s.Kind == 1) != 3)
        {
            faults.Add($"4 cattle and 3 sheep drew {now.Count(s => s.Kind == 0)} and {now.Count(s => s.Kind == 1)}");
        }

        if (off > 0)
        {
            faults.Add($"{off} beasts stood off the pen's ground");
        }

        if (!now.SequenceEqual(again))
        {
            faults.Add("the same clock drew the pen's beasts in two places");
        }

        if (moved == 0)
        {
            faults.Add("the pen's beasts never moved as the clock ran");
        }

        const string Sentence = "Holding pen 1 — 4 cattle and 3 sheep. They graze round it till winter.";
        if (WithAPosedCard(card =>
            {
                WritePenCard(card, "Holding pen 1", Sentence, 7, 10, 60, 330, 2, 2, 0);
                ForceUpdateTransform();
                return card.Status.Text != Sentence ? $"its status reads \"{card.Status.Text}\""
                    : card.Values[0].Text != "7 / 10" ? $"its head reads \"{card.Values[0].Text}\""
                    : card.Keys[2].Text != "feed the winter needs" ? $"its feed reads \"{card.Keys[2].Text}\""
                    : card.Panel.GetCombinedMinimumSize().X > CardWidth + 1f ? $"it widens to {card.Panel.GetCombinedMinimumSize().X:F0}"
                    : null;
            }) is string cardFault)
        {
            faults.Add("the pen's card: " + cardFault);
        }

        return faults.Count == 0
            ? $"[widths] pen: ✅ the pen on Food beside the barn and offered with it, not before; 4 cattle and 3 sheep drawn each in its kind on the pen's 16 tiles of ground, still on a still clock, {moved} of them moved as it ran; the card reads 7 / 10 head and the winter's feed, and fits"
            : $"[widths] pen: ❌ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ The probe's <c>drove:</c> line (`holding-pen.md §5.8`, D1345): a drove's beasts drawn as many as it has, the leader on its road
    /// where the ticks put it and moving between them, the rest behind it in a loose file, and nothing drawn off the road's ends.
    /// </summary>
    private static string TheDroveWalksItsRoad()
    {
        var faults = new List<string>();
        var route = new List<GridPos> { new(10, 10), new(11, 10), new(12, 10), new(13, 11), new(14, 12) };
        var ticks = new List<ulong> { 100, 101, 102, 104, 106 };
        List<Vector2> start = VillageMap.DroveSpots(route, ticks, 100.0, 4);
        List<Vector2> between = VillageMap.DroveSpots(route, ticks, 101.5, 4);
        List<Vector2> again = VillageMap.DroveSpots(route, ticks, 101.5, 4);
        List<Vector2> done = VillageMap.DroveSpots(route, ticks, 500.0, 4);
        if (start.Count != 4 || done.Count != 4)
        {
            faults.Add($"4 head drew {start.Count} and {done.Count}");
        }

        if (start[0].DistanceTo(new Vector2(10, 10)) > 0.01f)
        {
            faults.Add($"the leader starts at {start[0]}, not its road's first tile");
        }

        if (between[0].DistanceTo(new Vector2(11.5f, 10)) > 0.01f)
        {
            faults.Add($"half a tick on, the leader is at {between[0]}, not half way to the third tile");
        }

        if (done[0].DistanceTo(new Vector2(14, 12)) > 0.01f)
        {
            faults.Add($"its road walked, the leader is at {done[0]}, not its last tile");
        }

        if (!between.SequenceEqual(again))
        {
            faults.Add("the same clock drew the drove in two places");
        }

        float behind = between[0].DistanceTo(between[3]);
        if (behind < 1.2f || behind > 2.4f)
        {
            faults.Add($"the fourth head walks {behind:F2} tiles behind the leader, not a loose file's 1.2–2.4");
        }

        int off = start.Count(s => s.X < 9.5f || s.X > 14.5f || s.Y < 9.5f || s.Y > 12.5f);
        if (off > 0)
        {
            faults.Add($"{off} head drawn off the road's ends");
        }

        return faults.Count == 0
            ? $"[widths] drove: ✅ 4 head drawn on a 5-tile road, the leader at its first tile, half way along at half a tick, at its last when walked, still on a still clock, the fourth {behind:F2} tiles behind"
            : $"[widths] drove: ❌ {string.Join("; ", faults)}";
    }
}
