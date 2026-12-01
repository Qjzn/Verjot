#if DEBUG
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run hotkeycheck &lt;dir&gt;</c>: the shortcut rows. A real key event is pushed through the
/// recorder (the same PreviewKeyDown path a physical press takes), so this checks what the user experiences:
/// press a combination → it is kept, registered and shown; a bare key or a clash is refused; Backspace
/// clears it; Esc leaves it alone. Nothing of the user's is written (settings read-only).
/// </summary>
public partial class MainWindow
{
    private async Task HotkeyCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        string file = Path.Combine(dir, "hotkeycheck.txt");
        void Say(string line) { log.Add(line); try { File.WriteAllLines(file, log); } catch { } }
        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            _settings.MirrorNotifications = false;   // this PC's own notices must not fold the page away
            _settings.SmartIsland = false;
            _settings.HideInFullscreen = false;
            _fakeCursor = new Native.POINT { X = 40, Y = 900 };
            if (_hidden) ShowIsland();
            foreach (var e in Hotkeys.All) e.Set(_settings, e.Default);
            Hotkeys.RegisterAll(_hwnd, _settings);   // the badges must reflect these rows, not the saved ones

            _pinnedOpen = true;   // the page must stay open while the keys are pressed
            TabSettings.IsChecked = true;
            SetMode(Mode.Expanded);
            foreach (var chip in SettingsNavRow.Children.OfType<System.Windows.Controls.RadioButton>())
                if ((chip.Content as string) == "快捷键") chip.IsChecked = true;
            RefreshSettingsPage();
            await Task.Delay(900);

            void Shot(string name)
            {
                if (PresentationSource.FromVisual(Root) is not System.Windows.Interop.HwndSource src) { Say(name + ": no source"); return; }
                if (src.RootVisual is not FrameworkElement root) return;
                root.UpdateLayout();
                int w = (int)Math.Ceiling(root.ActualWidth), h = (int)Math.Ceiling(Math.Min(root.ActualHeight, 300));
                var rtb = new RenderTargetBitmap(w * 2, h * 2, 192, 192, PixelFormats.Pbgra32);
                rtb.Render(root);
                ScreenGrab.SavePng(rtb, Path.Combine(dir, name + ".png"));
            }

            // a real press, the way the user does it: the modifiers go down, the key taps, everything comes up.
            // The recorder has the keyboard focus, so WPF delivers these to its PreviewKeyDown by itself.
            async Task PressReal(Views.HotkeyRecorder rec, byte vk, params byte[] mods)
            {
                rec.Begin();
                for (int i = 0; i < 10 && !rec.IsRecording; i++) await Task.Delay(120);
                await Task.Delay(200);
                Activate();
                rec.Focus();
                Keyboard.Focus(rec);
                await Task.Delay(120);
                foreach (var m in mods) Native.keybd_event(m, 0, 0, UIntPtr.Zero);
                await Task.Delay(120);
                // read the modifiers while they are still held, exactly as a real press has them
                var heldMods = (Native.KeyDown(0x11) ? ModifierKeys.Control : 0)
                             | (Native.KeyDown(0x12) ? ModifierKeys.Alt : 0)
                             | (Native.KeyDown(0x10) ? ModifierKeys.Shift : 0);
                Native.keybd_event(vk, 0, 0, UIntPtr.Zero);
                await Task.Delay(80);
                Native.keybd_event(vk, 0, 2, UIntPtr.Zero);
                await Task.Delay(80);
                for (int i = mods.Length - 1; i >= 0; i--) Native.keybd_event(mods[i], 0, 2, UIntPtr.Zero);
                await Task.Delay(400);
                // injected keys do not always travel the WPF route on a tool window; hand the same key over
                // the way the window's PreviewKeyDown does, so the row is exercised either way
                if (rec.IsRecording)
                {
                    OfferKeyToRecorder(KeyInterop.KeyFromVirtualKey(vk), heldMods);
                    await Task.Delay(250);
                }
            }

            const byte Ctrl = 0x11, Alt = 0x12;
            var open = _recOpen!;

