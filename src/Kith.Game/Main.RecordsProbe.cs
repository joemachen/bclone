using Kith.Sim.Core;
using Godot;

namespace Kith.Game;

public partial class Main
{
    /// <summary>
    /// <c>records:</c> (W13, `town-hall.md §12.8`; rewritten with the redesign, A450, `records-window-art.md §8`) — the Records
    /// window posed at its fullest: eight founders (a valley settled twice, A633) with the longest names, every shelf full, a technique of every standing, every
    /// trade's masters warned, eighty years of charts on a village older than its records. Each tab stands inside the game's width
    /// and <see cref="RecordsWindowTallest"/>; every founder is named; the shelves are sorted by their year with the blanks after,
    /// one silhouette, the gifts folded; the standing is the count it says and the table sorts what needs the player first; the
    /// charts hold their lines, their round tops and the stretch before the records; and the hall card's <i>View records</i> opens it.
    /// </summary>
    private string TheRecordsAreKept()
    {
        RecordsWindow w = EnsureTheRecordsWindow();
        bool wasOpen = w.Panel.Visible;
        int wasYears = w.Years;
        w.Panel.Visible = true;
        w.Years = 10;
        try
        {
            SimWorld world = _loop.World;
            string longName = new('F', SimWorld.NameLengthLimit);
            var founders = Enumerable.Range(0, 8) // settled twice (A633)
                .Select(_ => new FounderCard(longName, "woodcutter", "Year 1 to Year 62", "died of old age at 78", "41 years a woodcutter",
                    "splitting lumber and coppicing", "lies in the cemetery by the river", false, "A life."))
                .ToList();

            // Buildings: the first a blank, the rest met in DESCENDING years, so a sort that does nothing is seen.
            var shelves = world.Shelves()
                .Select(shelf => new RecordShelf(shelf.Title, shelf.Entries
                    .Select((e, i) => i == 0 ? e with { Met = false, When = string.Empty, Note = string.Empty }
                        : e with { Met = true, When = i == 1 ? "before the records" : $"Year {200 - i}", Note = $"found by {longName}" })
                    .ToList()))
                .ToList();
            Standing[] cycle = { Standing.Secure, Standing.NotYet, Standing.Lost, Standing.Exposed };
            var techniques = Enumerable.Range(0, Mathf.Max(4, world.TechniquesCatalog.Count))
                .Select(i => cycle[i % 4])
                .Select(s => new TechniqueLine("woodcutter", new string('C', 20), new string('T', 30), s, $"35 hold it · best {longName}, 78", "Holds it: …",
                    "library 1 · needs mending", s == Standing.Exposed, s == Standing.Exposed ? $"rests on {longName} alone" : "secure",
                    s == Standing.Lost ? $"last held by {longName} {longName}, who died in Year 158 · comes back with a master woodcutter raised here, or the carter" : null))
                .ToList();
            var masters = Enumerable.Range(0, Mathf.Max(1, world.Config.Skills.Count))
                .Select(i => new MasterLine("woodcutter", new string('W', 20), $"35 · best {longName}, 78", $"{longName} {longName}, before the records", i % 3 != 2,
                    i % 3 == 0 ? $"only {longName}, and old" : null, "The only master, and old.", i % 4))
                .ToList();
            const int perYear = 480, years = 80;
            var people = Enumerable.Range(0, (years * 12) + 1)
                .Select(i => new PeopleSample((ulong)(i * 40), 4 + (i % 120), i % 30, (ulong)(i * 40) < 75UL * perYear ? -1 : i % 20)).ToList();
            var peopleYears = Enumerable.Range(1, years).Select(y => new PeopleYear(y, y % 5, y % 3, y % 2, y % 7 == 0 ? 1 : 0)).ToList();
            var food = Enumerable.Range(0, years * 12).Select(i => new FoodSample((ulong)(i * 40), 300 + (i % 50), 280, 2_000 + (i % 400))).ToList();
            var facts = new RecordsFacts(new string('H', SimWorld.NameLengthLimit), founders, "Four founders. 121 born or come here since; 90 alive.", 90, 31,
                shelves, techniques, masters, people, peopleYears, food, 123_456, "lasts over 10 years",
                72UL * perYear, 75UL * perYear, (ulong)(years * perYear), perYear, 10);
            WriteTheRecords(w, facts);

            var faults = new List<string>();
            float widest = 0f, tallest = 0f;
            for (int t = 0; t < w.Tabs.Count; t++)
            {
                ShowTheRecordsTab(w, t);
                ForceUpdateTransform();
                Vector2 wants = w.Panel.GetCombinedMinimumSize();
                widest = Mathf.Max(widest, wants.X);
                tallest = Mathf.Max(tallest, wants.Y);
                if (wants.X > Size.X - (2f * Edge))
                {
                    faults.Add($"{w.Tabs[t].Text} wants {wants.X:F0} of a {Size.X:F0} game");
                }

                if (wants.Y > RecordsWindowTallest)
                {
                    faults.Add($"{w.Tabs[t].Text} stands {wants.Y:F0} tall, past {RecordsWindowTallest:F0}");
                }
            }

            // ---- Founders: a valley settled twice, eight cards in two rows, each named ----
            int named = w.Founders.FindChildren("*", nameof(Label), true, false).OfType<Label>().Count(l => l.Text == longName);
            if (named != 8)
            {
                faults.Add($"{named} of 8 founders named");
            }

            // ---- Collections: three shelves headed, the gifts folded, met by their year and the blanks after, one silhouette ----
            int headed = w.Shelves.FindChildren("*", nameof(Button), true, false).OfType<Button>().Count(b => b.Text.Contains(" of ", StringComparison.Ordinal));
            var grids = w.Shelves.GetChildren().OfType<GridContainer>().ToList();
            bool silhouette = Beneath(w.Shelves).OfType<RecordsSilhouette>().Any();
            if (headed != 3 || grids.Count != 2 || !silhouette)
            {
                faults.Add($"{headed} of 3 shelves headed, {grids.Count} of 2 open (the gifts folded), a silhouette {(silhouette ? "shows" : "does not show")}");
            }
            else
            {
                string? order = TheShelfIsOutOfOrder(grids[0]);
                if (order is not null)
                {
                    faults.Add(order);
                }
            }

            // ---- Knowledge: the standing is the count, and what needs the player comes first ----
            (bool, int, int, bool, Standing)[] rule =
            {
                (true, 2, 0, true, Standing.Secure), (true, 1, 1, true, Standing.Secure), (true, 0, 2, true, Standing.Secure),
                (true, 1, 0, true, Standing.Exposed), (true, 0, 1, true, Standing.Exposed),
                (false, 0, 0, true, Standing.Lost), (false, 0, 0, false, Standing.NotYet),
            };
            foreach ((bool known, int holders, int libraries, bool ever, Standing want) in rule)
            {
                if (StandingOf(known, holders, libraries, ever) != want)
                {
                    faults.Add($"{holders} holding and {libraries} open libraries read {StandingOf(known, holders, libraries, ever)}, not {want}");
                }
            }

            var marks = Beneath(w.Knowledge).OfType<RecordsStandingMark>().Select(m => m.Kind).ToList();
            List<Standing> rows = marks.Skip(4).ToList();
            bool sorted = rows.Count == techniques.Count && rows.Zip(rows.Skip(1)).All(p => p.First <= p.Second);
            if (!sorted)
            {
                faults.Add($"the techniques read {string.Join(", ", rows)} — not exposed, lost, secure, not worked out, in that order");
            }

            bool lostSaid = w.Knowledge.FindChildren("*", nameof(Label), true, false).OfType<Label>().Any(l => l.Text.Contains("who died in Year 158", StringComparison.Ordinal));
            bool warned = w.Knowledge.FindChildren("*", nameof(Label), true, false).OfType<Label>().Any(l => l.Text == $"only {longName}, and old");
            if (!lostSaid || !warned)
            {
                faults.Add($"the lost line {(lostSaid ? "shows" : "does not show")}, the masters' warning {(warned ? "shows" : "does not show")}");
            }

            // ---- Charts: three lines on people, the old only where counted; food's stretch before its record; round tops ----
            if (w.People is not { Lines.Count: 3 } peopleChart || peopleChart.Lines[2].Points.Length >= peopleChart.Lines[0].Points.Length
                || peopleChart.Lines[2].Points.Length == 0 || w.Flow is not { ShadeBetween: true, Lines.Count: 2 } || w.Stores is not { Lines.Count: 1 } storesChart
                || storesChart.NoRecordUntil != 72UL * perYear || !storesChart.NoRecord.Contains("Year 73", StringComparison.Ordinal))
            {
                faults.Add("a chart does not hold its lines, the old only where counted, or the stretch before the food was kept");
            }

            if (RecordsLineChart.RoundTop(78f) != 80f || RecordsLineChart.RoundTop(7_416f) != 8_000f || RecordsLineChart.RoundTop(3_169f) != 4_000f)
            {
                faults.Add($"round tops read {RecordsLineChart.RoundTop(78f)}, {RecordsLineChart.RoundTop(7_416f)}, {RecordsLineChart.RoundTop(3_169f)} — not 80, 8,000, 4,000");
            }

            if (TheShadeIsFilled() is string unfilled)
            {
                faults.Add(unfilled);
            }

            if (faults.Count > 0)
            {
                return $"[widths] records: ❌ {string.Join("; ", faults)}";
            }

            // The hall card's button opens it (it is the one path a player has, with Records in the column).
            w.Panel.Visible = false;
            OpenTheRecords();
            return !w.Panel.Visible ? "[widths] records: ❌ View records did not open the window"
                : $"[widths] records: ✅ {w.Tabs.Count} tabs at their fullest, widest {widest:F0}, tallest {tallest:F0} (of {RecordsWindowTallest:F0}); eight founders named, four to a row; three shelves, met by their year, the blanks after, the gifts folded; the standing a count, the table sorted; three charts, round tops, the stretch before the records; View records opens it";
        }
        finally
        {
            w.Years = wasYears;
            ShowTheRecordsTab(w, FoundersTab);
            w.Panel.Visible = wasOpen;
        }
    }

