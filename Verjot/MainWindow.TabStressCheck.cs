#if DEBUG
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run tabstress &lt;dir&gt;</c>: three complaints from real use —
/// 1. a click sometimes does nothing; 2. hovering the pill sometimes does not open it; 3. after a tab click the
/// other buttons stop answering. Each is reproduced the way a hand would do it, with real injected input:
/// a click whose hand wobbles a few pixels, a drag that is let go over another window, a hover with another
/// program's window under the island. The cursor goes back where it was.
/// </summary>
public partial class MainWindow
{
    private async Task TabStressCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        string file = Path.Combine(dir, "tabstress.txt");
        void Say(string line) { log.Add(line); try { File.WriteAllLines(file, log); } catch { } }
        Native.GetCursorPos(out var was);
        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            _settings.MirrorNotifications = false;
            _settings.SmartIsland = false;
            if (_hidden) ShowIsland();
            _pinnedOpen = true;
            SetMode(Mode.Expanded);
            await Task.Delay(700);
            TabNotify.IsChecked = true;
            await Task.Delay(900);

            RadioButton Tab(string name) => name switch
            {
                "notify" => TabNotify, "meeting" => TabMeeting, "chat" => TabChat,
                "clip" => TabClip, "notes" => TabNotes, _ => TabSettings,
            };
            async Task To(string name)
            {
                var t = Tab(name);
                for (int w = 0; w < 20 && !(_w.IsSettled && _h.IsSettled); w++) await Task.Delay(60);
                var p = t.PointToScreen(new Point(t.ActualWidth / 2, t.ActualHeight / 2));
                Native.SetCursorPos((int)p.X, (int)p.Y);
                await Task.Delay(200);
                Native.MouseClick();
                for (int w = 0; w < 20 && t.IsChecked != true; w++) await Task.Delay(120);
                await Task.Delay(500);
            }

            // baseline: a plain click switches tabs
            await To("meeting");
            Say($"baseline plain click on meeting: checked={TabMeeting.IsChecked} | {(TabMeeting.IsChecked == true ? "PASS" : "FAIL")}");

            // 1. the hand wobbles: press, drift 8 px, release on the same tab
            string[] probe = { "chat", "clip" };
            foreach (var name in probe)
            {
                var t = Tab(name);
                // start from a different tab so the click has a visible effect
                await To(name == "chat" ? "notify" : "meeting");
                for (int w = 0; w < 20 && !(_w.IsSettled && _h.IsSettled); w++) await Task.Delay(60);
                await Task.Delay(500);   // the strip keeps shifting after the page settles
                var p = t.PointToScreen(new Point(t.ActualWidth / 2, t.ActualHeight / 2));
                // the strip shifts while pages change: click where the tab *stays*
                for (int k = 0; k < 6; k++)
                {
                    Native.SetCursorPos((int)p.X, (int)p.Y);
                    await Task.Delay(130);
                    var again = t.PointToScreen(new Point(t.ActualWidth / 2, t.ActualHeight / 2));
                    if (Math.Abs(again.X - p.X) < 2 && Math.Abs(again.Y - p.Y) < 2) break;
                    p = again;
                }
                Native.SetCursorPos((int)p.X, (int)p.Y);
                await Task.Delay(250);
                Native.MouseDown();
                await Task.Delay(60);
                Native.SetCursorPos((int)p.X + 8, (int)p.Y);
                await Task.Delay(60);
                Native.MouseUp();
                await Task.Delay(700);
                var got = new[] { TabNotify, TabMeeting, TabChat, TabClip, TabNotes, TabSettings }
                    .FirstOrDefault(x => x.IsChecked == true)?.Name ?? "none";
                Say($"wobble click on {name}: checked={t.IsChecked} actuallyOn={got} | " +
                    $"{(t.IsChecked == true ? "PASS (still a click)" : $"FAIL (landed on {got})")}");
            }

