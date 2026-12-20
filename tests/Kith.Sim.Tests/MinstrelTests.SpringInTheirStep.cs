using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

// ⭐ A spring in their step (D1331, `minstrels-and-bonfire.md §6.3`; Joe: "yes, faster walking is the boost for the minstrel, like you said, a spring in
// their step").
public sealed partial class MinstrelTests
{
    /// <summary>⭐ From the tick they start to play, thirty days of it and not a tick more, beside the season without hunger.</summary>
    [Fact]
    public void EverybodyWalksFasterForASeason()
    {
        (SimLoop loop, Workplace tavern, _) = Singing();
        SimWorld world = loop.World;
        Assert.Equal(world.Minstrel!.Visit!.ArrivedAt + (ulong)(30 * world.Config.TicksPerDay), world.Minstrel.SpringyUntil);
        int ticks = 0;
        while (world.ASpringInTheirStep)
        {
            Assert.Equal(2, world.WalkingPace);
            if (ticks % 20 == 0)
            {
                Fed(world);
                KeepItOpen(world, tavern);
            }

            loop.StepOnce();
            ticks++;
        }

        Assert.Equal((30 * world.Config.TicksPerDay, 1), (ticks, world.WalkingPace));
        loop.StepOnce();
        Assert.Equal(0UL, world.Minstrel!.SpringyUntil);
    }

    /// <summary>⭐ The same walk over the same ground takes half the ticks, by the same road, and treads it as much.</summary>
    [Fact]
    public void TheSameWalkTakesHalfTheTicks()
    {
        (int plain, int worn, List<Point> plainWay) = Walked(0UL);
        (int springy, int springyWorn, List<Point> springyWay) = Walked(ulong.MaxValue);
        _output.WriteLine($"{plain} ticks at an ordinary walk, {springy} with a spring in it; worn {worn} and {springyWorn}");
        Assert.True(plain >= 10, "The premise: a walk worth the name.");
        Assert.Equal((plain + 1) / 2, springy);
        Assert.Equal(worn, springyWorn);
        Assert.Equal(plainWay.Where((_, i) => i % 2 == 1), springyWay.Take(plain / 2));

        // A spring that comes or goes in the middle of a walk only changes the ticks after it.
        (int begun, _, _) = Walked(ulong.MaxValue, after: 4);
        Assert.Equal(4 + ((plain - 4 + 1) / 2), begun);
    }

    private static (int Ticks, int Worn, List<Point> Way) Walked(ulong until, int after = 0)
    {
        SimWorld world = SimWorld.Create(Config);
        Villager who = world.Villagers.First(v => v.Alive);
        GridPos from = world.Households[0].HomeTile ?? who.Tile;
        GridPos to = Enumerable.Range(-14, 29).SelectMany(x => Enumerable.Range(-14, 29).Select(y => new GridPos(from.X + x, from.Y + y)))
            .Where(t => world.Map.Contains(t) && world.TravelCost.CanReach(from, t)).OrderByDescending(t => world.TravelCost.Cost(from, t)).ThenBy(t => (t.X, t.Y)).First();
        who.StandAt(Point.CentreOf(from));
        var way = new List<Point>();
        int worn = world.Paths.Tiles.Sum(w => (int)w);
        for (int t = 0; who.Position != Point.CentreOf(to); t++)
        {
            Assert.True(t < 500, "They never got there.");
            world.Minstrel = t < after ? null : new Minstrel { DrawnById = 1, DrawnByName = "Smith", DrawnBySkill = 1, DrawnYear = 1, NextYear = 99, SpringyUntil = until };
            BehaviorSystem.TravelForTest(world, who, to);
            way.Add(who.Position);
        }

        return (way.Count, world.Paths.Tiles.Sum(w => (int)w) - worn, way);
    }

