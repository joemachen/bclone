using System.Text.RegularExpressions;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The screen's style rules, held where a sentence is written (the screens review, `screen-words.md` B3, D1290): one way to
/// write a percent. The game wrote <i>"2 % worn"</i> and <i>"+10 % to foraging"</i> beside <i>"larder at 92%"</i> and
/// <i>"50% quicker"</i>; it writes the number against its sign everywhere now.
/// </summary>
public sealed class WordsTests
{
    /// <summary>A C# string literal on one line — interpolated, verbatim or plain.</summary>
    private static readonly Regex Literal = new(@"(\$@|@\$|\$|@)?""(?:[^""\\\n]|\\.)*""", RegexOptions.Compiled);

    /// <summary>A number, or an interpolation's close, then a space before the percent sign.</summary>
    private static readonly Regex SpacedPercent = new(@"[0-9}] %", RegexOptions.Compiled);

    /// <summary>
    /// ⭐ No percent in a string the sim or the view writes has a space before its sign — <i>"92%"</i>, never <i>"92 %"</i>
    /// (D1290). Comments are not read: a comment is the code's, not the player's.
    /// </summary>
    [Fact]
    public void NoPercentIsWrittenWithASpaceBeforeItsSign()
    {
        var spaced = new List<string>();
        int literals = 0;
        foreach (string project in new[] { "Kith.Sim", "Kith.Game" })
        {
            string root = Path.Combine(ShippedConfig.RepoRoot(), "src", project);
            foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    && !f.Contains($"{Path.DirectorySeparatorChar}.godot{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
            {
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    foreach (Match literal in Literal.Matches(lines[i]))
                    {
                        literals++;
                        if (SpacedPercent.IsMatch(literal.Value))
                        {
                            spaced.Add($"{project}/{Path.GetRelativePath(root, file)}:{i + 1}");
                        }
                    }
                }
            }
        }

        Assert.True(literals > 10_000, $"the premise: the sources were read ({literals} literals)");
        Assert.True(spaced.Count == 0, $"a percent written \"n %\": {string.Join(", ", spaced)}");
    }
}
