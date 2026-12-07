#if DEBUG
using System.IO;
using System.Windows;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// <c>--run pagesnap &lt;dir&gt;</c>：把通知页与剪贴板页按**真实数据**拍下来（不注入演示数据），
/// 用来查"计数有 5 条但内容空""图片不显示"这类现场问题。
/// </summary>
public partial class MainWindow
{
    private async Task PageSnapAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        if (_hidden) ShowIsland();
        SetMode(Mode.Expanded);
        await Task.Delay(700);

        TabNotify.IsChecked = true;
        await Task.Delay(1500);
        Save($"notify-{_alerts.Items.Count}-items.png");

        TabClip.IsChecked = true;
        await Task.Delay(1500);
        Save($"clip-{_clips.Count}-items.png");

        // 诊断：每条通知与每个剪贴板条目的实际内容
        var log = new List<string> { $"notices={_alerts.Items.Count} unread={_alerts.Unread} filter={_alertFilter}" };
        foreach (var n in _alerts.Items.Take(12))
            log.Add($"  notice: src={n.Sender.Source} name='{n.Sender.Name}' hasBody={n.HasBody} title='{n.Title}' body='{Trunc(n.Body)}' logo={(n.Sender.Logo == null ? "null" : "ok")}");
        log.Add($"clips={_clips.Count}");
        foreach (var c in _clips.Take(12))
            log.Add($"  clip: text='{Trunc(c.Text)}' image={(c.Image == null ? "null" : $"{c.Image.PixelWidth}x{c.Image.PixelHeight}")} file='{c.ImageFile}' files={(c.Files == null ? 0 : c.Files.Length)}");
        // 把恢复出来的位图直接编码成 PNG：区分"位图本身是空的"和"渲染不出来"
        int k = 0;
        foreach (var c in _clips)
        {
            if (c.Image == null || k >= 3) continue;
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(c.Image));
            using var fs = File.Create(Path.Combine(dir, $"restored-{k}.png"));
            enc.Save(fs);
            log.Add($"  restored[{k}]: {c.Image.PixelWidth}x{c.Image.PixelHeight} frozen={c.Image.IsFrozen} format={c.Image.Format} stride={c.Image.PixelWidth * 4}");
            k++;
        }
        File.WriteAllLines(Path.Combine(dir, "state.txt"), log);
        await Task.Delay(100);
    }

    private static string Trunc(string? s) => s == null ? "" : s.Length <= 40 ? s.Replace("\n", " ") : s[..40].Replace("\n", " ") + "…";

    private void Save(string name)
    {
        var shot = GrabAt(2.0);
        if (shot == null) return;
        ScreenGrab.SavePng(shot, Path.Combine(_snapDir, name));
    }

    private string _snapDir = "";
}
#endif
