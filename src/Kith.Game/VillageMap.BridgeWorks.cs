using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>What is being done to the bridge a signature draws: nothing, a new one going up, or a wooden one set in stone while it is crossed.</summary>
internal enum BridgeWork
{
    None,
    New,
    Rebuild,
}

/// <remarks>
/// ⭐⭐ A BRIDGE GOING UP (A627, `painted-bridges.md §10`; Joe: <i>"bridges need build-state images (wood and stone upgrade)"</i>, his yes to
/// all three mocked sets). With the watercolour on, a bridge's site is drawn as its works, not as a grey band filling:
/// <list type="bullet">
/// <item><b>Wood:</b> pegged and corded, its timber stacked and its footing stones laid; the piles driven one by one from a raft; a cap beam
/// on each pair; the long beams; boarded from the near bank; railed.</item>
/// <item><b>Stone:</b> pegged, its stone stacked; a ring of stakes baled dry round each pier's ground; the piers; timber arches from bank to
/// bank; paved over them from the near bank; walled.</item>
/// <item><b>Wood set in stone:</b> the same works round the standing deck, which is taken up only as far as the stone has come, one half
/// of its width and then the other — so there is always a way across, as the sim has it.</item>
/// </list>
/// A stream too narrow for a pier (`BridgePierSpacing`) has its two banks dug and walled instead. The works are painted, one sheet
/// (<c>textures/buildings/bridge_works.png</c>); the decks are the finished bridges' own. A site is laid once for each hundredth of
/// <see cref="SiteShown"/> and kept in the bridges' cache, so a bridge finished fades in from its last stage. ⚠️ View only: what is walked is the sim's.
/// </remarks>
public partial class VillageMap
{
    internal const string BridgeWorksPath = "res://textures/buildings/bridge_works.png";

    internal const float WorksSheetWide = 1024f, WorksSheetTall = 512f;

    internal enum WorksPart
    {
        Fresh,
        Old,
        Raft,
        Rig,
        Mud,
        Pier,
        Nose,
        Peg,
        StakeA,
        StakeB,
        StakeC,
        Pile,
        FootingA,
        FootingB,
        BlockA,
        BlockB,
        BlockC,
        CopingA,
        CopingB,
        Log,
    }

    /// <summary>Where each piece is on the sheet, in pixels.</summary>
    internal static Rect2 WorksBox(WorksPart part) => part switch
    {
        WorksPart.Fresh => new Rect2(0, 0, 1024, 56),
        WorksPart.Old => new Rect2(0, 56, 1024, 56),
        WorksPart.Raft => new Rect2(0, 112, 224, 304),
        WorksPart.Rig => new Rect2(224, 112, 224, 168),
        WorksPart.Mud => new Rect2(448, 112, 176, 176),
        WorksPart.Pier => new Rect2(624, 112, 128, 240),
        WorksPart.Nose => new Rect2(752, 112, 128, 108),
        WorksPart.Peg => new Rect2(752, 224, 64, 64),
        WorksPart.StakeA => new Rect2(880, 112, 64, 64),
        WorksPart.StakeB => new Rect2(944, 112, 64, 64),
        WorksPart.StakeC => new Rect2(880, 176, 64, 64),
        WorksPart.Pile => new Rect2(944, 176, 80, 80),
        WorksPart.FootingA => new Rect2(880, 256, 72, 72),
        WorksPart.FootingB => new Rect2(952, 256, 72, 72),
        WorksPart.BlockA => new Rect2(224, 288, 104, 80),
        WorksPart.BlockB => new Rect2(328, 288, 104, 80),
        WorksPart.BlockC => new Rect2(432, 288, 104, 80),
        WorksPart.CopingA => new Rect2(224, 376, 136, 56),
        WorksPart.CopingB => new Rect2(360, 376, 136, 56),
        _ => new Rect2(0, 440, 256, 44),
    };

    /// <summary>The wooden bridge's stages, as shares of the site shown: footings, piles, caps, long beams, boards; the rails to the end.</summary>
    internal const float WoodFootingsBy = 0.15f, WoodPilesBy = 0.34f, WoodCapsBy = 0.42f, WoodBeamsBy = 0.62f, WoodBoardsBy = 0.9f;

    /// <summary>The stone bridge's stages: footings, the rings baled dry, the piers, the timber arches, the paving; the walls to the end.</summary>
    internal const float StoneFootingsBy = 0.1f, StoneRingsBy = 0.25f, StonePiersBy = 0.45f, StoneArchesBy = 0.62f, StonePavedBy = 0.9f;

    /// <summary>A rebuild's first half of the deck's width is paved by here, the second by <see cref="StonePavedBy"/>.</summary>
    internal const float StoneHalfBy = 0.76f;

    /// <summary>A pier's half along the span, and how far its cutwater runs out past the deck (the finished bridge's own, `BridgeDrawing`).</summary>
    private const float PierHalf = 0.22f, CutwaterOut = 0.32f;

    /// <summary>A ring of stakes: its half along the span, and how far out past the deck its sides and its points stand.</summary>
    private const float RingHalf = 0.42f, RingOut = 0.58f, StakesApart = 0.1f;

    /// <summary>The raft, along and across the span; the pile-driving frame's length, and how far in from its near end the ram hangs.</summary>
    private const float RaftLong = 0.84f, RaftHalf = 0.57f, RigLong = 0.66f, RigHalf = 0.25f, RigRam = 0.12f;

    /// <summary>The most logs or blocks stacked on the bank.</summary>
    internal const int MostStacked = 12;

    /// <summary>The sites whose bridges are drawn as their works, found once for each change of what is being built (CLAUDE.md).</summary>
    private readonly List<Workplace> _bridgeSites = new();

    private SimWorld? _bridgeSitesOf;
    private (int Building, int Standing, int Count, int Terrain) _bridgeSitesAt;

    /// <summary>Those of them with a wood on their line or beside it: only these are dashed through the leaves (A53).</summary>
    private readonly HashSet<Workplace> _bridgeSitesUnderTrees = new();

    private readonly Dictionary<string, CanvasTexture?> _bridgeSheets = new();

