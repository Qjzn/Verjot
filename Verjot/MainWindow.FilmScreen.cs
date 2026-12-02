#if DEBUG
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using Pen = System.Drawing.Pen;
using Point = System.Windows.Point;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// <c>--run rec &lt;dir&gt;</c>：真桌面整屏录制。
/// 一个进程里同时做三件事：注入通知、用真鼠标点击、每帧抓全屏（并把真光标画上去）。
/// 结果就是"真窗口 + 真岛 + 真光标"的素材，不需要后期拼。
/// </summary>
public partial class MainWindow
{
    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT p);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint n, INP[] inputs, int size);

    [StructLayout(LayoutKind.Sequential)]
    private struct INP { public uint type; public MD mi; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MD { public int dx, dy; public uint data, flags, time; public IntPtr extra; }

    private const uint IN_MOUSE = 0, M_MOVE = 1, M_ABS = 0x8000, M_DOWN = 2, M_UP = 4;

    private static void CurTo(int x, int y)
    {
        int vx = GetSystemMetrics(76), vy = GetSystemMetrics(77);
        int vw = GetSystemMetrics(78), vh = GetSystemMetrics(79);
        var nx = (int)Math.Clamp((x - vx) * 65535.0 / Math.Max(1, vw - 1), 0, 65535);
        var ny = (int)Math.Clamp((y - vy) * 65535.0 / Math.Max(1, vh - 1), 0, 65535);
        SendInput(1, [new INP { type = IN_MOUSE, mi = new MD { dx = nx, dy = ny, flags = M_MOVE | M_ABS } }], Marshal.SizeOf<INP>());
    }

    private static void MDown() => SendInput(1, [new INP { type = IN_MOUSE, mi = new MD { flags = M_DOWN } }], Marshal.SizeOf<INP>());
    private static void MUp() => SendInput(1, [new INP { type = IN_MOUSE, mi = new MD { flags = M_UP } }], Marshal.SizeOf<INP>());

    private static async Task Glide(int x0, int y0, int x1, int y1, int steps = 16)
    {
        for (int i = 1; i <= steps; i++)
        {
            double t = i / (double)steps, e = t * t * (3 - 2 * t);
            CurTo((int)(x0 + (x1 - x0) * e), (int)(y0 + (y1 - y0) * e));
            await Task.Delay(16);
        }
    }

    private static async Task RealClick(int x, int y, int hold = 90)
    {
        GetCursorPos(out var p);
        await Glide(p.X, p.Y, x, y, 18);
        await Task.Delay(240);
        MDown();
        await Task.Delay(hold);
        MUp();
        await Task.Delay(160);
    }

    private bool _recOn;
    private int _recIndex;
    private string _recDir = "";

    private void StartScreenRecording(string dir)
    {
        _recDir = dir;
        Directory.CreateDirectory(dir);
        _recOn = true;
        var t = new Thread(() =>
        {
            int vx = GetSystemMetrics(76), vy = GetSystemMetrics(77);
            int sw = GetSystemMetrics(78), sh = GetSystemMetrics(79);   // the whole virtual desktop
            using var bmp = new Bitmap(sw, sh);
            using var g = Graphics.FromImage(bmp);
            var sw2 = System.Diagnostics.Stopwatch.StartNew();
            int target = 40;  // ~25 fps
            while (_recOn)
            {
                try
                {
                    g.CopyFromScreen(vx, vy, 0, 0, new System.Drawing.Size(sw, sh), CopyPixelOperation.SourceCopy);
                    GetCursorPos(out var c); c.X -= vx; c.Y -= vy;
                    // the real pointer, drawn where it really is
                    using (var pen = new Pen(System.Drawing.Color.FromArgb(230, 20, 24, 32), 2f))
                    using (var fill = new System.Drawing.SolidBrush(System.Drawing.Color.White))
                    {
                        var pts = new System.Drawing.Point[]
                        {
                            new System.Drawing.Point(c.X, c.Y),
                            new System.Drawing.Point(c.X, c.Y + 22),
                            new System.Drawing.Point(c.X + 6, c.Y + 15),
                            new System.Drawing.Point(c.X + 14, c.Y + 26),
                            new System.Drawing.Point(c.X + 18, c.Y + 23),
                            new System.Drawing.Point(c.X + 10, c.Y + 12),
                            new System.Drawing.Point(c.X + 17, c.Y + 11),
                        };
                        g.FillPolygon(fill, pts);
                        g.DrawPolygon(pen, pts);
                    }
                    bmp.Save(Path.Combine(_recDir, $"r{_recIndex:00000}.jpg"), ImageFormat.Jpeg);
                    _recIndex++;
                }
                catch { }
                int wait = target - (int)sw2.ElapsedMilliseconds % target;
                if (wait > 0) Thread.Sleep(wait);
            }
        })
        { IsBackground = true };
        t.Start();
    }

    private void StopScreenRecording() => _recOn = false;

    private async Task FilmScreenRunAsync(string dir)
    {
        var log = new List<string>();
        void Say(string s) { log.Add($"{DateTime.Now:mm:ss.fff} f{_recIndex:0000} {s}"); }
        try
        {
            Settings.ReadOnly = false;
            _settings.MirrorNotifications = true;
            _settings.Sounds = true;
            _settings.PillClock = "time";
            _settings.DarkTheme = false;
            _settings.IslandScale = 100;
            ClickThrough(false);
            ApplyLook();
            if (_hidden) ShowIsland();

            _alerts.Clear(null);
            _clips.Clear();
            SetMode(Mode.Compact);
            await Task.Delay(1500);

            StartScreenRecording(dir);
            await Task.Delay(1200);
            Say("recording start");

            // ① 空闲 2 秒（观众看清岛在桌面顶部）
            await Task.Delay(2000);

            // ② 通知到达 → Toast 探头
            var wecom = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\WXWork\upgrade\WXWork.exe");
            _alerts.Add(new Notice { Id = 960001, Sender = new Sender { Name = "企业微信", Source = NoticeSource.WeCom, Logo = wecom }, Title = "产品评审改到 15:30", Body = "张伟：会议室 3F-东", At = DateTime.Now });
            Say("notice 1");
            await Task.Delay(4200);

            _alerts.Add(new Notice { Id = 960002, Sender = new Sender { Name = "企业微信", Source = NoticeSource.WeCom, Logo = wecom }, Title = "李工 @了你", Body = "接口文档我看完了，有两条注释要补", At = DateTime.Now.AddMinutes(-5) });
            _alerts.Add(new Notice { Id = 960003, Sender = new Sender { Name = "微信", Source = NoticeSource.WeChat, Logo = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\xwechat\update\patch\4.2.1.11\Weixin.exe") }, Title = "项目群 · 3 条新消息", Body = "王敏：评审材料我传到群文件了", At = DateTime.Now.AddMinutes(-8) });
            Say("notice 2,3");
            await Task.Delay(3600);

            // ③ 点 Toast：产品行为 = 打开来源应用，岛收起
            GetCursorPos(out var cur);
            var pill = Island.PointToScreen(new Point(Island.ActualWidth / 2, Island.ActualHeight / 2));
            Say($"toast at {pill.X:0},{pill.Y:0} mode={_mode}");
            await RealClick((int)pill.X, (int)pill.Y);
            await Task.Delay(1600);
            Say($"after toast click, mode={_mode}");

            // ④ 等它自己回到收起，再点一下 → 展开
            _alerts.Clear(null);
            await Glide((int)pill.X, (int)pill.Y, 300, 700, 14);
            for (int i = 0; i < 40 && _mode != Mode.Compact; i++) await Task.Delay(100);
            if (_mode != Mode.Compact) SetMode(Mode.Compact);
            await Task.Delay(700);
            Say($"folded, mode={_mode}");

            await RealClick((int)pill.X, (int)pill.Y);
            for (int i = 0; i < 25 && _mode != Mode.Expanded; i++) await Task.Delay(100);
            Say($"after pill click, mode={_mode}");
            await Task.Delay(1200);

            // ⑤ 点「剪贴板」页签
            var clipTab = TabClip.PointToScreen(new Point(TabClip.ActualWidth / 2, TabClip.ActualHeight / 2));
            await RealClick((int)clipTab.X, (int)clipTab.Y);
            await Task.Delay(1800);
            Say($"clip tab checked={TabClip.IsChecked}");

            // ⑥ 点第一条剪贴记录（复制回剪贴板）
            var row = new Point(clipTab.X, clipTab.Y + 120);
            await RealClick((int)row.X, (int)row.Y, 80);
            await Task.Delay(1600);
            Say($"clip row clicked, clipboard={Clipboard.ContainsText()}");

            // ⑦ 点「通知」页签回去
            var notifyTab = TabNotify.PointToScreen(new Point(TabNotify.ActualWidth / 2, TabNotify.ActualHeight / 2));
            await RealClick((int)notifyTab.X, (int)notifyTab.Y);
            await Task.Delay(1500);
            Say($"notify tab checked={TabNotify.IsChecked}");

            // ⑧ 点岛外收起
            await RealClick(700, 780);
            await Task.Delay(1500);
            Say($"after outside click, mode={_mode}");

            StopScreenRecording();
            await Task.Delay(400);
            Say($"done, frames={_recIndex}");
        }
        catch (Exception ex) { Say("FAILED " + ex); StopScreenRecording(); }
        finally { File.WriteAllLines(Path.Combine(dir, "film.txt"), log); }
    }
}
#endif