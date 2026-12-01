#if DEBUG
using System.Diagnostics;
using System.IO;
using System.Windows;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run alertread &lt;dir&gt;</c>: a notice from a program disappears once that program's own
/// window comes to the front — the thing the user does when they read the message in the app instead of in
/// the island. A notice from a program that is never in front must stay. The machine's own windows (a chat
/// client popping up) can take the foreground at any moment, so the scenario is retried a few times instead
/// of trusting one attempt.
/// </summary>
public partial class MainWindow
{
    private async Task AlertReadCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        string file = Path.Combine(dir, "alertread.txt");
        void Say(string line) { log.Add(line); try { File.WriteAllLines(file, log); } catch { } }
        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            _settings.MirrorNotifications = false;   // only the notices this check adds exist
            _fakeCursor = new Native.POINT { X = 40, Y = 900 };
            if (_hidden) ShowIsland();
            _pinnedOpen = false;
            SetMode(Mode.Compact);

            // the control: a program that never comes to the front in this check
            var control = new Notice
            {
                Id = 9002, At = DateTime.Now, HasBody = true, Title = "另一条", Body = "正文",
                Sender = new Sender { Name = "资源管理器", Process = "explorer", Source = NoticeSource.Other },
            };
            _alerts.Add(control);
            Say($"control notice added: unread={_alerts.Unread} | {(_alerts.Unread == 1 ? "PASS" : "FAIL")}");

            bool passed = false;
            string why = "";
            for (int round = 1; round <= 3 && !passed; round++)
            {
                Process? app = null;
                Notice? mine = null;
                try
                {
                    app = Process.Start(new ProcessStartInfo("notepad.exe") { UseShellExecute = true });
                    IntPtr hwnd = IntPtr.Zero;
                    for (int i = 0; i < 24 && hwnd == IntPtr.Zero; i++) { await Task.Delay(250); hwnd = MainWindowOf("notepad"); }
                    bool front = hwnd != IntPtr.Zero && WindowsFocus.Activate(hwnd);
                    for (int i = 0; i < 8 && !front; i++) { await Task.Delay(300); front = Native.GetForegroundWindow() == hwnd; }
                    if (!front) { why = $"round {round}: notepad could not be brought to the front"; continue; }

                    mine = new Notice
                    {
                        Id = 9100 + round, At = DateTime.Now, HasBody = true, Title = "测试消息 " + round, Body = "正文",
                        Sender = new Sender { Name = "记事本", Process = "notepad", Source = NoticeSource.Other },
                    };
                    _alerts.Add(mine);
                    await Task.Delay(250);
                    if (!_alerts.Items.Any(n => n.Id == mine.Id)) { why = $"round {round}: the notice was not added"; continue; }

                    for (int i = 0; i < 30; i++)
                    {
                        await Task.Delay(350);
                        if (_alerts.Items.All(n => n.Id != mine.Id)) { passed = true; break; }
                        // another window may steal the foreground for a moment: bring notepad back and keep waiting
                        if (Native.GetForegroundWindow() != hwnd) { WindowsFocus.Activate(hwnd); why = $"round {round}: foreground was taken over"; }
                    }
                    if (!passed && why.Length == 0) why = $"round {round}: still there after 10 s";
                }
                finally
                {
                    if (mine != null && !passed) _alerts.Remove(mine);   // the next round starts clean
                    try { if (app != null && !app.HasExited) app.Kill(); } catch { /* already gone */ }
                }
            }

            bool kept = _alerts.Items.Any(n => n.Id == 9002);
            Say($"opened program -> its notice gone={passed} control kept={kept} unread={_alerts.Unread} | " +
                $"{(passed && kept && _alerts.Unread == 1 ? "PASS" : "FAIL")} {why}");
            Say($"after folding: unread={_alerts.Unread} items={_alerts.Items.Count} | {(_alerts.Unread == 1 ? "PASS" : "FAIL")}");
        }
        catch (Exception ex) { Say("FAILED: " + ex); }
        finally { File.WriteAllLines(file, log); }
    }
}
#endif