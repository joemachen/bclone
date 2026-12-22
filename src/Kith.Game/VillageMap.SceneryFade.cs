using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE SCENERY'S FADE (A433, <c>specs/scenery-fade.md</c>; Joe's F1, *"Yes, all four"*). A seam tile mined out and a berry
/// bush's wood felled re-mesh their chunk without them — gone in a frame, while the ground under them fades over
/// <see cref="GroundFadeTicks"/> (A300). Now what left is kept a little longer: at the change, <see cref="RefreshTheScenery"/>'s
/// diff hands the tile here, and the rocks or the bush it drew are laid into a small mesh of their own, <b>once</b>; each frame
/// draws that mesh with an alpha off the ground's own curve, so the rocks and the floor under them reach grass together. Nothing is
/// rebuilt per frame (CLAUDE.md): the frame reads the clock. A pause holds it and the game's speed scales it, as the ground's does.
/// </remarks>
public partial class VillageMap
{
    /// <summary>One thing leaving: its tile, whether it is a bush (else a seam's rocks), when it left, and its mesh, built once.</summary>
    private sealed record Departure(GridPos Tile, bool Bush, double Start, ArrayMesh Mesh, bool Painted = false);

    private readonly List<Departure> _departures = new();

    /// <summary>
    /// Meshes whose departure has finished, kept for the next: a mesh handed to the canvas must outlive the frame that drew
    /// it, so none is freed — a finished one is reused, never drawn again until it holds a new departure.
    /// </summary>
    private readonly Stack<ArrayMesh> _departureMeshesFree = new();

    private readonly MeshBuilder _departing = new();

    /// <summary>The probe's switch: a headless run draws nothing, so departures are kept there only when the probe asks.</summary>
    private bool _sceneryFadeForTheProbe;

    /// <summary>How many departures have started and how many meshes were ever made for them — for the probe.</summary>
    internal int SceneryDepartures { get; private set; }

    internal int SceneryDepartureMeshesMade { get; private set; }

    /// <summary>Whether a change of ground keeps what left: a window to draw in, or the probe.</summary>
    private bool SceneryFadeOn => _sceneryFadeForTheProbe || DisplayServer.GetName() != "headless";

    /// <summary>Pure: how much of what left still shows, <paramref name="ticks"/> after — the ground's curve run the other way.</summary>
    internal static float SceneryShownAfter(double ticks) => 1f - GroundFadeAfter(ticks);

    /// <summary>Everything leaving dropped: a fresh map (a load, a founding) snaps, as the ground's fade does.</summary>
    private void ForgetTheDepartures()
    {
        foreach (Departure d in _departures)
        {
            _departureMeshesFree.Push(d.Mesh);
        }

        _departures.Clear();
    }

    /// <summary>
    /// A tile's ground changed, <paramref name="was"/> → <paramref name="now"/> — from <see cref="RefreshTheScenery"/>'s diff, the
    /// map already changed and the faces not yet re-read. A seam's painted rocks (a kind with a band, to one without) and a wood's
    /// berry bush (the woods' own hash, as <see cref="BuildChunk"/> asks it) are laid into a mesh of their own, to fade.
    /// </summary>
    private void NoteTheDeparture(GeneratedMap map, int index, Terrain was, Terrain now, float berryRadius)
    {
        if (!SceneryFadeOn || _world is null)
        {
            return;
        }

        double start = _world.Tick + _alpha;
        LetTheDeparturesGo(start);
        var tile = new GridPos(map.MinX + (index % map.Width), map.MinY + (index / map.Width));
        if (_paintedNodes && _nodeBands.TryGetValue(was, out int band) && !_nodeBands.ContainsKey(now))
        {
            _departing.Clear();
            PaintedNodes(_departing, tile, band, worked: _faceShadow.Length > index && _faceShadow[index]);
            Keep(bush: false);
        }

        if (was == Terrain.Forest && now != Terrain.Forest && Scramble(tile.X + ForageSalt, tile.Y - ForageSalt) % TilesPerBerryPatch == 0)
        {
            _departing.Clear();
            bool painted = PaintsTheBerries; // ⭐ A560: a painted bush fades as itself
            if (painted)
            {
                PaintedBush(_departing, new Vector2(tile.X, tile.Y), Scramble(tile.X, tile.Y));
            }
            else
            {
                BerryPatch(_departing, new Vector2(tile.X, tile.Y), Scramble(tile.X, tile.Y), berryRadius, BerryMark);
            }

            Keep(bush: true, painted);
        }

        void Keep(bool bush, bool painted = false)
        {
            if (!_departureMeshesFree.TryPop(out ArrayMesh? mesh))
            {
                mesh = new ArrayMesh();
                SceneryDepartureMeshesMade++;
            }

            mesh.ClearSurfaces();
            _departing.AddSurfaceTo(mesh);
            _departures.Add(new Departure(tile, bush, start, mesh, painted));
            SceneryDepartures++;
        }
    }

    /// <summary>The departures whose fade has ended, let go and their meshes kept for the next.</summary>
    private void LetTheDeparturesGo(double now)
    {
        for (int i = _departures.Count - 1; i >= 0; i--)
        {
            if (now - _departures[i].Start >= GroundFadeTicks)
            {
                _departureMeshesFree.Push(_departures[i].Mesh);
                _departures.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// The seams' rocks leaving, over the chunks' own (<see cref="DrawThePaintedNodes"/>): the season's atlas, and the next one
    /// over it at the turn's share while a season turns, as the chunks are drawn.
    /// </summary>
    private void DrawTheDepartingRocks(CanvasTexture under, CanvasTexture? over, float overAlpha)
    {
        if (_departures.Count == 0 || _world is null)
        {
            return;
        }

        double now = _world.Tick + _alpha;
        LetTheDeparturesGo(now);
        Transform2D toScreen = TileToScreen();
        Rid canvas = GetCanvasItem();
        foreach (Departure d in _departures)
        {
            if (d.Bush)
            {
                continue;
            }

            float shown = SceneryShownAfter(now - d.Start);
            RenderingServer.CanvasItemAddMesh(canvas, d.Mesh.GetRid(), toScreen, Colors.White with { A = shown }, under.GetRid());
            if (over is not null && overAlpha > 0f)
            {
                RenderingServer.CanvasItemAddMesh(canvas, d.Mesh.GetRid(), toScreen, Colors.White with { A = shown * overAlpha }, over.GetRid());
            }
        }
    }

    /// <summary>The bushes leaving, over the berries' chunks — leaves, shade and berries thinning together.</summary>
    private void DrawTheDepartingBushes()
    {
        if (_departures.Count == 0 || _world is null)
        {
            return;
        }

        double now = _world.Tick + _alpha;
        LetTheDeparturesGo(now);
        Transform2D toScreen = TileToScreen();
        Rid canvas = GetCanvasItem();
        foreach (Departure d in _departures)
        {
            if (d.Bush && d.Painted && TrunkAndBush().Bush is Texture2D painting)
            {
                RenderingServer.CanvasItemAddMesh(canvas, d.Mesh.GetRid(), toScreen, Colors.White with { A = SceneryShownAfter(now - d.Start) }, painting.GetRid());
            }
            else if (d.Bush)
            {
                RenderingServer.CanvasItemAddMesh(canvas, d.Mesh.GetRid(), toScreen, Colors.White with { A = SceneryShownAfter(now - d.Start) });
            }
        }
    }
}