    /// <summary>
    /// ⛔⭐ NOBODY HOPS: on the shipped village, its lanes worn, no springy tick strides further than <see cref="SimWorld.LongestStride"/> — twice the ordinary
    /// one while it lasts and the tick after it is taken, and the ordinary one again from the next — and the way round a corner is never longer either.
    /// </summary>
    [Fact]
    public void NoSpringyTickStridesFurtherThanTheStrideAllows()
    {
        SimConfig config = ShippedConfig.Established() with { MinstrelComes = false };
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Fixed plain = world.LongestStride, hair = Fixed.FromRatio(1, 256);
        loop.Step(config.TicksPerYear * 3);
        ulong until = world.Tick + (ulong)(config.TicksPerYear * 2);
        world.Minstrel = new Minstrel { DrawnById = 1, DrawnByName = "Smith", DrawnBySkill = 1, DrawnYear = 1, NextYear = 9999, SpringyUntil = until };
        int longer = 0, corners = 0, after = 0;
        var was = new Dictionary<int, Point>();
        for (int t = 0; t < config.TicksPerYear * 3; t++)
        {
            foreach (Villager v in world.Villagers)
            {
                was[v.Id] = v.Position;
            }

            bool springy = world.Tick <= until;
            loop.StepOnce();
            Assert.Equal(springy ? plain * Fixed.FromInt(2) : plain, world.LongestStride);
            foreach (Villager v in world.Villagers.Where(v => v.Alive && was.ContainsKey(v.Id)))
            {
                Fixed stride = was[v.Id].DistanceTo(v.Position);
                Assert.True(stride <= world.LongestStride + hair, $"tick {world.Tick}: {v.Name} ({v.State}) moved {stride}, of {world.LongestStride}");
                IReadOnlyList<Point> turns = world.TurnsOnTheTickJustTaken(v);
                Assert.True(springy || turns.Count == 0, "A corner is kept for an ordinary walk.");
                longer += stride > plain ? 1 : 0;
                after += !springy && stride > Fixed.Zero ? 1 : 0;
                if (turns.Count > 0)
                {
                    Fixed way = Fixed.Zero;
                    Point at = was[v.Id];
                    foreach (Point turn in turns.Append(v.Position))
                    {
                        way += at.DistanceTo(turn);
                        at = turn;
                    }

                    Assert.True(way <= world.LongestStride + hair, $"tick {world.Tick}: {v.Name}'s way round was {way}, of {world.LongestStride}");
                    corners += way > stride + hair ? 1 : 0;
                }
            }
        }

        _output.WriteLine($"{longer} strides longer than {plain}, {corners} round a corner; {after} ordinary ones after");
        Assert.True(longer > 0 && corners > 0 && after > 0, "The premise: somebody strode out, somebody went round a corner, and somebody walked after it.");
    }

    /// <summary>⛔ The pace and never the price: what every walk costs by the one cost field is as it was, and no field worked out is thrown away for it.</summary>
    [Fact]
    public void NothingIsRepricedForIt()
    {
        SimWorld world = SimWorld.Create(Config);
        GridPos from = world.Villagers[0].Tile;
        GridPos[] to = world.Households.Where(h => h.HasHome).Select(h => h.HomeTile!.Value).ToArray();
        (int[] costs, int[] ticks, int fields) = (to.Select(t => world.TravelCost.Cost(from, t)).ToArray(), to.Select(t => world.TravelCost.TicksBetween(from, t)).ToArray(), world.TravelCost.CachedFields);
        Assert.True(fields > 0);
        world.Minstrel = new Minstrel { DrawnById = 1, DrawnByName = "Smith", DrawnBySkill = 1, DrawnYear = 1, NextYear = 99, SpringyUntil = 999UL };
        Assert.True(world.ASpringInTheirStep);
        Assert.Equal(fields, world.TravelCost.CachedFields);
        Assert.Equal(costs, to.Select(t => world.TravelCost.Cost(from, t)));
        Assert.Equal(ticks, to.Select(t => world.TravelCost.TicksBetween(from, t)));
    }

