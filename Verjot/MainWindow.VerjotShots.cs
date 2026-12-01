#if DEBUG
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run verjotshots &lt;dir&gt;</c>: pictures of the Verjot pages, and a real short meeting — whether
/// microphone and computer sound really end up in an MP3. Nothing of the user's is touched (settings read-only,
/// a scratch folder for the files).
/// </summary>
public partial class MainWindow
{
        /// <summary>Test run <c>--run stickynote &lt;dir&gt;</c>: opens the original sticky note and captures it.</summary>
    private async Task StickyCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        try
        {
            Settings.ReadOnly = true;
            [System.Runtime.InteropServices.DllImport("user32.dll")]
            static extern bool PrintWindow(IntPtr hwnd, IntPtr dc, uint flags);

            OpenStickyNote();
            await Task.Delay(2500);
            bool visible = _sticky != null && !_sticky.IsDisposed && _sticky.Visible;
            var b2 = _sticky != null ? _sticky.Bounds : System.Drawing.Rectangle.Empty;
            log.Add($"sticky visible={visible} bounds={b2}");
            if (_sticky != null && !_sticky.IsDisposed)
            {
                log.Add($"look: paper={_sticky.EditorBackground.ToArgb():X8} expected={VerjotNotes.VerjotUi.Paper.ToArgb():X8} " +
                        $"logo={_sticky.HasBrandMark} file={Path.GetFileName(_sticky.CurrentFile)} | " +
                        $"{(_sticky.EditorBackground.ToArgb() == VerjotNotes.VerjotUi.Paper.ToArgb() && !_sticky.HasBrandMark ? "PASS" : "FAIL")}");

                // a note of another day than the one on screen: the window must open that day's file
                string current = Path.GetFileName(_sticky.CurrentFile);
                string older = Directory.EnumerateFiles(VerjotFiles.NotesFolder, "*.md")
                    .Where(f => Path.GetFileName(f) != current)
                    .OrderByDescending(File.GetLastWriteTime).FirstOrDefault() ?? "";
                if (older.Length > 0)
                {
                    var first = VerjotFiles.ReadNoteFile(older).FirstOrDefault() ?? "";
                    _sticky.OpenAt(first, older);
                    for (int i = 0; i < 20 && Path.GetFileName(_sticky.CurrentFile) != Path.GetFileName(older); i++) await Task.Delay(300);
                    bool right = Path.GetFileName(_sticky.CurrentFile) == Path.GetFileName(older);
                    bool found = first.Length > 0 && _sticky.EditorText.Contains(first.Split('\n')[0]);
                    log.Add($"older note: want={Path.GetFileName(older)} got={Path.GetFileName(_sticky.CurrentFile)} text={found} | {(right ? "PASS" : "FAIL")}");
                }
                else log.Add("older note: SKIP (no other day file)");

                // the rail of recent notes: shown by resting the cursor on the note's edge, then photographed
                Native.SetCursorPos(b2.Left + 6, b2.Top + b2.Height / 2);
                await Task.Delay(1400);
                if (_sticky.RailShown && _sticky.RailHandle != IntPtr.Zero)
                {
                    var rail = _sticky.RailBounds;
                    using var shot = new System.Drawing.Bitmap(Math.Max(1, rail.Width), Math.Max(1, rail.Height));
                    using (var g = System.Drawing.Graphics.FromImage(shot))
                    {
                        var dc = g.GetHdc();
                        PrintWindow(_sticky.RailHandle, dc, 2);
                        g.ReleaseHdc(dc);
                    }
                    shot.Save(Path.Combine(dir, "sticky-rail.png"), System.Drawing.Imaging.ImageFormat.Png);
                    // a pill of the rail: sampled inside the first row
                    var pixel = shot.GetPixel(Math.Max(1, shot.Width / 2), Math.Max(1, shot.Height / 12));
                    var paper = VerjotNotes.VerjotUi.Paper;
                    bool warm = !(pixel.R > 250 && pixel.G > 250 && pixel.B > 250);
                    log.Add($"rail: bounds={rail.Size} pixel={pixel.R},{pixel.G},{pixel.B} paper={paper.R},{paper.G},{paper.B} | " +
                            $"{(warm ? "PASS (not white)" : "FAIL (still white)")}");
                }
                else log.Add("rail: SKIP (did not show)");
                Native.SetCursorPos(b2.Left + b2.Width / 2, b2.Top + b2.Height / 2);
            }
            if (visible && b2.Width > 0)
            {
                using var bmp = new System.Drawing.Bitmap(b2.Width, b2.Height);
                using (var g = System.Drawing.Graphics.FromImage(bmp))
                {
                    var hdc = g.GetHdc();
                    PrintWindow(_sticky.Handle, hdc, 2);   // PW_RENDERFULLCONTENT: the window's own picture
                    g.ReleaseHdc(hdc);
                }
                bmp.Save(Path.Combine(dir, "sticky.png"), System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        catch (Exception ex) { log.Add("FAILED: " + ex); }
        File.WriteAllLines(Path.Combine(dir, "sticky.txt"), log);
    }

private async Task VerjotShotsAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        Settings.ReadOnly = true;
        NoClickOutside = true;   // a click anywhere on the desktop must not fold the island in the middle of a picture
        _settings.ExpandOnHover = false;
        _settings.VerjotFolder = Path.Combine(dir, "verjot-home");
        var log = new List<string>();

        void Shot(string name)
        {
            var rtb = new RenderTargetBitmap((int)Math.Ceiling(Root.ActualWidth * 2), (int)Math.Ceiling(Root.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
            rtb.Render(Root);
            ScreenGrab.SavePng(rtb, Path.Combine(dir, name + ".png"));
            log.Add($"shot {name}: {Root.ActualWidth:0}x{Root.ActualHeight:0}");
        }
        void Seed(string app, NoticeSource source, string title, string body, int minutesAgo, bool hasBody = true, bool read = false) =>
            _alerts.Add(new Notice
            {
                Id = Interlocked.Increment(ref _alertIds),
                Sender = new Sender { Name = app, Source = source },
                Title = title, Body = body, HasBody = hasBody, Read = read, At = DateTime.Now.AddMinutes(-minutesAgo),
            });

        try
        {
            SetMode(Mode.Compact);
            await Task.Delay(800);
            Seed(V.T("企业微信", "WeCom"), NoticeSource.WeCom, V.T("张三", "Zhang San"),
                V.T("下午 3 点的会议改到 3 号会议室，记得带投影转接头。", "The 3 pm meeting moved to room 3 — bring the projector adapter."), 2);
            await Task.Delay(750);
            Shot("1-toast");

            _alertQueue.Clear();
            Seed(V.T("企业微信", "WeCom"), NoticeSource.WeCom, V.T("客服二组", "Support team 2"),
                V.T("新工单 #4821 已分派，请在 10 分钟内接单。", "Ticket #4821 was assigned — please pick it up within 10 minutes."), 9);
            Seed(V.T("企业微信", "WeCom"), NoticeSource.WeCom, V.T("项目周报", "Weekly report"), V.T("本周迭代已归档，下周计划见附件。", "This week's iteration is archived; next week's plan is in the attachment."), 26, read: true);
            Seed(V.T("微信", "WeChat"), NoticeSource.WeChat, "", "", 14, hasBody: false);
            Seed(V.T("Windows 安全中心", "Windows Security"), NoticeSource.System, V.T("扫描完成", "Scan finished"), V.T("没有发现威胁。", "No threats were found."), 31);
            Seed("WorkBuddy", NoticeSource.Other, V.T("任务已完成", "Task finished"), V.T("灵动岛通知页面的代码已经写完。", "The notification page of the island is done."), 55, read: true);

            TabNotify.IsChecked = true;
            _pinnedOpen = true;
            Expand();
            await Task.Delay(1800);
            Shot("2-alerts-all");
            log.Add($"alerts: {_alerts.Items.Count} kept, {_alerts.Unread} unread, reader available: {_toasts.Available}");
            log.Add("rows: " + NotifyList.DebugStates());
            await Task.Delay(2500);
            Shot("2b-alerts-settled");
            log.Add("rows settled: " + NotifyList.DebugStates());
            NotifyFilterWeChat.IsChecked = true;
            await Task.Delay(1500);
            Shot("3-alerts-wechat");
            NotifyFilterAll.IsChecked = true;
            await Task.Delay(600);

            // a real meeting: 6.5 seconds of whatever the computer is playing
            if (_meeting.Start(out var problem))
            {
                log.Add($"recorder: started in {_meeting.Folder}");
                await Task.Delay(6500);
                MarkMoment();
                await Task.Delay(400);
                TabMeeting.IsChecked = true;
                await Task.Delay(900);
                Shot("4-meeting-recording");
                log.Add($"recorder: levels mic={_meeting.MicLevel:0.000} system={_meeting.SystemLevel:0.000}");
                SetMode(Mode.Compact);
                await Task.Delay(900);
                Shot("5-pill-recording");
                await _meeting.StopAsync();
                log.Add($"recorder: outcome {_meeting.LastOutcome}, file {_meeting.OutputFile}, error {_meeting.LastError}");
                if (_meeting.OutputFile is { } mp3) log.Add($"recorder: mp3 bytes {new FileInfo(mp3).Length}");
            }
            else log.Add("recorder: could not start: " + problem);

            TabMeeting.IsChecked = true;
            _pinnedOpen = true;
            Expand();
            await Task.Delay(1400);
            Shot("6-meeting-saved");

            TabChat.IsChecked = true;
            await Task.Delay(900);
            Shot("7-chat");
            TabNotes.IsChecked = true;
            await Task.Delay(900);
            Shot("8-notes");
            SetMode(Mode.Compact);
            await Task.Delay(1000);
            Shot("9-pill-idle");
            TabNotify.IsChecked = true;
            _pinnedOpen = true;
            Expand();
            await Task.Delay(1400);
            Shot("10-home");
            SetMode(Mode.Compact);
            TabSettings.IsChecked = true;
            Expand();
            await Task.Delay(1600);
            Shot("11-settings");
            SetMode(Mode.Compact);
        }
        catch (Exception ex) { log.Add("FAILED: " + ex + "\n" + ex.StackTrace); }
        File.WriteAllLines(Path.Combine(dir, "verjot-shots.txt"), log);
    }

    [DllImport("user32.dll", EntryPoint = "IsWindowVisible")] private static extern bool TestIsWindowVisible(IntPtr h);
    [DllImport("user32.dll", EntryPoint = "ShowWindow")] private static extern bool TestShowWindow(IntPtr h, int command);

    /// <summary>
    /// Test run <c>--run focuscheck &lt;dir&gt;</c>: a click on a notice must bring the program up — a minimized
    /// program with a window, and WeChat sitting in its tray (through its own link).
    /// </summary>
    private async Task FocusCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        Settings.ReadOnly = true;
        NoClickOutside = true;
        var log = new List<string>();
        try
        {
            var notepad = Process.Start(new ProcessStartInfo("notepad.exe") { UseShellExecute = true });
            await Task.Delay(1800);
            notepad!.Refresh();
            IntPtr window = notepad.MainWindowHandle;
            log.Add($"notepad pid={notepad.Id} hwnd=0x{window:X} visible={TestIsWindowVisible(window)}");
            TestShowWindow(window, 6);   // SW_MINIMIZE: as if it were behind something
            await Task.Delay(600);
            log.Add($"minimized: iconic={Native.IsIconic(window)} foreground=0x{Native.GetForegroundWindow():X}");
            IntPtr before = Native.GetForegroundWindow();
            log.Add($"foreground before: 0x{before:X} class={Native.ClassName(before)} title={Native.WindowText(before)}");
            BringUp(new Notice { Sender = new Sender { Name = "Notepad", Process = "notepad", Source = NoticeSource.Other }, Window = window, Title = "test" });
            for (int i = 0; i < 8; i++)
            {
                await Task.Delay(150);
                IntPtr fg = Native.GetForegroundWindow();
                log.Add($"t+{150 * (i + 1)}ms: fg=0x{fg:X} ({Native.ClassName(fg)}) notepadIconic={Native.IsIconic(window)}");
            }
            try { notepad.Kill(); } catch { /* already gone */ }

            // WeChat lives in its tray here: its link must bring the window up
            BringUp(new Notice { Sender = new Sender { Name = V.T("微信", "WeChat"), Source = NoticeSource.WeChat, Process = "Weixin" }, HasBody = false });
            var sequence = new List<string>();
            for (int i = 0; i < 15; i++)
            {
                await Task.Delay(200);
                IntPtr fg = Native.GetForegroundWindow();
                sequence.Add($"0x{fg:X}({Native.ClassName(fg)})");
                if (Process.GetProcessesByName("Weixin").Any(p => p.MainWindowHandle == fg)) break;
            }
            var wechat = Process.GetProcessesByName("Weixin").FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
            IntPtr chatWindow = wechat?.MainWindowHandle ?? IntPtr.Zero;
            wechat?.Dispose();
            log.Add("foreground after the WeChat click: " + string.Join(" ", sequence));
            log.Add($"WeChat window 0x{chatWindow:X} class={Native.ClassName(chatWindow)} visible={(chatWindow != IntPtr.Zero && TestIsWindowVisible(chatWindow))}");
        }
        catch (Exception ex) { log.Add("FAILED: " + ex); }
        File.WriteAllLines(Path.Combine(dir, "focuscheck.txt"), log);
    }

    /// <summary>Test run <c>--run restcheck &lt;dir&gt;</c>: the resting bar — quiet folds to the bar, a notice
    /// brings the pill back and keeps it, a cursor over the bar wakes it.</summary>
    private async Task RestCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        string file = Path.Combine(dir, "restcheck.txt");
        // written after every step: if the run is cut short, the log still says how far it got
        void Say(string line) { log.Add(line); try { File.WriteAllLines(file, log); } catch { } }
        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            _settings.RestMode = "idle";
            _settings.ExpandOnHover = false;   // pictures of the pill itself, not of an opening page
            _settings.MirrorNotifications = false;   // this PC's own notices must not decide the test
            _settings.SmartIsland = false;           // no "don't open while typing" from a real keyboard
            _settings.HideInFullscreen = false;
            _fakeCursor = new Native.POINT { X = 40, Y = 900 };   // the real cursor must not sit on the island
            // a known starting point, whatever the last run left in the settings file
            if (_hidden) ShowIsland();
            _settings.Hidden = false;
            TabNotify.IsChecked = true;
            if (_mode != Mode.Compact) SetMode(Mode.Compact);
            await Task.Delay(800);

            // what keeps the island out, when it does not fold: the same conditions CanRest looks at
            string Why() => $"unread={_unread} live={_liveIds.Count} rec={_meeting.IsRecording} mode={_mode} " +
                            $"over={OverIsland}/{Handle.IsMouseOver} menus={_menusOpen} toast={_toastTimer.IsEnabled} " +
                            $"hidden={_hidden}/{_fullscreenHidden} drag={_dragging} edit={_editMode} pin={_pinnedOpen} typing={Typing} " +
                            $"springs={_w.IsSettled}/{_h.IsSettled} delay={_restDelay.IsEnabled}";

            // quiet again: no notice on screen, nothing queued, the shape settled
            async Task Settle()
            {
                _alerts.MarkAllRead();
                _alerts.Clear(null);
                _alertQueue.Clear();
                _toastTimer.Stop();
                if (_mode != Mode.Compact) SetMode(Mode.Compact);
                for (int i = 0; i < 10 && !_resting; i++) await Task.Delay(700);
                await Task.Delay(320);   // the fade-out has finished: the bar alone is on screen
            }

            void Shot(string name)
            {
                if (PresentationSource.FromVisual(Root) is not System.Windows.Interop.HwndSource src) { Say(name + ": no source"); return; }
                if (src.RootVisual is not FrameworkElement root) return;
                root.UpdateLayout();
                int w = (int)Math.Ceiling(root.ActualWidth), h = (int)Math.Ceiling(Math.Min(root.ActualHeight, 260));
                var rtb = new RenderTargetBitmap(w * 2, h * 2, 192, 192, PixelFormats.Pbgra32);
                rtb.Render(root);
                ScreenGrab.SavePng(rtb, Path.Combine(dir, name + ".png"));
            }

            // 1. quiet: the island folds into the bar
            await Settle();
            Say($"quiet: resting={_resting} island={Island.Visibility} handle={Handle.Visibility} | " +
                $"{(_resting && Island.Visibility == Visibility.Hidden && Handle.Visibility == Visibility.Visible ? "PASS" : "FAIL")} | {Why()}");
            Shot("rest-bar");

            // 2. a notice: the pill comes back and stays while unread
            _alerts.Add(new Notice { Id = 999001, Sender = new Sender { Name = "Test", Source = NoticeSource.Other }, Title = "测试通知", Body = "常驻显示验证", At = DateTime.Now });
            await Task.Delay(1200);
            Say($"notice: resting={_resting} island={Island.Visibility} unread={_unread} mode={_mode} | " +
                $"{(!_resting && Island.Visibility == Visibility.Visible ? "PASS" : "FAIL")}");
            Shot("rest-notice");

            // 3. read and cleared: the notice has had its moment, then the island folds again
            int had = _alerts.Items.Count;
            await Settle();
            Say($"cleared({had}): resting={_resting} island={Island.Visibility} handle={Handle.Visibility} | " +
                $"{(_resting && Handle.Visibility == Visibility.Visible ? "PASS" : "FAIL")} | {Why()}");
            Shot("rest-bar-again");

            // 4. a cursor over the bar: the island wakes…
            Handle_MouseEnter(Handle, null!);
            await Task.Delay(600);
            Say($"hover: resting={_resting} island={Island.Visibility} handle={Handle.Visibility} mode={_mode} | " +
                $"{(!_resting && Island.Visibility == Visibility.Visible ? "PASS" : "FAIL")}");
            Shot("rest-wake");

            // 5. …and with hover-to-open on (the default), brushing past the bar opens the island
            _settings.ExpandOnHover = true;
            await Settle();
            Say($"quiet again: resting={_resting} island={Island.Visibility} | {Why()}");
            Handle_MouseEnter(Handle, null!);
            Say($"wake called: expandDelay={_expandDelay.IsEnabled} typing={Typing} hover={_settings.ExpandOnHover}");
            for (int i = 0; i < 10 && _h.Value < 150; i++) await Task.Delay(400);   // the page has its full height
            await Task.Delay(500);
            var pg = CurrentPage;
            pg.Measure(new Size(pg.Width, double.PositiveInfinity));
            Say($"hover opens: resting={_resting} mode={_mode} island={Island.Visibility} w={Island.ActualWidth:0} h={Island.ActualHeight:0} " +
                    $"page={pg.Name} vis={pg.Visibility} desired={pg.DesiredSize.Height:0} target={TargetSize(Mode.Expanded).Height:0} spring={_h.Target:0}/{_h.Value:0}");
            Shot("rest-open");

            // 6. "always": the pill stays out even when everything is quiet
            _settings.RestMode = "always";
            ApplyRestMode();
            _alerts.MarkAllRead(); _alerts.Clear(null); _alertQueue.Clear(); _toastTimer.Stop();
            SetMode(Mode.Compact);
            await Task.Delay(4500);
            Say($"always: resting={_resting} island={Island.Visibility} handle={Handle.Visibility} | " +
                $"{(!_resting && Island.Visibility == Visibility.Visible ? "PASS" : "FAIL")}");
            Shot("rest-always");

            // 7. a timed choice: stays out while the wait runs, folds when it is over (unread or not)
            _settings.RestMode = "3";
            ApplyRestMode();
            _alerts.Add(new Notice { Id = 999002, Sender = new Sender { Name = "Test", Source = NoticeSource.Other }, Title = "定时收起验证", Body = "到点即使未读也收起", At = DateTime.Now });
            await Task.Delay(1500);
            Say($"timed waiting: resting={_resting} unread={_unread} dueIn={(int)(_restDue - DateTime.Now).TotalSeconds}s | " +
                $"{(!_resting && _unread > 0 && (_restDue - DateTime.Now).TotalSeconds > 150 ? "PASS" : "FAIL")}");
            _restDue = DateTime.Now.AddMilliseconds(200);   // the deadline arrives (3 real minutes are too long for a test)
            // the pile must still be unread when the deadline passes — that is the whole point of a timed choice
            foreach (var n in _alerts.Items) n.Read = false;
            _unread = _alerts.Unread;
            for (int i = 0; i < 12 && !_resting; i++) await Task.Delay(400);
            await Task.Delay(320);
            Say($"timed folded: resting={_resting} island={Island.Visibility} handle={Handle.Visibility} unread={_unread} | " +
                $"{(_resting && Island.Visibility == Visibility.Hidden && Handle.Visibility == Visibility.Visible ? "PASS" : "FAIL")} (folds on time even with notices unread) | {Why()} dueIn={(int)(_restDue - DateTime.Now).TotalSeconds}s");
            Shot("rest-timed");

            // 8. a new notice brings it back and the wait starts over
            _alerts.Add(new Notice { Id = 999003, Sender = new Sender { Name = "Test", Source = NoticeSource.Other }, Title = "唤醒验证", Body = "新通知重新计时", At = DateTime.Now });
            await Task.Delay(1200);
            Say($"timed woke: resting={_resting} island={Island.Visibility} unread={_unread} dueIn={(int)(_restDue - DateTime.Now).TotalSeconds}s | " +
                $"{(!_resting && Island.Visibility == Visibility.Visible && (_restDue - DateTime.Now).TotalSeconds > 150 ? "PASS" : "FAIL")}");

            // 9. back to the default: quiet folds again, so the choice really is per-setting
            _settings.RestMode = "idle";
            ApplyRestMode();
            await Settle();
            Say($"idle again: resting={_resting} island={Island.Visibility} handle={Handle.Visibility} | " +
                $"{(_resting && Handle.Visibility == Visibility.Visible ? "PASS" : "FAIL")}");

            // 9b. a notice was on screen and left (clicked / folded): its five minutes must end with it,
            //     or the pill could not fold into the bar until they were over
            ShowToast("", "测试", "通知离场后不再挡住收起", null, ms: 300000);
            await Task.Delay(400);
            bool wasToast = _mode == Mode.Toast && _toastTimer.IsEnabled;
            SetMode(Mode.Compact);   // what clicking the notice does
            await Task.Delay(250);
            Say($"toast left: wasToast={wasToast} timer={_toastTimer.IsEnabled} | " +
                $"{(wasToast && !_toastTimer.IsEnabled ? "PASS" : "FAIL")}");
            for (int i = 0; i < 10 && !_resting; i++) await Task.Delay(500);
            await Task.Delay(320);
            Say($"rest after a toast: resting={_resting} island={Island.Visibility} | " +
                $"{(_resting && Island.Visibility == Visibility.Hidden ? "PASS" : "FAIL")} | {Why()}");

            // 9c. a tab keeps the keyboard focus after a click: that alone must not hold the open island out
            _settings.RestMode = "always";
            ApplyRestMode();
            _pinnedOpen = false;
            SetMode(Mode.Expanded);
            TabMeeting.IsChecked = true;
            await Task.Delay(500);
            Activate();
            TabMeeting.Focus();
            System.Windows.Input.Keyboard.Focus(TabMeeting);
            await Task.Delay(250);
            string focused = System.Windows.Input.Keyboard.FocusedElement?.GetType().Name ?? "none";
            TryCollapse();
            await Task.Delay(350);
            // a tool window cannot always be given the keyboard focus without a real click: then there is
            // nothing to prove here, and the line says so instead of pretending a failure
            Say($"focused tab collapses: focused={focused} focusWithin={IsKeyboardFocusWithin} mode={_mode} | " +
                $"{(focused == "RadioButton" ? (_mode == Mode.Compact ? "PASS" : "FAIL") : "SKIP (no keyboard focus without a real click)")}");
            _settings.RestMode = "idle";
            ApplyRestMode();

            // 10. the setting itself: four choices, the current one selected, on the behavior page
            _settings.RestMode = "3";
            TabSettings.IsChecked = true;
            SetMode(Mode.Expanded);
            // the section menu remembers the last one seen: go to "behavior" where this choice lives
            foreach (var chip in SettingsNavRow.Children.OfType<System.Windows.Controls.RadioButton>())
                if ((chip.Content as string) == "行为") chip.IsChecked = true;
            RefreshSettingsPage();
            await Task.Delay(900);
            var opts = RestBox.ItemsSource.Cast<RestOption>().ToList();
            string sel = (RestBox.SelectedItem as RestOption)?.Code ?? "<none>";
            Say($"setting: choices=[{string.Join(" | ", opts.Select(o => o.Code + ":" + o.Label))}] selected={sel} | " +
                $"{(opts.Count == 4 && sel == "3" && RestBox.IsVisible ? "PASS" : "FAIL")}");
            Shot("rest-setting");
            // the storage rows sit lower on the page: a full-height picture of the same section, plus the texts
            NotesPathBox.BringIntoView();
            await Task.Delay(400);
            if (PresentationSource.FromVisual(Root) is System.Windows.Interop.HwndSource full && full.RootVisual is FrameworkElement tallRoot)
            {
                tallRoot.UpdateLayout();
                int tw = (int)Math.Ceiling(tallRoot.ActualWidth), th = (int)Math.Ceiling(Math.Min(tallRoot.ActualHeight, 1100));
                var rtb2 = new RenderTargetBitmap(tw * 2, th * 2, 192, 192, PixelFormats.Pbgra32);
                rtb2.Render(tallRoot);
                ScreenGrab.SavePng(rtb2, Path.Combine(dir, "folders.png"));
            }
            Say($"folders: notes='{NotesPathBox.Text}' meetings='{MeetingsPathBox.Text}' " +
                $"notesBtn='{NotesPathBtn.Content}' | " +
                $"{(NotesPathBox.Text == VerjotFiles.NotesFolder && MeetingsPathBox.Text == VerjotFiles.MeetingsFolder && NotesPathBox.IsVisible ? "PASS" : "FAIL")}");
            // choosing through the box really changes the mode
            RestBox.SelectedItem = opts.First(o => o.Code == "always");
            await Task.Delay(400);
            Say($"setting applied: RestMode={_settings.RestMode} resting={_resting} | " +
                $"{(_settings.RestMode == "always" ? "PASS" : "FAIL")}");
            _settings.RestMode = "idle";
            ApplyRestMode();
        }
        catch (Exception ex) { Say("FAILED: " + ex); }
        File.WriteAllLines(Path.Combine(dir, "restcheck.txt"), log);
    }

