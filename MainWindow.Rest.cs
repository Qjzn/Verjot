using System;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Rest: how long the island stays out at the top (Settings › Behavior › "Stay at the top").
///  • always — the pill is always there;
///  • idle   — with nothing to show it folds into the thin bar after a couple of quiet seconds;
///  • 3 / 10 — it stays out that many minutes after the last thing happened, then folds even with notices unread.
/// A new notice, a meeting, a live activity — or a cursor over the bar — brings the pill back and restarts the wait.
/// </summary>
public partial class MainWindow
{
    private bool _resting;

    /// <summary>Quiet seconds before the "idle" choice folds the pill.</summary>
    private readonly DispatcherTimer _restDelay = new() { Interval = TimeSpan.FromMilliseconds(2500) };

    /// <summary>When the timed choices ("3" / "10") may fold the pill; restarted by anything that happens.</summary>
    private DateTime _restDue = DateTime.MaxValue;

    private bool RestEnabled => _settings.RestMode != "always";

    /// <summary>The minutes of a timed choice, or 0 for "always" / "idle".</summary>
    private int RestMinutes => _settings.RestMode switch { "3" => 3, "10" => 10, _ => 0 };

    /// <summary>Something the pill must show right now: unread notices, a meeting, a live activity.</summary>
    private bool PillBusy =>
        _unread > 0 || _meeting.IsRecording || _meeting.Current == MeetingRecorder.Stage.Saving || _liveIds.Count > 0;

    /// <summary>
    /// The pill may fold: nobody is using it, and either the quiet seconds are up ("idle") or the chosen
    /// minutes are up ("3" / "10"). A timed choice folds on its deadline even with a preview still on screen
    /// and notices unread — that is what "fold after N minutes" promises; the notices stay in the page.
    /// </summary>
    private bool CanRest =>
        RestEnabled && !_hidden && !_fullscreenHidden && !_resting
        && _mode is Mode.Compact or Mode.Toast && !_dragging && !_editMode && !_pinnedOpen
        && !OverIsland && !Handle.IsMouseOver && _menusOpen == 0
        && (RestMinutes > 0
            ? DateTime.Now >= _restDue
            : _mode == Mode.Compact && !_toastTimer.IsEnabled && !PillBusy);

    /// <summary>Every 250 ms (from UpdateLive): fold when the wait is over, wake when something comes.</summary>
    private void UpdateRest()
    {
        if (_resting)
        {
            // the bar is being touched, or the pill is needed for another reason: come back at once
            if (!RestEnabled || _hidden || _mode is not (Mode.Compact or Mode.Toast) || Handle.IsMouseOver) { ExitRest(); return; }
            // "idle" folds only while there is nothing to show, so anything to show brings it back.
            // A timed choice has already had its minutes: a standing unread pile must not bounce it back out
            // (new notices wake it from OnAlertAdded, new activities from UpdateLive).
            if (RestMinutes == 0 && PillBusy) ExitRest();
            return;
        }
        if (!CanRest) { _restDelay.Stop(); return; }
        if (RestMinutes > 0) EnterRest();          // the deadline is checked here, not by a timer
        else if (!_restDelay.IsEnabled) _restDelay.Start();
    }

    /// <summary>
    /// Something happened (a notice arrived, a meeting started, the pill was woken): the timed wait starts
    /// again from this moment. Only events restart it — an unread pile must NOT, or "fold after 3 minutes"
    /// would never fold on a busy day, which is the whole point of the choice.
    /// </summary>
    private void RestartRestWait()
    {
        if (RestMinutes > 0) _restDue = DateTime.Now.AddMinutes(RestMinutes);
    }

    /// <summary>The choice changed: apply it now (a new wait, or the pill comes back).</summary>
    private void ApplyRestMode()
    {
        _restDelay.Stop();
        _restDue = RestMinutes > 0 ? DateTime.Now.AddMinutes(RestMinutes) : DateTime.MaxValue;
        if (!RestEnabled && _resting) ExitRest();
    }

    private void EnterRest()
    {
        if (!CanRest) return;
        _resting = true;
        _restDelay.Stop();
        _expandDelay.Stop();
        _collapseDelay.Stop();
        // a preview still on screen has had its minutes too: close it, the notice itself stays in the page
        if (_mode == Mode.Toast) { _toastTimer.Stop(); SetMode(Mode.Compact); }
        _idleDim = null;            // the idle transparency must not fight the fade below
        UpdateAuraVisibility();     // no glow ticking behind an island nobody can see
        // the bar is there from the first moment: a cursor arriving mid-fade must find something to touch
        if (!_hidden) ShowBar();
        if (Services.Motion.Reduced) { Island.Visibility = Visibility.Hidden; return; }
        Fade(Island, 0, 180, 0, () =>
        {
            if (!_resting) return;   // something woke it mid-fade
            Island.Visibility = Visibility.Hidden;
        });
        TrimWorkingSet();   // folded away: give the pages of memory back to Windows
    }

    /// <summary>The bar was touched (or something needs the island): the pill comes back.</summary>
    private void ExitRest()
    {
        if (!_resting) return;
        _resting = false;
        _restDelay.Stop();
        RestartRestWait();          // the timed wait starts over from this moment
        if (!_hidden) Handle.Visibility = Visibility.Collapsed;
        Island.Visibility = Visibility.Visible;
        _idleDim = null;
        Fade(Island, 1, 160, 0);
        UpdateAuraVisibility();
        Kick(2);
        StartRendering();
    }

    /// <summary>
    /// The bar as the resting shape: a little wider and brighter than the one a swipe-up leaves, so it reads
    /// as "the island is here, folded" rather than as a leftover handle.
    /// </summary>
    private void ShowBar()
    {
        Handle.Visibility = Visibility.Visible;
        HandlePill.BeginAnimation(WidthProperty, null);
        HandlePill.BeginAnimation(HeightProperty, null);
        HandlePill.Width = 72;
        HandlePill.Height = 7;
        HandlePill.BeginAnimation(OpacityProperty, new DoubleAnimation(0.92, TimeSpan.FromMilliseconds(220)));
    }

    /// <summary>
    /// The cursor went over the bar: the pill comes back under it. WPF does not always raise MouseEnter for an
    /// element that appeared under a still cursor, so the usual hover is started here as well — that is what
    /// makes "brush past the bar and the island opens" work.
    /// </summary>
    private void WakeFromBar()
    {
        bool wasResting = _resting;
        ExitRest();
        if (!wasResting || _hidden || _mode != Mode.Compact || _dragging || _editMode) return;
        _collapseDelay.Stop();
        _shrinkTimer.Stop();
        GrowWindow();
        PrecaptureFrost(TargetSize(Mode.Expanded));
        Squish(1.05);
        Kick(1.2);
        if (_settings.ExpandOnHover) _expandDelay.Start();
    }

    /// <summary>A click (or a pull down) on the bar while resting: bring the pill back, and open it.</summary>
    private void OpenFromBar()
    {
        if (_resting) ExitRest();
        if (_hidden) { ShowIsland(); return; }
        if (_mode == Mode.Compact && !_editMode) OpenSmart();
    }
}