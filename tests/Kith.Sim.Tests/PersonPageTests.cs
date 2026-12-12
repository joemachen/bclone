using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// A person's page (`chronicle.md §3.2`, piece 3, D1146): the family drawn around one person — their parents and their partner's, the
/// couple, the children with a count of grandchildren under each, the grandparents named above, the siblings, and the founders they are
/// descended from — read only from what is kept, never guessed.
/// </summary>
public sealed class PersonPageTests
{
    /// <summary>
    /// A posed family in a fresh valley, from one founding couple down: their two children (siblings), the elder paired with someone
    /// from outside whose parents were kept but founded nothing, that couple's three children (one dead; the middle one noted last, so
    /// the order kept is not the order born), and a grandchild by a partner whose parents were not recorded.
    /// </summary>
    private sealed class Lineage
    {
        public Lineage()
        {
            World = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink()).World;
            Founder = World.Villagers.First(v => v.Founder && v.PartnerId != 0);
            FoundersPartner = World.FindVillager(Founder.PartnerId)!;
            Household home = World.Households.First(h => h.Id == Founder.HouseholdId);
            int id = World.Villagers.Max(v => v.Id) + 100;
            long born = 1000;

            Villager Add(string name, (int, int) parents, bool alive = true, long? at = null)
            {
                var v = new Villager
                {
                    Id = ++id,
                    Name = name,
                    Surname = home.Surname,
                    LifespanYears = 70,
                    BirthTick = at ?? (born += 10),
                    ParentIds = parents,
                    AgeYears = 20,
                    LifeStage = LifeStage.Adult,
                    HouseholdId = home.Id,
                    Position = Founder.Position,
                    Carried = World.NewStockpile(),
                    Alive = alive,
                };
                World.Villagers.Add(v);
                World.NoteTheChild(v);
                return v;
            }

            (int, int) founders = (Math.Min(Founder.Id, FoundersPartner.Id), Math.Max(Founder.Id, FoundersPartner.Id));
            Elder = Add("Anna", founders);
            Younger = Add("Bram", founders);
            Villager q1 = Add("Cora", (0, 0), alive: false);
            Villager q2 = Add("Dell", (0, 0), alive: false);
            InLaws = new[] { q1, q2 };
            Partner = Add("Hal", (q1.Id, q2.Id));
            Elder.PartnerId = Partner.Id;
            Partner.PartnerId = Elder.Id;
            Child = Add("Edda", (Elder.Id, Partner.Id));
            DeadChild = Add("Tom", (Elder.Id, Partner.Id), alive: false);
            Unrecorded = Add("Ivo", (0, 0));
            Grandchild = Add("Rose", (Child.Id, Unrecorded.Id));
            Middle = Add("Lark", (Elder.Id, Partner.Id), at: Child.BirthTick + 5);
        }

        public SimWorld World { get; }

        public Villager Founder { get; }

        public Villager FoundersPartner { get; }

        public Villager Elder { get; }

        public Villager Younger { get; }

        public Villager[] InLaws { get; }

        public Villager Partner { get; }

        public Villager Child { get; }

        public Villager DeadChild { get; }

        public Villager Unrecorded { get; }

        public Villager Grandchild { get; }

        public Villager Middle { get; }

        public IEnumerable<Villager> TheFounders() => new[] { Founder, FoundersPartner }.OrderBy(v => v.Id);
    }

    /// <summary>
    /// ⭐ The family around one person (§3.2): parents and the partner's, the children eldest first with their own children counted —
    /// the dead among them — the siblings, and the founders behind them.
    /// </summary>
    [Fact]
    public void APersonsFamilyIsDrawnAroundThem()
    {
        var f = new Lineage();
        FamilyOnThePage anna = f.World.FamilyOf(f.Elder);
        Assert.Same(f.Partner, anna.Partner);
        Assert.Equal(f.TheFounders(), anna.Parents);
        Assert.Equal(f.InLaws, anna.PartnersParents);
        Assert.Empty(anna.Grandparents);                                   // the founders' parents were never in the valley
        Assert.Equal(new[] { f.Child, f.Middle, f.DeadChild }, anna.Children.Select(c => c.Child));   // eldest first, as born
        Assert.Equal(new[] { 1, 0, 0 }, anna.Children.Select(c => c.Grandchildren));
        Assert.Equal(new[] { f.Younger }, anna.Siblings);
        Assert.Equal(f.TheFounders(), anna.Founders);
        Assert.Equal(new[] { f.Middle, f.DeadChild }, f.World.FamilyOf(f.Child).Siblings);           // eldest first, as born
    }

    /// <summary>
    /// A grandchild's page reaches up through a parent whose own parents were kept, and stops at one whose were not — absent, never
    /// guessed (§1.1); a founder's is their children and nothing above; an in-law's founders are none.
    /// </summary>
    [Fact]
    public void ItReachesAsFarUpAsParentsWereKept()
    {
        var f = new Lineage();
        FamilyOnThePage rose = f.World.FamilyOf(f.Grandchild);
        Assert.Null(rose.Partner);
        Assert.Empty(rose.PartnersParents);
        Assert.Equal(new[] { f.Child, f.Unrecorded }, rose.Parents);
        Assert.Equal(new[] { f.Elder, f.Partner }, rose.Grandparents);    // Edda's parents; Ivo's were not recorded
        Assert.Empty(rose.Siblings);
        Assert.Empty(rose.Children);
        Assert.Equal(f.TheFounders(), rose.Founders);

        FamilyOnThePage founder = f.World.FamilyOf(f.Founder);
        Assert.Empty(founder.Parents);
        Assert.Empty(founder.Founders);                                    // never the person themself
        Assert.Same(f.FoundersPartner, founder.Partner);
        Assert.Equal(new[] { f.Elder, f.Younger }, founder.Children.Select(c => c.Child));
        Assert.Equal(new[] { 3, 0 }, founder.Children.Select(c => c.Grandchildren));

        Assert.Empty(f.World.FamilyOf(f.Partner).Founders);                 // his parents were kept, and founded nothing
        Assert.Empty(f.World.FamilyOf(f.Unrecorded).Parents);
    }
}
