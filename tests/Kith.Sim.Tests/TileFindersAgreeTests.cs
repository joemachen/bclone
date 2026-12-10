using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐⭐ Every way of asking <em>"what is on this tile?"</em> gives the same answer (D326, D328).
/// </summary>
/// <remarks>
/// <para>
/// <b>⛔⛔ THE HALF-CONVERTED LOOKUP HAS NOW HAPPENED THREE TIMES.</b> <c>SomethingStandsAt</c>,
/// then <c>FacingOfWhatStandsAt</c>, then twelve sibling methods — and D326's fix reached only
/// two of them. <b>Ten callers were still walking their own collections when free placement was
/// scoped</b>, three of them comparing <c>Position ==</c>.
/// </para>
/// <para>
/// ⚠️ <b>AND THE HONEST TALLY: THREE OF FIVE RED CHECKS BIT, TWO SCORED ZERO.</b> The two that
/// scored zero were the <em>workplace</em> arms of naming, demolition and moving — unreachable,
/// because the only multi-tile building in the game is a <b>store</b> and <c>StoreAt</c> is asked
/// first. **A guard cannot be blamed for a shape the content cannot make.** See
/// <see cref="ATurnedLonghouseSiteIsFoundOnEveryTileItReserves"/> for the one place the game does
/// produce a multi-tile workplace, and what it does catch.
/// </para>
/// <para>
/// ⭐ <b>The guard is the shape, not the list.</b> A test that names the methods it knows about
/// cannot catch the method nobody thought of — so this poses a <b>turned three-tile building</b>
/// and requires every entry point to agree about all three of its tiles. **The anchor is the tile
/// a broken finder still gets right**, which is exactly why the middle one is not enough on its
/// own: D326's bug was that the first and third tiles were invisible.
/// </para>
/// </remarks>
public sealed class TileFindersAgreeTests
{
    private readonly ITestOutputHelper _output;

    public TileFindersAgreeTests(ITestOutputHelper output) => _output = output;

    private static SimWorld World() =>
        SimFactory.CreatePhase0(BuildFixtures.WithTheOldLonghouseStore(VillageFixtures.Village), new InMemoryLogSink()).World;

    /// <summary>
    /// ⭐⭐ Every tile of a turned longhouse answers the same way to every question.
    /// </summary>
    /// <remarks>
    /// The store is a <see cref="BuildingKind.Longhouse"/> because it is the only building in the
    /// game that is not one tile — and a 1×1 covers its own tile at every one of 65,536 angles, so
    /// **a village of one-tile buildings cannot tell a working finder from a broken one.**
    /// </remarks>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void EveryTileOfATurnedBuildingAnswersEveryQuestionTheSameWay(int quarters)
    {
        SimWorld world = World();
        GridPos anchor = SomewhereALonghouseFits(world);
        Angle turned = Angle.FromTurnFraction(quarters, 4);

        Assert.True(world.Mark(BuildingKind.Longhouse, anchor, turned).Allowed);

        Workplace site = world.Workplaces.Single(
            w => w.Construction?.Kind == BuildingKind.Longhouse);
        world.Complete(site);

        StoreBuilding raised = TheLonghouse(world);
        System.Collections.Generic.List<GridPos> covered = raised.Footprint.CoveredTiles();

        _output.WriteLine(
            $"a longhouse at {anchor} turned {turned} covers "
            + string.Join(", ", covered));

        Assert.Equal(3, covered.Count);

        foreach (GridPos tile in covered)
        {
            Assert.True(world.SomethingStandsAt(tile), $"{tile}: nothing stands there");
            Assert.NotNull(world.StoreAt(tile));
            Assert.NotNull(world.WhatStandsAt(tile));
            Assert.NotEqual("it", world.NameOnTheTile(tile));
            Assert.Equal(turned, world.FacingOfWhatStandsAt(tile));
            Assert.Equal(Shelter.Roof, world.ShelterAt(tile));

            // It stands: it is neither a site being raised nor one coming down.
            Assert.Null(world.SiteAt(tile));
            Assert.Null(world.DemolitionSiteAt(tile));

            // ⛔ And nothing may be raised on any tile of it — the check that made D321's
            // longhouse buildable-over on two of its three tiles.
            Assert.False(
                world.CanBuildAt(BuildingKind.Granary, tile).Allowed,
                $"{tile}: a granary was allowed on ground a longhouse stands on");
        }
    }

