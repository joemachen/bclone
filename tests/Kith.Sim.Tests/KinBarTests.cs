using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// The bar on marriage between kin (`chronicle.md §6`, Joe's call 2, D1141): first cousins, and an aunt or uncle with a niece or
/// nephew, are passed over; siblings stay kept apart by the household rule; the next unrelated seeker is taken; a seeker with only kin
/// free waits and is told so — never stranded, never silent.
/// </summary>
public sealed class KinBarTests
{
    /// <summary>
    /// A posed family in a fresh valley (where the founders are all paired, so nobody else is free): two grandparents, their two
    /// children with partners from outside, a grandchild of each (first cousins), the grandparents' unpaired youngest (the cousins'
    /// aunt or uncle), a second grandchild under the first roof (a sibling), and somebody unrelated.
    /// </summary>
    private sealed class Family
    {
        public Family()
        {
            Loop = SimFactory.CreatePhase0(VillageFixtures.Village with { StartingHouseholds = 6 }, new InMemoryLogSink());
            World = Loop.World;
            Assert.DoesNotContain(World.Villagers, v => HouseholdSystem.IsSeekingAHome(v, World.Config));
            Household[] homes = World.Households.ToArray();
            Assert.True(homes.Length >= 6);
            int id = World.Villagers.Max(v => v.Id) + 100;

            // The elders are posed as long dead — only their ids are read, as parents and grandparents.
            Villager Add(string name, (int, int) parents, Household home, bool alive = true)
            {
                Villager founder = World.Villagers.First(v => v.HouseholdId == home.Id);
                var v = new Villager
                {
                    Id = ++id,
                    Name = name,
                    Surname = home.Surname,
                    LifespanYears = 70,
                    ParentIds = parents,
                    AgeYears = 20,
                    LifeStage = LifeStage.Adult,
                    HouseholdId = home.Id,
                    Position = founder.Position,
                    Carried = World.NewStockpile(),
                    Alive = alive,
                };
                World.Villagers.Add(v);
                if (alive)
                {
                    home.AddMember(v.Id);
                }

                return v;
            }

            Household elders = homes[4];
            Villager g1 = Add("Gran", (0, 0), elders, alive: false);
            Villager g2 = Add("Gramps", (0, 0), elders, alive: false);
            Villager p1 = Add("Ada", (g1.Id, g2.Id), elders, alive: false);
            Villager p2 = Add("Bram", (g1.Id, g2.Id), elders, alive: false);
            Villager q1 = Add("Cora", (0, 0), elders, alive: false);
            Villager q2 = Add("Dell", (0, 0), elders, alive: false);

            Cousin = Add("Ewan", (p1.Id, q1.Id), homes[0]);
            OtherCousin = Add("Fern", (p2.Id, q2.Id), homes[1]);
            Aunt = Add("Gwen", (g1.Id, g2.Id), homes[2]);
            Sibling = Add("Hale", (p1.Id, q1.Id), homes[0]);
            Villager r1 = Add("Jory", (0, 0), elders, alive: false);
            Villager r2 = Add("Kell", (0, 0), elders, alive: false);
            Unrelated = Add("Ivo", (r1.Id, r2.Id), homes[3]); // a family of their own, kept: no parent or grandparent shared
        }

        public SimLoop Loop { get; }

        public SimWorld World { get; }

        public Villager Cousin { get; }

        public Villager OtherCousin { get; }

        public Villager Aunt { get; }

        public Villager Sibling { get; }

        public Villager Unrelated { get; }

        public Villager? PartnerOf(Villager seeker, out bool kin) =>
            HouseholdSystem.FindPartner(World, seeker, World.Config, World.Villagers.Count, out kin);
    }

    /// <summary>⭐ Who is kin (§6): a parent shared, a grandparent shared, one's parent the other's grandparent — and unknown is nobody's.</summary>
    [Fact]
    public void KinIsReadFromTheParentsKept()
    {
        var f = new Family();
        Assert.True(f.World.AreKin(f.Cousin, f.OtherCousin));     // first cousins: a grandparent shared
        Assert.True(f.World.AreKin(f.Aunt, f.Cousin));            // aunt and nephew: her parent is his grandparent
        Assert.True(f.World.AreKin(f.Cousin, f.Aunt));            // either way round
        Assert.True(f.World.AreKin(f.Cousin, f.Sibling));         // siblings: a parent shared

        // ⚠️ And siblings whose grandparents were not kept — an older save's young, filled in (§2.5): the parent shared is all
        // there is to see. (Where grandparents are known, siblings share those too, and the cousins' clause sees them.)
        var ivosSibling = new Villager { Id = f.Unrelated.Id + 1000, Name = "Lark", LifespanYears = 70, ParentIds = f.Unrelated.ParentIds, Carried = f.World.NewStockpile() };
        Assert.True(f.World.AreKin(f.Unrelated, ivosSibling));
        Assert.False(f.World.AreKin(f.Aunt, f.Unrelated));
        Assert.False(f.World.AreKin(f.Cousin, f.Unrelated));

        Villager founder = f.World.Villagers.First(v => v.Founder);
        Assert.False(f.World.AreKin(founder, f.Cousin));          // parents not recorded: nobody's kin
    }

