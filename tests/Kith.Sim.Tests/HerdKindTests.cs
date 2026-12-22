using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ W10 step 1 (`specs/warm-clothing.md §5.1`, §7): <b>a barn keeps one kind, and the kind is a row</b>. Every herd number —
/// the pasture's room, the winter's hay, the ground one herdsman keeps, the growth, the cull, the card's words — is read off
/// the barn's own animal (<c>SimWorld.AnimalOf</c>), so sheep are the second row and 7F's kinds are a third. A barn never
/// picked keeps cattle, to the number (<c>HerdTests</c> and <c>HerdsmanTests</c> unchanged).
/// </summary>
public sealed class HerdKindTests
{
    private const int Sheep = 1;

    /// <summary>An established village where nobody keeps the herd — the herd's own rules (<c>HerdTests</c>' pose).</summary>
    private static SimLoop AVillage()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink());
        Assert.True(loop.World.SetJobLimit(JobKind.Herdsman, 0).Allowed);
        return loop;
    }

    private static (SimLoop Loop, Workplace Barn) ABarn(int pasture, int? kind)
    {
        SimLoop loop = AVillage();
        Workplace barn = HerdTests.RaiseABarn(loop.World);
        HerdTests.GivePasture(loop.World, barn, pasture);
        Assert.True(loop.World.SetHerdKind(barn, kind).Allowed);
        return (loop, barn);
    }

    private static void StepToTheStartOf(SimLoop loop, Season season)
    {
        do
        {
            loop.StepOnce();
        }
        while (!(loop.World.Clock.Season == season && loop.World.Clock.DayOfSeason == 1
            && loop.World.Tick % (ulong)loop.World.Config.TicksPerDay == 0UL));
    }

    // ---------------------------------------------------------------
    //  The rows
    // ---------------------------------------------------------------

    /// <summary>The shipped rows: cattle first (every herd before W10), then sheep at Joe's own numbers (§5.8).</summary>
    [Fact]
    public void SheepAreTheSecondRowAtJoesNumbers()
    {
        SimConfig config = ShippedConfig.Load();
        Assert.Equal(new[] { "cattle", "sheep" }, config.Animals.Take(2).Select(a => a.Name).ToArray()); // 7F's three follow (FarmyardTests)
        AnimalRow sheep = config.Animals[Sheep];
        Assert.Equal((2, 1, 120, 300, 0, 330), // worth 100 until Joe's "About 330", a third of his cow at 1,000 (D1366)
            (sheep.PastureTilesPerHead, sheep.HayPerHeadPerWinterDay, sheep.HeadDaysPerBirth, sheep.MeatPerHead, sheep.LeatherPerHead, sheep.TradeWorth));

        // One herdsman's hay: 8 cattle, 16 sheep — and the barn's room is the same for either (the building's, not the herd's).
        Assert.Equal(8, VillageEconomy.HeadOneHerdsmanKeeps(config, config.Animals[0]));
        Assert.Equal(16, VillageEconomy.HeadOneHerdsmanKeeps(config, sheep));
        Assert.Equal(
            config.BarnCapacity * 16 * VillageEconomy.HayOneHeadEatsAWinter(config, sheep),
            config.BarnCapacity * 8 * VillageEconomy.HayOneHeadEatsAWinter(config, config.Animals[0]));
    }

    /// <summary>⛔ A barn keeps its kind by id and reads the row at that place: a row out of order is refused, loudly.</summary>
    [Fact]
    public void AnimalRowsOutOfOrderAreRefused()
    {
        SimConfig shipped = ShippedConfig.Load();
        SimConfig swapped = shipped with { Animals = new[] { shipped.Animals[1], shipped.Animals[0] } };
        SimConfigException refused = Assert.Throws<SimConfigException>(swapped.Validate);
        Assert.Contains("numbered in order from 0", refused.Message, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------
    //  The kind read everywhere
    // ---------------------------------------------------------------

    /// <summary>A barn never picked keeps cattle — every barn and every save before W10.</summary>
    [Fact]
    public void ABarnNeverPickedKeepsCattle()
    {
        (SimLoop loop, Workplace barn) = ABarn(40, kind: null);
        SimWorld world = loop.World;
        Assert.Null(barn.HerdKind);
        Assert.Equal("cattle", world.AnimalOf(barn)!.Name);
        Assert.Equal(8, world.PastureFor(barn));
        Assert.Equal(40, world.TilesOneWorkerKeeps(barn));
        Assert.Equal(8 * VillageEconomy.HayOneHeadEatsAWinter(world.Config, world.Config.Animals[0]), world.WinterHayWanted(barn));
    }

    /// <summary>
    /// ⭐ A sheep barn's room, hay, ground and words are sheep's: 40 tiles hold 20 at two a head, a winter is 54 hay a head,
    /// one herdsman keeps 32 tiles (16 sheep at two), and the card says sheep.
    /// </summary>
    [Fact]
    public void ASheepBarnReadsSheepEverywhere()
    {
        (SimLoop loop, Workplace barn) = ABarn(40, Sheep);
        SimWorld world = loop.World;
        Assert.Equal(Sheep, barn.HerdKind);
        Assert.Equal(20, world.PastureFor(barn));
        Assert.Equal(20 * 54, world.WinterHayWanted(barn));
        Assert.Equal(32, world.TilesOneWorkerKeeps(barn));
        Assert.Contains("No sheep yet", world.SayTheHerd(barn), StringComparison.Ordinal);
        Assert.Contains("room for 20 head", world.OverstretchedNote(barn) ?? string.Empty, StringComparison.Ordinal);

        barn.HerdHead = 4;
        Assert.Equal(world.HayHeldFor(barn) / 4, world.HayDaysFor(barn));
    }

    /// <summary>⛔ The trade alone has no answer for a barn's ground since W10 — the barn is asked, never the trade.</summary>
    [Fact]
    public void TheHerdsmansGroundIsAskedOfTheBarnNeverTheTrade()
    {
        SimWorld world = AVillage().World;
        Assert.Throws<ArgumentException>(() => world.TilesOneWorkerKeeps(JobKind.Herdsman));
    }

    /// <summary>
    /// ⭐ A flock grows at a sheep's rate — 120 head-days a lamb against a cow's 240: through one spring, eight sheep add
    /// twice the head eight cattle do, on pastures with room for both.
    /// </summary>
    [Fact]
    public void AFlockGrowsAtTwiceACowsRate()
    {
        int Grown(int? kind)
        {
            (SimLoop loop, Workplace barn) = ABarn(80, kind);
            StepToTheStartOf(loop, Season.Spring);
            barn.HerdHead = 8;
            barn.HerdGrowth = 0;
            StepToTheStartOf(loop, Season.Summer);
            return barn.HerdHead - 8;
        }

        int cattle = Grown(null), sheep = Grown(Sheep);
        Assert.True(cattle > 0, $"cattle grew {cattle}");
        Assert.True(sheep >= 2 * cattle, $"sheep grew {sheep} against cattle's {cattle}");
    }

    /// <summary>
    /// The hands a flock wants are a sheep's (`HerdsmenWanted`): one herdsman's hay feeds sixteen sheep, so a sheep pasture
    /// with room for ten wants one pair of hands in a short summer — where at a cow's eight it would want two.
    /// </summary>
    [Fact]
    public void AFlockWantsTheHandsASheepsHayNeeds()
    {
        (SimLoop loop, Workplace barn) = ABarn(20, Sheep);
        SimWorld world = loop.World;
        StepToTheStartOf(loop, Season.Spring);
        barn.HerdHead = 4;
        Assert.Equal(10, world.PastureFor(barn));
        Assert.True(world.HayIsShort(barn));
        Assert.True(barn.Places >= 2, $"the barn seats {barn.Places}");
        Assert.Equal(1, LabourQuota.HerdsmenWanted(world, foodComesFirst: false));
    }

    /// <summary>Mutton is meat (7E's rule): a culled sheep gives a third of a cow's meat, and no hide.</summary>
    [Fact]
    public void ACulledSheepGivesMeatAndNoHide()
    {
        (SimLoop loop, Workplace barn) = ABarn(10, Sheep);
        SimWorld world = loop.World;
        barn.HerdHead = world.PastureFor(barn) + 1;
        int meat = barn.Store[Goods.Meat], leather = barn.Store[Goods.Leather];
        Assert.True(world.CullABeast(barn));
        Assert.Equal(300, barn.Store[Goods.Meat] - meat);
        Assert.Equal(0, barn.Store[Goods.Leather] - leather);
    }

    // ---------------------------------------------------------------
    //  The pick
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ One kind a barn (call 3): the pick is refused while the barn holds head of another kind, and says why; the same kind
    /// again is no change; an empty barn may change, and may be unpicked.
    /// </summary>
    [Fact]
    public void ThePickIsRefusedWhileTheBarnHoldsAnotherKind()
    {
        (SimLoop loop, Workplace barn) = ABarn(40, kind: null);
        SimWorld world = loop.World;
        barn.HerdHead = 3;
        PlacementVerdict refused = world.SetHerdKind(barn, Sheep);
        Assert.False(refused.Allowed);
        Assert.Contains("keeps cattle", refused.Reason, StringComparison.Ordinal);
        Assert.Null(barn.HerdKind);
        Assert.True(world.SetHerdKind(barn, 0).Allowed);

        barn.HerdHead = 0;
        barn.HerdGrowth = 100;
        Assert.True(world.SetHerdKind(barn, Sheep).Allowed);
        Assert.Equal(Sheep, barn.HerdKind);
        Assert.Equal(0, barn.HerdGrowth);
        Assert.True(world.SetHerdKind(barn, null).Allowed);
        Assert.Null(barn.HerdKind);

        Assert.False(world.SetHerdKind(barn, 7).Allowed);
        Assert.False(world.SetHerdKind(world.Workplaces.First(w => w.Kind != JobKind.Herdsman), Sheep).Allowed);
    }

    // ---------------------------------------------------------------
    //  The hash and the save
    // ---------------------------------------------------------------

    /// <summary>
    /// The kind is a fact: picking it moves the fingerprint, unpicking takes it back (sparse — a barn never picked mixes
    /// nothing); a save keeps it; and a save from before W10, with no key, reads a barn never picked — cattle.
    /// </summary>
    [Fact]
    public void TheKindIsHashedSparselyAndSaved()
    {
        (SimLoop loop, Workplace barn) = ABarn(40, kind: null);
        ulong before = StateHash.Compute(loop.World);
        Assert.True(loop.World.SetHerdKind(barn, Sheep).Allowed);
        ulong sheep = StateHash.Compute(loop.World);
        Assert.NotEqual(before, sheep);

        JsonObject document = SaveGame.Capture(loop, "test", "now", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), loop.World.Config, null);
        Assert.Equal(Sheep, loaded.World.Workplaces.Single(w => w.Id == barn.Id).HerdKind);
        Assert.Equal(sheep, StateHash.Compute(loaded.World));

        JsonObject old = JsonNode.Parse(SaveFile.TextOf(document))!.AsObject();
        Assert.True(Strip(old, "herd_kind") >= 1);
        SimLoop fromBefore = SaveGame.Load(old, loop.World.Config, null);
        Workplace oldBarn = fromBefore.World.Workplaces.Single(w => w.Id == barn.Id);
        Assert.Null(oldBarn.HerdKind);
        Assert.Equal("cattle", fromBefore.World.AnimalOf(oldBarn)!.Name);

        Assert.True(loop.World.SetHerdKind(barn, null).Allowed);
        Assert.Equal(before, StateHash.Compute(loop.World));
    }

    private static int Strip(JsonNode? node, string key)
    {
        int removed = 0;
        if (node is JsonObject o)
        {
            if (o.Remove(key))
            {
                removed++;
            }

            foreach (KeyValuePair<string, JsonNode?> child in o.ToList())
            {
                removed += Strip(child.Value, key);
            }
        }
        else if (node is JsonArray a)
        {
            foreach (JsonNode? child in a)
            {
                removed += Strip(child, key);
            }
        }

        return removed;
    }
}
