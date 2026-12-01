using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Global shortcuts: the settings rows that record them, and keeping every hint (island menu, tray menu,
/// the "press … to bring it back" notices) in step with what is actually registered.
/// </summary>
public partial class MainWindow
{
#if DEBUG
    /// <summary>Tests: called instead of the action when a global shortcut arrives, to prove it is registered.</summary>
    private Action? _hotkeyTestFired;
#endif

    private Views.HotkeyRecorder? _recOpen, _recHide, _recTheme, _recMeeting, _recBookmark, _recNote;

    /// <summary>One row per action, built once. The label is the action's name in the user's language.</summary>
    private void BuildHotkeyRows()
    {
        if (HotkeyRows.Children.Count > 0) return;
        foreach (var e in Hotkeys.All)
        {
            var action = e.Action;
            var rec = new Views.HotkeyRecorder
            {
                Current = Hotkey.Parse(e.Get(_settings)),
                // another of our own actions on the same keys would fire both at once
                Conflict = key => Hotkeys.OwnerOf(_settings, key, action),
                NameOf = a => ActionName(a),
                // while a row listens, Windows must not take our combinations before the row sees them
                Suspend = on => SuspendHotkeys(on),
            };
            rec.Changed += key => ApplyHotkey(action, key);
            switch (action)
            {
                case HotkeyAction.Open: _recOpen = rec; break;
                case HotkeyAction.Hide: _recHide = rec; break;
                case HotkeyAction.Theme: _recTheme = rec; break;
                case HotkeyAction.Meeting: _recMeeting = rec; break;
                case HotkeyAction.Bookmark: _recBookmark = rec; break;
                case HotkeyAction.Note: _recNote = rec; break;
            }

            var title = new TextBlock { Text = ActionName(action), FontSize = 13 };
            var sub = new TextBlock
            {
                Text = ActionHint(action),
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0),
            };
            sub.SetResourceReference(StyleProperty, "Muted");
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { title, sub } };
            // the pill on top, its note line right under it — problems never go inside the pill
            var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Width = 210, Margin = new Thickness(10, 0, 0, 0) };
            right.Children.Add(rec);
            right.Children.Add(rec.Note);
            right.SetValue(DockPanel.DockProperty, Dock.Right);
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 7), Children = { right, left } };
            HotkeyRows.Children.Add(row);
        }
    }

    /// <summary>
    /// While a row is listening, the global shortcuts are released: Windows takes a registered combination
    /// before any window sees it, so the keys the user presses would trigger the actions instead of being
    /// recorded. They are registered again the moment the row stops listening.
    /// </summary>
    private void SuspendHotkeys(bool on)
    {
        if (_hwnd == IntPtr.Zero) return;
        if (on)
        {
            if (_hotkeysSuspended) return;
            _hotkeysSuspended = true;
            Hotkeys.UnregisterAll(_hwnd);
        }
        else
        {
            if (!_hotkeysSuspended) return;
            _hotkeysSuspended = false;
            Hotkeys.RegisterAll(_hwnd, _settings);
        }
    }

    private bool _hotkeysSuspended;

    /// <summary>
    /// Hands a key press to the row that is waiting for one. A Border is not a Control, so the window's key
    /// routing never reaches a handler on the row itself — the window catches the key here instead.
    /// </summary>
    private bool OfferKeyToRecorder(System.Windows.Input.Key key, System.Windows.Input.ModifierKeys mods)
    {
        if (!_hotkeysSuspended) return false;   // nothing is listening: the key belongs to the page
        foreach (var e in Hotkeys.All)
            if (RecorderOf(e.Action) is { IsRecording: true } rec) return rec.OfferKey(key, mods);
        return false;
    }

    /// <summary>The action's name, as the menus call it.</summary>
    private static string ActionName(HotkeyAction a) => a switch
    {
        HotkeyAction.Open => V.T("打开 / 收起岛体", "Open / fold the island"),
        HotkeyAction.Hide => V.T("显示 / 隐藏岛体", "Show / hide the island"),
        HotkeyAction.Theme => V.T("切换深浅主题", "Switch dark / light"),
        HotkeyAction.Meeting => V.T("开始 / 结束会议录音", "Start / end recording"),
        HotkeyAction.Bookmark => V.T("标记当前时刻", "Mark this moment"),
        HotkeyAction.Note => V.T("打开速记", "Quick note"),
        _ => a.ToString(),
    };

    private static string ActionHint(HotkeyAction a) => a switch
    {
        HotkeyAction.Open => V.T("再按一次收起，Esc 或点别处也可以。", "Press again to fold; Esc or a click elsewhere works too."),
        HotkeyAction.Hide => V.T("完全隐藏，只留顶部细条。", "Hides it completely, leaving the bar at the top."),
        HotkeyAction.Theme => V.T("岛体与菜单的深浅配色。", "The island's dark / light colours."),
        HotkeyAction.Meeting => V.T("麦克风 + 电脑声音，录成一条 MP3。", "Microphone + computer sound into one MP3."),
        HotkeyAction.Bookmark => V.T("录音中按一下，回头能直接跳到这段。", "During a recording: jump back to this point later."),
        HotkeyAction.Note => V.T("打开速记窗口，随手记文字或图片。", "Opens the note window: text or a picture."),
        _ => "",
    };

    /// <summary>
    /// The user recorded a new combination: keep it, register it now, and tell them if another program
    /// already owns it (the choice is kept — it starts working once that program is gone).
    /// </summary>
    private void ApplyHotkey(HotkeyAction action, Hotkey key)
    {
        if (Hotkeys.Of(action) is not { } e) return;
        e.Set(_settings, key.ToString());
        _settings.Save();
        bool ok = Hotkeys.Register(_hwnd, _settings, action);
        SyncHotkeyHints();
        var rec = RecorderOf(action);
        if (rec != null) rec.ShowResult(key, ok);
        Log.Write($"shortcut {action}: {(key.IsEmpty ? "off" : key.ToString())}{(ok ? "" : " (taken)")}");
    }

    private Views.HotkeyRecorder? RecorderOf(HotkeyAction a) => a switch
    {
        HotkeyAction.Open => _recOpen,
        HotkeyAction.Hide => _recHide,
        HotkeyAction.Theme => _recTheme,
        HotkeyAction.Meeting => _recMeeting,
        HotkeyAction.Bookmark => _recBookmark,
        HotkeyAction.Note => _recNote,
        _ => null,
    };

    /// <summary>Reads the settings back into the rows (after a language switch or a reset).</summary>
    private void RefreshHotkeyRows()
    {
        foreach (var e in Hotkeys.All)
            if (RecorderOf(e.Action) is { } rec) rec.Current = Hotkey.Parse(e.Get(_settings));
        MarkTakenHotkeys();
    }

    /// <summary>
    /// Marks the rows whose keys another program really owns. A key this run holds itself is never marked —
    /// the old "try registering it again" probe could not tell our own keys from someone else's and painted
    /// them red. A key that failed earlier is tried again here: once that program is gone it works again,
    /// and the warning disappears by itself.
    /// </summary>
    private void MarkTakenHotkeys()
    {
        if (_hotkeysSuspended || _hwnd == IntPtr.Zero) return;
        foreach (var e in Hotkeys.All)
            if (!Hotkey.Parse(e.Get(_settings)).IsEmpty && !Hotkeys.IsHeld(e.Action))
                Hotkeys.Register(_hwnd, _settings, e.Action);   // free now? take it back
        var taken = Hotkeys.TakenNow(_settings);
        foreach (var e in Hotkeys.All)
            RecorderOf(e.Action)?.MarkTaken(taken.Contains(e.Action));
    }

    /// <summary>
    /// Every place that prints a shortcut reads the settings again: the island's right-click menu, the tray
    /// menu, and the row captions. Called when a shortcut changes and whenever a menu is about to open.
    /// </summary>
    private void SyncHotkeyHints()
    {
        MiTheme.InputGestureText = Hotkeys.Text(_settings, HotkeyAction.Theme);
        MiHide.InputGestureText = Hotkeys.Text(_settings, HotkeyAction.Hide);
        if (_trayMeeting != null) _trayMeeting.ShortcutKeyDisplayString = Hotkeys.Text(_settings, HotkeyAction.Meeting);
        if (_trayNote != null) _trayNote.ShortcutKeyDisplayString = Hotkeys.Text(_settings, HotkeyAction.Note);
        if (_trayHide != null) _trayHide.ShortcutKeyDisplayString = Hotkeys.Text(_settings, HotkeyAction.Hide);
        if (_trayTheme != null) _trayTheme.ShortcutKeyDisplayString = Hotkeys.Text(_settings, HotkeyAction.Theme);
    }

    /// <summary>"Press Ctrl+Alt+I …" hints must name the keys the user actually has, or say "the bar".</summary>
    private string HideHintText()
    {
        string keys = Hotkeys.Text(_settings, HotkeyAction.Hide);
        return keys.Length > 0
            ? V.F("按 {0} 或点顶部小条找回", "Press {0} or click the bar at the top to bring it back", keys)
            : V.T("点顶部小条找回岛体", "Click the bar at the top to bring the island back");
    }

    /// <summary>The recording row must not keep the keyboard when the island folds or the page changes.</summary>
    private void StopHotkeyRecording()
    {
        foreach (var e in Hotkeys.All) RecorderOf(e.Action)?.CancelRecording();
    }

    /// <summary>"Back to the shipped keys": every action gets its default again and is registered anew.</summary>
    private void ResetHotkeys_Click(object sender, RoutedEventArgs e)
    {
        StopHotkeyRecording();
        foreach (var entry in Hotkeys.All) entry.Set(_settings, entry.Default);
        _settings.Save();
        var taken = Hotkeys.RegisterAll(_hwnd, _settings);
        RefreshHotkeyRows();
        SyncHotkeyHints();
        foreach (var entry in Hotkeys.All)
            RecorderOf(entry.Action)?.ShowResult(Hotkey.Parse(entry.Get(_settings)), !taken.Any(t => t.Action == entry.Action));
        ShowToast("", V.T("快捷键已恢复默认", "Shortcuts are back to the defaults"),
            taken.Count > 0
                ? V.F("{0} 仍被其他程序占用", "{0} is still taken by another program", string.Join("、", taken.Select(t => t.Text)))
                : null, ms: 3200);
    }
}