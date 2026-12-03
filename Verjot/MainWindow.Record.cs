#if DEBUG
using System.Diagnostics;
using System.IO;
using System.Windows;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// <c>--run record &lt;dir&gt;</c>：真机交互录制。
///
/// 画面由 ffmpeg 的 ddagrab（Desktop Duplication）采集——拿的是 DWM 合成结果：
/// 透明/玻璃窗口、真实阴影、30fps，都不占 WPF 的 UI 线程，弹簧动画因此是顺的。
/// 交互用程序状态驱动（弹通知、展开、切页、录音、换主题），不抢用户的鼠标。
/// </summary>
public partial class MainWindow
{
    private Process? _rec;
    private string _ddaSource = "ddagrab=0:framerate=30";

    private void StartDdaGrab(string file, int seconds)
    {
        var ff = Environment.GetEnvironmentVariable("FFMPEG_PATH")
                 ?? @"C:\Users\Admin\AppData\Local\Microsoft\WinGet\Links\ffmpeg.exe";
        var psi = new ProcessStartInfo(ff)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
        };
        foreach (var a in new[]
                 {
                     "-hide_banner", "-loglevel", "error",
                     "-f", "lavfi", "-i", _ddaSource,
                     "-vf", "hwdownload,format=bgra",
                     "-t", seconds.ToString(), "-fps_mode", "cfr", "-r", "30",
                     "-c:v", "libx264", "-preset", "veryfast", "-crf", "18", "-pix_fmt", "yuv420p",
                     "-y", file,
                 })
            psi.ArgumentList.Add(a);
        _rec = Process.Start(psi);
    }

    private async Task RecordRunAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        void Say(string s) => log.Add($"{DateTime.Now:mm:ss.fff} {s}");

        Settings.ReadOnly = true;
        _settings.MirrorNotifications = true;
        _settings.SmartIsland = true;
        _settings.Sounds = false;
        _settings.PillClock = "time";
        _settings.DarkTheme = true;
        _settings.ThemeId = "liquid";
        _settings.LiquidTint = 44;
        _settings.LiquidWaves = true;
        _settings.ShowProgress = true;
        _settings.RestMode = "always";        // 录制期间绝不静息（否则会缩成细条再隐藏）
        _settings.HideInFullscreen = false;   // 最大化窗口会被判成全屏，岛一藏就录不到
        _settings.YieldToCursor = false;      // 不让位，避免被淡到 12%
        ApplyTheme();
        ApplyLook();
        if (_hidden) ShowIsland();

        // 录制必须看得见：置顶 + 回到屏幕顶部中央 + 不要静息变淡
        // 直接用 HWND 置顶：别的置顶窗口（IDE/浏览器）会压住岛，Window.Topmost 在这里不够用
        var hwnd = (PresentationSource.FromVisual(Island) as System.Windows.Interop.HwndSource)?.Handle ?? IntPtr.Zero;
        var keep = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        keep.Tick += (_, _) =>
        {
            try
            {
                if (hwnd == IntPtr.Zero) return;
                Native.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); // NOSIZE|NOMOVE|NOACTIVATE
            }
            catch { }
        };
        keep.Start();
        _settings.Docked = true;
        _settings.CenterX = null;          // 主屏
        _settings.Top = null;
        ApplyDock(animate: false);
        { var w0 = Window.GetWindow(Island); if (w0 != null) { w0.Left = 0; w0.Top = 0; } }
        AlignIsland();
        Say($"island at {Island.PointToScreen(new Point(0, 0))} size {Island.ActualWidth:0}x{Island.ActualHeight:0}");

        var wecom = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\WXWork\upgrade\WXWork.exe");
        var wechat = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\xwechat\update\patch\4.2.1.11\Weixin.exe");
        var chrome = AppLogo(@"C:\Program Files\Google\Chrome\Application\chrome.exe");

        _alerts.Clear(null);
        _clips.Clear();
        _clips.Add(new ClipItem("下周一定稿：把灵动岛的交互再做顺一点", null, null, DateTime.Now, ""));
        _clips.Add(new ClipItem(null, MakeThumb(480, 300), null, DateTime.Now.AddMinutes(-3), "截图.png"));
        _clips.Add(new ClipItem("https://github.com/Qjzn/Verjot/releases/tag/v1.0.0", null, null, DateTime.Now.AddMinutes(-8), ""));
        _clips.Add(new ClipItem(null, null, new[] { @"C:\报告\会议纪要.docx", @"C:\报告\数据.xlsx" }, DateTime.Now.AddMinutes(-15)));

        SetMode(Mode.Compact);
        await Task.Delay(1200);

        // 原生像素只截岛所在区域：岛在屏幕顶部中央，取 1400x900 的窗口，避免整屏缩放变糊
        var vs = GetSystemMetrics(78); var vw = GetSystemMetrics(78);
        int capW = 1400, capH = 900;
        int capX = (GetSystemMetrics(78) - capW) / 2;
        _ddaSource = "ddagrab=0:framerate=30:draw_mouse=1";   // full desktop: the region offset kept missing the island
        string file = Path.Combine(dir, "interaction.mp4");
        StartDdaGrab(file, 84);
        await Task.Delay(900);
        Say("capture start");

        // ① 待机 1.8s
        await Task.Delay(4200);

        // ② 通知到达 → 停留 → 收回
        _alerts.Add(new Notice { Id = 990001, Sender = new Sender { Name = "企业微信", Source = NoticeSource.WeCom, Logo = wecom }, Title = "产品评审改到 15:30", Body = "张伟：会议室 3F-东", At = DateTime.Now });
        Say("notice 1");
        await Task.Delay(6000);
        _alerts.Add(new Notice { Id = 990002, Sender = new Sender { Name = "微信", Source = NoticeSource.WeChat, Logo = wechat }, Title = "项目群 · 3 条新消息", Body = "王敏：评审材料我传到群文件了", At = DateTime.Now.AddMinutes(-2) });
        _alerts.Add(new Notice { Id = 990003, Sender = new Sender { Name = "Chrome", Source = NoticeSource.Other, Logo = chrome }, Title = "素材包.zip 已下载", Body = "48.2 MB · 双击打开", At = DateTime.Now.AddMinutes(-5) });
        Say("notice 2,3");
        await Task.Delay(4600);

        // ③ 展开通知页 → 剪贴板 → 速记 → 会议（逐页停留，动画完整）
        SetMode(Mode.Expanded);
        TabNotify.IsChecked = false; await Task.Delay(50); TabNotify.IsChecked = true;
        await Task.Delay(5200);
        Say("notify page");

        TabClip.IsChecked = false; await Task.Delay(50); TabClip.IsChecked = true;
        await Task.Delay(5000);
        Say("clip page");

        TabNotes.IsChecked = false; await Task.Delay(50); TabNotes.IsChecked = true;
        await Task.Delay(4600);
        Say("notes page");

        TabMeeting.IsChecked = false; await Task.Delay(50); TabMeeting.IsChecked = true;
        await Task.Delay(2200);
        MeetingStart_Click(MeetStartButton, new RoutedEventArgs());
        Say($"meeting start recording={_meeting.IsRecording}");
        await Task.Delay(7000);
        MeetingStart_Click(MeetStartButton, new RoutedEventArgs());
        Say("meeting stop");
        await Task.Delay(1500);

        // ④ 收起 → 下载进度 → 设置页切主题
        SetMode(Mode.Compact);
        await Task.Delay(800);
        for (int p = 15; p <= 92; p += 8)
        {
            _progress.Demo("Chrome", p);
            await Task.Delay(200);
        }
        Say("progress");
        await Task.Delay(1200);
        _progress.Demo(null, 0);

        SetMode(Mode.Expanded);
        TabSettings.IsChecked = false; await Task.Delay(50); TabSettings.IsChecked = true;
        await Task.Delay(1600);
        DarkSwitch_Click(DarkSwitch, new RoutedEventArgs());
        await Task.Delay(1800);
        DarkSwitch_Click(DarkSwitch, new RoutedEventArgs());
        Say("theme toggled");

        SetMode(Mode.Compact);
        await Task.Delay(1200);
        Say("done");

        try
        {
            if (_rec is { HasExited: false }) { await Task.Delay(1200); }
            if (_rec is { HasExited: false }) _rec.WaitForExit(4000);
        }
        catch { }
        File.WriteAllLines(Path.Combine(dir, "record.txt"), log);
    }
}
#endif