#if DEBUG
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run demo &lt;dir&gt;</c>: drives the real app with the real mouse and captures every frame,
/// so the footage contains real clicks, real springs and real state changes.
/// Scenarios: notify → expand → clipboard → meeting → pet.
/// </summary>
public partial class MainWindow
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint n, INPUTS[] inputs, int size);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUTS { public uint type; public MOUSEDATA mi; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEDATA { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    private const uint IM = 0;
    private const uint MOVE = 0x0001, ABS = 0x8000, DOWN = 0x0002, UP = 0x0004;

    private static void PointerTo(int x, int y)
    {
        int sw = GetSystemMetrics(0), sh = GetSystemMetrics(1);   // physical pixels, not DIPs
        var nx = (int)Math.Clamp(x * 65535.0 / Math.Max(1, sw - 1), 0, 65535);
        var ny = (int)Math.Clamp(y * 65535.0 / Math.Max(1, sh - 1), 0, 65535);
        SendInput(1, [new INPUTS { type = IM, mi = new MOUSEDATA { dx = nx, dy = ny, dwFlags = MOVE | ABS } }], Marshal.SizeOf<INPUTS>());
    }

    private static void PressButton()
    {
        SendInput(1, [new INPUTS { type = IM, mi = new MOUSEDATA { dwFlags = DOWN } }], Marshal.SizeOf<INPUTS>());
    }

    private static void ReleaseButton()
    {
        SendInput(1, [new INPUTS { type = IM, mi = new MOUSEDATA { dwFlags = UP } }], Marshal.SizeOf<INPUTS>());
    }

    /// <summary>A hand, not a teleport: many small steps, then press and release with a real interval.</summary>

    /// <summary>WPF gives DIPs; the pointer moves in physical pixels. Convert before clicking, or the
    /// click lands beside the island on a scaled display.</summary>
    private Point ToPhysical(Visual v, Point p)
    {
        var source = PresentationSource.FromVisual(v);
        if (source?.CompositionTarget == null) return p;
        var m = source.CompositionTarget.TransformToDevice;
        return p;   // PointToScreen already returns physical pixels here
    }

    private static async Task ClickAtAsync(double x, double y, int steps = 14, int stepMs = 14)
    {
        Native.GetCursorPos(out var from);
        for (int i = 1; i <= steps; i++)
        {
            double t = i / (double)steps;
            double e = t * t * (3 - 2 * t);
            PointerTo((int)(from.X + (x - from.X) * e), (int)(from.Y + (y - from.Y) * e));
            await Task.Delay(stepMs);
        }
        await Task.Delay(260);   // settle: the island wakes on hover first
        PressButton();
        await Task.Delay(90);    // a press that lasts, so WPF sees both edges
        ReleaseButton();
        await Task.Delay(120);
    }

    private static async Task MoveToAsync(double x, double y, int steps = 12)
    {
        Native.GetCursorPos(out var from);
        for (int i = 1; i <= steps; i++)
        {
            double t = i / (double)steps;
            double e = t * t * (3 - 2 * t);
            PointerTo((int)(from.X + (x - from.X) * e), (int)(from.Y + (y - from.Y) * e));
            await Task.Delay(14);
        }
    }

    private List<string> _demoFrames = [];
    private DateTime _demoLast = DateTime.MinValue;
    private string _demoDir = "";

    private void StartCapture(string dir)
    {
        _demoDir = dir;
        Directory.CreateDirectory(dir);
        CompositionTarget.Rendering += OnDemoTick;
    }

    private void StopCapture(string dir)
    {
        CompositionTarget.Rendering -= OnDemoTick;
        File.WriteAllLines(Path.Combine(dir, "frames.txt"), _demoFrames);
    }

    private void OnDemoTick(object? sender, EventArgs e)
    {
        var now = DateTime.UtcNow;
        if ((now - _demoLast).TotalMilliseconds < 33) return;
        _demoLast = now;
        try
        {
            var shot = GrabHi();
            if (shot == null) return;
            string file = $"f{_demoFrames.Count:0000}.png";
            ScreenGrab.SavePng(shot, Path.Combine(_demoDir, file));
            _demoFrames.Add(file);
        }
        catch { }
    }


    /// <summary>Fast probe: does hovering the pill open it? (HoverDelay = 100 ms in the source.)</summary>
    private async Task ProbeAsync()
    {
        var log = new List<string>();
        void Say(string t) => log.Add($"{DateTime.Now:mm:ss.fff}  {t}");
        try
        {
            Settings.ReadOnly = true;
            _settings.MirrorNotifications = false;
            _alerts.Clear(null);
            ClickThrough(false);              // capture needs the pointer to actually reach the island
            if (_hidden) ShowIsland();
            SetMode(Mode.Compact);
            await Task.Delay(1200);
            var raw = Island.PointToScreen(new Point(Island.ActualWidth / 2, Island.ActualHeight / 2));
            var scaled = ToPhysical(Island, raw);
            Say($"dpi={VisualTreeHelper.GetDpi(this).DpiScaleX:0.##} raw={raw.X:0},{raw.Y:0} scaled={scaled.X:0},{scaled.Y:0}");

            await MoveToAsync(raw.X, raw.Y, 16);
            await Task.Delay(600);
            Say($"raw move → hover={Island.IsMouseOver} mode={_mode} size={Island.ActualWidth:0}x{Island.ActualHeight:0}");

            await MoveToAsync(scaled.X, scaled.Y, 16);
            await Task.Delay(600);
            Say($"scaled move → hover={Island.IsMouseOver} mode={_mode} size={Island.ActualWidth:0}x{Island.ActualHeight:0}");

            for (int i = 0; i < 12; i++)
            {
                await Task.Delay(150);
                Say($"wait {i}: hover={Island.IsMouseOver} mode={_mode} size={Island.ActualWidth:0}x{Island.ActualHeight:0}");
                if (_mode == Mode.Expanded) break;
            }
        }
        catch (Exception ex) { Say("FAILED " + ex.Message); }
        finally { File.WriteAllLines(Path.Combine(Path.GetTempPath(), "probe.txt"), log); }
    }

    private async Task DemoRunAsync(string dir)
    {
        var log = new List<string>();
        void Say(string s) { log.Add($"{DateTime.Now:mm:ss.fff}  f{_demoFrames.Count:0000}  {s}"); }
        try
        {
            Settings.ReadOnly = true;
            _settings.MirrorNotifications = false;
            _settings.SmartIsland = false;
            _settings.PillClock = "time";
            _settings.Sounds = false;          // the film gets its sound in post
            if (_hidden) ShowIsland();
            _alerts.Clear(null);
            _clips.Clear();
            _clips.Add(new ClipItem("下周一定稿：把灵动岛的交互再做顺一点", null, null, DateTime.Now, ""));
            _clips.Add(new ClipItem(null, MakeThumb(480, 300), null, DateTime.Now, "截图.png"));
            _clips.Add(new ClipItem("github.com/Qjzn/Verjot/releases/tag/v1.0.0", null, null, DateTime.Now, ""));

            SetMode(Mode.Compact);
            await Task.Delay(1400);
            StartCapture(dir);
            await Task.Delay(600);
            Say("capture start, compact");

            // ── 场景 1：消息到达 → Toast 探头 → 自动收回
            _settings.MirrorNotifications = true;
            _alerts.Add(new Notice
            {
                Id = 940001,
                Sender = new Sender { Name = "企业微信", Source = NoticeSource.WeCom, Logo = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\WXWork\upgrade\WXWork.exe") },
                Title = "产品评审改到 15:30",
                Body = "张伟：会议室 3F-东",
                At = DateTime.Now,
            });
            Say($"notice added, mode={_mode}");
            await Task.Delay(3200);
            Say($"after toast, mode={_mode} unread={_alerts.Unread}");

            _alerts.Add(new Notice
            {
                Id = 940002,
                Sender = new Sender { Name = "微信", Source = NoticeSource.WeChat, Logo = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\xwechat\update\patch\4.2.1.11\Weixin.exe") },
                Title = "项目群 · 3 条新消息",
                Body = "李工 @你 看一下接口文档",
                At = DateTime.Now,
            });
            _alerts.Add(new Notice
            {
                Id = 940003,
                Sender = new Sender { Name = "Chrome", Logo = AppLogo(@"C:\Program Files\Google\Chrome\Application\chrome.exe"), Source = NoticeSource.Other },
                Title = "下载完成",
                Body = "素材包.zip · 75.6 MB",
                At = DateTime.Now,
            });
            await Task.Delay(2600);
            Say($"three notices, mode={_mode} unread={_alerts.Unread}");

            // ── 场景 2：点胶囊 → 展开 → 点页签 → 点空白收起
            // 点这条 Toast：产品行为是 BringUp —— 直接打开来源应用
            var toastHit = ToPhysical(Island, Island.PointToScreen(new Point(Island.ActualWidth / 2, Island.ActualHeight / 2)));
            await ClickAtAsync(toastHit.X, toastHit.Y);
            await Task.Delay(1500);
            Say($"after toast click, mode={_mode}");

            _alerts.Clear(null);   // 清空后再点，避免"已清除"的 toast 抢走这次点击
            await MoveToAsync(200, 520);
            for (int i = 0; i < 40 && _mode != Mode.Compact; i++) { await Task.Delay(100); }
            if (_mode != Mode.Compact) { SetMode(Mode.Compact); await Task.Delay(500); }
            Say($"folded, mode={_mode} size {Island.ActualWidth:0}x{Island.ActualHeight:0}");

            var pill = ToPhysical(Island, Island.PointToScreen(new Point(Island.ActualWidth / 2, Island.ActualHeight / 2)));
            Say($"dpi={VisualTreeHelper.GetDpi(this).DpiScaleX:0.##} pill at {pill.X:0},{pill.Y:0} size {Island.ActualWidth:0}x{Island.ActualHeight:0}");
            for (int attempt = 0; attempt < 3 && _mode != Mode.Expanded; attempt++)
            {
                await ClickAtAsync(pill.X, pill.Y);
                for (int i = 0; i < 16 && _mode != Mode.Expanded; i++) await Task.Delay(100);
                Say($"attempt {attempt + 1}: mode={_mode} size {Island.ActualWidth:0}x{Island.ActualHeight:0}");
                if (_mode != Mode.Expanded) { await MoveToAsync(pill.X - 260, pill.Y + 260); await Task.Delay(700); }
            }
            Say($"after click, mode={_mode} size {Island.ActualWidth:0}x{Island.ActualHeight:0} clipTabVisible={TabClip.IsVisible}");

            await Task.Delay(600);
            await Task.Delay(600);
            var clipTab = ToPhysical(TabClip, TabClip.PointToScreen(new Point(TabClip.ActualWidth / 2, TabClip.ActualHeight / 2)));
            await ClickAtAsync(clipTab.X, clipTab.Y, 10);
            await Task.Delay(1600);
            Say($"after tab click, clipTab={TabClip.IsChecked}");

            // ── 场景 3：剪贴板里点一条（真点击）
            var firstRow = new Point(clipTab.X, clipTab.Y + 150);
            await ClickAtAsync(firstRow.X, firstRow.Y, 8);
            await Task.Delay(1400);
            Say($"after clip row click, clipboard={(Clipboard.ContainsText() ? Clipboard.GetText()[..Math.Min(18, Clipboard.GetText().Length)] : "none")}");

            // ── 场景 4：点回通知页，再点会议页签、开始录音
            var notifyTab = ToPhysical(TabNotify, TabNotify.PointToScreen(new Point(TabNotify.ActualWidth / 2, TabNotify.ActualHeight / 2)));
            await ClickAtAsync(notifyTab.X, notifyTab.Y, 8);
            await Task.Delay(700);
            await Task.Delay(400);
            await Task.Delay(400);
            var meetTab = ToPhysical(TabMeeting, TabMeeting.PointToScreen(new Point(TabMeeting.ActualWidth / 2, TabMeeting.ActualHeight / 2)));
            await ClickAtAsync(meetTab.X, meetTab.Y, 8);
            await Task.Delay(700);
            await Task.Delay(800);   // the page has to be laid out before its button has a position
            await Task.Delay(800);   // the page has to be laid out before its button has a position
            var startBtn = ToPhysical(MeetStartButton, MeetStartButton.PointToScreen(new Point(MeetStartButton.ActualWidth / 2, MeetStartButton.ActualHeight / 2)));
            await ClickAtAsync(startBtn.X, startBtn.Y, 8);
            await Task.Delay(3000);
            Say($"after meeting start, recording={_meeting.IsRecording}");
            await ClickAtAsync(startBtn.X, startBtn.Y, 4);
            await Task.Delay(900);
            Say($"after meeting stop, recording={_meeting.IsRecording}");

            // ── 场景 5：点宠物换情绪
            if (_mode == Mode.Compact) SetMode(Mode.Expanded);
            await Task.Delay(700);
            var pet = ToPhysical(Character, Character.PointToScreen(new Point(Character.ActualWidth / 2, Character.ActualHeight / 2)));
            await ClickAtAsync(pet.X, pet.Y, 6);
            await Task.Delay(1200);
            Say("after pet poke");
            await Task.Delay(1600);
            await ClickAtAsync(pet.X, pet.Y, 4);
            await Task.Delay(1200);
            Say("after second poke");

            await Task.Delay(400);
            StopCapture(dir);
            Say($"done, frames={_demoFrames.Count}");
        }
        catch (Exception ex) { Say("FAILED " + ex); }
        finally { File.WriteAllLines(Path.Combine(dir, "demo.txt"), log); }
    }
}
#endif