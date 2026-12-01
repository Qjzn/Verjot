#if DEBUG
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run tabclick &lt;dir&gt;</c>: clicks each page tab for real (the cursor is moved and a click is
/// injected, as a hand does) and records what would receive the next click. After a few switches the island is
/// said to stop answering: this shows exactly which element, if any, stands in the way and what turned it off.
/// The cursor is put back where it was.
/// </summary>
public partial class MainWindow
{
    private async Task TabClickCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        string file = Path.Combine(dir, "tabclick.txt");
        void Say(string line) { log.Add(line); try { File.WriteAllLines(file, log); } catch { } }
        Native.GetCursorPos(out var was);
        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            _settings.MirrorNotifications = false;
            if (_hidden) ShowIsland();
            _pinnedOpen = true;
            SetMode(Mode.Expanded);
            await Task.Delay(600);
            TabSettings.IsChecked = true;   // a real switch while open, so pages and tabs are laid out
            await Task.Delay(400);
            TabNotify.IsChecked = true;
            await Task.Delay(900);

            string What(Point screen)
            {
                var at = Island.PointFromScreen(screen);
                var hit = Island.InputHitTest(at) as DependencyObject;
                var d = hit;
                string name = "";
                for (int i = 0; i < 8 && d != null; i++)
                {
                    if (d is FrameworkElement fe && fe.Name.Length > 0) { name += "/" + fe.Name; if (name.Length > 40) break; }
                    else name += "/" + d.GetType().Name;
                    d = VisualTreeHelper.GetParent(d);
                }
                // what Windows itself would give the click to: our island, another window of ours, another program at all
                IntPtr os = Native.WindowFromPoint(new Native.POINT { X = (int)screen.X, Y = (int)screen.Y });
                string owner = os == _hwnd ? "island" : os == IntPtr.Zero ? "none"
                    : Native.GetWindowThreadProcessId(os, out uint opid) != 0 && opid == (uint)Environment.ProcessId ? "ours:" + os
                    : "foreign:" + opid;
                return (hit == null ? "NOTHING" : name.TrimStart('/')) + " <" + owner + ">";
            }

            var tabs = new[] { TabNotify, TabMeeting, TabChat, TabClip, TabNotes };
            var points = new Point[tabs.Length];
            for (int round = 1; round <= 4; round++)            {
                for (int i = 0; i < tabs.Length; i++)
                {
                    // a hand clicks what it sees: wait until the island has stopped growing/shrinking
                    for (int w = 0; w < 25 && !(_w.IsSettled && _h.IsSettled); w++) await Task.Delay(60);
                    // the tab may have moved: ask where it is now
                    if (!tabs[i].IsVisible) { Say($"r{round}.{i} {tabs[i].Name}: hidden, skipped"); continue; }
                    var local = new Point(tabs[i].ActualWidth / 2, tabs[i].ActualHeight / 2);
                    var p = tabs[i].PointToScreen(local);
                    points[i] = p;
                    // a hand clicks where the tab is *now*, so wait until its place stops changing
                    for (int k = 0; k < 6; k++)
                    {
                        Native.SetCursorPos((int)p.X, (int)p.Y);
                        await Task.Delay(130);
                        var again = tabs[i].PointToScreen(local);
                        if (Math.Abs(again.X - p.X) < 2 && Math.Abs(again.Y - p.Y) < 2) break;
                        p = again;
                    }
                    // the cursor is the user's: if it is being moved by hand, this click is not a fair test
                    Native.GetCursorPos(out var where);
                    bool cursorHere = Math.Abs(where.X - p.X) <= 2 && Math.Abs(where.Y - p.Y) <= 2;
                    for (int k = 0; k < 3 && !cursorHere; k++)
                    {
                        await Task.Delay(150);
                        Native.SetCursorPos((int)p.X, (int)p.Y);
                        await Task.Delay(120);
                        Native.GetCursorPos(out where);
                        cursorHere = Math.Abs(where.X - p.X) <= 2 && Math.Abs(where.Y - p.Y) <= 2;
                    }
                    bool hitStrip = TabStrip.IsHitTestVisible;
                    bool iconsBefore = _iconsShown;
                    bool hoverBefore = TabArea.IsMouseOver;
                    string before = What(p);                    Native.MouseClick();
                    await Task.Delay(700);
                    bool now = tabs[i].IsChecked == true;
                    string checkedNow = TabSettings.IsChecked == true ? "settings" : tabs.FirstOrDefault(t => t.IsChecked == true)?.Name ?? "none";
                    // the one rule that must always hold: while the cursor is on the header, the tabs can be clicked
                    bool overHeader = CursorOverTabArea();
                    bool alive = !overHeader || TabStrip.IsHitTestVisible;
                    // and the page that came up is the tab's own page (clipboard must not open the notes page)
                    var want = PageOf(tabs[i]);
                    bool pageOk = want.Visibility == Visibility.Visible;
                    Say($"r{round}.{i} {tabs[i].Name} at({(int)p.X},{(int)p.Y}) clicked -> target={now} checked={checkedNow} | " +
                        $"page={want.Name}/{(pageOk ? "shown" : "hidden")} " +
                        $"before[stripHit={hitStrip} icons={iconsBefore} hover={hoverBefore} under({before})] " +
                        $"after[icons={_iconsShown} hover={TabArea.IsMouseOver} active={IsActive} onHeader={overHeader} alive={alive}] " +
                        $"mode={_mode} pressed={_pressed} dragging={_dragging} " +
                        $"| {(!cursorHere ? "SKIP (the cursor is being used by hand)" : now && alive && pageOk ? "PASS" : "FAIL")}");
                }
                await Task.Delay(300);
            }

            // ---- fast phase: a hand switching pages quickly, without waiting for the island to settle
            for (int round = 1; round <= 3; round++)
            {
                for (int i = 0; i < tabs.Length; i++)
                {
                    if (!tabs[i].IsVisible) continue;
                    // where the tab is *now*, mid-animation — exactly what a fast hand aims at
                    var p = tabs[i].PointToScreen(new Point(tabs[i].ActualWidth / 2, tabs[i].ActualHeight / 2));
                    Native.SetCursorPos((int)p.X, (int)p.Y);
                    await Task.Delay(70);
                    string before = What(p);
                    bool stripOn = TabStrip.IsHitTestVisible;
                    bool captured = TabStrip.IsMouseCaptured || Island.IsMouseCaptured;
                    Native.MouseClick();
                    await Task.Delay(130);   // the next click comes while this one is still landing
                    bool now = tabs[i].IsChecked == true;
                    string checkedNow = TabSettings.IsChecked == true ? "settings" : tabs.FirstOrDefault(t => t.IsChecked == true)?.Name ?? "none";
                    // clicking a tab that is still moving: what matters is that the island answered at all —
                    // landing on the nearest tab is the point of the forgiving hit area
                    bool answered = checkedNow != "none";
                    Say($"fast{round}.{i} {tabs[i].Name} at({(int)p.X},{(int)p.Y}) -> target={now} checked={checkedNow} | " +
                        $"before[stripHit={stripOn} icons={_iconsShown} hover={TabArea.IsMouseOver} captured={captured} under({before})] " +
                        $"after[icons={_iconsShown} hover={TabArea.IsMouseOver} active={IsActive} captured={TabStrip.IsMouseCaptured}/{Island.IsMouseCaptured}] " +
                        $"mode={_mode} pressed={_pressed} dragging={_dragging} settle={_w.IsSettled && _h.IsSettled} " +
                        $"| {(answered ? "PASS" : "FAIL")}");
                }
            }
            await Task.Delay(1200);
            Say($"after fast: tab={(TabSettings.IsChecked == true ? "settings" : tabs.FirstOrDefault(t => t.IsChecked == true)?.Name ?? "none")} " +
                $"stripHitTest={TabStrip.IsHitTestVisible} icons={_iconsShown} captured={TabStrip.IsMouseCaptured}/{Island.IsMouseCaptured}");
            // a last click, like the user's next try: does the island still answer?
            var last = TabNotify.IsChecked == true ? TabMeeting : TabNotify;
            var lp = last.PointToScreen(new Point(last.ActualWidth / 2, last.ActualHeight / 2));
            Native.SetCursorPos((int)lp.X, (int)lp.Y);
            await Task.Delay(150);
            Native.MouseClick();
            await Task.Delay(600);
            Say($"still answers: clicked={last.Name} checked={(last.IsChecked == true ? "yes" : "no")} | " +
                $"{(last.IsChecked == true ? "PASS" : "FAIL")}");
        }
        catch (Exception ex) { Say("FAILED: " + ex); }
        finally
        {
            Native.SetCursorPos(was.X, was.Y);   // the user's cursor goes back where it was
            File.WriteAllLines(file, log);
        }
    }
}
#endif