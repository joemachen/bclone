using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ THE ALERT'S LINE A COUNTDOWN (pass 7, A597, Joe: <i>"the line across the bottom above the 'go on' / 'see lore' buttons ... can those
/// be a visual timer that starts at full width of the existing design and counts down from the outside in symmetrically from both outer
/// extremes and when it gets to the middle icon, the window auto-closes - and add an 'auto close' alert windows by default setting to
/// settings, which is toggled on by default"</i>; his answers, relayed: <i>"no it does not run while the game is paused. yes it does reset
/// when the mouse is over the alert."</i> and <i>"No. as faster game speed does not affect the timer speed."</i>). In the oak, each dressed
/// alert's divider shortens from both ends to its sprig over <see cref="OakAlert.CountdownSeconds"/> of real time, and the alert is then
/// answered as its first button answers it — the banner's <i>Good</i>, the window's <i>Go on</i>; the line stands while the village is
/// paused. ⭐ Pass 8 (A598, Joe: <i>"the alert window timer should countdown should no longer refill when pointer is over the alert"</i>;
/// asked what it should do there, <i>"Keep running"</i>): the pointer makes no difference, the alert closes on time. Every alert is still written in the village log. The parchment keeps its
/// own: the banner's fourteen seconds, the window waiting to be answered.
/// </summary>
public partial class Main
{
    /// <summary>The Settings tick's key: alerts close by themselves — on unless the player clears it, as Joe asked.</summary>
    internal const string AlertsCloseToggle = "alerts_close";

    /// <summary>The tick as the player left it; read by every alert's countdown, each frame it is up.</summary>
    private bool _oakAlertsClose = true;

    /// <summary>
    /// Is the banner's clock the oak's? In the oak its countdown keeps the banner's own fourteen seconds (<c>_passingUntilMsec</c>) ahead of
    /// now each frame it runs, so the banner goes when the line runs out — or never, the tick cleared — and the fade itself is untouched
    /// (the alert-speed probe still runs it by hand). In the parchment, no.
    /// </summary>
    private bool TheOakCountsTheAlertDown() => _oakAlerts.Count > 0;

    /// <summary>How far ahead the oak keeps the banner's own fade while its line runs, ms: more than a frame could ever take.</summary>
    private const ulong OakHoldsTheFadeMsec = 60_000;

    /// <summary>The tick, under Settings' <i>Alerts</i> (its one line in <c>Main.cs</c>): shown in the oak alone, where the line is.</summary>
    private void AddTheAlertsCloseTick(VBoxContainer body)
    {
        CheckBox tick = Tick(AlertsCloseToggle);
        tick.AddThemeFontSizeOverride("font_size", 12);
        tick.Toggled += on => _oakAlertsClose = on;
        _oakAlertsClose = tick.ButtonPressed;
        tick.Visible = UiLook.AlertPicture;
        body.AddChild(tick);
        _viewToggles.Add((AlertsCloseToggle, "alerts close by themselves", tick, () => _oakAlertsClose));
    }

    /// <summary>A dressed alert's countdown, made where it is dressed: its divider, its first answer, and the village's pause and the tick.</summary>
    private OakCountdown CountdownFor(PanelContainer panel, OakCentred divider, Button answer)
    {
        System.Action? holdTheFade = panel == _passingPanel ? () => _passingUntilMsec = Time.GetTicksMsec() + OakHoldsTheFadeMsec : null;
        var countdown = new OakCountdown(panel, divider, answer, () => _driver.IsPaused, () => _oakAlertsClose, holdTheFade);
        panel.AddChild(countdown);
        return countdown;
    }
}
