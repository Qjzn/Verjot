using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>
/// A shortcut in one of two states: set (the pill shows the keys) or off (the pill says so).
///
/// Click the pill → it listens, empty, with a quiet prompt inside. Press a combination → it is kept.
/// Click the × → it is off, right away, and stays off — clicking elsewhere never brings the old keys back.
/// Esc or a click elsewhere while listening just stops listening; whatever was saved stays saved.
///
/// Problems (a bare key, a clash with another action, another program owning the keys) are shown on the
/// note line UNDER the pill, never inside it: the pill itself only ever shows the saved keys or the prompt.
/// </summary>
public sealed class HotkeyRecorder : Border
{
    private readonly TextBlock _text = new()
    {
        FontSize = 13,
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
    };
    private readonly TextBlock _glyph = new()
    {
        FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
        FontSize = 12,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(8, 0, 0, 0),
        Text = "\uE765",   // keyboard
    };
    private readonly Border _ring = new() { BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(13), Opacity = 0 };
    // one visible control: × when a shortcut is set (click = off), nothing when it is off
    private readonly TextBlock _clear = new()
    {
        FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
        FontSize = 11,
        Text = "\uE711",   // ×
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(8, 0, 0, 0),
        Cursor = Cursors.Hand,
        Visibility = Visibility.Collapsed,
        ToolTip = V.T("关闭此快捷键", "Turn this shortcut off"),
    };

    private bool _recording;
    private Hotkey _current;
    private bool _taken;            // another program owns these keys

