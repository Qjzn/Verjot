using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Verjot's meeting recorder on the island: the page, the live activity in the pill (a red microphone, the time,
/// the sound as a line of bars) and Verjot's shortcuts.
/// </summary>
public partial class MainWindow
{
    private readonly MeetingRecorder _meeting = new();
    private Views.LevelWave? _meetPillWave;
    private bool _meetWasOn, _meetingQuietWarned;

    private void InitMeeting()
    {
        InitVerjotPages();
        TabMeeting.Content = V.T("会议", "Meetings");
        TabNotes.Content = V.T("速记", "Notes");
        MeetTitle.Text = V.T("会议录音", "Meeting recording");
        MeetInfo.Text = V.T("麦克风 + 电脑声音 → 一条 MP3", "Microphone + computer sound → one MP3");
        MeetRecentTitle.Text = V.T("最近的会议", "Recent meetings");
        _meeting.Changed += () => Dispatcher.BeginInvoke(() => { try { RenderMeeting(); } catch (Exception ex) { Log.Error("meeting: render", ex); } });

        // the sound in the pill, beside the clock
        _meetPillWave = new Views.LevelWave(9, 3.5, 14) { Margin = new Thickness(3, 0, 5, 0), Visibility = Visibility.Collapsed };
        _meetPillWave.SetResourceReference(Views.LevelWave.MicFillProperty, "Danger");
        _meetPillWave.SetResourceReference(Views.LevelWave.SystemFillProperty, "Danger");
        PillLeft.Children.Add(_meetPillWave);

        // the meeting / bookmark / note shortcuts are registered with all the others (Settings › Shortcuts)
        RenderMeeting();
    }

    private async Task ToggleMeeting()
    {
        if (_meeting.IsRecording) await EndMeetingAsync();
        else StartMeeting();
    }

    private void StartMeeting()
    {
        if (_meeting.IsRecording || _meeting.Current == MeetingRecorder.Stage.Saving) return;
        if (_hidden) ShowIsland();
        _meetingTitle = ForegroundTitle();
        if (!_meeting.Start(out var problem))
        {
            ShowToast("\uE720", V.T("无法开始录音", "Can't start recording"), problem, ms: 6000, keep: true);
            return;
        }
        _meetingQuietWarned = false;
        RestartRestWait();   // a meeting is an event: the timed wait starts from here
        ShowToastIfCompact("\uE720", V.T("会议录音已开始", "Recording started"));
        RenderMeeting();
    }

