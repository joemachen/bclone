using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Joe's call on D1044 (D1046, `specs/warm-clothing.md §11.1` 1–2): <i>"There should be a probability that they are
/// available for purchase from a trade boat"</i> — <b>half the boats</b>, from either river neighbour. An animal row's
/// <c>boat_chance_percent</c>, rolled per visit and kind from the seed inside <c>CargoOf</c>; cattle at 100 skip the roll.
/// </summary>
public sealed class SheepByChanceTests
{
    private const int Sheep = 1;

    private static SimWorld ARegionAwake(SimConfig config)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        TradeTests.RaiseAPost(loop.World);
        while (loop.World.RegionAwakeSince == 0)
        {
            loop.StepOnce();
        }

        return loop.World;
    }

    private static SimConfig WithSheepChance(int percent)
    {
        SimConfig shipped = ShippedConfig.Established();
        AnimalRow[] rows = shipped.Animals.ToArray();
        rows[Sheep] = rows[Sheep] with { BoatChancePercent = percent };
        return shipped with { Animals = rows };
    }

    /// <summary>The boats, visit by visit, from <paramref name="neighbour"/>, that carry any sheep.</summary>
    private static int BoatsCarryingSheep(SimWorld world, int neighbour, int visits)
    {
        world.NeighbourStocks[neighbour].SetHeadOf(Sheep, 40);
        var boat = new TradeBoat { NeighbourId = neighbour, AppearsAtTick = world.Tick, DocksAtTick = world.Tick, LeavesAtTick = world.Tick };
        int carrying = 0;
        for (int visit = 0; visit < visits; visit++)
        {
            world.BoatsEverCame = visit;
            carrying += world.CargoOf(boat).Head[Sheep] > 0 ? 1 : 0;
        }

        return carrying;
    }

    /// <summary>
    /// ⭐ About half the boats carry sheep — from the hills and from the lowlands — and the same seed gives the same boats.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void HalfTheBoatsCarrySheep(int neighbour)
    {
        SimWorld world = ARegionAwake(ShippedConfig.Established());
        Assert.Equal(50, world.Config.Animals[Sheep].BoatChancePercent);
        int carrying = BoatsCarryingSheep(world, neighbour, 200);
        Assert.InRange(carrying, 70, 130);

        SimWorld again = ARegionAwake(ShippedConfig.Established());
        Assert.Equal(world.Seed, again.Seed);
        Assert.Equal(carrying, BoatsCarryingSheep(again, neighbour, 200));
    }

    /// <summary>The chance is the row's dial: at nought no boat carries sheep, at a hundred every one does.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 60)]
    public void TheChanceIsTheRowsDial(int percent, int carrying)
    {
        SimWorld world = ARegionAwake(WithSheepChance(percent));
        Assert.Equal(carrying, BoatsCarryingSheep(world, 0, 60));
    }

    /// <summary>
    /// ⛔ Cattle ride every boat from the hills, as before the chance (their row's 100 skips the roll) — the cargo
    /// formula of <c>SheepOrderTests.TheCattleCargoIsSaltedAsItAlwaysWas</c>, every visit.
    /// </summary>
    [Fact]
    public void CattleRideEveryBoatFromTheHills()
    {
        SimWorld world = ARegionAwake(ShippedConfig.Established());
        Assert.Equal(100, world.Config.Animals[0].BoatChancePercent);
        world.NeighbourStocks[0].Animals = 400;
        var boat = new TradeBoat { NeighbourId = 0, AppearsAtTick = world.Tick, DocksAtTick = world.Tick, LeavesAtTick = world.Tick };
        for (int visit = 0; visit < 60; visit++)
        {
            world.BoatsEverCame = visit;
            Assert.Equal(400 * NameHash.CargoShare(world.Seed, visit, 20, 25, 75) / 100, world.CargoOf(boat).Head[0]);
        }
    }

    /// <summary>The lowlands keep a flock of 8 and ask a price for it; no cattle, wool or wool coats — those stay the hills'.</summary>
    [Fact]
    public void TheLowlandsKeepAFlockAndNothingElseOfTheHills()
    {
        SimWorld world = ARegionAwake(ShippedConfig.Established());
        Assert.Equal(8, world.NeighbourStocks[1].HeadOf(Sheep));
        Assert.NotNull(world.AskOfAnimals(1, Sheep));
        Assert.Equal(0, world.NeighbourStocks[1].HeadOf(0));
        Assert.Null(world.AskOfAnimals(1, 0));
        NeighbourRow lowlands = world.Config.Neighbours[1];
        Assert.DoesNotContain(lowlands.Makes, m => m.Goods is Goods.Wool or Goods.WoolCoat);
    }

    /// <summary>
    /// ⭐ The boat's arrival line says when it carries sheep (D1046, `§11.1` 5), so the player hears in time to set the post's
    /// order; a boat without says nothing of them, and cattle — on every boat from the hills — are never named there.
    /// </summary>
    [Fact]
    public void TheBoatsArrivalSaysWhenItCarriesSheep()
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), log);
        TradeTests.RaiseAPost(loop.World);
        while (loop.World.RegionAwakeSince == 0)
        {
            loop.StepOnce();
        }

        SimWorld world = loop.World;
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        world.NeighbourStocks[0].Animals = 40;
        var boat = new TradeBoat { NeighbourId = 0, AppearsAtTick = world.Tick + 1, DocksAtTick = world.Tick + 1000, LeavesAtTick = world.Tick + 2000 };
        int with = Enumerable.Range(0, 50).First(v => { world.BoatsEverCame = v; return world.CargoOf(boat).Head[Sheep] > 0; });
        int without = Enumerable.Range(0, 50).First(v => { world.BoatsEverCame = v; return world.CargoOf(boat).Head[Sheep] == 0; });
        world.BoatsEverCame = without;
        Assert.Equal(string.Empty, world.AboardByChance(boat));
        world.BoatsEverCame = with;
        Assert.Equal(", with sheep aboard", world.AboardByChance(boat));

        world.Boat = boat;
        for (int i = 0; i < 3; i++)
        {
            loop.StepOnce();
        }

        Assert.Contains(log.Entries, e => e.Message.Contains("to the trading post, with sheep aboard.", StringComparison.Ordinal));
        Assert.DoesNotContain(log.Entries, e => e.Message.Contains("cattle aboard", StringComparison.Ordinal));
    }

    /// <summary>⛔ A chance outside nought to a hundred is refused at load.</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void AChanceOutsideAPercentIsRefused(int percent) =>
        Assert.Throws<SimConfigException>(WithSheepChance(percent).Validate);
}
