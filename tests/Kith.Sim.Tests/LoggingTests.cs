using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Xunit;

namespace Kith.Sim.Tests;

public sealed class LoggingTests
{
    private static SimWorld NewWorld(InMemoryLogSink sink) =>
        SimWorld.Create(new SimConfig { Seed = 1UL }, sink);

    [Fact]
    public void EntriesAreStampedWithTheCurrentTick()
    {
        // METHODOLOGY.md §4: every line must be tied back to an exact sim state.
        var sink = new InMemoryLogSink();
        var world = NewWorld(sink);
        var loop = new SimLoop(world);

        loop.Step(42);
        world.Log(LogLevel.Info, "test", "after 42 ticks");

        LogEntry entry = sink.Entries[^1];
        Assert.Equal(42UL, entry.Tick);
        Assert.Equal("test", entry.Subsystem);
    }

    [Fact]
    public void EntriesBelowMinimumLevel_AreDiscarded()
    {
        var sink = new InMemoryLogSink(LogLevel.Warn);
        var world = NewWorld(sink);

        world.Log(LogLevel.Debug, "test", "noise");
        world.Log(LogLevel.Info, "test", "more noise");
        world.Log(LogLevel.Warn, "test", "signal");

        LogEntry only = Assert.Single(sink.Entries);
        Assert.Equal("signal", only.Message);
    }

    [Fact]
    public void EntriesArePreservedInOrder()
    {
        var sink = new InMemoryLogSink();
        var world = NewWorld(sink);
        sink.Clear();

        for (int i = 0; i < 100; i++)
        {
            world.Log(LogLevel.Info, "test", $"entry {i}");
        }

        Assert.Equal(100, sink.Entries.Count);
        for (int i = 0; i < 100; i++)
        {
            Assert.Equal($"entry {i}", sink.Entries[i].Message);
        }
    }

    [Fact]
    public void EntriesHaveValueEquality()
    {
        // The determinism test compares whole log sequences, which only works if
        // entries compare by value.
        Assert.Equal(
            new LogEntry(1UL, LogLevel.Info, "sim", "hello"),
            new LogEntry(1UL, LogLevel.Info, "sim", "hello"));

        Assert.NotEqual(
            new LogEntry(1UL, LogLevel.Info, "sim", "hello"),
            new LogEntry(2UL, LogLevel.Info, "sim", "hello"));
    }

    [Fact]
    public void RenderedEntry_ContainsTickLevelAndSubsystem()
    {
        string rendered = new LogEntry(7UL, LogLevel.Warn, "driver", "backlog dropped").ToString();

        Assert.Contains("7", rendered, StringComparison.Ordinal);
        Assert.Contains("WARN", rendered, StringComparison.Ordinal);
        Assert.Contains("driver", rendered, StringComparison.Ordinal);
        Assert.Contains("backlog dropped", rendered, StringComparison.Ordinal);
    }

    [Fact]
    public void NullLoggerAcceptsEverythingWithoutThrowing()
    {
        var world = SimWorld.Create(new SimConfig());
        world.Log(LogLevel.Error, "test", "goes nowhere");
    }

    /// <summary>
    /// ⛔ Every Debug line in the sim is guarded by <c>Logs(LogLevel.Debug)</c> (the rule at <c>SimWorld.Logs</c>; D1282, the
    /// code review of 2026-12-17): a message is built before the sink can refuse it, and thirteen lines broke the rule unseen —
    /// one of them worked out the whole village's labour quota at every labour pass for a message nobody read. A Debug call
    /// (<c>Log</c> or <c>LogVillager</c>) passes when one of the three lines above it asks <c>Logs(LogLevel.Debug)</c>. Red with
    /// any one guard taken away.
    /// </summary>
    [Fact]
    public void EveryDebugLineIsGuarded()
    {
        string sim = Path.Combine(ShippedConfig.RepoRoot(), "src", "Kith.Sim");
        var call = new System.Text.RegularExpressions.Regex(@"\bLog(Villager)?\(\s*LogLevel\.Debug\b");
        var opens = new System.Text.RegularExpressions.Regex(@"\bLog(Villager)?\($");
        var unguarded = new List<string>();
        int seen = 0;
        foreach (string file in Directory.EnumerateFiles(sim, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal))
        {
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                bool debug = call.IsMatch(line)
                    || (opens.IsMatch(line) && i + 1 < lines.Length && lines[i + 1].TrimStart().StartsWith("LogLevel.Debug", StringComparison.Ordinal));
                if (!debug || line.StartsWith("///", StringComparison.Ordinal) || line.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                seen++;
                bool guarded = Enumerable.Range(Math.Max(0, i - 3), i - Math.Max(0, i - 3))
                    .Any(k => lines[k].Contains("Logs(LogLevel.Debug)", StringComparison.Ordinal));
                if (!guarded)
                {
                    unguarded.Add($"{Path.GetRelativePath(sim, file)}:{i + 1}");
                }
            }
        }

        Assert.True(seen > 50, $"only {seen} Debug lines found — has the scan lost its way to src/Kith.Sim?");
        Assert.True(unguarded.Count == 0, $"{unguarded.Count} Debug line(s) build their message with nobody listening: {string.Join(", ", unguarded)}");
    }

    [Fact]
    public void WorldCreation_IsAnnounced()
    {
        var sink = new InMemoryLogSink();
        NewWorld(sink);

        Assert.Contains(sink.Entries, e => e.Level == LogLevel.Info && e.Tick == 0UL);
    }

    [Fact]
    public void FileSink_WritesEntriesToDisk()
    {
        string path = Path.Combine(Path.GetTempPath(), $"Kith-log-test-{Guid.NewGuid():N}.log");

        try
        {
            using (var sink = new FileLogSink(path, LogLevel.Debug, alsoConsole: false))
            {
                sink.Log(3UL, LogLevel.Info, "sim", "written to disk");
            }

            Assert.Contains("written to disk", File.ReadAllText(path), StringComparison.Ordinal);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
