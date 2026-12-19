using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// The village tree (`chronicle.md §3.6`, calls 6–9, piece 5): the whole village as one house chart — lines for each founding couple,
/// band and relative by letter; each couple drawn once, under the older partner's parents, a stub under the other's; the older's
/// unrecorded parents passing it to the other's; a line with nobody alive for the foot; and an older save's paired generations as
/// pieces of their own, <i>parents not recorded</i>, each in its own row.
/// </summary>
public sealed class VillageTreeTests
{
    /// <summary>
    /// A founding valley with three lines posed into it, and an older save's leftovers:
    /// <list type="bullet">
    /// <item>a founding couple's three children (the youngest noted first): Anna, older, pairs with Bethan, a band's child — the couple
    /// under the founders, Bethan a stub under the band's couple; Cora pairs with Hale, older, who came at a letter — the couple under
    /// the founders all the same (his parents were not recorded), Hale a stub in his own line;</item>
    /// <item>a band of two that walked in (Aldo and Senna Weaver), Bethan their child; a second band, all dead;</item>
    /// <item>two born here, paired, whose parents were not kept (generation 2), their child under them; and one alone, generation 3.</item>
    /// </list>
    /// </summary>
    private sealed class Valley
    {
        private int _id;

        public Valley()
        {
            World = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink()).World;
            Founder = World.Villagers.First(v => v.Founder && v.PartnerId != 0);
            FoundersPartner = World.FindVillager(Founder.PartnerId)!;
            _id = World.Villagers.Max(v => v.Id) + 100;
            int perYear = World.Config.TicksPerYear;
            (int, int) founders = Pair(Founder, FoundersPartner);

            Aldo = Add("Aldo", "Weaver", -20L * perYear, arrived: 9UL * (ulong)perYear);
            Senna = Add("Senna", "Weaver", -18L * perYear, arrived: 9UL * (ulong)perYear);
            Paired(Aldo, Senna);
            Hale = Add("Hale", "Hale", 2L * perYear, arrived: 30UL * (ulong)perYear, letter: Founder.HouseholdId);
            Ghost1 = Add("Odo", "Thatch", -30L * perYear, arrived: 5UL * (ulong)perYear, alive: false);
            Ghost2 = Add("Una", "Thatch", -28L * perYear, arrived: 5UL * (ulong)perYear, alive: false);

            Cora = Add("Cora", Founder.Surname, 9L * perYear, parents: founders, generation: 2);      // the youngest, noted first
            Anna = Add("Anna", Founder.Surname, 5L * perYear, parents: founders, generation: 2);
            Will = Add("Will", Founder.Surname, 7L * perYear, parents: founders, generation: 2, alive: false);
            Bethan = Add("Bethan", "Weaver", 12L * perYear, parents: Pair(Aldo, Senna), generation: 2);
            Paired(Anna, Bethan);
            Paired(Cora, Hale);
            Grandchild = Add("Rose", Founder.Surname, 30L * perYear, parents: Pair(Anna, Bethan), generation: 3);

            Old1 = Add("Pell", "Baker", 3L * perYear, generation: 2);
            Old2 = Add("Mae", "Baker", 4L * perYear, generation: 2);
            Paired(Old1, Old2);
            OldChild = Add("Tam", "Baker", 25L * perYear, parents: Pair(Old1, Old2), generation: 3);
            Alone = Add("Lone", "Reed", 26L * perYear, generation: 3);
        }

        public SimWorld World { get; }

        public Villager Founder { get; }

        public Villager FoundersPartner { get; }

        public Villager Aldo { get; }

        public Villager Senna { get; }

        public Villager Hale { get; }

        public Villager Ghost1 { get; }

        public Villager Ghost2 { get; }

        public Villager Anna { get; }

        public Villager Cora { get; }

        public Villager Will { get; }

        public Villager Bethan { get; }

        public Villager Grandchild { get; }

        public Villager Old1 { get; }

        public Villager Old2 { get; }

        public Villager OldChild { get; }

        public Villager Alone { get; }

