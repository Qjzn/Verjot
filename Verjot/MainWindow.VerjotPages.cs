using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Verjot's pages among Atoll's: which ones are shown, and where today's notes are.
/// </summary>
public partial class MainWindow
{
    /// <summary>A test run (<c>--run …</c>): it must not touch the user's state.</summary>
    internal static bool IsToolRun => Environment.GetCommandLineArgs().Any(a => a is "--run" or "--safe");
    private void InitVerjotPages()
    {
        // Until the user arranges the tabs (both lists are still empty): the five pages this build has are the ones
        // on the island. Nothing is hidden — an earlier version hid the clipboard and the chat here, so a new
        // install was missing two tabs it actually ships.
        if (!Settings.ReadOnly && _settings.TabOrder.Count == 0 && _settings.HiddenTabs.Count == 0)
        {
            _settings.TabOrder = ["TabNotify", "TabMeeting", "TabChat", "TabNotes", "TabClip"];
            _settings.HiddenTabs = [];
            _pageTabs = null;
            ApplyTabLayout();
        }
        else if (!Settings.ReadOnly)
        {
            // settings from an older build still name tabs that no longer exist: a leftover name would hide a
            // future tab of the same name, and the order would be full of holes
            var known = AllPageTabs.Select(t => t.Name).ToHashSet();
            var order = _settings.TabOrder.Where(known.Contains).Distinct().ToList();
            var hidden = _settings.HiddenTabs.Where(known.Contains).Distinct().ToList();
            if (order.Count != _settings.TabOrder.Count || hidden.Count != _settings.HiddenTabs.Count)
            {
                _settings.TabOrder = order;
                _settings.HiddenTabs = hidden;
                _pageTabs = null;
                ApplyTabLayout();
                _settings.Save();   // the cleaned lists are what the next start reads
                Log.Write($"tabs: dropped names this build does not have (order={order.Count}, hidden={hidden.Count})");
            }
        }

        NoteOpenFile.Content = V.T("打开文件", "Open file");
        NoteOpenFolder.Content = V.T("所在位置", "Show in folder");
        NoteFile.Text = V.T("今天的笔记：", "Today's note: ") + Path.GetFileName(VerjotFiles.TodayFile);
        NoteFile.ToolTip = VerjotFiles.TodayFile;
    }

    private void NoteOpenFile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string file = VerjotFiles.TodayFile;
            if (!File.Exists(file))
            {
                // nothing written today: an empty file is not made just to open it
                ShowToast("", V.T("今天还没有速记", "No notes today yet"), V.T("写下一条就会生成今天的文件", "The file appears with the first note"), ms: 4000);
                return;
            }
            Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
        }
        catch (Exception ex) { Log.Write("notes: open: " + ex.GetType().Name + ": " + ex.Message); }
    }

    private void NoteOpenFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{VerjotFiles.NotesFolder}\"") { UseShellExecute = true });
        }
        catch (Exception ex) { Log.Write("notes: folder: " + ex.GetType().Name + ": " + ex.Message); }
    }
}