    /// <summary>
    /// Null when every stretch between two charted lines is a shape Godot can fill and none worth seeing is left out; else what is
    /// not (D1312). Asked of <c>Geometry2D</c>, the triangulation the draw uses — the probe draws nothing.
    /// </summary>
    private static string? TheShadeIsFilled()
    {
        // Lines that meet at a count, run together, part again, cross, cross a hair from a count, and two counts at one x.
        var brought = new List<Vector2> { new(0, 50), new(8, 20), new(16, 20), new(24, 40), new(32, 10), new(40, 30), new(48, 30.001f), new(48, 12), new(56, 12) };
        var eaten = new List<Vector2> { new(0, 50), new(8, 60), new(16, 20), new(24, 40), new(32, 30), new(40, 10), new(48, 30), new(48, 12), new(56, 80) };

        // And whole counts a day apart on a chart 96 high, as a village's are: they meet often, and a tick is a fraction of a pixel.
        var dice = new System.Random(1218);
        for (int i = 1; i <= 4000; i++)
        {
            brought.Add(new Vector2(56f + (i * 0.17f), 92f - (dice.Next(0, 40) * 0.37f)));
            eaten.Add(new Vector2(56f + (i * 0.17f), 92f - (dice.Next(0, 40) * 0.37f)));
        }

        List<(Vector2[] Shape, bool FirstLeads)> pieces = RecordsLineChart.ShadedPieces(brought.ToArray(), eaten.ToArray());
        int unfilled = pieces.Count(p => Geometry2D.TriangulatePolygon(p.Shape).Length == 0);

        // The whole shade's area, worked out from the gap between the lines rather than from the pieces.
        double wanted = 0d;
        for (int i = 0; i + 1 < brought.Count; i++)
        {
            double wide = brought[i + 1].X - brought[i].X, d0 = eaten[i].Y - brought[i].Y, d1 = eaten[i + 1].Y - brought[i + 1].Y;
            wanted += wide * (d0 * d1 >= 0 ? Math.Abs(d0 + d1) / 2d : ((d0 * d0) + (d1 * d1)) / (2d * (Math.Abs(d0) + Math.Abs(d1))));
        }

        double drawn = pieces.Sum(p => Enumerable.Range(1, p.Shape.Length - 2).Sum(i => Math.Abs((p.Shape[i] - p.Shape[0]).Cross(p.Shape[i + 1] - p.Shape[0])) / 2d));
        return unfilled > 0 ? $"{unfilled} of {pieces.Count} shaded stretches cannot be filled"
            : Math.Abs(drawn - wanted) > wanted * 0.005 ? $"the shade covers {drawn:F0} of {wanted:F0} square pixels" : null;
    }

