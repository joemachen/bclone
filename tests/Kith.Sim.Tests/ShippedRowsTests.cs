using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Kith.Sim.Config;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ 7A (D1226, <c>specs/rows-into-data.md §6</c>): <b>the data file holds the catalogue, and the file and the built-in rows
/// are one catalogue.</b>
/// </summary>
/// <remarks>
/// <para>
/// Two promises. <b>Nothing lives only in code:</b> every key <see cref="SimConfig"/> reads is written in
/// <c>data/sim.config.json</c>, so a modder reads every number and row there — but for the few named below, each with its
/// reason. <b>And the two copies stay one:</b> the built-in rows stay in C# as the tests' village and the fallback (§4.3),
/// so every list nothing prices must be in the file exactly as it is built in; a pack that adds a row to one and not the
/// other is told so here.
/// </para>
/// <para>
/// Compared as JSON, through the loader's own options, because a row holds arrays and a record compares those by reference.
/// </para>
/// </remarks>
public sealed class ShippedRowsTests
{
    /// <summary>The lists nothing prices: the file's must be the built-in list, row for row.</summary>
    private static readonly string[] LiteralLists =
    {
        "jobs", "skills", "techniques", "tech_trunks", "tech_nodes", "crops", "animals", "neighbours", "carter_wares",
        "carter_takes", "household_names", "town_names", "seed_words", "first_name_prefixes", "first_name_suffixes",
    };

    /// <summary>
    /// The keys the file may leave out, each with its reason. ⚠️ Part 2 (§4.2) empties the second group: it waits on Joe's
    /// call 1, and until then a building, a good and a batch trade are still priced from keys.
    /// </summary>
    private static readonly Dictionary<string, string> NotInTheFile = new()
    {
        ["village_name"] = "null on purpose until the new-game screen names a village (D477)",
        ["new_game_options"] = "the new-game screen's own layout, not content (§3)",

        ["goods"] = "part 2", ["buildings"] = "part 2", ["batch_trades"] = "part 2",
        ["fishing_hut_logs"] = "part 2", ["fishing_hut_stone"] = "part 2", ["fishing_hut_work_ticks"] = "part 2",
        ["fishing_hut_seats"] = "part 2", ["fishing_hut_store_cap"] = "part 2",
        ["hunter_lodge_logs"] = "part 2", ["hunter_lodge_stone"] = "part 2", ["hunter_lodge_work_ticks"] = "part 2",
        ["hunter_lodge_seats"] = "part 2", ["hunter_lodge_store_cap"] = "part 2", ["hunting_radius"] = "part 2",
        ["home_work_ticks"] = "part 2",
        ["library_logs"] = "part 2", ["library_stone"] = "part 2", ["library_work_ticks"] = "part 2",
        ["great_library_logs"] = "part 2", ["great_library_stone"] = "part 2", ["great_library_work_ticks"] = "part 2",
        ["fountain_logs"] = "part 2", ["fountain_stone"] = "part 2", ["fountain_work_ticks"] = "part 2",
        ["shining_rock_stone"] = "part 2", ["shining_rock_work_ticks"] = "part 2",
        ["town_hall_logs"] = "part 2", ["town_hall_stone"] = "part 2", ["town_hall_work_ticks"] = "part 2",
    };

    private static readonly JsonSerializerOptions Options = SimConfigLoader.SerializerOptions;

    [Fact]
    public void EveryKeyTheSimReadsIsWrittenInTheFile()
    {
        HashSet<string> inTheFile = FileKeys();
        string[] missing = ConfigKeys().Where(k => !inTheFile.Contains(k) && !NotInTheFile.ContainsKey(k)).ToArray();

        Assert.True(missing.Length == 0,
            $"{missing.Length} key(s) live only in code — write each in data/sim.config.json: {string.Join(", ", missing)}");
    }

    [Fact]
    public void EveryKeyLeftOutIsOneTheSimReads()
    {
        // ⚠️ So the list above cannot outlive its keys: a key renamed or written into the file leaves it too.
        HashSet<string> keys = ConfigKeys().ToHashSet();
        HashSet<string> inTheFile = FileKeys();
        string[] stale = NotInTheFile.Keys.Where(k => !keys.Contains(k) || inTheFile.Contains(k)).ToArray();

        Assert.True(stale.Length == 0, $"no longer left out of the file — take them off the list: {string.Join(", ", stale)}");
    }

    [Theory]
    [MemberData(nameof(Lists))]
    public void TheFilesListIsTheBuiltInList(string key)
    {
        Assert.True(FileKeys().Contains(key), $"{key} is not written in the file — it is read from the built-in default");

        JsonNode shipped = Serialised(ShippedConfig.Load(), key);
        JsonNode builtIn = Serialised(new SimConfig(), key);

        Assert.True(JsonNode.DeepEquals(shipped, builtIn),
            $"{key}: the file and the built-in rows differ — a row added, edited or dropped in one and not the other.\n" +
            $"file:     {shipped.ToJsonString()}\nbuilt-in: {builtIn.ToJsonString()}");
    }

    public static IEnumerable<object[]> Lists() => LiteralLists.Select(k => new object[] { k });

    private static JsonNode Serialised(SimConfig config, string key) => key switch
    {
        "tech_nodes" => JsonSerializer.SerializeToNode(config.TechNodeRows, Options)!,
        "tech_trunks" => JsonSerializer.SerializeToNode(config.TechTrunkRows, Options)!,
        _ => JsonSerializer.SerializeToNode(config, Options)!.AsObject()[key]!,
    };

    private static IEnumerable<string> ConfigKeys() => typeof(SimConfig)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Select(p => p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name)
        .Where(n => n is not null)
        .Select(n => n!);

    private static HashSet<string> FileKeys()
    {
        string text = File.ReadAllText(Path.Combine(ShippedConfig.RepoRoot(), "data", "sim.config.json"));
        using JsonDocument doc = JsonDocument.Parse(text, new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        });
        return doc.RootElement.EnumerateObject().Select(p => p.Name).ToHashSet();
    }
}