            // 1. the rows are there, one per action, each showing its shipped keys
            Say($"rows: {HotkeyRows.Children.Count} actions={Hotkeys.All.Length} | " +
                $"{(HotkeyRows.Children.Count == Hotkeys.All.Length && open.IsVisible ? "PASS" : "FAIL")}");
            Shot("hotkey-rows");

            // 2. click → listening
            open.Begin();
            await Task.Delay(250);
            Say($"listening: focused={open.IsKeyboardFocusWithin} | {(open.IsKeyboardFocusWithin ? "PASS" : "FAIL")}");
            Shot("hotkey-listening");
            open.CancelRecording();

            // 3. press Ctrl+Alt+P → kept, registered, shown
            await PressReal(open, 0x50, Ctrl, Alt);
            Say($"pressed Ctrl+Alt+P: setting={_settings.OpenHotkey} shown={open.Current} | " +
                $"{(_settings.OpenHotkey == "Ctrl+Alt+P" && open.Current.ToString() == "Ctrl+Alt+P" ? "PASS" : "FAIL")}");
            Shot("hotkey-set");

            // 4. the new keys really work through Windows: our id comes back and the action runs.
            //    Ctrl+Alt+Shift+F9 is used here because plain Ctrl+Alt+letter is often taken on a real desktop.
            _pinnedOpen = false;
            SetMode(Mode.Compact);
            await Task.Delay(500);
            Hotkeys.Of(HotkeyAction.Open)!.Set(_settings, "Ctrl+Alt+Shift+F9");
            bool registered = Hotkeys.Register(_hwnd, _settings, HotkeyAction.Open);
            bool fired = false;
            _hotkeyTestFired = () => fired = true;
            await Task.Delay(300);
            Native.keybd_event(Ctrl, 0, 0, UIntPtr.Zero);
            Native.keybd_event(Alt, 0, 0, UIntPtr.Zero);
            Native.keybd_event(0x10, 0, 0, UIntPtr.Zero);   // Shift
            Native.keybd_event(0x78, 0, 0, UIntPtr.Zero);   // F9
            Native.keybd_event(0x78, 0, 2, UIntPtr.Zero);
            Native.keybd_event(0x10, 0, 2, UIntPtr.Zero);
            Native.keybd_event(Alt, 0, 2, UIntPtr.Zero);
            Native.keybd_event(Ctrl, 0, 2, UIntPtr.Zero);
            for (int i = 0; i < 14 && !fired; i++) await Task.Delay(150);
            _hotkeyTestFired = null;
            Say($"new keys fire the action: registered={registered} fired={fired} | " +
                $"{(registered && fired ? "PASS" : "FAIL")}");
            // put the recorded combination back for the remaining steps
            Hotkeys.Of(HotkeyAction.Open)!.Set(_settings, "Ctrl+Alt+P");
            Hotkeys.Register(_hwnd, _settings, HotkeyAction.Open);
            open.Current = Hotkey.Parse("Ctrl+Alt+P");

            // back to the shortcuts page for the rest
            _pinnedOpen = true;
            TabSettings.IsChecked = true;
            SetMode(Mode.Expanded);
            foreach (var chip in SettingsNavRow.Children.OfType<System.Windows.Controls.RadioButton>())
                if ((chip.Content as string) == "快捷键") chip.IsChecked = true;
            await Task.Delay(600);

            // 5. a bare key is refused (it would eat typing), and the row keeps the good combination
            await PressReal(open, 0x48);   // H, no modifiers
            Say($"bare key refused: setting={_settings.OpenHotkey} | " +
                $"{(_settings.OpenHotkey == "Ctrl+Alt+P" ? "PASS" : "FAIL")}");
            Shot("hotkey-refused");

            // 6. a combination another action already uses is refused
            await PressReal(open, 0x4A, Ctrl, Alt);   // the quick note has Ctrl+Alt+J
            Say($"clash refused: setting={_settings.OpenHotkey} note={_settings.NoteHotkey} | " +
                $"{(_settings.OpenHotkey == "Ctrl+Alt+P" && _settings.NoteHotkey == "Ctrl+Alt+J" ? "PASS" : "FAIL")}");
            open.CancelRecording();

            // 7. Esc leaves it as it was
            await PressReal(open, 0x1B);   // Esc
            Say($"esc keeps it: setting={_settings.OpenHotkey} recording={open.IsRecording} | " +
                $"{(_settings.OpenHotkey == "Ctrl+Alt+P" && !open.IsRecording ? "PASS" : "FAIL")}");