    /// <summary>
    /// ⛔⛔ A longhouse is marked for demolition from any of its tiles — <b>D326's own bug</b>.
    /// </summary>
    /// <remarks>
    /// Joe: *"to select the building i have to choose the middle 'tile' — the 1st and 3rd tiles
    /// aren't selectable"*. <c>MarkDemolition</c> asks <c>FacingOfWhatStandsAt</c> and then
    /// <c>NameOfWhatStandsAt</c>, and **the two disagreed**: it measured a building's angle and
    /// then said there was nothing there to pull down. This is that sentence, guarded.
    /// </remarks>
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void ALonghouseIsPulledDownFromAnyTileOfIt(int whichTile)
    {
        SimWorld world = World();
        GridPos anchor = SomewhereALonghouseFits(world);

        Assert.True(world.Mark(BuildingKind.Longhouse, anchor).Allowed);
        world.Complete(world.Workplaces.Single(w => w.Construction?.Kind == BuildingKind.Longhouse));

        GridPos tile = TheLonghouse(world).Footprint.CoveredTiles()[whichTile];
        PlacementVerdict asked = world.MarkDemolition(tile);

        _output.WriteLine($"asked to pull down from {tile}: {asked.Allowed} — {asked.Reason}");

        Assert.True(asked.Allowed, asked.Reason);
        Assert.NotNull(world.DemolitionSiteAt(tile));
    }

    /// <summary>
    /// ⭐⭐ A longhouse SITE is the only multi-tile <b>workplace</b> the game can produce.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>AND THAT IS WHY THREE OF THIS SLICE'S RED CHECKS SCORED ZERO.</b> Every finished
    /// multi-tile building in this game is a <see cref="StoreBuilding"/> — the longhouse is a
    /// storehouse (D321) — and <c>StoreAt</c> is footprint-aware and is asked <em>first</em>. So
    /// restoring <c>Position ==</c> to the <b>workplace</b> arms of <c>NameOfWhatStandsAt</c>,
    /// <c>PullDownWhatStandsAt</c> and <c>MoveWhatStandsAt</c> leaves every guard green: **those
    /// arms are unreachable for the only shape that could tell them apart.**
    /// </para>
    /// <para>
    /// ⭐ <b>A construction site is the exception, and it is a real one.</b> <c>RaiseSiteFor</c>
    /// gives the site its extent from the row, so a marked longhouse genuinely is a three-tile
    /// <see cref="Workplace"/> standing in a real valley — and the finders that do not filter out
    /// sites can therefore be told apart. *That is the fixture where the two differ (D218), found
    /// rather than built.*
    /// </para>
    /// </remarks>
    [Fact]
    public void ATurnedLonghouseSiteIsFoundOnEveryTileItReserves()
    {
        SimWorld world = World();
        GridPos anchor = SomewhereALonghouseFits(world);
        Angle turned = Angle.FromTurnFraction(1, 4);

        Assert.True(world.Mark(BuildingKind.Longhouse, anchor, turned).Allowed);

        Workplace site = world.Workplaces.Single(
            w => w.Construction?.Kind == BuildingKind.Longhouse);

        _output.WriteLine($"the site is {site.ExtentWidth}x{site.ExtentHeight} facing {site.Facing}");
        Assert.Equal(3, site.ExtentWidth);

        foreach (GridPos tile in site.Footprint.CoveredTiles())
        {
            Assert.True(world.SomethingStandsAt(tile), $"{tile}: the site reserves nothing there");
            Assert.NotNull(world.SiteAt(tile));
            Assert.Equal(site.Id, world.WorkplaceCovering(tile)?.Id);
            Assert.Equal(turned, world.FacingOfWhatStandsAt(tile));

            // ⛔ Nothing may be marked on ground a site has already reserved.
            Assert.False(
                world.CanBuildAt(BuildingKind.Granary, tile).Allowed,
                $"{tile}: a granary was allowed on ground a longhouse site reserves");
        }
    }

