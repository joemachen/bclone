using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// 7A's generator (D1226, specs/rows-into-data.md §4.1): writes the built-in row lists and the code-only numbers out as
// `data/sim.config.json` text, one row a line, every column equal to a fresh row's own default left out — then parses the
// text back with the shipping loader and fails unless every list and number comes back exactly as built. Nothing it prints
// is pasted unless that check passed. `ZZ_OUT` names the file it writes; `ZZ_KEYS` the keys (comma-separated, in order).
// ⭐ `ZZ_FROM=shipped` builds from the shipped file instead of the built-in config (7A part 2, D1228): goods, buildings and
// batch trades are priced from the file's own keys, so they are written out from it BEFORE those keys leave it.
// Copy into the test project, `--filter ZzRows`, delete.
public sealed class ZzRows
{
    private static readonly JsonSerializerOptions Write = new(SimConfigLoader.SerializerOptions)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly ITestOutputHelper _output;

    public ZzRows(ITestOutputHelper output) => _output = output;

    [Fact]
    public void ZzRowsWrite()
    {
        string outPath = Environment.GetEnvironmentVariable("ZZ_OUT") ?? throw new InvalidOperationException("ZZ_OUT");
        string[] keys = (Environment.GetEnvironmentVariable("ZZ_KEYS") ?? throw new InvalidOperationException("ZZ_KEYS"))
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        SimConfig config = Environment.GetEnvironmentVariable("ZZ_FROM") == "shipped" ? ShippedConfig.Load() : new SimConfig();
        JsonObject whole = JsonSerializer.SerializeToNode(config, Write)!.AsObject();
        var props = typeof(SimConfig).GetProperties()
            .Select(p => (p, name: p.GetCustomAttributes(typeof(System.Text.Json.Serialization.JsonPropertyNameAttribute), false)
                .Cast<System.Text.Json.Serialization.JsonPropertyNameAttribute>().FirstOrDefault()?.Name))
            .Where(t => t.name is not null)
            .ToDictionary(t => t.name!, t => t.p);

        var text = new StringBuilder();
        var doc = new StringBuilder("{\n");
        foreach (string key in keys)
        {
            JsonNode built = Built(config, key, whole);
            string written = Format(key, Strip(built, props[key].PropertyType));
            text.Append(written).Append('\n');
            doc.Append(written).Append('\n');
            _output.WriteLine($"ZZROWS {key}: {(built is JsonArray a ? a.Count + " rows" : built.ToJsonString())}");
        }

        doc.Append("}\n");

        // ⛔ The parse-back: the text as a modder's file, read by the shipping loader, every key compared whole.
        SimConfig back = SimConfigLoader.Parse(doc.ToString(), "ZzRows");
        JsonObject backWhole = JsonSerializer.SerializeToNode(back, Write)!.AsObject();
        foreach (string key in keys)
        {
            JsonNode was = Built(config, key, whole);
            JsonNode now = Built(back, key, backWhole);
            Assert.True(JsonNode.DeepEquals(was, now), $"{key} did not come back as built:\n{was.ToJsonString(Write)}\n{now.ToJsonString(Write)}");
        }

        File.WriteAllText(outPath, text.ToString(), new UTF8Encoding(false));
        _output.WriteLine($"ZZROWS ok, {keys.Length} keys, written to {outPath}");
    }

    // A list whose property is null in the class (the file's own, or the built-in) is read through its *Rows twin.
    private static JsonNode Built(SimConfig config, string key, JsonObject whole) => key switch
    {
        "tech_nodes" => JsonSerializer.SerializeToNode(config.TechNodeRows, Write)!,
        "tech_trunks" => JsonSerializer.SerializeToNode(config.TechTrunkRows, Write)!,
        "goods" => JsonSerializer.SerializeToNode(config.GoodsCatalog, Write)!,
        "buildings" => JsonSerializer.SerializeToNode(config.BuildingRows, Write)!,
        "batch_trades" => JsonSerializer.SerializeToNode(config.BatchRows, Write)!,
        _ => whole[key]?.DeepClone() ?? throw new InvalidOperationException($"no key {key}"),
    };

    private static JsonNode Strip(JsonNode node, Type propertyType)
    {
        if (node is not JsonArray rows)
        {
            return node.DeepClone();
        }

        Type? element = propertyType.IsGenericType ? propertyType.GetGenericArguments()[0] : propertyType.GetElementType();
        if (element is null || element == typeof(string) || element.IsEnum || element.IsPrimitive)
        {
            return node.DeepClone();
        }

        JsonObject blank = JsonSerializer.SerializeToNode(Activator.CreateInstance(element), element, Write)!.AsObject();
        var stripped = new JsonArray();
        foreach (JsonNode? row in rows)
        {
            var kept = new JsonObject();
            foreach ((string name, JsonNode? value) in row!.AsObject())
            {
                // ⭐ An id, a name and an enum's word are kept even at their default: a row reads by what it is.
                if (name == "id" || value is JsonValue v && v.GetValueKind() == JsonValueKind.String || !JsonNode.DeepEquals(value, blank[name]))
                {
                    kept[name] = value?.DeepClone();
                }
            }

            stripped.Add(kept);
        }

        return stripped;
    }

    private static string Format(string key, JsonNode node)
    {
        if (node is JsonArray rows && rows.Count > 0 && rows[0] is JsonObject)
        {
            var sb = new StringBuilder($"  \"{key}\": [\n");
            foreach (JsonNode? row in rows)
            {
                string one = Inline(row);
                if (one.Length <= 220)
                {
                    sb.Append("    ").Append(one).Append(",\n");
                    continue;
                }

                // A long row: a column a line.
                sb.Append("    {\n");
                foreach ((string name, JsonNode? value) in row!.AsObject())
                {
                    sb.Append("      \"").Append(name).Append("\": ").Append(Inline(value)).Append(",\n");
                }

                sb.Append("    },\n");
            }

            return sb.Append("  ],").ToString();
        }

        if (node is JsonArray words)
        {
            // A list of names or goods: wrapped at about 110 columns.
            var sb = new StringBuilder($"  \"{key}\": [");
            var lines = new List<string>();
            var line = new StringBuilder();
            foreach (JsonNode? word in words)
            {
                string w = Inline(word) + ",";
                if (line.Length > 0 && line.Length + w.Length + 1 > 104)
                {
                    lines.Add(line.ToString());
                    line.Clear();
                }

                line.Append(line.Length > 0 ? " " : string.Empty).Append(w);
            }

            if (line.Length > 0)
            {
                lines.Add(line.ToString());
            }

            if (lines.Count == 1)
            {
                return sb.Append(lines[0].TrimEnd(',')).Append("],").ToString();
            }

            sb.Append('\n');
            foreach (string l in lines)
            {
                sb.Append("    ").Append(l).Append('\n');
            }

            return sb.Append("  ],").ToString();
        }

        return $"  \"{key}\": {Inline(node)},";
    }

    private static string Inline(JsonNode? node) => node switch
    {
        null => "null",
        JsonObject o when o.Count == 0 => "{}",
        JsonObject o => "{ " + string.Join(", ", o.Select(kv => $"\"{kv.Key}\": {Inline(kv.Value)}")) + " }",
        JsonArray a => "[" + string.Join(", ", a.Select(Inline)) + "]",
        _ => node.ToJsonString(Write),
    };
}