    /// <summary>⛔ Saved in the middle of it and opened, the village walks on at the same pace to the same day; and a save from before there was such a thing opens at the old one.</summary>
    [Fact]
    public void ItGoesOnThroughASave()
    {
        (SimLoop loop, _, _) = Singing();
        loop.Step(20);
        Until(loop, w => w.Villagers.Any(v => v.Alive && v.LegWalked > Fixed.Zero));
        Assert.True(loop.World.ASpringInTheirStep, "The premise: somebody in the middle of a walk while it lasts.");
        JsonObject parsed = JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "now", "test")))!.AsObject();
        SimLoop back = SaveGame.Load(parsed, loop.World.Config, null);
        Assert.Equal((2, loop.World.Minstrel!.SpringyUntil), (back.World.WalkingPace, back.World.Minstrel!.SpringyUntil));
        for (int i = 0; i < 130; i++)
        {
            loop.StepOnce();
            back.StepOnce();
            Assert.Equal(StateHash.Compute(loop.World), StateHash.Compute(back.World));
        }

        Assert.False(loop.World.ASpringInTheirStep);
        Assert.True(FindObject(parsed, "minstrel")!.Remove("springy_until"));
        SimWorld old = SaveGame.Load(parsed, loop.World.Config, null).World;
        Assert.Equal((1, true), (old.WalkingPace, old.NobodyNeedsToEat));
    }

    /// <summary>⭐ It is said wherever the season without hunger is: the box, the log at both ends, the songs' window's and Lore's one breath, and everybody's card.</summary>
    [Fact]
    public void TheSpringIsSaidWhileItLasts()
    {
        (SimLoop loop, Workplace tavern, _) = Singing();
        SimWorld world = loop.World;
        string name = world.Config.MinstrelName, until = SimClock.FromTick(world.Minstrel!.SpringyUntil, world.Config).ToString();
        Assert.Contains("too full of song. And all that while everybody walks twice as fast, with a spring in their step. ", world.Moments.Single(m => m.Title.StartsWith("A minstrel", StringComparison.Ordinal)).Body, StringComparison.Ordinal);
        Assert.Equal($"Until {until} nobody needs to eat, being too full of {name}'s songs, and everybody walks twice as fast, with a spring in their step.", world.WhatTheSongsDo);
        Villager anybody = world.Villagers.First(v => v.Alive);
        Assert.Equal($"A spring in their step, from {name}'s songs — walking twice as fast for another 30 days.", world.SpringNote(anybody));
        Until(loop, w => w.Minstrel!.SpringyUntil - w.Tick <= 4UL, tavern);
        Assert.Equal($"A spring in their step, from {name}'s songs — walking twice as fast for another 1 day.", world.SpringNote(anybody));
        loop.Step(8);
        Assert.Equal((null, null), (world.SpringNote(anybody), world.WhatTheSongsDo));

        // The two of different lengths: each said for itself, and each ends with a line of its own.
        (SimLoop apart, Workplace other, _) = Singing(Config with { SongWalkDays = 10, SongWalkTimes = 3 });
        Assert.Contains("From the first evening everybody walks three times as fast for ten days, with a spring in their step.", apart.World.Moments.Single(m => m.Title.StartsWith("A minstrel", StringComparison.Ordinal)).Body, StringComparison.Ordinal);
        Assert.Equal($"{apart.World.WhyNobodyEats} {apart.World.WhyEverybodyIsQuick}", apart.World.WhatTheSongsDo);
        Until(apart, w => w.Minstrel!.NotHungryUntil == 0UL, other);
        Assert.Single(Said(apart), n => n.EndsWith("the village is back to its old pace.", StringComparison.Ordinal));
        Assert.Single(Said(apart), n => n.EndsWith("the village is hungry again.", StringComparison.Ordinal));
    }

    /// <summary>⛔ At once as fast, or for no days, nothing of it happens, is kept or is said; and the numbers are held to what they may be.</summary>
    [Fact]
    public void OnceAsFastOrNoDaysIsNothing()
    {
        foreach (SimConfig config in new[] { Config with { SongWalkTimes = 1 }, Config with { SongWalkDays = 0 } })
        {
            (SimLoop loop, _, _) = Singing(config);
            Assert.Equal((0UL, 1, null), (loop.World.Minstrel!.SpringyUntil, loop.World.WalkingPace, loop.World.WhyEverybodyIsQuick));
            Assert.DoesNotContain(loop.World.Moments, m => m.Body.Contains("as fast, with", StringComparison.Ordinal) || m.Body.Contains("spring in", StringComparison.Ordinal));
            Assert.Equal(loop.World.WhyNobodyEats, loop.World.WhatTheSongsDo);
        }

        foreach (SimConfig wrong in new[] { Config with { SongWalkTimes = 0 }, Config with { SongWalkTimes = 5 }, Config with { SongWalkDays = -1 } })
        {
            Assert.Throws<SimConfigException>(wrong.Validate);
        }

        SimConfig shipped = ShippedConfig.Load();
        Assert.Equal((2, 30), (shipped.SongWalkTimes, shipped.SongWalkDays));
    }
}
