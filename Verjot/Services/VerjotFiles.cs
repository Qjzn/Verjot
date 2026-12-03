using System.Globalization;
using System.IO;
using System.Text;

namespace DynamicIsland.Services;

/// <summary>
/// Where Verjot keeps its files, as the Verjot application does: a folder of the user's own (Documents\Verjot until
/// another one is chosen in the settings) with "速记" — a Markdown file per day — and one folder per meeting:
/// Verjot202611251212/Verjot202611251212.mp3.
/// </summary>
internal static class VerjotFiles
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    public static string Root
    {
        get
        {
            string chosen = Settings.Current.VerjotFolder.Trim();
            try
            {
                string root = chosen.Length > 0 ? Path.GetFullPath(chosen) : DefaultRoot;
                Directory.CreateDirectory(root);
                return root;
            }
            catch (Exception ex)
            {
                Log.Write("verjot folder: " + ex.GetType().Name + ": " + ex.Message);
                return DefaultRoot;
            }
        }
    }

    private static string DefaultRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Verjot");

    /// <summary>Where the notes are written: the folder chosen in the settings, else "速记" beside the root.</summary>
    public static string NotesFolder => Chosen(Settings.Current.NotesFolder) ?? Path.Combine(Root, "速记");

    /// <summary>Where a meeting's folder is written: the folder chosen in the settings, else the root itself.</summary>
    public static string MeetingsFolder => Chosen(Settings.Current.MeetingsFolder) ?? Root;

    private static string? Chosen(string folder)
    {
        folder = (folder ?? "").Trim();
        if (folder.Length == 0) return null;
        try { return Path.GetFullPath(folder); }
        catch (Exception ex)
        {
            Log.Write("verjot folder: " + ex.GetType().Name + ": " + ex.Message);
            return null;
        }
    }

    private static string DayFile(DateTime day) => Path.Combine(NotesFolder, day.ToString("yyyy-MM-dd") + ".md");

    public static string TodayFile => DayFile(DateTime.Today);

    /// <summary>A bullet at the end of a day's note (today's unless a file is named).</summary>
    public static void AppendNote(string text, string? file = null)
    {
        if (text.Trim().Length == 0) return;   // nothing to say: no file is created for it
        Directory.CreateDirectory(NotesFolder);
        file ??= TodayFile;
        var sb = new StringBuilder();
        if (File.Exists(file))
        {
            string existing = File.ReadAllText(file);
            if (existing.Length > 0 && !existing.EndsWith("\n")) sb.Append('\n');
            if (existing.Length > 0) sb.Append('\n');
        }
        sb.Append("- ").Append(text.Replace("\r", "").Replace("\n", "\n  ").TrimEnd()).Append('\n');
        File.AppendAllText(file, sb.ToString(), Utf8);
    }

    /// <summary>The bullets of a day's note as they are on disk (only top-level "- " and "* " lines).</summary>
    public static List<string> ReadToday() => ReadNoteFile(TodayFile);

    /// <summary>
    /// The entries of one note file. A file written by the island is a list of bullets; one written in the note
    /// window is plain text, where a blank line separates two notes — both are read, so nothing typed in either
    /// place goes missing from the list.
    /// </summary>
    public static List<string> ReadNoteFile(string file)
    {
        if (!File.Exists(file)) return [];
        string[] lines = File.ReadAllLines(file);
        bool bullets = lines.Any(l => l.Length >= 2 && l[0] is '-' or '*' && l[1] == ' ');
        var items = new List<string>();
        var current = new StringBuilder();
        if (bullets)
        {
            foreach (var raw in lines)
            {
                if (raw.Length >= 2 && raw[0] is '-' or '*' && raw[1] == ' ')
                {
                    if (current.Length > 0) items.Add(current.ToString());
                    current.Clear().Append(raw[2..]);
                }
                else if (current.Length > 0 && raw.Length > 0 && char.IsWhiteSpace(raw[0])) current.Append('\n').Append(raw.TrimStart());
                else if (current.Length > 0) { items.Add(current.ToString()); current.Clear(); }
            }
            if (current.Length > 0) items.Add(current.ToString());
            return items;
        }
        foreach (var raw in lines)
        {
            if (raw.Trim().Length == 0)
            {
                if (current.Length > 0) { items.Add(current.ToString().Trim()); current.Clear(); }
                continue;
            }
            if (current.Length > 0) current.Append('\n');
            current.Append(raw.TrimEnd());
        }
        if (current.Length > 0) items.Add(current.ToString().Trim());
        return items;
    }

    /// <summary>
    /// The newest notes of the whole notebook, newest first: every day file in the notes folder, today and the
    /// days before it. The list used to show today only, so a notebook full of older notes looked empty.
    /// </summary>
    public static List<(string Text, DateTime At, string File)> RecentNotes(int maxFiles = 90)
    {
        var found = new List<(string Text, DateTime At, string File)>();
        try
        {
            if (!Directory.Exists(NotesFolder)) return found;
            var days = Directory.EnumerateFiles(NotesFolder, "*.md")
                .Select(f => (File: f, Day: DayOf(f)))
                .Where(x => x.Day != null)
                .OrderByDescending(x => x.Day!.Value)
                .Take(maxFiles)
                .ToList();
            foreach (var (file, day) in days)
            {
                // inside a day the file grows at its end, so its last entry is the newest one
                foreach (var text in ReadNoteFile(file).AsEnumerable().Reverse())
                    found.Add((text, day!.Value, file));
            }
        }
        catch (Exception ex) { Log.Write("notes: scan: " + ex.GetType().Name + ": " + ex.Message); }
        return found;
    }

    private static DateTime? DayOf(string file)
    {
        string name = Path.GetFileNameWithoutExtension(file);
        return DateTime.TryParseExact(name, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;
    }

    /// <summary>What the notes folder holds right now: another program writing it must be noticed by Resync.</summary>
    public static string NotesSignature()
    {
        string dir = NotesFolder;
        try
        {
            if (!Directory.Exists(dir)) return dir + "|0|0";
            int count = 0;
            long latest = 0;
            foreach (var f in Directory.EnumerateFiles(dir, "*.md"))
            {
                count++;
                latest = Math.Max(latest, File.GetLastWriteTimeUtc(f).Ticks);
            }
            return dir + "|" + count + "|" + latest;
        }
        catch { return dir + "|?"; }
    }

    /// <summary>Takes one entry (with its lines) out of a day's note; the rest of the file stays as it is.</summary>
    public static void RemoveNote(string text, string? file = null)
    {
        file ??= TodayFile;
        if (!File.Exists(file)) return;
        string[] lines = File.ReadAllLines(file);
        bool bullets = lines.Any(l => l.Length >= 2 && l[0] is '-' or '*' && l[1] == ' ');
        List<string> kept;
        if (bullets)
        {
            string first = "- " + text.Split('\n')[0];
            int at = Array.FindIndex(lines, l => l == first);
            if (at < 0) at = Array.FindIndex(lines, l => l == "* " + text.Split('\n')[0]);
            if (at < 0) return;
            int end = at + 1;
            while (end < lines.Length && lines[end].Length > 0 && char.IsWhiteSpace(lines[end][0])) end++;   // its indented lines
            if (end < lines.Length && lines[end].Length == 0 && (at == 0 || lines[at - 1].Length == 0)) end++;   // the blank line that came after it
            kept = lines.Where((_, i) => i < at || i >= end).ToList();
        }
        else
        {
            // plain text: the block of lines that reads exactly like the note
            var blocks = new List<List<string>>();
            var block = new List<string>();
            foreach (var raw in lines)
            {
                if (raw.Trim().Length == 0) { if (block.Count > 0) { blocks.Add(block); block = []; } continue; }
                block.Add(raw);
            }
            if (block.Count > 0) blocks.Add(block);
            int at = blocks.FindIndex(b => string.Join("\n", b).Trim() == text.Trim());
            if (at < 0) return;
            blocks.RemoveAt(at);
            kept = [];
            foreach (var b in blocks) { if (kept.Count > 0) kept.Add(""); kept.AddRange(b); }
        }
        // nothing left: the day keeps no file at all — an empty note file is noise, not a note
        if (kept.All(l => l.Trim().Length == 0))
        {
            try { File.Delete(file); } catch (Exception ex) { Log.Write("notes: delete empty: " + ex.GetType().Name); }
            return;
        }
        File.WriteAllLines(file, kept, Utf8);
    }

    /// <summary>The meetings on disk, newest first: their folder and the MP3 in it (null when the export failed).</summary>
    /// <summary>
    /// A meeting's display name. The folder is "Verjot202612031745" by default; a name the user typed lives in
    /// "name.txt" inside it, and a folder renamed by hand ("Verjot202612031745-周会") also carries one.
    /// </summary>
    public static string MeetingTitle(string folder)
    {
        try
        {
            string named = Path.Combine(folder, "name.txt");
            if (File.Exists(named))
            {
                string text = File.ReadAllText(named).Trim();
                if (text.Length > 0) return text.Length > 60 ? text[..60] : text;
            }
        }
        catch (Exception ex) { Log.Write("meeting title: " + ex.GetType().Name); }

        string name = Path.GetFileName(folder);
        if (name.StartsWith("Verjot", StringComparison.OrdinalIgnoreCase)) name = name[6..];
        if (name.Length >= 12 && name[..12].All(char.IsDigit)) name = name[12..];
        name = name.Trim(' ', '-', '_');
        return name.Length > 0 ? name : "";
    }

    /// <summary>Gives a meeting a name (empty clears it back to the folder's own).</summary>
    public static void RenameMeeting(string folder, string title)
    {
        try
        {
            string named = Path.Combine(folder, "name.txt");
            title = title.Trim();
            if (title.Length == 0) { if (File.Exists(named)) File.Delete(named); return; }
            File.WriteAllText(named, title.Length > 60 ? title[..60] : title, Utf8);
        }
        catch (Exception ex) { Log.Write("meeting rename: " + ex.GetType().Name + ": " + ex.Message); }
    }

    public static List<(string Folder, string Name, string? Mp3)> RecentMeetings(int count)
    {
        var found = new List<(string, string, string?)>();
        try
        {
            // the chosen folder, and the root as well: a folder picked later must not hide the older meetings
            var where = new List<string> { MeetingsFolder };
            if (MeetingsFolder != Root) where.Add(Root);
            foreach (var root in where.Where(Directory.Exists))
            {
                foreach (var dir in Directory.EnumerateDirectories(root, "Verjot*").OrderByDescending(Directory.GetLastWriteTime))
                {
                    if (!Path.GetFileName(dir).StartsWith("Verjot", StringComparison.Ordinal)) continue;
                    if (found.Any(f => Same(f.Item1, dir))) continue;
                    string? mp3 = Directory.EnumerateFiles(dir, "*.mp3").FirstOrDefault();
                    found.Add((dir, Path.GetFileName(dir), mp3));
                }
            }
            found = found.OrderByDescending(f => Directory.GetLastWriteTime(f.Item1)).Take(count).ToList();
        }
        catch (Exception ex) { Log.Write("verjot meetings: " + ex.GetType().Name); }
        return found;
    }

    private static bool Same(string a, string b) => string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
}