    /// <summary>
    /// ⛔ A turned longhouse can be MOVED from any of its tiles, not only its anchor.
    /// </summary>
    /// <remarks>
    /// <b><c>MoveWhatStandsAt</c> matched on <c>Position ==</c> for libraries, the town hall and
    /// workplaces</b> — so this is the guard that reddens the day somebody restores an exact
    /// comparison, and the reason it matters is that <see cref="Point"/> makes that comparison a
    /// test of sixty-four bits of fraction.
    /// </remarks>
    [Fact]
    public void ABuildingIsMovedFromAnyTileItStandsOn()
    {
        SimWorld world = World();
        GridPos anchor = SomewhereALonghouseFits(world);

        Assert.True(world.Mark(BuildingKind.Longhouse, anchor).Allowed);
        world.Complete(world.Workplaces.Single(w => w.Construction?.Kind == BuildingKind.Longhouse));

        StoreBuilding raised = TheLonghouse(world);
        GridPos farEnd = raised.Footprint.CoveredTiles()[^1];
        Assert.NotEqual(anchor, farEnd);

        var somewhereElse = new GridPos(anchor.X, anchor.Y + 4);
        PlacementVerdict asked = world.MarkRelocation(farEnd, somewhereElse);

        _output.WriteLine($"asked to move from the far end {farEnd}: {asked.Allowed}");
        Assert.True(asked.Allowed, asked.Reason);
    }

    /// <summary>
    /// ⭐ A moved building arrives facing the way it left (D325's rule, one door down — D328).
    /// </summary>
    [Fact]
    public void AMovedBuildingKeepsTheAngleItWasTurnedTo()
    {
        SimWorld world = World();
        GridPos anchor = SomewhereALonghouseFits(world);
        Angle turned = Angle.FromTurnFraction(1, 4);

        Assert.True(world.Mark(BuildingKind.Longhouse, anchor, turned).Allowed);
        world.Complete(world.Workplaces.Single(w => w.Construction?.Kind == BuildingKind.Longhouse));

        var somewhereElse = new GridPos(anchor.X + 6, anchor.Y);
        Assert.True(world.MarkRelocation(anchor, somewhereElse).Allowed, "the move was refused");

        Workplace moving = world.Workplaces.Single(w => w.Construction?.MovingFrom is not null);

        _output.WriteLine($"the site it will move into faces {moving.Facing}, from {turned}");

        Assert.Equal(turned, moving.Facing);
        Assert.Equal(turned, moving.Construction!.Facing);
    }

    /// <summary>
    /// ⛔ The verdict and the ghost are answers about the same shape (D328).
    /// </summary>
    /// <remarks>
    /// <c>CanBuildAt</c> took no <see cref="Angle"/> while <c>Mark</c>, <c>FootprintOf</c> and the
    /// ghost all carried one, so a turned longhouse was validated unturned. **Posed against a
    /// position where the two genuinely differ** — a spot where the building fits one way round
    /// and not the other — because a pose where every angle fits proves nothing (D7).
    /// </remarks>
    [Fact]
    public void TheVerdictIsAboutTheBuildingAtTheAngleItWillStand()
    {
        SimWorld world = World();
        GridPos anchor = SomewhereALonghouseFits(world);
        Angle turned = Angle.FromTurnFraction(1, 4);

        // Put something in the way of the TURNED building's far end, which the unturned one
        // never reaches. The anchor itself stays clear, so only the facing decides the answer.
        var inTheWay = new GridPos(anchor.X, anchor.Y + 1);
        // A stockpile: one tile, raised at once (D382 — the granary this posed is 2×2 now).
        Assert.True(world.Mark(BuildingKind.Pile, inTheWay).Allowed, "nothing was put in the way");

        bool flat = world.CanBuildAt(BuildingKind.Longhouse, anchor).Allowed;
        bool onItsSide = world.CanBuildAt(BuildingKind.Longhouse, anchor, facing: turned).Allowed;

        _output.WriteLine($"unturned: {flat}, turned a quarter: {onItsSide}");

        Assert.True(flat, "the unturned building should still fit");
        Assert.False(onItsSide, "the turned building reaches into the granary and was allowed");
    }

