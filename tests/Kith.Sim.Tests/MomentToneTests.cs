using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ A moment answered in its own word, and a warning the player may be told no more of (D1223, Joe's walk: <i>"'good' isn't
/// always the best button text haha. same for when a drought or whatever happens, the only option is 'good' ... we need to come
/// up with a medieval way to accept it. also add a checkbox to hide future instances of this warning in a given playthrough. it
/// gets annoying after a while."</i> — and, to <i>Heeded</i> and <i>So be it</i>, <i>"approved"</i>).
/// </summary>
public sealed class MomentToneTests
{
    private static SimWorld AWorld(InMemoryLogSink? sink = null) =>
        SimFactory.CreatePhase0(VillageFixtures.Village, sink ?? new InMemoryLogSink()).World;

    [Theory]
    [InlineData(LogCategory.Warning, MomentTone.Warning, "Heeded")]
    [InlineData(LogCategory.Death, MomentTone.Misfortune, "So be it")]
    [InlineData(LogCategory.Discovery, MomentTone.Tidings, "Good")]
    [InlineData(LogCategory.Ordinary, MomentTone.Tidings, "Good")]
    public void AMomentIsAnsweredInItsOwnWord(LogCategory category, MomentTone tone, string answer)
    {
        SimWorld world = AWorld();
        world.RaiseMoment("Posed", "posed by the test", stops: false, category);
        Moment raised = Assert.Single(world.Moments);
        Assert.Equal(tone, raised.Tone);
        Assert.Equal(answer, raised.Answer);
        Assert.Equal(tone == MomentTone.Warning, raised.CanBeSilenced);
    }

    /// <summary>A fire is said in the warnings, and it is a misfortune that has come, not a warning: <i>So be it</i>, no box.</summary>
    [Fact]
    public void AToneNamedByItsRaiserWins()
    {
        SimWorld world = AWorld();
        world.RaiseMoment("Fire", "posed", stops: false, LogCategory.Warning, tone: MomentTone.Misfortune);
        Moment raised = Assert.Single(world.Moments);
        Assert.Equal("So be it", raised.Answer);
        Assert.False(raised.CanBeSilenced);
    }

    [Fact]
    public void AWarningToldNoMoreOfIsStillSaidInTheLog()
    {
        var sink = new InMemoryLogSink();
        SimWorld world = AWorld(sink);
        world.SilenceMoment("Blight coming");

        world.RaiseMoment("Blight coming next year", "posed, read by a graduate", stops: false, LogCategory.Warning, key: "Blight coming");
        Assert.Empty(world.Moments);
        Assert.Contains(sink.Entries, e => e.Message.Contains("posed, read by a graduate", StringComparison.Ordinal));

        // Another kind of warning still speaks; a moment that stops the village is never silenced.
        world.RaiseMoment("A dry year", "posed", stops: false, LogCategory.Warning);
        world.RaiseMoment("Blight coming", "posed, stopping", stops: true, LogCategory.Warning);
        Assert.Equal(2, world.Moments.Count);

        // Un-ticked, it speaks again.
        world.SilenceMoment("Blight coming", silenced: false);
        world.RaiseMoment("Blight coming", "posed, again", stops: false, LogCategory.Warning);
        Assert.Equal(3, world.Moments.Count);
    }

    /// <summary>It holds for the game: saved, with each moment's tone and kind.</summary>
    [Fact]
    public void WhatIsToldNoMoreOfAndEachMomentsToneAreSaved()
    {
        SimWorld world = AWorld();
        world.SilenceMoment("Fever comes with the winter");
        world.RaiseMoment("Blight coming next year", "posed", stops: false, LogCategory.Warning, key: "Blight coming");

        var loop = new SimLoop(world, Array.Empty<ISimSystem>());
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-14 12:00", "test");
        SimWorld loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config).World;

        Assert.Equal(new[] { "Fever comes with the winter" }, loaded.SilencedMoments);
        Moment moment = Assert.Single(loaded.Moments);
        Assert.Equal((MomentTone.Warning, "Blight coming"), (moment.Tone, moment.Key));
    }
}
