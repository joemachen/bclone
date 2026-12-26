using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>What the probe's <c>portrait:</c> line poses on the map (A262, `specs/building-portrait.md §5`).</remarks>
public partial class VillageMap
{
    /// <summary>
    /// Pose the map painting, and a painted building laid at <paramref name="at"/> as the map lays one — a granary's roof. The
    /// map's own cache holds it, so a card asks exactly what the map would draw. <see cref="UnposeThePainting"/> takes it away.
    /// </summary>
    internal RoofCache PoseAPaintedBuildingAt(Point at, float wide, float deep, ushort facing)
    {
        _probeWatercolourWas ??= _watercolour;
        _watercolour = true;
        Vector2 tile = RoofRounded(TileOf(at));
        return CachedRoof(new RoofSignature(RoofOf(StoreKind.Granary)!.Value, tile, wide, deep, facing, GranaryColour, false, null, tile, 7));
    }

    /// <summary>
    /// ⭐ A642: every kind of building the map paints — each version, in its own roof, slate and tile, sound and fallen in — drawn into a
    /// card's picture: every painted run of it in the painting the map draws it in. Counts the buildings and their painted runs, and
    /// names the first few that differ.
    /// </summary>
    internal (int Kinds, int Buildings, int Runs, List<string> Faults) TheCardDrawsThemAll(SimWorld world, BuildingPortrait card)
    {
        var faults = new List<string>();
        int kinds = 0, buildings = 0, runs = 0;
        foreach ((string name, RoofLook look, Color colour, int wide, int deep) in EveryKindPainted(world))
        {
            kinds++;
            foreach ((string what, RoofSignature signature) in EveryLookOf(name, look, colour, wide * 0.8f, deep * 0.8f))
            {
                RoofCache held = CachedRoof(signature);
                _roofCache.Remove(signature.At);
                buildings++;
                foreach ((RoofRun run, CanvasTexture? drawnIn) in card.DrawnFor(this, held))
                {
                    if (run.Material is null && run.Sheet is null)
                    {
                        continue;
                    }

                    runs++;
                    if (drawnIn is null || drawnIn != PaintingOf(run))
                    {
                        faults.Add($"{what}: {run.Sheet ?? run.Material.ToString()} drawn in {(drawnIn is null ? "no painting" : "another")}");
                    }
                }
            }
        }

        return (kinds, buildings, runs, faults);
    }

    /// <summary>Every kind of building the map paints as a building: the catalogue's own, the wells, and the founders' cart.</summary>
    internal IEnumerable<(string Name, RoofLook Look, Color Colour, int Wide, int Deep)> EveryKindPainted(SimWorld world)
    {
        foreach (BuildingKind kind in System.Enum.GetValues<BuildingKind>())
        {
            if (world.BuildingsCatalog.Has((int)kind)
                && (kind is BuildingKind.Well or BuildingKind.Fountain ? (RoofOf(kind), WellColour) : StandsAs(world, kind)) is (RoofLook look, Color colour))
            {
                (int wide, int deep) = world.ExtentOf(kind);
                yield return (kind.ToString(), look, colour, wide, deep);
            }
        }

        yield return ("the founders' cart", RoofOf(StoreKind.Cart)!.Value, ColourOf(StoreKind.Cart), 1, 1);
    }

    /// <summary>A kind as it may stand, far off the map: each version it has, in each roof it may wear, sound and fallen in.</summary>
    internal static IEnumerable<(string What, RoofSignature Signature)> EveryLookOf(string name, RoofLook own, Color colour, float wide, float deep)
    {
        var at = new Vector2(-9300f, -9300f);
        var grounds = new Dictionary<int, GridPos>();
        for (int x = 0; grounds.Count < VersionsOfAKind; x++)
        {
            grounds.TryAdd(VersionOf(new GridPos(x, 11)), new GridPos(x, 11));
        }

        foreach ((int version, GridPos ground) in grounds.OrderBy(g => g.Key))
        {
            foreach (Goods? roof in own.Form == RoofForm.Roof ? new Goods?[] { null, Goods.Slate, Goods.RoofTiles } : new Goods?[] { null })
            {
                RoofLook look = LaidAnewIn(own, roof);
                Color paint = roof is null ? colour : RoofPaintOf(colour, look, roof);
                foreach (bool ruin in new[] { false, true })
                {
                    yield return ($"{name} {(char)('A' + version)}{(roof is Goods g ? $" in {g}" : string.Empty)}{(ruin ? ", fallen in" : string.Empty)}",
                        new RoofSignature(look, at, wide, deep, 0, ruin ? Weathered(paint, Condition.Ruin) : paint, ruin, null, at, 4, default, ground));
                }
            }
        }
    }

    /// <summary>Turn the posed painting off or on — a card should follow the map (rectangles when it is off).</summary>
    internal void PoseThePainting(bool on) => _watercolour = on;

    /// <summary>Take the posed building away and put the tick back as it was.</summary>
    internal void UnposeThePainting(RoofCache posed)
    {
        _roofCache.Remove(posed.Signature.At);
        _watercolour = _probeWatercolourWas ?? _watercolour;
        _probeWatercolourWas = null;
    }

    private bool? _probeWatercolourWas;
}
