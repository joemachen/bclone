using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The water pail painted, in the hand (A473, <c>specs/pail-art.md</c>; Joe of the stand-ins: <i>"Yes, paint the pail"</i>, then
/// <i>"B, in the hand"</i>). An oak pail with two iron hoops and a raised iron handle, empty going out to the well or the river and
/// full coming home (<c>water-need.md §2e</c>, which says when): hung from the free hand at arm's length, the hand closed on its
/// handle and held still (<see cref="FigureKey.Pail"/>), swinging a little with the step — more empty than full.
/// </summary>
/// <remarks>
/// <para>
/// Two paintings (<c>textures/people/pail_empty.png</c>, <c>pail_full.png</c>, 96 × 128, mipmapped), painted with numpy/PIL in the
/// people's manner — inked edge, flat oak, iron hoops (<c>D:\Projects\brushes\pail\paint_pail.py</c>). Drawn after the person in
/// their own frame (lift, lean and squash), so the pail goes under the leaves with them and dims with them at night.
/// </para>
/// <para>
/// ⭐ <b>The hand is the painter's free hand</b> (<c>PersonPainter.ArmsOf</c>): (−0.185, −0.45) of a person's height seen from the
/// front, (0.185, −0.45) from behind, <see cref="PersonPainter.PaperSide"/> forward from the side, mirrored walking left. With that
/// hand busy — a load in both arms, a tool, the cold, paper — the pail hangs at the hip instead, still painted, not swinging.
/// </para>
/// <para>
/// ⛔ A missing painting is said once, loudly, and the D781 stand-in (<see cref="DrawThePail"/>) is drawn — never no pail at all.
/// The dots' look keeps that stand-in as it always was.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>Where the paintings are.</summary>
    internal const string PailPaintingsAt = "res://textures/people/";

    /// <summary>The pail drawn this tall, handle to foot, as a share of a person's height (the mock's B).</summary>
    internal const float PailTall = 0.30f;

    /// <summary>The handle's top, where the hand closes on it, as a share of the painting's height down from its top.</summary>
    internal const float PailBail = 0.0625f;

    /// <summary>The painter's free hand: out from the middle seen from the front or behind, and up from the feet.</summary>
    internal const float PailHandOut = 0.185f, PailHandUp = 0.45f;

    /// <summary>With the hand busy, the handle hung here instead: out to the side and up from the feet (D781's hip, a little out).</summary>
    internal const float PailHipOut = 0.27f, PailHipUp = 0.50f;

    /// <summary>The swing on a step, either way, in degrees: an empty pail swings more than a full one.</summary>
    internal const float PailSwingEmpty = 6f, PailSwingFull = 2.5f;

    private static Texture2D? _pailEmpty, _pailFull;
    private static bool _pailLoaded;

    /// <summary>Where the pail hangs in the person's own frame (feet at the origin), its swing, and whether it is in the hand.</summary>
    internal readonly record struct PailPlace(Vector2 Hand, float SwingDegrees, bool InHand);

    /// <summary>The paintings, loaded once; a missing one is said once (METHODOLOGY §4) and leaves the stand-in to draw.</summary>
    internal static Texture2D? PailPainting(bool full)
    {
        if (!_pailLoaded)
        {
            _pailLoaded = true;
            _pailEmpty = LoadIfThere(PailPaintingsAt + "pail_empty.png");
            _pailFull = LoadIfThere(PailPaintingsAt + "pail_full.png");
            if (_pailEmpty is null || _pailFull is null)
            {
                GD.PushError($"[people] the pail's paintings in {PailPaintingsAt} did not load — the stand-in pail is drawn");
            }
        }

        return full ? _pailFull : _pailEmpty;
    }

    /// <summary>
    /// Where the pail hangs for the person as drawn: from the free hand, on the side the painter puts it, swinging on the step;
    /// or at the hip when that hand is busy. In pixels, in the person's frame, for a person <paramref name="tall"/> pixels tall.
    /// </summary>
    internal static PailPlace PailPlaceOf(FigureKey drawn, bool full, float tall)
    {
        bool inHand = drawn.Hold == FigureHold.None && !drawn.Paper;
        if (!inHand)
        {
            return new PailPlace(new Vector2((drawn.Flip ? -PailHipOut : PailHipOut) * tall, -PailHipUp * tall), 0f, false);
        }

        float x = drawn.Pose switch
        {
            FigurePose.Front => -PailHandOut,
            FigurePose.Back => PailHandOut,
            _ => PersonPainter.PaperSide,
        };
        if (drawn.Flip)
        {
            x = -x;
        }

        float swing = !drawn.Walking ? 0f : (drawn.Beat == 0 ? -1f : 1f) * (full ? PailSwingFull : PailSwingEmpty);
        return new PailPlace(new Vector2(x * tall, -PailHandUp * tall), swing, true);
    }

    /// <summary>A person's key with the pail's handle in the hand while they carry water (<see cref="_pails"/>), and not otherwise.</summary>
    private FigureKey WithThePail(FigureKey key, Villager villager) =>
        key with { Pail = villager.Alive && _pails.ContainsKey(villager.Id) };

    /// <summary>The painted pail, hung where <see cref="PailPlaceOf"/> says, in the person's frame as the motion moves it.</summary>
    private void DrawThePaintedPail(FigureKey drawn, bool full, Vector2 feet, float tall, PersonMotion motion, Color tint)
    {
        if (PailPainting(full) is not { } painting)
        {
            DrawThePail(feet - new Vector2(0f, tall * 0.42f), tall * 0.16f, full);
            return;
        }

        PailPlace at = PailPlaceOf(drawn, full, tall);
        float h = tall * PailTall;
        float w = h * painting.GetWidth() / painting.GetHeight();
        var person = new Transform2D(Mathf.DegToRad(motion.Turn), new Vector2(1f, motion.Squash), 0f, feet + (new Vector2(motion.Dx, motion.Dy) * tall));
        DrawSetTransformMatrix(person * new Transform2D(Mathf.DegToRad(at.SwingDegrees), at.Hand));
        DrawTextureRect(painting, new Rect2(-w / 2f, -h * PailBail, w, h), tile: false, modulate: tint);
        DrawSetTransformMatrix(Transform2D.Identity);
    }
}
