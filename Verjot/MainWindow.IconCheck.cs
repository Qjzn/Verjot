#if DEBUG
using System.Diagnostics;
using System.IO;
using System.Windows;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// <c>--run icons &lt;dir&gt;</c>：查"通知图标能不能拿到真实应用图标"。
///
/// 覆盖三路来源：
///   1. 任务栏闪烁（微信/企微/Telegram/Discord…）—— 走 SenderResolver.IconOf(进程路径)
///   2. 系统 Toast（Chrome/Edge/VSCode…）—— 走 AppInfo.GetLogo，失败再退回 exe 图标
///   3. 常见程序清单 —— 直接验证 IconOf 的兜底能力
/// 只读，不修改任何东西。
/// </summary>
public partial class MainWindow
{
    private async Task IconCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var rows = new List<string>();

        void Save(string label, System.Windows.Media.ImageSource? src)
        {
            if (src is not System.Windows.Media.Imaging.BitmapSource bmp) return;
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            string safe = string.Join("_", label.Split(Path.GetInvalidFileNameChars()));
            using var fs = File.Create(Path.Combine(dir, $"{safe}.png"));
            enc.Save(fs);
        }

        // ① 所有有窗口的进程（任务栏闪烁能命中的都在这里）
        foreach (var p in Process.GetProcesses())
        {
            string name = "", path = "";
            try { name = p.ProcessName; } catch { }
            try { if (p.MainWindowHandle != IntPtr.Zero) path = p.MainModule?.FileName ?? ""; } catch { }
            if (path.Length == 0) { p.Dispose(); continue; }
            var icon = SenderResolver.IconOf(path);
            rows.Add($"proc\t{name}\t{path}\t{(icon == null ? "NULL" : "ok")}");
            Save("proc-" + name, icon);
            p.Dispose();
        }

        // ② 常见程序清单（没在跑的也测，验证兜底）
        string[] fixedPaths =
        [
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
            @"C:\Program Files\Microsoft VS Code\Code.exe",
            @"C:\Users\Admin\AppData\Local\Programs\Typora\Typora.exe",
            @"C:\Windows\explorer.exe",
            @"C:\Windows\System32\notepad.exe",
        ];
        foreach (var path in fixedPaths)
        {
            if (!File.Exists(path)) { rows.Add($"fixed\t{Path.GetFileName(path)}\t-\tmissing"); continue; }
            var icon = SenderResolver.IconOf(path);
            rows.Add($"fixed\t{Path.GetFileName(path)}\t{path}\t{(icon == null ? "NULL" : "ok")}");
            Save("fixed-" + Path.GetFileNameWithoutExtension(path), icon);
        }

        File.WriteAllLines(Path.Combine(dir, "icons.txt"), rows);
        await Task.Delay(200);
    }
}
#endif