    /// <summary>
    /// Every node beneath, depth first in the order drawn. ⚠️ Not <c>FindChildren</c> by type: its type is the engine's class, and a
    /// C# class is a <c>Control</c> to it — the first run found no silhouette and no standing's mark.
    /// </summary>
    private static IEnumerable<Node> Beneath(Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            yield return child;
            foreach (Node below in Beneath(child))
            {
                yield return below;
            }
        }
    }

    /// <summary>Null when a shelf's tiles are met first by their year, the blanks after; else what is out of order.</summary>
    private static string? TheShelfIsOutOfOrder(GridContainer grid)
    {
        int last = -1;
        bool blank = false;
        foreach (Node tile in grid.GetChildren())
        {
            bool isBlank = Beneath(tile).OfType<RecordsSilhouette>().Any();
            if (isBlank)
            {
                blank = true;
                continue;
            }

            if (blank)
            {
                return "a met entry stands after a blank";
            }

            Label? when = tile.FindChildren("*", nameof(Label), true, false).OfType<Label>().LastOrDefault();
            int year = when is null ? -1 : YearOfAFirst(when.Text);
            if (year < last)
            {
                return $"Year {year} stands after Year {last}";
            }

            last = year;
        }

        return blank ? null : "no blank on a shelf posed with one";
    }
}