    /// <summary>
    /// ⭐ The bar in the pairing (§6): with only kin free a seeker is given nobody and the pass knows why; somebody unrelated is
    /// taken though a cousin stands lower in the list; and the sibling under the same roof was never a candidate at all.
    /// </summary>
    [Fact]
    public void KinArePassedOverAndTheNextUnrelatedIsTaken()
    {
        var f = new Family();
        f.Unrelated.AgeYears = 10;
        f.Unrelated.LifeStage = LifeStage.Child; // not free yet

        Assert.Null(f.PartnerOf(f.Cousin, out bool kin));
        Assert.True(kin);
        Assert.True(HouseholdSystem.IsSeekingAHome(f.Cousin, f.World.Config)); // still seeking: looked at again next year

        f.Unrelated.AgeYears = 20;
        f.Unrelated.LifeStage = LifeStage.Adult;
        Assert.True(f.OtherCousin.Id < f.Unrelated.Id && f.Aunt.Id < f.Unrelated.Id);
        Assert.Same(f.Unrelated, f.PartnerOf(f.Cousin, out kin));
        Assert.True(kin);

        // The sibling is refused by the roof, before kin is asked: with only the sibling free, nobody is passed over as kin.
        f.OtherCousin.LifeStage = f.Aunt.LifeStage = f.Unrelated.LifeStage = LifeStage.Child;
        Assert.Null(f.PartnerOf(f.Cousin, out kin));
        Assert.False(kin);
    }

    /// <summary>⭐ Said, not silent (§1.1): the card's line names why a grown villager waits, and only while it is true.</summary>
    [Fact]
    public void TheCardSaysWhenEveryoneFreeIsKin()
    {
        var f = new Family();
        f.Unrelated.LifeStage = LifeStage.Child;
        f.Unrelated.AgeYears = 10;
        Assert.Equal("Waiting for a partner — everyone free to pair is kin.", f.World.PartnerNoteFor(f.Cousin));
        Assert.Null(f.World.PartnerNoteFor(f.Unrelated)); // a child seeks nobody

        f.Unrelated.LifeStage = LifeStage.Adult;
        f.Unrelated.AgeYears = 20;
        Assert.Null(f.World.PartnerNoteFor(f.Cousin)); // somebody unrelated is free: they pair at the year's turn
    }

    /// <summary>
    /// ⭐ At the year's turn (§6): the pairing pass itself honours the bar — the cousins are not paired, the unrelated one is, and
    /// the seeker passed over is still seeking and is told why. The pass itself, run once, not only its helper (stepping a posed
    /// family to the year's turn starves it: posed people carry no food).
    /// </summary>
    [Fact]
    public void TheYearsTurnPairsTheUnrelatedAndNotTheCousins()
    {
        var f = new Family();
        f.Aunt.LifeStage = LifeStage.Child;
        f.Aunt.AgeYears = 10;

        // A household whose people are all gone, for the new couple to take (`FindAnEmptyHome`) — a fresh valley has no land
        // painted for houses, and the pairing would wait on it.
        Household empty = f.World.Households[5];
        foreach (Villager gone in f.World.Villagers.Where(v => v.HouseholdId == empty.Id))
        {
            gone.Alive = false;
            gone.DiedAtTick = 0;
        }

        Assert.Equal(0, f.World.LivingMembersOf(empty));
        HouseholdSystem.FormNewHouseholds(f.World, f.World.Config);

        Assert.Equal(f.Unrelated.Id, f.Cousin.PartnerId);
        Assert.False(f.OtherCousin.IsPaired);
        Assert.True(HouseholdSystem.IsSeekingAHome(f.OtherCousin, f.World.Config));
        Assert.Equal("Waiting for a partner — everyone free to pair is kin.", f.World.PartnerNoteFor(f.OtherCousin));
        Assert.Null(f.World.PartnerNoteFor(f.Aunt)); // a child, with only kin about: nobody is waiting yet
    }
}