    /// <summary>The longhouse that now stands — found by its extent, which is what makes it one.</summary>
    /// <summary>
    /// ⛔⛔ Every kind of building can be clicked on AND outlined — <b>the guard on
    /// the shared list of the five collections</b> (D339, widened D341).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>SomethingStandsAt</c>, <c>SomethingOverlaps</c> and <c>StandingShapes</c> walk the five
    /// kinds of thing that can stand on ground, and <c>SomethingStandsAt</c>'s own comment is a
    /// warning about exactly this: *"a new kind of building is a new line here or it can be built
    /// on top of."* **This class exists because that went wrong three times already.** ⭐ D341
    /// folded two of the four lists into one — <c>WhatStandsUnder</c> and <c>FootprintOn</c>
    /// now read <c>StandingShapes</c> — and **this asks both of them about every kind**, so
    /// the consolidation cannot quietly lose an arm.
    /// </para>
    /// <para>
    /// ⭐ <b>It asks each building about its OWN origin</b>, which is the one point every
    /// rectangle contains at every facing — so a kind that is missing from
    /// <c>WhatStandsUnder</c> cannot hide behind geometry.
    /// </para>
    /// <para>
    /// ⚠️ <b>AND IT REPORTS WHICH KINDS IT COULD ACTUALLY POSE, BECAUSE ONE OF THE SIX (FIVE UNTIL THE WELL, D427)
    /// CANNOT BE FIXTURED CHEAPLY.</b> A library needs literacy, which needs a granary keeping
    /// counts for years (D32) — so it is **not covered here**, and saying so beats a green
    /// that quietly means four. *D326's rule: a guard that scores zero is kept and the zero is
    /// written down.*
    /// </para>
    /// </remarks>
    /// <summary>
    /// ⭐ A click between two drawings goes to the nearer, not to whoever owns the tile it rounds to (D1022).
    /// </summary>
    /// <remarks>
    /// Joe's own pose, from his save (hollowmere-honey-harrow-82): smithy 1 free-placed at (−3.637, 5.333), turned 92°, 2×1,
    /// owning (−4, 4) and (−4, 5); well 3 on (−3, 4). Moved 200 tiles east and south, clear of the founding. <i>"i couldn't
    /// demolish the well by the smithy - it chose the smithy when i clicked on the well."</i>
    /// </remarks>
    [Fact]
    public void AClickBetweenTwoDrawingsMeansTheNearer()
    {
        SimWorld world = World();
        Fixed far = Fixed.FromInt(200);
        Point P(int x1000, int y1000) => new(Fixed.FromRatio(x1000, 1000) + far, Fixed.FromRatio(y1000, 1000) + far);
        GridPos T(int x, int y) => new(x + 200, y + 200);

        var smithy = new Workplace
        {
            Store = new Stockpile(world.GoodsCatalog.Count),
            Id = 9101,
            Kind = JobKind.Smith,
            Name = "smithy 1",
            Position = P(-3637, 5333),
            Facing = Angle.FromDegrees(92),
            ExtentWidth = 2,
            ExtentHeight = 1,
            Capacity = 1,
        };
        world.Workplaces.Add(smithy);
        var well = new Well { Position = P(-2500, 4500), Facing = Angle.FromDegrees(90), Name = "well 3", Kind = BuildingKind.Well };
        world.Wells.Add(well);
        GridPos smithyAt = smithy.Footprint.Origin.ToTile();
        GridPos wellAt = well.Footprint.Origin.ToTile();

        // The pose is Joe's: the smithy owns the tile left of the well, and the gap between them is on neither.
        Assert.True(smithy.Footprint.Covers(T(-4, 4)));
        Assert.Equal(T(-3, 4), wellAt);
        Point gap = P(-3050, 4500);
        Assert.Null(world.WhatStandsUnder(gap));

        // In the gap beside the well — rounded, the smithy's tile (−4, 4): the well, drawn 0.05 away against the smithy's 0.06+.
        Assert.Equal(wellAt, world.WhatStandsNearest(gap, T(-4, 4)));

        // In the gap beside the smithy, past the well's end: the smithy, still.
        Assert.Equal(smithyAt, world.WhatStandsNearest(P(-3050, 5600), T(-4, 5)));

        // Bare ground beside the well is bare ground: nothing, so the click still asks about the tile.
        Assert.Null(world.WhatStandsUnder(P(-1900, 4500)));
        Assert.Null(world.WhatStandsNearest(P(-1900, 4500), T(-2, 4)));
    }

