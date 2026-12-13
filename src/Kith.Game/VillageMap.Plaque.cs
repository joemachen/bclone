using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ A BUILDING WHERE SOMETHING WAS FIRST WORKED OUT (`building-history.md §2.3`, §4, §9; A468). Joe: the plaque <i>"should just
/// show on the building's card"</i> — a small painted plaque beside its line (`textures/ui/icons/marks/historic-plaque.png`, drawn in
/// Photoshop in the icons' woodcut look; <c>Main.Cards.cs</c>) — and on the map <i>"a little glimmer/shine/golden glow … subtle"</i>:
/// his pick A, <i>"the glint, but paint actual artwork please"</i>. Now and then the sun catches the building's corner toward the
/// valley's light (the upper left): a painted glint blooms there and fades (<c>historic_glint.png</c>, six painted frames), and a
/// gleam runs along the eave (<c>historic_gleam.png</c>). The rest of the time the building is as it was, so its roof still says
/// its material and its wear.
/// <para>
/// It is the building's own light, so it is drawn with the building — under the leaves, as the roof is (A36). It runs on the
/// people's clock (A130), so it rests while the village is paused, and each building keeps its own beat, so two never flash
/// together. Asked of the sim's kept index (<see cref="SimWorld.TechniquesFirstWorkedOutAt"/>, a dictionary): one lookup a
/// workplace a frame, nothing re-derived (CLAUDE.md). View only; nothing kept, saved or hashed.
/// </para>
/// </remarks>
public partial class VillageMap
{
    internal const string HistoricPaintingsAt = "res://textures/buildings/historic/";

    /// <summary>The glint's painted frames, side by side, each this square: the light catching, opening, full, turning, going, gone.</summary>
    internal const int GlintFramePixels = 96, GlintFrames = 6;

    /// <summary>A glint comes round once in this many seconds of the people's clock, and shows for the first <see cref="GlintLasts"/> of them.</summary>
    internal const float GlintPeriod = 9f, GlintLasts = 1.6f;

    /// <summary>The glint drawn this many tiles across (its rays' reach), never under <see cref="GlintLeastPixels"/>.</summary>
    internal const float GlintTiles = 1.5f, GlintLeastPixels = 18f;

    private static Texture2D? _glint, _gleam;
    private static bool _historicLoaded;

    private static (Texture2D? Glint, Texture2D? Gleam) HistoricPaintings()
    {
        if (!_historicLoaded)
        {
            _historicLoaded = true;
            _glint = LoadIfThere(HistoricPaintingsAt + "historic_glint.png");
            _gleam = LoadIfThere(HistoricPaintingsAt + "historic_gleam.png");
        }

        return (_glint, _gleam);
    }

    private static Texture2D? LoadIfThere(string path) => ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;

    /// <summary>Whether this building carries the golden touch: a standing workplace a technique was first worked out at (§8.1).</summary>
    internal static bool HasTheHistoricTouch(SimWorld world, Workplace workplace) =>
        workplace.Construction is null && world.TechniquesFirstWorkedOutAt(workplace).Count > 0;

    /// <summary>
    /// ⭐ Pure: the glint <paramref name="seconds"/> into its round — null between glints; else the painted frame to show, how far
    /// toward the next it has gone (the two are crossfaded), and how far along the eave the gleam has run, 0 to 1.
    /// </summary>
    internal static (int Frame, float Toward, float Along)? GlintAt(float seconds)
    {
        float t = seconds % GlintPeriod;
        if (t < 0f)
        {
            t += GlintPeriod;
        }

        if (t >= GlintLasts)
        {
            return null;
        }

        float u = t / GlintLasts * (GlintFrames - 1);
        int frame = Mathf.Min(GlintFrames - 2, (int)u);
        return (frame, u - frame, t / GlintLasts);
    }

    /// <summary>⭐ Pure: of a building's four drawn corners, the one toward the valley's light (the upper left, on screen).</summary>
    internal static int CornerTowardTheLight(Vector2[] roof)
    {
        int k = 0;
        for (int i = 1; i < roof.Length; i++)
        {
            if (roof[i].X + roof[i].Y < roof[k].X + roof[k].Y)
            {
                k = i;
            }
        }

        return k;
    }

