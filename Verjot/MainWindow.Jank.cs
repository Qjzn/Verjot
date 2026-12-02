#if DEBUG
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// <c>--run jank &lt;dir&gt; &lt;capture:0|1&gt;</c>：量一次"切页签时的帧间隔"。
/// capture=1 时同时跑 1.35× 的 RenderTargetBitmap 抓帧，用来验证抓帧是否会抢 UI 线程。
/// </summary>
public partial class MainWindow
{
    private int _jankTick;

    private async Task JankRunAsync(string dir, bool withCapture)
    {
        Directory.CreateDirectory(dir);
        var deltas = new List<double>();
        var sw = Stopwatch.StartNew();
        double last = 0;
        bool on = true;

        CompositionTarget.Rendering += Tick;
        void Tick(object? s, EventArgs e)
        {
            double now = sw.Elapsed.TotalMilliseconds;
            if (last > 0) deltas.Add(now - last);
            last = now;
            if (withCapture && on && ++_jankTick % 3 == 0)
            {
                try { _ = GrabAt(1.0); } catch { }    // cheaper: native scale, every 3rd frame (~20 fps)
            }
        }

        _jankTrace = true;
        _jankTracePath = Path.Combine(dir, "trace.txt");
        try { File.Delete(_jankTracePath); } catch { }
        Settings.ReadOnly = true;
        _settings.MirrorNotifications = false;
        if (_hidden) ShowIsland();
        _pinnedOpen = true;
        SetMode(Mode.Compact);
        await Task.Delay(800);

        SetMode(Mode.Expanded);
        var tabs = new[] { TabClip, TabNotes, TabMeeting, TabNotify, TabClip, TabNotes };
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].IsChecked = false;
            await Task.Delay(40);
            tabs[i].IsChecked = true;
            await Task.Delay(900);                     // the switch animation
        }

        on = false;
        await Task.Delay(200);
        CompositionTarget.Rendering -= Tick;
        _jankTrace = false;

        var body = deltas.Skip(20).ToList();           // drop the warm-up
        body.Sort();
        double P(double q) => body.Count == 0 ? 0 : body[Math.Min(body.Count - 1, (int)(body.Count * q))];
        var report = new[]
        {
            $"capture={(withCapture ? 1 : 0)}",
            $"frames={body.Count}",
            $"median={P(0.5):0.0}ms",
            $"p90={P(0.9):0.0}ms",
            $"p99={P(0.99):0.0}ms",
            $"max={body[^1]:0.0}ms" + (body.Count > 0 ? "" : ""),
            $"over33ms={body.Count(v => v > 33)} ({100.0 * body.Count(v => v > 33) / Math.Max(1, body.Count):0.0}%)",
            $"over50ms={body.Count(v => v > 50)} ({100.0 * body.Count(v => v > 50) / Math.Max(1, body.Count):0.0}%)",
        };
        File.WriteAllLines(Path.Combine(dir, $"jank-capture{(withCapture ? 1 : 0)}.txt"), report);
    }
}
#endif