    [Fact]
    public void EveryKindOfBuildingCanBeClickedOn()
    {
        SimWorld world = World();

        // A store that is genuinely more than one tile, so the arm cannot pass by accident.
        GridPos anchor = SomewhereALonghouseFits(world);
        Assert.True(world.Mark(BuildingKind.Longhouse, anchor).Allowed);
        world.Complete(world.Workplaces.Single(w => w.Construction?.Kind == BuildingKind.Longhouse));

        // The hall is the singleton, and it is the cheapest of the five to raise: no materials.
        GridPos hall = SomewhereAHallFits(world);
        world.SaidTheFoundersAreGone = true; // a pose: the hall waits on the founders (W13, `town-hall.md §12.7`)
        Assert.True(world.Mark(BuildingKind.TownHall, hall).Allowed);
        FinishTheSiteAt(world, hall);
        Assert.NotNull(world.TownHall);

        // And a well (D427), the sixth kind of thing a building can be.
        GridPos well = SomewhereAWellFits(world);
        Assert.True(world.Mark(BuildingKind.Well, well).Allowed);
        FinishTheSiteAt(world, well);

        var posed = new System.Collections.Generic.List<string>();

        Found("a home", world.Households.Count(h => h.HomePosition is not null));
        for (int i = 0; i < world.Households.Count; i++)
        {
            if (world.Households[i].HomePosition is Point home)
            {
                Assert.Equal(home.ToTile(), world.WhatStandsUnder(home));
                Assert.Equal(home, world.FootprintOn(home.ToTile())?.Origin);
            }
        }

        Found("a workplace", world.Workplaces.Count);
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            Footprint shape = world.Workplaces[i].Footprint;
            Assert.Equal(shape.Origin.ToTile(), world.WhatStandsUnder(shape.Origin));
            Assert.Equal(shape.Origin, world.FootprintOn(shape.Origin.ToTile())?.Origin);
        }

        Found("a library", world.Libraries.Count);
        for (int i = 0; i < world.Libraries.Count; i++)
        {
            Footprint shape = world.Libraries[i].Footprint;
            Assert.Equal(shape.Origin.ToTile(), world.WhatStandsUnder(shape.Origin));
            Assert.Equal(shape.Origin, world.FootprintOn(shape.Origin.ToTile())?.Origin);
        }

        Found("the town hall", world.TownHall is null ? 0 : 1);
        Assert.Equal(
            world.TownHall!.Footprint.Origin.ToTile(),
            world.WhatStandsUnder(world.TownHall.Footprint.Origin));
        Assert.Equal(
            world.TownHall.Footprint.Origin,
            world.FootprintOn(world.TownHall.Footprint.Origin.ToTile())?.Origin);

        Found("a well", world.Wells.Count);
        for (int i = 0; i < world.Wells.Count; i++)
        {
            Footprint shape = world.Wells[i].Footprint;
            Assert.Equal(shape.Origin.ToTile(), world.WhatStandsUnder(shape.Origin));
            Assert.Equal(shape.Origin, world.FootprintOn(shape.Origin.ToTile())?.Origin);
            Assert.Equal(BuildingKind.Well, world.WhatStandsAt(shape.Origin.ToTile()));
            Assert.Equal(world.Wells[i].Name, world.NameOnTheTile(shape.Origin.ToTile()));
        }