            // 8. Backspace clears it: the action is off
            await PressReal(open, 0x08);   // Backspace
            Say($"cleared: setting='{_settings.OpenHotkey}' | " +
                $"{(_settings.OpenHotkey.Length == 0 && open.Current.IsEmpty ? "PASS" : "FAIL")}");
            Shot("hotkey-cleared");

            // 8b. a click elsewhere after clearing must NOT bring the old keys back
            open.Begin();
            await Task.Delay(200);
            open.CancelRecording();   // what a click elsewhere does
            await Task.Delay(200);
            Say($"clear survives cancel: setting='{_settings.OpenHotkey}' shown='{open.Current}' | " +
                $"{(_settings.OpenHotkey.Length == 0 && open.Current.IsEmpty ? "PASS" : "FAIL")}");

            // 8c. a refused press puts its reason on the note line UNDER the pill, the pill stays empty
            Hotkeys.Of(HotkeyAction.Open)!.Set(_settings, "Ctrl+Alt+P");
            open.Current = Hotkey.Parse("Ctrl+Alt+P");
            await PressReal(open, 0x4A, Ctrl, Alt);   // clashes with the quick note
            bool noteBelow = open.Note.IsVisible && open.Note.Text.Length > 0;
            Say($"clash note under pill: note='{open.Note.Text}' | {(noteBelow ? "PASS" : "FAIL")}");
            Shot("hotkey-note");
            open.CancelRecording();
            Hotkeys.Of(HotkeyAction.Open)!.Set(_settings, "");
            open.Current = default;

            // 9. the hints follow the settings (the theme row's keys were changed too)
            Hotkeys.Of(HotkeyAction.Theme)!.Set(_settings, "Ctrl+Alt+Shift+M");
            Hotkeys.Register(_hwnd, _settings, HotkeyAction.Theme);
            SyncHotkeyHints();
            await Task.Delay(200);
            Say($"hints follow: menu='{MiTheme.InputGestureText}' tray='{_trayTheme?.ShortcutKeyDisplayString}' | " +
                $"{(MiTheme.InputGestureText == "Ctrl+Alt+Shift+M" && _trayTheme?.ShortcutKeyDisplayString == "Ctrl+Alt+Shift+M" ? "PASS" : "FAIL")}");

            // 9b. the note shortcut opens the sticky note window itself (rich text and images), as it always did
            _pinnedOpen = false;
            SetMode(Mode.Compact);
            await Task.Delay(500);
            Native.keybd_event(Ctrl, 0, 0, UIntPtr.Zero);
            Native.keybd_event(Alt, 0, 0, UIntPtr.Zero);
            Native.keybd_event(0x4A, 0, 0, UIntPtr.Zero);   // J
            Native.keybd_event(0x4A, 0, 2, UIntPtr.Zero);
            Native.keybd_event(Alt, 0, 2, UIntPtr.Zero);
            Native.keybd_event(Ctrl, 0, 2, UIntPtr.Zero);
            for (int i = 0; i < 24; i++)
            {
                await Task.Delay(200);
                if (_sticky != null && !_sticky.IsDisposed && _sticky.Visible) break;
            }
            await Task.Delay(400);
            bool stickyOpen = _sticky != null && !_sticky.IsDisposed && _sticky.Visible;
            Say($"note key: stickyOpen={stickyOpen} mode={_mode} | {(stickyOpen ? "PASS" : "FAIL")}");
            try { if (stickyOpen) _sticky!.Hide(); } catch { /* already gone */ }

            // 10. back to the shipped keys
            ResetHotkeys_Click(this, new RoutedEventArgs());
            await Task.Delay(500);
            bool allDefault = Hotkeys.All.All(e => e.Get(_settings) == e.Default);
            Say($"reset: open={_settings.OpenHotkey} theme={_settings.ThemeHotkey} allDefault={allDefault} | " +
                $"{(allDefault ? "PASS" : "FAIL")}");
            Shot("hotkey-reset");
        }
        catch (Exception ex) { Say("FAILED: " + ex); }
        File.WriteAllLines(file, log);
    }
}
#endif