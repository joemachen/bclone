using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// The Chronicle window's People page (`chronicle.md §3.5`, piece 4, D1150): the valley's families by surname, the living families
/// first, each family's living then gone, eldest first — everyone who has lived here, once.
/// </summary>
public sealed class ChronicleWindowTests
{
    /// <summary>
    /// ⭐ A founding valley with two families posed into it — one all gone (sorting first by name, so the living-first rule is what
    /// puts it last) and one with a gone elder, a living child noted before an older living sibling: every villager once, the living
    /// families first by surname, then the gone; inside each the living and then the gone, eldest first.
    /// </summary>
    [Fact]
    public void TheFamiliesAreTheLivingFirstThenTheGoneEachEldestFirst()
    {
        SimWorld world = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink()).World;
        Villager anyone = world.Villagers[0];
        int id = world.Villagers.Max(v => v.Id) + 100;

        Villager Add(string name, string surname, long born, bool alive)
        {
            var v = new Villager
            {
                Id = ++id, Name = name, Surname = surname, LifespanYears = 70, BirthTick = born, AgeYears = 20, LifeStage = LifeStage.Adult,
                HouseholdId = anyone.HouseholdId, Position = anyone.Position, Carried = world.NewStockpile(), Alive = alive,
            };
            world.Villagers.Add(v);
            return v;
        }

        Villager aldo = Add("Aldo", "Aardley", 100, alive: false);
        Villager agna = Add("Agna", "Aardley", 50, alive: false);
        Villager young = Add("Wren", "Zyl", 900, alive: true);
        Villager old = Add("Odo", "Zyl", 300, alive: false);
        Villager elder = Add("Ena", "Zyl", 700, alive: true);

        List<FamilyLine> families = world.TheFamilies();
        Assert.Equal(world.Villagers.Count, families.Sum(f => f.Living.Count + f.Gone.Count));
        Assert.Equal(world.Villagers.Select(v => v.Id).Order(), families.SelectMany(f => f.Living.Concat(f.Gone)).Select(v => v.Id).Order());
        Assert.Equal("Aardley", families[^1].Surname);                                     // nobody left: last, though first by name
        Assert.Equal(new[] { agna, aldo }, families[^1].Gone);                              // eldest first
        Assert.Empty(families[^1].Living);

        List<FamilyLine> living = families.Where(f => f.Living.Count > 0).ToList();
        Assert.Equal(living, families.Take(living.Count));
        Assert.Equal(living.Select(f => f.Surname).OrderBy(s => s, StringComparer.Ordinal), living.Select(f => f.Surname));
        FamilyLine zyl = families.Single(f => f.Surname == "Zyl");
        Assert.Equal(new[] { elder, young }, zyl.Living);                                   // eldest first, not the order noted
        Assert.Equal(new[] { old }, zyl.Gone);
        Assert.All(world.Villagers.Where(v => v.Founder), f => Assert.Contains(f, families.Single(l => l.Surname == f.Surname).Living));
    }
}
