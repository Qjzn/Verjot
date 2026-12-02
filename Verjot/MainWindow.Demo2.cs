#if DEBUG
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// <c>--run demo2 &lt;dir&gt;</c>：产品演示录制。
/// 只做"产品自己会发生的事"：注入数据 → 切换状态 → 连续抓取窗口帧（2× 渲染），不注入鼠标。
/// 覆盖：通知查看、剪贴板、速记、会议录制、下载进度、设置-主题切换。
/// </summary>
public partial class MainWindow
{
    private int _d2Index;
    private List<string> _d2Log = [];

    private BitmapSource? GrabAt(double scale)
    {
        try
        {
            if (PresentationSource.FromVisual(Island) is System.Windows.Interop.HwndSource src && src.RootVisual is FrameworkElement root)
            {
                root.UpdateLayout();
                return Grab(root, scale);
            }
        }
        catch { }
        return Grab(Island, scale);
    }

    private void CaptureLoop(string dir, double scale)
    {
        Directory.CreateDirectory(dir);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        long last = -999;

        // 透明置顶窗口不会被屏幕抓取（BitBlt）拿到，但能渲染抓帧——玻璃因此有真实质感。
        CompositionTarget.Rendering += OnFrame;
        void OnFrame(object? sender, EventArgs e)
        {
            if (!_d2Running) { CompositionTarget.Rendering -= OnFrame; return; }
            if (sw.ElapsedMilliseconds - last < 60) return;   // ~16 fps: leaves the UI thread room to animate
            last = sw.ElapsedMilliseconds;
            BitmapSource? shot = null;
            try { shot = GrabAt(scale); } catch { }
            if (shot == null) return;
            int idx = _d2Index++;
            string file = Path.Combine(dir, $"d{idx:00000}.png");
            Task.Run(() => { try { ScreenGrab.SavePng(shot, file); } catch { } });
        }
    }

    private bool _d2Running;

