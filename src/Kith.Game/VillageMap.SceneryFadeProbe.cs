using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>
    /// ⭐ The probe's <c>scenery fade:</c> line (A433, <c>scenery-fade.md §5</c>) — printed with the people's lines, after
    /// <c>ground fade:</c>. The spec's numbers: what left shows whole at the change, half at half, none at 2.25 ticks — the ground's
    /// curve; a seam mined out keeps its rocks and a felled wood its bush, each in a mesh made once; nothing kept for a wood with
    /// no bush, for the inked look's rocks, headless, or across a fresh map; a finished mesh reused, never a new one.
    /// </summary>
    /// <remarks>
    /// The probe's valley is changed with <c>map.SetTerrain</c> and put back, as <c>tree motion:</c> does. ⚠️ Nothing is drawn
    /// headless (D340): what a frame would draw is the departures kept and their meshes, read here.
    /// </remarks>
    private string TheSceneryFadeHolds()
    {
        if (_world is not SimWorld world)
        {
            return "[widths] scenery fade: ⛔ no world to draw";
        }

        GeneratedMap map = world.Map;
        var faults = new List<string>();
        var changed = new Dictionary<GridPos, Terrain>();
        bool wasOn = _watercolour;
        try
        {
            // The curve: whole at the change, half at half, gone at 2.25 ticks and after.
            if (SceneryShownAfter(0) != 1f || Mathf.Abs(SceneryShownAfter(1.125) - 0.5f) > 1e-4f || SceneryShownAfter(2.25) != 0f || SceneryShownAfter(double.PositiveInfinity) != 0f)
            {
                faults.Add($"shown {SceneryShownAfter(0):F2}, {SceneryShownAfter(1.125):F2}, {SceneryShownAfter(2.25):F2} at 0, 1.125 and 2.25 ticks (want 1, 0.5, 0)");
            }

            ShowWatercolour(true);
            _sceneryOf = null;
            Refresh();
            if (!_paintedNodes || !_nodeBands.TryGetValue(Terrain.Rock, out int stoneBand))
            {
                return "[widths] scenery fade: ⛔ the painted deposits are not on with the watercolour — no rocks to fade";
            }

            GridPos bushed = Find(i => map.Tiles[i] == Terrain.Forest && HasBush(i), null);
            GridPos bare = Find(i => map.Tiles[i] == Terrain.Forest && !HasBush(i), null);
            GridPos seam = Find(i => map.Tiles[i] == Terrain.Rock && (_faceShadow.Length <= i || !_faceShadow[i]), null);
            GridPos seam2 = Find(i => map.Tiles[i] == Terrain.Rock && (_faceShadow.Length <= i || !_faceShadow[i]), seam);

            // Headless, without the probe's switch: nothing kept, as nothing is drawn.
            _sceneryFadeForTheProbe = false;
            int started = SceneryDepartures;
            Set(bushed, Terrain.Grass);
            Refresh();
            if (SceneryDepartures != started || _departures.Count != 0)
            {
                faults.Add($"headless without the probe a felled bush kept {SceneryDepartures - started} (want 0)");
            }

            Set(bushed, Terrain.Forest);
            Refresh();
            _sceneryFadeForTheProbe = true;

            // A seam tile mined out: its rocks kept, in a mesh made once, as many vertices as its chunk drew.
            started = SceneryDepartures;
            Set(seam, Terrain.Grass);
            Refresh();
            var rocks = new MeshBuilder();
            PaintedNodes(rocks, seam, stoneBand, worked: false);
            Departure? stone = _departures.Count == 1 ? _departures[0] : null;
            if (SceneryDepartures != started + 1 || stone is null || stone.Bush || stone.Tile != seam || Vertices(stone.Mesh) != rocks.VertexCount || rocks.VertexCount == 0)
            {
                faults.Add($"a seam mined out: {SceneryDepartures - started} kept, a bush {stone?.Bush}, at {stone?.Tile} (want {seam}), {Vertices(stone?.Mesh)} vertices (want {rocks.VertexCount})");
            }

            // A wood with a bush felled: the bush kept; a wood without one: nothing.
            started = SceneryDepartures;
            Set(bushed, Terrain.Grass);
            Refresh();
            // ⭐ A560: with the watercolour on and the bush painted, the painted bush fades, one sprite; off, A298's drawn one.
            var bush = new MeshBuilder();
            bool painted = PaintsTheBerries;
            if (painted)
            {
                PaintedBush(bush, new Vector2(bushed.X, bushed.Y), Scramble(bushed.X, bushed.Y));
            }
            else
            {
                BerryPatch(bush, new Vector2(bushed.X, bushed.Y), Scramble(bushed.X, bushed.Y), BerryRadiusTiles(), BerryMark);
            }

            Departure? leaving = _departures.Count == 2 ? _departures[1] : null;
            if (SceneryDepartures != started + 1 || leaving is null || !leaving.Bush || leaving.Tile != bushed || Vertices(leaving.Mesh) != bush.VertexCount || leaving.Painted != painted)
            {
                faults.Add($"a bush's wood felled: {SceneryDepartures - started} kept, a bush {leaving?.Bush}, painted {leaving?.Painted}, {Vertices(leaving?.Mesh)} vertices (want 1, True, {painted}, {bush.VertexCount})");
            }

            started = SceneryDepartures;
            Set(bare, Terrain.Grass);
            Refresh();
            if (SceneryDepartures != started)
            {
                faults.Add($"a wood with no bush felled kept {SceneryDepartures - started} (want 0)");
            }

            // The seam's tile coming back mid-fade: the new rocks are the chunk's, the old ones go on fading.
            started = SceneryDepartures;
            Set(seam, Terrain.Rock);
            Refresh();
            if (SceneryDepartures != started || _departures.Count != 2)
            {
                faults.Add($"a tile come back: {SceneryDepartures - started} kept, {_departures.Count} still fading (want 0, 2)");
            }

            // Let go at the fade's end, and not before; the meshes kept for the next, which makes none.
            double from = stone?.Start ?? 0;
            LetTheDeparturesGo(from + GroundFadeTicks - 0.01);
            int before = _departures.Count;
            LetTheDeparturesGo(from + GroundFadeTicks);
            int after = _departures.Count, free = _departureMeshesFree.Count, made = SceneryDepartureMeshesMade;
            Set(seam2, Terrain.Grass);
            Refresh();
            if (before != 2 || after != 0 || free < 2 || SceneryDepartureMeshesMade != made || _departures.Count != 1)
            {
                faults.Add($"let go: {before} fading just before the end, {after} at it, {free} meshes kept, {SceneryDepartureMeshesMade - made} made for the next (want 2, 0, 2 or more, 0)");
            }

            // A fresh map snaps.
            _sceneryOf = null;
            Refresh();
            if (_departures.Count != 0)
            {
                faults.Add($"a fresh map kept {_departures.Count} fading (want 0)");
            }

            // The inked look keeps its cut: its rocks are discs, not the painted ones.
            ShowWatercolour(false);
            _sceneryOf = null;
            Refresh();
            started = SceneryDepartures;
            Set(seam2, Terrain.Rock);
            Refresh();
            Set(seam2, Terrain.Grass);
            Refresh();
            if (SceneryDepartures != started)
            {
                faults.Add($"the inked look's rocks kept {SceneryDepartures - started} (want 0)");
            }

            return faults.Count == 0
                ? $"[widths] scenery fade: ✅ a seam mined out keeps its rocks and a felled wood its bush, each in a mesh made once of its chunk's own vertices ({rocks.VertexCount} and {bush.VertexCount}), shown whole, half at half, gone at 2.25 ticks, the ground's curve; a wood with no bush, the inked look's rocks and a headless run keep nothing; a tile come back leaves the old fading; let go at the end, its mesh reused; a fresh map snaps"
                : $"[widths] scenery fade: ⛔ {string.Join("; ", faults)}";
        }
        catch (System.Exception e)
        {
            return $"[widths] scenery fade: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
        finally
        {
            foreach ((GridPos tile, Terrain was) in changed)
            {
                map.SetTerrain(tile, was);
            }

            _sceneryFadeForTheProbe = false;
            ForgetTheDepartures();
            ShowWatercolour(wasOn);
            _sceneryOf = null;
            RefreshTheScenery(world);
            _sceneryAtGeneration = world.TerrainGeneration;
        }

        void Refresh() => RefreshTheScenery(world, generation: _sceneryAtGeneration + 1);

        void Set(GridPos tile, Terrain to)
        {
            changed.TryAdd(tile, map.TerrainAt(tile));
            map.SetTerrain(tile, to);
        }

        bool HasBush(int i) => Scramble(map.MinX + (i % map.Width) + ForageSalt, map.MinY + (i / map.Width) - ForageSalt) % TilesPerBerryPatch == 0;

        static int Vertices(ArrayMesh? mesh) => mesh is null || mesh.GetSurfaceCount() == 0 ? -1 : mesh.SurfaceGetArrayLen(0);

        GridPos Find(System.Func<int, bool> wanted, GridPos? not)
        {
            for (int i = 0; i < map.Tiles.Count; i++)
            {
                var tile = new GridPos(map.MinX + (i % map.Width), map.MinY + (i / map.Width));
                if (wanted(i) && tile != not)
                {
                    return tile;
                }
            }

            throw new System.InvalidOperationException("the probe's valley has no tile to change");
        }
    }
}
