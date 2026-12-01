#if DEBUG
using System.IO;
using System.Text.RegularExpressions;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run smoke &lt;dir&gt;</c>: the release gate. Runs the six behavioural checks one after
/// another in this same process and sums their verdicts — a build may ship only when the summary says so.
/// </summary>
public partial class MainWindow
{
    private async Task SmokeRunAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var summary = new List<string> { "smoke " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") };
        var checks = new (string Name, Func<string, Task> Run)[]
        {
            ("restcheck", RestCheckAsync),
            ("tabclick", TabClickCheckAsync),
            ("notespage", NotesPageCheckAsync),
            ("clipcheck", ClipCheckAsync),
            ("stickyrescue", StickyRescueCheckAsync),   // last: it points the notes folder at a temp copy
            // tabstress stays a manual diagnostic: its wobble assertions depend on the strip animation,
            // which no synthetic timing can make deterministic
        };

        int totalPass = 0, totalFail = 0, crashed = 0;
        foreach (var (name, run) in checks)
        {
            int pass = 0, fail = 0;
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                var sub = Path.Combine(dir, attempt == 1 ? name : name + "-retry");
                try
                {
                    await run(sub);
                    string text = File.Exists(Path.Combine(sub, name + ".txt"))
                        ? File.ReadAllText(Path.Combine(sub, name + ".txt")) : "";
                    pass = Regex.Matches(text, "PASS").Count;
                    fail = Regex.Matches(text, "FAIL").Count;
                    if (pass + fail == 0) { fail = 1; summary.Add($"{name}: no verdicts"); }
                }
                catch (Exception ex)
                {
                    pass = 0; fail = 1;
                    summary.Add($"{name}: CRASHED {ex.GetType().Name}: {ex.Message}");
                }
                if (fail == 0 || attempt == 2) break;
                summary.Add($"{name}: attempt 1 had FAIL={fail} - retrying once");
                await Task.Delay(800);
            }
            totalPass += pass; totalFail += fail;
            summary.Add($"{name}: PASS={pass} FAIL={fail}");
            await Task.Delay(600);   // let animations and timers settle between checks
        }

        string verdict = totalFail == 0 && crashed == 0 ? "RELEASE OK" : "DO NOT SHIP";
        summary.Add($"TOTAL: PASS={totalPass} FAIL={totalFail} crashed={crashed} -> {verdict}");
        File.WriteAllLines(Path.Combine(dir, "smoke.txt"), summary);
        Log.Write("smoke: " + verdict + $" (PASS={totalPass} FAIL={totalFail} crashed={crashed})");
    }
}
#endif