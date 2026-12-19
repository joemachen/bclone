using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>A family spoken of by its name, spelled right (D1321) — <i>"→ with the Oakess"</i> was on Joe's family tree.</summary>
public sealed class FamilyWordsTests
{
    [Theory]
    [InlineData("Cooper", "the Coopers", "the Coopers'")]
    [InlineData("Day", "the Days", "the Days'")]
    [InlineData("Oakes", "the Oakeses", "the Oakeses'")]
    [InlineData("Rivers", "the Riverses", "the Riverses'")]
    [InlineData("Marsh", "the Marshes", "the Marshes'")]
    [InlineData("Birch", "the Birches", "the Birches'")]
    [InlineData("Fox", "the Foxes", "the Foxes'")]
    [InlineData("the Ashfords", "the Ashfords", "the Ashfords'")]
    [InlineData("The Old Crew", "the Old Crew", "the Old Crew's")]
    public void AFamilyIsSpelledAsItIsSaid(string name, string them, string theirs)
    {
        Assert.Equal(them, FamilyWords.TheFamily(name));
        Assert.Equal(theirs, FamilyWords.TheFamilys(name));
    }

    /// <summary>The stub on the family tree says it, and no sentence in the sim adds its own s to a family's name.</summary>
    [Fact]
    public void NoSentenceAddsAnSOfItsOwn()
    {
        var host = new Villager { Id = 1, Name = "Branwis", Surname = "Oakes", LifespanYears = 70, Carried = new Stockpile(1) };
        Assert.Equal("→ with the Oakeses", Kith.Sim.Core.SimWorld.WithTheFamily(host));

        string sim = Path.Combine(ShippedConfig.RepoRoot(), "src", "Kith.Sim");
        string[] own = Directory.EnumerateFiles(sim, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .SelectMany(f => File.ReadLines(f).Where(l => System.Text.RegularExpressions.Regex.IsMatch(l, @"[tT]he \{[^}]*(Name|Surname|\bs)\}s\b")).Select(l => $"{Path.GetFileName(f)}: {l.Trim()}"))
            .ToArray();
        Assert.True(own.Length == 0, string.Join(Environment.NewLine, own));
    }
}
