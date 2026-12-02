#if DEBUG
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// 演示数据预置：<c>--run seed</c>
/// 把录屏要用的通知、剪贴板、进度都灌好，然后**留在后台不下线**，你直接开录。
/// </summary>
public partial class MainWindow
{
    private async Task SeedRunAsync()
    {
        var log = new List<string>();
        void Say(string s) { log.Add(s); }

        Settings.ReadOnly = false;
        _settings.MirrorNotifications = true;    // 让注入的通知真的走到岛上
        _settings.SmartIsland = true;
        _settings.ShowProgress = true;
        _settings.Sounds = true;                 // 录屏要录到真机音效
        _settings.PillClock = "time";
        _settings.DarkTheme = false;
        _settings.IslandScale = 100;
        _settings.RestMode = "always";
        ApplyLook();
        ApplyRestMode();
        if (_hidden) ShowIsland();

        _alerts.Clear(null);
        _clips.Clear();

        // ── 通知：企业微信 2 条、微信 1 条、Chrome 1 条（都是真实 logo）
        var wecom = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\WXWork\upgrade\WXWork.exe");
        var wechat = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\xwechat\update\patch\4.2.1.11\Weixin.exe");
        var chrome = AppLogo(@"C:\Program Files\Google\Chrome\Application\chrome.exe");

        _alerts.Add(new Notice { Id = 950001, Sender = new Sender { Name = "企业微信", Source = NoticeSource.WeCom, Logo = wecom }, Title = "产品评审改到 15:30", Body = "张伟：会议室 3F-东，材料已上传", At = DateTime.Now.AddMinutes(-2) });
        _alerts.Add(new Notice { Id = 950002, Sender = new Sender { Name = "企业微信", Source = NoticeSource.WeCom, Logo = wecom }, Title = "李工 @了你", Body = "接口文档我看完了，有两条注释要补", At = DateTime.Now.AddMinutes(-6) });
        _alerts.Add(new Notice { Id = 950003, Sender = new Sender { Name = "微信", Source = NoticeSource.WeChat, Logo = wechat }, Title = "项目群 · 3 条新消息", Body = "王敏：评审材料我传到群文件了", At = DateTime.Now.AddMinutes(-9) });
        _alerts.Add(new Notice { Id = 950004, Sender = new Sender { Name = "Chrome", Source = NoticeSource.Other, Logo = chrome }, Title = "下载完成", Body = "素材包.zip · 48.2 MB", At = DateTime.Now.AddMinutes(-14) });

        // ── 剪贴板：文本 / 图片 / 文件，各一条（点哪条都能看到效果）
        _clips.Add(new ClipItem("下周一定稿：把灵动岛的交互再做顺一点", null, null, DateTime.Now, ""));
        _clips.Add(new ClipItem(null, MakeThumb(480, 300), null, DateTime.Now.AddMinutes(-3), "截图.png"));
        _clips.Add(new ClipItem("https://github.com/Qjzn/Verjot/releases/tag/v1.0.0", null, null, DateTime.Now.AddMinutes(-8), ""));
        _clips.Add(new ClipItem(null, null, new[] { @"C:\报告\会议纪要.docx", @"C:\报告\数据.xlsx" }, DateTime.Now.AddMinutes(-15)));

        // ── 一个跑着的进度（下载 / 解压都行，这里用 Chrome 下载）
        _progress.Demo("Chrome", 28);

        SetMode(Mode.Compact);
        await Task.Delay(800);

        Say($"notices={_alerts.Unread} clips={_clips.Count} progress=_progress.Current != null");
        Say("准备完成。这个窗口别关，岛会一直挂着；直接开录。");
        Say("如果中途想重新灌数据：关掉应用再跑一次 `--run seed`");

        var path = Path.Combine(Path.GetTempPath(), "seed.txt");
        File.WriteAllLines(path, log);
        try { Console.WriteLine(string.Join(Environment.NewLine, log)); } catch { }
    }
}
#endif
