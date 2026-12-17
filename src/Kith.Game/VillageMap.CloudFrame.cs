using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The cloud frame (A520, <c>specs/skies.md §5</c>; Joe, 2026-12-17: <i>"cloud vignette around the edges when fully zoomed out
/// (with medieval water paint style)"</i>). At the farthest zoom, painted clouds gather round the view's edges like a manuscript
/// map's border, and draw back as the player zooms in — half gone one step in, wholly gone two (<see cref="CloudFrameSteps"/>), so
/// nothing at a play zoom is under them. ⛔ Never shadows on the land (A67). A view layer only: no sim state, no world position.
/// </summary>
public partial class VillageMap
{
    /// <summary>The frame is whole at the farthest zoom and gone this many zoom steps in from it.</summary>
    internal const float CloudFrameSteps = 2f;

    internal const string CloudFrameShaderPath = "res://shaders/cloud_frame.gdshader";

    /// <summary>The frame's clock wraps here (its drift is slow enough that a jump an hour is a pixel's).</summary>
    internal const double CloudClockPeriod = 3600.0;

    private Control? _cloudFrameLayer;
    private ShaderMaterial? _cloudFrameMaterial;

    /// <summary>The frame's layer, for the probe (null until the watercolour is first switched on).</summary>
    internal Control? CloudFrameLayer => _cloudFrameLayer;

    /// <summary>The uniforms the map sets each frame on the frame's layer.</summary>
    internal static readonly string[] CloudFrameUniforms = { "strength", "size_px", "clock_s", "night_tint" };

    /// <summary>
    /// ⭐ Pure: how far in the cloud frame is at <paramref name="pixelsPerTile"/>, the farthest zoom being <paramref name="least"/>:
    /// 1 there, easing to 0 by <see cref="CloudFrameSteps"/> zoom steps in, and 0 at every zoom nearer.
    /// </summary>
    internal static float CloudFrameAt(float pixelsPerTile, float least)
    {
        if (least <= 0f || pixelsPerTile <= 0f)
        {
            return 0f;
        }

        float stepsIn = Mathf.Log(Mathf.Max(1f, pixelsPerTile / least)) / Mathf.Log(ZoomStep);
        return 1f - Mathf.SmoothStep(0f, CloudFrameSteps, stepsIn);
    }

    /// <summary>The frame's layer, built once with the watercolour's, over the rain.</summary>
    private void BuildTheCloudFrameLayer()
    {
        if (_cloudFrameLayer is not null)
        {
            return;
        }

        _cloudFrameMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(CloudFrameShaderPath) };
        _cloudFrameLayer = SkyLayer("CloudFrame", _cloudFrameMaterial);
    }

    /// <summary>The frame to its layer on the valley's turn of <c>_Draw</c>: uniforms only, and shown only near the farthest zoom.</summary>
    private void HandTheCloudFrameOver(float strength)
    {
        if (_cloudFrameLayer is null || _cloudFrameMaterial is null)
        {
            return;
        }

        bool shows = _watercolour && strength > 0f;
        _cloudFrameLayer.Visible = shows;
        if (!shows)
        {
            return;
        }

        Color tint = NightTint;
        _cloudFrameMaterial.SetShaderParameter("strength", strength);
        _cloudFrameMaterial.SetShaderParameter("size_px", Size);
        _cloudFrameMaterial.SetShaderParameter("clock_s", (float)(_peopleClock % CloudClockPeriod));
        _cloudFrameMaterial.SetShaderParameter("night_tint", new Vector3(tint.R, tint.G, tint.B).Lerp(Vector3.One, WashLift));
    }

    /// <summary>The rain and the cloud frame to their layers (A520), with the valley's other uniforms.</summary>
    private void HandTheSkiesOver()
    {
        HandTheRainOver(TheRainNow());
        HandTheCloudFrameOver(IsAPreview ? 0f : CloudFrameAt(_pixelsPerTile, MinPixelsPerTile()));
    }

    /// <summary>The rain's and the frame's layers hidden at once when the watercolour goes off (the snowfall's rule, A76).</summary>
    private void HideTheSkies()
    {
        if (_rainLayer is not null)
        {
            _rainLayer.Visible = false;
        }

        if (_cloudFrameLayer is not null)
        {
            _cloudFrameLayer.Visible = false;
        }
    }
}