        Found("a store", world.StoreBuildings.Count);
        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            Footprint shape = world.StoreBuildings[i].Footprint;
            Assert.Equal(shape.Origin.ToTile(), world.WhatStandsUnder(shape.Origin));
            Assert.Equal(shape.Origin, world.FootprintOn(shape.Origin.ToTile())?.Origin);
        }

        _output.WriteLine("posed: " + string.Join(", ", posed));

        // ⛔ Five of six. The library is the one the fixture cannot reach, and it is named
        // rather than counted — if a later session makes literacy cheap to fixture, raise
        // this to six and delete the sentence in the remarks. (Four of five until the well, D427.)
        Assert.Equal(5, posed.Count);
        Assert.DoesNotContain("a library", posed);

        void Found(string kind, int how_many)
        {
            if (how_many > 0)
            {
                posed.Add(kind);
            }
        }
    }

    /// <summary>
    /// ⛔⛔ The shape a selection outline would draw is the building's OWN shape —
    /// <b>posed on a building that is not on a tile centre, which is the case Joe hit</b> (D341).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe: *"clicking a rotated building selects it as expected, but it looks off visually,
    /// because the building's square is outlined, which doesn't align with the building
    /// itself."*</b>
    /// </para>
    /// <para>
    /// ⚠️ <b>THE SIBLING TEST CANNOT CATCH THIS AND A RED CHECK PROVED IT.</b>
    /// <c>EveryKindOfBuildingCanBeClickedOn</c> raises everything through
    /// <c>Mark(kind, GridPos)</c>, so every building in it sits exactly on a tile centre at facing
    /// zero — and there <c>Origin == Point.CentreOf(anchor)</c> and <c>Facing == 0</c>, so
    /// **drawing the tile instead of the building would have passed it.** *A fixture that only
    /// builds the easy case tests the easy case.* This one uses <c>Mark(kind, Point, Angle)</c>.
    /// </para>
    /// </remarks>
    [Fact]
    public void TheShapeUnderATileIsTheBuildingsOwnAndNotItsTiles()
    {
        SimWorld world = World();

        // Half a tile off centre in both axes, and turned an eighth: nothing about this
        // building's rectangle can be recovered from its anchor tile.
        Angle turned = Angle.FromTurnFraction(1, 8);
        Point where = SomewhereATurnedLonghouseFits(world, turned);

        PlacementVerdict verdict = world.Mark(BuildingKind.Longhouse, where, turned);
        Assert.True(verdict.Allowed, verdict.Reason);

        world.Complete(world.Workplaces.Single(w => w.Construction?.Kind == BuildingKind.Longhouse));

        StoreBuilding raised = TheLonghouse(world);
        System.Collections.Generic.List<GridPos> covered = raised.Footprint.CoveredTiles();
        _output.WriteLine($"a longhouse at {where} turned {turned} covers "
            + string.Join(", ", covered));

        // Every tile the selection can land on must give back the SAME rectangle — the
        // building's, not that tile's.
        foreach (GridPos tile in covered)
        {
            Footprint? found = world.FootprintOn(tile);

            Assert.NotNull(found);
            Assert.Equal(where, found!.Value.Origin);
            Assert.Equal(turned, found.Value.Facing);
            Assert.Equal(3, found.Value.Width);

            // ⭐ The claim that matters, stated as itself: the answer is not derivable from
            // the tile. If it ever becomes so, this building stopped being freely placed.
            Assert.NotEqual(Point.CentreOf(tile), found.Value.Origin);
        }
    }

    /// <summary>
    /// Somewhere a TURNED longhouse fits, half a tile off centre — <b>found, not assumed</b>.
    /// </summary>
    /// <remarks>
    /// ⚠️ The first draft took <c>SomewhereALonghouseFits</c> and shifted it by half a
    /// tile, and the sim said *"Something already stands there"* — correctly. **A spot that
    /// fits an axis-aligned building at a tile centre is not a spot that fits the same building
    /// turned and offset**, which is the whole reason free placement needed real geometry (D331).
    /// </remarks>
    private static Point SomewhereATurnedLonghouseFits(SimWorld world, Angle facing)
    {
        var half = new Point(Fixed.FromRatio(1, 2), Fixed.FromRatio(1, 2));

        for (int y = 0; y < world.Map.Height; y++)
        {
            for (int x = 0; x < world.Map.Width; x++)
            {
                Point where = Point.CentreOf(
                    new GridPos(world.Map.MinX + x, world.Map.MinY + y)) + half;

                if (world.CanBuildAt(BuildingKind.Longhouse, where, facing: facing).Allowed)
                {
                    return where;
                }
            }
        }

        throw new System.InvalidOperationException(
            "Nowhere in the valley will take a turned longhouse off a tile centre.");
    }

    /// <summary>Somewhere the hall fits that the longhouse has not already taken.</summary>
    private static GridPos SomewhereAHallFits(SimWorld world)
    {
        for (int y = 0; y < world.Map.Height; y++)
        {
            for (int x = 0; x < world.Map.Width; x++)
            {
                var at = new GridPos(x, y);
                if (world.CanBuildAt(BuildingKind.TownHall, at).Allowed)
                {
                    return at;
                }
            }
        }

        throw new System.InvalidOperationException("Nowhere in the valley will take a town hall.");
    }

    private static GridPos SomewhereAWellFits(SimWorld world)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 3; radius < 25; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var at = new GridPos(site.X + dx, site.Y + dy);
                    if (world.Map.TerrainAt(at) == Terrain.Grass && world.CanBuildAt(BuildingKind.Well, at).Allowed)
                    {
                        return at;
                    }
                }
            }
        }

        throw new System.InvalidOperationException("Nowhere near the founding will take a well.");
    }

    /// <summary>Deliver a site's materials and work it out, as a builder's crew would.</summary>
    private static void FinishTheSiteAt(SimWorld world, GridPos site)
    {
        Workplace found = world.Workplaces.Last(w => w.Tile == site && w.IsSite);
        ConstructionSite plan = found.Construction!;

        foreach (MaterialCost owed in plan.Recipe.Materials)
        {
            plan.Deliver(owed.Goods, owed.Amount);
        }

        while (!plan.IsFinished)
        {
            plan.Work();
        }

        world.Complete(found);
    }

    private static StoreBuilding TheLonghouse(SimWorld world)
    {
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            if (store.ExtentWidth == 3)
            {
                return store;
            }
        }

        throw new Xunit.Sdk.XunitException("No three-tile store stands in the valley.");
    }

    /// <summary>Somewhere a three-tile building fits with room around it, found rather than assumed.</summary>
    private static GridPos SomewhereALonghouseFits(SimWorld world)
    {
        GridPos site = world.Map.FoundingSite;

        for (int radius = 2; radius < 25; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var at = new GridPos(site.X + dx, site.Y + dy);

                    // Room to turn it, room to move it, and room to put something in its way —
                    // on bare grass, because a pile marked on a wooded tile waits to be cleared
                    // (D100) and stands in nobody's way until it is. Found the day the founders'
                    // houses moved into plots (D386) and the first spot with room had a tree there.
                    if (world.Map.TerrainAt(new GridPos(at.X, at.Y + 1)) == Terrain.Grass
                        && world.CanBuildAt(BuildingKind.Longhouse, at).Allowed
                        && world.CanBuildAt(BuildingKind.Longhouse, at, facing: Angle.FromTurnFraction(1, 4)).Allowed
                        && world.CanBuildAt(BuildingKind.Granary, new GridPos(at.X, at.Y + 1)).Allowed
                        && world.CanBuildAt(BuildingKind.Granary, new GridPos(at.X, at.Y + 4)).Allowed
                        && world.CanBuildAt(BuildingKind.Granary, new GridPos(at.X + 6, at.Y)).Allowed)
                    {
                        return at;
                    }
                }
            }
        }

        throw new Xunit.Sdk.XunitException("Nowhere in the valley fits a three-tile building.");
    }
}