    /// <summary>
    /// The golden touch on a building a technique was first worked out at, drawn with the building. Called from
    /// <c>DrawWorkplaces</c> for each finished workplace, with its drawn centre and size in tiles.
    /// </summary>
    private void DrawTheHistoricTouch(SimWorld world, Workplace workplace, Vector2 centre, float wide, float deep)
    {
        if (!PaintsBuildings || !HasTheHistoricTouch(world, workplace)
            || GlintAt((float)(_peopleClock + (Hash01(workplace.Id, 3, 7919) * GlintPeriod))) is not (int frame, float toward, float along))
        {
            return;
        }

        (Texture2D? glint, Texture2D? gleam) = HistoricPaintings();
        if (glint is null)
        {
            return;
        }

        // By night the sun's catch is a moon's: dimmer, never gone.
        float light = 1f - (_nightLevel * 0.55f);
        float ppt = _pixelsPerTile;
        Vector2[] roof = FootprintQuad(centre, wide, deep, workplace.Facing.Raw);
        int k = CornerTowardTheLight(roof);
        Vector2 corner = roof[k].Lerp(centre, 0.16f);
        bool round = WorkplaceLookOf(workplace).Form == RoofForm.Mill;
        if (round)
        {
            // A mill is its round tower (`Mill`: 0.36 of the smaller half-side over 0.8): the light catches its inked rim, which the film
            // measured at 1.4 of that on screen (about half a tile on a mill) — on the pale top the glint vanished.
            float body = 0.36f * Mathf.Min(wide, deep) / 2f / 0.8f * ppt;
            corner = centre + (new Vector2(-1f, -1f).Normalized() * body * 1.4f);
        }

        // The gleam along the eave from that corner toward its neighbour nearer the top — a straight eave only.
        if (gleam is not null && !round)
        {
            Vector2 next = roof[(k + 1) % 4].Y < roof[(k + 3) % 4].Y ? roof[(k + 1) % 4] : roof[(k + 3) % 4];
            next = next.Lerp(centre, 0.16f);
            Vector2 run = next - corner;
            float length = run.Length() * 0.45f;
            if (length > 2f)
            {
                // The head runs from the corner to the far end; the tail is cut at the corner, never past it, off the roof.
                float headAt = run.Length() * Mathf.Clamp(along, 0f, 1f);
                float tail = Mathf.Min(length * 0.86f, headAt);
                float ahead = Mathf.Min(length * 0.14f, run.Length() - headAt);
                float tall = Mathf.Max(3f, ppt * 0.22f);
                float fade = Mathf.Sin(Mathf.Pi * along);
                if (tail + ahead > 1f)
                {
                    // The painting's head sits at 0.86 of its width: take the part of it the cut leaves.
                    float w = gleam.GetWidth(), from = w * (0.86f - (tail / length)), to = w * (0.86f + (ahead / length));
                    DrawSetTransform(corner + (run.Normalized() * headAt), run.Angle(), Vector2.One);
                    DrawTextureRectRegion(gleam, new Rect2(new Vector2(-tail, -tall / 2f), new Vector2(tail + ahead, tall)), new Rect2(from, 0f, to - from, gleam.GetHeight()), new Color(1f, 1f, 1f, 0.8f * fade * light));
                    DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                }
            }
        }

        float side = Mathf.Max(GlintLeastPixels, ppt * GlintTiles);
        var at = new Rect2(corner - new Vector2(side / 2f, side / 2f), new Vector2(side, side));
        DrawTextureRectRegion(glint, at, FrameRegion(frame), new Color(1f, 1f, 1f, (1f - toward) * light));
        DrawTextureRectRegion(glint, at, FrameRegion(frame + 1), new Color(1f, 1f, 1f, toward * light));
    }

    private static Rect2 FrameRegion(int frame) => new(frame * GlintFramePixels, 0f, GlintFramePixels, GlintFramePixels);

    /// <summary>
    /// The probe's part of <c>historic:</c> (A468): the two paintings are there at their sizes, mipmapped; the glint shows only in
    /// its window and runs its frames in order; it is drawn from the corner toward the light; and the touch is asked only of a
    /// building that carries the mark — <paramref name="plain"/> is the same building stood up on a second copy with none, standing
    /// too: a site never has the touch, so a site would pass whatever the rule said (the first red-check scored zero against the
    /// running village's site). Returns the faults; none is a pass.
    /// </summary>
    internal static System.Collections.Generic.List<string> TheHistoricTouchHolds(SimWorld marked, Workplace subject, SimWorld? unmarked, Workplace? plain)
    {
        var faults = new System.Collections.Generic.List<string>();
        (Texture2D? glint, Texture2D? gleam) = HistoricPaintings();
        if (glint is null || glint.GetWidth() != GlintFramePixels * GlintFrames || glint.GetHeight() != GlintFramePixels || !glint.GetImage().HasMipmaps())
        {
            faults.Add(glint is null ? "historic_glint.png missing" : $"historic_glint.png is {glint.GetWidth()} × {glint.GetHeight()}, mipmaps {glint.GetImage().HasMipmaps()} (want 576 × 96, mipmapped)");
        }

        if (gleam is null || gleam.GetWidth() != 128 || gleam.GetHeight() != 32 || !gleam.GetImage().HasMipmaps())
        {
            faults.Add(gleam is null ? "historic_gleam.png missing" : $"historic_gleam.png is {gleam.GetWidth()} × {gleam.GetHeight()}, mipmaps {gleam.GetImage().HasMipmaps()} (want 128 × 32, mipmapped)");
        }

        if (GlintAt(GlintLasts + 0.01f) is not null || GlintAt(GlintPeriod - 0.01f) is not null || GlintAt(-0.5f) is not null)
        {
            faults.Add("a glint shows between glints");
        }

        int last = -1;
        for (float s = 0f; s < GlintLasts; s += 0.05f)
        {
            if (GlintAt(s) is not (int f, float toward, _) || f < last || toward is < 0f or > 1f)
            {
                faults.Add($"at {s:F2} s the glint reads {GlintAt(s)} after frame {last}");
                break;
            }

            last = f;
        }

        if (last != GlintFrames - 2)
        {
            faults.Add($"the glint ends on frame {last} (want it crossfading into the last, {GlintFrames - 1})");
        }

        // An upright building's corners run upper left, upper right, lower right, lower left: the light's is the first.
        Vector2[] upright = FootprintQuadAt(new Vector2(100f, 100f), 2f, 1f, 0, 20f);
        if (CornerTowardTheLight(upright) != 0)
        {
            faults.Add($"the light's corner is {CornerTowardTheLight(upright)} of an upright building (want 0, its upper left)");
        }

        if (!HasTheHistoricTouch(marked, subject))
        {
            faults.Add($"no touch on {subject.Name}, which carries the mark");
        }

        if (unmarked is null || plain is null || plain.Construction is not null)
        {
            faults.Add("no standing building without the mark to ask");
        }
        else if (HasTheHistoricTouch(unmarked, plain))
        {
            faults.Add($"a touch on {plain.Name}, standing with no mark");
        }

        return faults;
    }
}
