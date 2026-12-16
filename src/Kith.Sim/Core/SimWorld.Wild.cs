using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ 7E, THE WILD SPLIT (`specs/wild-split.md`; decided under Joe's overnight word, his to overrule) — the woods become a larder
/// with kinds in it. A tile's ground is read off the terrain (no state of its own); a hunt's kind is the ground of the tile the
/// hunter walked to, a forage trip's the ground and the season.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// What this tile is to a hunter or a forager (`wild-split.md §5.2`): beside the water (any of the eight round it, the tile not a
    /// field) the riverbank; a wooded tile wooded all round the deep wood, with any open neighbour the wood's edge; a field, or open
    /// ground beside one, the fields; else nothing. Water, rock and a seam are nothing; a tile off the map has no neighbour to read.
    /// </summary>
    /// <remarks>Derived from the terrain each time it is asked — nine tiles — so it is never stored, hashed or saved.</remarks>
    public WildGround WildGroundAt(GridPos at)
    {
        if (!Map.Contains(at))
        {
            return WildGround.None;
        }

        Terrain here = Map.TerrainAt(at);
        if (here is Terrain.Water or Terrain.Rock or Terrain.IronDeposit)
        {
            return WildGround.None;
        }

        bool water = false;
        bool field = false;
        bool open = false;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                var next = new GridPos(at.X + dx, at.Y + dy);
                if ((dx == 0 && dy == 0) || !Map.Contains(next))
                {
                    continue;
                }

                Terrain there = Map.TerrainAt(next);
                water |= there == Terrain.Water;
                field |= IsAField(there);
                open |= there != Terrain.Forest;
            }
        }

        if (water && !IsAField(here))
        {
            return WildGround.Riverbank;
        }

        if (here == Terrain.Forest)
        {
            return open ? WildGround.WoodsEdge : WildGround.DeepWood;
        }

        return IsAField(here) || field ? WildGround.Fields : WildGround.None;
    }

    private static bool IsAField(Terrain terrain) => terrain is Terrain.Field or Terrain.Sown or Terrain.Ripe;

    /// <summary>
    /// ⭐ Whether the hunters set snares (`wild-split.md §0` call 5): a technique that <c>traps</c> is known, by someone living or
    /// written down — read off <see cref="KnowledgeStates"/>, so no state of its own (<see cref="CobbleKnown"/>'s shape).
    /// </summary>
    public bool TrapsKnown
    {
        get
        {
            for (int id = 0; id < TechniquesCatalog.Count; id++)
            {
                if (TechniquesCatalog[id] is { Traps: true } && KnowledgeStates[id] != KnowledgeState.Unknown)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// The game a hunter takes on this ground, or null where none is hunted (§5.2): the first hunted good in id order whose
    /// <c>wild_ground</c> it is — a <c>trapped</c> one only while <see cref="TrapsKnown"/>, and only one that <c>hides</c> when the
    /// hunt is for the hides (D708).
    /// </summary>
    public Goods? GameOn(WildGround ground, bool forTheHides = false)
    {
        if (ground == WildGround.None)
        {
            return null;
        }

        IReadOnlyList<Goods> game = GoodsCatalog.Game;
        bool traps = false;
        bool trapsAsked = false;
        for (int k = 0; k < game.Count; k++)
        {
            GoodRow row = GoodsCatalog[game[k]];
            if (row.WildGround != ground || (forTheHides && !row.Hides))
            {
                continue;
            }

            if (row.Trapped)
            {
                if (!trapsAsked)
                {
                    traps = TrapsKnown;
                    trapsAsked = true;
                }

                if (!traps)
                {
                    continue;
                }
            }

            return game[k];
        }

        return null;
    }

    /// <summary>
    /// ⭐ What a hunt ending on this tile brought home (§5.2): the game on its ground; where there is none — the lodge's own tile
    /// when nothing was in reach, or a tile felled since — the wood's edge's, today's hunt at the lodge; and meat for a catalogue
    /// with no game at all.
    /// </summary>
    public Goods GameAt(GridPos tile) =>
        GameOn(WildGroundAt(tile)) ?? GameOn(WildGround.WoodsEdge) ?? GameOn(WildGround.DeepWood) ?? Goods.Meat;

    /// <summary>
    /// ⭐ One hunt's worth of this kind at this lodge, before vigour and skill (§5.2, call 2): the kind's flat <c>catch</c> — the
    /// fowl's and the rabbit's, which no felling thins — or <see cref="HuntYieldAt"/>, the deer's and the boar's, today's hunt.
    /// </summary>
    public int CatchOf(Workplace lodge, Goods kind)
    {
        ArgumentNullException.ThrowIfNull(lodge);
        return GoodsCatalog[kind].Catch ?? HuntYieldAt(lodge);
    }

    /// <summary>
    /// ⭐ What a forage trip ending on this tile in this season brings (§5.3, call 4): a forager's kind whose season and ground they
    /// are — nuts on the deep wood in autumn, roots on its edge — or forage, the berries and greens, the rest of the time.
    /// </summary>
    public Goods ForageAt(GridPos tile, Season season)
    {
        IReadOnlyList<Goods> kinds = GoodsCatalog.ForagedKinds;
        if (kinds.Count == 0)
        {
            return Goods.Produce;
        }

        WildGround ground = WildGround.None;
        bool read = false;
        for (int k = 0; k < kinds.Count; k++)
        {
            GoodRow row = GoodsCatalog[kinds[k]];
            if (row.ForagedIn != season)
            {
                continue;
            }

            if (!read)
            {
                ground = WildGroundAt(tile);
                read = true;
            }

            if (row.WildGround == ground)
            {
                return kinds[k];
            }
        }

        return Goods.Produce;
    }

    /// <summary>
    /// ⭐ Everything the village ever gathered from the wild (§5.3): the forage row's every good — berries and greens, nuts and roots
    /// — so barley's and the orchard's finds (D824, D1236) and Lore's progress count the autumn too.
    /// </summary>
    public int ForagedEver
    {
        get
        {
            IReadOnlyList<Goods> row = GoodsCatalog.HeldWith(Goods.Produce);
            int all = 0;
            for (int k = 0; k < row.Count; k++)
            {
                all += FoodEverProducedOf(row[k]);
            }

            return all;
        }
    }

    /// <summary>
    /// ⭐ What a hunter or a forager is doing out there, by the ground of their errand (§4) — <i>"hunting deer in the deep wood"</i>,
    /// <i>"after boar at the wood's edge"</i>, <i>"fowling on the riverbank"</i>, <i>"trapping rabbits by the fields"</i>, <i>"gathering
    /// nuts in the deep wood"</i>, <i>"carrying the venison back to the lodge"</i> — or null, and the person's card says what it
    /// always did (<see cref="Villager.DescribeState"/>).
    /// </summary>
    public string? SayTheWildWork(Villager villager, string? workplaceName)
    {
        ArgumentNullException.ThrowIfNull(villager);
        if (villager.JustAte || !villager.Alive)
        {
            return null;
        }

        var errand = new GridPos(villager.ErrandX, villager.ErrandY);
        switch (villager.State)
        {
            case VillagerState.Hunting:
            case VillagerState.TravelingToGame:
            {
                Goods kind = GameAt(errand);
                GoodRow row = GoodsCatalog[kind];
                string where = row.WildGround switch
                {
                    WildGround.DeepWood => "the deep wood",
                    WildGround.WoodsEdge => "the wood's edge",
                    WildGround.Riverbank => "the riverbank",
                    WildGround.Fields => "the fields",
                    _ => "the woods",
                };
                if (villager.State == VillagerState.TravelingToGame)
                {
                    return $"walking out to {where}";
                }

                return row.WildGround switch
                {
                    WildGround.DeepWood => $"hunting deer in {where}",
                    WildGround.WoodsEdge => $"after boar at {where}",
                    WildGround.Riverbank => $"fowling on {where}",
                    WildGround.Fields => $"trapping rabbits by {where}",
                    _ => $"hunting {row.Name}",
                };
            }

            case VillagerState.HaulingToFarm:
            {
                foreach (Goods kind in GoodsCatalog.Game)
                {
                    if (villager.Carried[kind] > 0)
                    {
                        return $"carrying the {GoodsCatalog.NameOf(kind)} back to {(string.IsNullOrEmpty(workplaceName) ? "the lodge" : workplaceName)}";
                    }
                }

                return null;
            }

            case VillagerState.Gathering:
            {
                Goods kind = ForageAt(errand, Clock.Season);
                if (kind == Goods.Produce)
                {
                    return null;
                }

                GoodRow row = GoodsCatalog[kind];
                return row.WildGround == WildGround.DeepWood
                    ? $"gathering {row.Name} in the deep wood"
                    : $"digging {row.Name} at the wood's edge";
            }

            default:
                return null;
        }
    }

    /// <summary>
    /// ⭐ The lodge card's sentence (§4): the game within a hunt's walk, by kind and the tiles of its ground — <i>"Game within a hunt's
    /// walk: venison (75 tiles of deep wood), boar (8 at the wood's edge)."</i> — and the fields' rabbits named as waiting on trapping
    /// where there are fields and nobody traps. Null where nothing is in reach.
    /// </summary>
    public string? SayTheGame(Workplace lodge)
    {
        ArgumentNullException.ThrowIfNull(lodge);
        int range = BuildingsCatalog[BuildingKind.HunterLodge]?.HuntingRadius ?? 0;
        int reach = Math.Min(Config.HuntWalkTiles, range);
        if (reach <= 0)
        {
            return null;
        }

        var tiles = new int[5];
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(lodge.Tile.X + dx, lodge.Tile.Y + dy);
                if (!StandsOn(at))
                {
                    tiles[(int)WildGroundAt(at)]++;
                }
            }
        }

        var parts = new List<string>();
        string? waiting = null;
        foreach (Goods kind in GoodsCatalog.Game)
        {
            GoodRow row = GoodsCatalog[kind];
            int n = tiles[(int)row.WildGround];
            if (n <= 0 || parts.Any(p => p.StartsWith(row.Name + " ", StringComparison.Ordinal)))
            {
                continue;
            }

            if (GameOn(row.WildGround) != kind)
            {
                waiting ??= row.Trapped ? $" The fields' {row.Name} once the hunters know trapping." : null;
                continue;
            }

            string where = row.WildGround switch
            {
                WildGround.DeepWood => "of deep wood",
                WildGround.WoodsEdge => "at the wood's edge",
                WildGround.Riverbank => "on the riverbank",
                WildGround.Fields => "by the fields",
                _ => "of its ground",
            };
            parts.Add($"{row.Name} ({n} {(parts.Count == 0 ? "tiles " : string.Empty)}{where})");
        }

        if (parts.Count == 0)
        {
            return waiting?.Trim();
        }

        string listed = parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[^1];
        return $"Game within a hunt's walk: {listed}.{waiting}";
    }

    /// <summary>
    /// ⭐ A forager's hut card's sentence for the autumn (§4): <i>"Autumn: nuts from the deep wood (22 tiles), roots at its edge (3)."</i>
    /// — the forager's kinds within a trip's walk, by the tiles of their ground. Null where none is in reach.
    /// </summary>
    public string? SayTheForage(Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(hut);
        int reach = Math.Min(Config.GatherWalkTiles, hut.GatheringRadius);
        IReadOnlyList<Goods> kinds = GoodsCatalog.ForagedKinds;
        if (reach <= 0 || kinds.Count == 0)
        {
            return null;
        }

        var tiles = new int[5];
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                if (Map.Contains(at) && Map.TerrainAt(at) == Terrain.Forest && !StandsOn(at))
                {
                    tiles[(int)WildGroundAt(at)]++;
                }
            }
        }

        var parts = new List<string>();
        Season? season = null;
        foreach (Goods kind in kinds)
        {
            GoodRow row = GoodsCatalog[kind];
            int n = tiles[(int)row.WildGround];
            if (n <= 0)
            {
                continue;
            }

            season ??= row.ForagedIn;
            string where = row.WildGround == WildGround.DeepWood ? "from the deep wood" : row.WildGround == WildGround.WoodsEdge ? "at the wood's edge" : "by its ground";
            parts.Add($"{row.Name} {where} ({n}{(parts.Count == 0 ? " tiles" : string.Empty)})");
        }

        if (parts.Count == 0 || season is not Season said)
        {
            return null;
        }

        string listed = parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[^1];
        string when = said == Season.Fall ? "Autumn" : said.ToString();
        return $"{when}: {listed}; berries and greens the rest of the year.";
    }
}