            // 2. a drag let go over the middle of the strip, then: do the buttons still answer?
            {
                var a = Tab("meeting").PointToScreen(new Point(20, 15));
                Native.SetCursorPos((int)a.X, (int)a.Y);
                await Task.Delay(250);
                Native.MouseDown();
                await Task.Delay(80);
                var b = Tab("notes").PointToScreen(new Point(TabNotes.ActualWidth / 2, 15));
                for (double k = 1; k <= 6; k++)
                {
                    Native.SetCursorPos((int)(a.X + (b.X - a.X) * k / 6), (int)(a.Y + (b.Y - a.Y) * k / 6));
                    await Task.Delay(70);
                }
                Native.SetCursorPos((int)b.X, (int)b.Y);
                await Task.Delay(120);
                Native.MouseUp();
                await Task.Delay(600);
                // now a plain click on a third tab: does it still take it?
                var c = Tab("clip");
                var cp = c.PointToScreen(new Point(c.ActualWidth / 2, c.ActualHeight / 2));
                Native.SetCursorPos((int)cp.X, (int)cp.Y);
                await Task.Delay(250);
                Native.MouseClick();
                await Task.Delay(700);
                Say($"after drag, plain click on clip: checked={c.IsChecked} dragging={_dragging} | " +
                    $"{(c.IsChecked == true ? "PASS (buttons answer)" : "FAIL (buttons locked)")}");
            }

            // 3. hover with another window under the island (the yield state): does hover still open it?
            if (_settings.YieldToCursor)
            {
                SetMode(Mode.Compact);
                await Task.Delay(700);
                _testWindowUnder = true;
                var pill = new Point(Left + Width / 2, Top + Island.ActualHeight / 2);
                Native.SetCursorPos((int)pill.X, (int)pill.Y);
                await Task.Delay(600);
                bool yielded = (_yield.Yielding);
                // hover expansion within the dwell window
                await Task.Delay(900);
                Say($"hover with a window under: yielded={yielded} clickThrough={_yield.Yielding} mode={_mode} | " +
                    $"{(!yielded ? "PASS (no yield)" : "INFO (yield took over — see note)")}");
                _testWindowUnder = false;
                await Task.Delay(400);
                SetMode(Mode.Expanded);
                await Task.Delay(500);
            }
            else Say("hover under window: SKIP (YieldToCursor is off)");

            // 4. the flick: a hand throws the cursor onto the pill over another window (≥1200 px/s)
            if (_settings.YieldToCursor)
            {
                _settings.RestMode = "always";
                ApplyRestMode();
                SetMode(Mode.Compact);
                await Task.Delay(500);
                _testWindowUnder = true;
                var target = new Point(Left + Width / 2, Top + 12);
                // start well below, then throw the cursor onto the pill in one hop
                Native.SetCursorPos((int)(target.X - 160), (int)(target.Y + 300));
                await Task.Delay(120);
                Native.SetCursorPos((int)target.X, (int)target.Y);
                await Task.Delay(120);
                bool yieldedNow = _yield.Yielding;
                // while yielded the island is click-through: a click and a hover do nothing
                Native.MouseClick();
                await Task.Delay(500);
                bool expanded = _mode == Mode.Expanded;
                // the hand rests: the island should come back
                await Task.Delay(700);
                bool cameBack = !_yield.Yielding;
                Say($"flick over a window: yielded={yieldedNow} expandedAfterClick={expanded} cameBack={cameBack} | " +
                    $"{(yieldedNow && !expanded && cameBack ? "PASS (reproduced: clicks and hover die for ~0.5 s)" : cameBack ? "INFO (yield did not engage)" : "FAIL (stuck yielded)")}");
                _testWindowUnder = false;
                SetMode(Mode.Expanded);
                await Task.Delay(400);
            }
        }
        catch (Exception ex) { Say("FAILED: " + ex.GetType().Name + ": " + ex.Message); }
        finally
        {
            Native.SetCursorPos(was.X, was.Y);
            File.WriteAllLines(file, log);
        }
    }
}
#endif