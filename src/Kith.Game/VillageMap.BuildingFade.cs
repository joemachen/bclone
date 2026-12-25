using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE BUILDINGS' FADE (A388, `specs/field-fade.md §6`; Joe, on the fields' fade: <i>"looks good. proceed as planned"</i>). What
/// was left switching in one frame on the buildings, after the fields (A387):
/// <list type="bullet">
/// <item><b>A building finished</b> appeared at a stroke where its site had been. Now it fades in over
/// <see cref="FieldFadeTicks"/> from the tick the sim raised it (<c>RaisedAtTick</c>, saved, so a load mid-fade carries on).</item>
/// <item><b>A building's look changing where it stands</b> — a yard's or a pile's stock passing a level, the cemetery's season, a
/// house raised a tier, a stone bridge over a wooden one, its wear — was laid again and drawn new at once. Now the old look's
/// runs are kept with the new (<c>RoofCache.Was</c>) and drawn over it, fading out: the roof cache already lays a look once
/// and keeps it (CLAUDE.md), so the old one is simply not let go until it has faded.</item>
/// <item><b>An emptied house</b> went to a quarter at a stroke; now it fades there, and back if a family moves in.</item>
/// </list>
/// All on game time (<c>Tick + _alpha</c>): a pause holds a fade, the game's speed scales it.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The raise each building was first seen with, by the sim's own object; a building seen again with a later raise was rebuilt where it stood, and crossfades instead (never hashed).</summary>
    private readonly Dictionary<object, ulong> _firstRaiseSeen = new(ReferenceEqualityComparer.Instance);

    private readonly Dictionary<int, (float From, float To, double Start)> _homesShown = new();
    private SimWorld? _buildingFadesOf;

    /// <summary>The fade's clock: the tick and the share of the way to the next.</summary>
    private double FadeNow => _world is null ? 0.0 : _world.Tick + _alpha;

    /// <summary>A new or loaded world starts with nothing fading.</summary>
    private void ForgetTheBuildingFadesIfTheWorldChanged()
    {
        if (!ReferenceEquals(_buildingFadesOf, _world))
        {
            _buildingFadesOf = _world;
            _firstRaiseSeen.Clear();
            _homesShown.Clear();
            _siteStoodOn.Clear();
            _raisedFromSite.Clear();
        }
    }

    /// <summary>The last site drawn as its frame on each ground, by its id — and, once its building stands, the building it became.</summary>
    private readonly Dictionary<GridPos, int> _siteStoodOn = new();
    private readonly Dictionary<object, int> _raisedFromSite = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// ⭐ The number a building's yard is laid out by: its own — or its site's, if it was watched going up here (A622). ⚠️ The sim gives the
    /// finished building a new id, and with the door in the middle of the long wall the id picks the end the roof stands at
    /// (<see cref="LayoutOf"/>), so half of such buildings would have jumped to the plot's other end on the day they were done. Nobody saw it
    /// while no trade's site was drawn as its frame. A barn and a trading post are a store and a workplace on one ground: both ask, and both are told. ⚠️ Not saved: a village loaded again lays every building out by its own id.
    /// </summary>
    internal int LaidOutBy(object building, int id, ulong raisedAt, GridPos ground)
    {
        ForgetTheBuildingFadesIfTheWorldChanged();
        if (_raisedFromSite.TryGetValue(building, out int site))
        {
            return site;
        }

        if (raisedAt == 0 || !_siteStoodOn.TryGetValue(ground, out site))
        {
            site = id;
        }

        return _raisedFromSite[building] = site;
    }

    /// <summary>
    /// ⭐ How much of a finished building shows: none the tick it was raised, whole <see cref="FieldFadeTicks"/> later. A raise of 0
    /// is the founding's, shown whole; a later raise of a building already seen is a rebuild where it stood, which the roof cache
    /// crossfades from its old look, so it shows whole here.
    /// </summary>
    internal float RaisedFadeIn(object building, ulong raisedAt)
    {
        ForgetTheBuildingFadesIfTheWorldChanged();
        if (raisedAt == 0)
        {
            return 1f;
        }

        if (!_firstRaiseSeen.TryGetValue(building, out ulong first))
        {
            _firstRaiseSeen[building] = first = raisedAt;
        }

        return first != raisedAt ? 1f : RaisedFadeAt(FadeNow - raisedAt);
    }

    /// <summary>Pure: a finished building's share <paramref name="ticks"/> after its raise.</summary>
    internal static float RaisedFadeAt(double ticks) => FieldFadeAfter(ticks);

    /// <summary>⭐ A house's alpha, easing to <paramref name="target"/> (1 lived in, a quarter empty) from where it was when the target moved; a house first seen snaps.</summary>
    internal float HomeShown(int household, float target)
    {
        ForgetTheBuildingFadesIfTheWorldChanged();
        double now = FadeNow;
        if (!_homesShown.TryGetValue(household, out (float From, float To, double Start) shown))
        {
            _homesShown[household] = (target, target, now);
            return target;
        }

        float at = shown.From + ((shown.To - shown.From) * FieldFadeAfter(now - shown.Start));
        if (shown.To != target)
        {
            _homesShown[household] = (at, target, now);
            return at;
        }

        return at;
    }

    /// <summary>
    /// The looks a building had, over the one it has, each fading out from when it was replaced — the newest first, an older
    /// one over it at its own share, as it showed the frame before the newer came. A finished one is let go.
    /// </summary>
    private void DrawWhatItWas(RoofCache now, float alpha)
    {
        for (RoofCache cache = now; cache.Was is RoofCache was; cache = was)
        {
            float left = 1f - FieldFadeAfter(FadeNow - cache.WasSince);
            if (left <= 0f)
            {
                LetGo(was);
                cache.Was = null;
                return;
            }

            alpha *= left;
            DrawRoofRuns(was, alpha);
        }
    }

    /// <summary>How many old looks a building keeps fading at once: a look changing faster than the fade (it never should — the
    /// cache keys on levels, not counts) cannot pile up runs to draw.</summary>
    internal const int LooksKept = 3;

    /// <summary>The chain of old looks cut after <see cref="LooksKept"/>.</summary>
    internal void KeepFewLooks(RoofCache now)
    {
        RoofCache cache = now;
        for (int kept = 0; cache.Was is RoofCache was; kept++, cache = was)
        {
            if (kept + 1 >= LooksKept)
            {
                if (was.Was is RoofCache cut)
                {
                    LetGo(cut);
                }

                was.Was = null;
                return;
            }
        }
    }

    /// <summary>
    /// ⚠️ A look let go is held through the next draw (HANDOFF trap, A261: a mesh handed to <c>CanvasItemAddMesh</c> must outlive
    /// the canvas that used it — collected first, Godot logs <i>"Parameter "mesh" is null"</i>). Without this a render logged it
    /// 181 times; with the old looks not drawn, none.
    /// </summary>
    private List<object> _lettingGo = new(), _letGoLastDraw = new();

    private ulong _lettingGoFrame;

    /// <summary>How many let-go looks are held for the canvas now (the probe may ask; never hashed).</summary>
    internal int LooksLettingGo => _lettingGo.Count + _letGoLastDraw.Count;

    /// <summary>Holds a let-go look (a roof's or a bridge's) until a draw after this one has begun.</summary>
    private void LetGo(object look)
    {
        ulong frame = Engine.GetProcessFrames();
        if (frame != _lettingGoFrame)
        {
            _lettingGoFrame = frame;
            _letGoLastDraw = _lettingGo;
            _lettingGo = new List<object>();
        }

        _lettingGo.Add(look);
    }

    /// <summary>A bridge's looks as it was, over the one it has, fading out (a stone deck raised over a wooden one).</summary>
    private void DrawWhatTheBridgeWas(BridgeCache now, float alpha)
    {
        for (BridgeCache cache = now; cache.Was is BridgeCache was; cache = was)
        {
            float left = 1f - FieldFadeAfter(FadeNow - cache.WasSince);
            if (left <= 0f)
            {
                LetGo(was);
                cache.Was = null;
                return;
            }

            alpha *= left;
            DrawBridgeRuns(was, BridgeDeckOf(was.Signature.Stone), alpha);
        }
    }
}
