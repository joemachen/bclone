using System.Text.Json;
using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The trade the player reads as the <b>herder</b> (D1294, Joe: <i>"herder instead of heardsman"</i>, B1's open word,
/// `screen-words.md` finding 34). The words on the screen changed; the key a save and a modder's file write did not:
/// <see cref="JobKind.Herdsman"/> stays 13 and stays spelled <c>Herdsman</c>, because a save writes the trade by that name
/// and the data's <c>grown_by</c> reads it.
/// </summary>
public sealed class HerderTests
{
    /// <summary>The shipped row and the sim's own default both say herder; the save's key is unchanged.</summary>
    [Fact]
    public void TheTradeIsTheHerderOnScreenAndHerdsmanInTheSave()
    {
        foreach (SimConfig config in new[] { ShippedConfig.Load(), new SimConfig() })
        {
            JobRow row = config.JobsCatalog.Single(j => j.Id == (int)JobKind.Herdsman);
            Assert.Equal("herder", row.Name);
            Assert.Equal("herders", row.Plural);
            SkillRow herding = config.Skills.Single(s => s.GrownBy == JobKind.Herdsman);
            Assert.Equal("as a herder", herding.YearsPhrase);
        }

        Assert.Equal(13, (int)JobKind.Herdsman);
        Assert.Equal("Herdsman", JobKind.Herdsman.ToString());
    }

    /// <summary>
    /// No sentence the shipped data holds calls him a herdsman — every string in the file, descriptions and the tech
    /// tree's words included. The one spelling allowed is the bare key <c>"Herdsman"</c>, which names the trade to the
    /// code and is never shown.
    /// </summary>
    [Fact]
    public void NoWordTheDataShipsCallsHimAHerdsman()
    {
        string text = File.ReadAllText(Path.Combine(ShippedConfig.RepoRoot(), "data", "sim.config.json"));
        JsonNode root = JsonNode.Parse(text, documentOptions: new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        })!;

        var said = new List<string>();
        Walk(root, said);

        Assert.True(said.Count == 0, $"The data still says herdsman: {string.Join(" | ", said)}");
    }

    private static void Walk(JsonNode? node, List<string> said)
    {
        switch (node)
        {
            case JsonObject o:
                foreach (KeyValuePair<string, JsonNode?> p in o)
                {
                    Walk(p.Value, said);
                }

                break;
            case JsonArray a:
                foreach (JsonNode? item in a)
                {
                    Walk(item, said);
                }

                break;
            case JsonValue v when v.TryGetValue(out string? s):
                if (s != "Herdsman" && s.Contains("herdsm", StringComparison.OrdinalIgnoreCase))
                {
                    said.Add(s);
                }

                break;
        }
    }
}
