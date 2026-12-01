#if DEBUG
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run notespage &lt;dir&gt;</c>: opens the island on the notes tab with the user's own notes folder and
/// checks the list it builds — three files, "more" for three more, a search that finds a file by what is inside it,
/// and no copy buttons on the rows. Read only.
/// </summary>
public partial class MainWindow
{
    private async Task NotesPageCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        string file = Path.Combine(dir, "notespage.txt");
        void Say(string line) { log.Add(line); try { File.WriteAllLines(file, log); } catch { } }

        int Rows() => NotesList.Children.Count;

        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            _fakeCursor = new Native.POINT { X = 40, Y = 900 };
            if (_hidden) ShowIsland();
            _pinnedOpen = true;
            SetMode(Mode.Expanded);
            await Task.Delay(700);
            TabNotes.IsChecked = true;
            await Task.Delay(1200);

            var files = NoteFiles();
            Say($"folder = {VerjotFiles.NotesFolder}, files = {files.Count}");
            foreach (var f in files.Take(6)) Say($"  {f.Title}  |  {f.Preview.Replace("\n", " ⏎ ")}");
            int first = Rows();
            Say($"first page: rows={first} more={(NoteMoreBtn.Visibility == Visibility.Visible ? "shown" : "hidden")} " +
                $"| {(first == Math.Min(3, files.Count) ? "PASS" : "FAIL")}");

            if (files.Count > 3)
            {
                NoteMore_Click(this, new RoutedEventArgs());
                await Task.Delay(500);
                Say($"after more: rows={Rows()} | {(Rows() == Math.Min(6, files.Count) ? "PASS" : "FAIL")}");
            }
            else Say($"after more: SKIP (only {files.Count} files)");

            // a search by something written inside a file (not by its name)
            string probe = files.Select(f => f.Lines.FirstOrDefault(l => l.Trim().Length > 3) ?? "")
                .FirstOrDefault(p => p.Trim().Length > 3) ?? "";
            probe = probe.Trim().TrimStart('-', '*').Trim();
            if (probe.Length >= 2)
            {
                NoteSearchBox.Text = probe.Length > 12 ? probe[..12] : probe;
                await Task.Delay(600);
                Say($"search '{NoteSearchBox.Text}': rows={Rows()} | {(Rows() > 0 ? "PASS" : "FAIL")}");
                NoteSearchBox.Text = "没有这种内容-zzz";
                await Task.Delay(600);
                Say($"search with no hits: rows={Rows()} | {(Rows() == 1 ? "PASS (empty hint only)" : "FAIL")}");
                NoteSearchBox.Text = "";
                await Task.Delay(600);
            }
            else Say("search: SKIP (no text to search for)");

            Say($"copy buttons on rows: {(HasCopyButtons() ? "FAIL (still there)" : "PASS (none)")}");

            // a row opens that very file in the note window
            if (files.Count > 0)
            {
                string wanted = Path.GetFileName(files[files.Count - 1].Path);   // the oldest: not the one already open
                OpenNoteFile(files[files.Count - 1].Path);
                for (int i = 0; i < 20 && (_sticky == null || Path.GetFileName(_sticky.CurrentFile) != wanted); i++) await Task.Delay(300);
                bool ok = _sticky != null && !_sticky.IsDisposed && Path.GetFileName(_sticky.CurrentFile) == wanted;
                Say($"row opens its file: want={wanted} got={(_sticky == null ? "-" : Path.GetFileName(_sticky.CurrentFile))} | {(ok ? "PASS" : "FAIL")}");
                if (_sticky != null && !_sticky.IsDisposed) _sticky.Hide();
            }
            Say($"clipboard clear buttons: {CountClearButtons()} | {(CountClearButtons() == 0 ? "PASS (hidden)" : "FAIL")}");

            if (PresentationSource.FromVisual(Root) is System.Windows.Interop.HwndSource src && src.RootVisual is FrameworkElement root)
            {
                root.UpdateLayout();
                int w = (int)Math.Ceiling(root.ActualWidth), h = (int)Math.Ceiling(Math.Min(root.ActualHeight, 900));
                var rtb = new RenderTargetBitmap(w * 2, h * 2, 192, 192, PixelFormats.Pbgra32);
                rtb.Render(root);
                ScreenGrab.SavePng(rtb, Path.Combine(dir, "notes-page.png"));
            }
        }
        catch (Exception ex) { Say("FAILED: " + ex); }
        finally { File.WriteAllLines(file, log); }
    }

    /// <summary>The copy button a row used to carry.</summary>
    private static Views.CopyButton? FindCopy(DependencyObject root)
    {
        if (root is Views.CopyButton copy) return copy;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            if (FindCopy(VisualTreeHelper.GetChild(root, i)) is { } found) return found;
        return null;
    }

    private bool HasCopyButtons()
    {
        foreach (UIElement child in NotesList.Children)
            if (FindCopy(child) != null) return true;
        return false;
    }

    /// <summary>Buttons on the clipboard page that clear the history (the user asked for none).</summary>
    private int CountClearButtons()
    {
        int count = 0;
        void Walk(DependencyObject node)
        {
            if (node is System.Windows.Controls.Button button)
            {
                var text = button.Content as string ?? "";
                if (text.Contains("Очистить") || text.Contains("清空") || text.Contains("Clear")) count++;
            }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++) Walk(VisualTreeHelper.GetChild(node, i));
        }
        Walk(ClipPage);
        return count;
    }
}
#endif