    /// <summary>The note line under the pill; the owner creates it and adds it to the row.</summary>
    public TextBlock Note { get; } = new()
    {
        FontSize = 11.5,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 3, 0, 0),
        Visibility = Visibility.Collapsed,
    };

    /// <summary>The combination in force. Setting it repaints the pill.</summary>
    public Hotkey Current
    {
        get => _current;
        set { _current = value; _taken = false; if (!_recording) Paint(); }
    }

    /// <summary>Raised when the user pressed a new combination (an empty one means "off").</summary>
    public event Action<Hotkey>? Changed;

    /// <summary>Which of our other actions already uses these keys, if any.</summary>
    public Func<Hotkey, HotkeyAction?>? Conflict { get; set; }

    /// <summary>An action's name, for the "already used by …" message.</summary>
    public Func<HotkeyAction, string>? NameOf { get; set; }

    /// <summary>
    /// Called while listening starts and ends. The owner must release the global shortcuts for that moment:
    /// Windows takes a registered combination before any window sees it, so without this the keys the user
    /// presses to set a shortcut would trigger the actions instead of being recorded.
    /// </summary>
    public Action<bool>? Suspend { get; set; }

    public HotkeyRecorder()
    {
        CornerRadius = new CornerRadius(13);
        BorderThickness = new Thickness(1);
        Padding = new Thickness(13, 7, 12, 7);
        Cursor = Cursors.Hand;
        Focusable = true;
        SnapsToDevicePixels = true;
        SetResourceReference(BackgroundProperty, "ChipBg");
        SetResourceReference(BorderBrushProperty, "TileStroke");
        _ring.SetResourceReference(BorderBrushProperty, "AccentBlue");
        _text.SetResourceReference(TextBlock.ForegroundProperty, "Fg");
        _glyph.SetResourceReference(TextBlock.ForegroundProperty, "Fg2");
        _clear.SetResourceReference(TextBlock.ForegroundProperty, "Fg2");
        Note.SetResourceReference(TextBlock.ForegroundProperty, "Danger");

        var row = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(_glyph, Dock.Right);
        DockPanel.SetDock(_clear, Dock.Right);
        row.Children.Add(_glyph);
        row.Children.Add(_clear);
        row.Children.Add(_text);
        Child = new Grid { Children = { row, _ring } };

        // × = off, immediately and for good: no recording mode, no way for a later click to undo it
        _clear.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            if (_recording) StopListening();
            SetNote(null);
            Finish(default);
        };
        _clear.MouseEnter += (_, _) => _clear.SetResourceReference(TextBlock.ForegroundProperty, "Danger");
        _clear.MouseLeave += (_, _) => _clear.SetResourceReference(TextBlock.ForegroundProperty, "Fg2");

        MouseLeftButtonDown += (_, e) => { if (!_recording) Begin(); e.Handled = true; };
        LostKeyboardFocus += (_, _) => { if (_recording) CancelRecording(); };
        IsVisibleChanged += (_, e) => { if (e.NewValue is false) CancelRecording(); };
        Paint();
    }

    /// <summary>Is this row waiting for keys right now?</summary>
    public bool IsRecording => _recording;

    /// <summary>
    /// A key press, handed over by the window. A Border is not a Control, so the window's own key routing
    /// does not reach an event handler attached here — the window catches the key first and passes it on.
    /// Returns true when the key was used, so the window can mark it handled.
    /// </summary>
    public bool OfferKey(Key key, ModifierKeys mods)
    {
        if (!_recording) return false;
        if (key == Key.Escape) { CancelRecording(); return true; }
        if (key is Key.Back or Key.Delete) { SetNote(null); Finish(default); return true; }   // off

        var vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        if (Hotkey.IsModifierVk(vk)) { ShowHeldModifiers(mods); return true; }   // keep listening

        var combo = Hotkey.FromKey(key, mods);
        if (combo.IsEmpty) return true;
        if (!combo.IsUsable) { Refuse(V.T("需配合 Ctrl / Alt / Win", "Needs Ctrl / Alt / Win")); return true; }
        if (Conflict?.Invoke(combo) is { } other)
        {
            Refuse(V.F("与「{0}」重复，请换一个", "Same as “{0}” — try another", NameOf?.Invoke(other) ?? other.ToString()));
            return true;
        }
        SetNote(null);
        Finish(combo);
        return true;
    }

    /// <summary>Start listening: the pill goes empty with a prompt; the next combination becomes the shortcut.</summary>
    public void Begin()
    {
        if (_recording) return;
        _recording = true;
        Suspend?.Invoke(true);   // our own global shortcuts must not swallow the keys being recorded
        SetNote(null);
        _glyph.Text = "\uE91F";   // record
        _glyph.SetResourceReference(TextBlock.ForegroundProperty, "Fg2");
        _text.Text = V.T("按下组合键…", "Press the keys…");
        _text.SetResourceReference(TextBlock.ForegroundProperty, "Fg2");
        _clear.Visibility = Visibility.Collapsed;
        Focus();
        Keyboard.Focus(this);
        _ring.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(160)));
        if (!Motion.Reduced)
            _ring.BeginAnimation(OpacityProperty, new DoubleAnimation(0.45, TimeSpan.FromMilliseconds(900))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                From = 1,
            });
    }

    /// <summary>Stop listening without changing anything (Esc, a click elsewhere, the page folding).</summary>
    public void CancelRecording()
    {
        if (!_recording) return;
        StopListening();
        Paint();   // back to exactly what is saved — a clear stays cleared
    }

    private void StopListening()
    {
        _recording = false;
        Suspend?.Invoke(false);
        _ring.BeginAnimation(OpacityProperty, null);
        _ring.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(140)));
        _glyph.Text = "\uE765";
    }

    /// <summary>After the owner tried to register it: a taken combination is explained on the note line.</summary>
    public void ShowResult(Hotkey key, bool registered)
    {
        _current = key;
        _taken = !key.IsEmpty && !registered;
        SetNote(_taken ? V.T("已被其他程序占用，换一个组合或点 × 关闭", "Taken by another program — press other keys, or × to turn it off") : null);
        Paint();
    }

    /// <summary>The standing state, refreshed when the page opens: taken keys keep their note.</summary>
    public void MarkTaken(bool taken)
    {
        _taken = taken && !_current.IsEmpty;
        if (_recording) return;
        SetNote(_taken ? V.T("已被其他程序占用，换一个组合或点 × 关闭", "Taken by another program — press other keys, or × to turn it off") : null);
        Paint();
    }

    /// <summary>"Ctrl+Alt+…" while the modifiers are held, so the row responds before the last key.</summary>
    private void ShowHeldModifiers(ModifierKeys m)
    {
        string s = (m.HasFlag(ModifierKeys.Control) ? "Ctrl+" : "")
                 + (m.HasFlag(ModifierKeys.Alt) ? "Alt+" : "")
                 + (m.HasFlag(ModifierKeys.Shift) ? "Shift+" : "")
                 + (m.HasFlag(ModifierKeys.Windows) ? "Win+" : "");
        _text.Text = s + "…";
    }

    /// <summary>A refused press: the reason goes UNDER the pill; the pill keeps listening, empty.</summary>
    private void Refuse(string why)
    {
        SetNote(why);
        _text.Text = V.T("按下组合键…", "Press the keys…");
        _text.SetResourceReference(TextBlock.ForegroundProperty, "Fg2");
    }

    private void SetNote(string? text)
    {
        Note.Text = text ?? "";
        Note.Visibility = text == null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Finish(Hotkey combo)
    {
        if (_recording) StopListening();
        _current = combo;
        Changed?.Invoke(combo);   // the owner registers it and calls ShowResult
        Paint();
    }

    private void Paint()
    {
        if (_recording) return;
        // two states only: the saved keys, or "off". Problems live on the note line, not in the pill.
        _text.SetResourceReference(TextBlock.ForegroundProperty, _current.IsEmpty ? "Fg2" : "Fg");
        _text.Text = _current.IsEmpty ? V.T("无快捷键", "No shortcut") : _current.ToString();
        _clear.Visibility = _current.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
        if (_taken && !_current.IsEmpty)
        {
            _glyph.Text = "\uE7BA";   // warning
            _glyph.SetResourceReference(TextBlock.ForegroundProperty, "Warm");
        }
        else
        {
            _glyph.Text = "\uE765";
            _glyph.SetResourceReference(TextBlock.ForegroundProperty, "Fg2");
        }
        ToolTip = _current.IsEmpty ? V.T("点击后按下组合键即可设置", "Click, then press the keys to set one") : null;
    }
}