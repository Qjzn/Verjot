using System;
using System.IO;

namespace DynamicIsland.Services;

/// <summary>
/// The Start-menu and desktop shortcuts. The installer creates them; a portable copy (unzipped and run)
/// has nobody to do it, so the first run makes them itself — idempotent: an existing shortcut pointing
/// here is left alone, a moved copy gets refreshed.
/// </summary>
public static class Shortcuts
{
    public static void Create()
    {
        try
        {
            string exe = Environment.ProcessPath ?? "";
            if (exe.Length == 0 || !File.Exists(exe)) return;
            Create(exe, Environment.SpecialFolder.Programs, "岛记.lnk");
            Create(exe, Environment.SpecialFolder.DesktopDirectory, "岛记.lnk");
        }
        catch (Exception ex) { Log.Write("shortcuts: " + ex.GetType().Name + ": " + ex.Message); }
    }

    private static void Create(string exe, Environment.SpecialFolder where, string file)
    {
        try
        {
            string dir = Environment.GetFolderPath(where);
            if (dir.Length == 0) return;
            string path = Path.Combine(dir, file);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(path) && TargetOf(path) == exe) return;   // already ours, nothing to do

            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")
                ?? throw new InvalidOperationException("WScript.Shell"));
            try
            {
                dynamic link = shell.CreateShortcut(path);
                link.TargetPath = exe;
                link.WorkingDirectory = Path.GetDirectoryName(exe)!;
                link.IconLocation = exe + ",0";
                link.Description = "岛记 Verjot — 通知、剪贴板、速记、会议录音";
                link.Save();
                Log.Write("shortcut: " + path);
            }
            finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
        }
        catch (Exception ex) { Log.Write("shortcut: " + ex.GetType().Name + ": " + ex.Message); }
    }

    /// <summary>Where an existing .lnk points, so we only rewrite it when it moved. Falls back to "" (rewrite).</summary>
    private static string TargetOf(string path)
    {
        try
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!);
            try { return shell.CreateShortcut(path).TargetPath ?? ""; }
            finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
        }
        catch { return ""; }
    }
}