    /// <summary>Whether this workplace is a bridge's site drawn as its works, so the site's box is not.</summary>
    internal bool IsAPaintedBridgeSite(Workplace workplace) => PaintsBuildings && IsABridgesWork(workplace);

    private static bool IsABridgesWork(Workplace workplace) =>
        workplace.Construction is { BridgeTo: not null, Demolishing: false, Repairing: false };

    private List<Workplace> BridgeSitesOf(SimWorld world)
    {
        (int, int, int, int) now = (world.BuildingGeneration, world.SettledStandingGeneration, world.Workplaces.Count, world.TerrainGeneration);
        if (!ReferenceEquals(_bridgeSitesOf, world) || _bridgeSitesAt != now)
        {
            _bridgeSitesOf = world;
            _bridgeSitesAt = now;
            _bridgeSites.Clear();
            _bridgeSites.AddRange(world.Workplaces.Where(IsABridgesWork));
            _bridgeSitesUnderTrees.Clear();
            _bridgeSitesUnderTrees.UnionWith(_bridgeSites.Where(site => AWoodIsBeside(world, site.Position, site.Construction!.BridgeTo!.Value)));
        }

        return _bridgeSites;
    }

    /// <summary>
    /// Whether this is a painted bridge's site out in the open, where no tree can hide it: its works are all there is to see, and the
    /// dashes that bring a site through the leaves (A53) would only lie across its deck.
    /// </summary>
    private bool IsABridgeSiteInTheOpen(SimWorld world, Workplace workplace) =>
        IsAPaintedBridgeSite(workplace) && BridgeSitesOf(world).Contains(workplace) && !_bridgeSitesUnderTrees.Contains(workplace);

