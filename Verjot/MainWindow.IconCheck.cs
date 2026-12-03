#if DEBUG
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// <c>--run icons &lt;dir&gt;</c>：查"微信/企业微信的图标到底能不能从进程里取到"。
/// 只读，不修改任何东西；把取到的图标存成 png，取不到就写明原因。
/// </summary>
public partial class MainWindow
{
    private async Task IconCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        string[] want = ["weixin", "wechat", "wxwork", "wecom", "wechatapp"];

        foreach (var p in Process.GetProcesses())
        {
            string name = "";
            try { name = p.ProcessName; } catch { }
            if (!want.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase))) continue;

            string path = "";
            try { path = p.MainModule?.FileName ?? ""; } catch (Exception ex) { path = "ERR " + ex.GetType().Name; }
            var icon = path.StartsWith("ERR") || path.Length == 0 ? null : SenderResolver.IconOf(path);
            log.Add($"proc={name} pid={p.Id} path={path} icon={(icon == null ? "NULL" : $"{((System.Windows.Media.Imaging.BitmapSource)icon).PixelWidth}x{((System.Windows.Media.Imaging.BitmapSource)icon).PixelHeight}")}");
            if (icon is System.Windows.Media.Imaging.BitmapSource bmp)
            {
                var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
                enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                using var fs = File.Create(Path.Combine(dir, $"{name}-{p.Id}.png"));
                enc.Save(fs);
            }
            p.Dispose();
        }
        if (log.Count == 0) log.Add("no wechat/wecom process is running");
        File.WriteAllLines(Path.Combine(dir, "icons.txt"), log);
        await Task.Delay(200);
    }
}
#endif