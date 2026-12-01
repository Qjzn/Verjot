#if DEBUG
using System.IO;
using System.Windows;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run stickysafe &lt;dir&gt;</c>: the notes folder is pointed at a place the note store must refuse
/// (its draft folder would sit inside the notebook) — the shape of the failure that once left the window
/// unopenable. The window must still open, on a folder that works. Read only.
/// </summary>
public partial class MainWindow
{
    private async Task StickySafeCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        string file = Path.Combine(dir, "stickysafe.txt");
        void Say(string line) { log.Add(line); try { File.WriteAllLines(file, log); } catch { } }
        try
        {
            Settings.ReadOnly = true;
            // exactly the combination QuickNoteStore refuses: the recovery folder inside the notebook
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string work = Path.Combine(appData, "Verjot", "work", "quick-note");
            _settings.NotesFolder = Path.Combine(work, "速记");
            Say($"notes folder (refused on purpose) = {_settings.NotesFolder}");
            Say($"the store would put drafts in               {work}");

            OpenStickyNote();
            await Task.Delay(2500);
            bool visible = _sticky != null && !_sticky.IsDisposed && _sticky.Visible;
            Say($"window: visible={visible} file={(_sticky == null ? "-" : Path.GetFileName(_sticky.CurrentFile))} | " +
                $"{(visible ? "PASS (opened on a working folder)" : "FAIL (no window)")}");
            if (_sticky != null && !_sticky.IsDisposed) _sticky.Hide();
        }
        catch (Exception ex) { Say("FAILED: " + ex.GetType().Name + ": " + ex.Message); }
        finally { File.WriteAllLines(file, log); }
    }
}
#endif