    private async Task EndMeetingAsync()
    {
        if (!_meeting.IsRecording) return;
        await _meeting.StopAsync();
        switch (_meeting.LastOutcome)
        {
            case MeetingRecorder.Outcome.TooShort:
                ShowToast("\uE720", V.T("录音不足 5 秒，没有保存", "Shorter than 5 seconds: not kept"), null, ms: 4000);
                break;
            case MeetingRecorder.Outcome.Saved:
                string mp3 = _meeting.OutputFile ?? "";
                string dir = Path.GetDirectoryName(mp3) ?? _meeting.Folder;
                if (_meetingTitle.Length > 0)
                    try { VerjotFiles.RenameMeeting(dir, _meetingTitle); }
                    catch (Exception ex) { Log.Write("meeting title: " + ex.GetType().Name); }
                string shown = VerjotFiles.MeetingTitle(dir);
                if (shown.Length == 0) shown = Path.GetFileName(mp3);
                ShowToast("\uE720", V.T("会议已保存", "Meeting saved"), V.T("点这里播放", "Click to play") + " · " + shown,
                    () => PlayMeeting(mp3), ms: 9000, keep: true);
                break;
            case MeetingRecorder.Outcome.Failed:
                string folder = _meeting.Folder;
                ShowToast("\uE7BA", V.T("MP3 没有导出成功", "The MP3 could not be written"),
                    V.T("无损录音已保留，点这里打开文件夹", "The lossless recording was kept — click to open the folder"),
                    () => Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true }), ms: 12000, keep: true);
                break;
        }
        RenderMeeting();
    }

    private void MarkMoment()
    {
        if (!_meeting.IsRecording) return;
        _meeting.Bookmark();
        ShowToastIfCompact("\uE734", V.T("已标记重点", "Marked") + " " + Clock(TimeSpan.FromSeconds(_meeting.Bookmarks[^1])));
        RenderMeeting();
    }

    /// <summary>Ctrl+Alt+J: the sticky note window (rich text and images) — what the shortcut is for.</summary>
    private void QuickNote() => OpenStickyNote();

    private async void MeetingStart_Click(object sender, RoutedEventArgs e) => await ToggleMeeting();

    private void MeetingMic_Click(object sender, RoutedEventArgs e)
    {
        if (!_meeting.IsRecording) return;
        bool off = _meeting.ToggleMicrophone();
        ShowToastIfCompact(off ? "\uE74F" : "\uE720", off ? V.T("麦克风已关，电脑声音继续", "Microphone off — the computer's sound goes on") : V.T("麦克风已打开", "Microphone on"));
        RenderMeeting();
    }

    // ---------------------------------------------------------------- what is shown

    private static string Clock(TimeSpan t) => $"{(int)t.TotalMinutes:00}:{t.Seconds:00}";

    private void RenderMeeting()
    {
        bool recording = _meeting.IsRecording, saving = _meeting.Current == MeetingRecorder.Stage.Saving;
        MeetTime.Text = Clock(_meeting.Elapsed);
        MeetState.Text = saving ? V.T("正在保存…", "Saving…")
            : recording ? (_meeting.MicrophoneOff ? V.T("麦克风已关", "Microphone off") : V.T("录音中", "Recording"))
            : V.T("麦克风 + 电脑声音", "Microphone + computer sound");
        MeetStartButton.Content = saving ? V.T("保存中…", "Saving…") : recording ? V.T("结束", "End") : V.T("开始录音", "Start recording");
        MeetStartButton.IsEnabled = !saving;
        MeetStartButton.Style = (Style)FindResource(recording ? "DangerPill" : "AccentPill");
        MeetMicButton.Content = _meeting.MicrophoneOff ? V.T("打开麦克风", "Microphone on") : V.T("关闭麦克风", "Microphone off");
        MeetMicButton.IsEnabled = recording;
        MeetRing.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, recording ? "Danger" : "Accent");
        if (recording) MeetWave.Drive(() => (_meeting.MicLevel, _meeting.SystemLevel));
        else { MeetWave.Cease(); MeetRing.Data = null; }
        // the tray item says what a click on it does right now
        if (_trayMeeting != null)
            _trayMeeting.Text = recording ? V.T("结束录音", "End recording") : saving ? V.T("保存中…", "Saving…") : V.T("会议录音", "Meeting recording");
        if (_mode == Mode.Expanded && TabMeeting.IsChecked == true) Remeasure();
        RenderRecentMeetings();
    }

    /// <summary>The meetings on disk, the latest three: name, then time and length (192 kbps: 24 KB to the second).</summary>
    private void RenderRecentMeetings()
    {
        MeetRecentList.Children.Clear();
        foreach (var (folder, name, mp3) in VerjotFiles.RecentMeetings(3))
        {
            DateTime? at = name.Length >= 18 && DateTime.TryParseExact(name.Substring(6, 12), "yyyyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                ? parsed : null;
            string title = VerjotFiles.MeetingTitle(folder);
            if (title.Length == 0) title = V.T("会议", "Meeting");
            string when = at?.ToString("MM-dd HH:mm") ?? name;
            string length = mp3 == null ? V.T("没有 MP3", "no MP3") : Clock(TimeSpan.FromSeconds(new FileInfo(mp3).Length * 8 / 192000));
            RenderMeetingRow(folder, mp3, title, $"{when} · {length}");
        }
        if (MeetRecentList.Children.Count == 0)
        {
            string keys = Hotkeys.Text(_settings, HotkeyAction.Meeting);
            var empty = new TextBlock
            {
                Text = keys.Length > 0
                    ? V.F("还没有会议。按 {0} 或点上面的按钮开始录音。", "No meetings yet. Press {0} or use the button above.", keys)
                    : V.T("还没有会议。点上面的按钮开始录音。", "No meetings yet. Use the button above to start."),
                FontSize = 12,
                Margin = new Thickness(4, 2, 0, 0),
            };
            empty.SetResourceReference(TextBlock.ForegroundProperty, "Fg2");
            MeetRecentList.Children.Add(empty);
        }
    }


    /// <summary>One row: the name on top, the time and the length under it. Right-click renames, click plays.</summary>
    private void RenderMeetingRow(string folder, string? mp3, string title, string detail)
    {
        var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left };
        var nameText = new TextBlock
        {
            Text = title, FontSize = 13, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Left,
            TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 260, HorizontalAlignment = HorizontalAlignment.Left,
        };
        var sub = new TextBlock { Text = detail, FontSize = 11.5, Margin = new Thickness(0, 1, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        sub.SetResourceReference(TextBlock.ForegroundProperty, "Fg2");
        stack.Children.Add(nameText);
        stack.Children.Add(sub);

        var row = new Border
        {
            Style = (Style)FindResource("Tile"), Padding = new Thickness(12, 6, 12, 6),
            Margin = new Thickness(0, 0, 0, 6), Cursor = Cursors.Hand, Child = stack,
        };
        row.ToolTip = mp3 != null ? V.T("点击播放 · 右键重命名", "Click to play · right-click to rename")
                                  : V.T("点击打开文件夹 · 右键重命名", "Click to open the folder · right-click to rename");
        row.MouseLeftButtonUp += (_, _) =>
        {
            if (mp3 != null) PlayMeeting(mp3);
            else Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
        };

        var menu = new ContextMenu();
        var rename = new MenuItem { Header = V.T("重命名…", "Rename…") };
        rename.Click += (_, _) => BeginRenameMeeting(folder, mp3, stack, title);
        menu.Items.Add(rename);
        row.ContextMenu = menu;

        MeetRecentList.Children.Add(row);
    }

    /// <summary>Renames in place: a text box over the name, Enter saves, Esc keeps the old one.</summary>
    private void BeginRenameMeeting(string folder, string? mp3, StackPanel stack, string current)
    {
        if (stack.Children[0] is not TextBlock nameText) return;
        var box = new TextBox
        {
            Text = current, FontSize = 13, Padding = new Thickness(4, 1, 4, 1),
            MinWidth = 160, MaxWidth = 250,
        };
        stack.Children.RemoveAt(0);
        stack.Children.Insert(0, box);
        box.Focus();
        box.SelectAll();

        bool done = false;
        void Finish(bool save)
        {
            if (done) return;
            done = true;
            if (save) VerjotFiles.RenameMeeting(folder, box.Text);
            RenderRecentMeetings();
        }
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; Finish(true); }
            else if (e.Key == Key.Escape) { e.Handled = true; Finish(false); }
        };
        box.LostKeyboardFocus += (_, _) => Finish(true);
        _ = mp3;
    }


    private string _meetingTitle = "";

    /// <summary>The title of the window that was in front when recording started — a decent name for free.</summary>
    private static string ForegroundTitle()
    {
        try
        {
            IntPtr h = Native.GetForegroundWindow();
            if (h == IntPtr.Zero) return "";
            var sb = new System.Text.StringBuilder(256);
            if (Native.GetWindowText(h, sb, sb.Capacity) == 0) return "";
            string t = sb.ToString().Trim();
            if (t.Length == 0) return "";
            // "腾讯会议 - 每周例会" → keep it whole; drop the app's own suffix noise
            t = t.Replace(" - Google Chrome", "").Replace(" - Microsoft\u200b Edge", "").Trim();
            return t.Length > 40 ? t[..40] : t;
        }
        catch { return ""; }
    }

    /// <summary>Every 250 ms: the meeting in the pill and on its page.</summary>
    /// <summary>更多: the meetings folder in Explorer, the newest selected.</summary>
    private void MeetMore_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var latest = VerjotFiles.RecentMeetings(1).FirstOrDefault();
            string arg = latest.Mp3 != null ? $"/select,\"{latest.Mp3}\"" : $"\"{VerjotFiles.Root}\"";
            Process.Start(new ProcessStartInfo("explorer.exe", arg) { UseShellExecute = true });
        }
        catch (Exception ex) { Log.Error("meeting: more", ex); }
    }

    /// <summary>Play a saved meeting in the default player; if that fails, show it in Explorer instead.</summary>
    private void PlayMeeting(string mp3)
    {
        try
        {
            if (File.Exists(mp3)) { Process.Start(new ProcessStartInfo(mp3) { UseShellExecute = true }); return; }
        }
        catch (Exception ex) { Log.Write("meeting: play: " + ex.GetType().Name + ": " + ex.Message); }
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{mp3}\"") { UseShellExecute = true }); }
        catch (Exception ex) { Log.Error("meeting: select", ex); }
    }

    private void UpdateMeetingLive()
    {
        bool on = _meeting.IsRecording;
        double level = Math.Sqrt(Math.Clamp(Math.Max(_meeting.MicLevel, _meeting.SystemLevel), 0, 1));
        if (on)
        {
            if (LiveIcon.Text == "\uE720")
            {
                // the pill shows the meeting: a red microphone, the time in red, a ring that follows the sound
                var danger = (Brush)FindResource("Danger");
                LiveIcon.Foreground = danger;
                CompactTime.Foreground = danger;
                LiveRing.Stroke = danger;
                LiveRing.Data = RingGeometry(22, 2.5, 0.05 + level * 0.95);
            }
            if (_mode == Mode.Expanded && TabMeeting.IsChecked == true)
            {
                MeetTime.Text = Clock(_meeting.Elapsed);
                MeetRing.Data = RingGeometry(96, 6, 0.04 + level * 0.96);
            }
            // a long silence is worth a word, once
            if (_meeting.SilentFor > TimeSpan.FromSeconds(60))
            {
                if (!_meetingQuietWarned) { _meetingQuietWarned = true; ShowToastIfCompact("\uE74F", V.T("已经 60 秒没有声音", "No sound for 60 seconds")); }
            }
            else _meetingQuietWarned = false;
            if (!_meetWasOn)
            {
                _meetPillWave!.Visibility = Visibility.Visible;
                _meetPillWave.Drive(() => (_meeting.MicLevel, _meeting.SystemLevel));
            }
        }
        else if (_meetWasOn)
        {
            LiveIcon.ClearValue(TextBlock.ForegroundProperty);
            _meetPillWave!.Visibility = Visibility.Collapsed;
            _meetPillWave.Cease();
        }
        _meetWasOn = on;
    }
}
