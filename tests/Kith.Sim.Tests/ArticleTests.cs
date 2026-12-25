using System.Text.RegularExpressions;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ <b>A name is given its <i>a</i> or its <i>an</i> in one place</b> (D1390): <see cref="SimWorld.WithArticle"/>, and
/// <see cref="SimWorld.FillIn"/> for a slot in the words the data holds. Joe's carter said <i>"a insulated manor"</i>.
/// </summary>
public sealed class ArticleTests
{
    /// <summary>⭐ Joe's own line: the carter, on a building that was not here when he came last.</summary>
    [Theory]
    [InlineData("insulated manor", "I was here before you had an insulated manor at all.")]
    [InlineData("Iron mine", "I was here before you had an iron mine at all.")]
    [InlineData("quarry", "I was here before you had a quarry at all.")]
    public void TheCarterSaysABuildingsNameWithItsOwnArticle(string name, string said)
    {
        SimConfig config = VillageFixtures.Village;
        SimWorld world = SimFactory.CreatePhase0(config with { Buildings = config.BuildingRows.Select(b => b with { Name = name }).ToArray() }, new InMemoryLogSink()).World;
        (int[] standing, _) = world.CountTheBuildings();
        int kind = Array.FindIndex(standing, n => n >= 1);
        while ((BuildingKind)kind is BuildingKind.Pile or BuildingKind.Home)
        {
            kind = Array.FindIndex(standing, kind + 1, n => n >= 1);
        }

        int[] before = standing.ToArray();
        before[kind] = 0;
        var then = new CarterMemory
        {
            Year = 1, Call = CarterCall.BlueMoon, InSide = 0, Souls = world.Population, Elder = null,
            Standing = before, GoingUp = new int[standing.Length],
        };
        Assert.Equal(said, world.WhatHeRecalls(then));
    }

    /// <summary>A slot in the data's own words: a village called Ashbourne in the minstrel's song, an apron at the workshop.</summary>
    [Theory]
    [InlineData("Before there was a {village} there was grass", "Ashbourne", "Before there was an Ashbourne there was grass")]
    [InlineData("Before there was a {village} there was grass", "Hollowmere", "Before there was a Hollowmere there was grass")]
    [InlineData("A {village} of our own", "Elderwood", "An Elderwood of our own")]
    [InlineData("an {village}", "Hollowmere", "a Hollowmere")]
    [InlineData("the sea {village}, the {village}", "Ashbourne", "the sea Ashbourne, the Ashbourne")]
    [InlineData("{village}’s a {other}", "Ashbourne", "Ashbourne’s a {other}")]
    [InlineData("{village}", "{village}", "{village}")]
    public void ASlotInTheDatasWordsTakesItsArticleWithIt(string words, string village, string said) =>
        Assert.Equal(said, SimWorld.FillIn(words, slot => slot == "village" ? village : null));

    /// <summary>⭐ Every verse the minstrel has, sung in a village whose name begins with a vowel: no slot left, no article wrong.</summary>
    [Fact]
    public void EveryVerseIsSungWithItsArticlesRight()
    {
        SimWorld world = MovedHalvesTests.AVillage().World;
        int beforeAName = 0;
        foreach (SongVerseRow verse in world.Config.SongVerses)
        {
            Dictionary<string, string> words = SongVerseRow.SlotsOf(verse.Kind).ToDictionary(s => s, _ => "Ashbourne", StringComparer.Ordinal);
            foreach (string line in verse.Lines)
            {
                string sung = SimWorld.Filled(line, words);
                Assert.DoesNotContain("{", sung, StringComparison.Ordinal);
                Assert.DoesNotMatch(@"\b[aA] Ashbourne", sung);
                beforeAName += Regex.IsMatch(sung, @"\b[aA]n Ashbourne") ? 1 : 0;
            }
        }

        Assert.True(beforeAName > 0, "the premise: no verse puts an article before a slot");
    }

    /// <summary>A batch's words are filled the same way.</summary>
    [Fact]
    public void TheWorkshopSaysWhatItMakesWithItsOwnArticle()
    {
        SimWorld world = MovedHalvesTests.AVillage().World;
        Assert.Equal("an iron tool", world.Worded("a {product}", Goods.IronTools));
        Assert.Equal("truing a wheel for a handcart", world.Worded("truing a wheel for a {product}", Goods.Handcart));
    }

    private static readonly Regex ByHand = new(@"(?<![\w'’<])[aA]n? \{(?<hole>[^{}]*(\{[^{}]*\}[^{}]*)*)\}(?<after>-t)?", RegexOptions.Compiled);

    /// <summary>
    /// ⛔ <b>No sentence in the sim or the view writes <i>a</i> or <i>an</i> before a hole for itself</b>, and nothing but the one helper
    /// asks whether a word begins with a vowel. A number of tiles (<c>a {reach}-tile walk</c>) is not a name; a refused config, a thrown
    /// exception and the probe's own faults are not the player's to read.
    /// </summary>
    [Fact]
    public void NoSentenceWritesItsOwnArticleBeforeAName()
    {
        var own = new List<string>();
        int read = 0;
        foreach (string project in new[] { "Kith.Sim", "Kith.Game" })
        {
            string root = Path.Combine(ShippedConfig.RepoRoot(), "src", project);
            foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                string where = Path.GetRelativePath(root, file).Replace('\\', '/');
                if (Regex.IsMatch(where, @"(^|/)(bin|obj|\.godot|Config|Persistence)/|Probe|Lab"))
                {
                    continue;
                }

                // A sentence split over two lines is one sentence: "… and a " + $"{goods} …".
                string text = Regex.Replace(File.ReadAllText(file), "(?<=[aA]n? )\"\\s*\\+\\s*\\$?\"", string.Empty);
                foreach (string line in text.Split('\n'))
                {
                    read++;
                    if (line.TrimStart().StartsWith("//", StringComparison.Ordinal)
                        || Regex.IsMatch(line, @"faults\.Add\(|Want\(|yield return|throw new|\[widths\]"))
                    {
                        continue;
                    }

                    foreach (Match m in ByHand.Matches(line))
                    {
                        // Songbook's "{village}" is a slot, filled by FillIn; a hole with a figures' format is a number.
                        if (!m.Groups["after"].Success && m.Groups["hole"].Value != "village" && !Regex.IsMatch(m.Groups["hole"].Value, @":[FN]\d$"))
                        {
                            own.Add($"{project}/{where}: {m.Value}");
                        }
                    }

                    if (line.Contains("\"aeiou", StringComparison.Ordinal) && !line.Contains("? \"an \" : \"a \") + name;", StringComparison.Ordinal))
                    {
                        own.Add($"{project}/{where}: {line.Trim()}");
                    }
                }
            }
        }

        Assert.True(read > 100_000, $"the premise: the sources were read ({read} lines)");
        Assert.True(own.Count == 0, $"{own.Count} by hand:{Environment.NewLine}{string.Join(Environment.NewLine, own)}");
    }
}
