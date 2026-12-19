using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ What D1313 made quicker at a season's turn (<c>view-speed.md §3</c>) is still the same answer: the routes priced again, and
/// everything standing handed over in one list.
/// </summary>
public sealed class SeasonTurnSpeedTests
{
    /// <summary>Walls on every tile's edges, as the zone map keeps them: both sides of an edge agree.</summary>
    private sealed class Fences : IObstacles
    {
        private readonly Dictionary<GridPos, byte> _walls = new();

        public int Generation => 1;

        public int WallGeneration => 1;

        public void Wall(GridPos tile, int stepX, int stepY)
        {
            var beyond = new GridPos(tile.X + stepX, tile.Y + stepY);
            _walls[tile] = (byte)(WallsOn(tile) | ZoneMap.EdgeBit(stepX, stepY));
            _walls[beyond] = (byte)(WallsOn(beyond) | ZoneMap.EdgeBit(-stepX, -stepY));
        }

        public bool StandsOn(GridPos tile) => false;

        public IReadOnlyList<GridPos> FootprintCovering(GridPos tile) => Array.Empty<GridPos>();

        public byte WallsOn(GridPos tile) => _walls.GetValueOrDefault(tile);

        public byte DeckOn(GridPos tile) => 0;
    }

    /// <summary>
    /// The priced search against the plainest one there is — every edge tried until nothing improves — on valleys of water, fences
    /// and uneven prices. ⚠️ It writes the four edges out by hand, so a fence's side, a row's end or the valley's edge got wrong
    /// shows here first.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void ARoutePricedAgainIsThePlainSearchs(int seed)
    {
        const int width = 19, height = 13, baseCost = 12;
        var rng = new Random(seed);
        var terrain = new Terrain[width * height];
        for (int i = 0; i < terrain.Length; i++)
        {
            terrain[i] = rng.Next(6) == 0 ? Terrain.Water : Terrain.Grass;
        }

        var to = new GridPos(rng.Next(width), rng.Next(height));
        terrain[(to.Y * width) + to.X] = Terrain.Grass;
        var map = new GeneratedMap(width, height, minX: 0, minY: 0, terrain, to);
        var price = new byte[width * height];
        for (int i = 0; i < price.Length; i++)
        {
            price[i] = (byte)rng.Next(1, baseCost + 1);
        }

        var fences = new Fences();
        (int X, int Y)[] ways = { (0, -1), (1, 0), (0, 1), (-1, 0) };
        for (int n = 0; n < 60; n++)
        {
            (int x, int y) = ways[rng.Next(4)];
            fences.Wall(new GridPos(rng.Next(width), rng.Next(height)), x, y);
        }

        var scratch = new TerrainCostField.Scratch(map, baseCost);
        scratch.Block(map, fences);
        TerrainCostField field = TerrainCostField.Build(map, to, baseCost);
        field.Refill(baseCost, price, scratch);

        var plain = new int[width * height];
        Array.Fill(plain, TerrainCostField.Unreachable);
        plain[(to.Y * width) + to.X] = 0;
        for (bool moved = true; moved;)
        {
            moved = false;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int here = plain[(y * width) + x];
                    if (here == TerrainCostField.Unreachable)
                    {
                        continue;
                    }

                    foreach ((int sx, int sy) in ways)
                    {
                        int nx = x + sx, ny = y + sy;
                        if (nx < 0 || ny < 0 || nx >= width || ny >= height || terrain[(ny * width) + nx] == Terrain.Water
                            || (fences.WallsOn(new GridPos(x, y)) & ZoneMap.EdgeBit(sx, sy)) != 0)
                        {
                            continue;
                        }

                        int there = here + price[(ny * width) + nx];
                        if (plain[(ny * width) + nx] == TerrainCostField.Unreachable || there < plain[(ny * width) + nx])
                        {
                            plain[(ny * width) + nx] = there;
                            moved = true;
                        }
                    }
                }
            }
        }

        int reached = 0;
        for (int i = 0; i < plain.Length; i++)
        {
            Assert.Equal(plain[i], field.CostFrom(new GridPos(i % width, i / width)));
            reached += plain[i] == TerrainCostField.Unreachable ? 0 : 1;
        }

        Assert.True(reached > 60, $"only {reached} tiles were reached, so the prices were hardly asked about");
    }

    /// <summary>⭐ The first building in the list that covers a point is the one the village names there — the order is the promise.</summary>
    [Fact]
    public void EverythingStandingIsWhatStandsUnderEachPoint()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ColdStartTests.PlayTheOpening(world);
        for (int tick = 0; tick < config.TicksPerYear * 6; tick++)
        {
            loop.StepOnce();
        }

        IReadOnlyList<(Footprint Shape, GridPos Anchor)> standing = world.EverythingStanding();
        int covered = 0;
        foreach ((Footprint shape, _) in standing)
        {
            GridPos middle = shape.Origin.ToTile();
            for (int y = -3; y <= 3; y++)
            {
                for (int x = -3; x <= 3; x++)
                {
                    Point at = Point.CentreOf(new GridPos(middle.X + x, middle.Y + y));
                    GridPos? named = standing.Where(s => s.Shape.Covers(at)).Select(s => (GridPos?)s.Anchor).FirstOrDefault();
                    Assert.Equal(world.WhatStandsUnder(at), named);
                    covered += named is null ? 0 : 1;
                }
            }
        }

        Assert.True(covered > standing.Count, $"{covered} covered points among {standing.Count} buildings proves nothing");
    }
}