    /// <summary>Test run <c>--run menushot &lt;dir&gt;</c>: pictures of the fixed-style menus — the island's
    /// right-click menu (dark and light island theme, to prove it never follows the theme) and the tray menu.</summary>
    private async Task MenuShotAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            Activate();
            await Task.Delay(600);

            void ShotMenu(string name)
            {
                if (PresentationSource.FromVisual(IslandMenu) is not System.Windows.Interop.HwndSource src) { log.Add(name + ": no source"); return; }
                Services.Native.KeepTopmost(src.Handle);
                if (src.RootVisual is not FrameworkElement root) return;
                root.UpdateLayout();
                int w = (int)Math.Ceiling(root.ActualWidth), h = (int)Math.Ceiling(root.ActualHeight);
                if (w <= 0 || h <= 0) { log.Add(name + ": empty"); return; }
                var rtb = new RenderTargetBitmap(w * 2, h * 2, 192, 192, PixelFormats.Pbgra32);
                rtb.Render(root);
                ScreenGrab.SavePng(rtb, Path.Combine(dir, name + ".png"));
                var texts = IslandMenu.Items.OfType<System.Windows.Controls.MenuItem>().Select(m => m.Header?.ToString() ?? "");
                log.Add($"{name}: {w}x{h} items=[{string.Join(" | ", texts)}]");
            }

            IslandMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Absolute;
            IslandMenu.HorizontalOffset = 200;
            IslandMenu.VerticalOffset = 200;
            // the real cursor must not rest on a menu item: its highlight would differ between the two shots
            Services.Native.SetCursorPos(40, 900);
            IslandMenu.IsOpen = true;
            await Task.Delay(1200);   // let the spring open finish
            ShotMenu("menu-dark");
            IslandMenu.IsOpen = false;
            await Task.Delay(400);

            bool wasDark = _settings.DarkTheme;
            ToggleTheme();
            await Task.Delay(600);
            IslandMenu.IsOpen = true;
            await Task.Delay(1200);
            ShotMenu("menu-light");
            IslandMenu.IsOpen = false;
            if (_settings.DarkTheme != wasDark) ToggleTheme();
            await Task.Delay(400);

            // the tray menu: its own fixed light card, drawn by WinForms
            if (_tray?.ContextMenuStrip is { } strip)
            {
                // a fixed spot, and the pointer well away from any row: a hover band would make the picture
                // depend on where the mouse happened to be
                var at = new System.Drawing.Point(240, 200);
                Services.Native.SetCursorPos(40, 900);
                strip.Show(at);
                await Task.Delay(400);
                strip.Refresh();   // make sure the first paint has happened before the picture
                await Task.Delay(500);
                var b = strip.Bounds;
                using var bmp = new System.Drawing.Bitmap(b.Width, b.Height);
                using (var g = System.Drawing.Graphics.FromImage(bmp))
                {
                    var hdc = g.GetHdc();
                    PrintWindow(strip.Handle, hdc, 2);
                    g.ReleaseHdc(hdc);
                }
                bmp.Save(Path.Combine(dir, "menu-tray.png"), System.Drawing.Imaging.ImageFormat.Png);
                var rows = strip.Items.OfType<System.Windows.Forms.ToolStripMenuItem>();
                log.Add($"tray: {b.Width}x{b.Height} items={strip.Items.Count} " +
                        $"images={strip.ShowImageMargin} font={strip.Font.SizeInPoints:0.##}pt " +
                        $"widths=[{string.Join(",", rows.Select(r => r.Width))}] " +
                        $"heights=[{string.Join(",", strip.Items.Cast<System.Windows.Forms.ToolStripItem>().Select(r => r.Height))}]");
                log.Add($"tray labels: {string.Join(" | ", rows.Select(r => r.Text + (r.ShortcutKeyDisplayString is { Length: > 0 } k ? " [" + k + "]" : "")))}");
                strip.Close();
            }
        }
        catch (Exception ex) { log.Add("FAILED: " + ex); }
        File.WriteAllLines(Path.Combine(dir, "menushot.txt"), log);
    }

    [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr hwnd, IntPtr dc, uint flags);
}
#endif