    private static bool AWoodIsBeside(SimWorld world, Point near, Point far)
    {
        Vector2 from = InViewTiles(near), to = InViewTiles(far);
        int steps = Mathf.CeilToInt(from.DistanceTo(to) * 2f) + 1;
        for (int i = 0; i <= steps; i++)
        {
            Vector2 at = from.Lerp(to, i / (float)steps);
            for (int side = 0; side < 9; side++)
            {
                var tile = new GridPos(Mathf.FloorToInt(at.X + 0.5f) + (side % 3) - 1, Mathf.FloorToInt(at.Y + 0.5f) + (side / 3) - 1);
                if (world.Map.Contains(tile) && world.Map.TerrainAt(tile) == Terrain.Forest)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The site setting this standing bridge in stone, or null.</summary>
    internal Workplace? RebuildOf(SimWorld world, Bridge bridge)
    {
        foreach (Workplace site in BridgeSitesOf(world))
        {
            if (site.Construction is { RebuildsBridge: true, BridgeTo: Point far }
                && ((site.Position == bridge.Near && far == bridge.Far) || (site.Position == bridge.Far && far == bridge.Near)))
            {
                return site;
            }
        }

        return null;
    }

    private static int StepOf(ConstructionSite site) => (int)Mathf.Round(Mathf.Clamp(SiteShown(site), 0f, 1f) * 100f);

    /// <summary>What a new bridge's site is drawn from.</summary>
    internal static BridgeSignature BridgeSiteSignatureOf(Workplace site)
    {
        ConstructionSite plan = site.Construction!;
        Vector2 near = RoofRounded(InViewTiles(site.Position));
        return new BridgeSignature(near, RoofRounded(InViewTiles(plan.BridgeTo!.Value)), plan.Kind == BuildingKind.StoneBridge, Condition.Sound,
            BridgeSeedOf(near), BridgeWork.New, StepOf(plan));
    }

    /// <summary>What a standing bridge being set in stone is drawn from: the bridge as it is worn, and how far its site has come.</summary>
    private static BridgeSignature BridgeRebuildSignatureOf(Workplace site, Bridge bridge, Condition worn) =>
        BridgeSignatureOf(bridge, worn) with { Work = BridgeWork.Rebuild, Step = StepOf(site.Construction!) };

    /// <summary>For the probe: what the map draws a bridge's site from, over the bridge it rebuilds or over none.</summary>
    internal BridgeSignature WorksSignatureOf(SimWorld world, Workplace site, Bridge? standing) =>
        standing is null ? BridgeSiteSignatureOf(site) : BridgeRebuildSignatureOf(site, standing, world.ConditionOf(standing));

    /// <summary>For the probe: whether the painted leaves are over the village.</summary>
    internal bool CanopyIsOver => _paintedTrees && _treesShown;

    /// <summary>For the probe: a bridge it had laid, forgotten.</summary>
    internal void ForgetTheBridgeAt(Vector2 near) => _bridgeCache.Remove(near);

    /// <summary>The new bridges going up, drawn with the bridges, on the water and under everyone.</summary>
    private void DrawBridgeWorks(SimWorld world)
    {
        if (!PaintsBuildings)
        {
            return;
        }

        ulong frame = Engine.GetProcessFrames();
        foreach (Workplace site in BridgeSitesOf(world))
        {
            if (site.Construction is { RebuildsBridge: false, IsFinished: false })
            {
                BridgeSignature signature = BridgeSiteSignatureOf(site);
                BridgeCache held = CachedBridge(signature, () => BridgePiecesIn(world, signature));
                held.LastSeen = frame;
                DrawBridgeRuns(held, BridgeDeckOf(held.Signature.Stone));
            }
        }
    }

    /// <summary>Open ground with nothing standing on it, no wood, no boulders and in nobody's yard (A626): where a bridge's timber or stone may be stacked.</summary>
    internal static bool BankIsFree(SimWorld world, Vector2 at)
    {
        var tile = new GridPos(Mathf.FloorToInt(at.X + 0.5f), Mathf.FloorToInt(at.Y + 0.5f));
        return world.Map.Contains(tile) && world.Map.TerrainAt(tile) == Terrain.Grass && !world.StandsOn(tile) && world.Zones.PlotOwner(tile) == 0;
    }

    /// <summary>The tiles a new bridge's timber or stone is stacked on, found again only when what stands, the ground or the plots change (CLAUDE.md).</summary>
    private readonly HashSet<GridPos> _bridgeStackTiles = new();

    private (SimWorld?, int, int, int, int, int) _bridgeStackTilesAt;

    /// <summary>Whether a bridge's works are stacked on this tile (A626): a cart is not parked there.</summary>
    internal bool ABridgesStackIsOn(SimWorld world, GridPos tile)
    {
        (SimWorld?, int, int, int, int, int) now = (world, world.BuildingGeneration, world.SettledStandingGeneration, world.Workplaces.Count, world.TerrainGeneration, world.Zones.Edits);
        if (_bridgeStackTilesAt != now)
        {
            _bridgeStackTilesAt = now;
            _bridgeStackTiles.Clear();
            foreach (Workplace site in BridgeSitesOf(world))
            {
                Vector2 near = InViewTiles(site.Position), far = InViewTiles(site.Construction!.BridgeTo!.Value);
                float half = site.Construction.Kind == BuildingKind.StoneBridge ? StoneBridgeHalfWidth : BridgeHalfWidth;
                if (near == far || StackPlace(near, (far - near).Normalized(), half, at => BankIsFree(world, at)) is not (float back, float side))
                {
                    continue;
                }

                for (int i = 0; i <= 8; i++)
                {
                    for (int j = 0; j <= 8; j++)
                    {
                        Vector2 at = StackPoint(near, (far - near).Normalized(), half, back, side, i / 8f, j / 8f);
                        _bridgeStackTiles.Add(new GridPos(Mathf.FloorToInt(at.X + 0.5f), Mathf.FloorToInt(at.Y + 0.5f)));
                    }
                }
            }
        }

        return _bridgeStackTiles.Contains(tile);
    }

    /// <summary>A point of the ground a stack is given beside a bridge's near end: <paramref name="i"/> along it and <paramref name="j"/> out from the deck, 0 to 1.</summary>
    private static Vector2 StackPoint(Vector2 near, Vector2 along, float half, float back, float side, float i, float j) =>
        near + (along * Mathf.Lerp(-back - 0.75f, -back, i)) + (new Vector2(-along.Y, along.X) * side * Mathf.Lerp(half + 0.2f, half + 1.25f, j));

    /// <summary>
    /// Where a bridge's stack goes: how far back from its near end and on which side — right or left, by the end or further back, the first
    /// place that is dry and free; null where there is none.
    /// </summary>
    private static (float Back, float Side)? StackPlace(Vector2 near, Vector2 along, float half, Func<Vector2, bool> isFree)
    {
        foreach (float back in new[] { 0.45f, 0.05f, 0.9f, 1.35f })
        {
            foreach (float side in new[] { 1f, -1f })
            {
                if (Enumerable.Range(0, 25).All(k => isFree(StackPoint(near, along, half, back, side, (k % 5) / 4f, (k / 5) / 4f))))
                {
                    return (back, side);
                }
            }
        }

        return null;
    }

    internal CanvasTexture? BridgeSheetOf(string path)
    {
        if (path == BridgePlanksPath || path == BridgeSettsPath)
        {
            return BridgeDeckOf(path == BridgeSettsPath);
        }

        if (!_bridgeSheets.TryGetValue(path, out CanvasTexture? held))
        {
            _bridgeSheets[path] = held = LoadBridgeDeck(path);
        }

        return held;
    }

    // ------------------------------------------------------------------ the pieces (pure: the map and the probe read the same list)

    /// <summary>How far a stage running <paramref name="from"/> → <paramref name="to"/> has come, 0 to 1.</summary>
    private static float StageShare(float shown, float from, float to) => Mathf.Clamp((shown - from) / (to - from), 0f, 1f);

    /// <summary>
    /// ⭐⭐ The pieces a bridge's works are drawn with, in the view's tiles, in order. Pure. <paramref name="isFree"/> answers whether a
    /// point of the bank may have a stack on it.
    /// </summary>
    internal static List<RoofPiece> BridgeWorksDrawing(BridgeSignature s, Func<Vector2, bool> isWater, Func<Vector2, bool> isFree)
    {
        float len = s.Near.DistanceTo(s.Far);
        if (len < 0.05f)
        {
            return new List<RoofPiece>();
        }

        var kit = new WorksKit(s.Near, (s.Far - s.Near) / len, len, s.Seed, isWater, isFree);
        BridgeSignature sound = s with { Work = BridgeWork.None, Step = 0, Drawn = Condition.Sound };
        float shown = s.Step / 100f;
        if (s.Work == BridgeWork.New && !s.Stone)
        {
            WoodGoingUp(kit, BridgeDrawing(sound, isWater), shown);
        }
        else
        {
            StoneGoingUp(kit, BridgeDrawing(sound with { Stone = true }, isWater),
                s.Work == BridgeWork.Rebuild ? BridgeDrawing(sound with { Stone = false, Drawn = s.Drawn }, isWater) : null, shown);
        }

        return kit.Pieces;
    }

    private static void WoodGoingUp(WorksKit kit, List<RoofPiece> made, float shown)
    {
        const float hw = BridgeHalfWidth;
        float len = kit.Length;
        List<float> bents = made.Where(p => p.Part == "cap").Select(kit.Middle).ToList();
        int driven = PiecesShown(2 * bents.Count, shown, WoodFootingsBy, WoodPilesBy);
        int capped = PiecesShown(bents.Count, shown, 0.24f, WoodCapsBy);
        float beams = StageShare(shown, WoodCapsBy, WoodBeamsBy) * len;
        float boards = StageShare(shown, WoodBeamsBy, WoodBoardsBy) * len;
        float rails = StageShare(shown, WoodBoardsBy, 1f) * len;
        float[] lines = { -hw * 0.75f, 0f, hw * 0.75f };

        // The shadows on the water, under everything: the deck's as far as it is boarded, each long beam's past that.
        kit.DeckShadow(0f, boards, hw, BridgeLift);
        foreach (float c in lines)
        {
            kit.Shade("beam shadow", boards, beams, c - 0.05f, c + 0.05f, BridgeShadowWash with { A = 0.3f }, BridgeLift);
        }

        for (int i = 0; i < driven; i++)
        {
            kit.Ring("foam", bents[i / 2], (i % 2 == 0 ? -1f : 1f) * (hw + 0.04f), 0.12f, BridgeFoam);
        }

        kit.Stack(shown, 0.2f, 0.95f, hw, stone: false);
        kit.Footings(hw, PiecesShown(12, shown, 0f, WoodFootingsBy));
        if (shown < 1f)
        {
            kit.PegsAndCord(hw);
        }

        // The piles one by one, a cap on each pair.
        for (int i = 0; i < driven; i++)
        {
            kit.Square("works pile", WorksPart.Pile, bents[i / 2], (i % 2 == 0 ? -1f : 1f) * (hw + 0.04f), 0.09f);
        }

        for (int i = 0; i < capped; i++)
        {
            kit.BeamAcross("works cap", bents[i], -hw - 0.13f, hw + 0.13f, 0.065f, fresh: false);
        }

        // The raft and its frame, over the pile being driven, until the last bent has its cap.
        if (driven > 0 && shown < WoodCapsBy)
        {
            kit.Raft(bents[(driven - 1) / 2], ((driven - 1) % 2 == 0 ? -1f : 1f) * (hw + 0.04f));
        }

        // ⚠️ Only where no board covers them: a stage fading off the finished bridge would show them through its deck.
        foreach (float c in lines)
        {
            if (beams > boards)
            {
                kit.BeamAlong("works beam", boards, beams, c, 0.05f, fresh: true);
            }
        }

        // The deck is the finished bridge's own, laid from the near bank.
        kit.Take(made, p => p.Part is "board" or "board pen", 0f, boards, sheet: BridgePlanksPath);
        if (boards > 0f)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                kit.BeamAlong("works kerb", 0f, boards, side * (hw - 0.03f), 0.035f, fresh: false);
            }

            kit.BeamAcross("works sill", 0.05f, -hw - 0.05f, hw + 0.05f, 0.055f, fresh: false);
            if (boards >= len)
            {
                kit.BeamAcross("works sill", len - 0.05f, -hw - 0.05f, hw + 0.05f, 0.055f, fresh: false);
            }
        }

        // The posts and the rails between them, both sides together.
        foreach (float side in new[] { -1f, 1f })
        {
            float c = side * (hw - 0.03f);
            Color lit = Colors.White * FaceLight(kit.Across * side);
            List<float> posts = made.Where(p => p.Part == "post" && kit.MiddleAcross(p) * side > 0f).Select(kit.Middle).OrderBy(a => a).ToList();
            for (int p = 0; p + 1 < posts.Count && posts[p + 1] <= rails; p++)
            {
                kit.Shade("works rail shadow", posts[p], posts[p + 1], c - 0.035f, c + 0.035f, BridgeSmallShadow, 0.23f);
                kit.BeamAlong("works rail", posts[p], posts[p + 1], c, 0.04f, fresh: false, lit with { A = 1f });
            }

            foreach (float a in posts.Where(a => a <= rails))
            {
                kit.Square("works post", WorksPart.Peg, a, c, 0.055f, BridgeRail.Lightened(0.15f));
            }
        }
    }

    private static void StoneGoingUp(WorksKit kit, List<RoofPiece> stone, List<RoofPiece>? old, float shown)
    {
        const float hs = StoneBridgeHalfWidth;
        float len = kit.Length;
        List<float> piers = stone.Where(p => p.Part == "pier").Select(kit.Middle).Select(a => Mathf.Round(a * 100f) / 100f).Distinct().OrderBy(a => a).ToList();
        List<(float A0, float A1)> grounds = piers.Count > 0 ? piers.Select(a => (a - PierHalf, a + PierHalf)).ToList() : kit.BankFootings();
        int dug = PiecesShown(grounds.Count, shown, StoneFootingsBy, StoneRingsBy);
        int risen = PiecesShown(grounds.Count, shown, StoneRingsBy, StonePiersBy);
        int filled = PiecesShown(grounds.Count, shown, StoneArchesBy - 0.06f, StoneArchesBy + 0.04f);
        float arches = StageShare(shown, StonePiersBy, StoneArchesBy) * len;
        float first = StageShare(shown, StoneArchesBy, old is null ? StonePavedBy : StoneHalfBy) * len;
        float second = old is null ? first : StageShare(shown, StoneHalfBy, StonePavedBy) * len;
        float walls = StageShare(shown, StonePavedBy, 1f) * len;

        // The shadow of whatever deck there is: the stone's as far as it is paved across, the old one's past that.
        kit.DeckShadow(0f, second, hs, StoneBridgeLift);
        if (old is not null)
        {
            kit.Take(old, p => p.Part == "shadow", second, len, sheet: null, moved: new Vector2(0.13f, 0.17f) * BridgeLift);
        }

        kit.Stack(shown, 0.2f, 0.95f, hs, stone: true);
        if (old is null)
        {
            kit.Footings(hs, PiecesShown(12, shown, 0f, StoneFootingsBy));
        }
        else
        {
            // The old bridge's own footings, each end's until the stone has come to it.
            foreach (RoofPiece p in old.Where(p => p.Part is "footing" or "footing pen"))
            {
                if (kit.Middle(p) < len / 2f ? second <= 0f : second < len)
                {
                    kit.Pieces.Add(p);
                }
            }

            if (second > 0f)
            {
                kit.Footings(hs, second < len ? 6 : 12);
            }
        }

        if (shown < 1f)
        {
            kit.PegsAndCord(hs);
        }

        // Each pier's ground: ringed with stakes and baled dry, its stone built up inside; the ring drawn when the arches stand.
        for (int i = 0; i < dug; i++)
        {
            (float a0, float a1) = grounds[i];
            if (i >= filled)
            {
                kit.DugGround(a0, a1, hs, pointed: piers.Count > 0);
            }

            if (i < risen)
            {
                if (i < filled && piers.Count > 0)
                {
                    kit.CutwaterFoam(piers[i], hs);
                }

                kit.Pier(a0, a1, hs, pointed: piers.Count > 0, covered: second >= a1);
            }
        }

        // The old deck's piles and caps, each pair drawn once the stone is over it.
        if (old is not null)
        {
            foreach (RoofPiece p in old.Where(p => p.Part is "foam" or "pile shadow" or "pile" or "pile pen" or "cap" or "cap pen"))
            {
                if (kit.Middle(p) >= second)
                {
                    kit.Pieces.Add(p);
                }
            }
        }

        // The timber arches the stone is laid over: whole across a new bridge, along both sides of a standing one.
        if (arches > 0f && second < len)
        {
            float from = second;
            foreach (float c in old is null ? new[] { -0.34f, -0.12f, 0.12f, 0.34f } : new[] { -hs - 0.02f, hs + 0.02f })
            {
                if (arches - from > 0.02f)
                {
                    kit.BeamAlong("works arch", from, arches, c, 0.045f, fresh: true);
                }
            }

            for (float a = 0.15f; a < arches; a += 0.3f)
            {
                if (a < from)
                {
                    continue;
                }

                if (old is null)
                {
                    kit.BeamAcross("works lagging", a, -hs - 0.02f, hs + 0.02f, 0.035f, fresh: true);
                    continue;
                }

                foreach (float c in new[] { -hs - 0.02f, hs + 0.02f })
                {
                    kit.BeamAcross("works lagging", a, c - 0.1f, c + 0.1f, 0.035f, fresh: true);
                }
            }
        }

        // The old deck, each half of its width standing past where the stone has come on that half.
        if (old is not null)
        {
            foreach (string[] parts in new[]
            {
                new[] { "stringer" }, new[] { "board", "board pen", "broken" }, new[] { "kerb", "edge pen", "rail shadow", "rail ink", "rail", "post", "post pen", "sill ink", "sill" },
            })
            {
                foreach ((float come, float c0, float c1) in new[] { (first, -2f, 0f), (second, 0f, 2f) })
                {
                    if (come < len)
                    {
                        kit.Take(old, p => parts.Contains(p.Part), come, len + 1f, sheet: BridgePlanksPath, c0, c1);
                    }
                }
            }
        }

        // The setts, the finished bridge's own, from the near bank; the pen along their edges and across the end they have come to.
        kit.Take(stone, p => p.Part == "board", 0f, first, sheet: BridgeSettsPath, -2f, 0f);
        kit.Take(stone, p => p.Part == "board", 0f, second, sheet: BridgeSettsPath, 0f, 2f);
        foreach ((float come, float side) in new[] { (first, -1f), (second, 1f) })
        {
            if (come > 0f)
            {
                kit.Pen("paving edge", 0f, side * hs, come, side * hs, 1.6f);
                if (come < len)
                {
                    kit.Pen("paving end", come, 0f, come, side * hs, 1.6f);
                }
            }
        }

        if (first > second)
        {
            kit.Pen("paving seam", second, 0f, first, 0f, 1.4f);
        }

        // The walls along both sides, stone by stone.
        if (walls > 0f)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Color lit = Colors.White * FaceLight(kit.Across * side);
                float a = -0.05f;
                for (int k = 0; a < walls && a < len + 0.05f; k++)
                {
                    float next = Mathf.Min(k == 0 ? 0.3f : a + 0.34f, len + 0.05f);
                    next = len + 0.05f - next < 0.12f ? len + 0.05f : next;
                    kit.Box("works coping", (k & 1) == 0 ? WorksPart.CopingA : WorksPart.CopingB, a, next, side * (hs - 0.12f), side * (hs + 0.03f), lit with { A = 1f });
                    a = next;
                }
            }
        }
    }

    /// <summary>The bridge's own frame — along the span, across it — and the painted pieces laid in it.</summary>
    private sealed class WorksKit
    {
        private readonly Vector2 _near, _along;
        private readonly int _seed;
        private readonly Func<Vector2, bool> _isWater, _isFree;

        public WorksKit(Vector2 near, Vector2 along, float length, int seed, Func<Vector2, bool> isWater, Func<Vector2, bool> isFree)
        {
            (_near, _along, Length, _seed, _isWater, _isFree) = (near, along, length, seed, isWater, isFree);
            Across = new Vector2(-along.Y, along.X);
        }

        public float Length { get; }

        public Vector2 Across { get; }

        public List<RoofPiece> Pieces { get; } = new();

        private Vector2 At(float a, float c) => _near + (_along * a) + (Across * c);

        private float A(Vector2 p) => (p - _near).Dot(_along);

        private float C(Vector2 p) => (p - _near).Dot(Across);

        private bool Wet(float a, float c) => _isWater(At(a, c));

        private Vector2[] Quad(float a0, float a1, float c0, float c1) => new[] { At(a0, c0), At(a1, c0), At(a1, c1), At(a0, c1) };

        public float Middle(RoofPiece p) => (p.Points.Min(A) + p.Points.Max(A)) / 2f;

        public float MiddleAcross(RoofPiece p) => (p.Points.Min(C) + p.Points.Max(C)) / 2f;

        private void Paint(string part, Vector2[] points, Rect2 px, Vector2[] uv01, Color? tint)
        {
            var uvs = new Vector2[uv01.Length];
            for (int i = 0; i < uvs.Length; i++)
            {
                uvs[i] = new Vector2((px.Position.X + (px.Size.X * uv01[i].X)) / WorksSheetWide, (px.Position.Y + (px.Size.Y * uv01[i].Y)) / WorksSheetTall);
            }

            Pieces.Add(new RoofPiece(RoofPieceKind.Textured, part, points, tint ?? Colors.White, Uvs: uvs, Sheet: BridgeWorksPath));
        }

        private static readonly Vector2[] Corners = { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };

        /// <summary>A painted piece filling a rectangle of the frame; <paramref name="c0"/> past <paramref name="c1"/> turns it over.</summary>
        public void Box(string part, WorksPart what, float a0, float a1, float c0, float c1, Color? tint = null) =>
            Paint(part, Quad(a0, a1, c0, c1), WorksBox(what).Grow(-1f), Corners, tint);

        public void Square(string part, WorksPart what, float a, float c, float half, Color? tint = null) => Box(part, what, a - half, a + half, c - half, c + half, tint);

        /// <summary>A timber along the span: its painted ends kept their size, its length cut from the sheet's at the timber's own scale.</summary>
        public void BeamAlong(string part, float a0, float a1, float c, float half, bool fresh, Color? tint = null) =>
            Beam(part, (t, k) => At(Mathf.Lerp(a0, a1, t), c + (k * half)), a1 - a0, half, fresh, tint);

        public void BeamAcross(string part, float a, float c0, float c1, float half, bool fresh, Color? tint = null) =>
            Beam(part, (t, k) => At(a - (k * half), Mathf.Lerp(c0, c1, t)), c1 - c0, half, fresh, tint);

        private void Beam(string part, Func<float, float, Vector2> at, float length, float half, bool fresh, Color? tint)
        {
            if (length < 0.005f)
            {
                return;
            }

            Rect2 px = WorksBox(fresh ? WorksPart.Fresh : WorksPart.Old);
            const float end = 20f;
            float perTile = px.Size.Y / (2f * half);
            float ends = Mathf.Min(end / perTile / length, 0.5f);
            float middle = Mathf.Min(px.Size.X - (2f * end), Mathf.Max(8f, (length * perTile) - (2f * end)));
            float from = end + ((px.Size.X - (2f * end) - middle) * BridgeHash(Pieces.Count, 41, _seed));
            foreach ((float t0, float t1, float x0, float x1) in new[]
            {
                (0f, ends, 0f, end), (ends, 1f - ends, from, from + middle), (1f - ends, 1f, px.Size.X - end, px.Size.X),
            })
            {
                if (t1 - t0 > 1e-4f)
                {
                    Paint(part, new[] { at(t0, -1f), at(t1, -1f), at(t1, 1f), at(t0, 1f) }, new Rect2(px.Position.X + x0, px.Position.Y + 1f, x1 - x0, px.Size.Y - 2f), Corners, tint);
                }
            }
        }

        public void Pen(string part, float a0, float c0, float a1, float c1, float width) =>
            Pieces.Add(new RoofPiece(RoofPieceKind.Line, part, new[] { At(a0, c0), At(a1, c1) }, Ink, Width: width));

        public void Ring(string part, float a, float c, float r, Color colour)
        {
            var points = new Vector2[12];
            for (int k = 0; k < points.Length; k++)
            {
                points[k] = At(a, c) + (Vector2.Right.Rotated(Mathf.Tau * k / points.Length) * r);
            }

            Pieces.Add(new RoofPiece(RoofPieceKind.Line, part, points, colour, Width: 1.5f, Closed: true));
        }

        /// <summary>A rectangle's shadow, moved to the lower right by how high it stands, whatever the bridge's turn.</summary>
        public void Shade(string part, float a0, float a1, float c0, float c1, Color colour, float lift)
        {
            if (a1 - a0 > 0.01f)
            {
                Pieces.Add(new RoofPiece(RoofPieceKind.Fill, part, Quad(a0, a1, c0, c1).Select(p => p + (new Vector2(0.13f, 0.17f) * lift)).ToArray(), colour));
            }
        }

        public void DeckShadow(float a0, float a1, float half, float lift)
        {
            foreach (float grow in new[] { 0.05f, 0f, -0.05f })
            {
                Shade("shadow", a0, a1, -half - 0.06f - grow, half + 0.06f + grow, BridgeShadowWash, lift);
            }
        }

        /// <summary>A peg past each corner and the cord down both sides, as every site is strung.</summary>
        public void PegsAndCord(float half)
        {
            foreach (float c in new[] { -half - 0.12f, half + 0.12f })
            {
                Pieces.Add(new RoofPiece(RoofPieceKind.Line, "works cord", new[] { At(-0.1f, c), At(Length + 0.1f, c) }, SiteString, Width: 1.4f));
                Square("works peg", WorksPart.Peg, -0.1f, c, 0.06f);
                Square("works peg", WorksPart.Peg, Length + 0.1f, c, 0.06f);
            }
        }

        /// <summary>The footing stones either side of the deck's ends, where the finished bridge has its own, the near bank's first.</summary>
        public void Footings(float half, int count)
        {
            for (int i = 0; i < count; i++)
            {
                (int k, bool nearEnd) = (i % 6, i < 6);
                float a = (nearEnd ? 0f : Length) + ((nearEnd ? 1f : -1f) * (0.12f + (0.18f * (k / 2)) + (0.05f * BridgeHash(k, 3, _seed))));
                float c = (k % 2 == 0 ? -1f : 1f) * (half + 0.05f + (0.06f * BridgeHash(k, 5, _seed)));
                Square("works footing", k % 3 == 1 ? WorksPart.FootingB : WorksPart.FootingA, a, c, 0.09f + (0.045f * BridgeHash(k, 7, _seed)));
            }
        }

        /// <summary>
        /// The timber or stone brought and not yet used, on the near bank beside the way on, where <see cref="StackPlace"/> has room for it.
        /// </summary>
        public void Stack(float shown, float from, float to, float half, bool stone)
        {
            int count = (int)Mathf.Ceil(MostStacked * StageShare(shown, 0f, 0.05f) * (1f - StageShare(shown, from, to)));
            if (count <= 0)
            {
                return;
            }

            if (StackPlace(_near, _along, half, _isFree) is (float back, float side))
            {
                Lay(count, -back, side, half + 0.2f, stone);
            }
        }

        private void Lay(int count, float a1, float side, float c0, bool stone)
        {
            var laid = new List<(WorksPart What, float A0, float A1, float C0, float C1)>();
            for (int i = 0; i < count; i++)
            {
                if (stone)
                {
                    // Three rows of two, and three rows on them.
                    float a = a1 - 0.13f - (0.23f * (i % 3)) - (0.04f * (i / 6)), c = c0 + 0.18f + (0.35f * ((i / 3) % 2)) + (0.08f * (i / 6));
                    laid.Add((new[] { WorksPart.BlockA, WorksPart.BlockC, WorksPart.BlockB }[(i + (i / 3)) % 3], a - 0.105f, a + 0.105f, c - 0.16f, c + 0.16f));
                }
                else
                {
                    // Five logs side by side, four on them, three on those.
                    int row = i < 5 ? 0 : i < 9 ? 1 : 2;
                    float a = a1 - 0.08f - (0.135f * (i - (row == 0 ? 0 : row == 1 ? 5 : 9))) - (0.0675f * row), slip = 0.05f * BridgeHash(i, 43, _seed);
                    laid.Add((WorksPart.Log, a - 0.068f, a + 0.068f, c0 + slip, c0 + 0.98f + slip));
                }
            }

            // All the shadows, then all the things: the bottom row's in one wash under it.
            foreach ((WorksPart _, float x0, float x1, float y0, float y1) in laid.Take(stone ? 6 : 5))
            {
                Shade("stack shadow", x0, x1, side * y0, side * y1, BridgeSmallShadow with { A = 0.2f }, 0.4f);
            }

            foreach ((WorksPart what, float x0, float x1, float y0, float y1) in laid)
            {
                if (what == WorksPart.Log)
                {
                    // The sheet's log runs along x; here it lies across the span.
                    Paint("works stack", new[] { At(x1, side * y0), At(x1, side * y1), At(x0, side * y1), At(x0, side * y0) }, WorksBox(what).Grow(-1f), Corners, null);
                }
                else
                {
                    Box("works stack", what, x0, x1, side * y0, side * y1);
                }
            }
        }

        /// <summary>
        /// The raft with the pile-driving frame on it, its ram over the pile at (<paramref name="a"/>, <paramref name="c"/>): ahead of the
        /// pile, or behind it where the water ahead is too short; no water for it either side, the frame alone.
        /// </summary>
        public void Raft(float a, float c)
        {
            foreach (float way in new[] { 1f, -1f })
            {
                float x0 = a + (way * 0.2f), x1 = x0 + (way * RaftLong);
                bool floats = true;
                for (int i = 0; i <= 4 && floats; i++)
                {
                    for (int j = 0; j <= 4 && floats; j++)
                    {
                        floats = Wet(Mathf.Lerp(x0, x1, i / 4f), Mathf.Lerp(-RaftHalf, RaftHalf, j / 4f));
                    }
                }

                if (floats)
                {
                    Shade("raft shadow", Mathf.Min(x0, x1), Mathf.Max(x0, x1), -RaftHalf, RaftHalf, BridgeSmallShadow, 0.35f);
                    Box("works raft", WorksPart.Raft, x0, x1, -RaftHalf, RaftHalf);
                    Rig(a, c, way);
                    return;
                }
            }

            Rig(a, c, 1f);
        }

        private void Rig(float a, float c, float way) =>
            Box("works rig", WorksPart.Rig, a - (way * RigRam), a + (way * (RigLong - RigRam)), c - RigHalf, c + RigHalf);

        /// <summary>
        /// The two footings of a bridge with no pier: the ground at each bank from a little inland to the water's edge — or the middle of the
        /// span, if the line only clips the water. Each kept on its own half of the span.
        /// </summary>
        public List<(float A0, float A1)> BankFootings()
        {
            float w0 = -1f, w1 = -1f;
            for (float a = 0f; a <= Length; a += 0.05f)
            {
                if (Wet(a, 0f))
                {
                    w0 = w0 < 0f ? a : w0;
                    w1 = a;
                }
            }

            (w0, w1) = w0 < 0f ? (Length / 2f, Length / 2f) : (w0, w1);
            float middle = Length / 2f;
            float a1 = Mathf.Min(w0 + 0.05f, middle - 0.02f), b0 = Mathf.Max(w1 - 0.05f, middle + 0.02f);
            return new List<(float, float)> { (Mathf.Max(0f, a1 - 0.4f), a1), (b0, Mathf.Min(Length, b0 + 0.4f)) };
        }

        /// <summary>A pier's ground baled dry inside its ring of stakes — pointed up and down the stream, as the pier will be; a bank's, a box shored round.</summary>
        public void DugGround(float a0, float a1, float half, bool pointed)
        {
            float mid = (a0 + a1) / 2f;
            Vector2[] ring;
            if (pointed)
            {
                ring = new Vector2[]
                {
                    new(mid - RingHalf, -half), new(mid, -half - RingOut), new(mid + RingHalf, -half),
                    new(mid + RingHalf, half), new(mid, half + RingOut), new(mid - RingHalf, half),
                };
            }
            else
            {
                float s = Mathf.Min(0.08f, (a1 - a0) / 2f), o = half + 0.16f;
                ring = new Vector2[] { new(a0 - s, -o), new(a1 + s, -o), new(a1 + s, o), new(a0 - s, o) };
            }

            float wide = ring.Max(p => p.X) - ring.Min(p => p.X), tall = ring.Max(p => p.Y) - ring.Min(p => p.Y);
            Vector2 low = new(ring.Min(p => p.X), ring.Min(p => p.Y));
            Paint("works ground", ring.Select(p => At(p.X, p.Y)).ToArray(), WorksBox(WorksPart.Mud).Grow(-2f), ring.Select(p => new Vector2((p.X - low.X) / wide, (p.Y - low.Y) / tall)).ToArray(), null);
            int n = 0;
            for (int e = 0; e < ring.Length; e++)
            {
                Vector2 from = ring[e], to = ring[(e + 1) % ring.Length];
                int stakes = Math.Max(1, Mathf.RoundToInt(from.DistanceTo(to) / StakesApart));
                for (int j = 0; j < stakes; j++)
                {
                    Vector2 p = from.Lerp(to, j / (float)stakes);
                    Square("works stake", (WorksPart)((int)WorksPart.StakeA + (int)(BridgeHash(n++, 47, _seed) * 2.99f)), p.X, p.Y, 0.062f);
                }
            }
        }

        /// <summary>A pier's stone: its top under the deck, and a cutwater each side, lit by the way it faces. A bank's footing has no cutwater.</summary>
        public void Pier(float a0, float a1, float half, bool pointed, bool covered)
        {
            if (pointed)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    Color lit = Colors.White * FaceLight(Across * side);
                    Vector2[] nose = { new(a0, half - 0.05f), new(a1, half - 0.05f), new(a1, half + 0.1f), new((a0 + a1) / 2f, half + CutwaterOut), new(a0, half + 0.1f) };
                    Pieces.Add(new RoofPiece(RoofPieceKind.Fill, "works pier shadow", nose.Select(p => At(p.X, p.Y * side) + new Vector2(0.06f, 0.08f)).ToArray(), BridgeSmallShadow));
                    Box("works nose", WorksPart.Nose, a0 - 0.02f, a1 + 0.02f, side * (half + CutwaterOut + 0.03f), side * (half - 0.07f), lit with { A = 1f });
                }
            }

            // Its top only until the setts are over it (the beams' own rule).
            if (!covered)
            {
                Box("works pier", WorksPart.Pier, a0, a1, -half, half);
            }
        }

        /// <summary>The foam along a cutwater's point, once its ring is gone.</summary>
        public void CutwaterFoam(float a, float half)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 root = At(a, side * half);
                Pieces.Add(new RoofPiece(RoofPieceKind.Line, "foam",
                    new[] { At(a - PierHalf, side * (half + 0.1f)), At(a, side * (half + CutwaterOut)), At(a + PierHalf, side * (half + 0.1f)) }
                        .Select(p => root + ((p - root) * 1.18f)).ToArray(), BridgeFoam, Width: 1.5f));
            }
        }

        /// <summary>
        /// The finished bridge's own pieces that lie between <paramref name="a0"/> and <paramref name="a1"/> along the span and
        /// <paramref name="c0"/> and <paramref name="c1"/> across it, each cut exactly there with its painting. A closed pen (round a post)
        /// is kept or left whole, by its middle. <paramref name="moved"/>: how far the pieces lie off the frame (a shadow).
        /// </summary>
        public void Take(List<RoofPiece> from, Func<RoofPiece, bool> which, float a0, float a1, string? sheet, float c0 = -2f, float c1 = 2f, Vector2 moved = default)
        {
            if (a1 - a0 < 1e-4f)
            {
                return;
            }

            foreach (RoofPiece whole in from.Where(which))
            {
                RoofPiece p = moved == default ? whole : whole with { Points = whole.Points.Select(q => q - moved).ToArray() };
                RoofPiece? cut = p.Kind switch
                {
                    RoofPieceKind.Line when p.Closed => Middle(p) >= a0 && Middle(p) <= a1 && MiddleAcross(p) >= c0 && MiddleAcross(p) <= c1 ? p : null,
                    RoofPieceKind.Line or RoofPieceKind.Lines => CutLines(p, a0, a1, c0, c1),
                    _ => CutQuad(p, a0, a1, c0, c1),
                };
                if (cut is not null)
                {
                    Pieces.Add(cut with
                    {
                        Points = moved == default ? cut.Points : cut.Points.Select(q => q + moved).ToArray(),
                        Sheet = cut.Kind == RoofPieceKind.Textured ? sheet : null,
                    });
                }
            }
        }

        private RoofPiece? CutQuad(RoofPiece p, float a0, float a1, float c0, float c1)
        {
            // Every quad of a bridge is laid (a0, c0), (a1, c0), (a1, c1), (a0, c1) in its frame.
            float pa0 = A(p.Points[0]), pa1 = A(p.Points[1]), pc0 = C(p.Points[0]), pc1 = C(p.Points[3]);
            float t0 = Mathf.Clamp((a0 - pa0) / (pa1 - pa0), 0f, 1f), t1 = Mathf.Clamp((a1 - pa0) / (pa1 - pa0), 0f, 1f);
            float s0 = (c0 - pc0) / (pc1 - pc0), s1 = (c1 - pc0) / (pc1 - pc0);
            (s0, s1) = (Mathf.Clamp(Mathf.Min(s0, s1), 0f, 1f), Mathf.Clamp(Mathf.Max(s0, s1), 0f, 1f));
            if ((t1 - t0) * Mathf.Abs(pa1 - pa0) < 1e-4f || (s1 - s0) * Mathf.Abs(pc1 - pc0) < 1e-4f)
            {
                return null;
            }

            Vector2 On(Vector2[] corner, float t, float s) => corner[0].Lerp(corner[1], t).Lerp(corner[3].Lerp(corner[2], t), s);
            Vector2[] Cut(Vector2[] corner) => new[] { On(corner, t0, s0), On(corner, t1, s0), On(corner, t1, s1), On(corner, t0, s1) };
            return p with { Points = Cut(p.Points), Uvs = p.Uvs is null ? null : Cut(p.Uvs) };
        }

        private RoofPiece? CutLines(RoofPiece p, float a0, float a1, float c0, float c1)
        {
            // Each segment runs along the span or across it: the box cuts it by its two ends.
            var kept = new List<Vector2>();
            for (int i = 0; i + 1 < p.Points.Length; i += 2)
            {
                (float xa, float xc, float ya, float yc) = (A(p.Points[i]), C(p.Points[i]), A(p.Points[i + 1]), C(p.Points[i + 1]));
                if (Mathf.Max(xa, ya) < a0 || Mathf.Min(xa, ya) > a1 || Mathf.Max(xc, yc) < c0 || Mathf.Min(xc, yc) > c1)
                {
                    continue;
                }

                (xa, xc, ya, yc) = (Mathf.Clamp(xa, a0, a1), Mathf.Clamp(xc, c0, c1), Mathf.Clamp(ya, a0, a1), Mathf.Clamp(yc, c0, c1));
                if (Mathf.Abs(xa - ya) + Mathf.Abs(xc - yc) > 1e-3f)
                {
                    kept.Add(At(xa, xc));
                    kept.Add(At(ya, yc));
                }
            }

            return kept.Count == 0 ? null : p with { Points = kept.ToArray() };
        }
    }
}
