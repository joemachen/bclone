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
/// <c>data/sim.config.json</c>, so a modder reads every number and row there — but for the two named below, and the keys
/// that only price a built-in row, whose number the file's row states (part 2, D1228). <b>And the two copies stay
/// one:</b> the built-in rows stay in C# as the tests' village and the fallback (§4.3), so every list nothing prices must
/// be in the file exactly as it is built in, and every priced list as the built-in rows price it from the file's own
/// keys — but for the differences named below; a pack that adds a row to one and not the other is told so here.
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
        "blocked_first_names", "sigil_colours", "family_sigils", "trade_names", "song_verses",
    };

    /// <summary>The lists the built-in rows price from keys: the file states every number in its rows (part 2, D1228).</summary>
    private static readonly string[] PricedLists = { "goods", "buildings", "batch_trades" };

    /// <summary>
    /// The keys the file leaves out that price no row, each with its reason. A key that prices a built-in row is left out
    /// without a name here — <see cref="EveryKeyLeftOutPricesABuiltInRow"/> proves that it does.
    /// </summary>
    private static readonly Dictionary<string, string> NotInTheFile = new()
    {
        ["village_name"] = "null on purpose until the new-game screen names a village (D477)",
        ["new_game_options"] = "the new-game screen's own layout, not content (§3)",
    };

    /// <summary>
    /// ⭐ Where the file's rows and the tests' village may differ, each with its reason — <c>list:id.column</c>. A row of
    /// the file the built-in rows do not price the same way is red until it is named here, and a name here that no longer
    /// differs is red until it is taken off.
    /// </summary>
    private static readonly Dictionary<string, string> PricedDifferently = new()
    {
        [$"buildings:{(int)World.BuildingKind.WoodcutterHut}.seats"] =
            "the shipped hut seats two (D256's cap, one hut a CAP and the recourse a second hut); the tests' village has "
            + "always had three, and its goldens rest on that",
    };

    private static readonly JsonSerializerOptions Options = SimConfigLoader.SerializerOptions;

    [Fact]
    public void EveryKeyLeftOutIsOneTheSimReads()
    {
        // ⚠️ So the list above cannot outlive its keys: a key renamed or written into the file leaves it too.
        HashSet<string> keys = ConfigKeys().ToHashSet();
        HashSet<string> inTheFile = FileKeys();
        string[] stale = NotInTheFile.Keys.Where(k => !keys.Contains(k) || inTheFile.Contains(k)).ToArray();

        Assert.True(stale.Length == 0, $"no longer left out of the file — take them off the list: {string.Join(", ", stale)}");
    }

    /// <summary>
    /// ⛔ A key the file leaves out must price a built-in row (part 2, D1228): changed, it moves a row the tests' village is
    /// built of. So a number the game reads in its own right can never quietly fall back to its code default — that one
    /// would move no row, and is named here until it is written in the file.
    /// </summary>
    /// <remarks>
    /// ⚠️ It proves the key PRICES a row, not that nothing else reads it: that the sim reads the row and not the key was
    /// a scan of the code at D1228 (`rows-into-data.md §7b`), and a key read again in its own right is a guard this cannot be.
    /// </remarks>
    [Fact]
    public void EveryKeyLeftOutPricesABuiltInRow()
    {
        HashSet<string> inTheFile = FileKeys();
        string[] leftOut = ConfigKeys().Where(k => !inTheFile.Contains(k) && !NotInTheFile.ContainsKey(k)).ToArray();
        JsonObject blank = JsonSerializer.SerializeToNode(new SimConfig(), Options)!.AsObject();
        string before = PricedRows(new SimConfig());
        var pricesNothing = new List<string>();

        foreach (string key in leftOut)
        {
            JsonNode value = blank[key] ?? throw new InvalidOperationException($"{key} has no default to change");
            JsonNode[] tries = value.GetValueKind() switch
            {
                JsonValueKind.Number => new JsonNode[] { value.GetValue<int>() + 1, value.GetValue<int>() + 7, (value.GetValue<int>() * 3) + 11, 0 },
                JsonValueKind.True or JsonValueKind.False => new JsonNode[] { !value.GetValue<bool>() },
                _ => Array.Empty<JsonNode>(),
            };

            bool moved = tries.Any(changed =>
            {
                JsonObject posed = blank.DeepClone().AsObject();
                posed[key] = changed;
                return PricedRows(posed.Deserialize<SimConfig>(Options)!) != before;
            });
            if (!moved)
            {
                pricesNothing.Add(key);
            }
        }

        Assert.True(leftOut.Length > 100, $"only {leftOut.Length} keys are left out — the part-2 keys are back in the file?");
        Assert.True(pricesNothing.Count == 0,
            $"{pricesNothing.Count} key(s) live only in code and price no row — write each in data/sim.config.json: "
            + string.Join(", ", pricesNothing));
    }

    /// <summary>
    /// ⛔ The file's goods, buildings and batch trades are the built-in rows, priced from the file's own keys (part 2,
    /// D1228) — the same ids in the same order, every column equal but for <see cref="PricedDifferently"/>. That is what
    /// made writing them out a move and not a change, and what keeps a general rule the file still holds
    /// (<c>max_household_size</c>, <c>days_per_season</c>) the same number as the row columns derived from it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Priced))]
    public void TheFilesPricedListIsTheBuiltInListPricedFromTheFile(string key)
    {
        Assert.True(FileKeys().Contains(key), $"{key} is not written in the file — it is priced from the built-in keys");

        SimConfig shipped = ShippedConfig.Load();
        SimConfig builtIn = key switch
        {
            "goods" => shipped with { GoodsList = null },
            "buildings" => shipped with { Buildings = null },
            _ => shipped with { BatchTrades = null },
        };
        JsonArray file = Serialised(shipped, key).AsArray();
        JsonArray built = Serialised(builtIn, key).AsArray();

        Assert.Equal(Ids(built), Ids(file));

        var differs = new List<string>();
        for (int i = 0; i < file.Count; i++)
        {
            JsonObject a = file[i]!.AsObject();
            JsonObject b = built[i]!.AsObject();
            foreach (string column in a.Select(kv => kv.Key).Union(b.Select(kv => kv.Key)).Order(StringComparer.Ordinal))
            {
                if (!JsonNode.DeepEquals(a[column], b[column]))
                {
                    differs.Add($"{key}:{RowKey(a)}.{column}");
                }
            }
        }

        string[] named = PricedDifferently.Keys.Where(k => k.StartsWith(key + ":", StringComparison.Ordinal)).ToArray();
        Assert.True(differs.Order(StringComparer.Ordinal).SequenceEqual(named.Order(StringComparer.Ordinal)),
            $"{key}: the file's rows and the built-in rows priced from the file's keys differ at [{string.Join(", ", differs)}]; "
            + $"named: [{string.Join(", ", named)}]. Change both, or name the difference with its reason.");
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

    public static IEnumerable<object[]> Priced() => PricedLists.Select(k => new object[] { k });

    private static JsonNode Serialised(SimConfig config, string key) => key switch
    {
        "tech_nodes" => JsonSerializer.SerializeToNode(config.TechNodeRows, Options)!,
        "tech_trunks" => JsonSerializer.SerializeToNode(config.TechTrunkRows, Options)!,
        "goods" => JsonSerializer.SerializeToNode(config.GoodsCatalog, Options)!,
        "buildings" => JsonSerializer.SerializeToNode(config.BuildingRows, Options)!,
        "batch_trades" => JsonSerializer.SerializeToNode(config.BatchRows, Options)!,
        _ => JsonSerializer.SerializeToNode(config, Options)!.AsObject()[key]!,
    };

    private static string PricedRows(SimConfig config) =>
        string.Concat(PricedLists.Select(k => Serialised(config, k).ToJsonString()));

    // A row's identity: a building's and a good's id, a batch trade's trade.
    private static string RowKey(JsonObject row) => (row["id"] ?? row["trade"])!.ToJsonString().Trim('"');

    private static string[] Ids(JsonArray rows) => rows.Select(r => RowKey(r!.AsObject())).ToArray();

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