    private async Task Demo2RunAsync(string dir)
    {
        var log = _d2Log;
        void Say(string s) => log.Add($"{DateTime.Now:mm:ss.fff} f{_d2Index:0000} {s}");
        Directory.CreateDirectory(dir);

        Settings.ReadOnly = true;
        _settings.MirrorNotifications = true;
        _settings.SmartIsland = true;
        _settings.Sounds = false;
        _settings.PillClock = "time";
        _settings.DarkTheme = true;               // 深色主题
        _settings.ThemeId = "liquid";             // 液态玻璃（深色半透明）
        _settings.LiquidTint = 44;                // 透一点，玻璃感更明显
        _settings.LiquidWaves = true;
        _settings.ShowProgress = true;
        ApplyTheme();
        ApplyLook();
        if (_hidden) ShowIsland();
        _pinnedOpen = true;

        var wecom = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\WXWork\upgrade\WXWork.exe");
        var wechat = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\xwechat\update\patch\4.2.1.11\Weixin.exe");
        var chrome = AppLogo(@"C:\Program Files\Google\Chrome\Application\chrome.exe");

        _alerts.Clear(null);
        _clips.Clear();
        _clips.Add(new ClipItem("下周一定稿：把灵动岛的交互再做顺一点", null, null, DateTime.Now, ""));
        _clips.Add(new ClipItem(null, MakeThumb(480, 300), null, DateTime.Now.AddMinutes(-3), "截图.png"));
        _clips.Add(new ClipItem("https://github.com/Qjzn/Verjot/releases/tag/v1.0.0", null, null, DateTime.Now.AddMinutes(-8), ""));
        _clips.Add(new ClipItem(null, null, new[] { @"C:\报告\会议纪要.docx", @"C:\报告\数据.xlsx" }, DateTime.Now.AddMinutes(-15)));

        // 演示必须"看得见"：窗口置顶 + 移到主屏顶部中央
        var win = Window.GetWindow(Island);
        if (win != null) win.Topmost = true;
        _settings.Docked = true;
        ApplyDock(animate: false);
        AlignIsland();                       // back to the exact top centre

        SetMode(Mode.Compact);
        await Task.Delay(1500);

        _d2Running = true;
        CaptureLoop(dir, 1.15);
        await Task.Delay(600);
        var r0 = Island.PointToScreen(new Point(0, 0));
        Say($"island rect {r0.X:0},{r0.Y:0} size {Island.ActualWidth:0}x{Island.ActualHeight:0} visible={Island.IsVisible}");
        try
        {
            using var full = new System.Drawing.Bitmap(GetSystemMetrics(78), GetSystemMetrics(79));
            using (var g = System.Drawing.Graphics.FromImage(full))
                g.CopyFromScreen(GetSystemMetrics(76), GetSystemMetrics(77), 0, 0, new System.Drawing.Size(GetSystemMetrics(78), GetSystemMetrics(79)));
            full.Save(Path.Combine(dir, "_fullscreen.png"), System.Drawing.Imaging.ImageFormat.Png);
        }
        catch { }
        Say("record start · compact");

        // ① 通知到达（三条，展示岛上显示与未读累加）
        _alerts.Add(new Notice { Id = 980001, Sender = new Sender { Name = "企业微信", Source = NoticeSource.WeCom, Logo = wecom }, Title = "产品评审改到 15:30", Body = "张伟：会议室 3F-东", At = DateTime.Now });
        Say("notice 1");
        await Task.Delay(3800);
        _alerts.Add(new Notice { Id = 980002, Sender = new Sender { Name = "微信", Source = NoticeSource.WeChat, Logo = wechat }, Title = "项目群 · 3 条新消息", Body = "王敏：评审材料我传到群文件了", At = DateTime.Now.AddMinutes(-3) });
        _alerts.Add(new Notice { Id = 980003, Sender = new Sender { Name = "Chrome", Source = NoticeSource.Other, Logo = chrome }, Title = "素材包.zip 已下载", Body = "48.2 MB · 双击打开", At = DateTime.Now.AddMinutes(-6) });
        Say("notice 2,3");
        await Task.Delay(3600);

        // ② 展开看通知（四条真实通知，逐条浏览）
        SetMode(Mode.Expanded);
        TabNotify.IsChecked = false;
        await Task.Delay(60);
        TabNotify.IsChecked = true;
        for (int i = 0; i < 12 && NotifyPage.Visibility != Visibility.Visible; i++) await Task.Delay(100);
        await Task.Delay(2600);
        Say("notify page");

        // ③ 剪贴板页
        TabClip.IsChecked = false; await Task.Delay(50); TabClip.IsChecked = true;
        await Task.Delay(2600);
        Say("clip page");

        // ④ 速记页
        TabNotes.IsChecked = false; await Task.Delay(50); TabNotes.IsChecked = true;
        await Task.Delay(2600);
        Say("notes page");

        // ⑤ 会议页：开始录音 → 计时/波形 → 停止
        TabMeeting.IsChecked = false; await Task.Delay(50); TabMeeting.IsChecked = true;
        await Task.Delay(1500);
        MeetingStart_Click(MeetStartButton, new RoutedEventArgs());
        Say($"meeting start recording={_meeting.IsRecording}");
        await Task.Delay(5200);
        MeetingStart_Click(MeetStartButton, new RoutedEventArgs());
        Say($"meeting stop recording={_meeting.IsRecording}");
        await Task.Delay(2200);

        // ⑥ 下载进度（在岛上）
        SetMode(Mode.Compact);
        await Task.Delay(700);
        for (int p = 12; p <= 94; p += 6)
        {
            _progress.Demo("Chrome", p);
            await Task.Delay(220);
        }
        Say("download progress");
        await Task.Delay(1800);
        _progress.Demo(null, 0);

        // ⑦ 设置页：主题切换（浅 → 深），再切回
        SetMode(Mode.Expanded);
        TabSettings.IsChecked = false; await Task.Delay(50); TabSettings.IsChecked = true;
        await Task.Delay(2600);
        Say("settings page");
        DarkSwitch_Click(DarkSwitch, new RoutedEventArgs());
        await Task.Delay(2600);
        Say("theme dark");
        DarkSwitch_Click(DarkSwitch, new RoutedEventArgs());
        await Task.Delay(2200);
        Say("theme light");

        // ⑧ 收回
        SetMode(Mode.Compact);
        await Task.Delay(1400);
        _d2Running = false;
        await Task.Delay(400);
        Say($"done frames={_d2Index}");
        File.WriteAllLines(Path.Combine(dir, "demo2.txt"), log);
    }
}
#endif