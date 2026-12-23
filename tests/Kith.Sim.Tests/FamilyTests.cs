using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Widows and orphans (`specs/family.md §3`, Joe's picks 1A and 2A, D1372): the widowed pair again after a year's mourning, within
/// ten years of their age, in the house with family in it, children keeping their names; children left with no grown-up are taken in
/// by a grandparent, an aunt or uncle, a grown sibling, then the nearest couple with room — together, or the youngest first.
/// </summary>
public sealed class FamilyTests
{
    /// <summary>
    /// A fresh valley of six households — a founding couple each, all paired, so nobody is free but whom a test frees — every one
    /// given a roof three tiles apart along a row, so <i>nearest</i> has an answer; the clock at Year 11's turn.
    /// </summary>
    private sealed class Valley
    {
        private int _id;

        public Valley()
        {
            Sink = new InMemoryLogSink();
            Loop = SimFactory.CreatePhase0(VillageFixtures.Village with { StartingHouseholds = 6 }, Sink);
            World = Loop.World;
            Homes = World.Households.ToArray();
            Assert.Equal(6, Homes.Length);
            for (int h = 0; h < Homes.Length; h++)
            {
                Homes[h].HomePosition = Point.CentreOf(new GridPos(10 + (h * 3), 10));
            }

            _id = World.Villagers.Max(v => v.Id) + 100;
            World.Tick = Year * 10;
            foreach (Villager founder in World.Villagers)
            {
                Age(founder, 30);
            }

            Assert.DoesNotContain(World.Villagers, v => HouseholdSystem.IsSeekingAHome(v, World.Config));
        }

        public InMemoryLogSink Sink { get; }

        public SimLoop Loop { get; }

        public SimWorld World { get; }

        public Household[] Homes { get; }

        public ulong Year => (ulong)World.Config.TicksPerYear;

        public ulong Season => (ulong)World.Config.TicksPerSeason;

        public int Beds(int h) => World.HomeRowOf(Homes[h]).HouseCapacity;

        /// <summary>The founding couple of a household, the elder first.</summary>
        public (Villager Elder, Villager Younger) CoupleOf(int h)
        {
            Villager[] two = World.Villagers.Where(v => v.HouseholdId == Homes[h].Id && v.Founder).OrderBy(v => v.Id).ToArray();
            Assert.Equal(2, two.Length);
            Villager elder = HouseholdSystem.TheElderOf(two[0], two[1]);
            return (elder, ReferenceEquals(elder, two[0]) ? two[1] : two[0]);
        }

        public Villager Add(string name, int h, int age, (int, int) parents = default)
        {
            Villager founder = World.Villagers.First(v => v.HouseholdId == Homes[h].Id);
            var v = new Villager
            {
                Id = ++_id,
                Name = name,
                Surname = Homes[h].Surname,
                LifespanYears = 90,
                ParentIds = parents,
                HouseholdId = Homes[h].Id,
                Position = founder.Position,
                Carried = World.NewStockpile(),
                Alive = true,
                BirthTick = (long)World.Tick - (age * (long)Year),
            };
            Age(v, age);
            World.Villagers.Add(v);
            Homes[h].AddMember(v.Id);
            World.NoteTheChild(v); // the children-of index, kept where a birth is (`chronicle.md §5.1`)
            return v;
        }

        /// <summary>Their age in years — the founders' birth ticks stay as founded, so who is the elder is <c>TheElderOf</c>'s.</summary>
        public void Age(Villager v, int years)
        {
            v.AgeYears = years;
            v.LifeStage = years < World.Config.AdultAge ? LifeStage.Child : LifeStage.Adult;
        }

        public void Dies(Villager v, ulong at)
        {
            v.Alive = false;
            v.DiedAtTick = at;
            v.CauseOfDeath = CauseOfDeath.OldAge;
        }

        /// <summary>Two widowed founders in two households, their partners dead at <paramref name="died"/>.</summary>
        public (Villager A, Villager B) TwoWidowed(ulong died, int ageA = 40, int ageB = 44)
        {
            (Villager a, Villager a2) = CoupleOf(0);
            (Villager b, Villager b2) = CoupleOf(1);
            Dies(a2, died);
            Dies(b2, died);
            Age(a, ageA);
            Age(b, ageB);
            return (a, b);
        }

        /// <summary>Children to fill a house's beds — children, so nobody added is free to pair.</summary>
        public void Fills(int h, int leaving = 0)
        {
            while (World.LivingMembersOf(Homes[h]) < Beds(h) - leaving)
            {
                Add("Lodge", h, 5);
            }
        }

        /// <summary>
        /// Household 5's founders long dead, so a couple pairing for the first time has a house to take (`FindAnEmptyHome`) — a fresh
        /// valley has no land painted for houses, and without one their pairing waits on it (KinBarTests' pose).
        /// </summary>
        public void EmptiesTheLastHouse()
        {
            foreach (Villager gone in World.Villagers.Where(v => v.HouseholdId == Homes[5].Id).ToList())
            {
                Dies(gone, 0);
            }
        }

        public bool Said(string text) => Sink.Entries.Any(e => e.Message.Contains(text, StringComparison.Ordinal));
    }

    // ---------------------------------------------------------------
    //  A second marriage (§3.1)
    // ---------------------------------------------------------------

    /// <summary>⭐ Not before a year's mourning: three seasons after the deaths nobody pairs; at the first turn past four, they do.</summary>
    [Fact]
    public void TheWidowedPairAgainAfterAYearsMourningAndNotBefore()
    {
        var f = new Valley();
        ulong died = f.World.Tick - (3 * f.Season);
        (Villager a, Villager b) = f.TwoWidowed(died);
        int aWas = a.PartnerId, bWas = b.PartnerId;

        Assert.False(HouseholdSystem.MayPairAgain(f.World, a, f.World.Config));
        Assert.StartsWith("Widowed in ", f.World.PartnerNoteFor(a), StringComparison.Ordinal);
        Assert.EndsWith("— may pair again from Spring, Year 12.", f.World.PartnerNoteFor(a), StringComparison.Ordinal);
        HouseholdSystem.FormNewHouseholds(f.World, f.World.Config);
        Assert.Equal(aWas, a.PartnerId);
        Assert.Equal(bWas, b.PartnerId);

        f.World.Tick += f.Year; // Year 12's turn: four seasons and more since
        Assert.True(HouseholdSystem.MayPairAgain(f.World, a, f.World.Config));
        HouseholdSystem.FormNewHouseholds(f.World, f.World.Config);
        Assert.Equal(b.Id, a.PartnerId);
        Assert.Equal(a.Id, b.PartnerId);
        Assert.Equal(new[] { new FormerPartner(aWas, 0) }, a.FormerPartners);
        Assert.Equal(new[] { new FormerPartner(bWas, 0) }, b.FormerPartners);
        Assert.Equal(f.World.Tick, a.PairedAtTick);
        Assert.Null(f.World.PartnerNoteFor(a)); // paired: no mourning to say

        // Neither had family at home: the elder's house (D467), and the other takes its name.
        Villager elder = HouseholdSystem.TheElderOf(a, b), other = ReferenceEquals(elder, a) ? b : a;
        Household kept = f.World.HouseholdOf(elder);
        Assert.Equal(kept.Id, other.HouseholdId);
        Assert.Equal(kept.Surname, other.Surname);
        Assert.Equal(1, f.Homes.Count(h => f.World.LivingMembersOf(h) == 0)); // the house left stands empty for the next couple
        Assert.True(f.Said("both widowed, paired"));
    }

    /// <summary>⭐ Within ten years of their age, and not a year more; first pairings keep no age rule.</summary>
    [Fact]
    public void OnlyWithinTheAgeGap()
    {
        var f = new Valley();
        (Villager a, Villager b) = f.TwoWidowed(f.World.Tick - (5 * f.Season), ageA: 57, ageB: 57 - f.World.Config.RemarryAgeGapYears - 1);
        HouseholdSystem.FormNewHouseholds(f.World, f.World.Config);
        Assert.Empty(a.FormerPartners);
        Assert.Empty(b.FormerPartners);

        f.Age(b, 57 - f.World.Config.RemarryAgeGapYears);
        HouseholdSystem.FormNewHouseholds(f.World, f.World.Config);
        Assert.Equal(b.Id, a.PartnerId);
    }

    /// <summary>⭐ The one with children at home keeps the house, though the younger; the other moves in and takes its name.</summary>
    [Fact]
    public void TheHouseWithChildrenIsKept()
    {
        var f = new Valley();
        (Villager a, Villager b) = f.TwoWidowed(f.World.Tick - (5 * f.Season), ageA: 40, ageB: 44);
        Villager elder = HouseholdSystem.TheElderOf(a, b), younger = ReferenceEquals(elder, a) ? b : a;
        Household youngers = f.World.HouseholdOf(younger);
        Villager child = f.Add("Tam", Array.IndexOf(f.Homes, youngers), 8, (younger.Id, younger.PartnerId));
        string named = child.Surname;
        HouseholdSystem.FormNewHouseholds(f.World, f.World.Config);

        Assert.Equal(younger.Id, elder.PartnerId);
        Assert.Equal(youngers.Id, elder.HouseholdId); // the elder moved to the younger's house: it has a child in it
        Assert.Equal(youngers.Surname, elder.Surname);
        Assert.Equal(youngers.Id, child.HouseholdId);
        Assert.Equal(named, child.Surname);
    }

    /// <summary>⭐ Both with family: the elder's house, and the other's children come with them keeping the name they were born to.</summary>
    [Fact]
    public void BothWithChildrenTheEldersHouseAndTheChildrenKeepTheirNames()
    {
        var f = new Valley();
        (Villager a, Villager b) = f.TwoWidowed(f.World.Tick - (5 * f.Season), ageA: 40, ageB: 44);
        Villager elder = HouseholdSystem.TheElderOf(a, b), other = ReferenceEquals(elder, a) ? b : a;
        int eldersAt = Array.IndexOf(f.Homes, f.World.HouseholdOf(elder)), othersAt = Array.IndexOf(f.Homes, f.World.HouseholdOf(other));
        Villager theirs = f.Add("Wren", eldersAt, 6, (elder.Id, elder.PartnerId));
        f.Add("Tam", othersAt, 8, (other.Id, other.PartnerId));
        Villager stepchild = f.Add("Rook", othersAt, 9, (other.Id, other.PartnerId));
        f.Homes[othersAt].BecomeTheFamilyOf("Thatcher");
        foreach (Villager v in f.World.Villagers.Where(v => v.HouseholdId == f.Homes[othersAt].Id))
        {
            v.Surname = "Thatcher";
        }

        HouseholdSystem.FormNewHouseholds(f.World, f.World.Config);

        Assert.Equal(elder.Id, other.PartnerId);
        Assert.Equal(f.Homes[eldersAt].Id, other.HouseholdId);
        Assert.Equal(f.Homes[eldersAt].Id, stepchild.HouseholdId);
        Assert.Equal("Thatcher", stepchild.Surname); // a stepchild is not renamed
        Assert.Equal(f.Homes[eldersAt].Surname, other.Surname); // the partner takes the house's name
        Assert.Equal(f.Homes[eldersAt].Id, theirs.HouseholdId);
        Assert.Equal(0, f.World.LivingMembersOf(f.Homes[othersAt]));
        Assert.True(f.Said("with Tam Thatcher and Rook Thatcher"));
    }

    /// <summary>⭐ No bed for all of them: they do not pair this year, and nothing moves.</summary>
    [Fact]
    public void NoRoomForAllOfThemNoPairing()
    {
        var f = new Valley();
        (Villager a, Villager b) = f.TwoWidowed(f.World.Tick - (5 * f.Season), ageA: 40, ageB: 44);
        Villager elder = HouseholdSystem.TheElderOf(a, b), other = ReferenceEquals(elder, a) ? b : a;
        int eldersAt = Array.IndexOf(f.Homes, f.World.HouseholdOf(elder)), othersAt = Array.IndexOf(f.Homes, f.World.HouseholdOf(other));
        f.Add("Tam", othersAt, 8, (other.Id, other.PartnerId));
        f.Add("Wren", eldersAt, 6, (elder.Id, elder.PartnerId));
        f.Fills(eldersAt, leaving: 1); // a bed for the partner, none for their child
        int home = other.HouseholdId;
        HouseholdSystem.FormNewHouseholds(f.World, f.World.Config);

        Assert.Empty(other.FormerPartners);
        Assert.Equal(home, other.HouseholdId);

        Villager filler = f.World.Villagers.Last(v => v.HouseholdId == f.Homes[eldersAt].Id && v.Name == "Lodge" && v.Alive);
        f.Dies(filler, f.World.Tick); // now a bed for each
        HouseholdSystem.FormNewHouseholds(f.World, f.World.Config);
        Assert.Equal(elder.Id, other.PartnerId); // the pose bites: with a bed for each, they pair
    }

    /// <summary>
    /// ⭐ First pairings first: two young seekers pair with each other as they always did, so the widow gets nobody; with one young
    /// seeker free, the widow and they pair, and the young one moves into the widow's house with a share of their family's larder.
    /// </summary>
    [Fact]
    public void FirstPairingsFirstThenTheNeverPairedMoveInWithTheWidowed()
    {
        var f = new Valley();
        (Villager w, Villager w2) = f.CoupleOf(2);
        f.Dies(w2, f.World.Tick - (5 * f.Season));
        f.Age(w, 26);
        f.EmptiesTheLastHouse();
        Villager young = f.Add("Ash", 3, 22);
        Villager other = f.Add("Bly", 4, 21);
        HouseholdSystem.FormNewHouseholds(f.World, f.World.Config);
        Assert.Equal(other.Id, young.PartnerId);
        Assert.Equal(w2.Id, w.PartnerId);

        var g = new Valley();
        (w, w2) = g.CoupleOf(2);
        g.Dies(w2, g.World.Tick - (5 * g.Season));
        g.Age(w, 26);
        young = g.Add("Ash", 3, 22);
        HouseholdSystem.FormNewHouseholds(g.World, g.World.Config);
        Assert.Equal(young.Id, w.PartnerId);
        Assert.Equal(g.Homes[2].Id, young.HouseholdId);
        Assert.Equal(g.Homes[2].Surname, young.Surname);
        Assert.Empty(young.FormerPartners);
        Assert.Equal(2, g.World.LivingMembersOf(g.Homes[3])); // their parents' house keeps their parents
        Assert.True(g.Said("widowed, paired with"));
    }

    /// <summary>⭐ Never kin, never their own child, never their own household.</summary>
    [Fact]
    public void NeverKinNorTheirOwnChild()
    {
        var f = new Valley();
        (Villager a, Villager b) = f.TwoWidowed(f.World.Tick - (5 * f.Season), ageA: 40, ageB: 44);
        f.Dies(b, f.World.Tick - (6 * f.Season));
        Villager son = f.Add("Tam", 3, 35, (a.Id, a.PartnerId));
        Assert.False(HouseholdSystem.MayPairWith(f.World, a, son, f.World.Config));
        son.ParentIds = (0, 0);
        Assert.True(HouseholdSystem.MayPairWith(f.World, a, son, f.World.Config)); // the pose bites: unrelated, they may
    }

    /// <summary>⭐ The page says every partner in order, and the widow's mourning while it lasts.</summary>
    [Fact]
    public void ThePageListsBothPartners()
    {
        var f = new Valley();
        (Villager a, Villager b) = f.TwoWidowed(f.World.Tick - (5 * f.Season));
        Villager first = f.World.FindVillager(a.PartnerId)!;
        HouseholdSystem.FormNewHouseholds(f.World, f.World.Config);
        string life = string.Join("\n", f.World.LifeOf(a));
        int died = SimClock.FromTick(first.DiedAtTick!.Value, f.World.Config).Year;
        Assert.Contains($"Paired with {first.FullName}, widowed in Year {died}; paired with {b.FullName} in Year 11.", life, StringComparison.Ordinal);

        var g = new Valley();
        (Villager c, _) = g.TwoWidowed(g.World.Tick - (2 * g.Season));
        Assert.Contains(". Widowed in ", string.Join("\n", g.World.LifeOf(c)), StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------
    //  Orphans taken in (§3.2)
    // ---------------------------------------------------------------

    /// <summary>
    /// A family to orphan, in household 0: parents (whose own parents are a grandparent in household 1, a dead one, and their child
    /// the aunt in household 2), two children of 8 and 5, and a grown sibling of 19 in household 3.
    /// </summary>
    private sealed class Orphans
    {
        public Orphans()
        {
            V = new Valley();
            (Mother, Father) = V.CoupleOf(0);
            (Villager gran, Villager gone) = V.CoupleOf(1);
            Grandparent = gran;
            V.Age(Grandparent, 62);
            V.Dies(gone, V.World.Tick - V.Year);
            Mother.ParentIds = (Grandparent.Id, gone.Id);
            V.World.NoteTheChild(Mother);
            Aunt = V.Add("Ida", 2, 35, (Grandparent.Id, gone.Id));
            Elder = V.Add("Tom", 0, 8, (Mother.Id, Father.Id));
            Younger = V.Add("Rose", 0, 5, (Mother.Id, Father.Id));
            Sibling = V.Add("Will", 3, 19, (Mother.Id, Father.Id));
            Food = V.Homes[0].Stockpile.Receive(Goods.Produce, 30);
        }

        public Valley V { get; }

        public Villager Mother { get; }

        public Villager Father { get; }

        public Villager Grandparent { get; }

        public Villager Aunt { get; }

        public Villager Elder { get; }

        public Villager Younger { get; }

        public Villager Sibling { get; }

        public int Food { get; }

        public void TheParentsDie()
        {
            V.Dies(Mother, V.World.Tick);
            V.Dies(Father, V.World.Tick);
            HouseholdSystem.TakeInTheOrphans(V.World, V.World.Config);
        }
    }

    /// <summary>⭐ A grandparent first: both children, together, keeping their name, with their larder; a line on their page.</summary>
    [Fact]
    public void OrphansGoToAGrandparentFirst()
    {
        var o = new Orphans();
        int gransFood = o.V.World.FoodIn(o.V.Homes[1].Stockpile);
        string name = o.Elder.Surname;
        HouseholdSystem.TakeInTheOrphans(o.V.World, o.V.World.Config);
        Assert.Equal(o.V.Homes[0].Id, o.Elder.HouseholdId); // the pose bites: with their parents alive, nobody moves

        o.TheParentsDie();
        Assert.Equal(o.Grandparent.HouseholdId, o.Elder.HouseholdId);
        Assert.Equal(o.Grandparent.HouseholdId, o.Younger.HouseholdId);
        Assert.Equal(name, o.Elder.Surname);
        Assert.Equal(o.Grandparent.Id, o.Elder.WentToLiveWith);
        Assert.Equal(o.V.World.Tick, o.Elder.WentToLiveAtTick);
        Assert.Equal(0, o.V.World.FoodIn(o.V.Homes[0].Stockpile));
        Assert.Equal(gransFood + o.Food, o.V.World.FoodIn(o.V.Homes[1].Stockpile));
        string said = $"Went to live with {o.Grandparent.FullName}, their grandparent, in {o.V.World.Clock.SeasonAndYear()}.";
        Assert.Equal(said, o.V.World.TakenInNote(o.Elder));
        Assert.Contains(said, o.V.World.LifeOf(o.Younger));
        Assert.Equal(said, o.V.World.PartnerNoteFor(o.Younger));
        Assert.True(o.V.Said($"{o.Elder.FullName} and {o.Younger.FullName} went to live with their grandparent {o.Grandparent.FullName}"));
        Assert.True(o.V.Said("after both their parents died"));
    }

    /// <summary>⭐ Then an aunt or uncle, then a grown sibling, then the nearest couple — each only when the one before cannot.</summary>
    [Fact]
    public void ThenAnAuntThenAGrownSiblingThenTheNearestCouple()
    {
        var o = new Orphans();
        o.V.Dies(o.Grandparent, o.V.World.Tick);
        o.TheParentsDie();
        Assert.Equal(o.Aunt.HouseholdId, o.Elder.HouseholdId);
        Assert.Equal("their parent's sibling", o.V.World.TakenInNote(o.Elder)!.Split(", ")[1]);

        o = new Orphans();
        o.V.Dies(o.Grandparent, o.V.World.Tick);
        o.V.Dies(o.Aunt, o.V.World.Tick);
        o.TheParentsDie();
        Assert.Equal(o.Sibling.HouseholdId, o.Elder.HouseholdId);
        Assert.Contains("their sibling", o.V.World.TakenInNote(o.Elder), StringComparison.Ordinal);

        o = new Orphans();
        o.V.Dies(o.Grandparent, o.V.World.Tick);
        o.V.Dies(o.Aunt, o.V.World.Tick);
        o.V.Dies(o.Sibling, o.V.World.Tick);
        o.TheParentsDie();
        Assert.Equal(o.V.Homes[2].Id, o.Elder.HouseholdId); // the nearest couple: household 1 has none left, 2 its founders, 6 tiles off
        Assert.Contains("a neighbour", o.V.World.TakenInNote(o.Younger), StringComparison.Ordinal);
    }

    /// <summary>⭐ A house with a bed for only one is passed over while another can take both: siblings together.</summary>
    [Fact]
    public void SiblingsStayTogether()
    {
        var o = new Orphans();
        o.V.Fills(1, leaving: 1);
        o.TheParentsDie();
        Assert.Equal(o.Aunt.HouseholdId, o.Elder.HouseholdId);
        Assert.Equal(o.Aunt.HouseholdId, o.Younger.HouseholdId);
    }

    /// <summary>
    /// ⭐ No house can take both: the youngest goes first, to the first with a bed; the elder, with nowhere, stays — and their card and
    /// page say so, and the log said it once, on the day.
    /// </summary>
    [Fact]
    public void SplitOnlyWhenNoHouseTakesBothTheYoungestFirst()
    {
        var o = new Orphans();
        o.V.Fills(1, leaving: 1);
        for (int h = 2; h < 6; h++)
        {
            o.V.Fills(h);
        }

        o.TheParentsDie();
        Assert.Equal(o.Grandparent.HouseholdId, o.Younger.HouseholdId);
        Assert.Equal(o.V.Homes[0].Id, o.Elder.HouseholdId);
        Assert.Equal(o.Food, o.V.World.FoodIn(o.V.Homes[0].Stockpile)); // the larder stays with the child left in the house
        string alone = "No grown-up is left at home, and no house in the valley has room to take them in.";
        Assert.Equal(alone, o.V.World.AloneAtHome(o.Elder));
        Assert.Equal(alone, o.V.World.PartnerNoteFor(o.Elder));
        Assert.Contains(alone, o.V.World.LifeOf(o.Elder));

        var all = new Orphans();
        for (int h = 1; h < 6; h++)
        {
            all.V.Fills(h);
        }

        all.TheParentsDie();
        Assert.Equal(all.V.Homes[0].Id, all.Younger.HouseholdId);
        Assert.Equal(1, all.V.Sink.Entries.Count(e => e.Message.Contains("left alone in the", StringComparison.Ordinal)));
        all.V.World.Tick += (ulong)all.V.World.Config.TicksPerDay * 2;
        HouseholdSystem.TakeInTheOrphans(all.V.World, all.V.World.Config);
        Assert.Equal(1, all.V.Sink.Entries.Count(e => e.Message.Contains("left alone in the", StringComparison.Ordinal))); // once
    }

    /// <summary>A child of twelve already keeps a house (§3.2): nobody of adult age alive is the only test.</summary>
    [Fact]
    public void ATwelveYearOldKeepsTheHouse()
    {
        var o = new Orphans();
        o.V.Age(o.Elder, o.V.World.Config.AdultAge);
        o.TheParentsDie();
        Assert.Equal(o.V.Homes[0].Id, o.Younger.HouseholdId);
    }

    // ---------------------------------------------------------------
    //  Saved, hashed (§8)
    // ---------------------------------------------------------------

    /// <summary>⭐ Saved and loaded both; the former partners hashed (the grave reads them), the new home's line not.</summary>
    [Fact]
    public void FormerPartnersAreSavedAndHashedAndTheNewHomeSavedOnly()
    {
        var f = new Valley();
        Villager v = f.World.Villagers[0];
        ulong before = StateHash.Compute(f.World);
        v.WentToLiveWith = f.World.Villagers[1].Id;
        v.WentToLiveAtTick = 12_345;
        Assert.Equal(before, StateHash.Compute(f.World));
        v.FormerPartners.Add(new FormerPartner(f.World.Villagers[2].Id, 7));
        Assert.NotEqual(before, StateHash.Compute(f.World));

        SimWorld again = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(f.Loop, "t", "t", "t")))!.AsObject(), f.World.Config, null).World;
        Villager loaded = again.FindVillager(v.Id)!;
        Assert.Equal(v.FormerPartners, loaded.FormerPartners);
        Assert.Equal(v.WentToLiveWith, loaded.WentToLiveWith);
        Assert.Equal(12_345UL, loaded.WentToLiveAtTick);
        Assert.Equal(StateHash.Compute(f.World), StateHash.Compute(again));
    }
}