        private static (int, int) Pair(Villager a, Villager b) => (Math.Min(a.Id, b.Id), Math.Max(a.Id, b.Id));

        private static void Paired(Villager a, Villager b)
        {
            a.PartnerId = b.Id;
            b.PartnerId = a.Id;
        }

        private Villager Add(string name, string surname, long born, (int, int) parents = default, int generation = 1, ulong arrived = 0,
            int letter = 0, bool alive = true)
        {
            Villager anyone = World.Villagers[0];
            var v = new Villager
            {
                Id = ++_id, Name = name, Surname = surname, LifespanYears = 70, BirthTick = born, ParentIds = parents, Generation = generation,
                AgeYears = 20, LifeStage = LifeStage.Adult, HouseholdId = anyone.HouseholdId, Position = anyone.Position,
                Carried = World.NewStockpile(), Alive = alive, ArrivedAtTick = arrived, CameByLetterOf = letter,
            };
            World.Villagers.Add(v);
            World.NoteTheChild(v);
            return v;
        }
    }

    /// <summary>Every place on a line, depth first, stubs included.</summary>
    private static IEnumerable<TreePlace> Walk(IEnumerable<TreePlace> places)
    {
        foreach (TreePlace p in places)
        {
            yield return p;
            foreach (TreePlace below in Walk(p.Children))
            {
                yield return below;
            }
        }
    }

    private static TreePlace PlaceOf(List<TreeLine> tree, Villager v) =>
        tree.SelectMany(l => Walk(l.Heads)).Single(p => p.StubWith is null && (p.Person == v || p.Partner == v));

    private static TreeLine LineOf(List<TreeLine> tree, Villager v) =>
        tree.Single(l => Walk(l.Heads).Any(p => p.StubWith is null && (p.Person == v || p.Partner == v)));

    /// <summary>⭐ Everyone who has lived here is drawn in full exactly once — a couple once, never in both places (call 7).</summary>
    [Fact]
    public void EveryVillagerIsDrawnInFullOnce()
    {
        var valley = new Valley();
        List<TreeLine> tree = valley.World.TheVillageTree();
        List<int> drawn = tree.SelectMany(l => Walk(l.Heads)).Where(p => p.StubWith is null)
            .SelectMany(p => p.Partner is null ? new[] { p.Person.Id } : new[] { p.Person.Id, p.Partner.Id }).ToList();
        Assert.Equal(valley.World.Villagers.Select(v => v.Id).Order(), drawn.Order());
        Assert.Equal(valley.World.Villagers.Count, tree.Sum(l => l.People));
    }

    /// <summary>The lines: each founding couple, the band by its day, the relative by letter — each with its banner, in row 1.</summary>
    [Fact]
    public void TheCartTheBandAndTheLetterEachStartALine()
    {
        var valley = new Valley();
        List<TreeLine> tree = valley.World.TheVillageTree();
        TreeLine cart = LineOf(tree, valley.Founder);
        Assert.Equal(TreeLineKind.Cart, cart.Kind);
        Assert.Equal($"The {valley.Founder.Surname} line · with the cart, Year 1", cart.Banner);
        Assert.Equal(1, cart.Row);
        Assert.Same(PlaceOf(tree, valley.Founder), Assert.Single(cart.Heads));
        Assert.Equal(valley.World.Villagers.Count(v => v.Founder && v.PartnerId != 0) / 2 + valley.World.Villagers.Count(v => v.Founder && v.PartnerId == 0),
            tree.Count(l => l.Kind == TreeLineKind.Cart));

        TreeLine band = LineOf(tree, valley.Aldo);
        Assert.Equal(TreeLineKind.Band, band.Kind);
        Assert.Equal("The Weaver line · walked in, Year 10", band.Banner);
        Assert.Same(LineOf(tree, valley.Senna), band);                          // the band's couple, one place
        Assert.Same(PlaceOf(tree, valley.Aldo), PlaceOf(tree, valley.Senna));

        TreeLine letter = tree.Single(l => l.Kind == TreeLineKind.Letter);
        Assert.Equal("Hale Hale · came at a letter, Year 31", letter.Banner);
    }

    /// <summary>
    /// ⭐ Call 7: a couple once, under the older partner's parents — Anna under the founders, Bethan a stub under the Weavers' knot; and
    /// where the older's parents were not recorded (Hale came at a letter), under the younger's — Cora's — with Hale a stub in his line.
    /// </summary>
    [Fact]
    public void ACoupleIsDrawnOnceUnderTheOlderPartnersParentsAndAStubUnderTheOthers()
    {
        var valley = new Valley();
        List<TreeLine> tree = valley.World.TheVillageTree();
        TreePlace founders = PlaceOf(tree, valley.Founder);
        TreePlace annas = PlaceOf(tree, valley.Anna);
        Assert.Same(valley.Anna, annas.Person);
        Assert.Same(valley.Bethan, annas.Partner);
        Assert.Contains(annas, founders.Children);

        TreePlace weavers = PlaceOf(tree, valley.Aldo);
        TreePlace stub = Assert.Single(weavers.Children);
        Assert.Same(valley.Bethan, stub.Person);
        Assert.Same(valley.Anna, stub.StubWith);
        Assert.Empty(stub.Children);
        Assert.Equal($"→ with {FamilyWords.TheFamily(valley.Founder.Surname)}", SimWorld.WithTheFamily(stub.StubWith!));

        TreePlace coras = PlaceOf(tree, valley.Cora);
        Assert.Same(valley.Cora, coras.Person);                                  // Hale is older, but his parents were not recorded
        Assert.Same(valley.Hale, coras.Partner);
        Assert.Contains(coras, founders.Children);
        TreeLine letter = tree.Single(l => l.Kind == TreeLineKind.Letter);
        TreePlace hales = Assert.Single(letter.Heads);
        Assert.Same(valley.Hale, hales.Person);
        Assert.Same(valley.Cora, hales.StubWith);

        Assert.Equal(new[] { valley.Anna, valley.Will, valley.Cora }, founders.Children.Select(c => c.Person));   // eldest first
        Assert.Same(valley.Grandchild, Assert.Single(annas.Children).Person);
    }

    /// <summary>
    /// Call 9: an older save's paired generation — born here, their parents not kept — is a piece of its own in its own row, its child
    /// under it; one alone is another, in theirs; never guessed into a line. A line with nobody alive goes to the foot, after every
    /// living line, though it began before the band.
    /// </summary>
    [Fact]
    public void TheUnrecordedArePiecesInTheirRowsAndALineWithNobodyAliveGoesToTheFoot()
    {
        var valley = new Valley();
        List<TreeLine> tree = valley.World.TheVillageTree();
        TreeLine bakers = LineOf(tree, valley.Old1);
        Assert.Equal(TreeLineKind.NotRecorded, bakers.Kind);
        Assert.Equal("Baker · parents not recorded", bakers.Banner);
        Assert.Equal(2, bakers.Row);
        TreePlace couple = Assert.Single(bakers.Heads);
        Assert.Same(valley.Old2, couple.Partner);
        Assert.Same(valley.OldChild, Assert.Single(couple.Children).Person);

        TreeLine alone = LineOf(tree, valley.Alone);
        Assert.Equal(TreeLineKind.NotRecorded, alone.Kind);
        Assert.Equal(3, alone.Row);
        Assert.NotSame(bakers, alone);

        TreeLine ghosts = LineOf(tree, valley.Ghost1);
        Assert.False(ghosts.AnyoneAlive);
        Assert.Equal(2, ghosts.People);
        Assert.Same(tree[^1], ghosts);
        Assert.All(tree.Take(tree.Count - 1), l => Assert.True(l.AnyoneAlive));
        List<TreeLine> living = tree.Where(l => l.AnyoneAlive).ToList();
        Assert.Equal(living.OrderBy(l => l.Row), living);                                          // a row a generation, top first
        Assert.True(tree.IndexOf(LineOf(tree, valley.Founder)) < tree.IndexOf(LineOf(tree, valley.Aldo)));
    }
}
